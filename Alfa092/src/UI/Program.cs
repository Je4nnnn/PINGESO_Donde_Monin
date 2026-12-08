using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;
using DondeMonin.Alfa01.Application;
using DondeMonin.Alfa01.Domain;
using DondeMonin.Alfa01.Infrastructure;
using DondeMonin.Alfa01.Persistence;
using DondeMonin.Alfa01.Recovery;
using DondeMonin.Alfa02.Application;
using DondeMonin.Alfa03.Catalog;

namespace DondeMonin.Alfa03.UI
{
    public interface IUserPrompts { bool Confirm(IWin32Window owner, string message); }
    sealed class UserPrompts : IUserPrompts
    {
        public bool Confirm(IWin32Window owner, string message)
        {
            return MessageBox.Show(owner, message, "DONDE MONIN · Laboratorio", MessageBoxButtons.YesNo,
                MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) == DialogResult.Yes;
        }
    }

    public class MainForm : Form
    {
        readonly ISaleStore store;
        readonly Checkout checkout;
        readonly IBackupService backupService;
        readonly IErrorLog log;
        readonly IUserPrompts prompts;
        readonly string profile;
        IList<Product> catalog;
        readonly DraftTicket draft = new DraftTicket();
        readonly TextBox code = new TextBox();
        readonly NumericUpDown quantity = new NumericUpDown();
        readonly NumericUpDown lineQuantity = new NumericUpDown();
        readonly DataGridView ticket = new DataGridView();
        readonly ListBox history = new ListBox();
        readonly Label status = new Label();
        readonly Label total = new Label();
        readonly Button add = new Button();
        readonly Button search = new Button();
        readonly Button apply = new Button();
        readonly Button remove = new Button();
        readonly Button clear = new Button();
        readonly Button confirm = new Button();
        readonly Button refresh = new Button();
        readonly Button backup = new Button();
        readonly Button reprint = new Button();
        readonly Button productsModule = new Button();
        SaleRequest lastConfirmedSale;
        public DondeMonin.Alfa04.Reports.SalesReports ReportsService { get; set; }
        public DondeMonin.Alfa05.Cash.CashService CashAdmin {get;set;}
        public DondeMonin.Alfa06.Inventory.StockService StockAdmin {get;set;}
        public DondeMonin.Alfa07.Admin.AdminService AdminConfig {get;set;}
        public DondeMonin.Alfa092.Printing.PrinterService PrinterAdmin {get;set;}
        public bool AdminLoading {get;private set;}
        ConfigurationForm configWindow;Button configModule;Label brandTitle;bool openingStock;
        InventoryForm stockWindow;Button stockModule;
        CashForm cashWindow;Button cutModule;
        ReportsForm reportWindow,vatWindow; ProductsForm productWindow; readonly Panel moduleHost=new Panel {Dock=DockStyle.Fill}; Control salesView; Button salesNav; readonly System.Collections.Generic.List<Button> navigation=new System.Collections.Generic.List<Button>();
        public ProductCatalog CatalogAdmin { get; set; }
        public CatalogImporter CatalogImport { get; set; }
        bool busy;
        bool initialized;
        bool rendering;
        static readonly Color Ink = ClassicTheme.Ink;
        static readonly Color Teal = ClassicTheme.Navy;

        public MainForm(ISaleStore store, Checkout checkout, IBackupService backupService, string profile, IErrorLog log)
            : this(store, checkout, backupService, profile, log, new UserPrompts()) { }

        public MainForm(ISaleStore store, Checkout checkout, IBackupService backupService, string profile, IErrorLog log, IUserPrompts prompts)
        {
            this.store = store; this.checkout = checkout; this.backupService = backupService;
            this.profile = profile; this.log = log; this.prompts = prompts;
            // Catálogo fijo ficticio leído una vez; búsqueda posterior solo en memoria.
            catalog = store.Catalog();
            Text = "DONDE MONIN · ALFA 0.9.2 · SOLO PRUEBAS";
            ClientSize = new Size(1200, 650); MinimumSize = new Size(760, 540);
            StartPosition = FormStartPosition.CenterScreen; Font = new Font("Segoe UI", 10);
            BackColor = Color.FromArgb(244, 247, 246); ForeColor = Ink;
            AutoScaleMode = AutoScaleMode.Font;
            var layout = new TableLayoutPanel { Name = "SalesLayout", Dock = DockStyle.Fill, Padding = new Padding(10), ColumnCount = 1, RowCount = 8 };
            foreach(int height in new[]{0, 28, 54}) layout.RowStyles.Add(new RowStyle(SizeType.Absolute, height));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            foreach(int height in new[]{38, 58, 84, 30}) layout.RowStyles.Add(new RowStyle(SizeType.Absolute, height));
            Controls.Add(layout);

            var header=new TableLayoutPanel{Name="ModuleNavigation",Dock=DockStyle.Fill,ColumnCount=7,RowCount=1,Margin=Padding.Empty,Padding=new Padding(0,2,0,2)};
            for(int col=0;col<7;col++)header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100F/7));
            var sales=new Button();Configure(sales,"SalesModule","Ventas (F1)",delegate{ShowSales();});salesNav=sales;
            Configure(productsModule,"ProductsModule","Productos (F6)",delegate{OpenProducts();});
            var reportsButton=new Button();Configure(reportsButton,"ReportsModule","Reportes (F7)",delegate{OpenReports(false);});
            var vatButton=new Button();Configure(vatButton,"VatModule","IVA (F9)",delegate{OpenReports(true);});
            var inventory=new Button{Name="InventoryPending",Text="Inventario\r\nPendiente",Enabled=false,Dock=DockStyle.Fill};
            var cut=new Button{Name="CutPending",Text="Corte\r\nPendiente",Enabled=false,Dock=DockStyle.Fill};
            var settings=new Button{Name="ConfigurationPending",Text="Configuración\r\nPendiente",Enabled=false,Dock=DockStyle.Fill};
            configModule=settings;settings.Click+=delegate{OpenConfiguration();};
            stockModule=inventory;inventory.Click+=delegate{OpenStock();};
            cutModule=cut;cut.Click+=delegate{OpenCash();};
            navigation.AddRange(new[]{sales,productsModule,inventory,cut,reportsButton,vatButton,settings});
            foreach(var button in navigation){button.Margin=new Padding(2);header.Controls.Add(button);}
            layout.Controls.Add(new Panel(),0,0);layout.RowStyles[0].Height=0;
            Controls.Remove(layout);salesView=layout;moduleHost.Controls.Add(layout);
            var shell=new TableLayoutPanel {Name="ClassicShell",Dock=DockStyle.Fill,ColumnCount=1,RowCount=4,Padding=new Padding(6)};
            shell.RowStyles.Add(new RowStyle(SizeType.Absolute,44));shell.RowStyles.Add(new RowStyle(SizeType.Absolute,3));
            shell.RowStyles.Add(new RowStyle(SizeType.Absolute,66));shell.RowStyles.Add(new RowStyle(SizeType.Percent,100));
            var brand=new TableLayoutPanel {Dock=DockStyle.Fill,ColumnCount=2,BackColor=Color.White,Margin=Padding.Empty};
            brand.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,60));brand.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,40));
            brand.Controls.Add(brandTitle=new Label{Name="BrandTitle",Margin=Padding.Empty,Text="DONDE MONIN\r\nPUNTO DE VENTA",Dock=DockStyle.Fill,TextAlign=ContentAlignment.MiddleLeft});
            brand.Controls.Add(new Label {Text="ALFA 0.9.2 · ESTILO CLÁSICO · LABORATORIO",Dock=DockStyle.Fill,TextAlign=ContentAlignment.MiddleRight});
            shell.Controls.Add(brand);shell.Controls.Add(new Panel{Name="VioletAccent",Dock=DockStyle.Fill,Margin=Padding.Empty});
            shell.Controls.Add(header);shell.Controls.Add(moduleHost);Controls.Add(shell);
            layout.Controls.Add(ClassicTheme.Section("VENTAS · COBRO SIMULADO · LABORATORIO"));            var entry = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 4, RowCount = 2, Margin = Padding.Empty };
            entry.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100)); entry.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 90));
            entry.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 140)); entry.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 160));
            entry.RowStyles.Add(new RowStyle(SizeType.Absolute, 23)); entry.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            entry.Controls.Add(new Label { Text = "Código de producto (Enter)", Dock = DockStyle.Fill }, 0, 0);
            entry.Controls.Add(new Label { Text = "Cantidad", Dock = DockStyle.Fill }, 1, 0);
            code.Name = "ProductCode"; code.AccessibleName = "Codigo de producto"; code.MaxLength = 40; code.Dock = DockStyle.Fill; code.CharacterCasing = CharacterCasing.Upper;
            quantity.Name = "AddQuantity"; quantity.AccessibleName = "Cantidad a agregar"; quantity.Minimum = 1; quantity.Maximum = 999; quantity.Value = 1; quantity.Dock = DockStyle.Fill;
            Configure(add, "AddProduct", "Agregar (F2)", delegate { AddCode(); });
            Configure(search, "SearchProduct", "Buscar (F3)", delegate { Search(); });
            entry.Controls.Add(code, 0, 1); entry.Controls.Add(quantity, 1, 1); entry.Controls.Add(add, 2, 1); entry.Controls.Add(search, 3, 1); layout.Controls.Add(entry);

            ticket.Name = "Ticket"; ticket.AccessibleName = "Ticket de venta ficticia";
            ticket.Dock = DockStyle.Fill; ticket.ReadOnly = true; ticket.AllowUserToAddRows = ticket.AllowUserToDeleteRows = ticket.AllowUserToResizeRows = false;
            ticket.MultiSelect = false; ticket.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            ticket.RowHeadersVisible = false; ticket.BackgroundColor = Color.White; ticket.BorderStyle = BorderStyle.None;
            ticket.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill; ticket.EnableHeadersVisualStyles = false;
            ticket.ColumnHeadersDefaultCellStyle.BackColor = Ink; ticket.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
            ticket.ColumnHeadersHeight = 32; ticket.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            ticket.RowTemplate.Height = 30; ticket.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(239, 246, 244);
            ticket.DefaultCellStyle.SelectionBackColor = Color.FromArgb(215, 235, 230); ticket.DefaultCellStyle.SelectionForeColor = Ink;
            Column("Position", "#", 30, 30);ticket.Columns["Position"].Visible=false; Column("Code", "Código", 100, 85); Column("Description", "Descripción", 270, 160);
            Column("Price", "Precio $", 100, 90); Column("Quantity", "Cantidad", 80, 70); Column("Amount", "Importe $", 120, 110);
            foreach(string name in new[]{"Price", "Quantity", "Amount"}) ticket.Columns[name].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            ticket.Columns["Price"].DefaultCellStyle.Format = ticket.Columns["Amount"].DefaultCellStyle.Format = "N0";
            ticket.SelectionChanged += delegate { if(!rendering) { SyncQuantity(); UpdateControls(); } }; layout.Controls.Add(ticket);

            var edit = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 5, Margin = Padding.Empty };
            edit.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 145)); edit.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 80));
            edit.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 145)); edit.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50)); edit.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            edit.Controls.Add(new Label { Text = "Cantidad línea (F4)", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft });
            lineQuantity.Name = "LineQuantity"; lineQuantity.AccessibleName = "Cantidad de linea seleccionada"; lineQuantity.Minimum = 1; lineQuantity.Maximum = 999; lineQuantity.Value = 1; lineQuantity.Dock = DockStyle.Fill;
            edit.Controls.Add(lineQuantity);
            Configure(apply, "ApplyQuantity", "Aplicar (Enter)", delegate { ChangeQuantity(); });
            Configure(remove, "RemoveProduct", "Quitar (Supr)", delegate { RemoveLine(); });
            Configure(clear, "ClearTicket", "Vaciar carrito", delegate { ClearTicket(); });
            edit.Controls.Add(apply); edit.Controls.Add(remove); edit.Controls.Add(clear); layout.Controls.Add(edit);

            var summary = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, BackColor = Color.White, Margin = new Padding(0, 3, 0, 3) };
            summary.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100)); summary.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 240));
            total.Name = "TicketTotal"; total.AccessibleName = "Total ficticio CLP"; total.Dock = DockStyle.Fill; total.Font = new Font("Segoe UI", 20, FontStyle.Bold); total.TextAlign = ContentAlignment.MiddleLeft;
            Configure(confirm, "Checkout", "Cobrar prueba (F12)", delegate { ConfirmSale(); });
            confirm.BackColor = Teal; confirm.ForeColor = Color.White; confirm.Font = new Font(Font, FontStyle.Bold);
            summary.Controls.Add(total); summary.Controls.Add(confirm); layout.Controls.Add(summary);

            var saved = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 2, Margin = Padding.Empty };
            saved.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100)); saved.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 155));
            saved.RowStyles.Add(new RowStyle(SizeType.Absolute, 23)); saved.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            saved.Controls.Add(new Label { Text = "Últimas 20 ventas guardadas · Revise UUID antes de repetir una operación", Dock = DockStyle.Fill }, 0, 0);
            history.Name = "StoredSales"; history.AccessibleName = "Ventas ficticias recuperadas"; history.Dock = DockStyle.Fill; history.HorizontalScrollbar = true;
            saved.Controls.Add(history, 0, 1);
            var utilities = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 3, ColumnCount = 1, Margin = Padding.Empty };
            utilities.RowStyles.Add(new RowStyle(SizeType.Percent, 33.3F)); utilities.RowStyles.Add(new RowStyle(SizeType.Percent, 33.3F)); utilities.RowStyles.Add(new RowStyle(SizeType.Percent, 33.4F));
            Configure(refresh, "RefreshHistory", "Recuperadas", async delegate { await RefreshHistory(); });
            Configure(backup, "Backup", "Respaldar", delegate { Backup(); });
            Configure(reprint, "ReprintTicket", "Reimprimir ticket", delegate { ReprintLast(); });
            utilities.Controls.Add(refresh); utilities.Controls.Add(backup); utilities.Controls.Add(reprint); saved.Controls.Add(utilities, 1, 1); layout.Controls.Add(saved);
            status.Name = "Status"; status.AccessibleName = "Estado de almacenamiento"; status.Dock = DockStyle.Fill;
            status.TextAlign = ContentAlignment.MiddleLeft; layout.Controls.Add(status);
            if(checkout.Pending != null) { draft.Load(checkout.Pending.Lines); status.Text = "Pendiente: " + checkout.Pending.Id + ". F12 reintenta la misma solicitud; no cree otra."; }
            else status.Text = "Listo · F1 código · F3 buscar · F4 cantidad · F12 cobro simulado. El borrador no persiste antes del primer intento.";
            FormClosing += OnClosing;
            Shown += async delegate {
                var available=Screen.FromControl(this).WorkingArea;
                Size=new Size(Math.Min(Width,available.Width),Math.Min(Height,available.Height));
                Location=new Point(available.Left+Math.Max(0,(available.Width-Width)/2),available.Top+Math.Max(0,(available.Height-Height)/2));
                initialized = true; await RefreshHistory(); FocusCode();
                if(AdminConfig!=null){AdminLoading=true;try{string brandName=await Task.Run(delegate{return AdminConfig.Value("Brand");});brandTitle.Text=brandName+"\r\nPUNTO DE VENTA";bool configured=await Task.Run(delegate{return AdminConfig.Configured();});if(configured&&DondeMonin.Alfa07.Admin.Access.Role(AdminConfig.Database)=="")status.Text="Identifíquese en Configuración antes de registrar operaciones.";}catch(Exception e){Record("config_inicio",e);status.Text="Revise Configuración; no se pudo consultar el estado administrativo.";}finally{AdminLoading=false;}}
            };
            Render(-1);
            ClassicTheme.Apply(this);total.Font=ClassicTheme.Amount;total.ForeColor=ClassicTheme.Navy;confirm.Font=ClassicTheme.Heading;confirm.BackColor=Color.FromArgb(214,227,249);SelectNavigation(salesNav);
        }

        void Configure(Button button, string name, string text, EventHandler click)
        {
            button.Name = name; button.AccessibleName = text; button.Text = text; button.Dock = DockStyle.Fill;
            button.FlatStyle = FlatStyle.Flat; button.BackColor = Color.White; button.Click += click;
        }
        void Column(string name, string text, int weight, int minimum)
        {
            ticket.Columns.Add(new DataGridViewTextBoxColumn { Name = name, HeaderText = text, FillWeight = weight, MinimumWidth = minimum, SortMode = DataGridViewColumnSortMode.NotSortable });
        }
        int SelectedIndex { get { return ticket.CurrentRow == null ? -1 : ticket.CurrentRow.Index; } }
        bool Editable { get { return initialized && !busy && checkout.Pending == null; } }
        void FocusCode() { if(code.Enabled) { code.Focus(); code.SelectAll(); } }
        void SyncQuantity() { if(SelectedIndex >= 0 && SelectedIndex < draft.Lines.Count) lineQuantity.Value = draft.Lines[SelectedIndex].Quantity; }
        void UpdateControls()
        {
            code.Enabled = quantity.Enabled = add.Enabled = search.Enabled = Editable;
            bool selected = Editable && SelectedIndex >= 0 && SelectedIndex < draft.Lines.Count;
            lineQuantity.Enabled = apply.Enabled = remove.Enabled = selected;
            clear.Enabled = Editable && draft.Lines.Count > 0;
            confirm.Enabled = initialized && !busy && draft.Lines.Count > 0;
            refresh.Enabled = backup.Enabled = initialized && !busy;
            reprint.Enabled = initialized && !busy && PrinterAdmin != null && lastConfirmedSale != null;
            configModule.Enabled=initialized&&AdminConfig!=null;if(AdminConfig!=null){configModule.Name="ConfigurationModule";configModule.Text="Configuración";}
            stockModule.Enabled=initialized&&StockAdmin!=null;if(StockAdmin!=null){stockModule.Name="InventoryModule";stockModule.Text="Inventario";}
            cutModule.Enabled=initialized&&CashAdmin!=null;if(CashAdmin!=null){cutModule.Name="CutModule";cutModule.Text="Corte";}
            productsModule.Enabled = initialized && !busy && CatalogAdmin!=null;
        }
        void Render(int selected)
        {
            rendering = true;
            try
            {
                ticket.Rows.Clear(); int position = 0;
                foreach(SaleLine line in draft.Lines) ticket.Rows.Add(++position, line.Product.Code, line.Product.Name, line.Product.Price, line.Quantity, line.Total);
                if(ticket.Rows.Count > 0) ticket.CurrentCell = ticket.Rows[Math.Max(0, Math.Min(selected, ticket.Rows.Count - 1))].Cells[1];
                total.Text = "TOTAL: $ " + draft.Total.ToString("N0",CultureInfo.GetCultureInfo("es-CL")) + " CLP";
            }
            finally { rendering = false; }
            SyncQuantity(); UpdateControls();
        }
        void AddCode()
        {
            if(!Editable) return;
            try {catalog=store.Catalog();}
            catch(Exception e){Record("catalogo",e);status.Text="No se pudo consultar catálogo vigente. Ticket conservado.";return;}
            Product found = null; string input = code.Text.Trim();
            foreach(Product p in catalog) if(String.Equals(p.Code, input, StringComparison.OrdinalIgnoreCase)) { found = p; break; }
            if(found == null) { status.Text = "Código no encontrado. F3 busca en el catálogo ficticio; el ticket no cambió."; FocusCode(); return; }
            AddProduct(found);
        }
        void AddProduct(Product product)
        {
            if(!Editable) return;
            try { draft.Add(product, (int)quantity.Value); Render(draft.Lines.Count - 1); code.Clear(); quantity.Value = 1; status.Text = "Producto agregado. Seleccione una línea y F4 para cambiar cantidad."; FocusCode(); }
            catch(Exception e) { Record("borrador", e); status.Text = "Producto o total fuera de los límites de laboratorio. Se conservó el ticket anterior."; }
        }
        void Search()
        {
            if(!Editable) return;
            try {catalog=store.Catalog();}
            catch(Exception e){Record("catalogo",e);status.Text="No se pudo consultar catálogo vigente.";return;}
            using(var dialog = new ProductSearchForm(catalog)) if(dialog.ShowDialog(this) == DialogResult.OK) AddProduct(dialog.SelectedProduct);
            FocusCode();
        }
        void SelectNavigation(Button selected)
        {
            foreach(var button in navigation)ClassicTheme.Navigation(button,button==selected);
        }
        void ShowModule(Form form, string buttonName)
        {
            if(form.Parent==null){form.TopLevel=false;form.FormBorderStyle=FormBorderStyle.None;form.MinimumSize=Size.Empty;form.Dock=DockStyle.Fill;moduleHost.Controls.Add(form);}
            foreach(Control view in moduleHost.Controls)view.Visible=view==form;
            form.Show();form.BringToFront();
            foreach(var button in navigation)if(button.Name==buttonName)SelectNavigation(button);
        }
        public void ShowSales()
        {
            foreach(Control view in moduleHost.Controls)view.Visible=view==salesView;
            salesView.BringToFront();SelectNavigation(salesNav);FocusCode();
        }
        void OpenConfiguration(){if(!initialized||AdminConfig==null)return;try{if(configWindow==null||configWindow.IsDisposed){configWindow=new ConfigurationForm(AdminConfig,profile,log,prompts,PrinterAdmin);configWindow.ReturnToSales=ShowSales;configWindow.BrandChanged=delegate(string text){brandTitle.Text=text+"\r\nPUNTO DE VENTA";};}ShowModule(configWindow,"ConfigurationModule");}catch(Exception e){Record("config_abrir",e);ShowSales();status.Text="Configuración no disponible; conserve el perfil y registros.";}}
        async void OpenStock(){if(!initialized||StockAdmin==null||openingStock)return;openingStock=true;try{
            if(AdminConfig!=null)await Task.Run(delegate{DondeMonin.Alfa07.Admin.Access.Demand(AdminConfig.Database,"STOCK");});
            if(stockWindow==null||stockWindow.IsDisposed){stockWindow=new InventoryForm(StockAdmin,profile,log,prompts);stockWindow.ReturnToSales=ShowSales;
                if(AdminConfig!=null){var prefs=await Task.Run(delegate{return AdminConfig.Preferences();});string policy="REJECT";long min=0;foreach(var p in prefs){if(p.Key=="StockPolicy")policy=p.Value;if(p.Key=="StockMinimum")min=long.Parse(p.Value);}stockWindow.ApplyDefaults(policy,min);}}
            ShowModule(stockWindow,"InventoryModule");
        }catch(Exception error){Record("stock_abrir",error);ShowSales();status.Text="No se pudo abrir Inventario: permiso administrativo o revisión del pendiente requeridos; conserve el perfil.";}finally{openingStock=false;}}        void OpenCash(){if(!initialized||CashAdmin==null)return;try{if(AdminConfig!=null)DondeMonin.Alfa07.Admin.Access.Demand(AdminConfig.Database,"CASH");if(cashWindow==null||cashWindow.IsDisposed){cashWindow=new CashForm(CashAdmin,profile,log,prompts);cashWindow.ReturnToSales=ShowSales;}ShowModule(cashWindow,"CutModule");}catch(Exception error){Record("caja_abrir",error);ShowSales();status.Text="No se pudo abrir caja. Conserve el perfil y el pendiente; solicite revisión. No lo borre ni repita operaciones como nuevas.";}}
        async void OpenReports(bool vat)
        {
            if(ReportsService==null||!initialized)return;
            if(vat&&AdminConfig!=null){
                try{await Task.Run(delegate{DondeMonin.Alfa07.Admin.Access.Demand(AdminConfig.Database,"VAT");});}
                catch(Exception err){Record("iva_permiso",err);ShowSales();status.Text="Acceso denegado: la pantalla de IVA y compras es solo para administradores.";return;}
            }
            var form=vat?vatWindow:reportWindow;
            if(form==null||form.IsDisposed){form=new ReportsForm(ReportsService,profile,log,vat);form.Name=vat?"VatView":"ReportsView";form.ReturnToSales=ShowSales;if(!vat&&CashAdmin!=null)form.AttachCash(CashAdmin);if(vat)vatWindow=form;else reportWindow=form;form.FormClosed+=delegate{ShowSales();};}
            ShowModule(form,vat?"VatModule":"ReportsModule");await form.LoadReport();
        }
        void OpenProducts()
        {
            if(busy||!initialized||CatalogAdmin==null)return;
            try {
                if(AdminConfig!=null)DondeMonin.Alfa07.Admin.Access.Demand(AdminConfig.Database,"CATALOG");
                if(productWindow==null||productWindow.IsDisposed){productWindow=new ProductsForm(CatalogAdmin,CatalogImport,log,prompts);productWindow.Name="ProductsView";productWindow.ReturnToSales=ShowSales;productWindow.FormClosed+=delegate{ShowSales();};}
                ShowModule(productWindow,"ProductsModule");
            }catch(Exception e){Record("productos",e);status.Text="Productos no disponible; conserve perfil y logs.";ShowSales();}
        }        void ChangeQuantity()
        {
            if(!Editable || SelectedIndex < 0) return;
            int index = SelectedIndex;
            try { draft.ChangeQuantity(index, (int)lineQuantity.Value); Render(index); status.Text = "Cantidad actualizada. Total validado con las reglas existentes."; ticket.Focus(); }
            catch(Exception e) { Record("cantidad", e); SyncQuantity(); status.Text = "Cantidad o total fuera de límites. La línea anterior se conservó."; }
        }
        void RemoveLine()
        {
            if(!Editable || SelectedIndex < 0) return;
            int index = SelectedIndex; draft.Remove(index); Render(index); status.Text = "Línea quitada del borrador."; FocusCode();
        }
        void ClearTicket()
        {
            if(!Editable || draft.Lines.Count == 0) return;
            if(!prompts.Confirm(this, "¿Vaciar el carrito ficticio? Se quitarán las líneas sin registrar una venta.")) return;
            draft.Clear(); Render(-1); status.Text = "Carrito vacío. No se registró una venta."; FocusCode();
        }
        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if(keyData == Keys.F1 || keyData == (Keys.Control | Keys.L)) { ShowSales(); return true; }
            if(keyData == Keys.Escape) { ShowSales(); return true; }
            if(keyData == Keys.F7) { OpenReports(false); return true; }
            if(keyData == Keys.F9) { OpenReports(true); return true; }
            if(keyData == Keys.F6) { OpenProducts(); return true; }
            if(!salesView.Visible) return base.ProcessCmdKey(ref msg,keyData);
            if(keyData == Keys.F2) { AddCode(); return true; }
            if(keyData == Keys.F3) { Search(); return true; }
            if(keyData == Keys.F6) { OpenProducts(); return true; }
            if(keyData == Keys.F4) { if(lineQuantity.Enabled) { lineQuantity.Focus(); lineQuantity.Select(0, lineQuantity.Text.Length); } return true; }
            if(keyData == Keys.F12) { ConfirmSale(); return true; }
            if(keyData == Keys.Enter && (code.ContainsFocus || quantity.ContainsFocus)) { AddCode(); return true; }
            if(keyData == Keys.Enter && lineQuantity.ContainsFocus) { ChangeQuantity(); return true; }
            if(keyData == Keys.Delete && ticket.ContainsFocus) { RemoveLine(); return true; }
            return base.ProcessCmdKey(ref msg, keyData);
        }
        void OnClosing(object sender, FormClosingEventArgs e)
        {
            if(busy || AdminLoading || openingStock || (configWindow!=null&&configWindow.IsWorking) || (stockWindow!=null&&stockWindow.IsWorking) || (cashWindow!=null&&cashWindow.IsWorking) || (productWindow!=null&&productWindow.IsWorking) || (reportWindow!=null&&reportWindow.IsWorking) || (vatWindow!=null&&vatWindow.IsWorking)) { e.Cancel = true; status.Text = "Espere el resultado de almacenamiento antes de cerrar."; return; }
            if(checkout.Pending == null && draft.Lines.Count > 0 && !prompts.Confirm(this, "Hay un borrador sin guardar. ¿Cerrar y descartarlo? No se registrará una venta.")) e.Cancel = true;
        }
        void FillHistory(IList<SaleRequest> sales)
        {
            history.Items.Clear();
            foreach(SaleRequest sale in sales) history.Items.Add(TimeZoneInfo.ConvertTimeFromUtc(sale.CreatedUtc,DondeMonin.Alfa04.Reports.SalesReports.BusinessZone).ToString("yyyy-MM-dd HH:mm:ss") + " | " + sale.Id + " | $" + sale.Total.ToString("N0",CultureInfo.GetCultureInfo("es-CL")) + " | " + sale.Lines.Count + " líneas");
        }
        async Task RefreshHistory()
        {
            if(busy) return;
            busy = true; UpdateControls();
            try { FillHistory(await Task.Factory.StartNew(delegate { return store.Recent(20); })); }
            catch(Exception e) { Record("historial", e); status.Text = "No se pudo actualizar el historial. Conserve el perfil y revise logs. No repita ventas como nuevas."; }
            finally { busy = false; UpdateControls(); }
        }
        async void ConfirmSale()
        {
            if(!initialized || busy || draft.Lines.Count == 0 || (cashWindow!=null&&cashWindow.IsWriting) || (stockWindow!=null&&stockWindow.IsWriting) || (configWindow!=null&&configWindow.IsWriting)) return;
            busy = true; UpdateControls(); status.Text = "Guardando venta ficticia... espere; no repita la operación.";
            try
            {
                if(AdminConfig!=null)await Task.Run(delegate{DondeMonin.Alfa07.Admin.Access.Demand(AdminConfig.Database,"SALE");});
                var snapshot = new List<SaleLine>(draft.Lines);
                string stockLocal=null;
                if(StockAdmin!=null&&checkout.Pending==null){
                    var pendingStock=await Task.Run(delegate{return new DondeMonin.Alfa06.Inventory.StockJournal(profile).Load();});
                    if(pendingStock!=null){status.Text="Resuelva el pendiente de Inventario antes de otra venta.";return;}
                    var place=await Task.Run(delegate{return StockAdmin.Local();});stockLocal=place==null?null:place.Id;
                }
                DondeMonin.Alfa05.Cash.CashPlan payment=null;
                bool printWanted=false;
                DondeMonin.Alfa092.Printing.PrinterConfig printerCfg=null;
                if(PrinterAdmin!=null){try{printerCfg=await Task.Run(delegate{return PrinterAdmin.Load();});}catch(Exception pe){Record("impresora_leer",pe);}}
                bool defaultPrint=printerCfg!=null&&printerCfg.Enabled&&printerCfg.AutoPrint;
                if(CashAdmin!=null&&checkout.Pending==null){
                    var cashPending=await Task.Run(delegate{return new DondeMonin.Alfa05.Cash.CashJournal(profile).Load();});
                    if(cashPending!=null){status.Text="Resuelva la operación pendiente en Corte antes de registrar otra venta.";return;}
                    var shift=await Task.Run(delegate{return CashAdmin.Current();});
                    if(shift!=null){using(var dialog=new PaymentForm(draft.Total,shift.Id,defaultPrint)){if(dialog.ShowDialog(this)!=DialogResult.OK){status.Text="Cobro simulado cancelado; carrito conservado.";return;}payment=dialog.Plan;printWanted=dialog.PrintRequested;}}
                    else if(AdminConfig!=null&&await Task.Run(delegate{return AdminConfig.Value("RequireShift")=="1";})){status.Text="La preferencia requiere abrir turno antes de vender; carrito conservado.";return;}
                    else if(!prompts.Confirm(this,"No hay turno abierto. ¿Continuar en modo legado SIN medios de pago ni asignación de caja? No se inventarán pagos. Solo laboratorio.")){status.Text="Abra un turno en Corte; el carrito está conservado.";return;}
                    else printWanted=defaultPrint;
                } else printWanted=defaultPrint;
                SaleReceipt receipt = await Task.Factory.StartNew(delegate { return checkout.Confirm(snapshot,payment,stockLocal); });
                lastConfirmedSale=receipt.Sale;
                draft.Clear(); Render(-1);
                status.Text = (receipt.WasAlreadyStored ? "Venta recuperada sin duplicar: " : "Venta ficticia guardada: ") + receipt.Sale.Id + " | $" + receipt.Sale.Total.ToString("N0",CultureInfo.GetCultureInfo("es-CL"));
                if(PrinterAdmin!=null&&printWanted){
                    try{
                        string truckName=Path.GetFileName(profile);
                        string actorName=AdminConfig==null?"":DondeMonin.Alfa07.Admin.Access.User(AdminConfig.Database);
                        var pr=await Task.Run(delegate{return PrinterAdmin.PrintSale(receipt.Sale,truckName,actorName,false);});
                        if(pr.Success) status.Text+=" · "+pr.Message;
                        else status.Text+=" · Impresión omitida ("+pr.Message+")";
                    }catch(Exception pe){
                        Record("impresora_venta",pe);
                        status.Text+=" · Venta guardada, pero la impresora no respondió; use Reimprimir ticket.";
                    }
                }
                try { FillHistory(await Task.Factory.StartNew(delegate { return store.Recent(20); })); }
                catch(Exception e) { Record("historial", e); status.Text += " · Historial no actualizado; la venta sí quedó guardada."; }
            }
            catch(Exception e)
            {
                Record("confirmar_ui", e);
                if(checkout.Pending != null) draft.Load(checkout.Pending.Lines);
                Render(0);
                status.Text = "Sin confirmación: puede haberse guardado. F12 reintenta la MISMA solicitud; no cree otra. Conserve perfil y logs.";
            }
            finally { busy = false; UpdateControls(); FocusCode(); }
        }
        async void ReprintLast()
        {
            if(busy || PrinterAdmin == null || lastConfirmedSale == null) return;
            busy = true; UpdateControls(); status.Text = "Reimprimiendo último comprobante...";
            try
            {
                var sale = lastConfirmedSale;
                string truckName = Path.GetFileName(profile);
                string actorName = AdminConfig == null ? "" : DondeMonin.Alfa07.Admin.Access.User(AdminConfig.Database);
                var res = await Task.Run(delegate { return PrinterAdmin.PrintSale(sale, truckName, actorName, true); });
                status.Text = res.Success ? ("Reimpresión enviada: " + res.Message) : ("Reimpresión omitida: " + res.Message);
            }
            catch(Exception e) { Record("reimprimir", e); status.Text = "No se pudo reimprimir (" + e.Message + "). Revise impresora en Configuración."; }
            finally { busy = false; UpdateControls(); FocusCode(); }
        }
        async void Backup()
        {
            if(busy) return; busy = true; UpdateControls(); status.Text = "Preparando respaldo ficticio...";
            try
            {
                string saved = await Task.Factory.StartNew(delegate { return AdminConfig==null?backupService.Create(Path.Combine(profile, "Respaldos")):AdminConfig.Backup(Path.Combine(profile,"Respaldos"),false); });
                status.Text = "Respaldo verificado: " + Path.GetFileName(saved) + ". Solo ventas confirmadas; copia local en el mismo disco.";
            }
            catch(Exception e) { Record("respaldo", e); status.Text = "Respaldo no confirmado. Conserve perfil y logs; la base activa no fue reemplazada."; }
            finally { busy = false; UpdateControls(); }
        }
        void Record(string stage, Exception error) { try { log.Record(stage, error); } catch { } }
    }

    static class Program
    {
        [STAThread] static int Main(string[] args)
        {
            CultureInfo.DefaultThreadCurrentCulture = CultureInfo.GetCultureInfo("es-CL");
            CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.GetCultureInfo("es-CL");
            ErrorLog log = null;
            try
            {
                bool syncLab=args.Length==3&&args[0]=="--laboratorio-sync";
                if(args.Length > 1&&!syncLab) throw new ArgumentException("Solo perfil ALFA08 o laboratorio sync");
                string name = args.Length == 0 ? "Ficticio" : args[0];
                if(syncLab)name=args[2];
                if(!Regex.IsMatch(name, "\\A[A-Za-z0-9_-]{1,40}\\z")) throw new ArgumentException("Perfil alfa04 invalido");
                string profile = ProjectPaths.Inside(Path.Combine(ProjectPaths.FindRoot(), "Alfa092", "Perfiles", name));
                if(syncLab){
                    if(!Regex.IsMatch(args[1],"\\A[A-Za-z0-9_-]{1,80}\\z")||!Regex.IsMatch(name,"\\A[A-Za-z0-9][A-Za-z0-9_-]{0,39}\\z"))throw new ArgumentException("Laboratorio sync invalido");
                    profile=ProjectPaths.Inside(Path.Combine(ProjectPaths.FindRoot(),"Alfa092","Laboratorios",args[1],name));
                    if(!File.Exists(Path.Combine(profile,"alfa01.sqlite")))throw new IOException("Preparar laboratorio primero; no crear perfil alternativo");
                }
                if(Path.Combine(profile,"confirmada-"+new string('0',32)+"-"+new string('0',32)+".json").Length>=260)throw new IOException("Ruta demasiado larga: copie el proyecto completo a una raiz mas corta; no cambie politicas Windows");
                log = new ErrorLog(Path.Combine(profile, "Logs"));
                using(var lease = new ProfileLease(profile))
                {
                    bool fresh=!File.Exists(Path.Combine(profile,"alfa01.sqlite"));
                    var raw = ProfileData.Open(profile,name=="Ficticio");
                    if(fresh&&name=="Ficticio")DondeMonin.Alfa04.Reports.TaxSnapshot.SeedFictional(Path.Combine(profile,"alfa01.sqlite"));
                    var store = new CatalogSalesStore(raw);
                    var checkout = new Checkout(store, new IntentJournal(profile), log);
                    System.Windows.Forms.Application.EnableVisualStyles();
                    System.Windows.Forms.Application.SetCompatibleTextRenderingDefault(false);
                    var form=new MainForm(store, checkout, new SqliteBackup(Path.Combine(profile, "alfa01.sqlite")), profile, log) {AdminConfig=new DondeMonin.Alfa07.Admin.AdminService(Path.Combine(profile,"alfa01.sqlite")),StockAdmin=new DondeMonin.Alfa06.Inventory.StockService(Path.Combine(profile,"alfa01.sqlite")),CashAdmin=new DondeMonin.Alfa05.Cash.CashService(Path.Combine(profile,"alfa01.sqlite")),ReportsService=new DondeMonin.Alfa04.Reports.SalesReports(Path.Combine(profile,"alfa01.sqlite")),CatalogAdmin=new ProductCatalog(Path.Combine(profile,"alfa01.sqlite")),CatalogImport=new CatalogImporter(Path.Combine(profile,"alfa01.sqlite")),PrinterAdmin=new DondeMonin.Alfa092.Printing.PrinterService(Path.Combine(profile,"alfa01.sqlite"),profile)};
                    form.Text+=" · Perfil "+name;
                    System.Windows.Forms.Application.Run(form);
                }
                return 0;
            }
            catch(Exception e)
            {
                if(log != null) log.Record("inicio", e);
                MessageBox.Show("ALFA 0.9.2 no disponible (" + e.GetType().Name + "). Conserve perfil y logs. No se crea una base alternativa ni se accede a ALFA 0.1.", "DONDE MONIN · Laboratorio");
                return 1;
            }
        }
    }
}
