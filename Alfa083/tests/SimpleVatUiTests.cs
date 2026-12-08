using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Forms;
using DondeMonin.Alfa01.Persistence;
using DondeMonin.Alfa01.Domain;
using DondeMonin.Alfa01.Infrastructure;
using DondeMonin.Alfa01.Application;
using DondeMonin.Alfa01.Recovery;
using DondeMonin.Alfa03.Catalog;
using DondeMonin.Alfa03.UI;
using DondeMonin.Alfa04.Reports;
class SimpleVatUiTests {
    static int count;static bool fatal;
    static void Check(bool ok,string name){if(!ok)throw new Exception("FAIL "+name);count++;Console.WriteLine("PASS "+name);}
    static T Find<T>(Control c,string name)where T:Control{if(c.Name==name)return (T)c;foreach(Control child in c.Controls){var result=Find<T>(child,name);if(result!=null)return result;}return null;}
    static async Task Wait(Func<bool> ready){var t=Stopwatch.StartNew();while(!ready()&&t.ElapsedMilliseconds<15000){if(fatal)throw new Exception("UI critica");await Task.Delay(20);}if(!ready())throw new Exception("Timeout IVA");}
    static async Task Run(string root){
        string profile=Path.Combine(root,"Perfil");Directory.CreateDirectory(profile);string path=Path.Combine(profile,"alfa01.sqlite");var raw=ProfileData.Open(profile,true);var store=new CatalogSalesStore(raw);var log=new ErrorLog(Path.Combine(profile,"Logs"));var checkout=new Checkout(store,new IntentJournal(profile),log);
        raw.Commit(new SaleRequest(Guid.NewGuid(),DateTime.UtcNow,new[]{new SaleLine(new Product("TEST-C","Ficticio",15000),1)}));
        using(var main=new MainForm(store,checkout,new SqliteBackup(path),profile,log){ReportsService=new SalesReports(path)}){
            main.Show();await Wait(delegate{return Find<Button>(main,"RefreshHistory").Enabled;});Find<Button>(main,"VatModule").PerformClick();var form=Find<ReportsForm>(main,"VatView");await Wait(delegate{return !form.IsWorking;});
            for(Control c=Find<SimpleVatView>(form,"SimpleVatSummary");c!=null;c=c.Parent)Console.WriteLine("UI "+c.GetType().Name+" "+c.Name+" visible="+c.Visible+" bounds="+c.Bounds+(c is TabControl?" selected="+((TabControl)c).SelectedIndex:""));
            using(var shot=new Bitmap(main.Width,main.Height)){main.DrawToBitmap(shot,new Rectangle(Point.Empty,main.Size));shot.Save(Path.Combine(root,"Inicio.png"));}
            Check(Find<SimpleVatView>(form,"SimpleVatSummary").Visible,"Primera pantalla IVA es resumen sencillo visible");
            Check(Find<Label>(form,"SimpleVatValue0").Text.Contains("15.000")&&Find<Label>(form,"SimpleVatValue1").Text=="Sin determinar","15000 sin clasificar no muestra IVA cero como definitivo");
            Check(Find<Label>(form,"SimpleVatHypothesis").Text.Contains("2.395")&&Find<Label>(form,"SimpleVatWarning").Text.Contains("incompleta"),"Hipotesis y advertencia legibles");
            foreach(var size in new[]{new Size(1366,768),new Size(1024,768),new Size(800,600)}){main.Size=size;main.PerformLayout();using(var image=new Bitmap(main.Width,main.Height)){main.DrawToBitmap(image,new Rectangle(Point.Empty,main.Size));image.Save(Path.Combine(root,"IVA_"+size.Width+".png"));}Check(Find<Button>(form,"ReportQuery").Visible,"Selectores visibles a "+size.Width);}
            main.ShowSales();raw.Commit(new SaleRequest(Guid.NewGuid(),DateTime.UtcNow,new[]{new SaleLine(new Product("TEST-C","Ficticio",15000),1)}));Find<Button>(main,"VatModule").PerformClick();await Wait(delegate{return !form.IsWorking;});
            Check(Find<Label>(form,"SimpleVatValue0").Text.Contains("30.000")&&Find<Label>(form,"SimpleVatHypothesis").Text.Contains("4.790"),"Volver a IVA consulta venta recien confirmada");
            Find<Button>(form,"ReportPreviousMonth").PerformClick();await Wait(delegate{return !form.IsWorking;});Check(Find<Label>(form,"SimpleVatValue0").Text.Contains("0"),"Mes anterior vacio distinguible");
            Find<Button>(form,"ReportMonth").PerformClick();await Wait(delegate{return !form.IsWorking;});Check(Find<Label>(form,"SimpleVatValue0").Text.Contains("30.000"),"Mes actual vuelve al periodo correcto");
            main.Close();
        }
        using(var form=new ReportsForm(new SalesReports(path),profile,log,true)){form.Show();await Wait(delegate{return !form.IsWorking&&Find<Label>(form,"SimpleVatValue0").Text.Contains("30.000");});Check(Find<Label>(form,"SimpleVatValue0").Text.Contains("30.000"),"Reabrir vista consulta SQLite persistido");form.Close();}
        Check(!fatal,"Sin accesos cruzados, NullReference u objetos desechados");Console.WriteLine("PASS TOTAL "+count);
    }
    [STAThread]static int Main(string[] args){string root=args[0];Directory.CreateDirectory(root);Control.CheckForIllegalCrossThreadCalls=true;System.Globalization.CultureInfo.DefaultThreadCurrentCulture=System.Globalization.CultureInfo.GetCultureInfo("es-CL");AppDomain.CurrentDomain.FirstChanceException+=delegate(object sender,System.Runtime.ExceptionServices.FirstChanceExceptionEventArgs e){if(e.Exception is NullReferenceException||e.Exception is ObjectDisposedException)fatal=true;};Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);int code=1;EventHandler start=null;start=async delegate{Application.Idle-=start;try{await Run(root);code=0;}catch(Exception e){Console.Error.WriteLine(e);}finally{Application.ExitThread();}};Application.Idle+=start;Application.Run(new ApplicationContext());return code;}
}
