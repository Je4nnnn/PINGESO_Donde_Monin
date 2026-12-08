using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Forms;
using DondeMonin.Alfa01.Domain;
using DondeMonin.Alfa01.Application;
using DondeMonin.Alfa01.Infrastructure;
using DondeMonin.Alfa01.Persistence;
using DondeMonin.Alfa01.Recovery;

namespace DondeMonin.Alfa01.UI
{
    public sealed class MainForm : Form
    {
        readonly ISaleStore store;
        readonly IBackupService backupService;
        readonly IErrorLog log;
        readonly Checkout checkout;
        readonly string profile;
        readonly List<SaleLine> lines=new List<SaleLine>();
        readonly ComboBox products=new ComboBox();
        readonly NumericUpDown quantity=new NumericUpDown();
        readonly ListBox cart=new ListBox();
        readonly ListBox history=new ListBox();
        readonly Label status=new Label();
        readonly Label total=new Label();
        readonly Button confirm=new Button();
        readonly Button add=new Button();
        readonly Button remove=new Button();
        readonly Button clear=new Button();
        readonly Button refresh=new Button();
        readonly Button backup=new Button();
        bool busy;
        public MainForm(ISaleStore store,Checkout checkout,IBackupService backupService,string profile,IErrorLog log)
        {
            this.store=store;this.checkout=checkout;this.backupService=backupService;this.profile=profile;this.log=log;
            Text="DONDE MONIN - ALFA 0.1 - SOLO PRUEBAS";ClientSize=new Size(900,650);MinimumSize=new Size(760,580);StartPosition=FormStartPosition.CenterScreen;
            Font=new Font("Segoe UI",10);KeyPreview=true;
            TableLayoutPanel layout=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=1,RowCount=7,Padding=new Padding(8)};
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute,40));layout.RowStyles.Add(new RowStyle(SizeType.Absolute,44));layout.RowStyles.Add(new RowStyle(SizeType.Percent,60));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute,40));layout.RowStyles.Add(new RowStyle(SizeType.Absolute,44));layout.RowStyles.Add(new RowStyle(SizeType.Absolute,62));layout.RowStyles.Add(new RowStyle(SizeType.Percent,40));Controls.Add(layout);
            layout.Controls.Add(new Label{Text="DATOS FICTICIOS | Perfil local SQLite | No usar para ventas reales",Dock=DockStyle.Fill,ForeColor=Color.DarkRed});
            FlowLayoutPanel pick=new FlowLayoutPanel{Dock=DockStyle.Fill};products.DropDownStyle=ComboBoxStyle.DropDownList;products.Width=380;products.AccessibleName="Producto ficticio";
            foreach(Product p in store.Catalog())products.Items.Add(p);if(products.Items.Count>0)products.SelectedIndex=0;
            quantity.Minimum=1;quantity.Maximum=999;quantity.Value=1;quantity.Width=70;quantity.AccessibleName="Cantidad";
            add.Text="Agregar (F2)";add.AutoSize=true;add.Click+=delegate{AddLine();};pick.Controls.Add(products);pick.Controls.Add(quantity);pick.Controls.Add(add);layout.Controls.Add(pick);
            cart.Dock=DockStyle.Fill;cart.AccessibleName="Carrito ficticio";layout.Controls.Add(cart);
            total.Dock=DockStyle.Fill;layout.Controls.Add(total);
            FlowLayoutPanel actions=new FlowLayoutPanel{Dock=DockStyle.Fill};
            remove.Text="Quitar";remove.AutoSize=true;remove.Click+=delegate{if(cart.SelectedIndex>=0){lines.RemoveAt(cart.SelectedIndex);Render();}};
            clear.Text="Vaciar";clear.AutoSize=true;clear.Click+=delegate{lines.Clear();Render();};
            confirm.Text="Confirmar prueba (F12)";confirm.AutoSize=true;confirm.Click+=delegate{ConfirmSale();};
            refresh.Text="Recuperadas";refresh.AutoSize=true;refresh.Click+=delegate{RefreshHistory();};
            backup.Text="Respaldar";backup.AutoSize=true;backup.Click+=delegate{Backup();};
            actions.Controls.AddRange(new Control[]{remove,clear,confirm,refresh,backup});layout.Controls.Add(actions);
            status.Dock=DockStyle.Fill;status.AutoEllipsis=true;layout.Controls.Add(status);
            history.Dock=DockStyle.Fill;history.AccessibleName="Ventas ficticias recuperadas";layout.Controls.Add(history);
            FormClosing+=delegate(object sender,FormClosingEventArgs e){if(busy){e.Cancel=true;status.Text="Espere el resultado de almacenamiento antes de cerrar.";}};
            KeyDown+=delegate(object sender,KeyEventArgs e){if(e.KeyCode==Keys.F2&&add.Enabled){AddLine();e.Handled=true;}if(e.KeyCode==Keys.F12&&confirm.Enabled){ConfirmSale();e.Handled=true;}};
            if(checkout.Pending!=null){lines.AddRange(checkout.Pending.Lines);status.Text="Solicitud pendiente recuperada: "+checkout.Pending.Id+". Reintentar conserva el mismo UUID; no confirma automaticamente.";}
            else status.Text="Listo para pruebas locales. Confirmacion solo tras guardar.";
            Render();RefreshHistory();
            if(checkout.Pending==null&&history.Items.Count>0)status.Text="Hay ventas ficticias guardadas abajo. Revise UUID/total antes de repetir una operacion tras reinicio.";
        }
        void AddLine()
        {
            try
            {
                if(lines.Count>=100)throw new ArgumentException("Maximo 100 lineas");
                lines.Add(new SaleLine((Product)products.SelectedItem,(int)quantity.Value));Render();
            }
            catch(Exception e){Record("datos",e);status.Text="Revise producto, cantidad o limites del carrito.";}
        }
        void Render()
        {
            cart.Items.Clear();long amount=0;
            foreach(SaleLine x in lines){cart.Items.Add(x.Quantity+" x "+x.Product.Name+" = $"+x.Total.ToString("N0"));amount=checked(amount+x.Total);}
            total.Text="TOTAL CLP FICTICIO: $"+amount.ToString("N0")+" | Sin documentos tributarios";
            bool editable=!busy&&checkout.Pending==null;
            add.Enabled=remove.Enabled=clear.Enabled=products.Enabled=quantity.Enabled=editable;
            confirm.Enabled=!busy&&lines.Count>0;refresh.Enabled=backup.Enabled=!busy;
        }
        void RefreshHistory()
        {
            try{history.Items.Clear();foreach(SaleRequest sale in store.Recent(20))history.Items.Add(sale.CreatedUtc.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss")+" | "+sale.Id+" | $"+sale.Total.ToString("N0")+" | "+sale.Lines.Count+" lineas guardadas");}
            catch(Exception e){Record("historial",e);status.Text="No se pudo consultar historial. Conserve el perfil y revise el registro.";}
        }
        async void ConfirmSale()
        {
            if(busy||lines.Count==0)return;
            busy=true;Render();status.Text="Guardando transaccion ficticia... no repita una nueva venta.";
            try
            {
                List<SaleLine> snapshot=new List<SaleLine>(lines);
                SaleReceipt receipt=await Task.Factory.StartNew(delegate{return checkout.Confirm(snapshot);});
                lines.Clear();status.Text=(receipt.WasAlreadyStored?"Venta ficticia recuperada, sin duplicar: ":"Venta ficticia guardada: ")+receipt.Sale.Id+" | $"+receipt.Sale.Total.ToString("N0");
                RefreshHistory();
            }
            catch(Exception)
            {
                status.Text="Sin confirmacion en pantalla. La solicitud puede haberse guardado: reintente la misma; no cree otra. Conserve perfil y logs.";
                if(checkout.Pending!=null){lines.Clear();lines.AddRange(checkout.Pending.Lines);}
            }
            finally{busy=false;Render();}
        }
        async void Backup()
        {
            if(busy)return;busy=true;Render();
            try{string saved=await Task.Factory.StartNew(delegate{return backupService.Create(Path.Combine(profile,"Respaldos"));});status.Text="Snapshot ficticio verificado: "+Path.GetFileName(saved);}
            catch(Exception e){Record("respaldo",e);status.Text="Respaldo no confirmado; no se reemplazo la base activa.";}
            finally{busy=false;Render();}
        }
        void Record(string stage,Exception error){try{log.Record(stage,error);}catch{}}
    }
    static class Program
    {
        [STAThread] static int Main(string[] args)
        {
            ErrorLog startupLog=null;
            try
            {
                string root=ProjectPaths.FindRoot();string profile=ProjectPaths.Inside(args.Length==1?args[0]:Path.Combine(root,"Alfa01","Perfiles","Laboratorio"));
                startupLog=new ErrorLog(Path.Combine(profile,"Logs"));
                using(ProfileLease lease=new ProfileLease(profile))
                {
                    var store=ProfileData.Open(profile);
                    var checkout=new Checkout(store,new IntentJournal(profile),startupLog);
                    System.Windows.Forms.Application.EnableVisualStyles();System.Windows.Forms.Application.SetCompatibleTextRenderingDefault(false);
                    System.Windows.Forms.Application.Run(new MainForm(store,checkout,new SqliteBackup(Path.Combine(profile,"alfa01.sqlite")),profile,startupLog));
                }
                return 0;
            }
            catch(Exception e)
            {
                if(startupLog!=null)startupLog.Record("inicio",e);
                // No regenerar perfiles corruptos, no fallback a memoria o a otra base silenciosa.
                MessageBox.Show("ALFA no disponible ("+e.GetType().Name+"). No se registraron nuevas operaciones desde esta ventana. Conserve perfil/journal; revise almacenamiento o instancia ya abierta.","DONDE MONIN - PRUEBAS");return 1;
            }
        }
    }
}
