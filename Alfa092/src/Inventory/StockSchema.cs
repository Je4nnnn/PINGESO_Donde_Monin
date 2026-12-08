using System;
using System.IO;
using DondeMonin.Alfa01.Domain;
using DondeMonin.Alfa01.Persistence;
using DondeMonin.Alfa03.Catalog;

namespace DondeMonin.Alfa06.Inventory
{
    internal static class StockSchema
    {
        internal static void Ensure(Db db)
        {
            db.Durable();db.Exec("BEGIN IMMEDIATE");try{
                if(db.ScalarLong("SELECT COUNT(*) FROM sqlite_master WHERE name='stock_migrations'")==0){
                    db.Exec("CREATE TABLE stock_migrations(version INTEGER PRIMARY KEY CHECK(version=1))");
                    db.Exec("CREATE TABLE stock_local(slot INTEGER PRIMARY KEY CHECK(slot=1),id TEXT UNIQUE NOT NULL,label TEXT NOT NULL)");
                    db.Exec("CREATE TABLE stock_accounts(local_id TEXT NOT NULL REFERENCES stock_local(id),product_id TEXT NOT NULL REFERENCES product_details(product_id),quantity INTEGER NOT NULL CHECK(typeof(quantity)='integer' AND quantity BETWEEN -1000000000000 AND 1000000000000),minimum INTEGER NOT NULL CHECK(typeof(minimum)='integer' AND minimum BETWEEN 0 AND 1000000000),tracked INTEGER NOT NULL CHECK(tracked IN (0,1)),policy TEXT NOT NULL CHECK(policy IN ('REJECT','ALLOW_NEGATIVE')),PRIMARY KEY(local_id,product_id))");
                    db.Exec("CREATE TABLE stock_sales(sale_id TEXT PRIMARY KEY NOT NULL REFERENCES sales(id),local_id TEXT NOT NULL REFERENCES stock_local(id))");
                    db.Exec("CREATE TABLE stock_commands(id TEXT PRIMARY KEY NOT NULL,local_id TEXT NOT NULL REFERENCES stock_local(id),fingerprint TEXT NOT NULL,kind TEXT NOT NULL,created_utc TEXT NOT NULL,reason TEXT NOT NULL)");
                    db.Exec("CREATE TABLE stock_cancelled(id TEXT PRIMARY KEY NOT NULL,fingerprint TEXT NOT NULL,created_utc TEXT NOT NULL)");
                    db.Exec("CREATE TABLE stock_movements(id TEXT PRIMARY KEY NOT NULL,local_id TEXT NOT NULL REFERENCES stock_local(id),product_id TEXT NOT NULL REFERENCES product_details(product_id),code TEXT NOT NULL,name TEXT NOT NULL,price INTEGER NOT NULL,created_utc TEXT NOT NULL,delta INTEGER NOT NULL CHECK(typeof(delta)='integer'),balance INTEGER NOT NULL CHECK(typeof(balance)='integer' AND balance BETWEEN -1000000000000 AND 1000000000000),kind TEXT NOT NULL CHECK(kind IN ('INIT','IN','OUT','ADJUST','SALE','WASTE','VOID_RETURN')),reference TEXT NOT NULL,reason TEXT NOT NULL,sale_id TEXT REFERENCES stock_sales(sale_id),position INTEGER,FOREIGN KEY(local_id,product_id) REFERENCES stock_accounts(local_id,product_id),UNIQUE(kind,sale_id,position),CHECK((kind='SALE' AND sale_id IS NOT NULL AND position IS NOT NULL AND delta<0) OR (kind='VOID_RETURN' AND sale_id IS NOT NULL AND position IS NOT NULL AND delta>0) OR (kind NOT IN ('SALE','VOID_RETURN') AND sale_id IS NULL AND position IS NULL)))");
                    db.Exec("CREATE INDEX stock_product_history ON stock_movements(local_id,product_id)");
                    db.Exec("CREATE UNIQUE INDEX stock_initial_once ON stock_movements(local_id,product_id) WHERE kind='INIT'");
                    foreach(string table in new[]{"stock_migrations","stock_local","stock_sales","stock_commands","stock_movements","stock_cancelled"})foreach(string action in new[]{"UPDATE","DELETE"})db.Exec("CREATE TRIGGER "+table+"_no_"+action.ToLowerInvariant()+" BEFORE "+action+" ON "+table+" BEGIN SELECT RAISE(ABORT,'Immutable stock record'); END");
                    db.Exec("INSERT INTO stock_migrations VALUES(1)");
                }
                Validate(db);db.Exec("COMMIT");
            }catch{try{db.Exec("ROLLBACK");}catch{}throw;}
        }
        internal static void Validate(Db db)
        {
            if(db.ScalarLong("SELECT COUNT(*) FROM stock_migrations")!=1||db.ScalarLong("SELECT version FROM stock_migrations")!=1||db.ScalarLong("SELECT COUNT(*) FROM sqlite_master WHERE type='table' AND name IN ('stock_local','stock_accounts','stock_sales','stock_commands','stock_movements','stock_cancelled')")!=6)throw new InvalidDataException("Inventario incompleto o incompatible");
            foreach(string table in new[]{"stock_migrations","stock_local","stock_sales","stock_commands","stock_movements","stock_cancelled"})if(db.ScalarLong("SELECT COUNT(*) FROM sqlite_master WHERE type='trigger' AND name IN (?,?)",table+"_no_update",table+"_no_delete")!=2)throw new InvalidDataException("Proteccion de stock incompleta");
            if(db.ScalarLong("SELECT COUNT(*) FROM stock_accounts a WHERE a.quantity<>(SELECT COALESCE(SUM(m.delta),0) FROM stock_movements m WHERE m.local_id=a.local_id AND m.product_id=a.product_id) OR (SELECT COUNT(*) FROM stock_movements m WHERE m.local_id=a.local_id AND m.product_id=a.product_id AND m.kind='INIT')<>1")!=0)throw new InvalidDataException("Saldo de stock no concilia");
            if(db.ScalarLong("SELECT COUNT(*) FROM stock_movements m WHERE m.balance<>(SELECT SUM(p.delta) FROM stock_movements p WHERE p.local_id=m.local_id AND p.product_id=m.product_id AND p.rowid<=m.rowid)")!=0)throw new InvalidDataException("Kardex no concilia");
            if(db.ScalarLong("SELECT COUNT(*) FROM stock_movements m LEFT JOIN sale_lines l ON l.sale_id=m.sale_id AND l.position=m.position JOIN stock_sales s ON s.sale_id=m.sale_id WHERE m.kind='SALE' AND (l.sale_id IS NULL OR m.delta<>-l.quantity OR m.local_id<>s.local_id OR m.code<>l.code OR m.name<>l.name OR m.price<>l.price)")!=0)throw new InvalidDataException("Venta y movimiento no concilian");
            if(db.ScalarLong("SELECT COUNT(*) FROM sqlite_master WHERE name='sale_voids'")!=0&&db.ScalarLong("SELECT COUNT(*) FROM stock_movements m LEFT JOIN sale_lines l ON l.sale_id=m.sale_id AND l.position=m.position LEFT JOIN sale_voids v ON v.sale_id=m.sale_id JOIN stock_sales s ON s.sale_id=m.sale_id WHERE m.kind='VOID_RETURN' AND (v.sale_id IS NULL OR l.sale_id IS NULL OR m.delta<>l.quantity OR m.local_id<>s.local_id OR m.code<>l.code OR m.name<>l.name OR m.price<>l.price)")!=0)throw new InvalidDataException("Devolucion de stock por anulacion no concilia");
        }
        internal static bool RestoreForVoid(Db db,string saleId,string voidId,string reason)
        {
            var rows=new System.Collections.Generic.List<Tuple<string,string,string,string,long,long,int>>();
            using(var r=db.Query("SELECT local_id,product_id,code,name,price,delta,position FROM stock_movements WHERE kind='SALE' AND sale_id=? ORDER BY position",saleId))
                while(r.Row())rows.Add(Tuple.Create(r.Text(0),r.Text(1),r.Text(2),r.Text(3),r.Long(4),checked(-r.Long(5)),checked((int)r.Long(6))));
            if(rows.Count==0)return false;
            string note="Devolucion por anulacion: "+reason;if(note.Length>160)note=note.Substring(0,160);
            foreach(var item in rows){
                Change(db,item.Item1,item.Item2,item.Item6);
                Movement(db,Guid.NewGuid().ToString("D"),item.Item1,item.Item2,item.Item3,item.Item4,item.Item5,item.Item6,"VOID_RETURN",voidId,note,saleId,item.Item7);
            }
            return true;
        }
        internal static string SaleLocal(Db db,Guid sale){using(var row=db.Query("SELECT local_id FROM stock_sales WHERE sale_id=?",sale.ToString("D")))return row.Row()?row.Text(0):null;}
        internal static void Change(Db db,string local,string product,long delta)
        {
            long old=db.ScalarLong("SELECT quantity FROM stock_accounts WHERE local_id=? AND product_id=?",local,product);long next=checked(old+delta);
            string policy=db.ScalarText("SELECT policy FROM stock_accounts WHERE local_id=? AND product_id=?",local,product);
            if(next<0&&delta<0&&policy=="REJECT")throw new InvalidOperationException("Existencias insuficientes: politica de laboratorio REJECT");
            db.Exec("UPDATE stock_accounts SET quantity=? WHERE local_id=? AND product_id=?",next,local,product);
        }
        internal static void Movement(Db db,string id,string local,string product,string code,string name,long price,long delta,string kind,string reference,string reason,string sale,int? position)
        {
            long balance=db.ScalarLong("SELECT quantity FROM stock_accounts WHERE local_id=? AND product_id=?",local,product);
            db.Exec("INSERT INTO stock_movements VALUES(?,?,?,?,?,?,?,?,?,?,?,?,?,?)",id,local,product,code,name,price,DateTime.UtcNow.ToString("o"),delta,balance,kind,reference,reason,(object)sale??DBNull.Value,position.HasValue?(object)position.Value:DBNull.Value);
            DondeMonin.Alfa08.Sync.OperationEvents.Movement(db,id);
        }
        internal static void Capture(Db db,SaleRequest request)
        {
            if(request.StockLocal==null)return;StockIdentity.Validate(request.StockLocal);
            if(db.ScalarLong("SELECT COUNT(*) FROM stock_local WHERE id=?",request.StockLocal)!=1)throw new InvalidOperationException("Local de inventario distinto al perfil");
            db.Exec("INSERT INTO stock_sales VALUES(?,?)",request.Id.ToString("D"),request.StockLocal);
            for(int i=0;i<request.Lines.Count;i++){
                var line=request.Lines[i];var product=ProductCatalog.Read(db,line.Product.Code);if(product==null)throw new InvalidOperationException("Producto sin identidad de catalogo");
                if(db.ScalarLong("SELECT COUNT(*) FROM stock_accounts WHERE local_id=? AND product_id=? AND tracked=1",request.StockLocal,product.Id)==0)continue;
                Change(db,request.StockLocal,product.Id,-line.Quantity);
                Movement(db,Guid.NewGuid().ToString("D"),request.StockLocal,product.Id,line.Product.Code,line.Product.Name,line.Product.Price,-line.Quantity,"SALE",request.Id.ToString("D"),"Venta confirmada",request.Id.ToString("D"),i);
            }
        }
        internal static void CheckTruck(Db db,string label)
        {var local=StockService.ReadLocal(db);if(local!=null&&local.Label!=label)throw new InvalidOperationException("La caja debe usar el food truck vinculado al inventario de este perfil");}
    }
}
