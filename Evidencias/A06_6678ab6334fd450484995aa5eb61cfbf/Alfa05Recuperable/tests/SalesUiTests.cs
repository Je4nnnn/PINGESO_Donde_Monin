using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Threading;
using System.Windows.Forms;
using DondeMonin.Alfa01.Application;
using DondeMonin.Alfa01.Domain;
using DondeMonin.Alfa01.Infrastructure;
using DondeMonin.Alfa01.Persistence;
using DondeMonin.Alfa01.Recovery;
using DondeMonin.Alfa02.Application;
using DondeMonin.Alfa02.UI;

class SalesUiTests
{
    static int checks;
    static void Check(bool ok, string label) { if(!ok) throw new Exception("FAIL " + label); checks++; Console.WriteLine("PASS " + label); }
    static void Reject(Action action, string label) { bool rejected = false; try { action(); } catch(ArgumentException) { rejected = true; } Check(rejected, label); }
    static void Pump(Func<bool> ready)
    {
        var timer = Stopwatch.StartNew();
        while(!ready() && timer.ElapsedMilliseconds < 12000) { System.Windows.Forms.Application.DoEvents(); Thread.Sleep(5); }
        if(!ready()) throw new Exception("Timeout en UI propia");
    }
    static T Find<T>(Control root, string name) where T : Control
    {
        if(root.Name == name) return (T)root;
        foreach(Control child in root.Controls) { T found = Find<T>(child, name); if(found != null) return found; }
        return null;
    }
    sealed class Prompts : IUserPrompts
    {
        internal bool Answer;
        internal int Calls;
        public bool Confirm(IWin32Window owner, string message) { Calls++; return Answer; }
    }
    sealed class TestForm : MainForm
    {
        internal TestForm(ISaleStore store, Checkout checkout, IBackupService backup, string profile, IErrorLog log, IUserPrompts prompts)
            : base(store, checkout, backup, profile, log, prompts) { Opacity = 0; ShowInTaskbar = false; }
        internal bool Press(Keys key) { Message message = new Message(); return base.ProcessCmdKey(ref message, key); }
        internal bool WouldCancelClose() { var args = new FormClosingEventArgs(CloseReason.UserClosing, false); base.OnFormClosing(args); return args.Cancel; }
    }
    sealed class GateStore : ISaleStore, IDisposable
    {
        readonly SaleStore inner;
        internal readonly ManualResetEvent Entered = new ManualResetEvent(false);
        internal readonly ManualResetEvent Release = new ManualResetEvent(false);
        internal bool Hold;
        internal bool Fail;
        internal bool FailHistory;
        internal int Commits;
        internal int HistoryCalls;
        internal GateStore(SaleStore inner) { this.inner = inner; }
        public SaleReceipt Commit(SaleRequest request)
        {
            Interlocked.Increment(ref Commits); Entered.Set();
            if(Hold && !Release.WaitOne(5000)) throw new IOException("Timeout propio");
            if(Fail) throw new IOException("Fallo ficticio de escritura");
            return inner.Commit(request);
        }
        public SaleRequest Find(Guid id) { return inner.Find(id); }
        public IList<Product> Catalog() { return inner.Catalog(); }
        public IList<SaleRequest> Recent(int limit) { Interlocked.Increment(ref HistoryCalls); if(FailHistory) throw new IOException("Historial ficticio bloqueado"); return inner.Recent(limit); }
        public void Dispose() { Entered.Dispose(); Release.Dispose(); }
    }
    sealed class BackupGate : IBackupService
    {
        readonly IBackupService inner;
        internal bool Fail;
        internal BackupGate(IBackupService inner) { this.inner = inner; }
        public string Create(string folder) { if(Fail) throw new IOException("Respaldo ficticio fallido"); return inner.Create(folder); }
    }
    static SaleStore Open(string profile) { Directory.CreateDirectory(profile); return ProfileData.Open(profile); }
    static Checkout Service(ISaleStore store, string profile) { return new Checkout(store, new IntentJournal(profile), new ErrorLog(Path.Combine(profile, "Logs"))); }
    static void Layout(TestForm form, string root)
    {
        foreach(Size size in new[]{new Size(1366,768), new Size(1024,768), new Size(800,600)})
        {
            form.Size = size; form.PerformLayout(); System.Windows.Forms.Application.DoEvents();
            foreach(string name in new[]{"ProductCode","AddQuantity","AddProduct","SearchProduct","Ticket","LineQuantity","ApplyQuantity","RemoveProduct","ClearTicket","Checkout","TicketTotal","StoredSales","RefreshHistory","Backup","Status"})
            {
                Control control = Find<Control>(form, name);
                Rectangle rect = form.RectangleToClient(control.RectangleToScreen(control.ClientRectangle));
                if(!form.ClientRectangle.Contains(rect) || control.Width < 20 || control.Height < 20) throw new Exception("Layout fuera de ventana: " + name + " " + size);
            }
            var grid = Find<DataGridView>(form, "Ticket");
            Check(grid.Height >= 85 && grid.Columns.Count == 6 && grid.Columns["Amount"].Visible, "geometria y seis columnas " + size.Width + "x" + size.Height);
            using(var bitmap = new Bitmap(form.Width, form.Height)) { form.DrawToBitmap(bitmap, new Rectangle(Point.Empty, form.Size)); bitmap.Save(Path.Combine(root, "Ventas_" + size.Width + "x" + size.Height + ".png")); }
        }
        form.Size = new Size(1100, 690);
    }
    static int Child(string profile, bool resume)
    {
        using(var lease = new ProfileLease(profile))
        {
            SaleStore store = Open(profile); var log = new ErrorLog(Path.Combine(profile,"Logs"));
            Checkout checkout = Service(store, profile);
            Guid pending = checkout.Pending == null ? Guid.Empty : checkout.Pending.Id;
            using(var form = new TestForm(store, checkout, new SqliteBackup(Path.Combine(profile,"alfa01.sqlite")), profile, log, new Prompts()))
            {
                form.Show(); Pump(delegate { return Find<Button>(form,"RefreshHistory").Enabled; });
                if(resume)
                {
                    Check(pending != Guid.Empty && !Find<TextBox>(form,"ProductCode").Enabled && Find<DataGridView>(form,"Ticket").Rows.Count == 1, "reinicio UI recupera pendiente y bloquea edicion");
                    Check(store.Recent(20).Count == 1, "inicio no confirma automaticamente la pendiente");
                    form.Press(Keys.F12); Pump(delegate { return Find<Button>(form,"RefreshHistory").Enabled && Find<TextBox>(form,"ProductCode").Enabled; });
                    Check(checkout.Pending == null && store.Find(pending) != null && store.Recent(20).Count == 1, "F12 desde proceso nuevo reconcilia UUID sin duplicar");
                }
                else if(Find<ListBox>(form,"StoredSales").Items.Count != 2) return 11;
                form.Close(); return form.IsDisposed ? 0 : 12;
            }
        }
    }
    static void NewProcess(string profile, string root, int number, bool resume)
    {
        string exe = Process.GetCurrentProcess().MainModule.FileName;
        var info = new ProcessStartInfo(exe, (resume ? "resume" : "child") + " \"" + profile + "\"");
        info.UseShellExecute = false; info.CreateNoWindow = true; info.RedirectStandardOutput = true; info.RedirectStandardError = true;
        using(Process child = Process.Start(info))
        {
            if(!child.WaitForExit(20000)) { child.Kill(); child.WaitForExit(); throw new Exception("Timeout hijo propio de apertura/cierre"); }
            string output = child.StandardOutput.ReadToEnd()+child.StandardError.ReadToEnd();
            File.WriteAllText(Path.Combine(root,"apertura_cierre_"+number+".txt"), output+"\nEXIT="+child.ExitCode);
            if(resume) Console.Write(output);
            Check(child.ExitCode == 0, "apertura, historial automatico y cierre desde proceso nuevo " + number + (resume ? " con pendiente" : ""));
        }
    }
    [STAThread] static int Main(string[] args)
    {
        try
        {
            CultureInfo.DefaultThreadCurrentCulture = CultureInfo.GetCultureInfo("es-CL");
            CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.GetCultureInfo("es-CL");
            System.Windows.Forms.Application.EnableVisualStyles();
            // Configurado por LegacyUiEntry antes de Application.Run; aserciones originales intactas.
            if(args.Length == 2 && (args[0] == "child" || args[0] == "resume")) return Child(ProjectPaths.Inside(args[1]), args[0] == "resume");
            if(args.Length != 1) throw new ArgumentException("Directorio nuevo requerido");
            string root = ProjectPaths.Inside(args[0]);
            if(Directory.Exists(root) || File.Exists(root)) throw new IOException("Directorio debe ser nuevo");
            Directory.CreateDirectory(root);
            var draft = new DraftTicket(); var product = new Product("MAX", "Ficticio", 1000000000);
            draft.Add(product,999); long original = draft.Total;
            Reject(delegate { draft.Add(product,999); }, "borrador rechaza exceso agregado");
            Check(draft.Lines.Count == 1 && draft.Total == original, "limite no deja borrador parcialmente modificado");
            Reject(delegate { draft.ChangeQuantity(0,1000); }, "cantidad invalida rechazada en aplicacion");
            Check(draft.Lines[0].Quantity == 999, "edicion invalida conserva cantidad original");
            draft.Clear(); for(int i=0;i<100;i++) draft.Add(new Product("MIN","Ficticio",1),1);
            Reject(delegate { draft.Add(new Product("MIN","Ficticio",1),1); }, "borrador rechaza linea 101");
            Check(draft.Total == 100 && draft.Lines.Count == 100, "limite de lineas conserva total valido");
            string profile = Path.Combine(root,"PerfilFicticio"); SaleStore real = Open(profile);
            var log = new ErrorLog(Path.Combine(profile,"Logs")); var prompts = new Prompts();
            var backup = new BackupGate(new SqliteBackup(Path.Combine(profile,"alfa01.sqlite")));
            using(var gate = new GateStore(real))
            {
                Checkout checkout = Service(gate,profile);
                using(var form = new TestForm(gate,checkout,backup,profile,log,prompts))
                {
                    form.Show(); var refresh = Find<Button>(form,"RefreshHistory"); Pump(delegate { return refresh.Enabled; });
                    var code = Find<TextBox>(form,"ProductCode"); var quantity = Find<NumericUpDown>(form,"AddQuantity");
                    var grid = Find<DataGridView>(form,"Ticket"); var total = Find<Label>(form,"TicketTotal"); var status = Find<Label>(form,"Status");
                    var confirm = Find<Button>(form,"Checkout"); var clear = Find<Button>(form,"ClearTicket");
                    var history = Find<ListBox>(form,"StoredSales");
                    Check(form.Text.Contains("ALFA 0.2") && !confirm.Enabled, "inicio propio vacio sin cobro habilitado");
                    form.Press(Keys.F1); Check(code.Focused, "F1 accede al codigo desde Ventas");
                    using(var timer = new System.Windows.Forms.Timer())
                    {
                        timer.Interval = 30;
                        timer.Tick += delegate {
                            ProductSearchForm dialog = null;
                            foreach(Form candidate in System.Windows.Forms.Application.OpenForms) if(candidate is ProductSearchForm) dialog = (ProductSearchForm)candidate;
                            if(dialog == null) return;
                            timer.Stop(); Find<TextBox>(dialog,"SearchText").Text = "TEST-C"; Find<Button>(dialog,"ChooseProduct").PerformClick();
                        };
                        timer.Start(); form.Press(Keys.F3); timer.Stop();
                    }
                    Check(grid.Rows.Count == 1 && Convert.ToString(grid.Rows[0].Cells["Code"].Value) == "TEST-C", "F3 abre busqueda modal y agrega seleccion al ticket");
                    prompts.Answer = true; clear.PerformClick(); prompts.Answer = false;
                    code.Text = "TEST-A"; quantity.Value = 2; code.Focus(); form.Press(Keys.Enter);
                    code.Text = "TEST-B"; form.Press(Keys.F2);
                    Check(grid.Rows.Count == 2 && Convert.ToInt64(grid.Rows[0].Cells["Amount"].Value) == 2380 && total.Text.Contains(4760L.ToString("N0")), "Enter y F2 agregan varios productos con total exacto 4760");
                    Layout(form,root);
                    code.Text = "NO-EXISTE"; form.Press(Keys.F2); Check(grid.Rows.Count == 2 && status.Text.Contains("no encontrado"), "codigo desconocido no modifica ticket");
                    using(var search = new ProductSearchForm(real.Catalog()))
                    {
                        search.Show(form); Find<TextBox>(search,"SearchText").Text = "ficticio b";
                        Check(Find<ListBox>(search,"SearchResults").Items.Count == 1, "busqueda por descripcion sin SQL");
                        Find<TextBox>(search,"SearchText").Text = "test-c";
                        Check(Find<ListBox>(search,"SearchResults").Items.Count == 1, "busqueda por codigo ignora mayusculas");
                        Find<Button>(search,"ChooseProduct").PerformClick(); Check(search.SelectedProduct.Code == "TEST-C", "seleccion de producto en busqueda");
                    }
                    grid.CurrentCell = grid.Rows[0].Cells[1]; form.Press(Keys.F4);
                    var edited = Find<NumericUpDown>(form,"LineQuantity"); edited.Value = 3; form.Press(Keys.Enter);
                    Check(Convert.ToInt32(grid.Rows[0].Cells["Quantity"].Value) == 3 && total.Text.Contains(5950L.ToString("N0")), "F4 y Enter actualizan cantidad con total de dominio");
                    grid.CurrentCell = grid.Rows[1].Cells[1]; grid.Focus(); form.Press(Keys.Delete);
                    Check(grid.Rows.Count == 1 && total.Text.Contains(3570L.ToString("N0")), "Supr quita solo linea seleccionada");
                    prompts.Answer = false; int calls = prompts.Calls; clear.PerformClick();
                    Check(prompts.Calls == calls+1 && grid.Rows.Count == 1, "vaciar solicita confirmacion y No conserva carrito");
                    Check(form.WouldCancelClose(), "cierre de borrador pide confirmacion y No cancela");
                    prompts.Answer = true; clear.PerformClick(); Check(grid.Rows.Count == 0 && !confirm.Enabled, "Si vacia sin registrar venta");
                    Check(real.Recent(20).Count == 0, "editar quitar y vaciar no escriben ventas");
                    code.Text = "TEST-A"; quantity.Value = 2; form.Press(Keys.F2); code.Text = "TEST-B"; form.Press(Keys.F2);
                    gate.Hold = true; gate.Fail = true; form.Press(Keys.F12); Pump(delegate { return gate.Entered.WaitOne(0); });
                    Check(!confirm.Enabled && !code.Enabled && !clear.Enabled && !edited.Enabled && form.WouldCancelClose(), "guardado bloquea edicion doble cobro y cierre");
                    form.Press(Keys.F12); Check(gate.Commits == 1, "F12 repetido durante guardado no inicia otra confirmacion");
                    bool tick = false; form.BeginInvoke(new Action(delegate { tick = true; })); Pump(delegate { return tick; }); Check(tick, "UI procesa mensajes durante espera de escritura");
                    gate.Release.Set(); Pump(delegate { return confirm.Enabled; });
                    Guid pending = checkout.Pending.Id;
                    Check(grid.Rows.Count == 2 && real.Recent(20).Count == 0 && !code.Enabled && status.Text.Contains("Sin confirmación"), "error conserva pendiente y ticket sin anunciar exito");
                    gate.Hold = false; gate.Fail = false; form.Press(Keys.F12); Pump(delegate { return code.Enabled && refresh.Enabled; });
                    Check(real.Find(pending).Total == 4760 && grid.Rows.Count == 0 && checkout.Pending == null && history.Items.Count == 1, "reintento misma UUID confirma y limpia solo despues de commit");
                    code.Text = "TEST-C"; form.Press(Keys.F2);
                    real.TestCheckpoint = delegate(string stage) { if(stage == "after-commit") throw new IOException("Respuesta ficticia perdida"); };
                    form.Press(Keys.F12); Pump(delegate { return confirm.Enabled; }); Guid lost = checkout.Pending.Id;
                    Check(real.Find(lost) != null && grid.Rows.Count == 1 && !code.Enabled && status.Text.Contains("Sin confirmación"), "commit con respuesta perdida conserva pendiente e incertidumbre");
                    real.TestCheckpoint = null; form.Press(Keys.F12); Pump(delegate { return code.Enabled && refresh.Enabled; });
                    Check(real.Recent(20).Count == 2 && status.Text.Contains("sin duplicar"), "respuesta perdida reconciliada sin duplicados en nueva UI");
                    gate.FailHistory = true; int historyCalls = gate.HistoryCalls;
                    refresh.PerformClick(); Pump(delegate { return refresh.Enabled && gate.HistoryCalls > historyCalls; });
                    Check(history.Items.Count == 2 && status.Text.Contains("No se pudo"), "error de historial conserva lista anterior y no bloquea UI"); gate.FailHistory = false;
                    var backupButton = Find<Button>(form,"Backup"); backup.Fail = true; backupButton.PerformClick(); Pump(delegate { return backupButton.Enabled; });
                    Check(status.Text.Contains("no confirmado") && real.Recent(20).Count == 2, "error de respaldo no altera ventas ni bloquea interfaz");
                    backup.Fail = false; backupButton.PerformClick(); Pump(delegate { return backupButton.Enabled; });
                    Check(Directory.GetFiles(Path.Combine(profile,"Respaldos"),"*.sqlite").Length == 1 && status.Text.Contains("verificado"), "respaldo real desde pantalla de ventas");
                    real.CheckIntegrity(); Check(true, "integridad tras flujo UI con errores controlados");
                    Check(!form.WouldCancelClose(), "cierre vacio no solicita descartar ventas"); form.Close(); Check(form.IsDisposed, "formulario propio cierra normalmente");
                }
            }
            for(int i=1;i<=3;i++) NewProcess(profile,root,i,false);
            real.CheckIntegrity(); Check(real.Recent(20).Count == 2, "tres reaperturas conservan ventas y UUID");
            string pendingProfile = Path.Combine(root,"PendienteFicticia"); SaleStore pendingStore = Open(pendingProfile);
            Checkout uncertain = Service(pendingStore,pendingProfile);
            pendingStore.TestCheckpoint = delegate(string stage) { if(stage == "after-commit") throw new IOException("Respuesta ficticia perdida antes de reinicio UI"); };
            try { uncertain.Confirm(new[]{new SaleLine(new Product("FICT","Ficticio pendiente",1190),1)}); }
            catch(IOException) { }
            Check(uncertain.Pending != null && pendingStore.Find(uncertain.Pending.Id) != null, "fixture de pendiente ya confirmada para reinicio UI");
            NewProcess(pendingProfile,root,4,true);
            pendingStore.CheckIntegrity();
            Check(new IntentJournal(pendingProfile).Load() == null && pendingStore.Recent(20).Count == 1, "reinicio UI archiva pendiente conservando una sola venta");
            Console.WriteLine("PASS TOTAL " + checks); Console.WriteLine("GEOMETRIA_Y_CAPTURAS_PROPIAS_NO_CERTIFICAN_USABILIDAD_DPI_O_LENOVO"); return 0;
        }
        catch(Exception error) { Console.Error.WriteLine(error); return 1; }
    }
}
