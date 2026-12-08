using System;
using System.IO;
using DondeMonin.Alfa01.Persistence;
using DondeMonin.Alfa01.Domain;
using DondeMonin.Alfa04.Reports;
using DondeMonin.Alfa05.Cash;
using DondeMonin.Alfa06.Inventory;
using DondeMonin.Alfa08.Sync;
class SyncIntegrityTests {
    static int count;static string root,source;
    static void Check(bool ok,string name){if(!ok)throw new Exception("FAIL "+name);count++;Console.WriteLine("PASS "+name);}
    static void Corrupt(string name,string trigger,string mutation){
        string file=Path.Combine(root,name+".sqlite");File.Copy(source,file,false);
        using(var db=new Db(file,false,false)){
            string create=db.ScalarText("SELECT sql FROM sqlite_master WHERE type='trigger' AND name=?",trigger);
            db.Exec("DROP TRIGGER "+trigger);db.Exec(mutation);db.Exec(create);
        }
        bool rejected=false;try{new SaleStore(file,false);}catch(InvalidDataException){rejected=true;}
        Check(rejected,"Rechaza fixture inconsistente: "+name);
    }
    static void RejectWrite(string sql,string name){bool rejected=false;using(var db=new Db(source,false,false))try{db.Exec(sql);}catch(StorageException){rejected=true;}Check(rejected,name);}
    static int Main(string[] args){try{
        root=DondeMonin.Alfa01.Infrastructure.ProjectPaths.Inside(args[0]);Directory.CreateDirectory(root);source=Path.Combine(root,"source.sqlite");
        var store=new SaleStore(source,true);TaxSnapshot.SeedFictional(source);Outbox.EnableLaboratory(source,"FoodTruck01");
        string local;using(var db=new Db(source,true,false))local=db.ScalarText("SELECT truck_id FROM sync_installation");
        var stock=new StockService(source);stock.Execute(new StockCommand(Guid.NewGuid(),local,"FoodTruck01","","BIND",0,0,true,"REJECT","Ficticio"));stock.Execute(new StockCommand(Guid.NewGuid(),local,"","TEST-A","INIT",10,0,true,"REJECT","Ficticio"));
        Guid shift=Guid.NewGuid();new CashService(source).Execute(new CashCommand(shift,"OPEN",shift,"FoodTruck01","Ficticio",1000,""));
        store.Commit(new SaleRequest(Guid.NewGuid(),DateTime.UtcNow,new[]{new SaleLine(new Product("TEST-A","Ficticio",1190),1)},new CashPlan(shift.ToString("D"),1190,0,0,1190),local));
        store.CheckIntegrity();Check(true,"Perfil completo inicialmente integro");
        Corrupt("sale_missing","sync_event_delete","DELETE FROM sync_outbox WHERE type='SALE_CONFIRMED'");
        Corrupt("stock_missing","sync_event_delete","DELETE FROM sync_outbox WHERE type='STOCK_MOVEMENT'");
        Corrupt("cash_missing","sync_event_delete","DELETE FROM sync_outbox WHERE type='CASH_OPEN'");
        Corrupt("payload_hash","sync_event_update","UPDATE sync_outbox SET payload=payload||' '");
        string legacy=Path.Combine(root,"legacy.sqlite");File.Copy(source,legacy,false);using(var db=new Db(legacy,false,false))db.Exec("DROP TABLE sync_schema");
        bool denied=false;try{new SaleStore(legacy,false);}catch(InvalidDataException){denied=true;}Check(denied,"No migra silenciosamente transporte anterior o marcador ausente");
        RejectWrite("UPDATE sync_installation SET label='FoodTruck02'","Identidad inmutable");
        RejectWrite("UPDATE sync_outbox SET payload='{}'","Payload inmutable");
        RejectWrite("DELETE FROM sync_outbox","Eventos no se borran");
        RejectWrite("UPDATE sync_outbox SET state='ACKNOWLEDGED'","ACK exige recibo y fecha persistentes");
        store.CheckIntegrity();Check(true,"Fuente permanece integra tras rechazos");
        // Cardinalidad variable: acepta codigos arbitrarios validos (p.ej. LocalNorte, FoodTruck04) y rechaza codigos/UUIDs invalidos.
        string dynPath=Path.Combine(root,"local_norte.sqlite");var dynStore=new SaleStore(dynPath,true);
        string customTruck=Guid.NewGuid().ToString("D"),customDev=Guid.NewGuid().ToString("D");
        Outbox.EnableLaboratory(dynPath,"LocalNorte-04",customTruck,customDev);dynStore.CheckIntegrity();
        using(var db=new Db(dynPath,true,false))Check(db.ScalarText("SELECT label FROM sync_installation")=="LocalNorte-04"&&db.ScalarText("SELECT truck_id FROM sync_installation")==customTruck&&db.ScalarText("SELECT device_id FROM sync_installation")==customDev,"Habilita codigo dinamico fuera de lista fija con UUID propios");
        foreach(string bad in new[]{"","../mal","con espacio","-guion",new string('A',41)}){
            bool badRejected=false;try{Outbox.ValidateLabel(bad);}catch(ArgumentException){badRejected=true;}
            Check(badRejected,"Rechaza codigo de local invalido: "+(bad.Length>12?"largo":bad));
        }
        bool sameUuidRejected=false;string badUuidPath=Path.Combine(root,"bad_uuid.sqlite");new SaleStore(badUuidPath,true);
        try{Outbox.EnableLaboratory(badUuidPath,"FoodTruck04",customTruck,customTruck);}catch(ArgumentException){sameUuidRejected=true;}
        Check(sameUuidRejected,"Rechaza truck_id igual a device_id");
        string v2Path=Path.Combine(root,"legacy_v2.sqlite");File.Copy(source,v2Path,false);
        using(var db=new Db(v2Path,false,false)){db.Exec("DROP TABLE sync_schema");db.Exec("CREATE TABLE sync_schema(version INTEGER PRIMARY KEY CHECK(version=2))");db.Exec("INSERT INTO sync_schema VALUES(2)");}
        bool v2Denied=false;try{new SaleStore(v2Path,false);}catch(InvalidDataException){v2Denied=true;}
        Check(v2Denied,"Rechaza perfil sync_schema v2 (0.8.3) sin migracion silenciosa");
        Console.WriteLine("PASS TOTAL "+count);return 0;
    }catch(Exception e){Console.Error.WriteLine(e);return 1;}}
}
