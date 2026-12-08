using System;
using System.IO;
using System.Drawing;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using DondeMonin.Alfa01.Application;
using DondeMonin.Alfa01.Infrastructure;
using DondeMonin.Alfa01.Persistence;
using DondeMonin.Alfa01.Recovery;
using DondeMonin.Alfa03.Catalog;
using DondeMonin.Alfa03.UI;
using DondeMonin.Alfa05.Cash;
class CashOpenPath {
    delegate bool WindowVisitor(IntPtr h,IntPtr p);
    [DllImport("kernel32.dll")]static extern uint GetCurrentThreadId();
    [DllImport("user32.dll")]static extern bool EnumThreadWindows(uint thread,WindowVisitor callback,IntPtr p);
    [DllImport("user32.dll")]static extern uint GetWindowThreadProcessId(IntPtr h,out uint pid);
    [DllImport("user32.dll")]static extern int GetClassName(IntPtr h,StringBuilder name,int count);
    [DllImport("user32.dll")]static extern IntPtr GetDlgItem(IntPtr h,int id);
    [DllImport("user32.dll")]static extern bool PostMessage(IntPtr h,uint message,IntPtr w,IntPtr l);
    [DllImport("user32.dll")]static extern bool PrintWindow(IntPtr h,IntPtr dc,uint flags);
    [DllImport("user32.dll")]static extern bool GetWindowRect(IntPtr h,out Rect r);
    [StructLayout(LayoutKind.Sequential)]struct Rect{public int Left,Top,Right,Bottom;}
    static string folder,mode;static int count,confirmations;static bool fatal;
    static T Find<T>(Control c,string name)where T:Control{if(c.Name==name)return (T)c;foreach(Control child in c.Controls){var x=Find<T>(child,name);if(x!=null)return x;}return null;}
    static void Check(bool ok,string label){if(!ok)throw new Exception("FAIL "+label);count++;Console.WriteLine("PASS "+label);}
    static async Task Wait(Func<bool> condition){var t=Stopwatch.StartNew();while(!condition()&&t.ElapsedMilliseconds<12000){if(fatal)throw new Exception("UI critica");await Task.Delay(15);}if(!condition())throw new Exception("Timeout recorrido UI");}
    static long Scalar(string db,string sql){using(var c=new Db(db,true,false))return c.ScalarLong(sql);}
    static void Capture(Form form,string name){using(var b=new Bitmap(form.Width,form.Height)){form.DrawToBitmap(b,new Rectangle(Point.Empty,form.Size));b.Save(Path.Combine(folder,name+".png"));}}
    static async Task ClickYes(Button button,string image){
        uint thread=GetCurrentThreadId();bool seen=false;
        using(var timer=new Timer{Interval=30}){
            timer.Tick+=delegate{
                EnumThreadWindows(thread,delegate(IntPtr h,IntPtr unused){uint owner;GetWindowThreadProcessId(h,out owner);var klass=new StringBuilder(64);GetClassName(h,klass,64);IntPtr yes=GetDlgItem(h,6);
                    if(owner!=(uint)Process.GetCurrentProcess().Id||klass.ToString()!="#32770"||yes==IntPtr.Zero)return true;
                    timer.Stop();seen=true;confirmations++;
                    Rect r;if(GetWindowRect(h,out r)){using(var bitmap=new Bitmap(r.Right-r.Left,r.Bottom-r.Top))using(var g=Graphics.FromImage(bitmap)){IntPtr dc=g.GetHdc();try{PrintWindow(h,dc,0);}finally{g.ReleaseHdc(dc);}bitmap.Save(Path.Combine(folder,image+".png"));}}
                    PostMessage(yes,0x00F5,IntPtr.Zero,IntPtr.Zero);return false;
                },IntPtr.Zero);
            };timer.Start();button.PerformClick();await Wait(delegate{return seen;});timer.Stop();
        }
        Check(seen,"Confirmacion modal real: Si una sola vez "+image);
    }
    static async Task CashReady(CashForm form){await Wait(delegate{return !form.IsWorking&&Find<Button>(form,"RefreshCash").Enabled;});}
    static async Task Run(){
        string profile=Path.Combine(folder,"FoodTruck01"),db=Path.Combine(profile,"alfa01.sqlite");
        var raw=new SaleStore(db,false);var cash=new CashService(db);var log=new ErrorLog(Path.Combine(profile,"Logs"));
        var checkout=new Checkout(new CatalogSalesStore(raw),new IntentJournal(profile),log);
        using(var main=new MainForm(new CatalogSalesStore(raw),checkout,new SqliteBackup(db),profile,log){CashAdmin=cash,CatalogAdmin=new ProductCatalog(db),CatalogImport=new CatalogImporter(db),StockAdmin=new DondeMonin.Alfa06.Inventory.StockService(db)}){
            main.Show();await Wait(delegate{return Find<Button>(main,"RefreshHistory").Enabled;});Find<Button>(main,"CutModule").PerformClick();
            var form=Find<CashForm>(main,"CashView");await Wait(delegate{return !form.IsWorking&&Find<Button>(form,"RefreshCash").Enabled;});
            Find<Button>(form,"RefreshCash").PerformClick();await Wait(delegate{return !form.IsWorking;});
            Check(cash.Current()==null&&cash.History().Count==1,"Turno anterior cerrado; ninguna apertura nueva");
            if(mode=="recovery"){
                var old=new CashJournal(profile).Load();string fingerprint=old.Fingerprint();
                Check(old.Truck=="LAB-01"&&Find<Button>(form,"ArchiveRejectedOpen").Enabled&&!Find<Button>(form,"RetryCash").Enabled,"Pendiente incompatible identificado; no se presenta como fallo transitorio");
                await ClickYes(Find<Button>(form,"ArchiveRejectedOpen"),"Confirmacion_archivo");await CashReady(form);
                Check(new CashJournal(profile).Load()==null&&Directory.GetFiles(profile,"caja-no-aplicada-"+old.Id+"-*.json").Length==1,"Solicitud archivada sin borrar evidencia");
                Check(Scalar(db,"SELECT count(*) FROM cash_rejected_opens")==1&&cash.Current()==null&&cash.History().Count==1,"Archivo auditado no inventa ni elimina turnos");
                bool denied=false;try{cash.Execute(old);}catch(InvalidOperationException){denied=true;}Check(denied&&old.Fingerprint()==fingerprint,"UUID archivado no puede ejecutarse ni cambiar de contenido");
            }
            Check(new CashJournal(profile).Load()==null,"Sin pendiente antes de Abrir turno");
            Check(Find<TextBox>(form,"CashTruck").Text==(mode=="legacy"?"LAB-01":"FoodTruck01"),"Etiqueta visual segun version");
            Find<NumericUpDown>(form,"CashOpening").Value=0;Find<TextBox>(form,"CashOperator").Text="Operador ficticio";
            long events=Scalar(db,"SELECT count(*) FROM sync_outbox"),commands=Scalar(db,"SELECT count(*) FROM cash_commands");
            int beforeConfirmations=confirmations;await ClickYes(Find<Button>(form,"OpenShift"),"Confirmacion_apertura");await Wait(delegate{return !form.IsWorking;});
            Find<Button>(form,"RefreshCash").PerformClick();await Wait(delegate{return !form.IsWorking;});Capture(main,"Resultado_apertura");
            if(mode=="legacy"){
                var pending=new CashJournal(profile).Load();Check(pending!=null&&pending.Kind=="OPEN"&&pending.Truck=="LAB-01","DEFECTO REPRODUCIDO: OPEN LAB-01 queda pendiente");
                Check(cash.Current()==null&&Scalar(db,"SELECT count(*) FROM sync_outbox")==events&&Scalar(db,"SELECT count(*) FROM cash_commands")==commands,"Rollback sin turno, comando ni outbox nuevos");
                Check(!Find<Button>(form,"OpenShift").Enabled&&Find<Button>(form,"RetryCash").Enabled,"Interfaz reproduce apertura bloqueada");
                string fingerprint=pending.Fingerprint();Find<Button>(form,"RetryCash").PerformClick();await Wait(delegate{return !form.IsWorking;});Check(new CashJournal(profile).Load().Fingerprint()==fingerprint&&cash.Current()==null,"Reintento mismo UUID no resuelve origen incompatible ni duplica");
            }else{
                Check(Find<TextBox>(form,"CashTruck").ReadOnly,"Local vinculado no editable en formulario");
                Check(cash.Current()!=null&&cash.Current().Opening==0&&cash.Current().Truck=="FoodTruck01","Apertura real UI confirmada con fondo cero y origen correcto");
                Check(new CashJournal(profile).Load()==null&&Find<Button>(form,"CloseShift").Enabled&&!Find<Button>(form,"OpenShift").Enabled,"Resultado UI actualizado y journal archivado");
                Check(Scalar(db,"SELECT count(*) FROM sync_outbox")==events+1&&Scalar(db,"SELECT count(*) FROM cash_active")==1,"Un unico turno activo y evento OPEN");
                string opened=cash.Current().Id;
                bool refused=false;try{Guid duplicate=Guid.NewGuid();cash.Execute(new CashCommand(duplicate,"OPEN",duplicate,"FoodTruck01","Ficticio",0,""));}catch(InvalidOperationException){refused=true;}
                Check(refused&&cash.Current().Id==opened&&Scalar(db,"SELECT count(*) FROM cash_active")==1,"Segunda apertura no puede crear otro turno activo");
                main.ShowSales();Find<TextBox>(main,"ProductCode").Text="TEST-A";Find<NumericUpDown>(main,"AddQuantity").Value=1;Find<Button>(main,"AddProduct").PerformClick();
                bool paid=false;using(var timer=new Timer{Interval=30}){
                    timer.Tick+=delegate{PaymentForm dialog=null;foreach(Form f in Application.OpenForms)if(f is PaymentForm)dialog=(PaymentForm)f;if(dialog==null)return;timer.Stop();paid=true;long total=raw.Catalog()[0].Price;
                        Find<NumericUpDown>(dialog,"PaymentCard").Value=0;Find<NumericUpDown>(dialog,"PaymentTransfer").Value=0;Find<NumericUpDown>(dialog,"PaymentCash").Value=total;Find<NumericUpDown>(dialog,"PaymentReceived").Value=total;Capture(dialog,"Pago_real_UI");Find<Button>(dialog,"ConfirmPayments").PerformClick();};
                    timer.Start();Find<Button>(main,"Checkout").PerformClick();await Wait(delegate{return paid&&Find<Button>(main,"RefreshHistory").Enabled&&raw.Recent(100).Count==7;});timer.Stop();
                }
                Check(paid&&checkout.Pending==null&&cash.Get(opened).Sales==1,"Venta ficticia por interfaz conserva pago y turno abierto");
                Find<Button>(main,"CutModule").PerformClick();Find<Button>(form,"RefreshCash").PerformClick();await CashReady(form);Find<NumericUpDown>(form,"CashCounted").Value=cash.Current().Expected;
                await ClickYes(Find<Button>(form,"CloseShift"),"Confirmacion_cierre");await CashReady(form);
                Check(cash.Current()==null&&cash.Get(opened).Difference==0&&cash.Get(opened).Gross==9999,"Cierre real UI concilia venta, efectivo y fondo cero");Capture(main,"Cierre_conciliado_UI");
                // Perdida de respuesta despues de commit: mantener journal, no archivar como no aplicado.
                cash.TestCheckpoint=delegate(string step){if(step=="after-commit")throw new IOException("RESPUESTA_PERDIDA_FICTICIA");};
                await ClickYes(Find<Button>(form,"OpenShift"),"Confirmacion_apertura_incierta");await CashReady(form);cash.TestCheckpoint=null;
                var pending=new CashJournal(profile).Load();Check(pending!=null&&cash.Current()!=null&&Find<Button>(form,"RetryCash").Enabled&&!Find<Button>(form,"ArchiveRejectedOpen").Enabled,"Commit incierto conserva UUID; nunca ofrece archivar una apertura aplicada");
                string uncertain=pending.Id;main.Close();
                using(var reopened=new MainForm(new CatalogSalesStore(raw),checkout,new SqliteBackup(db),profile,log){CashAdmin=cash}){
                    reopened.Show();await Wait(delegate{return Find<Button>(reopened,"RefreshHistory").Enabled;});Find<Button>(reopened,"CutModule").PerformClick();var restored=Find<CashForm>(reopened,"CashView");await CashReady(restored);
                    Check(new CashJournal(profile).Load().Id==uncertain&&cash.Current().Id==uncertain,"Reinicio de interfaz conserva apertura y solicitud exactas");
                    Find<Button>(restored,"RetryCash").PerformClick();await CashReady(restored);
                    Check(new CashJournal(profile).Load()==null&&cash.Current().Id==uncertain&&Scalar(db,"SELECT count(*) FROM cash_active")==1&&Scalar(db,"SELECT count(*) FROM sync_outbox WHERE type='CASH_OPEN'")==3,"Reintento de mismo UUID reconcilia sin duplicar turno ni outbox");
                    Check(cash.History().Count==3&&raw.Recent(100).Count==7,"Persistencia despues de reiniciar sin duplicar venta");
                    Capture(reopened,"Recuperacion_apertura_UI");
                    Find<NumericUpDown>(restored,"CashCounted").Value=0;await ClickYes(Find<Button>(restored,"CloseShift"),"Confirmacion_cierre_recuperado");await CashReady(restored);Check(cash.Current()==null&&cash.Get(uncertain).Difference==0,"Turno recuperado tambien se cierra y concilia");reopened.Close();
                }
            }
            Check(mode=="legacy"?confirmations==1:confirmations>=beforeConfirmations+1,"Confirmaciones reales registradas; ninguna pulsacion duplicada");if(!main.IsDisposed)main.Close();
        }
        raw.CheckIntegrity();Console.WriteLine("PASS TOTAL "+count);
    }
    [STAThread]static int Main(string[] args){
        if(args.Length==2&&args[0]=="--readonly-guard"){
            using(var db=new Db(ProjectPaths.Inside(args[1]),true,false))try{DondeMonin.Alfa06.Inventory.StockSchema.CheckTruck(db,"LAB-01");return 1;}catch(InvalidOperationException e){Console.WriteLine(e.GetType().FullName+": "+e.Message);Console.WriteLine(e.StackTrace);return 0;}
        }
        folder=args[0];mode=args[1];Culture();Control.CheckForIllegalCrossThreadCalls=true;
        AppDomain.CurrentDomain.FirstChanceException+=delegate(object s,System.Runtime.ExceptionServices.FirstChanceExceptionEventArgs e){if(e.Exception is NullReferenceException||e.Exception is ObjectDisposedException)fatal=true;if(e.Exception is InvalidOperationException&&e.Exception.Message=="La caja debe usar el food truck vinculado al inventario de este perfil")File.AppendAllText(Path.Combine(folder,"rechazo_origen.txt"),e.Exception.ToString()+Environment.NewLine);};
        Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);int code=1;EventHandler run=null;
        run=async delegate{Application.Idle-=run;try{await Run();code=0;}catch(Exception e){Console.Error.WriteLine(e);}finally{Application.ExitThread();}};Application.Idle+=run;Application.Run(new ApplicationContext());return code;
    }
    static void Culture(){System.Globalization.CultureInfo.DefaultThreadCurrentCulture=System.Globalization.CultureInfo.GetCultureInfo("es-CL");}
}
