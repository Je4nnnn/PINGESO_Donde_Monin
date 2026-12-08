using System;
using System.IO;
using System.Diagnostics;
using System.Globalization;
using DondeMonin.Alfa01.Persistence;
using DondeMonin.Alfa01.Recovery;
using DondeMonin.Alfa01.Domain;
using DondeMonin.Alfa01.Infrastructure;
using DondeMonin.Alfa04.Reports;
using DondeMonin.Alfa05.Cash;
using DondeMonin.Alfa06.Inventory;
using DondeMonin.Alfa03.Catalog;
using DondeMonin.Alfa08.Sync;
using DondeMonin.Alfa083.Reports;
using DondeMonin.Alfa085.Purchases;
using DondeMonin.Alfa086.Sales;
public static class SyncLab {
    static int count;
    static void Check(bool ok,string name){if(!ok)throw new InvalidOperationException("FAIL "+name);Console.WriteLine("PASS "+name);count++;}
    static long Scalar(string path,string sql){using(var db=new Db(path,true,false))return db.ScalarLong(sql);}
    static void InitLocal(string folder,string label,long amount,string treatment){
        Directory.CreateDirectory(folder);string path=Path.Combine(folder,"alfa01.sqlite");
        if(File.Exists(path))throw new IOException("No sobrescribir local existente");
        var store=new SaleStore(path,true);Outbox.EnableLaboratory(path,label);
        string local;using(var db=new Db(path,true,false))local=db.ScalarText("SELECT truck_id FROM sync_installation");
        var stock=new StockService(path);stock.Execute(new StockCommand(Guid.NewGuid(),local,label,"","BIND",0,0,true,"REJECT","Identidad dinamica ficticia"));
        if(treatment!="SIN_CLASIFICAR")TaxAdministration.ClassifyFuture(path,"TEST-C",treatment,"Ejemplo ficticio "+label);
        if(amount>0)store.Commit(new SaleRequest(Guid.NewGuid(),DateTime.UtcNow,new[]{new SaleLine(new Product("TEST-C","Ficticio "+label,amount),1)}));
        store.CheckIntegrity();
    }
    static void AddSale(string folder,long amount,string treatment,string utcIso){
        string path=Path.Combine(folder,"alfa01.sqlite");if(!File.Exists(path))throw new IOException("Local inexistente");
        var store=new SaleStore(path,false);
        if(!String.IsNullOrEmpty(treatment)&&treatment!="KEEP")TaxAdministration.ClassifyFuture(path,"TEST-C",treatment,"Clasificacion futura ficticia");
        DateTime when=String.IsNullOrEmpty(utcIso)?DateTime.UtcNow:DateTime.Parse(utcIso,CultureInfo.InvariantCulture,DateTimeStyles.RoundtripKind);
        if(when.Kind!=DateTimeKind.Utc)when=DateTime.SpecifyKind(when,DateTimeKind.Utc);
        store.Commit(new SaleRequest(Guid.NewGuid(),when,new[]{new SaleLine(new Product("TEST-C","Ficticio adicional",amount),1)}));
        store.CheckIntegrity();
    }
    static void BackupLocal(string folder,string dest){
        string path=Path.Combine(folder,"alfa01.sqlite");if(!File.Exists(path))throw new IOException("Local inexistente");
        string created=new SqliteBackup(path).Create(dest);
        Console.WriteLine("BACKUP="+created);
    }
    static void AddPaidSale(string folder,long cashAmt,long debit,long credit,long legacyCard,long transfer){
        string path=Path.Combine(folder,"alfa01.sqlite");if(!File.Exists(path))throw new IOException("Local inexistente");
        var store=new SaleStore(path,false);var cash=new CashService(path);
        string label;using(var db=new Db(path,true,false))label=db.ScalarText("SELECT label FROM sync_installation");
        var cur=cash.Current();
        if(cur==null){Guid sid=Guid.NewGuid();cash.Execute(new CashCommand(sid,"OPEN",sid,label,"Operador Lab",10000,"Apertura lab"));cur=cash.Current();}
        CashPlan plan;long total;
        if(legacyCard>=0){total=cashAmt+legacyCard+transfer;plan=new CashPlan(cur.Id,cashAmt,legacyCard,transfer,cashAmt);}
        else{total=cashAmt+debit+credit+transfer;plan=new CashPlan(cur.Id,cashAmt,debit,credit,transfer,cashAmt);}
        store.Commit(new SaleRequest(Guid.NewGuid(),DateTime.UtcNow,new[]{new SaleLine(new Product("TEST-C","Ficticio pagado",total),1)},plan));
        store.CheckIntegrity();
    }
    static void CloseShift(string folder){
        string path=Path.Combine(folder,"alfa01.sqlite");if(!File.Exists(path))throw new IOException("Local inexistente");
        var cash=new CashService(path);var cur=cash.Current();if(cur==null)throw new InvalidOperationException("Sin turno abierto");
        cash.Execute(new CashCommand(Guid.NewGuid(),"CLOSE",Guid.Parse(cur.Id),"","",cur.Expected,"Cierre lab"));
    }
    static void AddPurchase(string folder,string localCode,string supId,string supName,string docType,string folio,long net,long vat,string targetStatus,string evidence){
        string path=Path.Combine(folder,"alfa01.sqlite");if(!File.Exists(path))throw new IOException("Local inexistente");
        var svc=new PurchaseService(path);
        var today=SalesReports.Today;
        var doc=svc.Register(new PurchaseInput{
            LocalCode=localCode,SupplierId=supId,SupplierName=supName,DocType=docType,Folio=folio,
            IssueDate=today.ToString("yyyy-MM-dd",CultureInfo.InvariantCulture),
            TaxPeriod=today.ToString("yyyy-MM",CultureInfo.InvariantCulture),
            Net=net,Vat=vat,Total=checked(net+vat),EvidenceRef=evidence
        });
        if(!String.IsNullOrEmpty(targetStatus)&&targetStatus!="REGISTRADO"){
            if(targetStatus=="ANULADO")svc.Void(doc.Id,"Anulacion lab "+folio,doc.Revision);
            else svc.Review(doc.Id,targetStatus,evidence,"Revision lab "+targetStatus,doc.Revision);
        }
        new SaleStore(path,false).CheckIntegrity();
        Console.WriteLine("PURCHASE_ID="+doc.Id);
    }
    static void VoidLastAndWaste(string folder,string reason){
        string path=Path.Combine(folder,"alfa01.sqlite");if(!File.Exists(path))throw new IOException("Local inexistente");
        var store=new SaleStore(path,false);
        string local;using(var db=new Db(path,true,false))local=db.ScalarText("SELECT truck_id FROM sync_installation");
        string lastSale;using(var db=new Db(path,true,false))lastSale=db.ScalarText("SELECT id FROM sales ORDER BY rowid DESC LIMIT 1");
        new SaleVoidService(path).VoidSale(Guid.NewGuid(),Guid.Parse(lastSale),reason);
        var stock=new StockService(path);
        if(stock.List("TEST-A",false,false)[0].Initialized)
            stock.Execute(new StockCommand(Guid.NewGuid(),local,"","TEST-A","WASTE",-2,0,true,"REJECT","Merma ficticia: "+reason));
        store.CheckIntegrity();
    }
    static SaleRequest RecoveryRequest(string path,string local){var current=new CashService(path).Current();return new SaleRequest(Guid.NewGuid(),DateTime.UtcNow,new[]{new SaleLine(new Product("TEST-A","Ficticio",1190),1)},new CashPlan(current.Id,1190,0,0,1190),local);}
    static void CrashSale(string folder,string phase){
        string path=Path.Combine(folder,"alfa01.sqlite");var store=new SaleStore(path,false);var journal=new IntentJournal(folder);
        string local;using(var db=new Db(path,true,false))local=db.ScalarText("SELECT truck_id FROM sync_installation");
        var sale=RecoveryRequest(path,local);journal.Save(sale);
        store.TestCheckpoint=delegate(string step){if(step==phase)Environment.Exit(phase=="before-commit"?71:72);};
        store.Commit(sale);throw new InvalidOperationException("No se alcanzo interrupcion");
    }
    static void Recover(string folder,string phase){
        string path=Path.Combine(folder,"alfa01.sqlite");long before=Scalar(path,"SELECT count(*) FROM sales");
        var info=new ProcessStartInfo(System.Reflection.Assembly.GetExecutingAssembly().Location,"--crash-sale \""+folder+"\" "+phase){UseShellExecute=false,CreateNoWindow=true};
        using(var child=Process.Start(info)){
            if(!child.WaitForExit(15000)){child.Kill();child.WaitForExit();throw new IOException("Timeout hijo propio");}
            Check(child.ExitCode==(phase=="before-commit"?71:72),"Interrupcion POS "+phase);
        }
        var restarted=new SaleStore(path,false);var journal=new IntentJournal(folder);var pending=journal.Load();Check(pending!=null,"Journal durable "+phase);
        Check(Scalar(path,"SELECT count(*) FROM sales")==before+(phase=="before-commit"?0:1),"Estado durable tras interrupcion "+phase);
        restarted.Commit(pending);restarted.Commit(pending);journal.Archive(pending);
        Check(Scalar(path,"SELECT count(*) FROM sales")==before+1,"Reinicio recupera una sola venta "+phase);
    }
    static void OutboxReject(string path,string type,Action action,string assertionSql){
        long before=Scalar(path,assertionSql),events=Scalar(path,"SELECT count(*) FROM sync_outbox");
        using(var db=new Db(path,false,false))db.Exec("CREATE TRIGGER test_outbox_failure BEFORE INSERT ON sync_outbox WHEN NEW.type='"+type+"' BEGIN SELECT RAISE(ABORT,'FALLO_FICTICIO'); END");
        bool rejected=false;try{action();}catch(StorageException){rejected=true;}
        using(var db=new Db(path,false,false))db.Exec("DROP TRIGGER test_outbox_failure");
        Check(rejected&&Scalar(path,assertionSql)==before&&Scalar(path,"SELECT count(*) FROM sync_outbox")==events,"Fallo outbox revierte operacion y eventos "+type);
    }
    public static int Main(string[] args) {
        try {
            if(args.Length==3&&args[0]=="--crash-sale"){CrashSale(ProjectPaths.Inside(args[1]),args[2]);return 99;}
            if(args.Length>=3&&args[0]=="--init-local"){long amount=args.Length>=4?long.Parse(args[3],CultureInfo.InvariantCulture):0;string treatment=args.Length>=5?args[4]:"SIN_CLASIFICAR";InitLocal(ProjectPaths.Inside(args[1]),args[2],amount,treatment);return 0;}
            if(args.Length>=3&&args[0]=="--add-sale"){long amount=long.Parse(args[2],CultureInfo.InvariantCulture);string treatment=args.Length>=4?args[3]:"KEEP";string utcIso=args.Length>=5?args[4]:"";AddSale(ProjectPaths.Inside(args[1]),amount,treatment,utcIso);return 0;}
            if(args.Length==3&&args[0]=="--backup"){BackupLocal(ProjectPaths.Inside(args[1]),ProjectPaths.Inside(args[2]));return 0;}
            if(args.Length==7&&args[0]=="--add-paid-sale"){AddPaidSale(ProjectPaths.Inside(args[1]),long.Parse(args[2],CultureInfo.InvariantCulture),long.Parse(args[3],CultureInfo.InvariantCulture),long.Parse(args[4],CultureInfo.InvariantCulture),long.Parse(args[5],CultureInfo.InvariantCulture),long.Parse(args[6],CultureInfo.InvariantCulture));return 0;}
            if(args.Length==2&&args[0]=="--close-shift"){CloseShift(ProjectPaths.Inside(args[1]));return 0;}
            if(args.Length>=9&&args[0]=="--add-purchase"){string st=args.Length>=10?args[9]:"REGISTRADO";string ev=args.Length>=11?args[10]:"";AddPurchase(ProjectPaths.Inside(args[1]),args[2],args[3],args[4],args[5],args[6],long.Parse(args[7],CultureInfo.InvariantCulture),long.Parse(args[8],CultureInfo.InvariantCulture),st,ev);return 0;}
            if(args.Length>=3&&args[0]=="--void-last-and-waste"){VoidLastAndWaste(ProjectPaths.Inside(args[1]),args[2]);return 0;}
            string root=ProjectPaths.Inside(args[0]);Directory.CreateDirectory(root);
            using(var expected=new StreamWriter(new FileStream(Path.Combine(root,"expected.tsv"),FileMode.CreateNew,FileAccess.Write,FileShare.None))){
                expected.WriteLine("local\ttotal\tvat\tunknown\tcash\tcard\ttransfer\texpected\tstockA\tstockB");
                for(int i=1;i<=3;i++) {
                    string label="FoodTruck0"+i,folder=Path.Combine(root,label);Directory.CreateDirectory(folder);
                    string path=Path.Combine(folder,"alfa01.sqlite");if(File.Exists(path))throw new IOException("No sobrescribir simulacion");
                    var store=new SaleStore(path,true);TaxSnapshot.SeedFictional(path);Outbox.EnableLaboratory(path,label);
                    string local;using(var db=new Db(path,true,false))local=db.ScalarText("SELECT truck_id FROM sync_installation");
                    var stock=new StockService(path);stock.Execute(new StockCommand(Guid.NewGuid(),local,label,"","BIND",0,0,true,"REJECT","Identidad ficticia"));
                    stock.Execute(new StockCommand(Guid.NewGuid(),local,"","TEST-A","INIT",100*i,0,true,"REJECT","Inicial ficticio"));
                    stock.Execute(new StockCommand(Guid.NewGuid(),local,"","TEST-B","INIT",50*i,0,true,"REJECT","Inicial ficticio"));
                    var cash=new CashService(path);Guid shift=Guid.NewGuid();var open=new CashCommand(shift,"OPEN",shift,label,"Operador ficticio",10000*i,"");cash.Execute(open);cash.Execute(open);
                    var entry=new CashCommand(Guid.NewGuid(),"IN",shift,"","",1000*i,"Entrada ficticia");cash.Execute(entry);cash.Execute(entry);
                    cash.Execute(new CashCommand(Guid.NewGuid(),"OUT",shift,"","",200*i,"Salida ficticia"));
                    for(int j=0;j<4;j++) {
                        long total=1190L*i*(j+1)+3380,cashAmount=j==0?total:j==3?total/2:0,cardAmount=j==1?total:j==3?total-cashAmount:0,transfer=j==2?total:0;
                        var sale=new SaleRequest(Guid.NewGuid(),DateTime.UtcNow,new[]{new SaleLine(new Product("TEST-A","Ficticio",1190L*i),j+1),new SaleLine(new Product("TEST-B","Exento ficticio",2380),1),new SaleLine(new Product("TEST-C","Sin clasificar",1000),1)},new CashPlan(shift.ToString("D"),cashAmount,cardAmount,transfer,cashAmount),local);
                        store.Commit(sale);store.Commit(sale);
                    }
                    Check(Scalar(path,"SELECT count(*) FROM sales")==4,"Reintento de ventas sin duplicados "+label);
                    Recover(folder,"before-commit");Recover(folder,"after-commit");
                    stock.Execute(new StockCommand(Guid.NewGuid(),local,"","TEST-A","IN",5,0,true,"REJECT","Entrada ficticia"));
                    stock.Execute(new StockCommand(Guid.NewGuid(),local,"","TEST-A","OUT",-2,0,true,"REJECT","Salida ficticia"));
                    stock.Execute(new StockCommand(Guid.NewGuid(),local,"","TEST-A","ADJUST",1,0,true,"REJECT","Ajuste ficticio"));
                    OutboxReject(path,"SALE_CONFIRMED",delegate{store.Commit(RecoveryRequest(path,local));},"SELECT count(*) FROM sales");
                    OutboxReject(path,"STOCK_MOVEMENT",delegate{stock.Execute(new StockCommand(Guid.NewGuid(),local,"","TEST-A","IN",1,0,true,"REJECT","Fallo ficticio"));},"SELECT sum(quantity) FROM stock_accounts");
                    OutboxReject(path,"CASH_MOVEMENT",delegate{cash.Execute(new CashCommand(Guid.NewGuid(),"IN",shift,"","",1,"Fallo ficticio"));},"SELECT count(*) FROM cash_movements");
                    var catalog=new ProductCatalog(path);var product=catalog.Find("TEST-A");product.Values.Price=9999;
                    OutboxReject(path,"PRODUCT_SNAPSHOT",delegate{catalog.Save(product.Values,product.Id,product.Revision);},"SELECT price FROM products WHERE code='TEST-A'");
                    catalog.Save(product.Values,product.Id,product.Revision);
                    var summary=cash.Current();var close=new CashCommand(Guid.NewGuid(),"CLOSE",shift,"","",summary.Expected,"");
                    OutboxReject(path,"CASH_CLOSE",delegate{cash.Execute(close);},"SELECT count(*) FROM cash_closures");cash.Execute(close);cash.Execute(close);
                    store.CheckIntegrity();var report=new SalesReports(path).Query(SalesReports.Today.AddDays(-1),SalesReports.Today.AddDays(1));
                    Check(report.Sales.Count==6&&Scalar(path,"SELECT count(*) FROM sync_outbox WHERE type='SALE_CONFIRMED'")==6,"Seis ventas y seis eventos tras reinicios "+label);
                    Check(Scalar(path,"SELECT count(*) FROM sync_outbox")==29,"29 eventos confirmados de cinco entidades "+label);
                    Check(stock.List("TEST-A",false,false)[0].Quantity==100*i-8,"Stock local independiente "+label);
                    summary=cash.Get(shift.ToString("D"));Check(summary.Closed&&summary.Difference==0,"Corte local concilia "+label);
                    expected.WriteLine(String.Join("\t",new[]{label,report.Gross.ToString(CultureInfo.InvariantCulture),report.Tax.ToString(CultureInfo.InvariantCulture),report.Unknown.ToString(CultureInfo.InvariantCulture),summary.Cash.ToString(CultureInfo.InvariantCulture),summary.Card.ToString(CultureInfo.InvariantCulture),summary.Transfer.ToString(CultureInfo.InvariantCulture),summary.Expected.ToString(CultureInfo.InvariantCulture),(100*i-8).ToString(),(50*i-4).ToString()}));
                }
            }
            Console.WriteLine("PASS TOTAL "+count);return 0;
        }catch(Exception e){Console.Error.WriteLine(e.GetType().Name+": "+e.Message);return 1;}
    }
}
