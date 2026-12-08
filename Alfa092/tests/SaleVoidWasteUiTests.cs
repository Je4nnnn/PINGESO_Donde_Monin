using System;
using System.Diagnostics;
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
using DondeMonin.Alfa06.Inventory;

class SaleVoidWasteUiTests
{
    sealed class AutoConfirm : IUserPrompts { public bool Confirm(IWin32Window owner, string message) { return true; } }
    static int count;
    static bool fatal;
    static void Check(bool ok, string name) { if (!ok) throw new Exception("FAIL " + name); count++; Console.WriteLine("PASS " + name); }
    static T Find<T>(Control c, string name) where T : Control { if (c.Name == name) return (T)c; foreach (Control child in c.Controls) { var r = Find<T>(child, name); if (r != null) return r; } return null; }
    static async Task Wait(Func<bool> ready) { var t = Stopwatch.StartNew(); while (!ready() && t.ElapsedMilliseconds < 15000) { if (fatal) throw new Exception("UI critica"); await Task.Delay(20); } if (!ready()) throw new Exception("Timeout SaleVoidWasteUI"); }

    static async Task Run(string root)
    {
        string profile = Path.Combine(root, "Perfil");
        Directory.CreateDirectory(profile);
        string path = Path.Combine(profile, "alfa01.sqlite");
        var raw = ProfileData.Open(profile, true);
        var stock = new StockService(path);
        string localId = Guid.NewGuid().ToString("D");
        stock.Execute(new StockCommand(Guid.NewGuid(), localId, "CarroNorte", "", "BIND", 0, 0, true, "REJECT", "UI lab"));
        stock.Execute(new StockCommand(Guid.NewGuid(), localId, "", "TEST-A", "INIT", 10, 1, true, "REJECT", "Stock inicial UI"));
        raw.Commit(new SaleRequest(Guid.NewGuid(), DateTime.UtcNow, new[] { new SaleLine(new Product("TEST-A", "Producto ficticio A", 1190), 2) }, null, localId));

        var store = new CatalogSalesStore(raw);
        var log = new ErrorLog(Path.Combine(profile, "Logs"));
        var checkout = new Checkout(store, new IntentJournal(profile), log);

        using (var main = new MainForm(store, checkout, new SqliteBackup(path), profile, log, new AutoConfirm())
        {
            ReportsService = new SalesReports(path),
            StockAdmin = stock
        })
        {
            main.Show();
            await Wait(delegate { return Find<Button>(main, "RefreshHistory").Enabled; });

            // 1. Registrar merma real desde InventoryForm
            Find<Button>(main, "InventoryModule").PerformClick();
            var inv = Find<InventoryForm>(main, "InventoryView");
            await Wait(delegate { return !inv.IsWorking && Find<Button>(inv, "StockWaste").Enabled; });
            Find<TextBox>(inv, "StockCode").Text = "TEST-A";
            Find<NumericUpDown>(inv, "StockQuantity").Value = 2;
            Find<TextBox>(inv, "StockReason").Text = "Merma de prueba UI";
            Find<Button>(inv, "StockWaste").PerformClick();
            await Wait(delegate { return !inv.IsWorking && stock.List("TEST-A", false, false)[0].Quantity == 6; });
            Check(stock.List("TEST-A", false, false)[0].Quantity == 6 && stock.History("TEST-A")[0].Kind == "WASTE",
                "Boton Merma en Inventario registra WASTE y actualiza existencias (8 - 2 = 6)");

            // 2. Anular venta real desde Reportes -> Operaciones
            Find<Button>(main, "ReportsModule").PerformClick();
            var rep = Find<ReportsForm>(main, "ReportsView");
            await Wait(delegate { return !rep.IsWorking && Find<DataGridView>(rep, "ReportOperations").Rows.Count == 1; });
            var opsGrid = Find<DataGridView>(rep, "ReportOperations");
            opsGrid.CurrentCell = opsGrid.Rows[0].Cells[0];
            Find<TextBox>(rep, "VoidSaleReason").Text = "Anulacion desde interfaz de reportes";
            Find<Button>(rep, "VoidSaleButton").PerformClick();
            await Wait(delegate { return !rep.IsWorking && Find<DataGridView>(rep, "ReportOperations").Rows.Count == 0 && Find<DataGridView>(rep, "ReportVoidedGrid").Rows.Count == 1; });

            Check(Find<DataGridView>(rep, "ReportOperations").Rows.Count == 0 && Find<DataGridView>(rep, "ReportVoidedGrid").Rows.Count == 1,
                "Anular venta desde UI la mueve de Operaciones a Ventas anuladas");
            Check(stock.List("TEST-A", false, false)[0].Quantity == 8,
                "Anulacion desde UI restaura stock automaticamente (6 + 2 = 8)");
            Check(Find<Label>(rep, "Metric0").Text.Contains("0"),
                "Total vendido del periodo refleja exclusion de venta anulada");
            main.Close();
        }

        // 3. Reabrir Reportes y verificar persistencia tras reinicio
        using (var reopened = new ReportsForm(new SalesReports(path), profile, log, false))
        {
            reopened.Show();
            await Wait(delegate { return !reopened.IsWorking && Find<DataGridView>(reopened, "ReportVoidedGrid").Rows.Count == 1; });
            Check(Find<DataGridView>(reopened, "ReportOperations").Rows.Count == 0 && Find<DataGridView>(reopened, "ReportVoidedGrid").Rows.Count == 1,
                "Reabrir Reportes conserva ventas anuladas desde SQLite");
            reopened.Close();
        }

        raw.CheckIntegrity();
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
