using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Forms;
using DondeMonin.Alfa01.Domain;
using DondeMonin.Alfa01.Infrastructure;
using DondeMonin.Alfa01.Persistence;
using DondeMonin.Alfa03.UI;
using DondeMonin.Alfa04.Reports;
using DondeMonin.Alfa05.Cash;
using DondeMonin.Alfa083.Reports;
using DondeMonin.Alfa085.Purchases;
using DondeMonin.Alfa086.Sales;
using DondeMonin.Alfa090.Reports;

class TransversalTests
{
    sealed class AutoConfirm : IUserPrompts { public bool Confirm(IWin32Window owner, string message) { return true; } }
    static int count;
    static bool fatal;
    static void Check(bool ok, string name) { if (!ok) throw new Exception("FAIL " + name); count++; Console.WriteLine("PASS " + name); }
    static T Find<T>(Control c, string name) where T : Control { if (c.Name == name) return (T)c; foreach (Control child in c.Controls) { var r = Find<T>(child, name); if (r != null) return r; } return null; }
    static async Task Wait(Func<bool> ready) { var t = Stopwatch.StartNew(); while (!ready() && t.ElapsedMilliseconds < 15000) { if (fatal) throw new Exception("UI critica"); await Task.Delay(20); } if (!ready()) throw new Exception("Timeout Transversal"); }

    static async Task Run(string root)
    {
        string profile = Path.Combine(root, "Perfil");
        Directory.CreateDirectory(profile);
        string dbPath = Path.Combine(profile, "alfa01.sqlite");
        var store = new SaleStore(dbPath, true);
        var cash = new CashService(dbPath);
        var reports = new SalesReports(dbPath);
        var log = new ErrorLog(Path.Combine(profile, "Logs"));

        // 1. Abrir turno y registrar venta con desglose Debito + Credito + Efectivo + Transferencia
        Guid shiftId = Guid.NewGuid();
        cash.Execute(new CashCommand(shiftId, "OPEN", shiftId, "CARRO-SUR", "Operador Lab", 10000, "Apertura lab"));
        var plan = new CashPlan(shiftId.ToString("D"), 1000, 2000, 3000, 500, 2000);
        plan.Validate(6500);
        Check(plan.Card == 5000 && plan.Debit == 2000 && plan.Credit == 3000 && plan.Change == 1000 && plan.HasCardBreakdown,
            "CashPlan 6-arg calcula Card=Debit+Credit y vuelto sobre efectivo");

        var sale1 = new SaleRequest(Guid.NewGuid(), DateTime.UtcNow, new[] { new SaleLine(new Product("TEST-A", "Completo <script>alert(\"xss\")</script>", 6500), 1) }, plan);
        store.Commit(sale1);

        // 2. Venta legado 5-arg (compatibilidad hacia atras sin fila de breakdown)
        var legacyPlan = new CashPlan(shiftId.ToString("D"), 0, 1500, 0, 0);
        Check(!legacyPlan.HasCardBreakdown && legacyPlan.Card == 1500 && legacyPlan.Debit == 0 && legacyPlan.Credit == 0,
            "CashPlan 5-arg conserva compatibilidad sin desglose");
        var sale2 = new SaleRequest(Guid.NewGuid(), DateTime.UtcNow, new[] { new SaleLine(new Product("TEST-B", "Bebida ficticia", 1500), 1) }, legacyPlan);
        store.Commit(sale2);

        // 3. Consultar CashService: Card = 5000 + 1500 = 6500; Debit = 2000; Credit = 3000
        var openSummary = cash.Current();
        Check(openSummary != null && openSummary.Gross == 8000 && openSummary.Cash == 1000 && openSummary.Card == 6500 &&
              openSummary.Debit == 2000 && openSummary.Credit == 3000 && openSummary.Transfer == 500 && openSummary.Expected == 11000,
            "CashService agrega Debit, Credit y Card total en turno abierto");

        // 4. Triggers de inmutabilidad en cash_card_breakdown
        bool blockedUpdate = false, blockedDelete = false;
        using (var db = new Db(dbPath, false, false))
        {
            try { db.Exec("UPDATE cash_card_breakdown SET debit=1 WHERE sale_id=?", sale1.Id.ToString("D")); } catch { blockedUpdate = true; }
            try { db.Exec("DELETE FROM cash_card_breakdown WHERE sale_id=?", sale1.Id.ToString("D")); } catch { blockedDelete = true; }
        }
        Check(blockedUpdate && blockedDelete, "Triggers SQLite impiden UPDATE/DELETE en cash_card_breakdown");

        // 5. Validacion rechaza debit/credit negativos o suma incoherente
        bool badNegative = false;
        try { new CashPlan(shiftId.ToString("D"), 0, -100, 200, 0, 0).Validate(100); } catch (ArgumentException) { badNegative = true; }
        Check(badNegative, "CashPlan rechaza debit/credit negativos");

        // 6. Cerrar turno y verificar persistencia al reabrir CashService
        cash.Execute(new CashCommand(Guid.NewGuid(), "CLOSE", shiftId, "CARRO-SUR", "Operador Lab", 11000, "Cierre exacto"));
        var closedSummary = new CashService(dbPath).Get(shiftId.ToString("D"));
        Check(closedSummary.Closed && closedSummary.Debit == 2000 && closedSummary.Credit == 3000 && closedSummary.Card == 6500 && closedSummary.Difference == 0,
            "Desglose Debito/Credito persiste tras cierre y reapertura");

        // 7. CashForm muestra Debito y Credito en resumen UI
        using (var cf = new CashForm(cash, profile, log, new AutoConfirm()))
        {
            cf.Show();
            await Wait(delegate { return !cf.IsWorking && Find<TextBox>(cf, "CashSummary").Text.Contains("Débito"); });
            string txt = Find<TextBox>(cf, "CashSummary").Text;
            Check(txt.Contains("Débito $ 2.000") && txt.Contains("Crédito $ 3.000"), "CashForm muestra desglose Debito/Credito en UI");
            cf.Close();
        }

        // 8. PaymentForm UI real con Debito + Credito combinados
        using (var pf = new PaymentForm(6000, shiftId.ToString("D")))
        {
            pf.Show();
            Find<NumericUpDown>(pf, "PaymentCash").Value = 1000;
            Find<NumericUpDown>(pf, "PaymentCard").Value = 2500;
            Find<NumericUpDown>(pf, "PaymentCredit").Value = 1500;
            Find<NumericUpDown>(pf, "PaymentTransfer").Value = 1000;
            Find<NumericUpDown>(pf, "PaymentReceived").Value = 2000;
            var btn = Find<Button>(pf, "ConfirmPayments");
            Check(btn.Enabled, "PaymentForm habilita confirmar cuando suma de medios coincide con total");
            btn.PerformClick();
            Check(pf.Plan != null && pf.Plan.Cash == 1000 && pf.Plan.Debit == 2500 && pf.Plan.Credit == 1500 && pf.Plan.Card == 4000 && pf.Plan.Transfer == 1000 && pf.Plan.Change == 1000,
                "PaymentForm genera CashPlan exacto con Debito y Credito separados");
        }

        // 9. Frontera de fecha y fin de mes Chile (America/Santiago DST -03:00) vs UTC
        // 2026-11-01T02:30:00Z = 2026-10-31 23:30:00 -03:00 (pertenece a OCTUBRE)
        // 2026-11-01T03:05:00Z = 2026-11-01 00:05:00 -03:00 (pertenece a NOVIEMBRE)
        var octEdgeUtc = new DateTime(2026, 11, 1, 2, 30, 0, DateTimeKind.Utc);
        var novEdgeUtc = new DateTime(2026, 11, 1, 3, 5, 0, DateTimeKind.Utc);
        var saleOct = new SaleRequest(Guid.NewGuid(), octEdgeUtc, new[] { new SaleLine(new Product("TEST-A", "Borde Octubre", 1190), 1) });
        var saleNov = new SaleRequest(Guid.NewGuid(), novEdgeUtc, new[] { new SaleLine(new Product("TEST-A", "Borde Noviembre", 2380), 1) });
        store.Commit(saleOct);
        store.Commit(saleNov);
        var repOct = reports.Query(new DateTime(2026, 10, 1), new DateTime(2026, 10, 31));
        var repNov = reports.Query(new DateTime(2026, 11, 1), new DateTime(2026, 11, 30));
        bool octHasOct = repOct.Sales.Exists(delegate (ReportSale s) { return s.Id == saleOct.Id; });
        bool octHasNov = repOct.Sales.Exists(delegate (ReportSale s) { return s.Id == saleNov.Id; });
        bool novHasOct = repNov.Sales.Exists(delegate (ReportSale s) { return s.Id == saleOct.Id; });
        bool novHasNov = repNov.Sales.Exists(delegate (ReportSale s) { return s.Id == saleNov.Id; });
        Check(octHasOct && !octHasNov && !novHasOct && novHasNov,
            "Frontera medianoche/fin de mes Chile clasifica 02:30Z en octubre y 03:05Z en noviembre");

        // 10. Exportacion HTML autocontenida con ventas anuladas, compras locales y escape XSS
        var purchaseSvc = new PurchaseService(dbPath);
        purchaseSvc.Register(new PurchaseInput
        {
            LocalCode = "CARRO-SUR", SupplierId = "76000001-0", SupplierName = "Proveedor <img src=x onerror='bad'>",
            DocType = "FACTURA_AFECTA", Folio = "F-9001",
            IssueDate = SalesReports.Today.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture),
            TaxPeriod = SalesReports.Today.ToString("yyyy-MM", System.Globalization.CultureInfo.InvariantCulture),
            Net = 10000, Vat = 1900, Total = 11900, EvidenceRef = "lab-ref-01"
        });
        var voidSvc = new SaleVoidService(dbPath);
        voidSvc.VoidSale(Guid.NewGuid(), sale2.Id, "Anulacion demo <script>x</script>");

        var todayRep = reports.Query(SalesReports.Today, SalesReports.Today);
        var todayVat = SimpleVat.Build(todayRep, purchaseSvc.Query(SalesReports.Today, SalesReports.Today));
        string htmlPath = Path.Combine(profile, "resumen-demo.html");
        ShareableReport.ExportHtml(todayVat, todayRep, cash.History(), htmlPath);
        Check(File.Exists(htmlPath), "ShareableReport genera archivo HTML local");
        string html = File.ReadAllText(htmlPath);
        Check(html.Contains("<!doctype html>") && html.Contains("@media print") && html.Contains("NO DETERMINADO") &&
              html.Contains("CARRO-SUR") && html.Contains("$ 2.000") && html.Contains("$ 3.000") &&
              html.Contains("Ventas anuladas") && html.Contains("Compras locales"),
            "HTML incluye resumen ejecutivo, cortes Debito/Credito, anuladas, compras y NO DETERMINADO");
        Check(!html.Contains("<script>") && !html.Contains("<img ") && html.Contains("&lt;script&gt;") && html.Contains("&lt;img "),
            "ShareableReport escapa payloads XSS/HTML en productos, proveedores y motivos");

        // 11. Rechaza sobrescribir HTML existente
        bool blockedOverwrite = false;
        try { ShareableReport.ExportHtml(todayVat, todayRep, cash.History(), htmlPath); } catch (IOException) { blockedOverwrite = true; }
        Check(blockedOverwrite, "ShareableReport rechaza sobrescribir archivo HTML existente");

        // 12. ReportsForm habilita boton Exportar HTML
        using (var rf = new ReportsForm(reports, profile, log, true))
        {
            rf.AttachCash(cash);
            rf.Show();
            await Wait(delegate { return !rf.IsWorking && Find<Button>(rf, "ReportExportHtml").Enabled; });
            Check(Find<Button>(rf, "ReportExportHtml").Enabled, "ReportsForm expone y habilita boton Exportar HTML");
            rf.Close();
        }

        Check(!fatal, "Sin accesos cruzados, NullReference u objetos desechados");
        Console.WriteLine("PASS TOTAL " + count);
    }

    [STAThread]
    static int Main(string[] args)
    {
        string root = args[0]; Directory.CreateDirectory(root);
        Control.CheckForIllegalCrossThreadCalls = true;
        System.Globalization.CultureInfo.DefaultThreadCurrentCulture = System.Globalization.CultureInfo.GetCultureInfo("es-CL");
        AppDomain.CurrentDomain.FirstChanceException += delegate (object s, System.Runtime.ExceptionServices.FirstChanceExceptionEventArgs e) { if (e.Exception is NullReferenceException || e.Exception is ObjectDisposedException) fatal = true; };
        Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false);
        int code = 1;
        EventHandler start = null;
        start = async delegate { Application.Idle -= start; try { await Run(root); code = 0; } catch (Exception e) { Console.Error.WriteLine(e); } finally { Application.ExitThread(); } };
        Application.Idle += start; Application.Run(new ApplicationContext());
        return code;
    }
}
