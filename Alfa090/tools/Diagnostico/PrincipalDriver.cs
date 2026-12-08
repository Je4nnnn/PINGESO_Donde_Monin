using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Automation;
class PrincipalDriver
{
    delegate bool EnumProc(IntPtr window,IntPtr data);
    [DllImport("user32.dll")]static extern bool EnumWindows(EnumProc callback,IntPtr data);
    [DllImport("user32.dll")]static extern bool EnumChildWindows(IntPtr parent,EnumProc callback,IntPtr data);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern int GetClassName(IntPtr window,StringBuilder text,int max);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern IntPtr SendMessageTimeout(IntPtr window,uint message,IntPtr w,string text,uint flags,uint milliseconds,out IntPtr result);
    [DllImport("user32.dll")]static extern uint GetWindowThreadProcessId(IntPtr window,out uint pid);
    [DllImport("user32.dll")]static extern bool IsWindowVisible(IntPtr window);
    [DllImport("user32.dll")]static extern bool IsWindow(IntPtr window);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern int GetWindowText(IntPtr window,StringBuilder text,int max);
    [DllImport("user32.dll")]static extern bool PostMessage(IntPtr window,uint message,IntPtr w,IntPtr l);
    static int pid;
    static string folder,exe,profile,mode;
    static Process app;
    static int steps;
    static void Log(string text){Console.WriteLine(DateTime.UtcNow.ToString("o")+" "+text);}
    static void Check(bool ok,string label){if(!ok)throw new Exception("FAIL "+label);Log("PASS "+(++steps)+" "+label);}
    static void Wait(Func<bool> condition,string label,int limit)
    {var watch=Stopwatch.StartNew();while(watch.ElapsedMilliseconds<limit){if(mode=="observed"&&Directory.GetFiles(folder,"critical_detected.txt",SearchOption.AllDirectories).Length>0)throw new Exception("Excepcion UI critica capturada; escenario detenido, conservar traza");if(condition())return;if(app!=null&&app.HasExited)throw new Exception("Principal termino prematuramente "+app.ExitCode);Thread.Sleep(30);}throw new Exception("Timeout "+label);}
    static void Own(IntPtr window){uint owner;GetWindowThreadProcessId(window,out owner);if(owner!=(uint)pid)throw new Exception("Ventana no pertenece al proceso propio");}
    static string Text(IntPtr window){Own(window);var text=new StringBuilder(1500);GetWindowText(window,text,text.Capacity);return text.ToString();}
    static IntPtr Window(string title)
    {
        IntPtr found=IntPtr.Zero;EnumWindows(delegate(IntPtr window,IntPtr data){uint owner;GetWindowThreadProcessId(window,out owner);if(owner==(uint)pid&&IsWindowVisible(window)){string text=Text(window);if(text.IndexOf(title,StringComparison.OrdinalIgnoreCase)>=0)found=window;}return true;},IntPtr.Zero);return found;
    }
    static AutomationElement Element(IntPtr window,string id)
        {
        Own(window);AutomationElement found=null;
        EnumChildWindows(window,delegate(IntPtr child,IntPtr unused)
        {
            Own(child);var candidate=AutomationElement.FromHandle(child);
            if(candidate.Current.AutomationId==id){found=candidate;return false;}return true;
        },IntPtr.Zero);
        return found;
    }
    static AutomationElement Need(IntPtr window,string id){AutomationElement value=Element(window,id);if(value==null)throw new Exception("Control no encontrado "+id);return value;}
    static bool Enabled(IntPtr window,string id){var e=Element(window,id);return e!=null&&e.Current.IsEnabled;}
    static string Read(IntPtr window,string id){var e=Need(window,id);IntPtr h=new IntPtr(e.Current.NativeWindowHandle);return h!=IntPtr.Zero?Text(h):e.Current.Name;}
    static void Click(IntPtr window,string id)
    {var e=Need(window,id);if(!e.Current.IsEnabled)throw new Exception("Boton deshabilitado "+id);IntPtr h=new IntPtr(e.Current.NativeWindowHandle);Own(h);if(!PostMessage(h,0x00F5,IntPtr.Zero,IntPtr.Zero))throw new Exception("Post BM_CLICK fallido");}
    static void Set(IntPtr window,string id,string text)
    {
        AutomationElement e=Need(window,id);object pattern;
        if(e.TryGetCurrentPattern(ValuePattern.Pattern,out pattern)){((ValuePattern)pattern).SetValue(text);return;}
        var child=e.FindFirst(TreeScope.Descendants,new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Edit));
        if(child!=null&&child.TryGetCurrentPattern(ValuePattern.Pattern,out pattern)){((ValuePattern)pattern).SetValue(text);return;}
        IntPtr spinner=new IntPtr(e.Current.NativeWindowHandle),edit=IntPtr.Zero;
        if(spinner!=IntPtr.Zero)
        {
            Own(spinner);EnumChildWindows(spinner,delegate(IntPtr h,IntPtr unused){Own(h);var cls=new StringBuilder(200);GetClassName(h,cls,cls.Capacity);if(cls.ToString().IndexOf("EDIT",StringComparison.OrdinalIgnoreCase)>=0)edit=h;return true;},IntPtr.Zero);
            if(edit!=IntPtr.Zero){IntPtr result;if(SendMessageTimeout(edit,0x000C,IntPtr.Zero,text,2,1200,out result)==IntPtr.Zero)throw new Exception("No se pudo escribir edit numerico propio");return;}
        }
        throw new Exception("Sin ValuePattern "+id);
    }
    static void Close(IntPtr window){Own(window);PostMessage(window,0x10,IntPtr.Zero,IntPtr.Zero);}
    static Process Tool(string arguments)
    {var info=new ProcessStartInfo(Path.Combine(folder,"..","LabDataTools_r2.exe"),arguments);info.UseShellExecute=false;info.CreateNoWindow=true;return Process.Start(info);}
    static Process Lock(string tag)
    {string ready=Path.Combine(folder,tag+"_ready.txt"),done=Path.Combine(folder,tag+"_done.txt");var p=Tool("lock "+profile+" 2600 \""+ready+"\" \""+done+"\"");Wait(delegate{return File.Exists(ready);},"lock propio",5000);return p;}
    static void FinishLock(Process process){if(!process.WaitForExit(7000)){process.Kill();throw new Exception("Timeout lock propio");}Check(process.ExitCode==0,"lock ficticio liberado");process.Dispose();}
    static IntPtr Start()
    {
        ProcessStartInfo info;
        if(mode=="observed")info=new ProcessStartInfo(Path.Combine(folder,"..","ManagedObservation_r3.exe"),"maincheck \""+exe+"\" \""+Path.Combine(folder,"Managed_"+Guid.NewGuid().ToString("N"))+"\" "+profile);
        else info=new ProcessStartInfo(exe,profile);
        info.UseShellExecute=false;info.CreateNoWindow=true;info.RedirectStandardOutput=true;info.RedirectStandardError=true;
        app=Process.Start(info);pid=app.Id;
        Wait(delegate {
            try {return String.Equals(Path.GetFullPath(app.MainModule.FileName),Path.GetFullPath(info.FileName),StringComparison.OrdinalIgnoreCase);}
            catch(NullReferenceException){return false;}
            catch(System.ComponentModel.Win32Exception){return false;}
        },"identidad del proceso recien creado",5000);
        app.OutputDataReceived+=delegate(object sender,DataReceivedEventArgs e){if(e.Data!=null)File.AppendAllText(Path.Combine(folder,"app_stdout.txt"),e.Data+Environment.NewLine);};
        app.ErrorDataReceived+=delegate(object sender,DataReceivedEventArgs e){if(e.Data!=null)File.AppendAllText(Path.Combine(folder,"app_stderr.txt"),e.Data+Environment.NewLine);};
        app.BeginOutputReadLine();app.BeginErrorReadLine();Log("START pid="+pid+" mode="+mode+" executable="+info.FileName+" profile="+profile);
        Wait(delegate{return Window("SOLO PRUEBAS")!=IntPtr.Zero;},"ventana principal",12000);IntPtr window=Window("SOLO PRUEBAS");Wait(delegate{return Enabled(window,"SearchProduct");},"inicio completo",12000);return window;
    }
    static void Inventory(IntPtr window)
    {foreach(AutomationElement e in AutomationElement.FromHandle(window).FindAll(TreeScope.Descendants,Condition.TrueCondition)){if(e.Current.ProcessId==pid)Log("CONTROL id="+e.Current.AutomationId+" name="+e.Current.Name+" type="+e.Current.ControlType.ProgrammaticName+" hwnd="+e.Current.NativeWindowHandle);}}
    static void CheckReports(IntPtr main,int cycle)
    {
        int gross=(cycle+1)*7260+50*cycle*(cycle+1);
        foreach(bool vat in new[]{false,true})
        {
            Click(main,vat?"VatModule":"ReportsModule");
            string title=vat?"IVA ESTIMADO":"REPORTES";
            Wait(delegate{return Window(title)!=IntPtr.Zero;},"ventana administrativa",5000);IntPtr report=Window(title);
            Wait(delegate{return Enabled(report,"ReportQuery")&&Read(report,"ReportStatus").Contains("Consulta completa");},"consulta real SQLite",7000);
            string summary=Read(report,"ReportSummary");
            Check(summary.Contains(gross.ToString("N0",System.Globalization.CultureInfo.GetCultureInfo("es-CL")))&&Enabled(main,"SearchProduct"),"reporte real total "+gross+" Ventas disponible vat="+vat);
            if(vat)Check(summary.Contains("NO DETERMINADO")&&summary.Contains("SIN CLASIFICAR"),"IVA real no inventa clasificacion ni impuesto pagadero");
            Click(report,"ReportMonth");Wait(delegate{return Enabled(report,"ReportQuery");},"mes real",7000);
            Check(Read(report,"ReportSummary").Contains(gross.ToString("N0",System.Globalization.CultureInfo.GetCultureInfo("es-CL"))),"mes real coincide con ventas ficticias");
            Close(report);Wait(delegate{return !IsWindow(report);},"cierre administrativo",5000);
        }
    }
    static void Run()
    {
        using(Process seed=Tool("seed "+profile)){if(!seed.WaitForExit(8000)||seed.ExitCode!=0)throw new Exception("No se creo perfil ficticio");}
        IntPtr main=Start();
        if(mode=="inventory"){Inventory(main);Close(main);if(!app.WaitForExit(5000))throw new Exception("No cierra inventario");return;}
        for(int cycle=0;cycle<3;cycle++)
        {
            string pendingId=null;
            for(int search=0;search<3;search++)
            {
                Click(main,"SearchProduct");Wait(delegate{return Window("Buscar producto")!=IntPtr.Zero;},"busqueda modal",5000);IntPtr modal=Window("Buscar producto");
                Set(modal,"SearchText","TEST-A");Click(modal,"ChooseProduct");Wait(delegate{return !IsWindow(modal);},"cierre busqueda",5000);
                Check(Enabled(main,"SearchProduct"),"principal responde despues de busqueda modal "+cycle+"/"+search);
            }
            Set(main,"LineQuantity","2");Click(main,"ApplyQuantity");Thread.Sleep(100);
            Check(Read(main,"TicketTotal").Contains("4.760"),"cantidad actualiza filas y total 4760");
            Click(main,"ProductsModule");Wait(delegate{return Window("PRODUCTOS · LABORATORIO")!=IntPtr.Zero;},"Productos",5000);IntPtr products=Window("PRODUCTOS · LABORATORIO");Wait(delegate{return Enabled(products,"SaveProduct");},"listado Productos",5000);
            Set(products,"FilterProducts","TEST-B");Set(products,"EditPrice",(2500+cycle*100).ToString());
            if(cycle==0)
            {
                Process held=Lock("product");Click(products,"SaveProduct");Wait(delegate{return !Enabled(products,"SaveProduct");},"guardado ocupado",1000);Close(products);Thread.Sleep(120);Check(IsWindow(products)&&!app.HasExited,"cierre Productos durante escritura cancelado");
                Wait(delegate{return Enabled(products,"SaveProduct");},"error controlado de escritura",5000);Check(Read(products,"ProductsStatus").Contains("No se confirmó"),"SQLite ocupado no anuncia edicion exitosa");FinishLock(held);
            }
            Click(products,"SaveProduct");Wait(delegate{return Enabled(products,"SaveProduct")&&Read(products,"ProductsStatus").Contains("Producto guardado");},"guardar precio",5000);Check(true,"precio guardado desde Productos "+(2500+cycle*100));
            Close(products);Wait(delegate{return !IsWindow(products);},"volver Ventas",5000);
            Set(main,"ProductCode","TEST-B");Click(main,"AddProduct");int expected=7260+cycle*100;Wait(delegate{return Read(main,"TicketTotal").Contains(expected.ToString("N0",System.Globalization.CultureInfo.GetCultureInfo("es-CL")));},"precio vigente en ticket",5000);Check(true,"precio vigente y total "+expected);
            if(cycle==1)
            {
                Process held=Lock("sale");Click(main,"Checkout");Wait(delegate{return !Enabled(main,"Checkout");},"venta ocupada",1000);Close(main);Thread.Sleep(120);Check(IsWindow(main)&&!app.HasExited,"cierre Ventas durante transaccion cancelado");
                Wait(delegate{return Enabled(main,"Checkout");},"fallo de escritura controlado",5000);Check(Read(main,"Status").Contains("Sin confirmación"),"fallo SQLite conserva incertidumbre y pendiente");FinishLock(held);
                var info=new ProcessStartInfo(Path.Combine(folder,"..","LabDataTools_r2.exe"),"pending "+profile);info.UseShellExecute=false;info.CreateNoWindow=true;info.RedirectStandardOutput=true;
                using(var reader=Process.Start(info)){pendingId=reader.StandardOutput.ReadToEnd().Trim();reader.WaitForExit();if(reader.ExitCode!=0)throw new Exception("No se recupero UUID pendiente");Log("PENDING_UUID "+pendingId);}
            }
            Click(main,"Checkout");Wait(delegate{return Enabled(main,"SearchProduct")&&!Enabled(main,"Checkout");},"confirmacion completa",7000);Check(Read(main,"Status").Contains("guardada"),"venta confirmada en pantalla tras commit "+cycle);
            if(pendingId!=null)Check(Read(main,"Status").Contains(pendingId),"reintento principal conserva UUID de pendiente");
            CheckReports(main,cycle);
        }
        Close(main);if(!app.WaitForExit(8000))throw new Exception("Principal no cerro");app.WaitForExit();Check(app.ExitCode==0,"proceso principal cierra normalmente");app.Dispose();app=null;
        using(Process check=Tool("check "+profile+" final")){if(!check.WaitForExit(8000)||check.ExitCode!=0)throw new Exception("Conciliacion SQLite fallo");}
        main=Start();var saved=Need(main,"StoredSales").FindAll(TreeScope.Descendants,new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.ListItem));Check(saved.Count==3,"historial principal recupera tres ventas al abrir proceso nuevo");Close(main);if(!app.WaitForExit(8000))throw new Exception("Reapertura no cierra");Check(app.ExitCode==0,"proceso reabierto cierra normalmente");
        using(Process check=Tool("check "+profile+" final")){if(!check.WaitForExit(8000)||check.ExitCode!=0)throw new Exception("Conciliacion posterior fallo");}
        Log("PASS TOTAL "+steps);
    }
    static int Main(string[] args)
    {
        try
        {
            if(args.Length!=3)throw new ArgumentException("mode exe result-folder");mode=args[0];exe=Path.GetFullPath(args[1]);folder=Path.GetFullPath(args[2]);
            if(Directory.Exists(folder))throw new IOException("Destino debe ser nuevo");Directory.CreateDirectory(folder);profile="DiagUi_"+Guid.NewGuid().ToString("N");
            if(Path.GetFileName(exe)!="DondeMonin.Alfa04.exe")throw new ArgumentException("Solo ejecutable propio alfa04");
            Run();return 0;
        }
        catch(Exception e)
        {
            Log("SCENARIO_STOP "+e);
            if(app!=null&&!app.HasExited)
            {
                try {IntPtr window=app.MainWindowHandle;if(window!=IntPtr.Zero)Close(window);}
                catch(Exception cleanup){Log("CLEANUP_CLOSE "+cleanup.GetType().Name);}
                if(!app.WaitForExit(1500)){app.Kill();app.WaitForExit();Log("Solo hijo propio finalizado pid="+app.Id);}
            }
            return 1;
        }
    }
}
