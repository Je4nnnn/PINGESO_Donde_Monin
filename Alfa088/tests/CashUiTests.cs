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

class CashUiTests
{
    static string root;static int count;static bool fatal;
    static void Check(bool value,string text){if(!value)throw new Exception("FAIL "+text);count++;Console.WriteLine("PASS "+text);}
    static T Find<T>(Control c,string name)where T:Control{if(c.Name==name)return (T)c;foreach(Control child in c.Controls){var result=Find<T>(child,name);if(result!=null)return result;}return null;}
    static async Task Wait(Func<bool> ready){var watch=Stopwatch.StartNew();while(!ready()&&watch.ElapsedMilliseconds<15000){if(fatal)throw new Exception("Excepcion UI critica");await Task.Delay(10);}if(!ready())throw new Exception("Timeout UI caja");}
    sealed class Prompts:IUserPrompts{public bool Confirm(IWin32Window window,string text){return true;}}
    static void Add(MainForm main,string code){Find<TextBox>(main,"ProductCode").Text=code;Find<Button>(main,"AddProduct").PerformClick();}
    static async Task Run()
    {
        string profile=Path.Combine(root,"Perfil");Directory.CreateDirectory(profile);string db=Path.Combine(profile,"alfa01.sqlite");var raw=ProfileData.Open(profile,true);TaxSnapshot.SeedFictional(db);var store=new CatalogSalesStore(raw);var cash=new CashService(db);var log=new ErrorLog(Path.Combine(profile,"Logs"));var checkout=new Checkout(store,new IntentJournal(profile),log);
        Func<MainForm> create=delegate{return new MainForm(store,checkout,new SqliteBackup(db),profile,log,new Prompts()){CashAdmin=cash,ReportsService=new SalesReports(db),CatalogAdmin=new ProductCatalog(db),CatalogImport=new CatalogImporter(db),ShowInTaskbar=false,Opacity=0};};
        using(var main=create()){
            main.Show();await Wait(delegate{return Find<Button>(main,"RefreshHistory").Enabled;});
            Check(Find<Button>(main,"CutModule").Enabled&&!Find<Button>(main,"InventoryPending").Enabled,"solo Corte nuevo habilitado en navegacion clasica");
            Find<Button>(main,"CutModule").PerformClick();var form=Find<CashForm>(main,"CashView");await Wait(delegate{return !form.IsWorking&&Find<Button>(form,"OpenShift").Enabled;});
            Check(form!=null&&!form.TopLevel,"Corte incrustado sin ventanas superpuestas");
            Find<TextBox>(form,"CashTruck").Text="LAB-UI";Find<TextBox>(form,"CashOperator").Text="Operador ficticio UI";Find<NumericUpDown>(form,"CashOpening").Value=5000;
            Find<Button>(form,"OpenShift").PerformClick();await Wait(delegate{return !form.IsWorking&&Find<Button>(form,"CloseShift").Enabled;});
            Check(cash.Current().Opening==5000&&cash.Current().Truck=="LAB-UI","apertura UI durable con fondo local y operador");
            using(var locked=new Db(db,false,false)){
                locked.Exec("BEGIN EXCLUSIVE");Find<Button>(form,"RefreshCash").PerformClick();await Wait(delegate{return form.IsWorking;});main.ShowSales();
                Check(Find<TextBox>(main,"ProductCode").Enabled&&Find<TextBox>(main,"ProductCode").Visible,"Ventas accesible durante consulta Corte");
                int ticks=0;using(var timer=new Timer{Interval=20}){timer.Tick+=delegate{ticks++;};timer.Start();await Wait(delegate{return !form.IsWorking;});timer.Stop();}
                Check(ticks>3&&!Find<Button>(form,"OpenShift").Enabled&&!Find<Button>(form,"CloseShift").Enabled,"consulta BUSY conserva loop y bloquea escrituras sobre estado desconocido");locked.Exec("ROLLBACK");
            }
            Find<Button>(main,"CutModule").PerformClick();Find<Button>(form,"RefreshCash").PerformClick();await Wait(delegate{return !form.IsWorking&&Find<Button>(form,"CloseShift").Enabled;});
            main.ShowSales();Add(main,"TEST-A");Add(main,"TEST-B");
            bool paymentSeen=false;
            using(var timer=new Timer{Interval=20}){
                timer.Tick+=delegate{PaymentForm dialog=null;foreach(Form f in Application.OpenForms)if(f is PaymentForm)dialog=(PaymentForm)f;if(dialog==null)return;timer.Stop();paymentSeen=true;
                    Find<NumericUpDown>(dialog,"PaymentCash").Value=1000;Find<NumericUpDown>(dialog,"PaymentCard").Value=2000;Find<NumericUpDown>(dialog,"PaymentTransfer").Value=570;Find<NumericUpDown>(dialog,"PaymentReceived").Value=1500;
                    Check(Find<Label>(dialog,"PaymentStatus").Text.Contains("500")&&Find<Button>(dialog,"ConfirmPayments").Enabled,"pago mixto UI y cambio correcto");
                    using(var image=new Bitmap(dialog.Width,dialog.Height)){dialog.DrawToBitmap(image,new Rectangle(Point.Empty,dialog.Size));image.Save(Path.Combine(root,"Pagos.png"));}
                    Find<Button>(dialog,"ConfirmPayments").PerformClick();};timer.Start();Find<Button>(main,"Checkout").PerformClick();await Wait(delegate{return Find<Button>(main,"RefreshHistory").Enabled;});timer.Stop();
            }
            Check(paymentSeen&&raw.Recent(20).Count==1&&raw.Recent(20)[0].Payment.Cash==1000&&raw.Recent(20)[0].Payment.Change==500,"venta UI guarda pagos atomicos y limpia pendiente");
            Add(main,"TEST-C");using(var timer=new Timer{Interval=20}){timer.Tick+=delegate{PaymentForm dialog=null;foreach(Form f in Application.OpenForms)if(f is PaymentForm)dialog=(PaymentForm)f;if(dialog==null)return;timer.Stop();Find<Button>(dialog,"CancelPayments").PerformClick();};timer.Start();Find<Button>(main,"Checkout").PerformClick();await Wait(delegate{return Find<Button>(main,"RefreshHistory").Enabled;});timer.Stop();}
            Check(raw.Recent(20).Count==1&&Find<DataGridView>(main,"Ticket").Rows.Count==1&&checkout.Pending==null,"cancelar pagos no registra venta ni pierde borrador");
            Find<Button>(main,"CutModule").PerformClick();Find<Button>(form,"RefreshCash").PerformClick();await Wait(delegate{return !form.IsWorking;});
            Find<NumericUpDown>(form,"CashAmount").Value=700;Find<TextBox>(form,"CashReason").Text="Entrada ficticia";Find<Button>(form,"CashEntry").PerformClick();await Wait(delegate{return !form.IsWorking&&Find<Button>(form,"CashExit").Enabled;});
            Find<NumericUpDown>(form,"CashAmount").Value=200;Find<TextBox>(form,"CashReason").Text="Salida ficticia";Find<Button>(form,"CashExit").PerformClick();await Wait(delegate{return !form.IsWorking&&Find<Button>(form,"CloseShift").Enabled;});
            Check(cash.Current().Expected==6500,"movimientos UI concilian efectivo esperado");
            foreach(var size in new[]{new Size(1366,768),new Size(1024,768),new Size(800,600)}){
                main.Size=size;main.PerformLayout();var close=Find<Button>(form,"CloseShift");
                Check(close.Visible&&main.ClientRectangle.Contains(main.RectangleToClient(close.RectangleToScreen(close.ClientRectangle)))&&Find<DataGridView>(form,"CashHistory").Height>40,"Corte geometria y cierre accesible "+size.Width);
                using(var image=new Bitmap(main.Width,main.Height)){main.DrawToBitmap(image,new Rectangle(Point.Empty,main.Size));image.Save(Path.Combine(root,"Corte_"+size.Width+".png"));}
            }
            Find<NumericUpDown>(form,"CashCounted").Value=6400;cash.TestCheckpoint=delegate(string stage){if(stage=="before-commit")System.Threading.Thread.Sleep(400);};
            Find<Button>(form,"CloseShift").PerformClick();Check(form.IsWriting,"cierre en trabajador con estado explicito");main.ShowSales();Find<Button>(main,"Checkout").PerformClick();
            Check(checkout.Pending==null&&Find<DataGridView>(main,"Ticket").Rows.Count==1,"F12 no registra durante escritura de cierre");
            await Wait(delegate{return !form.IsWorking;});cash.TestCheckpoint=null;Find<Button>(main,"ClearTicket").PerformClick();
            Check(cash.Current()==null&&cash.History()[0].Difference==-100&&cash.History()[0].Gross==3570&&raw.Recent(20).Count==1,"cierre diferencia e historial no alteran ventas");
            Find<Button>(main,"ReportsModule").PerformClick();var report=Find<ReportsForm>(main,"ReportsView");await Wait(delegate{return !report.IsWorking&&Find<Label>(report,"ReportStatus").Text.Length>0;});
            Check(Find<DataGridView>(report,"ReportCuts").Rows.Count==1&&Find<DataGridView>(report,"ReportOperations").Rows.Count==1,"Reportes consulta ventas y cortes del periodo");
            Find<Button>(main,"VatModule").PerformClick();var vat=Find<ReportsForm>(main,"VatView");await Wait(delegate{return !vat.IsWorking&&Find<Label>(vat,"ReportStatus").Text.Length>0;});Check(Find<Label>(vat,"Metric5").Text.Contains("190"),"IVA conserva calculo independiente del medio de pago");
            Find<Button>(main,"CutModule").PerformClick();Check(Find<CashForm>(main,"CashView")==form,"navegacion reutiliza Corte");
            Find<Button>(form,"RefreshCash").PerformClick();await Wait(delegate{return !form.IsWorking&&Find<Button>(form,"OpenShift").Enabled;});
            cash.TestCheckpoint=delegate(string stage){if(stage=="after-commit")throw new IOException("Respuesta perdida ficticia");};Find<Button>(form,"OpenShift").PerformClick();await Wait(delegate{return !form.IsWorking&&Find<Button>(form,"RetryCash").Enabled;});
            Check(new CashJournal(profile).Load()!=null&&cash.Current()!=null&&!Find<TextBox>(form,"CashTruck").Enabled,"respuesta incierta congela comando y conserva journal");cash.TestCheckpoint=null;main.Close();Check(main.IsDisposed,"cierre UI conserva pendiente durable de caja");
        }
        using(var reopened=create()){
            reopened.Show();await Wait(delegate{return Find<Button>(reopened,"RefreshHistory").Enabled;});Find<Button>(reopened,"CutModule").PerformClick();var form=Find<CashForm>(reopened,"CashView");await Wait(delegate{return !form.IsWorking&&Find<Button>(form,"RetryCash").Enabled;});
            Find<Button>(form,"RetryCash").PerformClick();await Wait(delegate{return !form.IsWorking&&Find<Button>(form,"CloseShift").Enabled;});
            Check(cash.History().Count==2&&new CashJournal(profile).Load()==null&&raw.Recent(20).Count==1,"reinicio y reintento de apertura no duplican turnos ni ventas");reopened.Close();
        }
        File.WriteAllText(new CashJournal(profile).PendingPath,"{\"Version\":1}");
        using(var damaged=create()){
            damaged.Show();await Wait(delegate{return Find<Button>(damaged,"RefreshHistory").Enabled;});Find<Button>(damaged,"CutModule").PerformClick();
            Check(!damaged.IsDisposed&&Find<Label>(damaged,"Status").Text.Contains("No se pudo abrir caja"),"pendiente de caja ilegible no produce cierre no controlado");
            Add(damaged,"TEST-A");Find<Button>(damaged,"Checkout").PerformClick();await Wait(delegate{return Find<Button>(damaged,"RefreshHistory").Enabled;});
            Check(raw.Recent(20).Count==1&&checkout.Pending==null,"pendiente de caja ilegible impide una nueva venta financiera");damaged.Close();
        }
        raw.CheckIntegrity();Check(!fatal,"UI sin NRE ObjectDisposed ni accesos cruzados detectados");Console.WriteLine("PASS TOTAL "+count);
    }
    [STAThread]static int Main(string[] args)
    {
        root=args[0];if(Directory.Exists(root))return 2;Directory.CreateDirectory(root);System.Globalization.CultureInfo.DefaultThreadCurrentCulture=System.Globalization.CultureInfo.GetCultureInfo("es-CL");
        AppDomain.CurrentDomain.FirstChanceException+=delegate(object sender,System.Runtime.ExceptionServices.FirstChanceExceptionEventArgs e){File.AppendAllText(Path.Combine(root,"excepciones.txt"),e.Exception+Environment.NewLine);if(e.Exception is NullReferenceException||e.Exception is ObjectDisposedException)fatal=true;};
        Control.CheckForIllegalCrossThreadCalls=true;Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
        int code=1;EventHandler start=null;start=async delegate{Application.Idle-=start;try{await Run();code=0;}catch(Exception error){Console.Error.WriteLine(error);}finally{Application.ExitThread();}};Application.Idle+=start;try{Application.Run(new ApplicationContext());}catch(Exception error){Console.Error.WriteLine(error);return 1;}return code;
    }
}
