using System;
using System.IO;
using DondeMonin.Alfa01.Persistence;
using DondeMonin.Alfa01.Domain;
using DondeMonin.Alfa083.Reports;
class VatFixture {
    static void Sale(SaleStore store,long amount){store.Commit(new SaleRequest(Guid.NewGuid(),DateTime.UtcNow,new[]{new SaleLine(new Product("TEST-C","Ficticio IVA",amount),1)}));}
    static int Main(string[] args){try{
        string root=DondeMonin.Alfa01.Infrastructure.ProjectPaths.Inside(args[0]);Directory.CreateDirectory(root);
        for(int i=1;i<=3;i++){string folder=Path.Combine(root,"FoodTruck0"+i);Directory.CreateDirectory(folder);string path=Path.Combine(folder,"alfa01.sqlite");if(File.Exists(path))throw new IOException("No sobrescribir");var store=new SaleStore(path,true);DondeMonin.Alfa08.Sync.Outbox.EnableLaboratory(path,"FoodTruck0"+i);
            if(i==1)Sale(store,15000);
            if(i==2){TaxAdministration.ClassifyFuture(path,"TEST-C","AFECTA","Supuesto ficticio 19%");Sale(store,11900);}
            if(i==3){TaxAdministration.ClassifyFuture(path,"TEST-C","EXENTA","Ejemplo ficticio");Sale(store,1190);TaxAdministration.ClassifyFuture(path,"TEST-C","NO_AFECTA","Ejemplo ficticio");Sale(store,2380);}
            store.CheckIntegrity();
        }return 0;
    }catch(Exception e){Console.Error.WriteLine(e.GetType().Name);return 1;}}
}
