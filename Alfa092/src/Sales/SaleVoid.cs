using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using DondeMonin.Alfa01.Infrastructure;
using DondeMonin.Alfa01.Persistence;
using DondeMonin.Alfa05.Cash;
using DondeMonin.Alfa06.Inventory;

namespace DondeMonin.Alfa086.Sales
{
    public sealed class SaleVoidRecord
    {
        public string Id, SaleId, CreatedUtc, Actor, Reason, CashCompensation, CashMovementId, Fingerprint;
        public bool RestoredStock, WasAlreadyStored;
        public long CashAmount;
    }

    internal static class SaleVoidSchema
    {
        internal static string ComputeFingerprint(string id, string saleId, string reason)
        {
            using (var ms = new MemoryStream())
            using (var w = new BinaryWriter(ms, Encoding.UTF8))
            {
                w.Write(1); w.Write(id); w.Write(saleId); w.Write(reason); w.Flush();
                using (var sha = SHA256.Create()) return BitConverter.ToString(sha.ComputeHash(ms.ToArray())).Replace("-", "");
            }
        }

        internal static void Ensure(Db db)
        {
            db.Durable();
            db.Exec("BEGIN IMMEDIATE");
            try
            {
                if (db.ScalarLong("SELECT COUNT(*) FROM sqlite_master WHERE name='sale_void_migrations'") == 0)
                {
                    db.Exec("CREATE TABLE sale_void_migrations(version INTEGER PRIMARY KEY CHECK(version=1))");
                    db.Exec("CREATE TABLE sale_voids(" +
                        "id TEXT PRIMARY KEY NOT NULL," +
                        "sale_id TEXT UNIQUE NOT NULL REFERENCES sales(id)," +
                        "created_utc TEXT NOT NULL," +
                        "actor TEXT NOT NULL," +
                        "reason TEXT NOT NULL CHECK(length(trim(reason)) BETWEEN 3 AND 200)," +
                        "restored_stock INTEGER NOT NULL CHECK(restored_stock IN (0,1))," +
                        "cash_compensation TEXT NOT NULL CHECK(cash_compensation IN ('NONE','SHIFT_OPEN_OUT','SHIFT_CLOSED_MANUAL_ADJUSTMENT'))," +
                        "cash_movement_id TEXT," +
                        "cash_amount INTEGER NOT NULL CHECK(typeof(cash_amount)='integer' AND cash_amount>=0)," +
                        "fingerprint TEXT NOT NULL)");
                    db.Exec("CREATE TRIGGER sale_voids_no_update BEFORE UPDATE ON sale_voids BEGIN SELECT RAISE(ABORT,'SALE_VOID_IMMUTABLE'); END");
                    db.Exec("CREATE TRIGGER sale_voids_no_delete BEFORE DELETE ON sale_voids BEGIN SELECT RAISE(ABORT,'SALE_VOID_IMMUTABLE'); END");
                    db.Exec("INSERT INTO sale_void_migrations VALUES(1)");
                }
                Validate(db);
                db.Exec("COMMIT");
            }
            catch { try { db.Exec("ROLLBACK"); } catch { } throw; }
        }

        internal static void Validate(Db db)
        {
            if (db.ScalarLong("SELECT COUNT(*) FROM sale_void_migrations") != 1 ||
                db.ScalarLong("SELECT version FROM sale_void_migrations") != 1 ||
                db.ScalarLong("SELECT COUNT(*) FROM sqlite_master WHERE type='table' AND name='sale_voids'") != 1 ||
                db.ScalarLong("SELECT COUNT(*) FROM sqlite_master WHERE type='trigger' AND name IN ('sale_voids_no_update','sale_voids_no_delete')") != 2)
                throw new InvalidDataException("Esquema de anulaciones incompleto");
            using (var r = db.Query("SELECT id,sale_id,reason,fingerprint,cash_compensation,cash_movement_id FROM sale_voids"))
            {
                while (r.Row())
                {
                    if (ComputeFingerprint(r.Text(0), r.Text(1), r.Text(2)) != r.Text(3))
                        throw new InvalidDataException("Huella de anulacion no integra");
                    if (r.Text(4) == "SHIFT_OPEN_OUT" && (r.IsNull(5) || db.ScalarLong("SELECT COUNT(*) FROM cash_movements WHERE id=?", r.Text(5)) != 1))
                        throw new InvalidDataException("Compensacion de caja de anulacion inconsistente");
                }
            }
        }
    }

    public sealed class SaleVoidService
    {
        readonly string path;
        public SaleVoidService(string path) { this.path = ProjectPaths.Inside(path); }

        static SaleVoidRecord ReadRow(Statement r)
        {
            return new SaleVoidRecord
            {
                Id = r.Text(0), SaleId = r.Text(1), CreatedUtc = r.Text(2), Actor = r.Text(3),
                Reason = r.Text(4), RestoredStock = r.Long(5) == 1, CashCompensation = r.Text(6),
                CashMovementId = r.IsNull(7) ? "" : r.Text(7), CashAmount = r.Long(8), Fingerprint = r.Text(9)
            };
        }

        const string SelectCols = "SELECT id,sale_id,created_utc,actor,reason,restored_stock,cash_compensation,cash_movement_id,cash_amount,fingerprint FROM sale_voids";

        public SaleVoidRecord VoidSale(Guid voidId, Guid saleId, string reason)
        {
            if (voidId == Guid.Empty || saleId == Guid.Empty) throw new ArgumentException("UUID de anulacion y venta requeridos");
            string cleanReason = (reason ?? "").Trim();
            if (cleanReason.Length < 3 || cleanReason.Length > 200 || cleanReason.IndexOf('\0') >= 0)
                throw new ArgumentException("Motivo de anulacion obligatorio (3 a 200 caracteres)");
            string vid = voidId.ToString("D"), sid = saleId.ToString("D");
            string fp = SaleVoidSchema.ComputeFingerprint(vid, sid, cleanReason);

            using (var db = new Db(path, false, false))
            {
                db.Durable();
                db.Exec("BEGIN IMMEDIATE");
                try
                {
                    DondeMonin.Alfa07.Admin.Access.Demand(db, path, "ADMIN");
                    using (var existing = db.Query(SelectCols + " WHERE id=?", vid))
                    {
                        if (existing.Row())
                        {
                            var stored = ReadRow(existing);
                            if (stored.Fingerprint != fp) throw new InvalidOperationException("UUID de anulacion reutilizado con otros datos");
                            stored.WasAlreadyStored = true;
                            db.Exec("COMMIT");
                            return stored;
                        }
                    }
                    if (db.ScalarLong("SELECT COUNT(*) FROM sales WHERE id=?", sid) != 1)
                        throw new ArgumentException("Venta no encontrada");
                    if (db.ScalarLong("SELECT COUNT(*) FROM sale_voids WHERE sale_id=?", sid) != 0)
                        throw new InvalidOperationException("La venta ya fue anulada previamente");

                    // 1. Compensacion de inventario (VOID_RETURN) si la venta desconto stock
                    bool restoredStock = StockSchema.RestoreForVoid(db, sid, vid, cleanReason);

                    // 2. Compensacion de caja si tuvo efectivo y el turno sigue abierto; nunca altera turnos cerrados
                    string cashComp = "NONE";
                    string cashMoveId = null;
                    long cashAmount = 0;
                    string shiftId = null;
                    using (var pay = db.Query("SELECT shift_id, cash FROM cash_payments WHERE sale_id=?", sid))
                    {
                        if (pay.Row()) { shiftId = pay.Text(0); cashAmount = pay.Long(1); }
                    }
                    if (cashAmount > 0 && !String.IsNullOrEmpty(shiftId))
                    {
                        if (db.ScalarLong("SELECT COUNT(*) FROM cash_active WHERE shift_id=?", shiftId) == 1)
                        {
                            Guid moveGuid = Guid.NewGuid();
                            cashMoveId = moveGuid.ToString("D");
                            string moveReason = "Anulacion venta " + sid.Substring(0, 8) + ": " + cleanReason;
                            if (moveReason.Length > 160) moveReason = moveReason.Substring(0, 160);
                            var cmd = new CashCommand(moveGuid, "OUT", Guid.Parse(shiftId), "", "", cashAmount, moveReason);
                            string nowMove = DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture);
                            db.Exec("INSERT INTO cash_movements VALUES(?,?,?,?,?,?)", cmd.Id, cmd.ShiftId, "OUT", cmd.Amount, cmd.Reason, nowMove);
                            db.Exec("INSERT INTO cash_commands VALUES(?,?,?,?,?)", cmd.Id, cmd.Fingerprint(), "OUT", cmd.ShiftId, cmd.Utc);
                            DondeMonin.Alfa07.Admin.Access.Audit(db, path, "CASH_OUT", cmd.Id);
                            DondeMonin.Alfa08.Sync.OperationEvents.Cash(db, cmd);
                            cashComp = "SHIFT_OPEN_OUT";
                        }
                        else
                        {
                            cashComp = "SHIFT_CLOSED_MANUAL_ADJUSTMENT";
                        }
                    }

                    string now = DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture);
                    string user = DondeMonin.Alfa07.Admin.Access.User(path);
                    string actor = String.IsNullOrEmpty(user) ? "LAB_UNCONFIGURED" : user;

                    db.Exec("INSERT INTO sale_voids VALUES(?,?,?,?,?,?,?,?,?,?)",
                        vid, sid, now, actor, cleanReason, restoredStock ? 1L : 0L, cashComp,
                        (object)cashMoveId ?? DBNull.Value, cashAmount, fp);

                    var record = new SaleVoidRecord
                    {
                        Id = vid, SaleId = sid, CreatedUtc = now, Actor = actor, Reason = cleanReason,
                        RestoredStock = restoredStock, CashCompensation = cashComp,
                        CashMovementId = cashMoveId ?? "", CashAmount = cashAmount, Fingerprint = fp
                    };

                    DondeMonin.Alfa07.Admin.Access.Audit(db, path, "SALE_VOID", sid + ":" + cashComp);
                    DondeMonin.Alfa08.Sync.OperationEvents.SaleVoid(db, record);
                    db.Exec("COMMIT");
                    return record;
                }
                catch { try { db.Exec("ROLLBACK"); } catch { } throw; }
            }
        }

        public SaleVoidRecord FindBySale(Guid saleId)
        {
            using (var db = new Db(path, true, false))
            using (var r = db.Query(SelectCols + " WHERE sale_id=?", saleId.ToString("D")))
                return r.Row() ? ReadRow(r) : null;
        }

        public IList<SaleVoidRecord> ListAll()
        {
            var list = new List<SaleVoidRecord>();
            using (var db = new Db(path, true, false))
            using (var r = db.Query(SelectCols + " ORDER BY created_utc DESC, rowid DESC LIMIT 1000"))
                while (r.Row()) list.Add(ReadRow(r));
            return list.AsReadOnly();
        }
    }
}
