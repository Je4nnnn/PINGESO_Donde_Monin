using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Web.Script.Serialization;
using System.Windows.Automation;

// Metadatos y estructura exclusivamente. Sin titulos, valores, texto, SID de usuario ni acciones.
public static class ConsultaWindows {
 [DllImport("kernel32.dll",SetLastError=true)] static extern IntPtr OpenProcess(uint access,bool inherit,int pid);
 [DllImport("kernel32.dll",SetLastError=true,CharSet=CharSet.Unicode)] static extern bool QueryFullProcessImageName(IntPtr h,uint flags,StringBuilder path,ref int size);
 [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);
 [DllImport("advapi32.dll",SetLastError=true)] static extern bool OpenProcessToken(IntPtr h,uint access,out IntPtr token);
 [DllImport("advapi32.dll",SetLastError=true)] static extern bool GetTokenInformation(IntPtr t,int kind,IntPtr buffer,int size,out int returned);
 [DllImport("advapi32.dll")] static extern IntPtr GetSidSubAuthorityCount(IntPtr sid);
 [DllImport("advapi32.dll")] static extern IntPtr GetSidSubAuthority(IntPtr sid,uint index);
 [DllImport("advapi32.dll")] static extern bool IsTokenRestricted(IntPtr token);
 [DllImport("kernel32.dll")] static extern uint GetCurrentThreadId();
 [DllImport("user32.dll")] static extern IntPtr GetProcessWindowStation();
 [DllImport("user32.dll")] static extern IntPtr GetThreadDesktop(uint thread);
 [DllImport("user32.dll",SetLastError=true)] static extern IntPtr OpenInputDesktop(uint flags,bool inherit,uint access);
 [DllImport("user32.dll")] static extern bool CloseDesktop(IntPtr desktop);
 [DllImport("user32.dll",CharSet=CharSet.Unicode,SetLastError=true)] static extern bool GetUserObjectInformation(IntPtr h,int index,StringBuilder value,int bytes,out int needed);
 delegate bool WindowCallback(IntPtr window,IntPtr data);
 [DllImport("user32.dll",SetLastError=true)] static extern bool EnumWindows(WindowCallback callback,IntPtr data);
 [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr window,out uint pid);
 [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr window);
 static Dictionary<string,object> Map(){return new Dictionary<string,object>();}
 static object TokenInt(IntPtr token,int kind){IntPtr b=Marshal.AllocHGlobal(4);try{int n;if(!GetTokenInformation(token,kind,b,4,out n))return "error:"+Marshal.GetLastWin32Error();return Marshal.ReadInt32(b);}finally{Marshal.FreeHGlobal(b);}}
 static string ObjectName(IntPtr h){if(h==IntPtr.Zero)return "no disponible";StringBuilder b=new StringBuilder(256);int n;return GetUserObjectInformation(h,2,b,512,out n)?b.ToString():"error:"+Marshal.GetLastWin32Error();}
 static Dictionary<string,object> InspectProcess(int pid,bool current){
  Dictionary<string,object> r=Map();r["pid"]=pid;
  try{Process p=Process.GetProcessById(pid);r["name"]=p.ProcessName;r["sessionId"]=p.SessionId;r["mainWindowHandle"]=p.MainWindowHandle.ToInt64();}catch(Exception e){r["processError"]=e.GetType().Name;}
  IntPtr h=OpenProcess(0x1000,false,pid);r["queryLimitedAllowed"]=h!=IntPtr.Zero;
  if(h==IntPtr.Zero){r["openProcessError"]=Marshal.GetLastWin32Error();return r;}
  try{StringBuilder b=new StringBuilder(2048);int n=b.Capacity;if(QueryFullProcessImageName(h,0,b,ref n))r["imagePath"]=current?"[ejecutable del inspector]":b.ToString();else r["imagePathError"]=Marshal.GetLastWin32Error();
   IntPtr token;if(!OpenProcessToken(h,8,out token)){r["tokenError"]=Marshal.GetLastWin32Error();return r;}
   try{r["elevated"]=TokenInt(token,20);r["elevationType"]=TokenInt(token,18);r["isAppContainer"]=TokenInt(token,29);r["restricted"]=IsTokenRestricted(token);int needed;GetTokenInformation(token,25,IntPtr.Zero,0,out needed);if(needed>0){IntPtr info=Marshal.AllocHGlobal(needed);try{if(GetTokenInformation(token,25,info,needed,out needed)){IntPtr sid=Marshal.ReadIntPtr(info);byte count=Marshal.ReadByte(GetSidSubAuthorityCount(sid));int rid=Marshal.ReadInt32(GetSidSubAuthority(sid,(uint)(count-1)));r["integrityRid"]=rid;r["integrity"]=rid<4096?"Untrusted":rid<8192?"Low":rid<12288?"Medium":rid<16384?"High":"System+";}else r["integrityError"]=Marshal.GetLastWin32Error();}finally{Marshal.FreeHGlobal(info);}}}finally{CloseHandle(token);}
  }finally{CloseHandle(h);}return r;
 }
 static string Root {get{return Path.GetFullPath(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"..\\..\\.."));}}
 static string Allowed {get{return @"C:\Program Files (x86)\AbarrotesPDV\Abarrotes.exe";}}
 static List<object> ReadTree(IntPtr handle,int pid,int depth,int max){
  AutomationElement root=AutomationElement.FromHandle(handle);if(root==null||root.Current.ProcessId!=pid)throw new InvalidOperationException("Handle fuera del proceso elegido");
  Queue<Tuple<AutomationElement,int,int>> q=new Queue<Tuple<AutomationElement,int,int>>();q.Enqueue(Tuple.Create(root,0,-1));List<object> rows=new List<object>();Stopwatch clock=Stopwatch.StartNew();
  HashSet<string> safe=new HashSet<string>(new string[]{"Ventas","F1 Ventas","F1 - Ventas","Creditos","Créditos","F2 Créditos","Productos","F3 Productos","Inventario","F4 Inventario","Configuración","Configuracion","Reportes","Corte","Clientes","Compras","Facturas","Salir","Buscar","Cancelar","Cerrar","Catálogo","Exportar","Agregar","Vaciar","Resumen del dia"},StringComparer.OrdinalIgnoreCase);
  while(q.Count>0&&rows.Count<max&&clock.ElapsedMilliseconds<8000){var item=q.Dequeue();AutomationElement e=item.Item1;Dictionary<string,object> row=Map();try{var c=e.Current;if(c.ProcessId!=pid)continue;row["id"]=rows.Count;row["parent"]=item.Item3;row["depth"]=item.Item2;row["type"]=c.ControlType.ProgrammaticName;row["enabled"]=c.IsEnabled;row["offscreen"]=c.IsOffscreen;string name="[omitido]";if(!c.IsPassword&&(c.ControlType==ControlType.Button||c.ControlType==ControlType.MenuItem||c.ControlType==ControlType.TabItem)){string candidate=c.Name;string normalized=candidate==null?"":candidate.Replace("&","").Trim();if(safe.Contains(normalized))name=normalized;}row["name"]=name;int parent=rows.Count;rows.Add(row);if(item.Item2<depth){AutomationElement child=TreeWalker.ControlViewWalker.GetFirstChild(e);while(child!=null&&q.Count<max&&clock.ElapsedMilliseconds<8000){q.Enqueue(Tuple.Create(child,item.Item2+1,parent));child=TreeWalker.ControlViewWalker.GetNextSibling(child);}}}catch(Exception ex){row["error"]=ex.GetType().Name;rows.Add(row);}}
  Dictionary<string,object> status=Map();status["traversalStatus"]=true;status["remainingQueued"]=q.Count;status["elapsedMs"]=clock.ElapsedMilliseconds;status["coverage"]= "Instantanea limitada a profundidad/nodos; no certifica mapa completo";rows.Add(status);return rows;
 }
 [STAThread] public static int Main(string[] args){
  Dictionary<string,object> report=Map();string output=null;
  try{int pid=0;long selected=0;for(int i=0;i<args.Length;i++){if(args[i]=="--pid")pid=Int32.Parse(args[++i]);else if(args[i]=="--window")selected=Int64.Parse(args[++i]);else if(args[i]=="--out")output=args[++i];else throw new ArgumentException("Argumento desconocido");}
   if(output==null)throw new ArgumentException("Se requiere --out dentro de Evidencias");output=Path.GetFullPath(output);string evidence=Path.Combine(Root,"Evidencias")+Path.DirectorySeparatorChar;if(!output.StartsWith(evidence,StringComparison.OrdinalIgnoreCase))throw new ArgumentException("Destino fuera de Evidencias");if(File.Exists(output))throw new ArgumentException("No sobrescribir evidencia existente");
   int self=Process.GetCurrentProcess().Id;report["timestampUtc"]=DateTime.UtcNow.ToString("o");report["inspector"]=InspectProcess(self,true);report["windowStation"]=ObjectName(GetProcessWindowStation());report["threadDesktop"]=ObjectName(GetThreadDesktop(GetCurrentThreadId()));IntPtr input=OpenInputDesktop(0,false,1);if(input==IntPtr.Zero)report["inputDesktopError"]=Marshal.GetLastWin32Error();else{try{report["inputDesktop"]=ObjectName(input);}finally{CloseDesktop(input);}}
   List<object> targets=new List<object>();HashSet<int> pids=new HashSet<int>();if(pid>0)pids.Add(pid);else foreach(Process p in Process.GetProcessesByName("Abarrotes")){pids.Add(p.Id);p.Dispose();}foreach(int id in pids)targets.Add(InspectProcess(id,false));report["targets"]=targets;
   List<object> windows=new List<object>();int enumerated=0;bool enumeration=EnumWindows(delegate(IntPtr h,IntPtr unused){enumerated++;uint owner;GetWindowThreadProcessId(h,out owner);if(pids.Contains((int)owner)){Dictionary<string,object> w=Map();w["handle"]=h.ToInt64();w["pid"]=owner;w["visible"]=IsWindowVisible(h);windows.Add(w);}return true;},IntPtr.Zero);report["enumWindowsSucceeded"]=enumeration;if(!enumeration)report["enumWindowsError"]=Marshal.GetLastWin32Error();report["desktopWindowCount"]=enumerated;report["targetWindows"]=windows;
   if(pid>0){Dictionary<string,object> verified=InspectProcess(pid,false);object path;if(verified.TryGetValue("imagePath",out path)&&String.Equals((string)path,Allowed,StringComparison.OrdinalIgnoreCase)){AutomationElementCollection matches=AutomationElement.RootElement.FindAll(TreeScope.Children,new PropertyCondition(AutomationElement.ProcessIdProperty,pid));report["uiaDesktopMatchedWindows"]=matches.Count;}else report["uiaDesktopProbe"]="No realizada: ejecutable no verificado";}
   if(selected!=0){if(pid<=0)throw new ArgumentException("UIA requiere --pid explicito");Dictionary<string,object> verified=InspectProcess(pid,false);object path;if(!verified.TryGetValue("imagePath",out path)||!String.Equals((string)path,Allowed,StringComparison.OrdinalIgnoreCase))throw new InvalidOperationException("Ruta del ejecutable no verificable o no permitida");bool listed=false;foreach(Dictionary<string,object> w in windows)if((long)w["handle"]==selected)listed=true;if(!listed)throw new InvalidOperationException("Ventana no pertenece al proceso seleccionado en este escritorio");report["uia"]=ReadTree(new IntPtr(selected),pid,4,150);}else report["uia"]="No solicitada: seleccionar PID/handle de targetWindows verificados";
   Directory.CreateDirectory(Path.GetDirectoryName(output));File.WriteAllText(output,new JavaScriptSerializer().Serialize(report),new UTF8Encoding(false));Console.WriteLine("Resultado guardado en Evidencias");return 0;
  }catch(Exception e){report["error"]=e.GetType().Name+": "+e.Message;if(output!=null&&output.StartsWith(Path.Combine(Root,"Evidencias")+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase)&&!File.Exists(output)){Directory.CreateDirectory(Path.GetDirectoryName(output));File.WriteAllText(output,new JavaScriptSerializer().Serialize(report),new UTF8Encoding(false));}Console.Error.WriteLine(e.GetType().Name+": "+e.Message);return 1;}
 }
}
