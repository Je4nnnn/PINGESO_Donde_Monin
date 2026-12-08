using System;
using System.IO;
using DondeMonin.Alfa01.Domain;
using DondeMonin.Alfa01.Persistence;
using DondeMonin.Alfa04.Reports;
using DondeMonin.Alfa05.Cash;
using DondeMonin.Alfa06.Inventory;
using DondeMonin.Alfa07.Admin;
using DondeMonin.Alfa08.Sync;
using DondeMonin.Alfa083.Reports;
using DondeMonin.Alfa086.Sales;

class SaleVoidWasteTests
{
    static int count;
    static void Check(bool ok, string name) { if (!ok) throw new Exception("FAIL " + name); count++; Console.WriteLine("PASS " + name); }
    static void Reject(Action action, string name)
    {
        bool rejected = false;
        try { action(); }
        catch (ArgumentException) { rejected = true; }
        catch (InvalidOperationException) { rejected = true; }
        catch (UnauthorizedAccessException) { rejected = true; }
        catch (StorageException) { rejected = true; }
        Check(rejected, name);
    }

    static int Main(string[] args)
    {
        try
        {
            string folder = DondeMonin.Alfa01.Infrastructure.ProjectPaths.Inside(args[0]);
            Directory.CreateDirectory(folder);
            string path = Path.Combine(folder, "alfa01.sqlite");
            var store = new SaleStore(path, true);
            TaxSnapshot.SeedFictional(path);
            Outbox.EnableLaboratory(path, "CarroNorte");
            string localId;
            using (var db = new Db(path, true, false)) localId = db.ScalarText("SELECT truck_id FROM sync_installation");

            var stock = new StockService(path);
            stock.Execute(new StockCommand(Guid.NewGuid(), localId, "CarroNorte", "", "BIND", 0, 0, true, "REJECT", "Identidad lab"));
            stock.Execute(new StockCommand(Guid.NewGuid(), localId, "", "TEST-A", "INIT", 20, 2, true, "REJECT", "Carga inicial"));

            // 1. Mermas (WASTE) en inventario
            Reject(delegate { new StockCommand(Guid.NewGuid(), localId, "", "TEST-A", "WASTE", 2, 0, true, "REJECT", "Delta positivo invalido"); },
                "Merma rechaza cantidad positiva");
            Reject(delegate { new StockCommand(Guid.NewGuid(), localId, "", "TEST-A", "WASTE", -2, 0, true, "REJECT", ""); },
                "Merma exige motivo obligatorio");
            stock.Execute(new StockCommand(Guid.NewGuid(), localId, "", "TEST-A", "WASTE", -3, 0, true, "REJECT", "Barquillos rotos en traslado"));
            Check(stock.List("TEST-A", false, false)[0].Quantity == 17, "Merma descuenta existencias correctamente (20 - 3 = 17)");
            Check(stock.History("TEST-A")[0].Kind == "WASTE" && stock.History("TEST-A")[0].Delta == -3, "Kardex distingue movimiento WASTE de OUT/SALE");
            Reject(delegate { stock.Execute(new StockCommand(Guid.NewGuid(), localId, "", "TEST-A", "WASTE", -50, 0, true, "REJECT", "Excede stock")); },
                "Merma respeta politica REJECT ante insuficiencia");

            // 2. Venta en turno abierto con pago efectivo + stock, y anulacion con compensacion atomica
            var cash = new CashService(path);
            Guid shift1 = Guid.NewGuid();
            cash.Execute(new CashCommand(shift1, "OPEN", shift1, "CarroNorte", "Operador lab", 10000, ""));
            var sale1 = new SaleRequest(Guid.NewGuid(), DateTime.UtcNow,
                new[] { new SaleLine(new Product("TEST-A", "Producto ficticio A", 1190), 2) },
                new CashPlan(shift1.ToString("D"), 2380, 0, 0, 2380), localId);
            store.Commit(sale1);
            Check(stock.List("TEST-A", false, false)[0].Quantity == 15, "Venta descuenta stock (17 - 2 = 15)");
            string fp1 = store.Find(sale1.Id).Fingerprint;

            var voids = new SaleVoidService(path);
            Reject(delegate { voids.VoidSale(Guid.NewGuid(), sale1.Id, "ab"); }, "Anulacion rechaza motivo demasiado corto");
            Guid void1Id = Guid.NewGuid();
            var rec1 = voids.VoidSale(void1Id, sale1.Id, "Error de digitacion del cajero");
            Check(!rec1.WasAlreadyStored && rec1.RestoredStock && rec1.CashCompensation == "SHIFT_OPEN_OUT" && rec1.CashAmount == 2380,
                "Anulacion en turno abierto restaura stock y compensa efectivo en caja");
            Check(stock.List("TEST-A", false, false)[0].Quantity == 17 && stock.History("TEST-A")[0].Kind == "VOID_RETURN" && stock.History("TEST-A")[0].Delta == 2,
                "Movimiento compensatorio VOID_RETURN restaura exactamente +2 unidades");
            Check(cash.Current().Expected == 10000, "Turno abierto compensa devolucion de efectivo (esperado vuelve a 10000)");
            Check(store.Find(sale1.Id).Fingerprint == fp1, "Venta original y su huella permanecen inmutables en SQLite");

            // Idempotencia y bloqueos de re-anulacion
            var retry1 = voids.VoidSale(void1Id, sale1.Id, "Error de digitacion del cajero");
            Check(retry1.WasAlreadyStored && stock.List("TEST-A", false, false)[0].Quantity == 17 && cash.Current().Expected == 10000,
                "Reintento de anulacion con mismo UUID es idempotente sin duplicar stock ni caja");
            Reject(delegate { voids.VoidSale(void1Id, sale1.Id, "Motivo alterado"); }, "Mismo UUID de anulacion con otro motivo es rechazado");
            Reject(delegate { voids.VoidSale(Guid.NewGuid(), sale1.Id, "Segundo intento de anular"); }, "No permite anular dos veces la misma venta");

            // Venta vigente en el mismo turno + cierre de turno sin diferencia
            var sale2 = new SaleRequest(Guid.NewGuid(), DateTime.UtcNow,
                new[] { new SaleLine(new Product("TEST-A", "Producto ficticio A", 1190), 1) },
                new CashPlan(shift1.ToString("D"), 1190, 0, 0, 1190), localId);
            store.Commit(sale2);
            var sumBeforeClose = cash.Current();
            Check(sumBeforeClose.Expected == 11190, "Efectivo esperado concilia fondo + venta vigente + compensacion anulacion");
            cash.Execute(new CashCommand(Guid.NewGuid(), "CLOSE", shift1, "", "", sumBeforeClose.Expected, ""));
            Check(cash.Get(shift1.ToString("D")).Closed && cash.Get(shift1.ToString("D")).Difference == 0,
                "Corte de turno con venta anulada concilia con diferencia 0");

            // 3. Anular sale2 DESPUES de cerrar turno: no altera corte cerrado, si restaura stock y marca ajuste manual
            var rec2 = voids.VoidSale(Guid.NewGuid(), sale2.Id, "Devolucion posterior al cierre de turno");
            Check(rec2.RestoredStock && rec2.CashCompensation == "SHIFT_CLOSED_MANUAL_ADJUSTMENT" && rec2.CashAmount == 1190,
                "Anular venta de turno cerrado no altera corte historico y registra ajuste manual");
            Check(stock.List("TEST-A", false, false)[0].Quantity == 17, "Stock restaurado tras anular venta de turno cerrado");
            Check(cash.Get(shift1.ToString("D")).Expected == 11190 && cash.Get(shift1.ToString("D")).Difference == 0,
                "Corte cerrado permanece inmutable tras anulacion posterior");

            // 4. Reportes, SimpleVat y CSV excluyen ventas anuladas de totales y las reportan separadas
            var sale3 = new SaleRequest(Guid.NewGuid(), DateTime.UtcNow,
                new[] { new SaleLine(new Product("TEST-A", "Producto ficticio A", 1190), 5) }, null, localId);
            store.Commit(sale3);
            var rep = new SalesReports(path).Query(SalesReports.Today, SalesReports.Today);
            Check(rep.Sales.Count == 1 && rep.Gross == 5950 && rep.Tax == 950 && rep.VoidedCount == 2 && rep.VoidedGross == 3570,
                "Reportes excluye 2 ventas anuladas del total/IVA y las reporta por separado");
            var vatSum = SimpleVat.Build(rep);
            Check(vatSum.Warning.Contains("Ventas anuladas excluidas"), "Advertencia IVA informa ventas anuladas excluidas");
            string csv = Path.Combine(folder, "iva_anuladas.csv");
            SimpleVat.Export(vatSum, csv);
            string csvText = File.ReadAllText(csv);
            Check(csvText.Contains("VentasAnuladasCantidad;2") && csvText.Contains("VentasAnuladasBrutoCLP;3570"),
                "CSV registra cantidad y monto bruto de ventas anuladas");

            // 5. Triggers de inmutabilidad en sale_voids y atomicidad ante fallo de outbox
            using (var db = new Db(path, false, false))
            {
                Reject(delegate { db.Exec("DELETE FROM sale_voids"); }, "Trigger impide borrar anulaciones");
                Reject(delegate { db.Exec("UPDATE sale_voids SET reason='alterado'"); }, "Trigger impide modificar anulaciones");
                db.Exec("CREATE TRIGGER test_void_outbox_fail BEFORE INSERT ON sync_outbox WHEN NEW.type='SALE_VOIDED' BEGIN SELECT RAISE(ABORT,'OUTBOX_FAIL'); END");
            }
            Reject(delegate { voids.VoidSale(Guid.NewGuid(), sale3.Id, "Fallo outbox debe revertir todo"); },
                "Fallo en outbox revierte atomicamente anulacion, stock y caja");
            using (var db = new Db(path, false, false)) db.Exec("DROP TRIGGER test_void_outbox_fail");
            Check(voids.FindBySale(sale3.Id) == null && stock.List("TEST-A", false, false)[0].Quantity == 12,
                "Tras rollback de outbox sale3 sigue vigente y stock sin devolver");

            // 6. RBAC: OPERATOR bloqueado; ADMIN autorizado
            var admin = new AdminService(path);
            admin.Bootstrap("adminlab", "ClaveAdminLab12345");
            admin.SaveUser("cajerolab", "ClaveCajeroLab1234", "OPERATOR", true);
            admin.Login("cajerolab", "ClaveCajeroLab1234");
            Reject(delegate { voids.VoidSale(Guid.NewGuid(), sale3.Id, "Intento cajero"); }, "RBAC: OPERATOR no puede anular ventas");
            admin.Login("adminlab", "ClaveAdminLab12345");
            var rec3 = voids.VoidSale(Guid.NewGuid(), sale3.Id, "Anulacion autorizada por ADMIN");
            Check(rec3.RestoredStock && rec3.CashCompensation == "NONE", "RBAC: ADMIN anula venta sin turno con trazabilidad");

            // 7. Reinicio e integridad completa (incluye outbox SALE_VOIDED y kardex)
            store = new SaleStore(path, false);
            store.CheckIntegrity();
            using (var db = new Db(path, true, false))
                Check(db.ScalarLong("SELECT COUNT(*) FROM sync_outbox WHERE type='SALE_VOIDED'") == 3 &&
                      db.ScalarLong("SELECT COUNT(*) FROM stock_movements WHERE kind='VOID_RETURN'") == 3 &&
                      db.ScalarLong("SELECT COUNT(*) FROM stock_movements WHERE kind='WASTE'") == 1,
                      "Reinicio conserva integridad completa, 3 SALE_VOIDED, 3 VOID_RETURN y 1 WASTE");

            Console.WriteLine("PASS TOTAL " + count);
            return 0;
        }
        catch (Exception e) { Console.Error.WriteLine(e); return 1; }
    }
}
