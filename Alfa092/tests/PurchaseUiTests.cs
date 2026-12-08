using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Forms;
using DondeMonin.Alfa01.Application;
using DondeMonin.Alfa01.Domain;
using DondeMonin.Alfa01.Infrastructure;
using DondeMonin.Alfa01.Persistence;
using DondeMonin.Alfa01.Recovery;
using DondeMonin.Alfa03.Catalog;
using DondeMonin.Alfa03.UI;
using DondeMonin.Alfa04.Reports;
using DondeMonin.Alfa083.Reports;

class PurchaseUiTests
{
    static int count;
    static bool fatal;
    static void Check(bool ok, string name) { if (!ok) throw new Exception("FAIL " + name); count++; Console.WriteLine("PASS " + name); }
    static T Find<T>(Control c, string name) where T : Control { if (c.Name == name) return (T)c; foreach (Control child in c.Controls) { var r = Find<T>(child, name); if (r != null) return r; } return null; }
    static async Task Wait(Func<bool> ready) { var t = Stopwatch.StartNew(); while (!ready() && t.ElapsedMilliseconds < 15000) { if (fatal) throw new Exception("UI critica"); await Task.Delay(20); } if (!ready()) throw new Exception("Timeout PurchaseUI"); }

    static async Task Run(string root)
    {
        string profile = Path.Combine(root, "Perfil");
        Directory.CreateDirectory(profile);
        string path = Path.Combine(profile, "alfa01.sqlite");
        var raw = ProfileData.Open(profile, true);
        TaxAdministration.ClassifyFuture(path, "TEST-C", "AFECTA", "Ejemplo UI compras");
        raw.Commit(new SaleRequest(Guid.NewGuid(), DateTime.UtcNow, new[] { new SaleLine(new Product("TEST-C", "Ficticio", 23800), 1) }));
        var store = new CatalogSalesStore(raw);
        var log = new ErrorLog(Path.Combine(profile, "Logs"));
        var checkout = new Checkout(store, new IntentJournal(profile), log);

        using (var main = new MainForm(store, checkout, new SqliteBackup(path), profile, log) { ReportsService = new SalesReports(path) })
        {
            main.Show();
            await Wait(delegate { return Find<Button>(main, "RefreshHistory").Enabled; });
            var nav = Find<TableLayoutPanel>(main, "ModuleNavigation");
            Check(nav != null && nav.Controls.Count == 7, "Navegacion principal conserva exactamente 7 modulos (sin pestana principal Compras)");

            Find<Button>(main, "VatModule").PerformClick();
            var form = Find<ReportsForm>(main, "VatView");
            await Wait(delegate { return !form.IsWorking; });
            var regBtn = Find<Button>(form, "RegisterPurchase");
            Check(regBtn != null && Find<DataGridView>(form, "PurchasesGrid") != null,
                "Subpestana administrativa de compras integrada dentro de IVA (F9)");

            // Navegar a la subpestana Compras y respaldo (admin) como un usuario real (PerformClick requiere pestana visible)
            TabPage purchasesPage = null;
            for (Control p = regBtn.Parent; p != null; p = p.Parent) if (p is TabPage) { purchasesPage = (TabPage)p; break; }
            ((TabControl)purchasesPage.Parent).SelectedTab = purchasesPage;
            await Wait(delegate { return regBtn.Visible; });

            // Registrar compra ficticia desde controles reales de UI
            Find<TextBox>(form, "PurchaseLocal").Text = "CarroNorte";
            Find<TextBox>(form, "PurchaseSupplierId").Text = "PROV-UI1";
            Find<TextBox>(form, "PurchaseSupplierName").Text = "Proveedor UI Ficticio";
            Find<TextBox>(form, "PurchaseFolio").Text = "UI-101";
            Find<NumericUpDown>(form, "PurchaseNet").Value = 10000;
            Find<NumericUpDown>(form, "PurchaseVat").Value = 1900;
            Find<NumericUpDown>(form, "PurchaseTotal").Value = 11900;
            regBtn.PerformClick();
            await Wait(delegate { return !form.IsWorking && Find<DataGridView>(form, "PurchasesGrid").Rows.Count == 1; });

            Check(Find<Label>(form, "SimpleVatValue2").Text.Contains("NO DETERMINADO") && Find<Label>(form, "SimpleVatValue2").Text.Contains("por revisar"),
                "Compra registrada desde UI no acredita credito antes de revision documental");
            Check(Find<Label>(form, "SimpleVatValue3").Text == "NO DETERMINADO",
                "IVA aproximado a pagar permanece NO DETERMINADO");

            // Seleccionar compra y aplicar revision VALIDADO_CON_RESPALDO desde UI
            var grid = Find<DataGridView>(form, "PurchasesGrid");
            grid.CurrentCell = grid.Rows[0].Cells[0];
            Find<ComboBox>(form, "ReviewStatus").SelectedItem = "VALIDADO_CON_RESPALDO";
            Find<TextBox>(form, "ReviewEvidence").Text = "ARCHIVADOR-UI-01";
            Find<TextBox>(form, "ReviewNote").Text = "Factura verificada en laboratorio";
            Find<Button>(form, "ApplyPurchaseReview").PerformClick();
            await Wait(delegate { return !form.IsWorking && Find<Label>(form, "SimpleVatValue2").Text.Contains("1.900"); });

            Check(Find<Label>(form, "SimpleVatValue2").Text.Contains("1.900") && Find<Label>(form, "SimpleVatValue3").Text == "NO DETERMINADO",
                "Tras validar con respaldo muestra credito respaldo lab y mantiene pago SII NO DETERMINADO");
            Check(Find<Label>(form, "SimpleVatPurchasesNote").Text.Contains("1.900") && Find<Label>(form, "SimpleVatPurchasesNote").Text.Contains("Referencia administrativa"),
                "Nota administrativa muestra referencia neta separada sin prometer F29");
            main.Close();
        }

        // Reabrir formulario nuevo y comprobar persistencia SQLite tras reinicio
        using (var reopened = new ReportsForm(new SalesReports(path), profile, log, true))
        {
            reopened.Show();
            await Wait(delegate { return !reopened.IsWorking && Find<DataGridView>(reopened, "PurchasesGrid").Rows.Count == 1; });
            Check(Find<DataGridView>(reopened, "PurchasesGrid").Rows.Count == 1 && Find<Label>(reopened, "SimpleVatValue2").Text.Contains("1.900"),
                "Reabrir IVA conserva compra validada y resumen desde SQLite");
            reopened.Close();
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
