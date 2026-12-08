using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Threading;
using System.Windows.Forms;
using DondeMonin.Alfa01.Domain;
using DondeMonin.Alfa01.Application;
using DondeMonin.Alfa01.Infrastructure;
using DondeMonin.Alfa01.Persistence;
using DondeMonin.Alfa01.UI;
using DondeMonin.Alfa01.Recovery;

class ReliabilityTests
{
    static int count;
    static string root;
    static string Folder(string name){string p=Path.Combine(root,name);Directory.CreateDirectory(p);return p;}
    static Product A(){return new Product("TEST-A","Solo ficticio A",1190);}
    static List<SaleLine> Lines(){return new List<SaleLine>{new SaleLine(A(),2),new SaleLine(new Product("TEST-B","Solo ficticio B",2380),1)};}
    static SaleRequest Request(Guid id){return new SaleRequest(id,new DateTime(2026,11,11,12,0,0,DateTimeKind.Utc),Lines());}
    static void Check(bool ok,string label){if(!ok)throw new Exception("FAIL "+label);Console.WriteLine("PASS "+label);count++;}
    static void Reject(Action action,string label){bool caught=false;try{action();}catch(ArgumentException){caught=true;}catch(InvalidOperationException){caught=true;}catch(NotSupportedException){caught=true;}catch(InvalidDataException){caught=true;}catch(IOException){caught=true;}catch(StorageException){caught=true;}catch(System.Runtime.Serialization.SerializationException){caught=true;}Check(caught,label);}
    static SaleStore Store(string folder){return new SaleStore(Path.Combine(folder,"alfa01.sqlite"),true);}
    static long CountRows(string folder,string table){using(Db db=new Db(Path.Combine(folder,"alfa01.sqlite"),true,false))return db.ScalarLong("SELECT COUNT(*) FROM "+table);}
    static Checkout Service(SaleStore store,string folder){return new Checkout(store,new IntentJournal(folder),new ErrorLog(Path.Combine(folder,"Logs")));}
    sealed class BadLog:IErrorLog {public void Record(string stage,Exception e){throw new IOException("logger ficticio bloqueado");}}
    sealed class DelayedStore:ISaleStore
    {
        readonly ISaleStore inner;
        internal readonly ManualResetEvent Entered=new ManualResetEvent(false);
        internal readonly ManualResetEvent Release=new ManualResetEvent(false);
        internal bool Fail=true;
        internal DelayedStore(ISaleStore inner){this.inner=inner;}
        public SaleReceipt Commit(SaleRequest sale){Entered.Set();if(!Release.WaitOne(5000))throw new IOException("Timeout de fixture");if(Fail)throw new IOException("Fallo ficticio UI");return inner.Commit(sale);}
        public SaleRequest Find(Guid id){return inner.Find(id);}
        public IList<Product> Catalog(){return inner.Catalog();}
        public IList<SaleRequest> Recent(int limit){return inner.Recent(limit);}
    }
    static T FindControl<T>(Control control,string accessible) where T:Control
    {
        T match=control as T;if(match!=null&&(match.AccessibleName==accessible||match.Text.StartsWith(accessible)))return match;
        foreach(Control child in control.Controls){T found=FindControl<T>(child,accessible);if(found!=null)return found;}
        return null;
    }
    static void PumpUntil(Func<bool> condition)
    {
        Stopwatch timer=Stopwatch.StartNew();while(!condition()&&timer.ElapsedMilliseconds<8000){System.Windows.Forms.Application.DoEvents();Thread.Sleep(5);}
        if(!condition())throw new Exception("Timeout en formulario propio");
    }
    static int Child(string mode,string folder)
    {
        SaleStore store=Store(folder);Checkout checkout=Service(store,folder);
        if(mode=="startup")
        {
            using(MainForm form=new MainForm(store,checkout,new SqliteBackup(Path.Combine(folder,"alfa01.sqlite")),folder,new ErrorLog(Path.Combine(folder,"Logs")))){form.CreateControl();}
            return 0;
        }
        if(mode=="resume")
        {
            if(checkout.Pending==null)return 8;
            Guid id=checkout.Pending.Id;SaleReceipt receipt=checkout.Confirm(checkout.Pending.Lines);
            return receipt.Sale.Id==id&&store.Find(id)!=null&&checkout.Pending==null?0:9;
        }
        store.TestSmallCache=true;
        store.TestCheckpoint=delegate(string stage){if(stage==mode)Environment.Exit(51);};
        // Suficientes snapshots para provocar escritura de paginas durante transaccion ficticia.
        List<SaleLine> lines=new List<SaleLine>();
        for(int i=0;i<100;i++)lines.Add(new SaleLine(new Product("TEST-"+i,new string('X',110),1190),1));
        checkout.Confirm(lines);return 10; // Si no se alcanzo el punto de fallo, la prueba falla.
    }
    static int RunChild(string mode,string folder)
    {
        string exe=Process.GetCurrentProcess().MainModule.FileName;
        ProcessStartInfo start=new ProcessStartInfo(exe,"child "+mode+" \""+folder+"\"");
        start.UseShellExecute=false;start.CreateNoWindow=true;start.RedirectStandardOutput=true;start.RedirectStandardError=true;
        using(Process p=Process.Start(start))
        {
            if(!p.WaitForExit(15000)){p.Kill();p.WaitForExit();throw new Exception("Timeout solo de proceso propio de prueba");}
            string output=p.StandardOutput.ReadToEnd()+p.StandardError.ReadToEnd();
            File.WriteAllText(Path.Combine(folder,"child-"+mode+"-"+Guid.NewGuid().ToString("N")+".log"),output);
            return p.ExitCode;
        }
    }
    static void Run()
    {
        Check(IntPtr.Size==4,"ejecucion x86");
        Reject(delegate{new Product("","A",1);},"codigo vacio");
        Reject(delegate{new Product("A","",1);},"nombre vacio");
        Reject(delegate{new Product("A","A",0);},"precio cero");
        Reject(delegate{new Product("A","A",1000000001);},"precio sobre limite");
        Reject(delegate{new SaleLine(null,1);},"producto nulo");
        Reject(delegate{new SaleLine(A(),0);},"cantidad cero");
        Reject(delegate{new SaleLine(A(),-1);},"cantidad negativa");
        Reject(delegate{new SaleLine(A(),1000);},"cantidad sobre limite");
        Reject(delegate{new SaleRequest(Guid.NewGuid(),DateTime.UtcNow,new SaleLine[0]);},"carrito vacio");
        Reject(delegate{new SaleRequest(Guid.Empty,DateTime.UtcNow,Lines());},"UUID vacio");
        Reject(delegate{new SaleRequest(Guid.NewGuid(),DateTime.Now,Lines());},"fecha no UTC");
        List<SaleLine> many=new List<SaleLine>();for(int i=0;i<101;i++)many.Add(new SaleLine(A(),1));
        Reject(delegate{new SaleRequest(Guid.NewGuid(),DateTime.UtcNow,many);},"limite lineas");
        Reject(delegate{new SaleRequest(Guid.NewGuid(),DateTime.UtcNow,new[]{new SaleLine(new Product("A","Max",1000000000L),999),new SaleLine(new Product("B","Max",1000000000L),999)});},"limite monetario agregado");
        SaleRequest request=Request(Guid.NewGuid());
        Check(request.Total==4760,"total exacto entero 4760");
        Check(new SaleLine(A(),999).Total==1188810,"cantidad maxima exacta");
        Reject(delegate{request.Lines.Add(new SaleLine(A(),1));},"snapshot inmutable");
        Check(Request(request.Id).Fingerprint==request.Fingerprint,"fingerprint estable");
        string basic=Folder("basico");SaleStore store=Store(basic);
        Check(store.Catalog().Count==3,"catalogo exclusivamente ficticio");
        using(Db db=new Db(Path.Combine(basic,"alfa01.sqlite"),false,false))
        {db.Durable();Check(db.ScalarLong("PRAGMA synchronous")==3&&db.ScalarText("PRAGMA journal_mode")=="delete"&&db.ScalarLong("PRAGMA foreign_keys")==1,"pragmas durables comprobados");}
        SaleReceipt receipt=store.Commit(request);
        Check(receipt.Sale.Id==request.Id&&!receipt.WasAlreadyStored,"recibo despues de commit");
        Check(CountRows(basic,"sales")==1&&CountRows(basic,"sale_lines")==2,"encabezado y lineas persistidos");
        Check(store.Commit(request).WasAlreadyStored&&CountRows(basic,"sales")==1,"reintento no duplica");
        SaleRequest changed=new SaleRequest(request.Id,request.CreatedUtc,new[]{new SaleLine(A(),3)});
        Reject(delegate{store.Commit(changed);},"misma clave distinto payload rechazado");
        SaleStore reopened=new SaleStore(Path.Combine(basic,"alfa01.sqlite"),false);
        Check(reopened.Find(request.Id).Total==4760&&reopened.Find(request.Id).Lines.Count==2,"reapertura conserva snapshot");
        using(Db db=new Db(Path.Combine(basic,"alfa01.sqlite"),false,false)){db.Exec("UPDATE products SET price=9999 WHERE code=?","TEST-A");}
        Check(reopened.Find(request.Id).Lines[0].Product.Price==1190,"precio historico independiente del catalogo");
        Check(reopened.Recent(20)[0].Id==request.Id,"consulta recuperada desde base");
        string atomic=Folder("rollback");SaleStore failStore=Store(atomic);Checkout failService=Service(failStore,atomic);
        failStore.TestCheckpoint=delegate(string stage){if(stage=="after-header")throw new IOException("fallo ficticio despues de encabezado");};
        Reject(delegate{failService.Confirm(Lines());},"fallo parcial no devuelve confirmacion");
        Check(CountRows(atomic,"sales")==0&&CountRows(atomic,"sale_lines")==0,"rollback no deja venta parcial");
        Guid pendingId=failService.Pending.Id;
        Check(File.Exists(Path.Combine(atomic,"pendiente.json")),"solicitud pendiente durable antes de transaccion");
        failStore.TestCheckpoint=null;
        Checkout recoveredService=Service(Store(atomic),atomic);
        Check(recoveredService.Pending.Id==pendingId,"reinicio conserva UUID");
        Check(recoveredService.Confirm(Lines()).Sale.Id==pendingId&&CountRows(atomic,"sales")==1,"reintento confirma exactamente una");
        Check(recoveredService.Pending==null&&!File.Exists(Path.Combine(atomic,"pendiente.json")),"pendiente archivada despues de commit");
        string lost=Folder("respuesta_perdida");SaleStore lostStore=Store(lost);Checkout lostService=Service(lostStore,lost);
        lostStore.TestCheckpoint=delegate(string stage){if(stage=="after-commit")throw new IOException("respuesta ficticia perdida");};
        Reject(delegate{lostService.Confirm(Lines());},"respuesta perdida no declara exito en pantalla");
        Guid lostId=lostService.Pending.Id;Check(CountRows(lost,"sales")==1,"commit permanece aunque falte respuesta");
        Checkout reconciled=Service(Store(lost),lost);
        Check(reconciled.Confirm(Lines()).WasAlreadyStored&&CountRows(lost,"sales")==1,"reconciliacion recupera sin duplicar");
        Check(new SaleStore(Path.Combine(lost,"alfa01.sqlite"),false).Find(lostId)!=null,"identidad recuperada estable");
        string concurrent=Folder("concurrente");SaleStore parallelStore=Store(concurrent);SaleRequest same=Request(Guid.NewGuid());
        Task<SaleReceipt>[] writers=new Task<SaleReceipt>[8];
        for(int i=0;i<writers.Length;i++)writers[i]=Task.Factory.StartNew(delegate{return parallelStore.Commit(same);});
        Task.WaitAll(writers);
        Check(CountRows(concurrent,"sales")==1&&CountRows(concurrent,"sale_lines")==2,"ocho escritores misma clave no duplican");
        Check(writers.Count(x=>!x.Result.WasAlreadyStored)==1,"solo un escritor registra primera vez");
        string locked=Folder("bloqueo");SaleStore lockStore=Store(locked);Checkout lockService=Service(lockStore,locked);
        Stopwatch timeout=Stopwatch.StartNew();
        using(Db db=new Db(Path.Combine(locked,"alfa01.sqlite"),false,false))
        {db.Exec("BEGIN IMMEDIATE");Reject(delegate{lockService.Confirm(Lines());},"bloqueo no devuelve recibo");db.Exec("ROLLBACK");}
        Check(timeout.ElapsedMilliseconds<6000&&lockService.Pending!=null&&CountRows(locked,"sales")==0,"timeout acotado y solicitud preservada");
        string ro=Folder("solo_lectura");SaleStore roStore=Store(ro);Checkout roService=Service(roStore,ro);string roPath=Path.Combine(ro,"alfa01.sqlite");
        FileAttributes attrs=File.GetAttributes(roPath);File.SetAttributes(roPath,attrs|FileAttributes.ReadOnly);
        try{Reject(delegate{roService.Confirm(Lines());},"base solo lectura no confirma");}finally{File.SetAttributes(roPath,attrs);}
        Check(CountRows(ro,"sales")==0&&roService.Pending!=null,"solo lectura conserva pendiente y no vende");
        string lease=Folder("instancia");
        using(ProfileLease first=new ProfileLease(lease)){Reject(delegate{using(ProfileLease second=new ProfileLease(lease)){}},"segunda instancia del perfil rechazada");}
        string missing=Folder("base_ausente");ProfileData.Open(missing);
        File.Move(Path.Combine(missing,"alfa01.sqlite"),Path.Combine(missing,"alfa01-preservada.sqlite"));
        Reject(delegate{ProfileData.Open(missing);},"base ausente de perfil previo no se regenera");
        Check(!File.Exists(Path.Combine(missing,"alfa01.sqlite")),"ausencia de base preservada sin vaciar historial");
        string badIntent=Folder("pendiente_invalida");Store(badIntent);File.WriteAllText(Path.Combine(badIntent,"pendiente.json"),"NO ES JSON FICTICIO");
        Reject(delegate{Service(Store(badIntent),badIntent);},"solicitud corrupta bloquea recuperacion sin descartarla");
        string logger=Folder("logger");SaleStore loggerStore=Store(logger);
        loggerStore.TestCheckpoint=delegate(string stage){if(stage=="after-header")throw new IOException("fallo ficticio de disco");};
        Checkout badLogger=new Checkout(loggerStore,new IntentJournal(logger),new BadLog());
        Reject(delegate{badLogger.Confirm(Lines());},"logger fallido no oculta fallo de almacenamiento");
        Check(CountRows(logger,"sales")==0,"fallo de logger no deja venta");
        string logFailPath=Path.Combine(logger,"ruta-log-ocupada");File.WriteAllText(logFailPath,"ficticio");ErrorLog log=new ErrorLog(logFailPath);log.Record("prueba",new IOException());
        Check(log.Failed,"fallo de log se informa sin lanzar");
        string full=Folder("disco_lleno_simulado");SaleStore fullStore=Store(full);
        // Limita solo paginas de la base ficticia, sin llenar el disco ni tocar cuotas del SO.
        using(Db db=new Db(Path.Combine(full,"alfa01.sqlite"),false,false))
        {
            long pages=db.ScalarLong("PRAGMA page_count");db.ScalarLong("PRAGMA max_page_count="+pages);
            db.Exec("BEGIN IMMEDIATE");
            bool diskFull=false;
            try{for(int i=0;i<200;i++)db.Exec("INSERT INTO products VALUES(?,?,?)","LARGE-"+i,new string('Z',2000),100L);db.Exec("COMMIT");}
            catch(StorageException e){diskFull=(e.Code&255)==13;try{db.Exec("ROLLBACK");}catch{}}
            Check(diskFull,"SQLITE_FULL real provocado en base limitada");
        }
        fullStore.CheckIntegrity();Check(CountRows(full,"sales")==0,"SQLITE_FULL no inventa ventas y conserva integridad");
        using(Db db=new Db(Path.Combine(full,"alfa01.sqlite"),true,false)){fullStore.TestMaxPages=db.ScalarLong("PRAGMA page_count");}
        List<SaleLine> large=new List<SaleLine>();for(int i=0;i<100;i++)large.Add(new SaleLine(new Product("TEST-LARGE-"+i,new string('Q',120),1190),1));
        Checkout fullService=Service(fullStore,full);bool serviceFull=false;
        try{fullService.Confirm(large);}catch(StorageException e){serviceFull=(e.Code&255)==13;}
        Check(serviceFull&&fullService.Pending!=null&&CountRows(full,"sales")==0&&CountRows(full,"sale_lines")==0,"SQLITE_FULL en confirmacion no devuelve recibo ni deja venta parcial");
        string corrupt=Folder("corrupta");string corruptPath=Path.Combine(corrupt,"alfa01.sqlite");byte[] invalid=System.Text.Encoding.UTF8.GetBytes("NO ES SQLITE - SOLO FIXTURE");File.WriteAllBytes(corruptPath,invalid);
        Reject(delegate{new SaleStore(corruptPath,true);},"base corrupta no se regenera");Check(File.ReadAllBytes(corruptPath).SequenceEqual(invalid),"bytes corruptos preservados");
        string alien=Folder("ajena");string alienPath=Path.Combine(alien,"alfa01.sqlite");using(Db db=new Db(alienPath,false,true)){db.Exec("CREATE TABLE ajena(id INTEGER)");}
        Reject(delegate{new SaleStore(alienPath,true);},"base ajena rechazada sin migracion silenciosa");
        string unknown=Folder("version_desconocida");Store(unknown);using(Db db=new Db(Path.Combine(unknown,"alfa01.sqlite"),false,false)){db.Exec("PRAGMA user_version=99");}
        Reject(delegate{Store(unknown);},"version desconocida rechazada");
        string bfolder=Folder("backup");SaleStore bstore=Store(bfolder);SaleRequest saved=Request(Guid.NewGuid());bstore.Commit(saved);
        string snapshot=new SqliteBackup(Path.Combine(bfolder,"alfa01.sqlite")).Create(Path.Combine(bfolder,"Snapshots"));bstore.Commit(Request(Guid.NewGuid()));
        string restoreFolder=Folder("restauracion_nueva");SaleStore restored=SqliteBackup.RestoreToNew(snapshot,Path.Combine(restoreFolder,"alfa01.sqlite"));
        Check(restored.Find(saved.Id).Fingerprint==saved.Fingerprint&&CountRows(restoreFolder,"sales")==1,"backup consistente y restauracion conserva IDs y snapshots");
        Check(CountRows(bfolder,"sales")==2,"restauracion no reemplaza activo");
        Reject(delegate{SqliteBackup.RestoreToNew(snapshot,Path.Combine(bfolder,"alfa01.sqlite"));},"restore no sobrescribe base existente");
        string damaged=Path.Combine(bfolder,"backup-incompleto.sqlite");File.Copy(snapshot,damaged);
        Reject(delegate{SqliteBackup.RestoreToNew(damaged,Path.Combine(restoreFolder,"otro.sqlite"));},"respaldo sin manifiesto rechazado");
        foreach(string stage in new[]{"after-header","before-commit","after-commit"})
        {
            string crash=Folder("proceso_"+stage);int code=RunChild(stage,crash);
            Check(code==51,"proceso propio termina abruptamente en "+stage);
            SaleStore afterCrash=new SaleStore(Path.Combine(crash,"alfa01.sqlite"),false);IntentJournal journal=new IntentJournal(crash);SaleRequest pending=journal.Load();
            Check(pending!=null,"solicitud recuperable tras "+stage);
            long expected=stage=="after-commit"?1:0;
            Check(CountRows(crash,"sales")==expected&&CountRows(crash,"sale_lines")==expected*100,"atomicidad tras reinicio "+stage);
            Check(RunChild("resume",crash)==0&&CountRows(crash,"sales")==1&&CountRows(crash,"sale_lines")==100,"otro proceso reconcilia sin duplicar "+stage);
            afterCrash.CheckIntegrity();Check(true,"integridad tras recuperacion "+stage);
        }
        string stability=Folder("estabilidad");SaleStore stable=Store(stability);Stopwatch elapsed=Stopwatch.StartNew();List<long> latencies=new List<long>();
        for(int i=0;i<100;i++){Stopwatch sw=Stopwatch.StartNew();stable.Commit(Request(Guid.NewGuid()));latencies.Add(sw.ElapsedMilliseconds);if(i%10==0)stable=new SaleStore(Path.Combine(stability,"alfa01.sqlite"),false);}
        stable.CheckIntegrity();Check(CountRows(stability,"sales")==100&&CountRows(stability,"sale_lines")==200,"100 ventas ficticias y diez reaperturas concilian");
        latencies.Sort();Console.WriteLine("METRICA_PC_ACTUAL_100_COMMIT_MS="+elapsed.ElapsedMilliseconds+" P95_MS="+latencies[94]+" MAX_MS="+latencies[99]);
        string gui=Folder("gui_propia");SaleStore guiStore=Store(gui);Stopwatch formTime=Stopwatch.StartNew();
        using(MainForm form=new MainForm(guiStore,Service(guiStore,gui),new SqliteBackup(Path.Combine(gui,"alfa01.sqlite")),gui,new ErrorLog(Path.Combine(gui,"Logs")))){form.CreateControl();Check(form.Text.Contains("SOLO PRUEBAS")&&form.MinimumSize.Width<=1024,"formulario propio inicializa sin apertura comercial");}
        formTime.Stop();
        string guiFlow=Folder("flujo_gui_propio");SaleStore guiFlowStore=Store(guiFlow);DelayedStore delay=new DelayedStore(guiFlowStore);Checkout uiCheckout=new Checkout(delay,new IntentJournal(guiFlow),new ErrorLog(Path.Combine(guiFlow,"Logs")));
        using(MainForm form=new MainForm(delay,uiCheckout,new SqliteBackup(Path.Combine(guiFlow,"alfa01.sqlite")),guiFlow,new ErrorLog(Path.Combine(guiFlow,"Logs"))))
        {
            form.Opacity=0;form.ShowInTaskbar=false;form.Show();
            Button add=FindControl<Button>(form,"Agregar"),confirm=FindControl<Button>(form,"Confirmar");
            ListBox cart=FindControl<ListBox>(form,"Carrito ficticio");
            add.PerformClick();Check(cart.Items.Count==1,"GUI propia agrega linea ficticia");
            confirm.PerformClick();PumpUntil(delegate{return delay.Entered.WaitOne(0);});
            Check(!confirm.Enabled&&!add.Enabled,"GUI bloquea doble confirmacion y edicion durante guardado");
            bool tick=false;form.BeginInvoke(new Action(delegate{tick=true;}));PumpUntil(delegate{return tick;});Check(tick,"hilo GUI procesa mensajes mientras SQLite espera");
            delay.Release.Set();PumpUntil(delegate{return confirm.Enabled;});
            Check(cart.Items.Count==1&&uiCheckout.Pending!=null&&CountRows(guiFlow,"sales")==0&&!add.Enabled,"GUI no vacia ni declara guardado ante fallo");
            Guid uiId=uiCheckout.Pending.Id;delay.Fail=false;confirm.PerformClick();PumpUntil(delegate{return add.Enabled;});
            Check(cart.Items.Count==0&&uiCheckout.Pending==null&&guiFlowStore.Find(uiId)!=null&&CountRows(guiFlow,"sales")==1,"GUI confirma despues de commit y reintenta mismo UUID");
            form.Close();
        }
        delay.Entered.Dispose();delay.Release.Dispose();
        Console.WriteLine("METRICA_PC_ACTUAL_FORM_INIT_MS="+formTime.ElapsedMilliseconds+" WORKING_SET="+Process.GetCurrentProcess().WorkingSet64);
        Console.WriteLine("NO_ES_BENCHMARK_LENOVO_NI_PRUEBA_VISUAL");
    }
    static void Benchmark()
    {
        Console.WriteLine("BENCHMARK_LOCAL_FICTICIO - no comercial; registrar equipo exacto por separado");
        string folder=Folder("1000_ventas");SaleStore store=Store(folder);List<long> ms=new List<long>();
        for(int i=0;i<1000;i++){Stopwatch sw=Stopwatch.StartNew();store.Commit(Request(Guid.NewGuid()));ms.Add(sw.ElapsedMilliseconds);}
        ms.Sort();store.CheckIntegrity();
        Check(CountRows(folder,"sales")==1000&&CountRows(folder,"sale_lines")==2000,"1000 ventas ficticias conciliadas");
        string startup=Folder("arranques");Store(startup);List<long> starts=new List<long>();
        for(int i=0;i<10;i++){Stopwatch sw=Stopwatch.StartNew();if(RunChild("startup",startup)!=0)throw new Exception("Inicio propio fallo");starts.Add(sw.ElapsedMilliseconds);}
        starts.Sort();
        using(MainForm form=new MainForm(store,Service(store,folder),new SqliteBackup(Path.Combine(folder,"alfa01.sqlite")),folder,new ErrorLog(Path.Combine(folder,"Logs")))){form.CreateControl();Console.WriteLine("WORKING_SET_WITH_HIDDEN_FORM="+Process.GetCurrentProcess().WorkingSet64);}
        Console.WriteLine("COMMIT_P95_MS="+ms[949]+" COMMIT_MAX_MS="+ms[999]+" STARTUP_P95_MS="+starts[9]);
        Console.WriteLine("Arranques sucesivos hasta inicializacion invisible; no prueba visual, teclado, frio real o electricidad.");
    }
    [STAThread] static int Main(string[] args)
    {
        try
        {
            if(args.Length==3&&args[0]=="child")return Child(args[1],ProjectPaths.Inside(args[2]));
            bool benchmark=args.Length==2&&args[0]=="benchmark";
            if(args.Length!=1&&!benchmark)throw new ArgumentException("Directorio de pruebas requerido");
            root=ProjectPaths.Inside(benchmark?args[1]:args[0]);Directory.CreateDirectory(root);
            if(Directory.GetDirectories(root).Length!=0||Directory.GetFiles(root).Length!=0)throw new IOException("Pruebas requieren directorio nuevo");
            if(benchmark){Benchmark();return 0;}
            Run();Console.WriteLine("PASS TOTAL "+count);return 0;
        }
        catch(Exception e){Console.Error.WriteLine(e);return 1;}
    }
}
