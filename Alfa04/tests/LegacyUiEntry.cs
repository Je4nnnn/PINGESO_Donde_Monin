using System;
using System.Reflection;
using System.Windows.Forms;
class LegacyUiEntry
{
    [STAThread] static int Main(string[] args)
    {
        // No editar la suite anterior; propagar excepciones de UI al harness en vez de un dialogo modal invisible.
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
        Control.CheckForIllegalCrossThreadCalls=true;
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        int result=1;
        EventHandler run=null;
        run=delegate {
            Application.Idle-=run;
            try { result=(int)typeof(SalesUiTests).GetMethod("Main",BindingFlags.Static|BindingFlags.NonPublic).Invoke(null,new object[]{args}); }
            catch(Exception error){Console.Error.WriteLine(error);result=1;}
            finally {Application.ExitThread();}
        };
        Application.Idle+=run;
        Application.Run(new ApplicationContext());
        return result;
    }
}
