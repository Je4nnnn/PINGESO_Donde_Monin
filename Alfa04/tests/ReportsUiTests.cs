using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using DondeMonin.Alfa01.Application;
using DondeMonin.Alfa01.Infrastructure;
using DondeMonin.Alfa01.Persistence;
using DondeMonin.Alfa01.Recovery;
using DondeMonin.Alfa03.Catalog;
using DondeMonin.Alfa03.UI;
using DondeMonin.Alfa04.Reports;
class ReportsUiTests
{
    static int count,gridEvents,owner,violations;
    static string root;
    static bool fatal;
    static void Check(bool value,string text){if(!value)throw new Exception("FAIL "+text);count++;Console.WriteLine("PASS "+text);}
    static T Find<T>(Control c,string name) where T:Control{if(c.Name==name)return (T)c;foreach(Control child in c.Controls){var result=Find<T>(child,name);if(result!=null)return result;}return null;}
    static async Task Wait(Func<bool> ready){var watch=Stopwatch.StartNew();while(!ready()&&watch.ElapsedMilliseconds<15000){if(fatal)throw new Exception("Excepcion UI critica observada; escenario detenido");await Task.Delay(10);}if(!ready())throw new Exception("Timeout UI");}
    static void Event(){gridEvents++;if(Thread.CurrentThread.ManagedThreadId!=owner){violations++;throw new Exception("Acceso UI fuera del propietario");}}
    static void Hook(Control control){var grid=control as DataGridView;if(grid!=null){grid.RowsAdded+=delegate{Event();};grid.RowsRemoved+=delegate{Event();};grid.Paint+=delegate{Event();};}foreach(Control child in control.Controls)Hook(child);}
    sealed class Prompts:IUserPrompts{public bool Confirm(IWin32Window owner,string message){return true;}}
    static async Task Run()
    {
        string profile=Path.Combine(root,"Perfil");Directory.CreateDirectory(profile);string db=Path.Combine(profile,"alfa01.sqlite");var raw=ProfileData.Open(profile,true);TaxSnapshot.SeedFictional(db);
        var store=new CatalogSalesStore(raw);var log=new ErrorLog(Path.Combine(profile,"Logs"));var reports=new SalesReports(db);
        using(var main=new MainForm(store,new Checkout(store,new IntentJournal(profile),log),new SqliteBackup(db),profile,log,new Prompts()){CatalogAdmin=new ProductCatalog(db),CatalogImport=new CatalogImporter(db),ReportsService=reports,Opacity=0,ShowInTaskbar=false})
        {
            Hook(main);main.Show();await Wait(delegate{return Find<Button>(main,"Checkout").Enabled==false&&Find<Button>(main,"RefreshHistory").Enabled;});
            Check(Find<Button>(main,"ReportsModule")!=null&&Find<Button>(main,"VatModule")!=null,"navegacion Reportes IVA integrada sin reemplazar Ventas Productos");
            for(int cycle=0;cycle<4;cycle++)
            {
                Find<Button>(main,"ReportsModule").PerformClick();ReportsForm report=null;foreach(Form f in Application.OpenForms)if(f is ReportsForm&&f.Text.Contains("REPORTES"))report=(ReportsForm)f;
                Check(report!=null&&!main.IsDisposed&&main.Enabled,"Reportes modeless mantiene Ventas disponible ciclo "+cycle);Hook(report);
                await Wait(delegate{return !report.IsWorking&&Find<Label>(report,"ReportStatus").Text.Length>0;});
                Check(Find<Label>(report,"ReportStatus").Text.Contains("Consulta completa"),"consulta inicial completa ciclo "+cycle);
                if(cycle==0)
                {
                    Check(Find<DataGridView>(report,"ReportOperations").Rows.Count==0,"UI reporte sin ventas");
                    Find<TextBox>(main,"ProductCode").Text="TEST-A";Find<Button>(main,"AddProduct").PerformClick();
                    Find<TextBox>(main,"ProductCode").Text="TEST-B";Find<Button>(main,"AddProduct").PerformClick();
                    Find<Button>(main,"Checkout").PerformClick();await Wait(delegate{return Find<Button>(main,"RefreshHistory").Enabled;});
                    Check(raw.Recent(20).Count==1&&Find<DataGridView>(report,"ReportOperations").Rows.Count==0,"venta confirmada con Reportes abierto; vista anterior explicita");
                }
                for(int i=0;i<8;i++){Find<Button>(report,i%2==0?"ReportDay":"ReportMonth").PerformClick();await Wait(delegate{return !report.IsWorking&&Find<Label>(report,"ReportStatus").Text.Length>0;});}
                Check(Find<DataGridView>(report,"ReportOperations").Rows.Count==1&&Find<DataGridView>(report,"ReportLines").Rows.Count==2,"refresco repetido DataGridView conserva detalle");
                if(cycle==1)
                {
                    using(var locked=new Db(db,false,false))
                    {
                        locked.Exec("BEGIN EXCLUSIVE");Find<Button>(report,"ReportQuery").PerformClick();await Wait(delegate{return report.IsWorking;});
                        report.Close();main.Close();Check(!report.IsDisposed&&!main.IsDisposed&&main.Enabled,"cierre pendiente cancelado sin destruir controles ni bloquear Ventas");
                        int heartbeat=0;using(var timer=new System.Windows.Forms.Timer()){timer.Interval=20;timer.Tick+=delegate{heartbeat++;};timer.Start();await Wait(delegate{return !report.IsWorking&&Find<Label>(report,"ReportStatus").Text.Length>0;});timer.Stop();}
                        Check(heartbeat>3&&Find<Label>(report,"ReportStatus").Text.Contains("Error de consulta"),"SQLite BUSY manejado y loop UI sigue procesando mensajes");
                        Check(!Find<Button>(report,"ReportExport").Enabled&&Find<DataGridView>(report,"ReportOperations").Rows.Count==0,"error no deja exportar resultado obsoleto o parcial");locked.Exec("ROLLBACK");
                    }
                    Find<Button>(report,"ReportQuery").PerformClick();await Wait(delegate{return !report.IsWorking&&Find<Label>(report,"ReportStatus").Text.Length>0;});Check(Find<DataGridView>(report,"ReportOperations").Rows.Count==1,"UI recupera consulta tras error controlado");
                }
                foreach(var size in new[]{new Size(1366,768),new Size(800,600)})
                {
                    report.Size=size;report.PerformLayout();report.Invalidate(true);report.Update();
                    Check(Find<Button>(report,"ReportQuery").Visible&&Find<DataGridView>(report,"ReportOperations").Height>80,"Reportes geometria "+size.Width+" ciclo "+cycle);
                    if(cycle==0)using(var image=new Bitmap(report.Width,report.Height)){report.DrawToBitmap(image,new Rectangle(Point.Empty,report.Size));image.Save(Path.Combine(root,"Reportes_"+size.Width+".png"));}
                }
                report.Close();Check(report.IsDisposed,"cierre Reportes sin operaciones pendientes ciclo "+cycle);
            }
            Find<Button>(main,"VatModule").PerformClick();ReportsForm vat=null;foreach(Form f in Application.OpenForms)if(f is ReportsForm)vat=(ReportsForm)f;Hook(vat);await Wait(delegate{return !vat.IsWorking&&Find<Label>(vat,"ReportStatus").Text.Length>0;});
            var summary=Find<Label>(vat,"ReportSummary").Text;
            Check(summary.Contains("3,570")||summary.Contains("3.570")||summary.Contains("3570"),"IVA UI muestra bruto persistido");
            Check(summary.Contains("190")&&summary.Contains("NO DETERMINADO"),"IVA UI separa estimacion de impuesto definitivo");
            Check(Find<TextBox>(vat,"ReportAssumptions").Text.Contains("SIN")||Find<TextBox>(vat,"ReportAssumptions").Text.Contains("desconocidos"),"supuestos y tratamiento pendiente visibles");
            foreach(var size in new[]{new Size(1366,768),new Size(800,600)}){vat.Size=size;vat.PerformLayout();vat.Invalidate(true);vat.Update();using(var image=new Bitmap(vat.Width,vat.Height)){vat.DrawToBitmap(image,new Rectangle(Point.Empty,vat.Size));image.Save(Path.Combine(root,"IVA_"+size.Width+".png"));}}
            vat.Close();main.Close();Check(main.IsDisposed,"cierre principal tras consultas");
        }
        using(var reopened=new MainForm(store,new Checkout(store,new IntentJournal(profile),log),new SqliteBackup(db),profile,log,new Prompts()){ReportsService=reports,Opacity=0,ShowInTaskbar=false})
        {
            Hook(reopened);reopened.Show();await Wait(delegate{return Find<Button>(reopened,"RefreshHistory").Enabled;});Check(Find<ListBox>(reopened,"StoredSales").Items.Count==1&&reports.Query(SalesReports.Today,SalesReports.Today).Tax==190,"reapertura conserva venta y reporte IVA");reopened.Close();
        }
        raw.CheckIntegrity();Check(violations==0&&gridEvents>100&&!fatal,"regresion DataGridView sin accesos cruzados ni excepcion critica; eventos="+gridEvents);
        Check(Directory.GetFiles(Path.Combine(profile,"Logs"),"*.log").Length>0,"error de consulta registrado localmente");Console.WriteLine("PASS TOTAL "+count);
    }
    [STAThread] static int Main(string[] args)
    {
        root=args[0];if(Directory.Exists(root))return 2;Directory.CreateDirectory(root);owner=Thread.CurrentThread.ManagedThreadId;
        AppDomain.CurrentDomain.FirstChanceException+=delegate(object sender,System.Runtime.ExceptionServices.FirstChanceExceptionEventArgs e)
        {
            try{File.AppendAllText(Path.Combine(root,"excepciones_ui.txt"),DateTime.UtcNow.ToString("o")+" tid="+Thread.CurrentThread.ManagedThreadId+" "+e.Exception+Environment.NewLine);}catch{}
            if(e.Exception is NullReferenceException||e.Exception is ObjectDisposedException)fatal=true;
        };
        AppDomain.CurrentDomain.UnhandledException+=delegate(object sender,UnhandledExceptionEventArgs e){Console.Error.WriteLine("UNHANDLED "+e.ExceptionObject);};
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);Control.CheckForIllegalCrossThreadCalls=true;Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
        int code=1;EventHandler start=null;start=async delegate{Application.Idle-=start;try{await Run();code=0;}catch(Exception error){Console.Error.WriteLine(error);code=1;}finally{Application.ExitThread();}};Application.Idle+=start;
        try{Application.Run(new ApplicationContext());}catch(Exception error){Console.Error.WriteLine(error);return 1;}return code;
    }
}
