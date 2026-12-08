using System;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Forms;
using DondeMonin.Alfa01.Domain;
using DondeMonin.Alfa01.Infrastructure;
using DondeMonin.Alfa01.Persistence;
using DondeMonin.Alfa03.UI;
using DondeMonin.Alfa04.Reports;
using DondeMonin.Alfa07.Admin;
using DondeMonin.Alfa085.Purchases;
using DondeMonin.Alfa086.Sales;
using DondeMonin.Alfa092.Reports;

class VatControlTests
{
    static int count;
    const string AdminPass = "Admin-IVA-Ficticio-92";
    const string OperPass = "Oper-IVA-Ficticio-92";

    static void Check(bool ok, string name)
    {
        if (!ok) throw new Exception("FAIL " + name);
        count++;
        Console.WriteLine("PASS " + name);
    }

    static void Reject<TEx>(Action act, string name) where TEx : Exception
    {
        bool caught = false;
        try { act(); }
        catch (TEx) { caught = true; }
        Check(caught, name);
    }

    static T Find<T>(Control c, string name) where T : Control
    {
        if (c.Name == name) return (T)c;
        foreach (Control ch in c.Controls) { var r = Find<T>(ch, name); if (r != null) return r; }
        return null;
    }

    static async Task Wait(Func<bool> ready)
    {
        var sw = Stopwatch.StartNew();
        while (!ready() && sw.ElapsedMilliseconds < 15000) await Task.Delay(20);
        if (!ready()) throw new Exception("Timeout esperando ReportsForm IVA");
    }

    static async Task Run(string root)
    {
        if (Directory.Exists(root)) throw new Exception("Carpeta de prueba ya existe");
        Directory.CreateDirectory(root);
        string profile = Path.Combine(root, "Perfil");
        Directory.CreateDirectory(profile);
        string dbPath = Path.Combine(profile, "alfa01.sqlite");

        // Caso 1: formula exacta en enteros CLP (nunca float)
        var s1000 = VatFormula.CalculatePerSale(1000);
        Check(s1000.Net == 840 && s1000.Vat == 160 && s1000.Net + s1000.Vat == 1000, "Caso 1a: venta $1.000 -> neto $840, IVA $160");
        var s2500 = VatFormula.CalculatePerSale(2500);
        Check(s2500.Net == 2101 && s2500.Vat == 399 && s2500.Net + s2500.Vat == 2500, "Caso 1b: venta $2.500 -> neto $2.101, IVA $399");

        var store = new SaleStore(dbPath, true);
        var vatSvc = new VatControlService(dbPath);
        var purchSvc = new PurchaseService(dbPath);
        var voidSvc = new SaleVoidService(dbPath);
        var admin = new AdminService(dbPath);

        // Guardar ventas caso 1 en enero 2026 (hora Chile)
        var janMidUtc = new DateTime(2026, 1, 15, 16, 0, 0, DateTimeKind.Utc);
        var sale1Id = Guid.NewGuid();
        var sale2Id = Guid.NewGuid();
        store.Commit(new SaleRequest(sale1Id, janMidUtc, new[] { new SaleLine(new Product("TEST-A", "Completo ficticio", 1000), 1) }));
        store.Commit(new SaleRequest(sale2Id, janMidUtc.AddMinutes(5), new[] { new SaleLine(new Product("TEST-C", "Churrasco ficticio", 2500), 1) }));

        // Snapshot inmutable guardado por venta al confirmar
        using (var db = new Db(dbPath, false, false))
        {
            Check(db.ScalarLong("SELECT vat FROM sale_vat_snapshot WHERE sale_id=?", sale1Id.ToString("D")) == 160, "Snapshot inmutable guarda IVA $160 para venta $1.000");
            Check(db.ScalarLong("SELECT vat FROM sale_vat_snapshot WHERE sale_id=?", sale2Id.ToString("D")) == 399, "Snapshot inmutable guarda IVA $399 para venta $2.500");
            Reject<Exception>(delegate { db.Exec("UPDATE sale_vat_snapshot SET vat=0 WHERE sale_id=?", sale1Id.ToString("D")); }, "Trigger impide modificar sale_vat_snapshot");
            Reject<Exception>(delegate { db.Exec("DELETE FROM sale_vat_snapshot WHERE sale_id=?", sale1Id.ToString("D")); }, "Trigger impide borrar sale_vat_snapshot");
        }

        var jan = vatSvc.QueryMonth(2026, 1);
        Check(jan.MonthSales == 3500 && jan.SalesDebitVat == 559 && jan.EstimatedPayable == 559, "Enero 2026 suma IVA $160 + $399 = $559");

        // Caso 2: venta anulada el mismo dia se excluye del debito IVA
        var voidSaleId = Guid.NewGuid();
        store.Commit(new SaleRequest(voidSaleId, janMidUtc.AddMinutes(10), new[] { new SaleLine(new Product("TEST-C", "Venta anulada", 5000), 1) }));
        Check(vatSvc.QueryMonth(2026, 1).SalesDebitVat == 559 + 798, "Antes de anular venta $5.000 suma IVA $798");
        voidSvc.VoidSale(Guid.NewGuid(), voidSaleId, "Error de digitacion prueba laboratorio");
        var janAfterVoid = vatSvc.QueryMonth(2026, 1);
        Check(janAfterVoid.SalesDebitVat == 559 && janAfterVoid.VoidedSalesCount == 1 && janAfterVoid.ValidSalesCount == 2, "Caso 2: venta anulada queda fuera del debito IVA del mes");

        // Caso 3: venta el dia 31 de enero a las 23:30 hora Chile (en verano CLST UTC-3 -> 01 feb 02:30 UTC)
        // pertenece a ENERO, no a FEBRERO
        var jan31LateUtc = new DateTime(2026, 2, 1, 2, 30, 0, DateTimeKind.Utc);
        store.Commit(new SaleRequest(Guid.NewGuid(), jan31LateUtc, new[] { new SaleLine(new Product("TEST-C", "Venta cierre mes", 1000), 1) }));
        var janBoundary = vatSvc.QueryMonth(2026, 1);
        var febBoundary = vatSvc.QueryMonth(2026, 2);
        Check(janBoundary.SalesDebitVat == 559 + 160 && febBoundary.SalesDebitVat == 0, "Caso 3: venta 31-ene 23:30 Chile (01-feb 02:30 UTC) cuenta en enero y no en febrero");

        // Caso 4: mes con debito $100.000 y credito facturas $30.000 -> a pagar $70.000
        // 625 ventas de $1.000 -> IVA exacto 625 * 160 = $100.000 (o 1 venta de $626.316 -> round(626316*100/119)=526316 -> IVA=100.000 exacto)
        Check(VatFormula.CalculatePerSale(626316).Vat == 100000, "Verificacion monto exacto $626.316 -> IVA $100.000");
        var marUtc = new DateTime(2026, 3, 10, 15, 0, 0, DateTimeKind.Utc);
        store.Commit(new SaleRequest(Guid.NewGuid(), marUtc, new[] { new SaleLine(new Product("TEST-A", "Lote marzo", 626316), 1) }));
        purchSvc.Register(new PurchaseInput
        {
            LocalCode = "NEGOCIO_GENERAL", SupplierId = "76111222-3", SupplierName = "Distribuidora Ficticia",
            DocType = "FACTURA_AFECTA", Folio = "F-3001", IssueDate = "2026-03-11", TaxPeriod = "2026-03",
            Net = 157895, Vat = 30000, Total = 187895, EvidenceRef = "FACTURA-LAB-3001"
        });
        var mar = vatSvc.QueryMonth(2026, 3);
        Check(mar.SalesDebitVat == 100000 && mar.PurchasesCreditVat == 30000 && mar.EstimatedPayable == 70000 && mar.NextRemnant == 0, "Caso 4: debito $100.000 - credito $30.000 -> a pagar $70.000");

        // Caso 6: gasto con BOLETA $10.000 suma a costos sin factura y NO cambia IVA a pagar
        purchSvc.Register(new PurchaseInput
        {
            LocalCode = "NEGOCIO_GENERAL", SupplierId = "76222333-4", SupplierName = "Almacen Boleta",
            DocType = "BOLETA", Folio = "B-1001", IssueDate = "2026-03-12", TaxPeriod = "2026-03",
            Net = 10000, Vat = 0, Total = 10000, EvidenceRef = "BOLETA-LAB-1001"
        });
        var marAfterBoleta = vatSvc.QueryMonth(2026, 3);
        Check(marAfterBoleta.EstimatedPayable == 70000 && marAfterBoleta.PurchasesCreditVat == 30000 && marAfterBoleta.CostsWithoutCredit == 10000 && marAfterBoleta.NoCreditDocsCount == 1, "Caso 6: gasto BOLETA $10.000 va a costos y no reduce IVA a pagar");

        // Caso 5: mes con debito $20.000 y credito $50.000 -> a pagar $0 y remanente $30.000 para mes siguiente
        // $125.263 -> round(125263*100/119) = 105263 -> IVA = 20.000 exacto
        Check(VatFormula.CalculatePerSale(125263).Vat == 20000, "Verificacion monto exacto $125.263 -> IVA $20.000");
        var aprUtc = new DateTime(2026, 4, 10, 15, 0, 0, DateTimeKind.Utc);
        store.Commit(new SaleRequest(Guid.NewGuid(), aprUtc, new[] { new SaleLine(new Product("TEST-A", "Lote abril", 125263), 1) }));
        purchSvc.Register(new PurchaseInput
        {
            LocalCode = "NEGOCIO_GENERAL", SupplierId = "76333444-5", SupplierName = "Insumos Abril",
            DocType = "FACTURA_AFECTA", Folio = "F-4001", IssueDate = "2026-04-12", TaxPeriod = "2026-04",
            Net = 263158, Vat = 50000, Total = 313158, EvidenceRef = "FACTURA-LAB-4001"
        });
        var apr = vatSvc.QueryMonth(2026, 4);
        Check(apr.SalesDebitVat == 20000 && apr.PurchasesCreditVat == 50000 && apr.EstimatedPayable == 0 && apr.NextRemnant == 30000, "Caso 5a: debito $20.000 y credito $50.000 -> a pagar $0 y remanente $30.000");

        // Arrastre automatico del remanente de abril ($30.000) a mayo (venta con IVA $50.000 -> paga $20.000)
        // $313.158 -> round(313158*100/119) = 263158 -> IVA = 50.000 exacto
        Check(VatFormula.CalculatePerSale(313158).Vat == 50000, "Verificacion monto exacto $313.158 -> IVA $50.000");
        var mayUtc = new DateTime(2026, 5, 5, 15, 0, 0, DateTimeKind.Utc);
        store.Commit(new SaleRequest(Guid.NewGuid(), mayUtc, new[] { new SaleLine(new Product("TEST-A", "Lote mayo", 313158), 1) }));
        var may = vatSvc.QueryMonth(2026, 5);
        Check(may.PreviousRemnant == 30000 && may.SalesDebitVat == 50000 && may.EstimatedPayable == 20000 && may.NextRemnant == 0, "Caso 5b: remanente $30.000 se descuenta automaticamente el mes siguiente");

        // Vencimiento dia 20 del mes siguiente y aviso F29
        Check(apr.DueDate == new DateTime(2026, 5, 20) && apr.DueLabel.Contains("20 de mayo"), "Fecha limite F29 de abril es el 20 de mayo");
        Check(apr.Disclaimer.Contains("Pro Pyme General") && apr.Disclaimer.Contains("F29"), "Aviso legal obligatorio F29 presente");

        // UI SimpleVatView muestra tarjetas claras en espanol
        var log = new ErrorLog(Path.Combine(profile, "Logs"));
        using (var form = new ReportsForm(new SalesReports(dbPath), profile, log, true))
        {
            form.Show();
            await Wait(delegate { var d = Find<Label>(form, "VatCtrlDisclaimer"); return !form.IsWorking && d != null && d.Text.Length > 0; });
            var payLbl = Find<Label>(form, "VatCtrlPayable");
            var dueLbl = Find<Label>(form, "VatCtrlDue");
            var discLbl = Find<Label>(form, "VatCtrlDisclaimer");
            var localBox = Find<TextBox>(form, "PurchaseLocal");
            Check(payLbl != null && dueLbl != null && discLbl != null, "Controles visuales de Control IVA Pro Pyme presentes");
            Check(discLbl.Text.Contains("Pro Pyme General") && discLbl.Text.Contains("F29"), "Disclaimer visible en SimpleVatView");
            Check(localBox != null && localBox.Text == "NEGOCIO_GENERAL", "Local por defecto en Compras es NEGOCIO_GENERAL");
            form.Close();
        }

        // Caso 7: permisos por rol (OPERATOR / cajero NO accede a IVA, compras ni anulacion)
        admin.Bootstrap("donmarco", AdminPass);
        admin.SaveUser("cajero1", OperPass, "OPERATOR", true);
        admin.Login("cajero1", OperPass);
        Check(Access.Role(dbPath) == "OPERATOR", "Sesion activa como cajero (OPERATOR)");
        Reject<UnauthorizedAccessException>(delegate { vatSvc.QueryMonth(2026, 3); }, "Caso 7a: cajero (OPERATOR) no puede consultar IVA");
        Reject<UnauthorizedAccessException>(delegate { vatSvc.SavePreviousRemnant("2026-06", 1000, "No autorizado"); }, "Caso 7b: cajero no puede editar remanente IVA");
        Reject<UnauthorizedAccessException>(delegate { voidSvc.VoidSale(Guid.NewGuid(), sale1Id, "Intento cajero"); }, "Caso 7c: cajero no puede anular ventas");
        Reject<UnauthorizedAccessException>(delegate {
            purchSvc.Register(new PurchaseInput {
                LocalCode = "NEGOCIO_GENERAL", SupplierId = "76999888-1", SupplierName = "No autorizado",
                DocType = "FACTURA_AFECTA", Folio = "F-999", IssueDate = "2026-03-15", TaxPeriod = "2026-03",
                Net = 1000, Vat = 190, Total = 1190, EvidenceRef = "REF"
            });
        }, "Caso 7d: cajero no puede registrar compras");

        // Admin si puede consultar IVA
        admin.Login("donmarco", AdminPass);
        Check(vatSvc.QueryMonth(2026, 3).EstimatedPayable == 70000, "Caso 7e: ADMIN (Don Marco) consulta IVA sin bloqueo");

        store.CheckIntegrity();
        Check(true, "Integridad SQLite tras suite completa VatControlTests");
        Console.WriteLine("PASS TOTAL " + count);
    }

    [STAThread]
    static int Main(string[] args)
    {
        string root = args[0];
        Control.CheckForIllegalCrossThreadCalls = true;
        System.Globalization.CultureInfo.DefaultThreadCurrentCulture = System.Globalization.CultureInfo.GetCultureInfo("es-CL");
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        int code = 1;
        EventHandler start = null;
        start = async delegate
        {
            Application.Idle -= start;
            try { await Run(root); code = 0; }
            catch (Exception e) { Console.Error.WriteLine(e); }
            finally { Application.ExitThread(); }
        };
        Application.Idle += start;
        Application.Run(new ApplicationContext());
        return code;
    }
}
