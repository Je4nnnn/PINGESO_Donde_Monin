using System;
using System.Windows.Forms;
// Diagnostico aislado, sin base ni servicios; reproduce una referencia accesible obsoleta.
class AccessibilityLifecycleProbe
{
    [STAThread] static int Main()
    {
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
        Control.CheckForIllegalCrossThreadCalls=true;
        Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
        int code=1;var form=new Form{Opacity=0,ShowInTaskbar=false};var grid=new DataGridView{AllowUserToAddRows=false,RowHeadersVisible=false};
        grid.Columns.Add("Code","Codigo");grid.Columns.Add("Amount","Importe");form.Controls.Add(grid);
        form.Shown+=delegate
        {
            try
            {
                grid.Rows.Add("FICTICIO",1190);var row=grid.Rows[0];AccessibleObject accessible=row.AccessibilityObject;
                Console.WriteLine("ATTACHED_CHILDREN="+accessible.GetChildCount());
                grid.Rows.Clear();Console.WriteLine("DETACHED_ROW="+(row.DataGridView==null));
                try{Console.WriteLine("DETACHED_CHILDREN="+accessible.GetChildCount());Console.WriteLine("NO_REPRODUCIDO");}
                catch(NullReferenceException error){Console.WriteLine("REPRODUCIDO_GETCHILDCOUNT_REFERENCIA_ACCESIBLE_DESACOPLADA");Console.WriteLine(error);code=0;}
                grid.Rows.Add("FICTICIO-NUEVO",2380);Console.WriteLine("NEW_ATTACHED_CHILDREN="+grid.Rows[0].AccessibilityObject.GetChildCount());
                Console.WriteLine("UI_LOOP="+Application.MessageLoop+" CROSS_THREAD="+grid.InvokeRequired);
            }
            catch(Exception error){Console.Error.WriteLine(error);code=1;}
            finally{form.Close();}
        };
        Application.Run(form);return code;
    }
}
