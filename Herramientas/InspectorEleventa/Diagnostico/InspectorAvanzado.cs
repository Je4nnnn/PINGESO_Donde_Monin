using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;
using System.Windows.Automation;
using Accessibility;

// Consulta seleccionada y acotada. Sin entradas, foco, textos de campos o capturas crudas.
public static class InspectorAvanzado {
 delegate bool Callback(IntPtr h,IntPtr data);
 [DllImport("user32.dll")] static extern bool EnumWindows(Callback cb,IntPtr data);
 [DllImport("user32.dll")] static extern bool EnumChildWindows(IntPtr h,Callback cb,IntPtr data);
 [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h,out uint pid);
 [DllImport("user32.dll")] static extern IntPtr GetParent(IntPtr h);
 [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
 [DllImport("user32.dll")] static extern bool IsWindowEnabled(IntPtr h);
 [DllImport("user32.dll")] static extern bool IsIconic(IntPtr h);
 [DllImport("user32.dll")] static extern bool IsZoomed(IntPtr h);
 [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h,out Rect r);
 [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int GetClassName(IntPtr h,StringBuilder text,int max);
 [DllImport("oleacc.dll")] static extern int AccessibleObjectFromWindow(IntPtr h,uint id,ref Guid iid,[MarshalAs(UnmanagedType.Interface)]out object value);
 [DllImport("oleacc.dll")] static extern int AccessibleChildren(IAccessible parent,int start,int count,[Out,MarshalAs(UnmanagedType.LPArray,SizeParamIndex=2)]object[] children,out int obtained);
 [StructLayout(LayoutKind.Sequential)] struct Rect {public int left,top,right,bottom;}
 static Dictionary<string,object> M(){return new Dictionary<string,object>();}
 static object Context(int pid,bool self){return typeof(ConsultaWindows).GetMethod("InspectProcess",BindingFlags.Static|BindingFlags.NonPublic).Invoke(null,new object[]{pid,self});}
 static object OldCall(string name,params object[] args){return typeof(ConsultaWindows).GetMethod(name,BindingFlags.Static|BindingFlags.NonPublic).Invoke(null,args);}
 static string Root {get{return Path.GetFullPath(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"..","..",".."));}}
 static bool Own(IntPtr h,int pid){uint owner;GetWindowThreadProcessId(h,out owner);return owner==pid;}
 static string Technical(string s){return s!=null&&Regex.IsMatch(s,@"^[A-Za-z_][A-Za-z0-9_.-]{0,100}$")?s:"[clase omitida]";}
 static Dictionary<string,object> Native(IntPtr h){var r=M();r["handle"]=h.ToInt64();r["parent"]=GetParent(h).ToInt64();r["visible"]=IsWindowVisible(h);r["enabled"]=IsWindowEnabled(h);r["minimized"]=IsIconic(h);r["maximized"]=IsZoomed(h);StringBuilder b=new StringBuilder(256);GetClassName(h,b,b.Capacity);r["class"]=Technical(b.ToString());Rect rect;if(GetWindowRect(h,out rect))r["bounds"]=new int[]{rect.left,rect.top,rect.right,rect.bottom};r["title"]="[omitido: puede contener informacion privada]";return r;}
 static HashSet<string> Safe=new HashSet<string>(new string[]{"Ventas","F1 Ventas","F1 - Ventas","Productos","F3 Productos","F3 - Productos","Inventario","F4 Inventario","Configuración","Reportes","Corte","Clientes","Compras","Facturas","Salir","Buscar","Cancelar","Cerrar","Catálogo","Exportar","Agregar","Nuevo","Modificar","Eliminar","Departamentos","Promociones","Importar","Guardar producto","Código del Producto","Cantidad","Descripción","Precio","Importe","Existencia"},StringComparer.OrdinalIgnoreCase);
 static string Label(string s){string t=(s??"").Replace("&","").Trim();return Safe.Contains(t)?t:"[omitido]";}
 static object UIA(IntPtr handle,int pid,string view){
  TreeWalker walker=view=="raw"?TreeWalker.RawViewWalker:view=="content"?TreeWalker.ContentViewWalker:TreeWalker.ControlViewWalker;
  AutomationElement root=AutomationElement.FromHandle(handle);if(root==null||root.Current.ProcessId!=pid)throw new InvalidOperationException("Raiz UIA ajena o inexistente");
  var q=new Queue<Tuple<AutomationElement,int,int>>();q.Enqueue(Tuple.Create(root,0,-1));var rows=new List<object>();var timer=Stopwatch.StartNew();bool limited=false;
  while(q.Count>0&&rows.Count<180&&timer.ElapsedMilliseconds<5000){var n=q.Dequeue();var row=M();try{var c=n.Item1.Current;if(c.ProcessId!=pid)continue;int id=rows.Count;row["id"]=id;row["parent"]=n.Item3;row["depth"]=n.Item2;row["type"]=c.ControlType.ProgrammaticName;row["class"]=Technical(c.ClassName);row["framework"]=Technical(c.FrameworkId);row["nativeHandle"]=c.NativeWindowHandle;row["enabled"]=c.IsEnabled;row["offscreen"]=c.IsOffscreen;row["isControl"]=c.IsControlElement;row["isContent"]=c.IsContentElement;row["name"]="[omitido]";
   if(!c.IsPassword&&(c.ControlType==ControlType.Button||c.ControlType==ControlType.MenuItem||c.ControlType==ControlType.TabItem))row["name"]=Label(c.Name);
   rows.Add(row);if(n.Item2<6){AutomationElement child=walker.GetFirstChild(n.Item1);while(child!=null&&q.Count<180&&timer.ElapsedMilliseconds<5000){q.Enqueue(Tuple.Create(child,n.Item2+1,id));child=walker.GetNextSibling(child);}if(child!=null)limited=true;}else limited=true;
  }catch(Exception e){row["errorType"]=e.GetType().Name;row["errorHresult"]=Marshal.GetHRForException(e);limited=true;if(!rows.Contains(row))rows.Add(row);}}
  var result=M();result["nodes"]=rows;result["elapsedMs"]=timer.ElapsedMilliseconds;result["partial"]=limited||q.Count>0;result["scope"]="Selected HWND, depth<=6 nodes<=180; root included even if filtered out";return result;
 }
 static object Msaa(IntPtr h){Guid iid=new Guid("618736E0-3C3D-11CF-810C-00AA00389B71");object value;int hr=AccessibleObjectFromWindow(h,0xFFFFFFFC,ref iid,out value);var result=M();result["hresult"]=hr;if(hr<0||value==null)return result;var q=new Queue<Tuple<IAccessible,int,int>>();q.Enqueue(Tuple.Create((IAccessible)value,0,-1));var rows=new List<object>();var timer=Stopwatch.StartNew();bool partial=false;
  while(q.Count>0&&rows.Count<120&&timer.ElapsedMilliseconds<4000){var n=q.Dequeue();var row=M();int parent=rows.Count;try{row["id"]=parent;row["parent"]=n.Item3;row["depth"]=n.Item2;row["role"]=n.Item1.get_accRole(0);row["state"]=n.Item1.get_accState(0);int count=n.Item1.accChildCount;row["childCount"]=count;row["name"]="[omitido]";rows.Add(row);if(n.Item2<4&&count>0){int take=Math.Min(count,Math.Min(120-rows.Count,80));object[] kids=new object[take];int got;int chr=AccessibleChildren(n.Item1,0,take,kids,out got);row["childrenHresult"]=chr;partial|=count>take;for(int j=0;j<got&&rows.Count<120;j++){IAccessible a=kids[j] as IAccessible;if(a!=null){q.Enqueue(Tuple.Create(a,n.Item2+1,parent));}else if(kids[j] is int){var simple=M();simple["id"]=rows.Count;simple["parent"]=parent;simple["childId"]=kids[j];simple["role"]=n.Item1.get_accRole(kids[j]);simple["state"]=n.Item1.get_accState(kids[j]);simple["name"]="[omitido]";rows.Add(simple);}}}else if(count>0)partial=true;
  }catch(Exception e){row["errorType"]=e.GetType().Name;row["errorHresult"]=Marshal.GetHRForException(e);partial=true;if(!rows.Contains(row))rows.Add(row);}}
  result["nodes"]=rows;result["partial"]=partial||q.Count>0;result["elapsedMs"]=timer.ElapsedMilliseconds;return result;
 }
 [STAThread] public static int Main(string[] args){
  var report=M();string output=null;
  try{if(args.Length!=4)throw new ArgumentException("pid handle mode out");int pid=Int32.Parse(args[0]);IntPtr handle=new IntPtr(Int64.Parse(args[1]));string mode=args[2];output=Path.GetFullPath(args[3]);string allowedOut=Path.Combine(Root,"Evidencias")+Path.DirectorySeparatorChar;if(!output.StartsWith(allowedOut,StringComparison.OrdinalIgnoreCase)||File.Exists(output))throw new InvalidOperationException("Destino no permitido o existente");
   var ctx=(Dictionary<string,object>)Context(pid,false);object path;if(!ctx.TryGetValue("imagePath",out path)||!String.Equals((string)path,@"C:\Program Files (x86)\AbarrotesPDV\Abarrotes.exe",StringComparison.OrdinalIgnoreCase))throw new InvalidOperationException("Ejecutable no verificado");if(mode!="windows"){if(!Own(handle,pid))throw new InvalidOperationException("HWND ajeno");bool listed=false;EnumWindows(delegate(IntPtr w,IntPtr unused){if(w==handle)listed=true;return true;},IntPtr.Zero);if(!listed)throw new InvalidOperationException("HWND no es superior de este escritorio");}
   report["timestampUtc"]=DateTime.UtcNow.ToString("o");report["mode"]=mode;report["inspector"]=Context(Process.GetCurrentProcess().Id,true);report["target"]=ctx;if(mode!="windows")report["selectedWindow"]=Native(handle);report["threadDesktop"]=OldCall("ObjectName",OldCall("GetThreadDesktop",OldCall("GetCurrentThreadId")));report["windowStation"]=OldCall("ObjectName",OldCall("GetProcessWindowStation"));
   if(mode=="windows"){var top=new List<object>();EnumWindows(delegate(IntPtr w,IntPtr unused){if(Own(w,pid)&&top.Count<100)top.Add(Native(w));return true;},IntPtr.Zero);report["topWindows"]=top;
   }else if(mode=="native"){var rows=new List<object>();var timer=Stopwatch.StartNew();bool limit=false;EnumChildWindows(handle,delegate(IntPtr child,IntPtr unused){if(rows.Count>=600||timer.ElapsedMilliseconds>4000){limit=true;return false;}if(Own(child,pid))rows.Add(Native(child));return true;},IntPtr.Zero);report["children"]=rows;report["limited"]=limit;var top=new List<object>();EnumWindows(delegate(IntPtr w,IntPtr unused){if(Own(w,pid)&&top.Count<100)top.Add(Native(w));return true;},IntPtr.Zero);report["topWindows"]=top;
   }else if(mode=="anchors"){
    var handles=new List<IntPtr>();var timer=Stopwatch.StartNew();EnumChildWindows(handle,delegate(IntPtr child,IntPtr unused){if(Own(child,pid)&&handles.Count<120)handles.Add(child);return handles.Count<120;},IntPtr.Zero);var rows=new List<object>();
    foreach(IntPtr child in handles){if(timer.ElapsedMilliseconds>7000)break;var row=Native(child);try{AutomationElement e=AutomationElement.FromHandle(child);var c=e.Current;if(c.ProcessId!=pid)continue;row["uiaType"]=c.ControlType.ProgrammaticName;row["uiaFramework"]=Technical(c.FrameworkId);row["uiaOffscreen"]=c.IsOffscreen;row["name"]="[omitido]";if(!c.IsPassword&&(c.ControlType==ControlType.Button||c.ControlType==ControlType.MenuItem||c.ControlType==ControlType.TabItem))row["name"]=Label(c.Name);}catch(Exception ex){row["errorType"]=ex.GetType().Name;row["errorHresult"]=Marshal.GetHRForException(ex);}rows.Add(row);}
    report["anchors"]=rows;report["partial"]=rows.Count<handles.Count||handles.Count>=120;report["elapsedMs"]=timer.ElapsedMilliseconds;
   }else if(mode=="msaa")report["msaa"]=Msaa(handle);else if(mode=="raw"||mode=="control"||mode=="content")report["uia"]=UIA(handle,pid,mode);else throw new ArgumentException("Modo desconocido");
   var p=Process.GetCurrentProcess();report["inspectorWorkingSetBytes"]=p.WorkingSet64;report["inspectorCpuSeconds"]=p.TotalProcessorTime.TotalSeconds;Directory.CreateDirectory(Path.GetDirectoryName(output));using(var stream=new FileStream(output,FileMode.CreateNew,FileAccess.Write)){byte[] bytes=new UTF8Encoding(false).GetBytes(new JavaScriptSerializer().Serialize(report));stream.Write(bytes,0,bytes.Length);}return 0;
  }catch(Exception e){Console.Error.WriteLine(e.GetType().Name+": "+e.Message);return 1;}
 }
}
