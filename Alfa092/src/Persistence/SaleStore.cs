using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using DondeMonin.Alfa01.Domain;
using DondeMonin.Alfa01.Infrastructure;

namespace DondeMonin.Alfa01.Persistence
{
    public sealed class SaleStore : ISaleStore
    {
        const long ApplicationId=1145913649;
        readonly string path;
        // Solo pruebas compiladas junto al adaptador pueden inyectar puntos de fallo.
        internal Action<string> TestCheckpoint=null;
        internal long TestMaxPages=0;
        internal bool TestSmallCache=false;
        public SaleStore(string path,bool create) : this(path,create,true) {}
        public SaleStore(string path,bool create,bool seed)
        {
            this.path=ProjectPaths.Inside(path);
            bool existed=File.Exists(this.path);
            if(!existed&&!create)throw new FileNotFoundException("Base alfa inexistente");
            using(Db db=new Db(this.path,false,!existed&&create))
            {
                if(!existed)
                {
                    db.Durable();db.Exec("BEGIN IMMEDIATE");
                    try
                    {
                        db.Exec("PRAGMA application_id=1145913649");db.Exec("PRAGMA user_version=1");
                        db.Exec("CREATE TABLE products(code TEXT PRIMARY KEY NOT NULL,name TEXT NOT NULL,price INTEGER NOT NULL CHECK(typeof(price)='integer' AND price BETWEEN 1 AND 1000000000))");
                        db.Exec("CREATE TABLE sales(id TEXT PRIMARY KEY NOT NULL,fingerprint TEXT NOT NULL,created_utc TEXT NOT NULL,total INTEGER NOT NULL CHECK(typeof(total)='integer' AND total>0))");
                        db.Exec("CREATE TABLE sale_lines(sale_id TEXT NOT NULL REFERENCES sales(id),position INTEGER NOT NULL,code TEXT NOT NULL,name TEXT NOT NULL,price INTEGER NOT NULL CHECK(typeof(price)='integer' AND price>0),quantity INTEGER NOT NULL CHECK(quantity BETWEEN 1 AND 999),total INTEGER NOT NULL CHECK(typeof(total)='integer' AND total=price*quantity),PRIMARY KEY(sale_id,position))");
                        if(seed) db.Exec("INSERT INTO products VALUES(?,?,?)","TEST-A","Producto ficticio A",1190L);
                        if(seed) db.Exec("INSERT INTO products VALUES(?,?,?)","TEST-B","Producto ficticio B",2380L);
                        if(seed) db.Exec("INSERT INTO products VALUES(?,?,?)","TEST-C","Producto ficticio C",1000L);
                        db.Exec("COMMIT");
                    }
                    catch { try{db.Exec("ROLLBACK");}catch{} throw; }
                }
                Validate(db); DondeMonin.Alfa03.Catalog.CatalogSchema.Ensure(db); Validate(db); DondeMonin.Alfa04.Reports.TaxSnapshot.Ensure(db);DondeMonin.Alfa05.Cash.CashSchema.Ensure(db);DondeMonin.Alfa06.Inventory.StockSchema.Ensure(db);DondeMonin.Alfa07.Admin.AdminSchema.Ensure(db);DondeMonin.Alfa086.Sales.SaleVoidSchema.Ensure(db);DondeMonin.Alfa08.Sync.Outbox.Ensure(db);DondeMonin.Alfa083.Reports.TaxAdministration.Ensure(db);DondeMonin.Alfa085.Purchases.PurchaseSchema.Ensure(db);DondeMonin.Alfa092.Printing.PrinterSchema.Ensure(db);DondeMonin.Alfa092.Reports.SaleVatSchema.Ensure(db);db.Durable();
            }
        }
        internal static void Validate(Db db)
        {
            if(db.ScalarLong("SELECT count(*) FROM sqlite_master WHERE name='sync_schema'")!=0)DondeMonin.Alfa08.Sync.Outbox.Validate(db);
            if(db.ScalarLong("PRAGMA application_id")!=ApplicationId||(db.ScalarLong("PRAGMA user_version")!=1 && db.ScalarLong("PRAGMA user_version")!=2))throw new InvalidDataException("Base ajena o esquema incompatible; no regenerar");
            if(db.ScalarLong("PRAGMA user_version")==2) DondeMonin.Alfa03.Catalog.CatalogSchema.Validate(db);
            if(db.ScalarLong("SELECT COUNT(*) FROM sqlite_master WHERE type='table' AND name='report_migrations'")>0) DondeMonin.Alfa04.Reports.TaxSnapshot.Validate(db);
            if(db.ScalarLong("SELECT COUNT(*) FROM sqlite_master WHERE name='cash_migrations'")>0)DondeMonin.Alfa05.Cash.CashSchema.Validate(db);
            if(db.ScalarLong("SELECT COUNT(*) FROM sqlite_master WHERE name='stock_migrations'")>0)DondeMonin.Alfa06.Inventory.StockSchema.Validate(db);
            if(db.ScalarLong("SELECT COUNT(*) FROM sqlite_master WHERE name='admin_migrations'")>0)DondeMonin.Alfa07.Admin.AdminSchema.Validate(db);
            if(db.ScalarLong("SELECT COUNT(*) FROM sqlite_master WHERE name='purchase_migrations'")>0)DondeMonin.Alfa085.Purchases.PurchaseSchema.Validate(db);
            if(db.ScalarLong("SELECT COUNT(*) FROM sqlite_master WHERE name='sale_void_migrations'")>0)DondeMonin.Alfa086.Sales.SaleVoidSchema.Validate(db);
            if(db.ScalarLong("SELECT COUNT(*) FROM sqlite_master WHERE name='printer_migrations'")>0)DondeMonin.Alfa092.Printing.PrinterSchema.Validate(db);
            if(db.ScalarLong("SELECT COUNT(*) FROM sqlite_master WHERE name='vat_control_migrations'")>0)DondeMonin.Alfa092.Reports.SaleVatSchema.Validate(db);
            if(db.ScalarText("PRAGMA quick_check")!="ok")throw new InvalidDataException("Base no integra; conservar archivos");
            using(Statement rows=db.Query("PRAGMA foreign_key_check")){if(rows.Row())throw new InvalidDataException("Referencias inconsistentes");}
            if(db.ScalarLong("SELECT COUNT(*) FROM sales s WHERE s.total<>(SELECT COALESCE(SUM(l.total),0) FROM sale_lines l WHERE l.sale_id=s.id)")!=0)throw new InvalidDataException("Totales inconsistentes");
        }
        SaleRequest Read(Db db,Guid id)
        {
            string utc;string hash;long total;
            using(Statement stmt=db.Query("SELECT created_utc,fingerprint,total FROM sales WHERE id=?",id.ToString("D")))
            {if(!stmt.Row())return null;utc=stmt.Text(0);hash=stmt.Text(1);total=stmt.Long(2);}
            List<SaleLine> lines=new List<SaleLine>();
            using(Statement stmt=db.Query("SELECT code,name,price,quantity FROM sale_lines WHERE sale_id=? ORDER BY position",id.ToString("D")))
            {while(stmt.Row())lines.Add(new SaleLine(new Product(stmt.Text(0),stmt.Text(1),stmt.Long(2)),checked((int)stmt.Long(3))));}
            SaleRequest sale=new SaleRequest(id,DateTime.Parse(utc,CultureInfo.InvariantCulture,DateTimeStyles.RoundtripKind),lines,DondeMonin.Alfa05.Cash.CashSchema.Read(db,id),DondeMonin.Alfa06.Inventory.StockSchema.SaleLocal(db,id));
            if(sale.Fingerprint!=hash||sale.Total!=total)throw new InvalidDataException("Snapshot de venta inconsistente");
            return sale;
        }
        public SaleRequest Find(Guid id){using(Db db=new Db(path,true,false)){return Read(db,id);}}
        public SaleReceipt Commit(SaleRequest request) { return CommitInternal(request,false); }
        public SaleReceipt CommitLive(SaleRequest request) { return CommitInternal(request,true); }
        SaleReceipt CommitInternal(SaleRequest request,bool live)
        {
            if(request==null)throw new ArgumentNullException("request");
            using(Db db=new Db(path,false,false))
            {
                db.Durable();
                if(TestMaxPages>0)db.ScalarLong("PRAGMA max_page_count="+TestMaxPages.ToString(CultureInfo.InvariantCulture));
                if(TestSmallCache)db.Exec("PRAGMA cache_size=1");
                db.Exec("BEGIN IMMEDIATE");bool committed=false;
                try
                {
                    DondeMonin.Alfa07.Admin.Access.Demand(db,path,"SALE");
                    SaleRequest existing=Read(db,request.Id);
                    if(existing!=null)
                    {
                        if(existing.Fingerprint!=request.Fingerprint||existing.StockLocal!=request.StockLocal||!DondeMonin.Alfa05.Cash.CashPlan.Same(existing.Payment,request.Payment))throw new InvalidOperationException("UUID ya usado con contenido diferente");
                        db.Exec("COMMIT");committed=true;return new SaleReceipt(existing,true);
                    }
                    if(request.Payment==null&&db.ScalarText("SELECT value FROM admin_preferences WHERE key='RequireShift'")=="1")throw new InvalidOperationException("Configuracion requiere turno y pago simulado");
                    if(live) foreach(SaleLine line in request.Lines) {
                        var product=DondeMonin.Alfa03.Catalog.ProductCatalog.Read(db,line.Product.Code);
                        if(product==null || !product.Values.Active || product.Values.SaleType!="UNIDAD") throw new InvalidOperationException("Producto inexistente, inactivo o tipo no validado para venta");
                    }
                    db.Exec("INSERT INTO sales VALUES(?,?,?,?)",request.Id.ToString("D"),request.Fingerprint,request.CreatedUtc.ToString("o",CultureInfo.InvariantCulture),request.Total);
                    if(TestCheckpoint!=null)TestCheckpoint("after-header");
                    for(int i=0;i<request.Lines.Count;i++)
                    {
                        SaleLine x=request.Lines[i];
                        db.Exec("INSERT INTO sale_lines VALUES(?,?,?,?,?,?,?)",request.Id.ToString("D"),i,x.Product.Code,x.Product.Name,x.Product.Price,x.Quantity,x.Total);
                    }
                    DondeMonin.Alfa04.Reports.TaxSnapshot.Capture(db,request);
                    DondeMonin.Alfa092.Reports.SaleVatSchema.Capture(db,request);
                    DondeMonin.Alfa05.Cash.CashSchema.Capture(db,request);
                    DondeMonin.Alfa06.Inventory.StockSchema.Capture(db,request);
                    DondeMonin.Alfa07.Admin.Access.Audit(db,path,"SALE",request.Id.ToString("D"));
                    DondeMonin.Alfa08.Sync.Outbox.Capture(db,request);
                    if(TestCheckpoint!=null)TestCheckpoint("before-commit");
                    db.Exec("COMMIT");committed=true;
                    if(TestCheckpoint!=null)TestCheckpoint("after-commit");
                    return new SaleReceipt(request,false);
                }
                catch { if(!committed)try{db.Exec("ROLLBACK");}catch{} throw; }
            }
        }
        public IList<Product> Catalog()
        {
            List<Product> result=new List<Product>();
            using(Db db=new Db(path,true,false))using(Statement stmt=db.Query("SELECT p.code,p.name,p.price FROM products p JOIN product_details d ON d.code=p.code WHERE d.active=1 AND d.sale_type='UNIDAD' ORDER BY p.code"))
            {while(stmt.Row())result.Add(new Product(stmt.Text(0),stmt.Text(1),stmt.Long(2)));}
            return result.AsReadOnly();
        }
        public IList<SaleRequest> Recent(int limit)
        {
            if(limit<1||limit>100)throw new ArgumentException("Limite 1 a 100");
            List<Guid> ids=new List<Guid>();List<SaleRequest> result=new List<SaleRequest>();
            using(Db db=new Db(path,true,false))
            {
                using(Statement stmt=db.Query("SELECT id FROM sales ORDER BY rowid DESC LIMIT ?",limit)){while(stmt.Row())ids.Add(Guid.Parse(stmt.Text(0)));}
                foreach(Guid id in ids)result.Add(Read(db,id));
            }
            return result.AsReadOnly();
        }
        public void CheckIntegrity(){using(Db db=new Db(path,true,false)){Validate(db);if(db.ScalarText("PRAGMA integrity_check")!="ok")throw new InvalidDataException("Integridad fallida");}}
    }
}
