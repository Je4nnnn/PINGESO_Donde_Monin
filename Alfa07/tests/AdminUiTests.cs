using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Forms;
using DondeMonin.Alfa01.Application;
using DondeMonin.Alfa01.Infrastructure;
using DondeMonin.Alfa01.Persistence;
using DondeMonin.Alfa01.Recovery;
using DondeMonin.Alfa03.Catalog;
using DondeMonin.Alfa03.UI;
using DondeMonin.Alfa04.Reports;
using DondeMonin.Alfa05.Cash;
using DondeMonin.Alfa06.Inventory;
using DondeMonin.Alfa07.Admin;

class AdminUiTests
{
    static int count;static string root;static bool fatal;
    static T Find<T>(Control c,string name)where T:Control{if(c.Name==name)return (T)c;foreach(Control child in c.Controls){var result=Find<T>(child,name);if(result!=null)return result;}return null;}
    static void Check(bool ok,string text){if(!ok)throw new Exception("FAIL "+text);count++;Console.WriteLine("PASS "+text);}
    static async Task Wait(Func<bool> ready){var w=Stopwatch.StartNew();while(!ready()&&w.ElapsedMilliseconds<20000){if(fatal)throw new Exception("Excepcion critica UI");await Task.Delay(10);}if(!ready())throw new Exception("Timeout configuracion");}
    sealed class Prompts:IUserPrompts{public bool Confirm(IWin32Window owner,string text){return true;}}
    static async Task ConfigAction(ConfigurationForm form,string button){var control=Find<Button>(form,button);for(Control p=control.Parent;p!=null;p=p.Parent)if(p is TabPage&&p.Parent is TabControl)((TabControl)p.Parent).SelectedTab=(TabPage)p;control.PerformClick();await Wait(delegate{return !form.IsWorking;});}
    static async Task Preference(ConfigurationForm form,string key,string value){Find<ComboBox>(form,"PreferenceKey").SelectedItem=key;Find<TextBox>(form,"PreferenceValue").Text=value;await ConfigAction(form,"SavePreference");}
    static async Task Login(ConfigurationForm form,string user,string password){Find<TextBox>(form,"LoginUser").Text=user;Find<TextBox>(form,"LoginPassword").Text=password;await ConfigAction(form,"Login");}
    static async Task Run()
    {
        string profile=Path.Combine(root,"Perfil");Directory.CreateDirectory(profile);string db=Path.Combine(profile,"alfa01.sqlite");var raw=ProfileData.Open(profile,true);TaxSnapshot.SeedFictional(db);var store=new CatalogSalesStore(raw);var log=new ErrorLog(Path.Combine(profile,"Logs"));var config=new AdminService(db);var checkout=new Checkout(store,new IntentJournal(profile),log);
        Func<MainForm> create=delegate{return new MainForm(store,checkout,new SqliteBackup(db),profile,log,new Prompts()){AdminConfig=config,StockAdmin=new StockService(db),CashAdmin=new CashService(db),CatalogAdmin=new ProductCatalog(db),CatalogImport=new CatalogImporter(db),ReportsService=new SalesReports(db),Opacity=0,ShowInTaskbar=false};};
        using(var main=create()){
            main.Show();await Wait(delegate{return Find<Button>(main,"RefreshHistory").Enabled;});Find<Button>(main,"ConfigurationModule").PerformClick();var form=Find<ConfigurationForm>(main,"ConfigurationView");await Wait(delegate{return !form.IsWorking&&Find<Button>(form,"CreateAdministrator").Enabled;});
            Check(!form.TopLevel&&form.Parent!=null&&!config.Configured(),"configuracion integrada sin cuentas ni claves implicitas");Find<TextBox>(form,"LoginUser").Text="adminui";Find<TextBox>(form,"LoginPassword").Text="Clave-ficticia-admin-123";await ConfigAction(form,"CreateAdministrator");
            Check(config.Configured()&&Access.Role(db)=="ADMIN"&&Find<TextBox>(form,"LoginPassword").Text=="","bootstrap UI y borrado de campo clave");
            await Preference(form,"Brand","DONDE MONIN DEMO");Check(config.Value("Brand")=="DONDE MONIN DEMO"&&Find<Label>(main,"BrandTitle").Text.Contains("DEMO"),"nombre comercial se guarda y actualiza cabecera");
            Find<TextBox>(form,"EditUsername").Text="operadorui";Find<TextBox>(form,"EditPassword").Text="Clave-ficticia-operador-123";Find<ComboBox>(form,"EditRole").SelectedItem="OPERATOR";await ConfigAction(form,"SaveOperator");Check(config.Users().Count==2&&Find<DataGridView>(form,"Operators").Columns.Count==4,"alta de operador sin exponer hash ni clave");
            await Preference(form,"StockMinimum","3");await Preference(form,"StockPolicy","ALLOW_NEGATIVE");Find<Button>(main,"InventoryModule").PerformClick();await Wait(delegate{return Find<InventoryForm>(main,"InventoryView")!=null&&!Find<InventoryForm>(main,"InventoryView").IsWorking;});var inventory=Find<InventoryForm>(main,"InventoryView");Check(Find<NumericUpDown>(inventory,"StockMinimum").Value==3&&Find<ComboBox>(inventory,"StockPolicy").SelectedIndex==1,"preferencias prellenan nueva ficha sin cambiar stock existente");
            Find<Button>(main,"ConfigurationModule").PerformClick();await Preference(form,"RequireShift","1");main.ShowSales();Find<TextBox>(main,"ProductCode").Text="TEST-A";Find<Button>(main,"AddProduct").PerformClick();Find<Button>(main,"Checkout").PerformClick();await Wait(delegate{return Find<Button>(main,"RefreshHistory").Enabled;});Check(raw.Recent(20).Count==0&&checkout.Pending==null&&Find<DataGridView>(main,"Ticket").Rows.Count==1,"regla turno obligatorio preserva borrador sin crear venta pendiente");
            Find<Button>(main,"CutModule").PerformClick();var cash=Find<CashForm>(main,"CashView");await Wait(delegate{return !cash.IsWorking&&Find<Button>(cash,"OpenShift").Enabled;});Find<Button>(cash,"OpenShift").PerformClick();await Wait(delegate{return !cash.IsWorking&&Find<Button>(cash,"CloseShift").Enabled;});
            Find<Button>(main,"ConfigurationModule").PerformClick();await Login(form,"operadorui","Clave-ficticia-operador-123");Check(Access.Role(db)=="OPERATOR"&&!Find<Button>(form,"SavePreference").Enabled&&!Find<Button>(form,"SaveOperator").Enabled,"operador no habilita cambios administrativos");
            Find<Button>(main,"InventoryModule").PerformClick();await Wait(delegate{return Find<TextBox>(main,"ProductCode").Visible;});Check(!inventory.Visible,"operador no abre modificaciones de inventario por navegacion");
            main.ShowSales();using(var timer=new Timer{Interval=20}){timer.Tick+=delegate{PaymentForm p=null;foreach(Form f in Application.OpenForms)if(f is PaymentForm)p=(PaymentForm)f;if(p==null)return;timer.Stop();Find<Button>(p,"ConfirmPayments").PerformClick();};timer.Start();Find<Button>(main,"Checkout").PerformClick();await Wait(delegate{return Find<Button>(main,"RefreshHistory").Enabled;});timer.Stop();}
            Check(raw.Recent(20).Count==1&&raw.Recent(20)[0].Payment.Cash==1190,"operador confirma venta y pago autorizado");using(var connection=new Db(db,true,false))Check(connection.ScalarText("SELECT actor FROM admin_audit WHERE action='SALE' ORDER BY rowid DESC LIMIT 1")=="operadorui","auditoria financiera usa identidad autenticada");
            Find<Button>(main,"ConfigurationModule").PerformClick();await Login(form,"adminui","Clave-ficticia-admin-123");main.ShowSales();Find<Button>(main,"Backup").PerformClick();await Wait(delegate{return Find<Button>(main,"RefreshHistory").Enabled;});Check(Find<Label>(main,"Status").Text.Contains("Respaldo verificado")&&Directory.GetFiles(Path.Combine(profile,"Respaldos"),"*.sqlite").Length==1,"respaldo desde Ventas conserva autorizacion y verificacion");
            Find<Button>(main,"ConfigurationModule").PerformClick();await ConfigAction(form,"RunDiagnostics");Check(Find<TextBox>(form,"SystemDiagnostics").Text.Contains("Windows Forms/Windows")&&Find<TextBox>(form,"SystemDiagnostics").Text.Contains("sin integración"),"diagnostico local no simula hardware ni macOS nativo");
            log.Record("ficticio",new IOException("Texto privado ficticio no debe registrarse"));await ConfigAction(form,"ViewErrors");Check(Find<TextBox>(form,"SystemDiagnostics").Text.Contains("System.IO.IOException")&&!Find<TextBox>(form,"SystemDiagnostics").Text.Contains("Texto privado ficticio"),"consulta de errores tecnicos no expone payload");
            Find<TabControl>(form,"ConfigurationTabs").SelectedIndex=0;
            foreach(var size in new[]{new Size(1366,768),new Size(1024,768),new Size(800,600)}){main.Size=size;main.PerformLayout();var button=Find<Button>(form,"Login");Check(button.Visible&&main.ClientRectangle.Contains(main.RectangleToClient(button.RectangleToScreen(button.ClientRectangle))),"configuracion geometria "+size.Width);using(var image=new Bitmap(main.Width,main.Height)){main.DrawToBitmap(image,new Rectangle(Point.Empty,main.Size));image.Save(Path.Combine(root,"Configuracion_"+size.Width+".png"));}}
            await ConfigAction(form,"Logout");main.ShowSales();Find<TextBox>(main,"ProductCode").Text="TEST-A";Find<Button>(main,"AddProduct").PerformClick();Find<Button>(main,"Checkout").PerformClick();await Wait(delegate{return Find<Button>(main,"RefreshHistory").Enabled;});Check(raw.Recent(20).Count==1&&checkout.Pending==null,"cerrar sesion bloquea escritura sin crear nueva pendiente");Find<Button>(main,"CutModule").PerformClick();Check(Find<Label>(main,"Status").Text.Contains("No se pudo abrir caja")&&new CashJournal(profile).Load()==null,"sin sesion no crea comandos de caja por navegacion");main.Close();
        }
        using(var main=create()){main.Show();await Wait(delegate{return Find<Label>(main,"BrandTitle").Text.Contains("DEMO");});await Wait(delegate{return !main.AdminLoading;});Check(config.Value("Brand")=="DONDE MONIN DEMO"&&Access.Role(db)=="","reinicio conserva configuracion y no inventa sesion");main.Close();}
        raw.CheckIntegrity();Check(!fatal,"configuracion sin NRE ObjectDisposed ni acceso UI cruzado detectados");Console.WriteLine("PASS TOTAL "+count);
    }
    [STAThread]static int Main(string[] args){root=args[0];if(Directory.Exists(root))return 2;Directory.CreateDirectory(root);System.Globalization.CultureInfo.DefaultThreadCurrentCulture=System.Globalization.CultureInfo.GetCultureInfo("es-CL");AppDomain.CurrentDomain.FirstChanceException+=delegate(object sender,System.Runtime.ExceptionServices.FirstChanceExceptionEventArgs e){File.AppendAllText(Path.Combine(root,"excepciones.txt"),e.Exception+Environment.NewLine);if(e.Exception is NullReferenceException||e.Exception is ObjectDisposedException)fatal=true;};Control.CheckForIllegalCrossThreadCalls=true;Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);int code=1;EventHandler start=null;start=async delegate{Application.Idle-=start;try{await Run();code=0;}catch(Exception e){Console.Error.WriteLine(e);}finally{Application.ExitThread();}};Application.Idle+=start;try{Application.Run(new ApplicationContext());}catch(Exception e){Console.Error.WriteLine(e);return 1;}return code;}
}
