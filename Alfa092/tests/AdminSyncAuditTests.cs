using System;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Forms;
using DondeMonin.Alfa01.Domain;
using DondeMonin.Alfa01.Infrastructure;
using DondeMonin.Alfa01.Persistence;
using DondeMonin.Alfa07.Admin;
using DondeMonin.Alfa08.Sync;
using DondeMonin.Alfa03.UI;

class AdminSyncAuditTests
{
    sealed class AutoConfirm : IUserPrompts { public bool Confirm(IWin32Window owner, string message) { return true; } }
    static int count;
    static bool fatal;
    static void Check(bool ok, string name) { if (!ok) throw new Exception("FAIL " + name); count++; Console.WriteLine("PASS " + name); }
    static T Find<T>(Control c, string name) where T : Control { if (c.Name == name) return (T)c; foreach (Control child in c.Controls) { var r = Find<T>(child, name); if (r != null) return r; } return null; }
    static async Task Wait(Func<bool> ready) { var t = Stopwatch.StartNew(); while (!ready() && t.ElapsedMilliseconds < 15000) { if (fatal) throw new Exception("UI critica"); await Task.Delay(20); } if (!ready()) throw new Exception("Timeout SyncAudit"); }

    static async Task Run(string root)
    {
        string profile = Path.Combine(root, "Perfil");
        Directory.CreateDirectory(profile);
        string path = Path.Combine(profile, "alfa01.sqlite");
        var store = new SaleStore(path, true);
        var admin = new AdminService(path);

        // 1. Perfil sin sync habilitada informa correctamente sin llamadas de red
        var s0 = admin.SyncStatus();
        Check(!s0.Enabled && s0.TotalEvents == 0, "SyncStatus informa perfil sin sincronizacion habilitada");

        // 2. Habilitar outbox local y registrar venta -> SyncStatus refleja pendientes exactos
        Outbox.EnableLaboratory(path, "CarroNorte");
        store.Commit(new SaleRequest(Guid.NewGuid(), DateTime.UtcNow, new[] { new SaleLine(new Product("TEST-A", "Ficticio", 1190), 1) }));
        var s1 = admin.SyncStatus();
        Check(s1.Enabled && s1.Label == "CarroNorte" && s1.TotalEvents == 4 && s1.Pending == 4 && s1.Acknowledged == 0 && s1.LastAckUtc == "",
            "SyncStatus cuenta identidad y eventos pendientes en outbox (3 productos + 1 venta = 4)");

        // 3. RBAC en AuditHistory: OPERATOR bloqueado; ADMIN permitido
        admin.Bootstrap("adminlab", "ClaveAdminLab12345");
        admin.SaveUser("operlab", "ClaveOperLab12345", "OPERATOR", true);
        admin.Login("operlab", "ClaveOperLab12345");
        var sOper = admin.SyncStatus();
        Check(sOper.Enabled && sOper.Pending == 4, "OPERATOR puede leer estado de sincronizacion local");
        bool deniedAudit = false;
        try { admin.AuditHistory(50); } catch (UnauthorizedAccessException) { deniedAudit = true; }
        Check(deniedAudit, "RBAC: OPERATOR bloqueado para consultar historial de auditoria");

        admin.Login("adminlab", "ClaveAdminLab12345");
        var audits = admin.AuditHistory(50);
        Check(audits.Count >= 4 && audits[0].Action == "LOGIN_OK", "ADMIN consulta historial de auditoria ordenado mas reciente primero");

        // 4. UI real ConfigurationForm muestra 5ta pestana Sincronizacion y auditoria
        var log = new ErrorLog(Path.Combine(profile, "Logs"));
        using (var form = new ConfigurationForm(admin, profile, log, new AutoConfirm()))
        {
            form.Show();
            await Wait(delegate { return !form.IsWorking && Find<TextBox>(form, "SyncStatusBox").Text.Contains("CarroNorte"); });
            var tabs = Find<TabControl>(form, "ConfigurationTabs");
            Check(tabs.TabPages.Count == 6, "Configuracion integra 6 pestanas incluyendo Sincronizacion/auditoria e Impresora XP-80U");
            Check(Find<TextBox>(form, "SyncStatusBox").Text.Contains("Pendientes: 4"), "SyncStatusBox muestra pendientes exactos en UI");
            Check(Find<DataGridView>(form, "AuditHistoryGrid").Rows.Count >= 4, "AuditHistoryGrid muestra registros de auditoria en UI");
            form.Close();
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
