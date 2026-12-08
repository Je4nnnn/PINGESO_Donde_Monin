using System;
using System.Drawing;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Forms;
using DondeMonin.Alfa01.Infrastructure;
using DondeMonin.Alfa07.Admin;
using DondeMonin.Alfa090.Printing;

namespace DondeMonin.Alfa03.UI
{
    public sealed class ConfigurationForm : Form
    {
        readonly AdminService service; readonly IErrorLog log; readonly string profile; readonly IUserPrompts prompts;
        readonly PrinterService printerService;
        readonly TextBox username = new TextBox { MaxLength = 40 }, password = new TextBox { UseSystemPasswordChar = true, MaxLength = 128 }; readonly Button bootstrap = new Button(), login = new Button(), logout = new Button();
        readonly ComboBox key = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList }, role = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList }; readonly TextBox value = new TextBox { MaxLength = 240 }, userEdit = new TextBox { MaxLength = 40 }, secretEdit = new TextBox { UseSystemPasswordChar = true, MaxLength = 128 }; readonly CheckBox active = new CheckBox { Text = "Activo", Checked = true };
        readonly Button save = new Button(), saveUser = new Button(), backup = new Button(), restore = new Button();
        readonly CheckBox printerEnabled = new CheckBox { Name = "PrinterEnabled", Text = "Activar impresión de comprobantes" };
        readonly ComboBox printerMode = new ComboBox { Name = "PrinterMode", DropDownStyle = ComboBoxStyle.DropDownList, Width = 155 };
        readonly ComboBox printerName = new ComboBox { Name = "PrinterName", DropDownStyle = ComboBoxStyle.DropDown, Width = 240 };
        readonly ComboBox printerWidth = new ComboBox { Name = "PrinterWidth", DropDownStyle = ComboBoxStyle.DropDownList, Width = 135 };
        readonly TextBox printerHeader1 = new TextBox { Name = "PrinterHeader1", MaxLength = 48, Width = 220 };
        readonly TextBox printerHeader2 = new TextBox { Name = "PrinterHeader2", MaxLength = 64, Width = 260 };
        readonly TextBox printerFooter = new TextBox { Name = "PrinterFooter", MaxLength = 80, Width = 260 };
        readonly CheckBox printerAutoPrint = new CheckBox { Name = "PrinterAutoPrint", Text = "Imprimir automáticamente al confirmar venta" };
        readonly CheckBox printerAutoCut = new CheckBox { Name = "PrinterAutoCut", Text = "Corte automático de papel (Xprinter XP-80U)" };
        readonly CheckBox printerOpenDrawer = new CheckBox { Name = "PrinterOpenDrawer", Text = "Abrir cajón RJ11 al cobrar efectivo" };
        readonly Button savePrinter = new Button(), testPrint = new Button(), refreshPrinters = new Button();
        readonly TextBox printerPreview = new TextBox { Name = "PrinterPreview", ReadOnly = true, Multiline = true, ScrollBars = ScrollBars.Both, Dock = DockStyle.Fill, WordWrap = false };
        readonly TextBox diagnostics = new TextBox { ReadOnly = true, Multiline = true, ScrollBars = ScrollBars.Both, Dock = DockStyle.Fill }, syncBox = new TextBox { ReadOnly = true, Multiline = true, ScrollBars = ScrollBars.Vertical, Dock = DockStyle.Fill }; readonly Label status = new Label(), session = new Label(); readonly TextBox backupResult = new TextBox { ReadOnly = true, Multiline = true, ScrollBars = ScrollBars.Vertical, Dock = DockStyle.Fill }; readonly DataGridView preferences = new DataGridView(), users = new DataGridView(), auditGrid = new DataGridView(); bool working, loaded; long revision;
        public bool IsWorking { get { return working; } } public bool IsWriting { get; private set; } public Action ReturnToSales { get; set; } public Action<string> BrandChanged { get; set; } string backupFolder = "";
        static string Caption(string key) { switch (key) { case "Brand": return "Nombre comercial"; case "Currency": return "Moneda (CLP)"; case "Zone": return "Zona y hora local"; case "RequireShift": return "Exigir turno al vender"; case "StockPolicy": return "Insuficiencia de stock"; case "StockMinimum": return "Mínimo para nueva carga"; case "BackupFolder": return "Carpeta de respaldos"; default: return key; } }

        public ConfigurationForm(AdminService service, string profile, IErrorLog log, IUserPrompts prompts)
            : this(service, profile, log, prompts, new PrinterService(service.Database, profile)) { }

        public ConfigurationForm(AdminService service, string profile, IErrorLog log, IUserPrompts prompts, PrinterService printerService)
        {
            this.service = service; this.profile = profile; this.log = log; this.prompts = prompts;
            this.printerService = printerService ?? new PrinterService(service.Database, profile);
            Name = "ConfigurationView"; Text = "Configuración · ALFA 0.9.0 · Laboratorio"; Font = ClassicTheme.Body;
            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 5, Padding = new Padding(6) }; layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100)); foreach (int h in new[] { 28, 76, 28 }) layout.RowStyles.Add(new RowStyle(SizeType.Absolute, h)); layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100)); layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 46)); Controls.Add(layout); layout.Controls.Add(ClassicTheme.Section("CONFIGURACIÓN Y ADMINISTRACIÓN · LABORATORIO"));
            var auth = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = true }; username.Name = "LoginUser"; username.Width = 120; password.Name = "LoginPassword"; password.Width = 150; auth.Controls.Add(new Label { Text = "Usuario (minúsculas)", AutoSize = true }); auth.Controls.Add(username); auth.Controls.Add(new Label { Text = "Clave", AutoSize = true }); auth.Controls.Add(password);
            Add(auth, bootstrap, "CreateAdministrator", "Crear primer admin", async delegate { await Work(async delegate { string u = username.Text, p = password.Text; password.Clear(); await Task.Run(delegate { service.Bootstrap(u, p); }); }); });
            Add(auth, login, "Login", "Identificarse", async delegate { await Work(async delegate { string u = username.Text, p = password.Text; password.Clear(); await Task.Run(delegate { service.Login(u, p); }); }); }); Add(auth, logout, "Logout", "Cerrar sesión", async delegate { Access.Logout(service.Database); await Reload(); }); var back = new Button(); Add(auth, back, "ConfigBack", "Ventas · F1", delegate { if (ReturnToSales != null) ReturnToSales(); }); layout.Controls.Add(auth); session.Dock = DockStyle.Fill; session.Name = "AdminSession"; layout.Controls.Add(session);

            var tabs = new TabControl { Name = "ConfigurationTabs", Dock = DockStyle.Fill }; layout.Controls.Add(tabs);
            TabPage prefPage = new TabPage("Preferencias"), userPage = new TabPage("Operadores"), backupPage = new TabPage("Respaldos / restauración"), diagPage = new TabPage("Diagnóstico / errores"), syncAuditPage = new TabPage("Sincronización y auditoría"), printerPage = new TabPage("Impresora térmica (XP-80U)");
            printerPage.Name = "PrinterTab";
            tabs.TabPages.AddRange(new[] { prefPage, userPage, backupPage, diagPage, syncAuditPage, printerPage });

            var prefsLayout = Page(prefPage, 100); var edit = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = true }; key.Name = "PreferenceKey"; key.Width = 150; key.Items.AddRange(new object[] { "Brand", "Currency", "Zone", "RequireShift", "StockPolicy", "StockMinimum", "BackupFolder" }); value.Name = "PreferenceValue"; value.Width = 260; edit.Controls.Add(key); edit.Controls.Add(value); Add(edit, save, "SavePreference", "Guardar preferencia", async delegate { await Work(async delegate { string k = (string)key.SelectedItem, v = value.Text; long r = revision; await Task.Run(delegate { service.Save(k, v, r); }); }); }); edit.Controls.Add(new Label { Text = "CLP/zona son fijas. RequireShift: 0/1; stock: REJECT/ALLOW_NEGATIVE y mínimo entero. Plantillas para nuevas cargas; identidad del local en Inventario.", AutoSize = true, MaximumSize = new Size(620, 0) }); prefsLayout.Controls.Add(edit); Grid(preferences, "Preferences", new[] { "Clave", "Valor", "Revisión" }); prefsLayout.Controls.Add(preferences);
            key.FormattingEnabled = true; key.Format += delegate (object sender, ListControlConvertEventArgs e) { e.Value = Caption((string)e.ListItem); }; preferences.CellFormatting += delegate (object sender, DataGridViewCellFormattingEventArgs e) { if (e.ColumnIndex == 0 && e.Value is string) e.Value = Caption((string)e.Value); };
            key.SelectedIndexChanged += delegate { value.ReadOnly = (string)key.SelectedItem == "Currency" || (string)key.SelectedItem == "Zone"; foreach (DataGridViewRow row in preferences.Rows) if ((string)row.Cells[0].Value == (string)key.SelectedItem) { value.Text = (string)row.Cells[1].Value; revision = Convert.ToInt64(row.Cells[2].Value); break; } };

            var userLayout = Page(userPage, 136); var userFields = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = true }; userEdit.Name = "EditUsername"; userEdit.Width = 120; secretEdit.Name = "EditPassword"; secretEdit.Width = 160; role.Name = "EditRole"; role.Items.AddRange(new object[] { "OPERATOR", "ADMIN" }); role.SelectedIndex = 0; role.Width = 110; active.Name = "UserActive"; userFields.Controls.Add(new Label { Text = "Usuario / clave nueva", AutoSize = true }); userFields.Controls.Add(userEdit); userFields.Controls.Add(secretEdit); userFields.Controls.Add(role); userFields.Controls.Add(active); Add(userFields, saveUser, "SaveOperator", "Guardar operador", async delegate { await Work(async delegate { string u = userEdit.Text, p = secretEdit.Text, r = (string)role.SelectedItem; bool a = active.Checked; secretEdit.Clear(); await Task.Run(delegate { service.SaveUser(u, p, r, a); }); }); }); userFields.Controls.Add(new Label { Text = "Clave nueva: 12–128 caracteres. Vacía conserva la clave de usuario existente. Cambiar un usuario revoca su sesión anterior.", AutoSize = true, MaximumSize = new Size(620, 0) }); userLayout.Controls.Add(userFields); Grid(users, "Operators", new[] { "Usuario", "Rol", "Activo", "Revisión" }); userLayout.Controls.Add(users);

            var backupActions = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 90, WrapContents = true }; var backupPanel = Page(backupPage, 110); backupActions.Dock = DockStyle.Fill; backupPanel.Controls.Add(backupActions); backupResult.Name = "BackupResult"; backupPanel.Controls.Add(backupResult); Add(backupActions, backup, "CreateBackup", "Respaldar en carpeta…", async delegate { using (var dialog = new FolderBrowserDialog { SelectedPath = backupFolder == "" ? profile : backupFolder, Description = "Destino local o externo de respaldo consistente" }) { if (dialog.ShowDialog(this) != DialogResult.OK) return; string folder = dialog.SelectedPath; backupResult.Text = "Respaldo todavía no confirmado."; await Work(async delegate { string result = await Task.Run(delegate { return service.Backup(folder, true); }); backupResult.Text = "Respaldo verificado: " + result; }); } }); Add(backupActions, restore, "RestoreProfile", "Restaurar en perfil NUEVO…", async delegate { using (var choose = new OpenFileDialog { Filter = "SQLite (*.sqlite)|*.sqlite", CheckFileExists = true }) { if (choose.ShowDialog(this) != DialogResult.OK) return; string source = choose.FileName; using (var name = new RestoreNameForm()) { if (name.ShowDialog(this) != DialogResult.OK) return; string target = name.ProfileName; if (!prompts.Confirm(this, "¿Restaurar copia verificada en un perfil nuevo? La base activa no se sustituirá.")) return; backupResult.Text = "Restauración todavía no confirmada."; await Work(async delegate { string restored = await Task.Run(delegate { return service.Restore(source, target, true); }); backupResult.Text = "Perfil restaurado: " + restored + ". Cierre y ejecute ese perfil; identifíquese con sus credenciales restauradas."; }); } } }); backupActions.Controls.Add(new Label { Text = "Sin sobrescribir perfiles. Backup SQLite confirmado no incluye journals pendientes. Destino externo sujeto a permisos del sistema; nunca se elevan privilegios.", AutoSize = true, MaximumSize = new Size(620, 0) });

            var diagLayout = Page(diagPage, 72); var diagActions = new FlowLayoutPanel { Dock = DockStyle.Fill }; Button check = new Button(), errors = new Button(); Add(diagActions, check, "RunDiagnostics", "Comprobar sistema", async delegate { await Work(async delegate { diagnostics.Text = await Task.Run(delegate { return service.Diagnostic(); }); }, false); }); Add(diagActions, errors, "ViewErrors", "Ver errores", async delegate { await Work(async delegate { diagnostics.Text = await Task.Run(delegate { return service.Errors(); }); }, false); }); diagLayout.Controls.Add(diagActions); diagnostics.Name = "SystemDiagnostics"; diagLayout.Controls.Add(diagnostics);

            var syncLayout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3 }; syncLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100)); syncLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 36)); syncLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 110)); syncLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100)); var syncActions = new FlowLayoutPanel { Dock = DockStyle.Fill }; Button refreshSync = new Button(); Add(syncActions, refreshSync, "RefreshSyncAudit", "Actualizar estado y auditoría", async delegate { await Reload(); }); syncActions.Controls.Add(new Label { Text = "Solo lectura local SQLite; este ejecutable nunca abre conexiones de red.", AutoSize = true, Padding = new Padding(8, 6, 0, 0) }); syncBox.Name = "SyncStatusBox"; Grid(auditGrid, "AuditHistoryGrid", new[] { "Fecha Chile", "Actor", "Acción", "Detalle" }); syncLayout.Controls.Add(syncActions, 0, 0); syncLayout.Controls.Add(syncBox, 0, 1); syncLayout.Controls.Add(auditGrid, 0, 2); syncAuditPage.Controls.Add(syncLayout);

            BuildPrinterTab(printerPage);

            status.Name = "AdminStatus"; status.Dock = DockStyle.Fill; layout.Controls.Add(status);
            ClassicTheme.Apply(this);
            printerPreview.Font = new Font("Consolas", 9F);
            Shown += async delegate { await Reload(); };
            FormClosing += delegate (object sender, FormClosingEventArgs e) { if (working) e.Cancel = true; };
            SetControls(false);
        }

        void BuildPrinterTab(TabPage page)
        {
            var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, Padding = new Padding(4) };
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 165));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            var info = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false };
            info.Controls.Add(new PictureBox { Image = IconArt.PaymentBadge("PRINTER"), Size = new Size(56, 32), SizeMode = PictureBoxSizeMode.CenterImage });
            info.Controls.Add(new Label { Text = "Xprinter XP-80U (80mm ESC/POS · USB/Red). Instale 'XP80 Driver V7.77' en Windows para usar ESC_POS_RAW, o pruebe con FILE_PREVIEW / Microsoft Print to PDF (WINDOWS_GDI). Comprobante interno: no es boleta SII.", AutoSize = true, MaximumSize = new Size(920, 34), Padding = new Padding(6, 2, 0, 0) });
            root.Controls.Add(info, 0, 0);

            var form = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = true, AutoScroll = true };
            printerMode.Items.AddRange(new object[] { "ESC_POS_RAW", "WINDOWS_GDI", "FILE_PREVIEW" });
            printerMode.SelectedIndex = 0;
            printerWidth.Items.AddRange(new object[] { "48 (80mm XP-80U)", "32 (58mm)" });
            printerWidth.SelectedIndex = 0;
            PopulatePrinters();

            form.Controls.Add(printerEnabled);
            form.Controls.Add(new Label { Text = "Modo:", AutoSize = true, Padding = new Padding(8, 6, 0, 0) }); form.Controls.Add(printerMode);
            form.Controls.Add(new Label { Text = "Impresora Windows:", AutoSize = true, Padding = new Padding(8, 6, 0, 0) }); form.Controls.Add(printerName);
            Add(form, refreshPrinters, "RefreshPrinters", "Detectar impresoras", delegate { PopulatePrinters(); status.Text = "Lista de impresoras de Windows actualizada."; });
            form.Controls.Add(new Label { Text = "Ancho:", AutoSize = true, Padding = new Padding(8, 6, 0, 0) }); form.Controls.Add(printerWidth);
            form.Controls.Add(new Label { Text = "Título:", AutoSize = true, Padding = new Padding(8, 6, 0, 0) }); form.Controls.Add(printerHeader1);
            form.Controls.Add(new Label { Text = "Subtítulo:", AutoSize = true, Padding = new Padding(8, 6, 0, 0) }); form.Controls.Add(printerHeader2);
            form.Controls.Add(new Label { Text = "Pie:", AutoSize = true, Padding = new Padding(8, 6, 0, 0) }); form.Controls.Add(printerFooter);
            form.Controls.Add(printerAutoPrint);
            form.Controls.Add(printerAutoCut);
            form.Controls.Add(printerOpenDrawer);

            Add(form, savePrinter, "SavePrinter", "Guardar impresora", async delegate
            {
                var cfg = ReadPrinterForm();
                await Work(async delegate { await Task.Run(delegate { printerService.Save(cfg); }); });
            });
            Add(form, testPrint, "TestPrint", "Imprimir ticket de prueba", async delegate
            {
                var cfg = ReadPrinterForm();
                await Work(async delegate
                {
                    var res = await Task.Run(delegate { return printerService.PrintTestTicket(Path.GetFileName(profile), cfg); });
                    printerPreview.Text = res.TextPreview + Environment.NewLine + ">>> " + res.Message;
                }, false);
            });
            root.Controls.Add(form, 0, 1);
            root.Controls.Add(printerPreview, 0, 2);
            page.Controls.Add(root);
        }

        void PopulatePrinters()
        {
            string current = printerName.Text;
            printerName.Items.Clear();
            foreach (string p in PrinterService.InstalledPrinters()) printerName.Items.Add(p);
            if (!string.IsNullOrWhiteSpace(current)) printerName.Text = current;
            else
            {
                string suggested = PrinterService.SuggestThermalPrinter();
                if (!string.IsNullOrEmpty(suggested)) printerName.Text = suggested;
                else if (printerName.Items.Count > 0) printerName.SelectedIndex = 0;
            }
        }

        PrinterConfig ReadPrinterForm()
        {
            return new PrinterConfig
            {
                Enabled = printerEnabled.Checked,
                Mode = (string)printerMode.SelectedItem ?? "ESC_POS_RAW",
                PrinterName = printerName.Text,
                PaperColumns = printerWidth.SelectedIndex == 1 ? 32 : 48,
                HeaderLine1 = printerHeader1.Text,
                HeaderLine2 = printerHeader2.Text,
                FooterLine = printerFooter.Text,
                AutoPrint = printerAutoPrint.Checked,
                AutoCut = printerAutoCut.Checked,
                OpenDrawerOnCash = printerOpenDrawer.Checked
            };
        }

        void RenderPrinterConfig(PrinterConfig cfg)
        {
            printerEnabled.Checked = cfg.Enabled;
            int idx = printerMode.Items.IndexOf(cfg.Mode);
            printerMode.SelectedIndex = idx >= 0 ? idx : 0;
            if (!string.IsNullOrWhiteSpace(cfg.PrinterName)) printerName.Text = cfg.PrinterName;
            printerWidth.SelectedIndex = cfg.PaperColumns == 32 ? 1 : 0;
            printerHeader1.Text = cfg.HeaderLine1;
            printerHeader2.Text = cfg.HeaderLine2;
            printerFooter.Text = cfg.FooterLine;
            printerAutoPrint.Checked = cfg.AutoPrint;
            printerAutoCut.Checked = cfg.AutoCut;
            printerOpenDrawer.Checked = cfg.OpenDrawerOnCash;
            if (string.IsNullOrWhiteSpace(printerPreview.Text))
                printerPreview.Text = ReceiptFormatter.FormatText(ReceiptData.SampleTest(Path.GetFileName(profile)), cfg);
        }

        static TableLayoutPanel Page(TabPage page, int height) { var p = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2 }; p.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100)); p.RowStyles.Add(new RowStyle(SizeType.Absolute, height)); p.RowStyles.Add(new RowStyle(SizeType.Percent, 100)); page.Controls.Add(p); return p; }
        static void Add(FlowLayoutPanel panel, Button b, string name, string text, EventHandler handler) { b.Name = name; b.Text = text; b.AutoSize = true; b.Height = 30; b.Click += handler; panel.Controls.Add(b); }
        static void Grid(DataGridView grid, string name, string[] columns) { grid.Name = name; grid.Dock = DockStyle.Fill; grid.ReadOnly = true; grid.AllowUserToAddRows = grid.AllowUserToDeleteRows = false; grid.RowHeadersVisible = false; grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill; foreach (string c in columns) grid.Columns.Add(c, c); }
        void SetControls(bool configured)
        {
            bool admin = !configured || Access.Role(service.Database) == "ADMIN";
            bootstrap.Enabled = !working && !configured && loaded;
            login.Enabled = !working && configured;
            logout.Enabled = !working && Access.Role(service.Database) != "";
            save.Enabled = saveUser.Enabled = backup.Enabled = restore.Enabled = !working && (Access.Role(service.Database) == "ADMIN") && loaded;
            savePrinter.Enabled = !working && admin && loaded;
            testPrint.Enabled = refreshPrinters.Enabled = !working && loaded;
            username.Enabled = password.Enabled = !working;
        }
        async Task Work(Func<Task> action, bool write = true) { if (working) return; working = true; IsWriting = write; SetControls(true); try { await action(); status.Text = "Operación completada; solo laboratorio."; } catch (Exception e) { log.Record("configuracion", e); status.Text = e is UnauthorizedAccessException ? "Identificación o permiso administrativo requerido. No se confirmó el cambio." : "Operación no confirmada: " + e.Message; } finally { working = IsWriting = false; } await Reload(); }
        public async Task Reload()
        {
            if (working) return; working = true; SetControls(true); bool configured = true;
            try
            {
                configured = await Task.Run(delegate { return service.Configured(); });
                var prefs = await Task.Run(delegate { return service.Preferences(); });
                var pcfg = await Task.Run(delegate { return printerService.Load(); });
                RenderPrinterConfig(pcfg);
                preferences.Rows.Clear(); foreach (var p in prefs) { preferences.Rows.Add(p.Key, p.Value, p.Revision); if (p.Key == "BackupFolder") backupFolder = p.Value; if (p.Key == "Brand" && BrandChanged != null) BrandChanged(p.Value); }
                users.Rows.Clear(); auditGrid.Rows.Clear();
                bool canReadAdmin = !configured || Access.Role(service.Database) == "ADMIN";
                if (Access.Role(service.Database) == "ADMIN") { var list = await Task.Run(delegate { return service.Users(); }); foreach (var u in list) users.Rows.Add(u.Username, u.Role, u.Active, u.Revision); }
                if (!configured || Access.Role(service.Database) != "")
                {
                    var syncSnap = await Task.Run(delegate { return service.SyncStatus(); });
                    syncBox.Text = syncSnap.Enabled ? ("Local: " + syncSnap.Label + " | Truck UUID: " + syncSnap.TruckId + " | Device UUID: " + syncSnap.DeviceId + Environment.NewLine + "Outbox local -> Total: " + syncSnap.TotalEvents + " | Confirmados (ACK): " + syncSnap.Acknowledged + " | Pendientes: " + syncSnap.Pending + " | Revisar: " + syncSnap.FailedReview + " | Requiere sesión: " + syncSnap.AuthRequired + Environment.NewLine + "Último ACK UTC: " + (String.IsNullOrEmpty(syncSnap.LastAckUtc) ? "Sin primera confirmación" : syncSnap.LastAckUtc) + (String.IsNullOrEmpty(syncSnap.LastErrorCode) ? "" : " | Último error: " + syncSnap.LastErrorCode)) : "Sincronización diferida no habilitada en este perfil local (solo operación offline).";
                }
                else { syncBox.Text = "Identifíquese para consultar estado de sincronización y auditoría."; }
                if (canReadAdmin) { var auditRows = await Task.Run(delegate { return service.AuditHistory(100); }); foreach (var a in auditRows) auditGrid.Rows.Add(DondeMonin.Alfa05.Cash.CashService.Local(a.CreatedUtc), a.Actor, a.Action, a.Detail); }
                session.Text = configured ? "Sesión: " + Access.User(service.Database) + " / " + Access.Role(service.Database) + " · Credenciales locales; sin autenticación remota." : "Sin usuarios configurados: modo legado de laboratorio. Cree administrador para activar permisos; no hay clave predeterminada.";
                loaded = true; if (key.SelectedIndex < 0) key.SelectedIndex = 0; else { string k = (string)key.SelectedItem; foreach (var p in prefs) if (p.Key == k) { value.Text = p.Value; revision = p.Revision; } }
            }
            catch (Exception e) { loaded = false; log.Record("config_consultar", e); status.Text = "No se pudo consultar configuración; no se habilitan cambios."; }
            finally { working = false; SetControls(configured); }
        }
        protected override bool ProcessCmdKey(ref Message msg, Keys keys) { if ((keys == Keys.F1 || keys == Keys.Escape) && ReturnToSales != null) { ReturnToSales(); return true; } return base.ProcessCmdKey(ref msg, keys); }
    }
    sealed class RestoreNameForm : Form
    {
        readonly TextBox input = new TextBox { Dock = DockStyle.Top, MaxLength = 40 }; public string ProfileName { get { return input.Text; } }
        public RestoreNameForm() { Text = "Nombre de perfil nuevo (letras/números/guion)"; ClientSize = new Size(450, 100); StartPosition = FormStartPosition.CenterParent; Controls.Add(input); var accept = new Button { Text = "Continuar", Dock = DockStyle.Bottom, DialogResult = DialogResult.OK }; Controls.Add(accept); AcceptButton = accept; ClassicTheme.Apply(this); }
    }
}
