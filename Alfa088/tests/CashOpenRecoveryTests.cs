using System;
using System.IO;
using DondeMonin.Alfa01.Domain;
using DondeMonin.Alfa01.Persistence;
using DondeMonin.Alfa01.Infrastructure;
using DondeMonin.Alfa05.Cash;
using DondeMonin.Alfa06.Inventory;
using DondeMonin.Alfa08.Sync;
class CashOpenRecoveryTests {
    static int count;
    static void Check(bool ok,string label){if(!ok)throw new Exception("FAIL "+label);count++;Console.WriteLine("PASS "+label);}
    static long Scalar(string path,string sql){using(var db=new Db(path,true,false))return db.ScalarLong(sql);}
    static void Reject(Action action,string label){bool no=false;try{action();}catch(InvalidOperationException){no=true;}Check(no,label);}
    static int Main(string[] args){try{
        string folder=ProjectPaths.Inside(args[0]);Directory.CreateDirectory(folder);string path=Path.Combine(folder,"alfa01.sqlite");var store=new SaleStore(path,true);Outbox.EnableLaboratory(path,"FoodTruck01");
        string local;using(var db=new Db(path,true,false))local=db.ScalarText("SELECT truck_id FROM sync_installation");new StockService(path).Execute(new StockCommand(Guid.NewGuid(),local,"FoodTruck01","","BIND",0,0,true,"REJECT","Ficticio"));
        var cash=new CashService(path);var journal=new CashJournal(folder);Guid id=Guid.NewGuid();var wrong=new CashCommand(id,"OPEN",id,"LAB-01","Ficticio",0,"");
        Reject(delegate{cash.Preflight(wrong);},"Preflight rechaza origen incompatible antes de crear journal");Check(journal.Load()==null,"Preflight no persiste una solicitud imposible");
        journal.Save(wrong);Reject(delegate{cash.Execute(wrong);},"Backend mantiene proteccion de origen");Check(cash.View(wrong).CanArchiveRejectedOpen&&cash.Current()==null,"Ausencia de efecto comprobable para apertura rechazada");
        string fingerprint=wrong.Fingerprint();cash.TestCheckpoint=delegate(string point){if(point=="before-rejected-commit")throw new IOException("FICTICIO");};
        try{cash.ArchiveRejectedOpen(wrong);}catch(IOException){}
        Check(Scalar(path,"SELECT count(*) FROM cash_rejected_opens")==0&&journal.Load().Fingerprint()==fingerprint,"Interrupcion antes de archivar no deja registro parcial");
        cash.TestCheckpoint=delegate(string point){if(point=="after-rejected-commit")throw new IOException("FICTICIO");};
        try{cash.ArchiveRejectedOpen(wrong);}catch(IOException){}
        Check(Scalar(path,"SELECT count(*) FROM cash_rejected_opens")==1&&journal.Load()!=null,"Interrupcion despues del commit conserva solicitud y decision durable");
        cash.TestCheckpoint=null;cash.ArchiveRejectedOpen(wrong);journal.ArchiveRejected(wrong);
        Check(Scalar(path,"SELECT count(*) FROM cash_rejected_opens")==1&&Scalar(path,"SELECT count(*) FROM admin_audit WHERE action='CASH_OPEN_NOT_APPLIED'")==1,"Reintento de archivo idempotente sin duplicar auditoria");
        Check(journal.Load()==null&&Directory.GetFiles(folder,"caja-no-aplicada-*.json").Length==1,"Evidencia archivada, no borrada");Reject(delegate{cash.Execute(wrong);},"UUID rechazado archivado no ejecutable");
        var changed=new CashCommand(id,"OPEN",id,"FoodTruck01","Ficticio",0,"");Reject(delegate{cash.Execute(changed);},"No reutilizar UUID cambiando origen");
        Guid goodId=Guid.NewGuid();var good=new CashCommand(goodId,"OPEN",goodId,"FoodTruck01","Ficticio",0,"");cash.Execute(good);cash.Execute(good);journal.Save(good);
        Check(!cash.View(good).CanArchiveRejectedOpen,"Apertura aplicada no se puede archivar como no aplicada");Reject(delegate{cash.ArchiveRejectedOpen(good);},"Servicio impide archivar una apertura confirmada");journal.Archive(good);
        Guid another=Guid.NewGuid();Reject(delegate{cash.Execute(new CashCommand(another,"OPEN",another,"FoodTruck01","Ficticio",0,""));},"Un solo turno activo por perfil");
        Check(Scalar(path,"SELECT count(*) FROM cash_active")==1&&Scalar(path,"SELECT count(*) FROM cash_shifts")==1&&Scalar(path,"SELECT count(*) FROM sync_outbox WHERE type='CASH_OPEN'")==1,"Reintentos conservan un turno y un evento");
        var reopened=new SaleStore(path,false);reopened.CheckIntegrity();Check(new CashService(path).Current().Id==good.Id,"Persistencia de apertura tras reinicio de servicios");
        Console.WriteLine("PASS TOTAL "+count);return 0;
    }catch(Exception e){Console.Error.WriteLine(e);return 1;}}
}
