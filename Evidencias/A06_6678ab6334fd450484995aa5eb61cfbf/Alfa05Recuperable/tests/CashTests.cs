using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using DondeMonin.Alfa01.Application;
using DondeMonin.Alfa01.Domain;
using DondeMonin.Alfa01.Infrastructure;
using DondeMonin.Alfa01.Persistence;
using DondeMonin.Alfa01.Recovery;
using DondeMonin.Alfa04.Reports;
using DondeMonin.Alfa05.Cash;

class CashTests
{
    static int count;
    static void Check(bool value,string text){if(!value)throw new Exception("FAIL "+text);Console.WriteLine("PASS "+text);count++;}
    static void Reject(Action action,string text){bool failed=false;try{action();}catch(Exception){failed=true;}Check(failed,text);}
    static long Count(string db,string table){using(var connection=new Db(db,true,false))return connection.ScalarLong("SELECT COUNT(*) FROM "+table);}
    static SaleLine[] Lines(long value){return new[]{new SaleLine(new Product("TEST-A","Producto ficticio A",value),1)};}
    static SaleRequest Sale(long value,CashPlan plan){return new SaleRequest(Guid.NewGuid(),DateTime.UtcNow,Lines(value),plan);}
    static CashCommand Open(CashService cash,long fund){var id=Guid.NewGuid();var cmd=new CashCommand(id,"OPEN",id,"LAB-01","Operador ficticio",fund,"");cash.Execute(cmd);return cmd;}
    static void DropCash(string db){using(var c=new Db(db,false,false))foreach(string table in new[]{"cash_commands","cash_payments","cash_movements","cash_closures","cash_active","cash_shifts","cash_migrations"})c.Exec("DROP TABLE "+table);}
    static int Child(string[] args)
    {
        string profile=args[1],db=Path.Combine(profile,"alfa01.sqlite");var store=new SaleStore(db,false);var log=new ErrorLog(Path.Combine(profile,"Logs"));var checkout=new Checkout(store,new IntentJournal(profile),log);
        if(args[0]=="--recover"){
            var pending=checkout.Pending;if(pending==null||pending.Payment==null||pending.Payment.Received!=2000)throw new Exception("Solicitud de pago no recuperada");
            var receipt=checkout.Confirm(new SaleLine[0]);store.CheckIntegrity();
            if(checkout.Pending!=null||receipt.Sale.Id!=pending.Id||Count(db,"sales")!=1||Count(db,"cash_payments")!=1)throw new Exception("Recuperacion duplico o perdio pago");return 0;
        }
        var cash=new CashService(db);var shift=cash.Current();
        store.TestCheckpoint=delegate(string stage){if(stage==args[2]){File.WriteAllText(Path.Combine(profile,"ready.txt"),stage);Thread.Sleep(Timeout.Infinite);}};
        checkout.Confirm(Lines(1190),new CashPlan(shift.Id,1190,0,0,2000));return 5;
    }
    static void Crash(string root,string stage)
    {
        string profile=Path.Combine(root,"Crash_"+stage);Directory.CreateDirectory(profile);string db=Path.Combine(profile,"alfa01.sqlite");new SaleStore(db,true);Open(new CashService(db),5000);
        string exe=Process.GetCurrentProcess().MainModule.FileName;
        using(var child=Process.Start(new ProcessStartInfo(exe,"--crash \""+profile+"\" "+stage){UseShellExecute=false,CreateNoWindow=true})){
            var watch=Stopwatch.StartNew();while(!File.Exists(Path.Combine(profile,"ready.txt"))&&!child.HasExited&&watch.ElapsedMilliseconds<10000)Thread.Sleep(10);
            if(!File.Exists(Path.Combine(profile,"ready.txt"))){if(!child.HasExited)child.Kill();throw new Exception("Hijo no llego a checkpoint");}child.Kill();child.WaitForExit();
        }
        Check(new IntentJournal(profile).Load().Payment.Received==2000,"journal durable de pago tras interrupcion "+stage);
        using(var child=Process.Start(new ProcessStartInfo(exe,"--recover \""+profile+"\""){UseShellExecute=false,CreateNoWindow=true})){if(!child.WaitForExit(15000)){child.Kill();throw new Exception("Timeout recuperacion");}Check(child.ExitCode==0,"nuevo proceso recupera venta y pago atomicos "+stage);}
    }
    [STAThread] static int Main(string[] args)
    {
        try{
            if(args[0].StartsWith("--"))return Child(args);
            string root=args[0];if(Directory.Exists(root))throw new Exception("Directorio debe ser nuevo");Directory.CreateDirectory(root);
            string profile=Path.Combine(root,"Perfil");Directory.CreateDirectory(profile);string db=Path.Combine(profile,"alfa01.sqlite");var store=new SaleStore(db,true);TaxSnapshot.SeedFictional(db);
            var legacy=Sale(1190,null);store.Commit(legacy);DropCash(db);store=new SaleStore(db,false);
            Check(store.Find(legacy.Id).Fingerprint==legacy.Fingerprint&&store.Find(legacy.Id).Payment==null&&Count(db,"cash_payments")==0,"migracion preserva venta historica sin inventar pagos");
            var cash=new CashService(db);Check(cash.Current()==null&&cash.History().Count==0,"nuevo perfil sin turno implicito");
            var opened=Open(cash,5000);cash.Execute(opened);Check(cash.History().Count==1&&cash.Current().Opening==5000,"apertura UUID e idempotencia");
            Reject(delegate{Open(cash,20);},"rechaza dos turnos activos en un perfil");
            Reject(delegate{cash.Execute(new CashCommand(Guid.Parse(opened.Id),"OPEN",Guid.Parse(opened.Id),"OTRO","Otro ficticio",5000,""));},"UUID apertura con contenido diferente rechazado");
            Reject(delegate{new CashPlan(opened.ShiftId,1190,0,0,1000);},"efectivo recibido insuficiente rechazado");
            Reject(delegate{new SaleRequest(Guid.NewGuid(),DateTime.UtcNow,Lines(1190),new CashPlan(opened.ShiftId,1000,0,0,1000));},"suma de pagos diferente al total rechazada");
            Reject(delegate{new CashPlan(opened.ShiftId,-1,0,0,0);},"pagos negativos rechazados");
            var intentFolder=Path.Combine(root,"IntentoCorrupto");var protectedJournal=new IntentJournal(intentFolder);protectedJournal.Save(Sale(1190,new CashPlan(opened.ShiftId,1190,0,0,2000)));
            string intentText=File.ReadAllText(protectedJournal.PendingPath);string altered=intentText.Replace("\"Received\":2000","\"Received\":3000");Check(altered!=intentText,"fixture de alteracion de pago preparada");File.WriteAllText(protectedJournal.PendingPath,altered);
            Reject(delegate{protectedJournal.Load();},"hash vincula pago y venta ante alteracion valida de recibido");
            var paid=Sale(1190,new CashPlan(opened.ShiftId,1190,0,0,2000));store.CommitLive(paid);Check(store.Find(paid.Id).Payment.Change==810,"efectivo cambio y datos recuperados");
            Check(store.CommitLive(paid).WasAlreadyStored&&Count(db,"cash_payments")==1,"reintento no duplica venta ni pago");
            Reject(delegate{store.CommitLive(new SaleRequest(paid.Id,paid.CreatedUtc,paid.Lines,new CashPlan(opened.ShiftId,1190,0,0,3000)));},"mismo UUID no cambia recibido ni cambio");
            store.CommitLive(Sale(3570,new CashPlan(opened.ShiftId,1000,2000,570,1500)));
            store.CommitLive(Sale(1190,new CashPlan(opened.ShiftId,0,1190,0,0)));store.CommitLive(Sale(2380,new CashPlan(opened.ShiftId,0,0,2380,0)));
            var summary=cash.Current();Check(summary.Gross==8330&&summary.Sales==4&&summary.Cash==2190&&summary.Card==3190&&summary.Transfer==2950,"corte medios mixtos concilia operaciones confirmadas");
            var entry=new CashCommand(Guid.NewGuid(),"IN",Guid.Parse(opened.ShiftId),"","",700,"Entrada ficticia justificada");cash.Execute(entry);cash.Execute(entry);
            cash.Execute(new CashCommand(Guid.NewGuid(),"OUT",Guid.Parse(opened.ShiftId),"","",200,"Salida ficticia justificada"));
            Check(cash.Current().Entries==700&&cash.Current().Exits==200&&cash.Current().Expected==7690,"fondo entradas salidas y efectivo esperado");
            var close=new CashCommand(Guid.NewGuid(),"CLOSE",Guid.Parse(opened.ShiftId),"","",7600,"");cash.Execute(close);cash.Execute(close);
            Check(cash.Current()==null&&cash.Get(opened.ShiftId).Difference==-90&&cash.Get(opened.ShiftId).Closed,"cierre contado diferencia e idempotencia");
            Reject(delegate{cash.Execute(new CashCommand(Guid.NewGuid(),"CLOSE",Guid.Parse(opened.ShiftId),"","",7600,""));},"turno cerrado no puede cerrarse con otro UUID");
            Reject(delegate{cash.Execute(new CashCommand(Guid.NewGuid(),"IN",Guid.Parse(opened.ShiftId),"","",1,"Tardia"));},"turno cerrado no admite movimientos");
            Reject(delegate{store.CommitLive(Sale(1190,new CashPlan(opened.ShiftId,1190,0,0,1190)));},"venta contra turno cerrado se revierte completa");
            Check(Count(db,"sales")==5&&Count(db,"sale_lines")==5&&Count(db,"cash_payments")==4,"fallo de pago no deja cabecera linea ni impuesto parcial");
            using(var connection=new Db(db,false,false)){
                Reject(delegate{connection.Exec("UPDATE cash_closures SET counted=1");},"corte inmutable protegido por trigger");
                Reject(delegate{connection.Exec("DELETE FROM cash_payments");},"pagos no borrables por SQL accidental");
            }
            string backup=new SqliteBackup(db).Create(Path.Combine(root,"Backups"));string restored=Path.Combine(root,"restaurada.sqlite");SqliteBackup.RestoreToNew(backup,restored).CheckIntegrity();
            Check(new CashService(restored).Get(opened.ShiftId).Difference==-90,"backup restore nativo incluye pagos y corte");
            var report=new SalesReports(db).Query(SalesReports.Today,SalesReports.Today);Check(report.Gross==9520&&cash.Get(opened.ShiftId).Gross==8330,"Reportes incluye legado mientras corte solo suma pagos vinculados");
            SalesReports.Export(report,Path.Combine(root,"pagos_ventas.csv"));Check(File.ReadAllText(Path.Combine(root,"pagos_ventas.csv")).Contains(paid.Id.ToString("D")),"CSV historico conserva venta con pagos");
            var second=Open(cash,0);var journal=new IntentJournal(profile);var checkout=new Checkout(store,journal,new ErrorLog(Path.Combine(profile,"Logs")));
            store.TestCheckpoint=delegate(string stage){if(stage=="before-commit")throw new IOException("Fallo ficticio");};
            Reject(delegate{checkout.Confirm(Lines(1190),new CashPlan(second.ShiftId,1190,0,0,2000));},"fallo previo commit conserva pendiente y revierte pago");
            Check(Count(db,"sales")==5&&journal.Load().Payment.Received==2000,"pendiente contiene recibido y ningun pago parcial");
            Reject(delegate{cash.Execute(new CashCommand(Guid.NewGuid(),"CLOSE",Guid.Parse(second.ShiftId),"","",0,""));},"cierre bloqueado ante venta con pago pendiente");
            store.TestCheckpoint=null;checkout=new Checkout(store,journal,new ErrorLog(Path.Combine(profile,"Logs")));var receipt=checkout.Confirm(new SaleLine[0]);
            Check(receipt.Sale.Payment.Change==810&&Count(db,"sales")==6&&Count(db,"cash_payments")==5,"reapertura y reintento recuperan pago original");
            var commands=new CashJournal(profile);var movement=new CashCommand(Guid.NewGuid(),"IN",Guid.Parse(second.ShiftId),"","",15,"Prueba respuesta perdida");commands.Save(movement);
            var damagedCommand=new CashJournal(Path.Combine(root,"ComandoCorrupto"));damagedCommand.Save(movement);string commandText=File.ReadAllText(damagedCommand.PendingPath);File.WriteAllText(damagedCommand.PendingPath,commandText.Replace("\"Amount\":15","\"Amount\":16"));Reject(delegate{damagedCommand.Load();},"comando de caja alterado no se reejecuta");
            cash.TestCheckpoint=delegate(string stage){if(stage=="after-commit")throw new IOException("Respuesta perdida");};Reject(delegate{cash.Execute(movement);},"respuesta perdida despues de commit caja");
            cash.TestCheckpoint=null;var recovered=new CashJournal(profile).Load();cash.Execute(recovered);commands.Archive(recovered);
            Check(cash.Current().Entries==15&&commands.Load()==null,"reintento durable de caja no duplica entrada");
            var rollback=new CashCommand(Guid.NewGuid(),"OUT",Guid.Parse(second.ShiftId),"","",5,"Rollback");cash.TestCheckpoint=delegate(string stage){if(stage=="before-commit")throw new IOException("Fallo ficticio");};
            Reject(delegate{cash.Execute(rollback);},"fallo de caja antes de commit no deja movimiento");cash.TestCheckpoint=null;Check(cash.Current().Exits==0,"rollback completo de movimiento");
            using(var locked=new Db(db,false,false)){locked.Exec("BEGIN EXCLUSIVE");Reject(delegate{cash.Current();},"consulta BUSY informa error sin mutacion");Reject(delegate{cash.Execute(rollback);},"escritura BUSY no confirma movimiento");locked.Exec("ROLLBACK");}
            cash.Execute(rollback);Check(cash.Current().Exits==5,"caja recupera tras liberar SQLite");
            var tasks=new List<Task>();for(int t=0;t<2;t++)tasks.Add(Task.Run(delegate{for(int i=0;i<10;i++)new SaleStore(db,false).CommitLive(Sale(1190,new CashPlan(second.ShiftId,1190,0,0,1190)));}));Task.WaitAll(tasks.ToArray());
            Check(cash.Current().Sales==21&&cash.Current().Cash==24990,"ventas concurrentes ficticias conservan suma y pago unico");
            var finalClose=new CashCommand(Guid.NewGuid(),"CLOSE",Guid.Parse(second.ShiftId),"","",25000,"");cash.TestCheckpoint=delegate(string stage){if(stage=="before-commit")throw new IOException("Cierre ficticio interrumpido");};
            Reject(delegate{cash.Execute(finalClose);},"cierre fallido previo commit conserva turno abierto");cash.TestCheckpoint=null;Check(cash.Current()!=null&&!cash.Get(second.ShiftId).Closed,"rollback de cierre no deja corte parcial");
            cash.TestCheckpoint=delegate(string stage){if(stage=="after-commit")throw new IOException("Respuesta cierre perdida");};Reject(delegate{cash.Execute(finalClose);},"cierre commit con respuesta perdida");cash.TestCheckpoint=null;cash.Execute(finalClose);
            Check(cash.Current()==null&&cash.Get(second.ShiftId).Difference==0,"reintento de cierre incierto devuelve resultado sin duplicar");
            store.CheckIntegrity();Check(true,"integrity_check foreign keys y conciliacion de cortes");
            string raceDb=Path.Combine(root,"cierre_concurrente.sqlite");var raceStore=new SaleStore(raceDb,true);var raceCash=new CashService(raceDb);var raceShift=Open(raceCash,0);var racingSale=Sale(1190,new CashPlan(raceShift.ShiftId,1190,0,0,1190));
            using(var start=new ManualResetEventSlim(false)){
                var selling=Task.Run(delegate{start.Wait();try{raceStore.CommitLive(racingSale);}catch(StorageException){}catch(InvalidOperationException){}});
                var closing=Task.Run(delegate{start.Wait();raceCash.Execute(new CashCommand(Guid.NewGuid(),"CLOSE",Guid.Parse(raceShift.ShiftId),"","",0,""));});start.Set();Task.WaitAll(selling,closing);
            }
            var raceCut=raceCash.Get(raceShift.ShiftId);Check(raceCut.Closed&&raceCut.Sales==Count(raceDb,"sales")&&Count(raceDb,"sales")==Count(raceDb,"cash_payments")&&raceCut.Gross==raceCut.Sales*1190,"cierre y venta simultaneos serializan sin ticket ni corte parcial");raceStore.CheckIntegrity();
            string conflict=Path.Combine(root,"conflicto.sqlite");File.Copy(restored,conflict);DropCash(conflict);using(var connection=new Db(conflict,false,false))connection.Exec("CREATE TABLE cash_movements(conflicto TEXT)");
            Reject(delegate{new SaleStore(conflict,false);},"migracion fallida no se oculta");using(var connection=new Db(conflict,false,false)){Check(connection.ScalarLong("SELECT COUNT(*) FROM sqlite_master WHERE name='cash_migrations'")==0&&connection.ScalarLong("SELECT COUNT(*) FROM sales")==5,"DDL caja fallido revierte y preserva ventas");connection.Exec("DROP TABLE cash_movements");}
            new SaleStore(conflict,false).CheckIntegrity();Check(Count(conflict,"cash_payments")==0,"reintento migracion nunca fabrica pagos historicos");
            Crash(root,"before-commit");Crash(root,"after-commit");Console.WriteLine("PASS TOTAL "+count);return 0;
        }catch(Exception error){Console.Error.WriteLine(error);return 1;}
    }
}
