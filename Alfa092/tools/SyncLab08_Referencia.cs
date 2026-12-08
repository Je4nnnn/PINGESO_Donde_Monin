using System;
using System.IO;
using DondeMonin.Alfa01.Persistence;
using DondeMonin.Alfa01.Domain;
using DondeMonin.Alfa04.Reports;
using DondeMonin.Alfa08.Sync;
public static class SyncLab08Referencia {
    public static int Main(string[] args) {
        try {
            string root=DondeMonin.Alfa01.Infrastructure.ProjectPaths.Inside(args[0]);
            Directory.CreateDirectory(root);
            for(int i=1;i<=3;i++) {
                string label="FoodTruck0"+i,folder=Path.Combine(root,label);Directory.CreateDirectory(folder);
                string path=Path.Combine(folder,"alfa01.sqlite");if(File.Exists(path))throw new IOException("No sobrescribir simulacion");
                var store=new SaleStore(path,true);TaxSnapshot.SeedFictional(path);Outbox.EnableLaboratory(path,label);
                for(int j=0;j<4;j++) {
                    var sale=new SaleRequest(Guid.NewGuid(),DateTime.UtcNow,new[]{new SaleLine(new Product("TEST-A","Ficticio",1190L*i),j+1),new SaleLine(new Product("TEST-B","Exento ficticio",2380),1),new SaleLine(new Product("TEST-C","Sin clasificar",1000),1)});
                    store.Commit(sale);store.Commit(sale);
                }
                long before;using(var db=new Db(path,true,false))before=db.ScalarLong("SELECT count(*) FROM sales");
                store.TestCheckpoint=delegate(string step){if(step=="before-commit")throw new IOException("FALLO_FICTICIO");};
                try {store.Commit(new SaleRequest(Guid.NewGuid(),DateTime.UtcNow,new[]{new SaleLine(new Product("TEST-A","Ficticio",1190),1)}));throw new Exception("Rollback no ejecutado");}catch(IOException){}
                using(var db=new Db(path,true,false)) {
                    if(db.ScalarLong("SELECT count(*) FROM sales")!=before||db.ScalarLong("SELECT count(*) FROM sync_outbox")!=before)throw new Exception("CRITICO_ATOMICIDAD");
                }
                store.TestCheckpoint=null;
                using(var db=new Db(path,false,false))db.Exec("CREATE TRIGGER test_outbox_failure BEFORE INSERT ON sync_outbox BEGIN SELECT RAISE(ABORT,'FALLO_FICTICIO'); END");
                bool rejected=false;
                try{store.Commit(new SaleRequest(Guid.NewGuid(),DateTime.UtcNow,new[]{new SaleLine(new Product("TEST-A","Ficticio",1190),1)}));}catch(StorageException){rejected=true;}
                using(var db=new Db(path,false,false)){
                    if(!rejected||db.ScalarLong("SELECT count(*) FROM sales")!=before||db.ScalarLong("SELECT count(*) FROM sync_outbox")!=before)throw new Exception("CRITICO_FALLO_OUTBOX");
                    db.Exec("DROP TRIGGER test_outbox_failure");
                    db.Exec("UPDATE products SET price=9999 WHERE code='TEST-A'");
                }
                store.CheckIntegrity();Console.WriteLine("PASS "+label+" commit/reintento/rollback/outbox/integridad");
            }
            return 0;
        }catch(Exception e){Console.Error.WriteLine(e.GetType().Name);return 1;}
    }
}
