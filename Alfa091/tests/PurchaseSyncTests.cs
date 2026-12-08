using System;
using System.Globalization;
using System.IO;
using DondeMonin.Alfa01.Domain;
using DondeMonin.Alfa01.Persistence;
using DondeMonin.Alfa04.Reports;
using DondeMonin.Alfa05.Cash;
using DondeMonin.Alfa08.Sync;
using DondeMonin.Alfa085.Purchases;

class PurchaseSyncTests
{
    static int count;
    static void Check(bool ok, string name) { if (!ok) throw new Exception("FAIL " + name); count++; Console.WriteLine("PASS " + name); }

    static int Main(string[] args)
    {
        string root = args[0];
        Directory.CreateDirectory(root);
        string profile = Path.Combine(root, "Perfil");
        Directory.CreateDirectory(profile);
        string dbPath = Path.Combine(profile, "alfa01.sqlite");

        var store = new SaleStore(dbPath, true);
        Outbox.EnableLaboratory(dbPath, "CarroNorte");
        var cash = new CashService(dbPath);
        var purchases = new PurchaseService(dbPath);
        var today = SalesReports.Today;

        // 1. Abrir turno, registrar venta con desglose debito/credito y venta legado 5-arg
        Guid shiftId = Guid.NewGuid();
        cash.Execute(new CashCommand(shiftId, "OPEN", shiftId, "CarroNorte", "Operador Lab", 10000, "Apertura"));
        var splitPlan = new CashPlan(shiftId.ToString("D"), 1000, 2500, 1500, 500, 2000);
        var splitSale = new SaleRequest(Guid.NewGuid(), DateTime.UtcNow, new[] { new SaleLine(new Product("TEST-A", "Ficticio split", 5500), 1) }, splitPlan);
        store.Commit(splitSale);

        var legacyPlan = new CashPlan(shiftId.ToString("D"), 0, 1200, 0, 0);
        var legacySale = new SaleRequest(Guid.NewGuid(), DateTime.UtcNow, new[] { new SaleLine(new Product("TEST-B", "Ficticio legado", 1200), 1) }, legacyPlan);
        store.Commit(legacySale);

        using (var db = new Db(dbPath, true, false))
        {
            string splitPayload = db.ScalarText("SELECT payload FROM sync_outbox WHERE type='SALE_CONFIRMED' AND reference=?", splitSale.Id.ToString("D"));
            string legacyPayload = db.ScalarText("SELECT payload FROM sync_outbox WHERE type='SALE_CONFIRMED' AND reference=?", legacySale.Id.ToString("D"));
            Check(splitPayload.Contains("\"debit\":2500") && splitPayload.Contains("\"credit\":1500") && splitPayload.Contains("\"card\":4000"),
                "SALE_CONFIRMED emite debit y credit cuando CashPlan tiene desglose");
            Check(!legacyPayload.Contains("\"debit\"") && !legacyPayload.Contains("\"credit\"") && legacyPayload.Contains("\"card\":1200"),
                "SALE_CONFIRMED omite debit/credit en CashPlan legado 5-arg");
        }

        // 2. Cierre de caja emite debit/credit en CASH_CLOSE
        var openSum = cash.Current();
        cash.Execute(new CashCommand(Guid.NewGuid(), "CLOSE", shiftId, "", "", openSum.Expected, "Cierre"));
        using (var db = new Db(dbPath, true, false))
        {
            string closePayload = db.ScalarText("SELECT payload FROM sync_outbox WHERE type='CASH_CLOSE'");
            Check(closePayload.Contains("\"debit\":2500") && closePayload.Contains("\"credit\":1500") && closePayload.Contains("\"card\":5200"),
                "CASH_CLOSE emite debit y credit consistentes con card total");
        }

        // 3. Registrar compra, revisar y anular emiten eventos atomicos en sync_outbox
        var d1 = purchases.Register(new PurchaseInput
        {
            LocalCode = "CarroNorte", SupplierId = "76000010-1", SupplierName = "Insumos Lab",
            DocType = "FACTURA_AFECTA", Folio = "F-1001",
            IssueDate = today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            TaxPeriod = today.ToString("yyyy-MM", CultureInfo.InvariantCulture),
            Net = 10000, Vat = 1900, Total = 11900, EvidenceRef = "doc-lab-1"
        });
        var d1Rev = purchases.Review(d1.Id, "VALIDADO_CON_RESPALDO", "doc-lab-1", "Respaldo verificado lab", d1.Revision);
        Check(d1Rev.Revision == 2 && d1Rev.ReviewStatus == "VALIDADO_CON_RESPALDO", "Compra revisada avanza a revision 2");

        var d2 = purchases.Register(new PurchaseInput
        {
            LocalCode = "CarroNorte", SupplierId = "76000020-2", SupplierName = "Distribuidora Lab",
            DocType = "FACTURA_AFECTA", Folio = "F-1002",
            IssueDate = today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            TaxPeriod = today.ToString("yyyy-MM", CultureInfo.InvariantCulture),
            Net = 5000, Vat = 950, Total = 5950, EvidenceRef = ""
        });
        var d2Void = purchases.Void(d2.Id, "Duplicada por error de carga", d2.Revision);
        Check(d2Void.ReviewStatus == "ANULADO", "Compra anulada conserva historial");

        using (var db = new Db(dbPath, true, false))
        {
            Check(db.ScalarLong("SELECT count(*) FROM sync_outbox WHERE type='PURCHASE_RECORDED'") == 2,
                "PURCHASE_RECORDED emitido para cada compra registrada");
            Check(db.ScalarLong("SELECT count(*) FROM sync_outbox WHERE type='PURCHASE_REVIEWED'") == 1,
                "PURCHASE_REVIEWED emitido para revision documental");
            Check(db.ScalarLong("SELECT count(*) FROM sync_outbox WHERE type='PURCHASE_VOIDED'") == 1,
                "PURCHASE_VOIDED emitido para anulacion de compra");
            string recPayload = db.ScalarText("SELECT payload FROM sync_outbox WHERE type='PURCHASE_RECORDED' AND reference=?", d1.Id);
            Check(recPayload.Contains("\"review_status\":\"REGISTRADO\"") && recPayload.Contains("\"vat\":1900"),
                "Payload PURCHASE_RECORDED conserva estado inicial REGISTRADO y montos");
        }

        // 4. Fallo de outbox revierte atomicamente compra y revision (cero inconsistencia)
        long beforeCount, beforeEvents;
        using (var db = new Db(dbPath, false, false))
        {
            beforeCount = db.ScalarLong("SELECT count(*) FROM purchases");
            beforeEvents = db.ScalarLong("SELECT count(*) FROM sync_outbox");
            db.Exec("CREATE TRIGGER test_purchase_outbox_fail BEFORE INSERT ON sync_outbox WHEN NEW.type='PURCHASE_RECORDED' BEGIN SELECT RAISE(ABORT,'FALLO_SIMULADO'); END");
        }
        bool rolledBack = false;
        try
        {
            purchases.Register(new PurchaseInput
            {
                LocalCode = "CarroNorte", SupplierId = "76000030-3", SupplierName = "Fallo Lab",
                DocType = "FACTURA_AFECTA", Folio = "F-9999",
                IssueDate = today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                TaxPeriod = today.ToString("yyyy-MM", CultureInfo.InvariantCulture),
                Net = 1000, Vat = 190, Total = 1190
            });
        }
        catch (StorageException) { rolledBack = true; }
        using (var db = new Db(dbPath, false, false))
        {
            db.Exec("DROP TRIGGER test_purchase_outbox_fail");
            Check(rolledBack && db.ScalarLong("SELECT count(*) FROM purchases") == beforeCount && db.ScalarLong("SELECT count(*) FROM sync_outbox") == beforeEvents,
                "Fallo en outbox revierte atomicamente el registro de compra");
        }

        // 5. Integridad completa del perfil con compras y desglose en outbox
        store.CheckIntegrity();
        Check(true, "SaleStore.CheckIntegrity y Outbox.Validate aprueban compras y desglose debito/credito");

        Console.WriteLine("PASS TOTAL " + count);
        return 0;
    }
}
