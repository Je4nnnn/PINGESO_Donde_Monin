using System;
using System.Collections.Generic;
using System.IO;
using DondeMonin.Alfa01.Domain;
using DondeMonin.Alfa01.Infrastructure;
using DondeMonin.Alfa01.Persistence;

namespace DondeMonin.Alfa03.Catalog
{
    public sealed class ProductEdit
    {
        public string Code, Description, Department, SaleType;
        public long Price;
        public long? Cost, Wholesale;
        public bool Active=true;
        public void Validate()
        {
            new Product(Code,Description,Price);
            if(Code!=Code.Trim() || String.IsNullOrWhiteSpace(SaleType) || SaleType.Length>80 || (Department!=null&&Department.Length>120)) throw new ArgumentException("Campos de producto invalidos");
            if(Cost.HasValue&&(Cost.Value<0||Cost.Value>1000000000) || Wholesale.HasValue&&(Wholesale.Value<0||Wholesale.Value>1000000000)) throw new ArgumentException("Precio opcional fuera de limites");
        }
    }
    public sealed class ProductRecord
    {
        public string Id, CreatedUtc, ModifiedUtc;
        public int Revision;
        public ProductEdit Values;
    }
    public sealed class ProductCatalog
    {
        readonly string path;
        internal Action<string> TestCheckpoint=null;
        public ProductCatalog(string path) { this.path=ProjectPaths.Inside(path); }
        internal static object Nullable(long? value) { return value.HasValue?(object)value.Value:DBNull.Value; }
        internal static string Department(Db db,string name)
        {
            if(String.IsNullOrWhiteSpace(name)) return null;
            using(Statement rows=db.Query("SELECT id FROM departments WHERE name=?",name)) if(rows.Row()) return rows.Text(0);
            string id=Guid.NewGuid().ToString("D"); db.Exec("INSERT INTO departments VALUES(?,?)",id,name); return id;
        }
        internal static ProductRecord Read(Db db,string code)
        {
            using(Statement row=db.Query("SELECT d.product_id,p.code,p.name,p.price,d.cost,d.wholesale,COALESCE(t.name,''),d.sale_type,d.active,d.created_utc,d.modified_utc,d.revision FROM products p JOIN product_details d ON p.code=d.code LEFT JOIN departments t ON t.id=d.department_id WHERE p.code=? COLLATE NOCASE",code))
            {
                if(!row.Row()) return null;
                return new ProductRecord {Id=row.Text(0),Values=new ProductEdit {Code=row.Text(1),Description=row.Text(2),Price=row.Long(3),Cost=row.IsNull(4)?(long?)null:row.Long(4),Wholesale=row.IsNull(5)?(long?)null:row.Long(5),Department=row.Text(6),SaleType=row.Text(7),Active=row.Long(8)==1},CreatedUtc=row.Text(9),ModifiedUtc=row.Text(10),Revision=checked((int)row.Long(11))};
            }
        }
        public ProductRecord Find(string code) { using(Db db=new Db(path,true,false)) return Read(db,code); }
        public IList<ProductRecord> List()
        {
            var codes=new List<string>(); var result=new List<ProductRecord>();
            using(Db db=new Db(path,true,false))
            {
                db.Exec("BEGIN");
                try { using(Statement rows=db.Query("SELECT code FROM products ORDER BY code")) while(rows.Row()) codes.Add(rows.Text(0)); foreach(string code in codes) result.Add(Read(db,code)); db.Exec("COMMIT"); }
                catch { try {db.Exec("ROLLBACK");}catch{} throw; }
            }
            return result.AsReadOnly();
        }
        internal static string Insert(Db db,ProductEdit edit)
        {
            edit.Validate(); string id=Guid.NewGuid().ToString("D"),utc=DateTime.UtcNow.ToString("o");
            string department=Department(db,edit.Department);
            db.Exec("INSERT INTO products(code,name,price) VALUES(?,?,?)",edit.Code,edit.Description,edit.Price);
            db.Exec("INSERT INTO product_details VALUES(?,?,?,?,?,?,?,?,?,1)",id,edit.Code,Nullable(edit.Cost),Nullable(edit.Wholesale),(object)department??DBNull.Value,edit.SaleType,edit.Active?1:0,utc,utc);
            DondeMonin.Alfa08.Sync.OperationEvents.Product(db,edit.Code);
            return id;
        }
        public string Save(ProductEdit edit,string id,int expectedRevision)
        {
            edit.Validate();
            using(Db db=new Db(path,false,false))
            {
                db.Durable(); db.Exec("BEGIN IMMEDIATE");
                try
                {
                    DondeMonin.Alfa07.Admin.Access.Demand(db,path,"CATALOG");
                    if(id==null) id=Insert(db,edit);
                    else
                    {
                        ProductRecord previous=Read(db,edit.Code);
                        if(previous==null || previous.Id!=id || previous.Revision!=expectedRevision) throw new InvalidOperationException("Producto modificado por otra operacion; recargar");
                        string department=Department(db,edit.Department);
                        db.Exec("UPDATE product_details SET cost=?,wholesale=?,department_id=?,sale_type=?,active=?,modified_utc=?,revision=revision+1 WHERE product_id=? AND revision=?",Nullable(edit.Cost),Nullable(edit.Wholesale),(object)department??DBNull.Value,edit.SaleType,edit.Active?1:0,DateTime.UtcNow.ToString("o"),id,expectedRevision);
                        if(db.ScalarLong("SELECT changes()")!=1) throw new InvalidOperationException("Revision obsoleta");
                        db.Exec("UPDATE products SET name=?,price=? WHERE code=?",edit.Description,edit.Price,edit.Code);
                        DondeMonin.Alfa08.Sync.OperationEvents.Product(db,edit.Code);
                    }
                    DondeMonin.Alfa07.Admin.Access.Audit(db,path,"CATALOG",id);
                    if(TestCheckpoint!=null) TestCheckpoint("before-product-commit");
                    db.Exec("COMMIT"); return id;
                }
                catch {try {db.Exec("ROLLBACK");}catch{} throw;}
            }
        }
        public string HistoricalStock(string id)
        {
            using(Db db=new Db(path,true,false)) using(Statement row=db.Query("SELECT r.stock_raw,r.min_raw,r.max_raw,b.imported_utc FROM import_rows r JOIN import_batches b ON b.id=r.batch_id WHERE r.product_id=? ORDER BY b.rowid DESC LIMIT 1",id))
                return row.Row()?"Exportado: existencia "+row.Text(0)+"; minimo "+row.Text(1)+"; maximo "+row.Text(2)+". Foto historica, NO stock actual. Importado "+row.Text(3):"Sin datos historicos de existencias.";
        }
    }
    public sealed class CatalogSalesStore : ISaleStore
    {
        readonly SaleStore inner;
        public CatalogSalesStore(SaleStore inner) { this.inner=inner; }
        public SaleReceipt Commit(SaleRequest sale) {return inner.CommitLive(sale);}
        public SaleRequest Find(Guid id) {return inner.Find(id);}
        public IList<Product> Catalog() {return inner.Catalog();}
        public IList<SaleRequest> Recent(int limit) {return inner.Recent(limit);}
    }
}
