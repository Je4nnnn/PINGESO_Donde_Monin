using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using DondeMonin.Alfa01.Domain;
using DondeMonin.Alfa01.Infrastructure;
using DondeMonin.Alfa01.Persistence;
using DondeMonin.Alfa04.Reports;

namespace DondeMonin.Alfa092.Reports
{
    // Reglas confirmadas por Marco San Juan (cuestionario 04/12/2026 y entrevista 3):
    // C1: Todos los precios incluyen IVA 19%, sin exentos.
    // 4.1: neto = round(total / 1.19); iva = total - neto (por venta, enteros CLP, nunca float).
    // 4.4: Solo FACTURA_AFECTA da credito de IVA; boletas y exentas son solo costo.
    // 4.5: IVA a pagar = IVA ventas - IVA compras con factura - remanente anterior; si < 0 => paga 0 y queda remanente.
    // C8: Solo ADMIN accede a IVA y compras.
    public struct SaleVatSplit
    {
        public long Total, Net, Vat;
        public int RateBasisPoints;
    }

    public sealed class MonthlyVatControl
    {
        public int Year, Month;
        public string TaxPeriod;
        public DateTime Start, End, TodayChile, DueDate;
        public int DaysUntilDue;
        public string DueLabel;
        public long TodaySales, TodayNet, TodayVat;
        public long MonthSales, MonthNet, SalesDebitVat;
        public int ValidSalesCount, VoidedSalesCount;
        public long VoidedSalesGross;
        public long PurchasesCreditVat;
        public int CreditInvoicesCount;
        public long CostsWithoutCredit;
        public int NoCreditDocsCount;
        public long PreviousRemnant;
        public long EstimatedPayable;
        public long NextRemnant;
        public string Disclaimer;
    }

    public static class VatFormula
    {
        public static SaleVatSplit CalculatePerSale(long total)
        {
            if (total < 0) throw new ArgumentException("Total de venta no puede ser negativo");
            long net = checked((long)Decimal.Round((decimal)total * 100m / 119m, 0, MidpointRounding.AwayFromZero));
            long vat = checked(total - net);
            return new SaleVatSplit { Total = total, Net = net, Vat = vat, RateBasisPoints = 1900 };
        }

        static readonly string[] MonthNames =
        {
            "", "enero", "febrero", "marzo", "abril", "mayo", "junio",
            "julio", "agosto", "septiembre", "octubre", "noviembre", "diciembre"
        };

        public static DateTime DueDateForMonth(int year, int month)
        {
            var next = new DateTime(year, month, 1).AddMonths(1);
            return new DateTime(next.Year, next.Month, 20);
        }

        public static string FormatDueLabel(DateTime dueDate, DateTime todayChile)
        {
            int days = (dueDate.Date - todayChile.Date).Days;
            string monthName = MonthNames[dueDate.Month];
            if (days > 0) return "Vence el 20 de " + monthName + " (faltan " + days + " días)";
            if (days == 0) return "Vence HOY 20 de " + monthName;
            return "Venció el 20 de " + monthName + " (hace " + (-days) + " días)";
        }
    }

    internal static class SaleVatSchema
    {
        internal static void Ensure(Db db)
        {
            db.Exec("BEGIN IMMEDIATE");
            try
            {
                db.Exec("CREATE TABLE IF NOT EXISTS vat_control_migrations(version INTEGER PRIMARY KEY CHECK(version=1))");
                if (db.ScalarLong("SELECT count(*) FROM vat_control_migrations") == 0)
                    db.Exec("INSERT INTO vat_control_migrations VALUES(1)");
                db.Exec("CREATE TABLE IF NOT EXISTS sale_vat_snapshot(" +
                    "sale_id TEXT PRIMARY KEY NOT NULL REFERENCES sales(id)," +
                    "total INTEGER NOT NULL CHECK(typeof(total)='integer' AND total>0)," +
                    "net INTEGER NOT NULL CHECK(typeof(net)='integer' AND net>=0)," +
                    "vat INTEGER NOT NULL CHECK(typeof(vat)='integer' AND vat>=0)," +
                    "rate_bp INTEGER NOT NULL CHECK(rate_bp=1900)," +
                    "CHECK(total=net+vat))");
                db.Exec("CREATE TRIGGER IF NOT EXISTS sale_vat_no_update BEFORE UPDATE ON sale_vat_snapshot BEGIN SELECT RAISE(ABORT,'SALE_VAT_IMMUTABLE'); END");
                db.Exec("CREATE TRIGGER IF NOT EXISTS sale_vat_no_delete BEFORE DELETE ON sale_vat_snapshot BEGIN SELECT RAISE(ABORT,'SALE_VAT_IMMUTABLE'); END");
                db.Exec("CREATE TABLE IF NOT EXISTS vat_remnants(" +
                    "tax_period TEXT PRIMARY KEY NOT NULL CHECK(length(tax_period)=7)," +
                    "amount INTEGER NOT NULL CHECK(typeof(amount)='integer' AND amount>=0)," +
                    "note TEXT NOT NULL)");

                // Backfill determinista de ventas previas que no tenian snapshot (sin tocar tabla sales).
                var missing = new List<Tuple<string, long>>();
                using (var r = db.Query("SELECT s.id, s.total FROM sales s LEFT JOIN sale_vat_snapshot v ON v.sale_id=s.id WHERE v.sale_id IS NULL"))
                    while (r.Row()) missing.Add(Tuple.Create(r.Text(0), r.Long(1)));
                foreach (var item in missing)
                {
                    var sp = VatFormula.CalculatePerSale(item.Item2);
                    db.Exec("INSERT INTO sale_vat_snapshot VALUES(?,?,?,?,?)", item.Item1, sp.Total, sp.Net, sp.Vat, sp.RateBasisPoints);
                }
                Validate(db);
                db.Exec("COMMIT");
            }
            catch { try { db.Exec("ROLLBACK"); } catch { } throw; }
        }

        internal static void Capture(Db db, SaleRequest sale)
        {
            if (db.ScalarLong("SELECT count(*) FROM sqlite_master WHERE name='sale_vat_snapshot'") == 0) return;
            var sp = VatFormula.CalculatePerSale(sale.Total);
            db.Exec("INSERT INTO sale_vat_snapshot VALUES(?,?,?,?,?)", sale.Id.ToString("D"), sp.Total, sp.Net, sp.Vat, sp.RateBasisPoints);
        }

        internal static void Validate(Db db)
        {
            if (db.ScalarLong("SELECT count(*) FROM vat_control_migrations") != 1 || db.ScalarLong("SELECT version FROM vat_control_migrations") != 1)
                throw new InvalidDataException("Esquema de control IVA incompatible");
            if (db.ScalarLong("SELECT count(*) FROM sqlite_master WHERE type='trigger' AND name IN ('sale_vat_no_update','sale_vat_no_delete')") != 2)
                throw new InvalidDataException("Triggers de snapshot IVA ausentes");
            if (db.ScalarLong("SELECT count(*) FROM sale_vat_snapshot v JOIN sales s ON s.id=v.sale_id WHERE v.total<>s.total OR v.total<>v.net+v.vat") != 0)
                throw new InvalidDataException("Snapshot IVA inconsistente con ventas");
        }
    }

    public sealed class VatControlService
    {
        readonly string dbPath;
        public VatControlService(string dbPath) { this.dbPath = ProjectPaths.Inside(dbPath); }

        public void SavePreviousRemnant(string taxPeriod, long amount, string note)
        {
            if (string.IsNullOrWhiteSpace(taxPeriod) || taxPeriod.Length != 7 || taxPeriod[4] != '-' || amount < 0)
                throw new ArgumentException("Periodo (AAAA-MM) o remanente invalido");
            using (var db = new Db(dbPath, false, false))
            {
                db.Durable();
                db.Exec("BEGIN IMMEDIATE");
                try
                {
                    DondeMonin.Alfa07.Admin.Access.Demand(db, dbPath, "VAT");
                    db.Exec("INSERT OR REPLACE INTO vat_remnants VALUES(?,?,?)", taxPeriod, amount, (note ?? "").Trim());
                    DondeMonin.Alfa07.Admin.Access.Audit(db, dbPath, "VAT_REMNANT", taxPeriod + ":" + amount);
                    db.Exec("COMMIT");
                }
                catch { try { db.Exec("ROLLBACK"); } catch { } throw; }
            }
        }

        public MonthlyVatControl QueryMonth(int year, int month)
        {
            return QueryMonth(year, month, null);
        }

        public MonthlyVatControl QueryMonth(int year, int month, long? explicitPreviousRemnant)
        {
            if (year < 2000 || year > 2099 || month < 1 || month > 12)
                throw new ArgumentException("Mes o año inválido");
            using (var db = new Db(dbPath, true, false))
            {
                DondeMonin.Alfa07.Admin.Access.Demand(db, dbPath, "VAT");
                return QueryMonthInternal(db, year, month, explicitPreviousRemnant, 24);
            }
        }

        MonthlyVatControl QueryMonthInternal(Db db, int year, int month, long? explicitPreviousRemnant, int maxCarryMonths)
        {
            DateTime start = new DateTime(year, month, 1);
            DateTime end = start.AddMonths(1).AddDays(-1);
            DateTime today = SalesReports.Today;
            DateTime due = VatFormula.DueDateForMonth(year, month);
            string period = start.ToString("yyyy-MM", CultureInfo.InvariantCulture);

            var res = new MonthlyVatControl
            {
                Year = year, Month = month, TaxPeriod = period,
                Start = start, End = end, TodayChile = today, DueDate = due,
                DaysUntilDue = (due.Date - today.Date).Days,
                DueLabel = VatFormula.FormatDueLabel(due, today),
                Disclaimer = "Estimación de control interno (Pro Pyme General). El monto oficial es el que aparece en tu declaración F29 en el SII."
            };

            var voidedIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (db.ScalarLong("SELECT count(*) FROM sqlite_master WHERE name='sale_voids'") != 0)
                using (var vr = db.Query("SELECT sale_id FROM sale_voids"))
                    while (vr.Row()) voidedIds.Add(vr.Text(0));

            bool hasSnap = db.ScalarLong("SELECT count(*) FROM sqlite_master WHERE name='sale_vat_snapshot'") != 0;
            var zone = SalesReports.BusinessZone;
            string lower = DateTime.SpecifyKind(start.AddHours(-15), DateTimeKind.Utc).ToString("o", CultureInfo.InvariantCulture);
            string upper = DateTime.SpecifyKind(end.AddDays(1).AddHours(15), DateTimeKind.Utc).ToString("o", CultureInfo.InvariantCulture);

            string sqlSales = hasSnap
                ? "SELECT s.id, s.created_utc, s.total, COALESCE(v.net,-1), COALESCE(v.vat,-1) FROM sales s LEFT JOIN sale_vat_snapshot v ON v.sale_id=s.id WHERE s.created_utc>=? AND s.created_utc<?"
                : "SELECT s.id, s.created_utc, s.total, -1, -1 FROM sales s WHERE s.created_utc>=? AND s.created_utc<?";

            using (var sr = db.Query(sqlSales, lower, upper))
            {
                while (sr.Row())
                {
                    DateTime utc = DateTime.Parse(sr.Text(1), CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind);
                    DateTime localDate = TimeZoneInfo.ConvertTime(new DateTimeOffset(utc), zone).Date;
                    if (localDate < start || localDate > end) continue;

                    string id = sr.Text(0);
                    long total = sr.Long(2);
                    if (voidedIds.Contains(id))
                    {
                        res.VoidedSalesCount++;
                        res.VoidedSalesGross = checked(res.VoidedSalesGross + total);
                        continue;
                    }
                    long net = sr.Long(3);
                    long vat = sr.Long(4);
                    if (net < 0 || vat < 0)
                    {
                        var sp = VatFormula.CalculatePerSale(total);
                        net = sp.Net; vat = sp.Vat;
                    }
                    res.ValidSalesCount++;
                    res.MonthSales = checked(res.MonthSales + total);
                    res.MonthNet = checked(res.MonthNet + net);
                    res.SalesDebitVat = checked(res.SalesDebitVat + vat);
                    if (localDate == today)
                    {
                        res.TodaySales = checked(res.TodaySales + total);
                        res.TodayNet = checked(res.TodayNet + net);
                        res.TodayVat = checked(res.TodayVat + vat);
                    }
                }
            }

            // Compras del mes calendario: solo FACTURA_AFECTA activa da credito IVA; boletas/exentas/otros van a costos.
            if (db.ScalarLong("SELECT count(*) FROM sqlite_master WHERE name='purchases'") != 0)
            {
                using (var pr = db.Query("SELECT doc_type, vat, total, review_status FROM purchases WHERE tax_period=? AND review_status NOT IN ('ANULADO','RECHAZADO')", period))
                {
                    while (pr.Row())
                    {
                        string docType = pr.Text(0);
                        long pVat = pr.Long(1);
                        long pTotal = pr.Long(2);
                        if (docType == "FACTURA_AFECTA" && pVat > 0)
                        {
                            res.CreditInvoicesCount++;
                            res.PurchasesCreditVat = checked(res.PurchasesCreditVat + pVat);
                        }
                        else if (docType == "BOLETA" || docType == "BOLETA_COMPRA" || docType == "FACTURA_EXENTA" || docType == "OTRO" || docType == "OTRO_RESPALDO")
                        {
                            res.NoCreditDocsCount++;
                            res.CostsWithoutCredit = checked(res.CostsWithoutCredit + pTotal);
                        }
                    }
                }
            }

            long prevRem = 0;
            bool hasExplicitStored = false;
            if (explicitPreviousRemnant.HasValue)
            {
                prevRem = explicitPreviousRemnant.Value;
                hasExplicitStored = true;
            }
            else if (db.ScalarLong("SELECT count(*) FROM sqlite_master WHERE name='vat_remnants'") != 0)
            {
                using (var rr = db.Query("SELECT amount FROM vat_remnants WHERE tax_period=?", period))
                    if (rr.Row()) { prevRem = rr.Long(0); hasExplicitStored = true; }
            }

            if (!hasExplicitStored && maxCarryMonths > 0)
            {
                DateTime prevMonth = start.AddMonths(-1);
                string prevPeriod = prevMonth.ToString("yyyy-MM", CultureInfo.InvariantCulture);
                bool prevHasActivity = false;
                if (db.ScalarLong("SELECT count(*) FROM sqlite_master WHERE name='purchases'") != 0 &&
                    db.ScalarLong("SELECT count(*) FROM purchases WHERE tax_period=? AND review_status NOT IN ('ANULADO','RECHAZADO')", prevPeriod) > 0)
                    prevHasActivity = true;
                if (!prevHasActivity && db.ScalarLong("SELECT count(*) FROM sqlite_master WHERE name='vat_remnants'") != 0 &&
                    db.ScalarLong("SELECT count(*) FROM vat_remnants WHERE tax_period<=?", prevPeriod) > 0)
                    prevHasActivity = true;
                if (prevHasActivity)
                {
                    var prevRes = QueryMonthInternal(db, prevMonth.Year, prevMonth.Month, null, maxCarryMonths - 1);
                    prevRem = prevRes.NextRemnant;
                }
            }

            res.PreviousRemnant = prevRem;
            long raw = checked(res.SalesDebitVat - res.PurchasesCreditVat - prevRem);
            if (raw >= 0)
            {
                res.EstimatedPayable = raw;
                res.NextRemnant = 0;
            }
            else
            {
                res.EstimatedPayable = 0;
                res.NextRemnant = checked(-raw);
            }
            return res;
        }
    }
}
