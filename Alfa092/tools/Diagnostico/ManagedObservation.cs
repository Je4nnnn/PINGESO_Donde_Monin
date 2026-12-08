using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Runtime.ExceptionServices;
using System.Threading;
using System.Windows.Forms;

// Observador de procesos propios con datos ficticios. No maneja ni suprime excepciones del producto.
class ManagedObservation
{
    static string output;
    static int uiThread;
    static readonly object gate=new object();
    static readonly HashSet<Control> hooked=new HashSet<Control>();
    [ThreadStatic] static bool writing;
    static int records;
    static long lastIdle;
    static string Context(){return SynchronizationContext.Current==null?"null":SynchronizationContext.Current.GetType().FullName;}
    static void Trace(string text)
    {
        if(writing)return;writing=true;
        try {lock(gate){bool critical=text.StartsWith("FIRST_CHANCE",StringComparison.Ordinal)||text.StartsWith("UNHANDLED",StringComparison.Ordinal)||text.StartsWith("ENTRY",StringComparison.Ordinal);if(critical||records++<20000)File.AppendAllText(output,DateTime.UtcNow.ToString("o")+" pid="+Process.GetCurrentProcess().Id+" tid="+Thread.CurrentThread.ManagedThreadId+" owner="+uiThread+" loop="+Application.MessageLoop+" ctx="+Context()+" "+text+Environment.NewLine);}}
        catch(Exception error){Console.Error.WriteLine("OBSERVER_LOG_FAILURE "+error.GetType().FullName);}
        finally {writing=false;}
    }
    static void Event(Control control,string kind)
    {Trace(kind+" control="+control.Name+" instance="+System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(control)+" type="+control.GetType().Name+" invokeRequired="+control.InvokeRequired+" disposed="+control.IsDisposed+" disposing="+control.Disposing+" handleCreated="+control.IsHandleCreated);}
    static void Hook(Control control)
    {
        if(!hooked.Add(control))return;
        control.EnabledChanged+=delegate{Event(control,"ENABLED");};
        control.Disposed+=delegate{Event(control,"DISPOSED");};
        control.HandleDestroyed+=delegate{Event(control,"HANDLE_DESTROYED");};
        var grid=control as DataGridView;
        if(grid!=null)
        {
            grid.RowsAdded+=delegate {Event(grid,"ROWS_ADDED");};
            grid.RowsRemoved+=delegate {Event(grid,"ROWS_REMOVED");};
            grid.Paint+=delegate {Event(grid,"PAINT");};
        }
        foreach(Control child in control.Controls)Hook(child);
    }
    static void Snapshot(string where)
    {
        if(where!="IDLE"||DateTime.UtcNow.Ticks-lastIdle>TimeSpan.TicksPerMillisecond*200){Trace(where);if(where=="IDLE")lastIdle=DateTime.UtcNow.Ticks;}
        foreach(Form form in Application.OpenForms)Hook(form);
    }
    [STAThread] static int Main(string[] args)
    {
        string target,mode,folder;string[] forwarded;
        if(args.Length==4){mode=args[0];target=Path.GetFullPath(args[1]);folder=Path.GetFullPath(args[2]);forwarded=new[]{args[3]};}
        else if(Environment.GetEnvironmentVariable("DM_UI_OBSERVE_TARGET")!=null)
        {target=Environment.GetEnvironmentVariable("DM_UI_OBSERVE_TARGET");mode=Environment.GetEnvironmentVariable("DM_UI_OBSERVE_MODE");folder=Path.Combine(Environment.GetEnvironmentVariable("DM_UI_OBSERVE_ROOT"),"Child_"+Guid.NewGuid().ToString("N"));forwarded=args;}
        else throw new ArgumentException("mode executable output-folder profile-or-data");
        Environment.SetEnvironmentVariable("DM_UI_OBSERVE_TARGET",target);
        Environment.SetEnvironmentVariable("DM_UI_OBSERVE_MODE",mode);
        Environment.SetEnvironmentVariable("DM_UI_OBSERVE_ROOT",folder);
        uiThread=Thread.CurrentThread.ManagedThreadId;
        Directory.CreateDirectory(folder);output=Path.Combine(folder,"managed_trace.txt");
        if(File.Exists(output))throw new IOException("No sobrescribir traza");
        AppDomain.CurrentDomain.FirstChanceException+=delegate(object sender,FirstChanceExceptionEventArgs e)
        {
            if(writing)return;
            string type=e.Exception.GetType().FullName;
            if(e.Exception is NullReferenceException||e.Exception is ObjectDisposedException||e.Exception is InvalidOperationException)
            {
                try{File.WriteAllText(Path.Combine(folder,"critical_detected.txt"),e.Exception.ToString());}
                catch(Exception failure){Console.Error.WriteLine("CRITICAL_MARKER_FAILURE "+failure.GetType().FullName);}
            }
            if(e.Exception is NullReferenceException||e.Exception is InvalidOperationException||e.Exception is ObjectDisposedException||e.Exception is IOException||type.Contains("StorageException"))
                Trace("FIRST_CHANCE "+e.Exception.ToString());
        };
        AppDomain.CurrentDomain.UnhandledException+=delegate(object sender,UnhandledExceptionEventArgs e){Trace("UNHANDLED terminating="+e.IsTerminating+" "+e.ExceptionObject);};
        Application.EnterThreadModal+=delegate{Snapshot("ENTER_MODAL");};
        Application.LeaveThreadModal+=delegate{Snapshot("LEAVE_MODAL");};
        Application.Idle+=delegate{Snapshot("IDLE");};
        if(mode=="check"||mode=="maincheck")Control.CheckForIllegalCrossThreadCalls=true;
        Trace("ENTRY mode="+mode+" exe="+target);
        Assembly assembly=Assembly.LoadFrom(target);
        try
        {
            object result=assembly.EntryPoint.Invoke(null,new object[]{forwarded});
            Trace("ENTRY_RETURN "+result);return result is int?(int)result:0;
        }
        catch(TargetInvocationException error)
        {
            Trace("ENTRY_ESCAPED "+error.InnerException);
            ExceptionDispatchInfo.Capture(error.InnerException).Throw();throw;
        }
    }
}
