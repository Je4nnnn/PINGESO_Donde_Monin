using System;
using System.IO;
using DondeMonin.Alfa01.Persistence;

namespace DondeMonin.Alfa085.Purchases
{
    // Esquema persistente de compras locales de laboratorio. Sin sincronizacion remota ni aprobacion SII.
    internal static class PurchaseSchema
    {
        internal static void Ensure(Db db)
        {
            db.Durable();
            db.Exec("BEGIN IMMEDIATE");
            try
            {
                if (db.ScalarLong("SELECT COUNT(*) FROM sqlite_master WHERE name='purchase_migrations'") == 0)
                {
                    db.Exec("CREATE TABLE purchase_migrations(version INTEGER PRIMARY KEY CHECK(version=1))");
                    db.Exec("CREATE TABLE purchases(" +
                        "id TEXT PRIMARY KEY NOT NULL," +
                        "local_code TEXT NOT NULL CHECK(length(local_code) BETWEEN 1 AND 40)," +
                        "supplier_id TEXT NOT NULL CHECK(length(supplier_id) BETWEEN 3 AND 30)," +
                        "supplier_name TEXT NOT NULL CHECK(length(supplier_name) BETWEEN 1 AND 120)," +
                        "doc_type TEXT NOT NULL CHECK(doc_type IN ('FACTURA_AFECTA','FACTURA_EXENTA','BOLETA','NOTA_CREDITO','NOTA_DEBITO','OTRO'))," +
                        "folio TEXT NOT NULL CHECK(length(folio) BETWEEN 1 AND 40)," +
                        "issue_date TEXT NOT NULL CHECK(length(issue_date)=10)," +
                        "tax_period TEXT NOT NULL CHECK(length(tax_period)=7)," +
                        "net INTEGER NOT NULL CHECK(typeof(net)='integer' AND net>=0)," +
                        "vat INTEGER NOT NULL CHECK(typeof(vat)='integer' AND vat>=0)," +
                        "total INTEGER NOT NULL CHECK(typeof(total)='integer' AND total>0 AND total=net+vat)," +
                        "evidence_ref TEXT NOT NULL," +
                        "review_status TEXT NOT NULL CHECK(review_status IN ('REGISTRADO','PENDIENTE','POTENCIAL','RECHAZADO','VALIDADO_CON_RESPALDO','ANULADO'))," +
                        "reviewed_by TEXT NOT NULL," +
                        "reviewed_utc TEXT NOT NULL," +
                        "review_note TEXT NOT NULL," +
                        "created_utc TEXT NOT NULL," +
                        "revision INTEGER NOT NULL CHECK(revision>=1)," +
                        "fingerprint TEXT NOT NULL)");
                    db.Exec("CREATE UNIQUE INDEX uq_purchases_active_doc ON purchases(supplier_id, doc_type, folio) WHERE review_status <> 'ANULADO'");
                    db.Exec("CREATE INDEX ix_purchases_period ON purchases(tax_period, issue_date)");
                    db.Exec("CREATE TABLE purchase_history(" +
                        "id TEXT PRIMARY KEY NOT NULL," +
                        "purchase_id TEXT NOT NULL REFERENCES purchases(id)," +
                        "occurred_utc TEXT NOT NULL," +
                        "actor TEXT NOT NULL," +
                        "action TEXT NOT NULL CHECK(action IN ('REGISTER','REVIEW','VOID'))," +
                        "from_status TEXT NOT NULL," +
                        "to_status TEXT NOT NULL," +
                        "evidence_ref TEXT NOT NULL," +
                        "note TEXT NOT NULL)");
                    db.Exec("CREATE TRIGGER purchases_no_delete BEFORE DELETE ON purchases BEGIN SELECT RAISE(ABORT,'PURCHASE_NO_DELETE'); END");
                    db.Exec("CREATE TRIGGER purchases_immutable_core BEFORE UPDATE OF id,local_code,supplier_id,supplier_name,doc_type,folio,issue_date,tax_period,net,vat,total,created_utc,fingerprint ON purchases BEGIN SELECT RAISE(ABORT,'PURCHASE_IMMUTABLE'); END");
                    db.Exec("CREATE TRIGGER purchase_history_no_update BEFORE UPDATE ON purchase_history BEGIN SELECT RAISE(ABORT,'PURCHASE_HISTORY_IMMUTABLE'); END");
                    db.Exec("CREATE TRIGGER purchase_history_no_delete BEFORE DELETE ON purchase_history BEGIN SELECT RAISE(ABORT,'PURCHASE_HISTORY_IMMUTABLE'); END");
                    db.Exec("INSERT INTO purchase_migrations VALUES(1)");
                }
                Validate(db);
                db.Exec("COMMIT");
            }
            catch { try { db.Exec("ROLLBACK"); } catch { } throw; }
        }

        internal static void Validate(Db db)
        {
            if (db.ScalarLong("SELECT COUNT(*) FROM purchase_migrations") != 1 ||
                db.ScalarLong("SELECT version FROM purchase_migrations") != 1 ||
                db.ScalarLong("SELECT COUNT(*) FROM sqlite_master WHERE type='table' AND name IN ('purchases','purchase_history')") != 2 ||
                db.ScalarLong("SELECT COUNT(*) FROM sqlite_master WHERE type='trigger' AND name IN ('purchases_no_delete','purchases_immutable_core','purchase_history_no_update','purchase_history_no_delete')") != 4)
                throw new InvalidDataException("Esquema de compras incompleto");
            using (var rows = db.Query("SELECT id,local_code,supplier_id,supplier_name,doc_type,folio,issue_date,tax_period,net,vat,total,fingerprint,review_status,evidence_ref FROM purchases"))
            {
                while (rows.Row())
                {
                    string expected = PurchaseRules.ComputeFingerprint(
                        rows.Text(0), rows.Text(1), rows.Text(2), rows.Text(3), rows.Text(4),
                        rows.Text(5), rows.Text(6), rows.Text(7), rows.Long(8), rows.Long(9), rows.Long(10));
                    if (expected != rows.Text(11)) throw new InvalidDataException("Huella de compra no integra");
                    if (rows.Text(12) == "VALIDADO_CON_RESPALDO" && (!PurchaseRules.CanCreditDocument(rows.Text(4), rows.Long(9)) || String.IsNullOrWhiteSpace(rows.Text(13))))
                        throw new InvalidDataException("Compra validada sin documento acreditable o respaldo");
                }
            }
        }
    }
}
