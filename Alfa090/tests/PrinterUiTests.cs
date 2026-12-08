using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Forms;
using DondeMonin.Alfa01.Domain;
using DondeMonin.Alfa01.Infrastructure;
using DondeMonin.Alfa01.Persistence;
using DondeMonin.Alfa03.UI;
using DondeMonin.Alfa05.Cash;
using DondeMonin.Alfa07.Admin;
using DondeMonin.Alfa090.Printing;

class PrinterUiTests
{
    sealed class AutoConfirm : IUserPrompts { public bool Confirm(IWin32Window owner, string message) { return true; } }
    static int count;
    static bool fatal;
    static void Check(bool ok, string name) { if (!ok) throw new Exception("FAIL " + name); count++; Console.WriteLine("PASS " + name); }
    static T Find<T>(Control c, string name) where T : Control { if (c.Name == name) return (T)c; foreach (Control child in c.Controls) { var r = Find<T>(child, name); if (r != null) return r; } return null; }
    static async Task Wait(Func<bool> ready) { var t = Stopwatch.StartNew(); while (!ready() && t.ElapsedMilliseconds < 15000) { if (fatal) throw new Exception("UI critica"); await Task.Delay(20); } if (!ready()) throw new Exception("Timeout PrinterUiTests"); }

    static bool ContainsSeq(byte[] data, params byte[] seq)
    {
        for (int i = 0; i <= data.Length - seq.Length; i++)
        {
            bool match = true;
            for (int j = 0; j < seq.Length; j++) if (data[i + j] != seq[j]) { match = false; break; }
            if (match) return true;
        }
        return false;
    }

    static async Task Run(string root)
    {
        string profile = Path.Combine(root, "Perfil");
        Directory.CreateDirectory(profile);
        string dbPath = Path.Combine(profile, "alfa01.sqlite");
        var store = new SaleStore(dbPath, true);
        var admin = new AdminService(dbPath);
        var printer = new PrinterService(dbPath, profile);
        var log = new ErrorLog(Path.Combine(profile, "Logs"));

        // 1. Formato 80mm (48 cols) y 58mm (32 cols) + ESC/POS Xprinter XP-80U
        var cfg = new PrinterConfig
        {
            Enabled = true, Mode = "FILE_PREVIEW", PaperColumns = 48,
            HeaderLine1 = "DONDE MONIN", HeaderLine2 = "CARRO NORTE - LABORATORIO",
            FooterLine = "Gracias por preferirnos!", AutoPrint = true, AutoCut = true, OpenDrawerOnCash = true
        };
        var sample = ReceiptData.SampleTest("CarroNorte");
        string txt48 = ReceiptFormatter.FormatText(sample, cfg);
        Check(txt48.Contains("DONDE MONIN") && txt48.Contains("NO VALIDO COMO BOLETA SII") &&
              txt48.Contains("Tarjeta Debito") && txt48.Contains("Tarjeta Credito") &&
              txt48.Contains("Efectivo aplicado") && txt48.Contains("Vuelto") && txt48.Contains("4.570"),
            "Formato 80mm incluye encabezado, aviso no SII, total CLP y desglose Efectivo/Debito/Credito/Vuelto");

        byte[] rawCutDrawer = ReceiptFormatter.BuildEscPos(sample, cfg);
        Check(rawCutDrawer.Length > 100 && rawCutDrawer[0] == 0x1B && rawCutDrawer[1] == 0x40,
            "Stream ESC/POS inicia con ESC @ (reset Xprinter XP-80U)");
        Check(ContainsSeq(rawCutDrawer, 0x1D, 0x56, 0x42, 0x00),
            "Stream ESC/POS incluye corte automatico parcial GS V 66 0");
        Check(ContainsSeq(rawCutDrawer, 0x1B, 0x70, 0x00, 0x19, 0xFA),
            "Stream ESC/POS incluye pulso cajon RJ11 cuando hay efectivo y OpenDrawerOnCash=true");

        sample.IsReprint = true;
        cfg.AutoCut = false;
        byte[] rawReprintNoCut = ReceiptFormatter.BuildEscPos(sample, cfg);
        Check(!ContainsSeq(rawReprintNoCut, 0x1D, 0x56, 0x42, 0x00) && !ContainsSeq(rawReprintNoCut, 0x1B, 0x70, 0x00, 0x19, 0xFA),
            "Reimpresion sin corte omite GS V y nunca dispara pulso de cajon RJ11");

        cfg.PaperColumns = 32;
        string txt32 = ReceiptFormatter.FormatText(sample, cfg);
        Check(txt32.Contains("*** REIMPRESION ***") && txt32.Contains("DONDE MONIN"),
            "Formato 58mm (32 columnas) marca REIMPRESION correctamente");

        // 2. Persistencia SQLite y RBAC de configuracion de impresora
        admin.Bootstrap("adminlab", "ClaveAdminLab12345");
        admin.SaveUser("operlab", "ClaveOperLab12345", "OPERATOR", true);
        admin.Login("operlab", "ClaveOperLab12345");
        bool deniedOper = false;
        try { printer.Save(new PrinterConfig { Enabled = true, Mode = "FILE_PREVIEW", PaperColumns = 48 }); }
        catch (UnauthorizedAccessException) { deniedOper = true; }
        Check(deniedOper, "RBAC: OPERATOR no puede modificar configuracion de impresora");

        admin.Login("adminlab", "ClaveAdminLab12345");
        var savedCfg = printer.Save(new PrinterConfig
        {
            Enabled = true, Mode = "FILE_PREVIEW", PrinterName = "XP-80", PaperColumns = 48,
            HeaderLine1 = "DONDE MONIN", HeaderLine2 = "CARRO NORTE", FooterLine = "Hasta pronto!",
            AutoPrint = true, AutoCut = true, OpenDrawerOnCash = false
        });
        var reloaded = new PrinterService(dbPath, profile).Load();
        Check(reloaded.Enabled && reloaded.Mode == "FILE_PREVIEW" && reloaded.PrinterName == "XP-80" &&
              reloaded.Revision == savedCfg.Revision && reloaded.HeaderLine2 == "CARRO NORTE",
            "Configuracion de impresora persiste en SQLite tras reapertura");

        // 3. Validacion rechaza ESC_POS_RAW activo sin impresora seleccionada
        bool badNoPrinter = false;
        try { printer.Save(new PrinterConfig { Enabled = true, Mode = "ESC_POS_RAW", PrinterName = "", PaperColumns = 48 }); }
        catch (ArgumentException) { badNoPrinter = true; }
        Check(badNoPrinter, "Rechaza activar ESC_POS_RAW sin nombre de impresora Windows");

        // 4. Impresion de venta en FILE_PREVIEW genera .txt y .escpos.bin atomicos
        var cash = new CashService(dbPath);
        Guid shiftId = Guid.NewGuid();
        cash.Execute(new CashCommand(shiftId, "OPEN", shiftId, "CarroNorte", "Admin", 10000, "Apertura"));
        var sale = new SaleRequest(Guid.NewGuid(), DateTime.UtcNow,
            new[] { new SaleLine(new Product("TEST-A", "Mote con Huesillo", 2500), 2) },
            new CashPlan(shiftId.ToString("D"), 2000, 3000, 0, 0, 5000));
        store.Commit(sale);
        var pr = printer.PrintSale(sale, "CarroNorte", "adminlab", false);
        Check(pr.Success && File.Exists(pr.ArtifactPath) && File.Exists(pr.ArtifactPath.Replace(".txt", ".escpos.bin")) && pr.ByteCount > 80,
            "PrintSale en FILE_PREVIEW guarda comprobante .txt y .escpos.bin con bytes ESC/POS");

        // 5. Impresora fisica inexistente falla con IOException controlada sin afectar SQLite
        bool missingPrinterFailed = false;
        try
        {
            printer.ExecutePrint(ReceiptData.FromSale(sale, "CarroNorte", "adminlab", false),
                new PrinterConfig { Enabled = true, Mode = "ESC_POS_RAW", PrinterName = "XP-80-INEXISTENTE-LAB-999", PaperColumns = 48 }, true);
        }
        catch (IOException) { missingPrinterFailed = true; }
        store.CheckIntegrity();
        Check(missingPrinterFailed, "Impresora inexistente falla controladamente con IOException sin alterar SQLite");

        // 6. Figuras vectoriales de pago (IconArt) y UI real PaymentForm con atajos 1-clic
        foreach (string kind in new[] { "CASH", "DEBIT", "CREDIT", "TRANSFER", "CHANGE", "PRINTER" })
        {
            Image img = IconArt.PaymentBadge(kind);
            Check(img != null && img.Width == 56 && img.Height == 32, "IconArt genera figura vectorial 56x32 para " + kind);
        }
        using (var pf = new PaymentForm(5000, shiftId.ToString("D"), true))
        {
            pf.Show();
            Check(Find<PictureBox>(pf, "IconPaymentCash").Image != null &&
                  Find<PictureBox>(pf, "IconPaymentDebit").Image != null &&
                  Find<PictureBox>(pf, "IconPaymentCredit").Image != null &&
                  Find<PictureBox>(pf, "IconPaymentTransfer").Image != null &&
                  Find<PictureBox>(pf, "IconPaymentReceived").Image != null &&
                  Find<PictureBox>(pf, "IconPaymentPrint").Image != null,
                "PaymentForm muestra las 6 figuras representativas (billete, debito, credito, transferencia, vuelto, impresora)");
            Check(Find<CheckBox>(pf, "PaymentPrintReceipt").Checked && pf.PrintRequested,
                "PaymentForm respeta opcion predeterminada de imprimir comprobante");
            Find<Button>(pf, "QuickDebit").PerformClick();
            Check(Find<NumericUpDown>(pf, "PaymentCard").Value == 5000 && Find<NumericUpDown>(pf, "PaymentCash").Value == 0,
                "Boton rapido Todo Debito llena monto exacto en 1 clic");
            Find<Button>(pf, "QuickCredit").PerformClick();
            Check(Find<NumericUpDown>(pf, "PaymentCredit").Value == 5000 && Find<NumericUpDown>(pf, "PaymentCard").Value == 0,
                "Boton rapido Todo Credito llena monto exacto en 1 clic");
            pf.Close();
        }

        // 7. ConfigurationForm integra 6ta pestana Impresora termica XP-80U y ejecuta ticket de prueba
        using (var cf = new ConfigurationForm(admin, profile, log, new AutoConfirm(), printer))
        {
            cf.Show();
            await Wait(delegate { return !cf.IsWorking && Find<TextBox>(cf, "PrinterPreview").Text.Contains("DONDE MONIN"); });
            var tabs = Find<TabControl>(cf, "ConfigurationTabs");
            var ptab = Find<TabPage>(cf, "PrinterTab");
            Check(tabs.TabPages.Count == 6 && ptab != null, "ConfigurationForm incluye pestana Impresora termica (XP-80U)");
            tabs.SelectedTab = ptab;
            Find<Button>(cf, "TestPrint").PerformClick();
            await Wait(delegate { return !cf.IsWorking && Find<TextBox>(cf, "PrinterPreview").Text.Contains("Comprobante guardado en"); });
            Check(Find<TextBox>(cf, "PrinterPreview").Text.Contains("Comprobante guardado en"),
                "Boton Imprimir ticket de prueba genera comprobante y muestra vista previa en Configuracion");
            cf.Close();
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
