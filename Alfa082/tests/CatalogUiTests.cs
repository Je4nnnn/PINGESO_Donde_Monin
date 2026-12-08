using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Threading;
using System.Windows.Forms;
using DondeMonin.Alfa01.Application;
using DondeMonin.Alfa01.Domain;
using DondeMonin.Alfa01.Infrastructure;
using DondeMonin.Alfa01.Persistence;
using DondeMonin.Alfa01.Recovery;
using DondeMonin.Alfa03.Catalog;
using DondeMonin.Alfa03.UI;
class CatalogUiTests
{
    static int count;
    static void Check(bool ok,string text){if(!ok)throw new Exception("FAIL "+text);count++;Console.WriteLine("PASS "+text);}
    static T Find<T>(Control root,string name) where T:Control {if(root.Name==name)return (T)root;foreach(Control child in root.Controls){T match=Find<T>(child,name);if(match!=null)return match;}return null;}
    static void Pump(Func<bool> ready){var watch=Stopwatch.StartNew();while(!ready()&&watch.ElapsedMilliseconds<12000){Application.DoEvents();Thread.Sleep(5);}if(!ready())throw new Exception("Timeout UI propia");}
    sealed class Prompts:IUserPrompts {internal bool Answer;internal int Calls;public bool Confirm(IWin32Window window,string message){Calls++;return Answer;}}
    sealed class Sales:MainForm {internal Sales(ISaleStore store,Checkout checkout,IBackupService backup,string profile,IErrorLog log,IUserPrompts prompts):base(store,checkout,backup,profile,log,prompts){Opacity=0;ShowInTaskbar=false;}internal void Press(Keys keys){var message=new Message();base.ProcessCmdKey(ref message,keys);}}
    static void Capture(Form form,string path){using(var image=new Bitmap(form.Width,form.Height)){form.DrawToBitmap(image,new Rectangle(Point.Empty,form.Size));image.Save(path);}}
    static int Run(string root)
    {
        if(Directory.Exists(root))throw new IOException("Directorio debe ser nuevo");Directory.CreateDirectory(root);string profile=Path.Combine(root,"PerfilFicticio");Directory.CreateDirectory(profile);string db=Path.Combine(profile,"alfa01.sqlite");var raw=ProfileData.Open(profile,false);var catalog=new ProductCatalog(db);var importer=new CatalogImporter(db);var log=new ErrorLog(Path.Combine(profile,"Logs"));var prompts=new Prompts();
        string excel=Path.Combine(root,"ficticio_ui.xlsx");CatalogTests.Fixture(excel,new List<string[]>{CatalogTests.Row("008","$1.500"),CatalogTests.Row("009","$2.000")},false,false,false,false);
        using(var preview=new ImportPreviewForm(importer,importer.Preview(excel),log,prompts))
        {
            preview.Opacity=0;preview.ShowInTaskbar=false;preview.Show();var apply=Find<Button>(preview,"ApplyImport");
            Check(Find<DataGridView>(preview,"ImportRows").Rows.Count==2&&catalog.List().Count==0,"vista previa no escribe catalogo");
            apply.PerformClick();Check(prompts.Calls==1&&catalog.List().Count==0,"No cancela importacion sin cambios");prompts.Answer=true;apply.PerformClick();Pump(delegate{return preview.Imported&&Find<Button>(preview,"ImportBack").Enabled;});
            Check(catalog.List().Count==2&&!apply.Enabled,"Si confirma importacion solo tras commit");Capture(preview,Path.Combine(root,"Importacion_ficticia.png"));preview.Close();
        }
        using(var products=new ProductsForm(catalog,importer,log,prompts))
        {
            products.Opacity=0;products.ShowInTaskbar=false;products.Show();var save=Find<Button>(products,"SaveProduct");Pump(delegate{return save.Enabled;});
            var grid=Find<DataGridView>(products,"ProductList");var filter=Find<TextBox>(products,"FilterProducts");
            Check(grid.Rows.Count==2,"Productos lista catalogo persistente");filter.Text="008";Check(grid.Rows.Count==1,"busqueda Productos filtra codigo");
            var code=Find<TextBox>(products,"EditCode");var description=Find<TextBox>(products,"EditDescription");var price=Find<NumericUpDown>(products,"EditPrice");var cost=Find<TextBox>(products,"EditCost");var active=Find<CheckBox>(products,"EditActive");
            Check(code.ReadOnly&&Find<Label>(products,"ProductIdentity").Text.Contains(catalog.Find("008").Id),"identidad seleccionada visible e inmutable");
            cost.Text="1,5";save.PerformClick();Check(catalog.Find("008").Values.Cost==500&&Find<Label>(products,"ProductsStatus").Text.Contains("No se"),"precio invalido no se guarda desde UI");
            cost.Text="500";description.Text="Producto ficticio editado UI";price.Value=1800;save.PerformClick();Pump(delegate{return save.Enabled;});Check(catalog.Find("008").Values.Price==1800&&catalog.Find("008").Values.Description.Contains("editado UI"),"edicion UI persiste descripcion y precio");
            filter.Text="";Find<Button>(products,"NewProduct").PerformClick();code.Text="FICT-X";description.Text="Nuevo ficticio UI";price.Value=500;Find<ComboBox>(products,"EditDepartment").Text="Departamento ficticio";save.PerformClick();Pump(delegate{return save.Enabled;});Check(catalog.Find("FICT-X")!=null,"crear producto desde UI");
            filter.Text="FICT-X";active.Checked=false;save.PerformClick();Pump(delegate{return save.Enabled;});Check(!catalog.Find("FICT-X").Values.Active,"desactivar desde UI sin eliminar");
            active.Checked=true;save.PerformClick();Pump(delegate{return save.Enabled;});Check(catalog.Find("FICT-X").Values.Active,"reactivar desde UI");
            foreach(Size size in new[]{new Size(1366,768),new Size(800,600)}){products.Size=size;products.PerformLayout();Application.DoEvents();Check(save.Visible&&save.Width>50&&grid.Height>100,"Productos geometria "+size.Width+"x"+size.Height);Capture(products,Path.Combine(root,"Productos_"+size.Width+"x"+size.Height+".png"));}
            products.Close();
        }
        var live=new CatalogSalesStore(raw);var checkout=new Checkout(live,new IntentJournal(profile),log);
        using(var sales=new Sales(live,checkout,new SqliteBackup(db),profile,log,prompts){CatalogAdmin=catalog,CatalogImport=importer})
        {
            sales.Show();Pump(delegate{return Find<Button>(sales,"RefreshHistory").Enabled;});
            Check(Find<Button>(sales,"ProductsModule").Enabled,"modulo Productos integrado en Ventas");
            using(var timer=new System.Windows.Forms.Timer())
            {
                timer.Interval=30;timer.Tick+=delegate{ProductsForm child=null;foreach(Form candidate in Application.OpenForms)if(candidate is ProductsForm)child=(ProductsForm)candidate;if(child==null||!Find<Button>(child,"SaveProduct").Enabled)return;timer.Stop();child.Close();};timer.Start();sales.Press(Keys.F6);Pump(delegate{return Find<ProductsForm>(sales,"ProductsView")==null;});timer.Stop();
            }
            var code=Find<TextBox>(sales,"ProductCode");var quantity=Find<NumericUpDown>(sales,"AddQuantity");var ticket=Find<DataGridView>(sales,"Ticket");
            code.Text="008";quantity.Value=2;code.Focus();sales.Press(Keys.Enter);code.Text="FICT-X";quantity.Value=3;sales.Press(Keys.F2);
            Check(ticket.Rows.Count==2&&Convert.ToInt64(ticket.Rows[0].Cells["Price"].Value)==1800&&Find<Label>(sales,"TicketTotal").Text.Contains(5100L.ToString("N0")),"catalogo editado a Ventas Enter multiples productos total 5100");
            sales.Press(Keys.F12);Pump(delegate{return Find<Button>(sales,"RefreshHistory").Enabled&&code.Enabled;});Check(raw.Recent(20).Count==1&&raw.Recent(20)[0].Total==5100,"venta simulada integrada confirmada y durable");
            Capture(sales,Path.Combine(root,"Ventas_catalogo_ficticio.png"));sales.Close();
        }
        using(var reopened=new ProductsForm(new ProductCatalog(db),new CatalogImporter(db),log,prompts)){reopened.Opacity=0;reopened.ShowInTaskbar=false;reopened.Show();Pump(delegate{return Find<Button>(reopened,"SaveProduct").Enabled;});Check(Find<DataGridView>(reopened,"ProductList").Rows.Count==3,"reabrir Productos conserva catalogo");reopened.Close();}
        raw.CheckIntegrity();Check(raw.Recent(20).Count==1,"reabrir conserva ventas e integridad");Console.WriteLine("PASS TOTAL "+count);return 0;
    }
    [STAThread] static int Main(string[] args)
    {
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);Control.CheckForIllegalCrossThreadCalls=true;Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
        System.Globalization.CultureInfo.DefaultThreadCurrentCulture=System.Globalization.CultureInfo.GetCultureInfo("es-CL");
        int result=1;EventHandler execute=null;execute=delegate{Application.Idle-=execute;try{if(args.Length!=1)throw new ArgumentException("Destino nuevo");result=Run(ProjectPaths.Inside(args[0]));}catch(Exception e){Console.Error.WriteLine(e);result=1;}finally{Application.ExitThread();}};Application.Idle+=execute;Application.Run(new ApplicationContext());return result;
    }
}
