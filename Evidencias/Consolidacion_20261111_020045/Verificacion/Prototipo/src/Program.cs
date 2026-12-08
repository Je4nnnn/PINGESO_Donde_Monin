using System;
using System.Drawing;
using System.Windows.Forms;
namespace DondeMonin {
 public sealed class MainForm:Form {
  readonly Register register=new Register(); readonly ComboBox products=new ComboBox(); readonly NumericUpDown quantity=new NumericUpDown(); readonly ListBox cart=new ListBox(); readonly Label totals=new Label(); readonly Label daily=new Label(); readonly TabControl tabs=new TabControl();
  public MainForm(){
   Text="DONDE MONIN - DEMOSTRACION";Name="MainForm";ClientSize=new Size(800,520);MinimumSize=new Size(680,480);Font=new Font("Segoe UI",10);StartPosition=FormStartPosition.CenterScreen;
   tabs.Dock=DockStyle.Fill; Controls.Add(tabs); TabPage sale=new TabPage("Ventas");TabPage summary=new TabPage("Resumen del dia");tabs.TabPages.Add(sale);tabs.TabPages.Add(summary);
   TableLayoutPanel layout=new TableLayoutPanel();layout.Dock=DockStyle.Fill;layout.ColumnCount=1;layout.RowCount=5;layout.RowStyles.Add(new RowStyle(SizeType.Absolute,48));layout.RowStyles.Add(new RowStyle(SizeType.Absolute,48));layout.RowStyles.Add(new RowStyle(SizeType.Percent,100));layout.RowStyles.Add(new RowStyle(SizeType.Absolute,65));layout.RowStyles.Add(new RowStyle(SizeType.Absolute,50));sale.Controls.Add(layout);
   Label notice=new Label();notice.Text="DATOS FICTICIOS | Sin persistencia: al cerrar se pierde la sesion";notice.Dock=DockStyle.Fill;notice.TextAlign=ContentAlignment.MiddleLeft;layout.Controls.Add(notice);
   FlowLayoutPanel pick=new FlowLayoutPanel();pick.Dock=DockStyle.Fill;products.DropDownStyle=ComboBoxStyle.DropDownList;products.Width=300;products.AccessibleName="Producto ficticio";products.Items.AddRange(new object[]{new Product("Completo demo",2500,true),new Product("Hamburguesa demo",4500,true),new Product("Bebida demo",1500,true),new Product("Ejemplo exento ficticio",1000,false)});products.SelectedIndex=0;quantity.Minimum=1;quantity.Maximum=999;quantity.Value=1;quantity.Width=70;quantity.AccessibleName="Cantidad";pick.Controls.Add(products);pick.Controls.Add(quantity);pick.Controls.Add(Button("Agregar",delegate{register.Add((Product)products.SelectedItem,(int)quantity.Value);RefreshView();}));layout.Controls.Add(pick);
   cart.Dock=DockStyle.Fill;cart.AccessibleName="Carrito de demostracion";layout.Controls.Add(cart);totals.Dock=DockStyle.Fill;layout.Controls.Add(totals);
   FlowLayoutPanel actions=new FlowLayoutPanel();actions.Dock=DockStyle.Fill;actions.Controls.Add(Button("Quitar linea",delegate{register.Remove(cart.SelectedIndex);RefreshView();}));actions.Controls.Add(Button("Vaciar",delegate{register.Clear();RefreshView();}));actions.Controls.Add(Button("Simular venta",delegate{Receipt r=register.Sell(DateTime.Now);RefreshView();MessageBox.Show("Venta ficticia registrada: $"+r.Total.ToString("N0"),"Simulacion");}));layout.Controls.Add(actions);
   daily.Dock=DockStyle.Fill;daily.Padding=new Padding(20);summary.Controls.Add(daily);RefreshView();
  }
  Button Button(string text,Action action){Button b=new Button();b.Text=text;b.AutoSize=true;b.AccessibleName=text;b.Click+=delegate{try{action();}catch(ArgumentException e){MessageBox.Show(e.Message,"Revise los datos");}catch(InvalidOperationException e){MessageBox.Show(e.Message,"Revise los datos");}};return b;}
  void RefreshView(){cart.Items.Clear();foreach(Line l in register.Lines)cart.Items.Add(l.Quantity+" x "+l.Product.Name+" = $"+l.Total.ToString("N0"));totals.Text="Subtotal neto: $"+(register.Total-register.Tax).ToString("N0")+" | IVA contenido estimado: $"+register.Tax.ToString("N0")+Environment.NewLine+"TOTAL CLP: $"+register.Total.ToString("N0");DateTime d=DateTime.Now;daily.Text=d.ToString("yyyy-MM-dd")+Environment.NewLine+"Ventas ficticias: "+register.DayCount(d)+Environment.NewLine+"Total: $"+register.DayTotal(d).ToString("N0")+Environment.NewLine+"IVA estimado: $"+register.DayTax(d).ToString("N0")+Environment.NewLine+"Estimacion de debito; no representa impuesto a pagar ni documento tributario.";}
  [STAThread] public static void Main(){Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);Application.Run(new MainForm());}
 }
}
