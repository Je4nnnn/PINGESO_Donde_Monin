using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using DondeMonin.Alfa01.Application;
using DondeMonin.Alfa01.Domain;
using DondeMonin.Alfa01.Infrastructure;
using DondeMonin.Alfa01.Persistence;
using DondeMonin.Alfa01.Recovery;

// Complemento de auditoria: solo destinos nuevos y ficticios, nunca perfil manual.
class AuditRecoveryTests
{
    static int checks;
    static void Check(bool ok,string label){if(!ok)throw new Exception("FAIL "+label);checks++;Console.WriteLine("PASS "+label);}
    static SaleRequest Request(){return new SaleRequest(Guid.NewGuid(),DateTime.UtcNow,new[]{new SaleLine(new Product("FICT-A","Ficticio A",1190),2),new SaleLine(new Product("FICT-B","Ficticio B",2380),1)});}
    static long Count(string path,string table){using(Db db=new Db(path,true,false))return db.ScalarLong("SELECT COUNT(*) FROM "+table);}
    static int Child(string exe,string mode,string folder)
    {
        var info=new ProcessStartInfo(exe,"child "+mode+" \""+folder+"\"");info.UseShellExecute=false;info.CreateNoWindow=true;
        using(Process child=Process.Start(info))
        {if(!child.WaitForExit(15000)){child.Kill();child.WaitForExit();throw new Exception("Timeout de hijo propio");}return child.ExitCode;}
    }
    static int Main(string[] args)
    {
        try
        {
            if(args.Length!=2)throw new ArgumentException("Destino nuevo y ejecutable propio requeridos");
            string root=ProjectPaths.Inside(args[0]),exe=ProjectPaths.Inside(args[1]);
            if(Directory.Exists(root)||File.Exists(root))throw new IOException("Destino debe ser nuevo");
            Directory.CreateDirectory(root);
            string bulk=Path.Combine(root,"mil"),path=Path.Combine(bulk,"alfa01.sqlite");Directory.CreateDirectory(bulk);
            SaleStore store=ProfileData.Open(bulk);var checkout=new Checkout(store,new IntentJournal(bulk),new ErrorLog(Path.Combine(bulk,"Logs")));
            var saved=new List<SaleRequest>();
            for(int i=0;i<1000;i++)saved.Add(checkout.Confirm(Request().Lines).Sale);
            Check(Count(path,"sales")==1000&&Count(path,"sale_lines")==2000,"1000 ventas por Checkout y 2000 lineas");
            using(Db db=new Db(path,true,false))Check(db.ScalarLong("SELECT SUM(total) FROM sales")==4760000&&db.ScalarLong("SELECT SUM(total) FROM sale_lines")==4760000,"sumas exactas 4760000");
            foreach(var sale in saved)if(store.Find(sale.Id).Fingerprint!=sale.Fingerprint)throw new Exception("snapshot diferente");
            Check(true,"1000 UUID y snapshots completos recuperados");store.CheckIntegrity();Check(true,"integrity_check y foreign_key_check de 1000 ventas");
            Check(store.Commit(saved[0]).WasAlreadyStored&&Count(path,"sales")==1000,"reintento en base de 1000 conserva conteo");
            string backup=new SqliteBackup(path).Create(Path.Combine(root,"backups"));
            string restoredFolder=Path.Combine(root,"restaurada");Directory.CreateDirectory(restoredFolder);
            string restoredPath=Path.Combine(restoredFolder,"alfa01.sqlite");SaleStore restored=SqliteBackup.RestoreToNew(backup,restoredPath);
            foreach(var sale in saved)if(restored.Find(sale.Id).Fingerprint!=sale.Fingerprint)throw new Exception("restore diferente");
            Check(Count(restoredPath,"sales")==1000&&Count(restoredPath,"sale_lines")==2000,"restauracion real de 1000 ventas: todos UUID y snapshots iguales");
            restored.CheckIntegrity();Check(true,"integridad completa restaurada");
            string limits=Path.Combine(root,"limites");Directory.CreateDirectory(limits);SaleStore ls=ProfileData.Open(limits);
            var max=new SaleRequest(Guid.NewGuid(),DateTime.UtcNow,new[]{new SaleLine(new Product("MAX","Ficticio maximo",1000000000),999),new SaleLine(new Product("RESTO","Ficticio resto",1000000000),1)});
            ls.Commit(max);Check(ls.Find(max.Id).Total==1000000000000L,"total maximo exacto 1000000000000 persistido");
            var hundred=new List<SaleLine>();for(int i=0;i<100;i++)hundred.Add(new SaleLine(new Product("MIN","Ficticio minimo",1),1));
            var many=new SaleRequest(Guid.NewGuid(),DateTime.UtcNow,hundred);ls.Commit(many);
            Check(ls.Find(many.Id).Lines.Count==100&&ls.Find(many.Id).Total==100,"100 lineas con precio y cantidad minimos persistidas");ls.CheckIntegrity();
            foreach(string stage in new[]{"after-header","before-commit","after-commit"})
            {
                string folder=Path.Combine(root,stage);Directory.CreateDirectory(folder);SaleStore cs=ProfileData.Open(folder);SaleRequest prior=Request();cs.Commit(prior);
                Check(Child(exe,stage,folder)==51,"interrupcion propia "+stage);
                cs=new SaleStore(Path.Combine(folder,"alfa01.sqlite"),false);
                Check(cs.Find(prior.Id).Fingerprint==prior.Fingerprint,"venta previamente confirmada intacta tras "+stage);
                long expected=stage=="after-commit"?2:1;
                Check(Count(Path.Combine(folder,"alfa01.sqlite"),"sales")==expected,"conteo previo a reconciliar "+stage);
                Check(Child(exe,"resume",folder)==0,"recuperacion en proceso nuevo "+stage);
                cs.CheckIntegrity();Check(Count(Path.Combine(folder,"alfa01.sqlite"),"sales")==2&&cs.Find(prior.Id).Fingerprint==prior.Fingerprint,"dos ventas integras sin duplicacion tras "+stage);
            }
            Console.WriteLine("PASS TOTAL "+checks);return 0;
        }
        catch(Exception error){Console.Error.WriteLine(error);return 1;}
    }
}
