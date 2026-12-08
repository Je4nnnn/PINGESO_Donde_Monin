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
using DondeMonin.Alfa03.Catalog;
using DondeMonin.Alfa05.Cash;
using DondeMonin.Alfa06.Inventory;

class StockTests
{
    static int count;
    static void Check(bool ok,string text){if(!ok)throw new Exception("FAIL "+text);count++;Console.WriteLine("PASS "+text);}
    static void Reject(Action action,string text){bool fail=false;try{action();}catch(Exception){fail=true;}Check(fail,text);}
    static StockCommand Command(string local,string code,string kind,long delta,bool tracked=true,string policy="REJECT",long min=2){return new StockCommand(Guid.NewGuid(),local,"LAB-01",code,kind,delta,min,tracked,policy,"Motivo ficticio "+kind);}
    static StockLocal Bind(StockService service){var id=Guid.NewGuid().ToString("D");service.Execute(Command(id,"","BIND",0));return service.Local();}
    static SaleLine[] Lines(int quantity=1){return new[]{new SaleLine(new Product("TEST-A","Producto ficticio A",1190),quantity)};}
    static long Q(StockService service){return service.List("TEST-A",false,false)[0].Quantity;}
    static long Count(string db,string table){using(var c=new Db(db,true,false))return c.ScalarLong("SELECT COUNT(*) FROM "+table);}
    static void Drop(string db){using(var c=new Db(db,false,false))foreach(string table in new[]{"stock_movements","stock_commands","stock_cancelled","stock_sales","stock_accounts","stock_local","stock_migrations"})c.Exec("DROP TABLE "+table);}
    static void Crash(string root,string stage)
    {
        string profile=Path.Combine(root,stage);Directory.CreateDirectory(profile);string db=Path.Combine(profile,"alfa01.sqlite");new SaleStore(db,true);var stock=new StockService(db);var local=Bind(stock);stock.Execute(Command(local.Id,"TEST-A","INIT",10));
        string exe=Process.GetCurrentProcess().MainModule.FileName;using(var p=Process.Start(new ProcessStartInfo(exe,"--crash \""+profile+"\" "+stage){UseShellExecute=false,CreateNoWindow=true})){
            var timer=Stopwatch.StartNew();while(!File.Exists(Path.Combine(profile,"ready"))&&!p.HasExited&&timer.ElapsedMilliseconds<15000)Thread.Sleep(10);if(!File.Exists(Path.Combine(profile,"ready"))){if(!p.HasExited)p.Kill();throw new Exception("Checkpoint no alcanzado");}p.Kill();p.WaitForExit();
        }
        using(var p=Process.Start(new ProcessStartInfo(exe,"--recover \""+profile+"\""){UseShellExecute=false,CreateNoWindow=true})){if(!p.WaitForExit(15000)){p.Kill();throw new Exception("Timeout");}Check(p.ExitCode==0,"proceso nuevo reconcilia stock y venta "+stage);}
    }
    static int Child(string[] args)
    {
        string profile=args[1],db=Path.Combine(profile,"alfa01.sqlite");var store=new SaleStore(db,false);var stock=new StockService(db);var checkout=new Checkout(store,new IntentJournal(profile),new ErrorLog(Path.Combine(profile,"Logs")));
        if(args[0]=="--recover"){if(checkout.Pending==null||checkout.Pending.StockLocal!=stock.Local().Id)throw new Exception("Local de pendiente perdido");checkout.Confirm(new SaleLine[0]);if(Q(stock)!=9||Count(db,"sales")!=1||stock.History("").Count!=2)throw new Exception("Duplicacion o perdida de stock");store.CheckIntegrity();return 0;}
        store.TestCheckpoint=delegate(string stage){if(stage==args[2]){File.WriteAllText(Path.Combine(profile,"ready"),stage);Thread.Sleep(Timeout.Infinite);}};checkout.Confirm(Lines(),null,stock.Local().Id);return 5;
    }
    static int Main(string[] args)
    {
        try{
            if(args[0].StartsWith("--"))return Child(args);string root=args[0];if(Directory.Exists(root))return 2;Directory.CreateDirectory(root);string profile=Path.Combine(root,"Perfil");Directory.CreateDirectory(profile);string db=Path.Combine(profile,"alfa01.sqlite");var store=new SaleStore(db,true);var service=new StockService(db);
            var old=new SaleRequest(Guid.NewGuid(),DateTime.UtcNow,Lines());store.Commit(old);Drop(db);store=new SaleStore(db,false);
            Check(service.Local()==null&&service.History("").Count==0&&!service.List("TEST-A",false,false)[0].Initialized,"migracion no inicializa stock ni descuenta ventas historicas");Check(store.Find(old.Id).StockLocal==null&&store.Find(old.Id).Id==old.Id,"UUID historico y local desconocido preservados");
            var local=Bind(service);Reject(delegate{Bind(service);},"no mezcla un segundo local en el mismo perfil");
            var init=Command(local.Id,"TEST-A","INIT",10);service.Execute(init);service.Execute(init);Check(Q(service)==10&&service.History("TEST-A").Count==1,"inicializacion explicita idempotente");
            Reject(delegate{service.Execute(Command(local.Id,"TEST-A","INIT",50));},"segunda carga inicial rechazada sin reescribir saldo");
            Reject(delegate{new StockCommand(Guid.NewGuid(),local.Id,"","TEST-A","ADJUST",1,0,true,"REJECT","");},"motivo de ajuste obligatorio");
            service.Execute(Command(local.Id,"TEST-A","IN",5));service.Execute(Command(local.Id,"TEST-A","OUT",-3));service.Execute(Command(local.Id,"TEST-A","ADJUST",-2));Check(Q(service)==10,"entradas salidas y ajuste concilian kardex");
            var shift=Guid.NewGuid();var cash=new CashService(db);cash.Execute(new CashCommand(shift,"OPEN",shift,"LAB-01","Ficticio",0,""));
            var sale=new SaleRequest(Guid.NewGuid(),DateTime.UtcNow,Lines(2),new CashPlan(shift.ToString("D"),2380,0,0,3000),local.Id);store.CommitLive(sale);store.CommitLive(sale);
            Check(Q(service)==8&&Count(db,"cash_payments")==1&&service.History("TEST-A").Count==5,"venta pago e inventario atomicos sin duplicar al reintentar");
            Check(store.Find(sale.Id).StockLocal==local.Id,"lectura conserva origen de venta");Reject(delegate{store.CommitLive(new SaleRequest(sale.Id,sale.CreatedUtc,sale.Lines,sale.Payment,null));},"UUID existente no pierde origen por reintento legado");
            var impossible=new SaleRequest(Guid.NewGuid(),DateTime.UtcNow,Lines(20),new CashPlan(shift.ToString("D"),23800,0,0,23800),local.Id);Reject(delegate{store.CommitLive(impossible);},"insuficiencia revierte venta y pagos");Check(Count(db,"sales")==2&&Count(db,"sale_lines")==2&&Count(db,"cash_payments")==1&&Q(service)==8,"rollback de stock no deja transaccion comercial parcial");
            var rejected=Command(local.Id,"TEST-A","OUT",-99);var journal=new StockJournal(profile);journal.Save(rejected);Reject(delegate{service.Execute(rejected);},"salida manual insuficiente conserva pendiente");service.Cancel(rejected);service.Cancel(rejected);journal.Archive(rejected);Reject(delegate{service.Execute(rejected);},"cancelacion auditada impide reaplicar comando sin efecto");Reject(delegate{service.Cancel(init);},"no cancela inicializacion ya confirmada");
            service.Execute(Command(local.Id,"TEST-A","SET",0,true,"ALLOW_NEGATIVE"));store.CommitLive(new SaleRequest(Guid.NewGuid(),DateTime.UtcNow,Lines(10),null,local.Id));Check(Q(service)==-2&&service.List("TEST-A",true,false).Count==1&&service.List("",false,true).Count==1,"politica negativa explicita y alertas sin stock");
            service.Execute(Command(local.Id,"TEST-A","SET",0,false,"REJECT"));store.CommitLive(new SaleRequest(Guid.NewGuid(),DateTime.UtcNow,Lines(),null,local.Id));Check(Q(service)==-2,"producto sin seguimiento no descuenta");
            service.Execute(Command(local.Id,"TEST-A","IN",1));Check(Q(service)==-1,"entrada puede reponer saldo negativo bajo politica REJECT");service.Execute(Command(local.Id,"TEST-A","IN",101));service.Execute(Command(local.Id,"TEST-A","SET",0,true,"REJECT"));
            var checkout=new Checkout(store,new IntentJournal(profile),new ErrorLog(Path.Combine(profile,"Logs")));store.TestCheckpoint=delegate(string stage){if(stage=="before-commit")throw new IOException("Fallo ficticio");};Reject(delegate{checkout.Confirm(Lines(),null,local.Id);},"fallo de escritura conserva pendiente con local");Check(Q(service)==100&&new IntentJournal(profile).Load().StockLocal==local.Id,"pendiente durable y rollback de saldo");
            Reject(delegate{service.Execute(Command(local.Id,"TEST-A","SET",0,false));},"reglas no cambian durante venta pendiente");service.Execute(Command(local.Id,"TEST-A","IN",2));store.TestCheckpoint=null;checkout=new Checkout(store,new IntentJournal(profile),new ErrorLog(Path.Combine(profile,"Logs")));checkout.Confirm(new SaleLine[0]);Check(Q(service)==101,"reintento con reposicion conserva origen y descuenta una vez");
            var moves=service.History("TEST-A");string historic=moves[0].Name;var catalog=new ProductCatalog(db);var p=catalog.Find("TEST-A");p.Values.Description="Nombre ficticio nuevo";p.Values.Price=9000;catalog.Save(p.Values,p.Id,p.Revision);Check(service.History("TEST-A")[0].Name==historic&&service.List("nuevo",false,false).Count==1,"historico inmutable y busqueda por descripcion vigente");
            var tasks=new List<Task>();for(int t=0;t<2;t++)tasks.Add(Task.Run(delegate{for(int i=0;i<10;i++)new SaleStore(db,false).CommitLive(new SaleRequest(Guid.NewGuid(),DateTime.UtcNow,Lines(),null,local.Id));}));Task.WaitAll(tasks.ToArray());Check(Q(service)==81,"ventas simultaneas serializan descuentos sin perder saldo");
            string csv=Path.Combine(root,"kardex.csv");service.Export("TEST-A",csv);Check(File.ReadAllText(csv).Contains(local.Id)&&File.ReadAllText(csv).Contains("'SALE"),"reporte CSV con origen referencia y proteccion de texto");Reject(delegate{service.Export("",csv);},"CSV no sobrescribe");
            string backup=new SqliteBackup(db).Create(Path.Combine(root,"Respaldos")),restored=Path.Combine(root,"restaurada.sqlite");SqliteBackup.RestoreToNew(backup,restored).CheckIntegrity();Check(Q(new StockService(restored))==81&&new StockService(restored).Local().Id==local.Id,"restauracion conserva inventario y local");
            string other=Path.Combine(root,"otro.sqlite");new SaleStore(other,true);var otherService=new StockService(other);var otherLocal=Bind(otherService);otherService.Execute(Command(otherLocal.Id,"TEST-A","INIT",25));Reject(delegate{otherService.Execute(Command(local.Id,"TEST-A","IN",1));},"movimiento con origen de otro local rechazado");Check(Q(otherService)==25&&Q(service)==81,"inventarios de dos locales no se mezclan");
            Reject(delegate{var wrong=Guid.NewGuid();cash.Execute(new CashCommand(wrong,"OPEN",wrong,"OTRO","Ficticio",0,""));},"caja no puede adoptar etiqueta ajena a inventario");
            using(var locked=new Db(db,false,false)){locked.Exec("BEGIN EXCLUSIVE");Reject(delegate{service.List("",false,false);},"BUSY de consulta no se oculta");Reject(delegate{service.Execute(Command(local.Id,"TEST-A","IN",1));},"BUSY de escritura no aplica stock");locked.Exec("ROLLBACK");}Check(Q(service)==81,"recuperacion despues de BUSY sin cambios");
            var uncertain=Command(local.Id,"TEST-A","IN",3);journal.Save(uncertain);service.TestCheckpoint=delegate(string stage){if(stage=="after-commit")throw new IOException("Respuesta perdida");};Reject(delegate{service.Execute(uncertain);},"respuesta perdida de movimiento");service.TestCheckpoint=null;var saved=new StockJournal(profile).Load();service.Execute(saved);journal.Archive(saved);Check(Q(service)==84,"journal de stock reintenta sin duplicar");
            store.CheckIntegrity();Check(true,"integridad SQLite conciliacion de saldos y cada fila kardex");
            string conflict=Path.Combine(root,"conflicto.sqlite");File.Copy(restored,conflict);Drop(conflict);using(var c=new Db(conflict,false,false))c.Exec("CREATE TABLE stock_accounts(conflicto TEXT)");Reject(delegate{new SaleStore(conflict,false);},"conflicto de migracion bloquea sin regenerar");using(var c=new Db(conflict,false,false)){Check(c.ScalarLong("SELECT COUNT(*) FROM sqlite_master WHERE name='stock_migrations'")==0,"DDL parcial de stock revertido");c.Exec("DROP TABLE stock_accounts");}new SaleStore(conflict,false).CheckIntegrity();Check(new StockService(conflict).Local()==null,"migracion repetida no inventa origen ni stock");
            Crash(root,"before-commit");Crash(root,"after-commit");Console.WriteLine("PASS TOTAL "+count);return 0;
        }catch(Exception error){Console.Error.WriteLine(error);return 1;}
    }
}
