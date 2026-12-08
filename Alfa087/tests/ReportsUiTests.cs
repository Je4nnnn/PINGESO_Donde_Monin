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
    static void Press(Control control,Keys keys){typeof(Control).GetMethod("ProcessCmdKey",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).Invoke(control,new object[]{new Message(),keys});}
    static bool ContainsText(Control c,string text){if(c.Text.Contains(text))return true;foreach(Control child in c.Controls)if(ContainsText(child,text))return true;return false;}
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
            foreach(string name in new[]{"InventoryPending","CutPending","ConfigurationPending"}){
                var pending=Find<Button>(main,name);Check(pending!=null&&!pending.Enabled&&pending.Text.Contains("Pendiente")&&pending.Image!=null,"modulo pendiente identificado e inoperante "+name);
            }
            Check(Find<Button>(main,"AddProduct").FlatStyle==FlatStyle.Standard,"botones clasicos centralizados");
            var saleGrid=Find<DataGridView>(main,"Ticket");
            Check(saleGrid.ColumnHeadersDefaultCellStyle.BackColor==Color.FromArgb(228,229,232)&&saleGrid.DefaultCellStyle.SelectionBackColor==ClassicTheme.Selection,"tabla gris y seleccion azul");
            using(var timer=new System.Windows.Forms.Timer()){
                timer.Interval=25;timer.Tick+=delegate{ProductSearchForm search=null;foreach(Form f in Application.OpenForms)if(f is ProductSearchForm)search=(ProductSearchForm)f;if(search==null)return;timer.Stop();Find<TextBox>(search,"SearchText").Text="TEST-A";Find<Button>(search,"ChooseProduct").PerformClick();};
                timer.Start();Find<Button>(main,"SearchProduct").PerformClick();timer.Stop();
            }
            Check(saleGrid.Rows.Count==1&&Convert.ToInt64(saleGrid.Rows[0].Cells["Price"].Value)==1190,"busqueda modal clasica agrega snapshot correcto");
            Find<NumericUpDown>(main,"LineQuantity").Value=3;Find<Button>(main,"ApplyQuantity").PerformClick();
            Check(Convert.ToInt32(saleGrid.Rows[0].Cells["Quantity"].Value)==3,"modificar cantidad en Ventas actual");
            Find<Button>(main,"RemoveProduct").PerformClick();Check(saleGrid.Rows.Count==0,"quitar linea en Ventas actual");
            for(int i=0;i<30;i++){
                main.CatalogAdmin.Save(new ProductEdit{Code="CL-"+i,Description="Producto ficticio visual "+i,Price=1000+i,SaleType="UNIDAD",Department="Laboratorio",Active=true},null,0);
                Find<TextBox>(main,"ProductCode").Text="CL-"+i;Find<Button>(main,"AddProduct").PerformClick();
            }
            Check(saleGrid.Rows.Count==30,"ticket intensivo 30 lineas visibles con scroll");
            foreach(var size in new[]{new Size(1366,768),new Size(1024,768),new Size(800,600)}){
                main.Size=size;main.PerformLayout();main.Update();
                var pay=Find<Button>(main,"Checkout");var total=Find<Label>(main,"TicketTotal");
                Check(pay.Visible&&total.Visible&&main.ClientRectangle.Contains(main.RectangleToClient(pay.RectangleToScreen(pay.ClientRectangle)))&&saleGrid.Height>100,"total cobro y ticket accesibles "+size.Width);
                foreach(Control button in Find<TableLayoutPanel>(main,"ModuleNavigation").Controls)
                    Check(main.ClientRectangle.Contains(main.RectangleToClient(button.RectangleToScreen(button.ClientRectangle))),"navegacion dentro de ventana "+size.Width+" "+button.Name);
                using(var image=new Bitmap(main.Width,main.Height)){main.DrawToBitmap(image,new Rectangle(Point.Empty,main.Size));image.Save(Path.Combine(root,"Ventas_30lineas_"+size.Width+".png"));}
            }
            Find<Button>(main,"ClearTicket").PerformClick();Check(saleGrid.Rows.Count==0&&raw.Recent(20).Count==0,"vaciar borrador no confirma ventas");
            for(int cycle=0;cycle<4;cycle++)
            {
                Find<Button>(main,"ReportsModule").PerformClick();ReportsForm report=Find<ReportsForm>(main,"ReportsView");
                Check(report!=null&&!report.TopLevel&&report.Parent!=null&&!main.IsDisposed&&main.Enabled,"Reportes modeless mantiene Ventas disponible ciclo "+cycle);Hook(report);
                await Wait(delegate{return !report.IsWorking&&Find<Label>(report,"ReportStatus").Text.Length>0;});
                Check((Find<Label>(report,"ReportStatus").Text.Contains("Consulta completa")||Find<Label>(report,"ReportStatus").Text.Contains("Sin ventas confirmadas")),"consulta inicial completa ciclo "+cycle);
                if(cycle==0)
                {
                    Check(Find<DataGridView>(report,"ReportOperations").Rows.Count==0,"UI reporte sin ventas");
                    main.ShowSales();Find<TextBox>(main,"ProductCode").Text="TEST-A";Find<Button>(main,"AddProduct").PerformClick();
                    Find<TextBox>(main,"ProductCode").Text="TEST-B";Find<Button>(main,"AddProduct").PerformClick();
                    Find<Button>(main,"Checkout").PerformClick();await Wait(delegate{return Find<Button>(main,"RefreshHistory").Enabled;});
                    Check(raw.Recent(20).Count==1&&Find<DataGridView>(report,"ReportOperations").Rows.Count==0,"venta confirmada con Reportes abierto; vista anterior explicita");
                }
                Find<Button>(main,"ReportsModule").PerformClick();for(int i=0;i<8;i++){Find<Button>(report,i%2==0?"ReportDay":"ReportMonth").PerformClick();await Wait(delegate{return !report.IsWorking&&Find<Label>(report,"ReportStatus").Text.Length>0;});}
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
                    main.Size=size;report.PerformLayout();report.Invalidate(true);report.Update();
                    Check(Find<Button>(report,"ReportQuery").Visible&&Find<DataGridView>(report,"ReportOperations").Height>80,"Reportes geometria "+size.Width+" ciclo "+cycle);
                    var visibleTotal=Find<Label>(report,"Metric0");Check(visibleTotal.Height>=TextRenderer.MeasureText(visibleTotal.Text,visibleTotal.Font).Height,"importe principal completo sin recorte "+size.Width+" ciclo "+cycle);
                    if(cycle==0)using(var image=new Bitmap(main.Width,main.Height)){main.DrawToBitmap(image,new Rectangle(Point.Empty,main.Size));image.Save(Path.Combine(root,"Reportes_"+size.Width+".png"));}
                }
                report.Close();Check(report.IsDisposed,"cierre Reportes sin operaciones pendientes ciclo "+cycle);
            }
            Find<Button>(main,"VatModule").PerformClick();ReportsForm vat=Find<ReportsForm>(main,"VatView");Hook(vat);await Wait(delegate{return !vat.IsWorking&&Find<Label>(vat,"ReportStatus").Text.Length>0;});
            var summary=Find<Label>(vat,"Metric0").Text;
            Check(summary.Contains("3,570")||summary.Contains("3.570")||summary.Contains("3570"),"IVA UI muestra bruto persistido");
            Check(Find<Label>(vat,"Metric5").Text.Contains("190")&&ContainsText(vat,"NO DETERMINADO"),"IVA UI separa estimacion de impuesto definitivo");
            Check(Find<TextBox>(vat,"ReportAssumptions").Text.Contains("SIN")||Find<TextBox>(vat,"ReportAssumptions").Text.Contains("desconocidos"),"supuestos y tratamiento pendiente visibles");
            foreach(var size in new[]{new Size(1366,768),new Size(800,600)}){main.Size=size;vat.PerformLayout();vat.Invalidate(true);vat.Update();using(var image=new Bitmap(main.Width,main.Height)){main.DrawToBitmap(image,new Rectangle(Point.Empty,main.Size));image.Save(Path.Combine(root,"IVA_"+size.Width+".png"));}}
            Press(vat,Keys.F1);Check(Find<TextBox>(main,"ProductCode").Visible,"F1 desde IVA regresa a Ventas");
            Press(main,Keys.F6);var productModule=Find<ProductsForm>(main,"ProductsView");await Wait(delegate{return !productModule.IsWorking;});
            Check(!productModule.TopLevel&&productModule.Visible,"F6 integra Productos en la principal");
            foreach(var size in new[]{new Size(1366,768),new Size(1024,768),new Size(800,600)}){main.Size=size;main.PerformLayout();using(var bitmap=new Bitmap(main.Width,main.Height)){main.DrawToBitmap(bitmap,new Rectangle(Point.Empty,main.Size));bitmap.Save(Path.Combine(root,"Productos_integrado_"+size.Width+".png"));}}
            var metadata=Find<Label>(productModule,"HistoricalStock");var editor=(Panel)metadata.Parent.Parent;editor.AutoScrollPosition=new Point(0,390);productModule.PerformLayout();
            Check(editor.AutoScroll&&metadata.Height>=20,"existencias historicas accesibles mediante desplazamiento en ficha pequena");
            using(var bitmap=new Bitmap(main.Width,main.Height)){main.DrawToBitmap(bitmap,new Rectangle(Point.Empty,main.Size));bitmap.Save(Path.Combine(root,"Productos_historia_800.png"));}
            Press(productModule,Keys.F1);Check(Find<TextBox>(main,"ProductCode").Visible,"F1 desde Productos vuelve sin cerrar modulo");
            using(var bitmap=new Bitmap(main.Width,main.Height)){main.DrawToBitmap(bitmap,new Rectangle(Point.Empty,main.Size));bitmap.Save(Path.Combine(root,"Ventas_integrado_800.png"));}
            Press(main,Keys.F7);var keyboardReport=Find<ReportsForm>(main,"ReportsView");await Wait(delegate{return !keyboardReport.IsWorking&&Find<Label>(keyboardReport,"ReportStatus").Text.Length>0;});
            Check(keyboardReport.Visible,"F7 abre Reportes integrado");Press(keyboardReport,Keys.Escape);Check(Find<TextBox>(main,"ProductCode").Visible,"Esc desde Reportes regresa inmediato a Ventas");
            Press(main,Keys.F9);Check(vat.Visible,"F9 abre IVA preservando instancia");
            main.Size=new Size(1366,768);var navigationWatch=Stopwatch.StartNew();int forms=Application.OpenForms.Count;long memoryBefore=Process.GetCurrentProcess().WorkingSet64;
            for(int turn=0;turn<100;turn++){
                Find<Button>(main,"SalesModule").PerformClick();Check(Find<TextBox>(main,"ProductCode").Visible,"regreso inmediato Ventas "+turn);
                Find<Button>(main,"VatModule").PerformClick();Check(Find<ReportsForm>(main,"VatView")==vat&&vat.Visible,"IVA reutiliza instancia "+turn);
            }
            navigationWatch.Stop();Check(Application.OpenForms.Count==forms,"navegacion repetida no acumula formularios");
            Console.WriteLine("METRICA_200_CAMBIOS_MS="+navigationWatch.ElapsedMilliseconds+" WORKING_SET_ANTES="+memoryBefore+" DESPUES="+Process.GetCurrentProcess().WorkingSet64+" HANDLES="+Process.GetCurrentProcess().HandleCount);
            Check(!vat.TopLevel&&vat.Parent==Find<ReportsForm>(main,"VatView").Parent,"IVA integrado al contenedor principal");
            await Wait(delegate{return !vat.IsWorking&&!keyboardReport.IsWorking;});vat.Close();main.Close();Check(main.IsDisposed,"cierre principal tras consultas");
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
        System.Globalization.CultureInfo.DefaultThreadCurrentCulture=System.Globalization.CultureInfo.GetCultureInfo("es-CL");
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
