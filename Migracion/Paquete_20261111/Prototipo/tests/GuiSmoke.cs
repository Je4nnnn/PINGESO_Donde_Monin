using System;
using System.Windows.Forms;
using System.Windows.Automation;
using DondeMonin;
class GuiSmoke {
 static T Find<T>(Control root,string text) where T:Control {foreach(Control c in root.Controls){T candidate=c as T;if(candidate!=null&&(text==null||c.Text==text))return candidate;T child=Find<T>(c,text);if(child!=null)return child;}return null;}
 [STAThread] static int Main(){try{Application.EnableVisualStyles();using(MainForm form=new MainForm()){
  form.ShowInTaskbar=false;form.Opacity=0;form.Show();Application.DoEvents();
  Button add=Find<Button>(form,"Agregar");ListBox cart=Find<ListBox>(form,null);if(add==null||cart==null)throw new Exception("Faltan controles de venta");add.PerformClick();if(cart.Items.Count!=1)throw new Exception("Agregar no actualizo carrito");Console.WriteLine("PASS GUI agregar producto");
  cart.SelectedIndex=0;Find<Button>(form,"Quitar linea").PerformClick();if(cart.Items.Count!=0)throw new Exception("Quitar no actualizo carrito");Console.WriteLine("PASS GUI quitar linea");
  add.PerformClick();Find<Button>(form,"Vaciar").PerformClick();if(cart.Items.Count!=0)throw new Exception("Vaciar no actualizo carrito");Console.WriteLine("PASS GUI vaciar");
  AutomationElement element=AutomationElement.FromHandle(form.Handle);if(element==null)throw new Exception("UIA no obtuvo raiz propia");Console.WriteLine("PASS UIA raiz propia: "+element.Current.ControlType.ProgrammaticName);
  int nodes=0;TreeWalker walker=TreeWalker.ControlViewWalker;AutomationElement childElement=walker.GetFirstChild(element);while(childElement!=null&&nodes<40){nodes++;childElement=walker.GetNextSibling(childElement);}Console.WriteLine("UIA hijos directos: "+nodes);if(nodes==0)Console.WriteLine("NO VERIFICADO UIA hijos: proveedor sin hijos accesibles");else Console.WriteLine("PASS UIA hijos propios");
  form.Close();}return 0;}catch(Exception e){Console.WriteLine("FAIL GUI "+e.GetType().Name+": "+e.Message);return 1;}}
}
