using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;

// Solo lanza y cierra procesos nuevos de nuestro ejecutable, nunca busca aplicaciones ajenas.
class ExecutableSmoke
{
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr window, out uint processId);
    [DllImport("user32.dll")] static extern bool PostMessage(IntPtr window, uint message, IntPtr wParam, IntPtr lParam);
    static int Main(string[] args)
    {
        try
        {
            if(args.Length < 1 || args.Length > 2) throw new ArgumentException("Ejecutable de entrega requerido");
            string exe = Path.GetFullPath(args[0]);
            if(Path.GetFileName(exe) != "DondeMonin.Alfa091.exe" || !File.Exists(exe)) throw new ArgumentException("Solo ejecutable alfa04 propio");
            string profile = args.Length==2&&args[1]=="Ficticio"?"Ficticio":"Smoke_" + Guid.NewGuid().ToString("N");
            Console.WriteLine("PERFIL_FICTICIO_NUEVO=" + profile);
            for(int i=1;i<=3;i++)
            {
                var info = new ProcessStartInfo(exe, profile); info.UseShellExecute = false; info.CreateNoWindow = true;
                using(Process process = Process.Start(info))
                {
                    var timer = Stopwatch.StartNew(); bool sawWindow = false;
                    while(!process.HasExited && timer.ElapsedMilliseconds < 20000)
                    {
                        process.Refresh(); IntPtr window = process.MainWindowHandle;
                        if(window != IntPtr.Zero)
                        {
                            uint owner; GetWindowThreadProcessId(window, out owner);
                            if(owner != (uint)process.Id || !String.Equals(process.MainModule.FileName, exe, StringComparison.OrdinalIgnoreCase)) throw new InvalidOperationException("Identidad de hijo no coincide");
                            sawWindow = true;
                            // Sin borrador: WM_CLOSE pide cierre normal; si inicia una lectura ocupada la UI lo pospone.
                            if(timer.ElapsedMilliseconds >= 1200) PostMessage(window, 0x0010, IntPtr.Zero, IntPtr.Zero);
                        }
                        Thread.Sleep(50);
                    }
                    if(!process.HasExited) { process.Kill(); process.WaitForExit(); throw new Exception("Timeout: solo se termino el hijo propio de smoke"); }
                    if(!sawWindow || process.ExitCode != 0) throw new Exception("Apertura/cierre fallido: " + process.ExitCode);
                    Console.WriteLine("PASS ejecutable de entrega apertura/cierre normal " + i + " exit=0");
                }
            }
            Console.WriteLine("PASS TOTAL 3"); return 0;
        }
        catch(Exception error) { Console.Error.WriteLine(error); return 1; }
    }
}
