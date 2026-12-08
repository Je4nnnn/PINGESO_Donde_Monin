using System;
using DondeMonin.Alfa01.Persistence;

namespace DondeMonin.Alfa03.Catalog
{
    internal static class CatalogSchema
    {
        internal static Action<string> TestCheckpoint = null;
        internal static void Ensure(Db db)
        {
            if(db.ScalarLong("PRAGMA user_version") == 2) return;
            db.Durable(); db.Exec("BEGIN IMMEDIATE");
            try
            {
                db.Exec("CREATE TABLE schema_migrations(version INTEGER PRIMARY KEY,applied_utc TEXT NOT NULL)");
                db.Exec("CREATE TABLE departments(id TEXT PRIMARY KEY NOT NULL,name TEXT UNIQUE NOT NULL CHECK(length(name) BETWEEN 1 AND 120))");
                db.Exec("CREATE TABLE product_details(product_id TEXT PRIMARY KEY NOT NULL,code TEXT COLLATE NOCASE UNIQUE NOT NULL REFERENCES products(code),cost INTEGER CHECK(cost IS NULL OR (typeof(cost)='integer' AND cost BETWEEN 0 AND 1000000000)),wholesale INTEGER CHECK(wholesale IS NULL OR (typeof(wholesale)='integer' AND wholesale BETWEEN 0 AND 1000000000)),department_id TEXT REFERENCES departments(id),sale_type TEXT NOT NULL CHECK(length(sale_type) BETWEEN 1 AND 80),active INTEGER NOT NULL CHECK(active IN (0,1)),created_utc TEXT NOT NULL,modified_utc TEXT NOT NULL,revision INTEGER NOT NULL CHECK(revision>0))");
                db.Exec("CREATE TRIGGER immutable_product_identity BEFORE UPDATE OF product_id,code,created_utc ON product_details BEGIN SELECT RAISE(ABORT,'immutable identity'); END");
                db.Exec("CREATE TRIGGER preserve_products BEFORE DELETE ON products BEGIN SELECT RAISE(ABORT,'deactivate only'); END");
                db.Exec("CREATE TRIGGER preserve_product_details BEFORE DELETE ON product_details BEGIN SELECT RAISE(ABORT,'deactivate only'); END");
                db.Exec("CREATE TRIGGER immutable_product_code BEFORE UPDATE OF code ON products BEGIN SELECT RAISE(ABORT,'immutable code'); END");
                db.Exec("CREATE TABLE import_batches(id TEXT PRIMARY KEY NOT NULL,source_hash TEXT UNIQUE NOT NULL,source_name TEXT NOT NULL,imported_utc TEXT NOT NULL,row_count INTEGER NOT NULL,new_count INTEGER NOT NULL,existing_count INTEGER NOT NULL,policy TEXT NOT NULL)");
                db.Exec("CREATE TABLE import_rows(batch_id TEXT NOT NULL REFERENCES import_batches(id),sheet TEXT NOT NULL,row_number INTEGER NOT NULL,product_id TEXT NOT NULL REFERENCES product_details(product_id),source_fingerprint TEXT NOT NULL,stock_raw TEXT NOT NULL,min_raw TEXT NOT NULL,max_raw TEXT NOT NULL,PRIMARY KEY(batch_id,sheet,row_number))");
                var codes = new System.Collections.Generic.List<string>();
                using(Statement rows=db.Query("SELECT code FROM products")) while(rows.Row()) codes.Add(rows.Text(0));
                string utc=DateTime.UtcNow.ToString("o");
                foreach(string code in codes) db.Exec("INSERT INTO product_details VALUES(?,?,NULL,NULL,NULL,?,1,?,?,1)",Guid.NewGuid().ToString("D"),code,"UNIDAD",utc,utc);
                db.Exec("INSERT INTO schema_migrations VALUES(2,?)",utc);
                db.Exec("PRAGMA user_version=2");
                if(TestCheckpoint!=null) TestCheckpoint("before-migration-commit");
                db.Exec("COMMIT");
            }
            catch { try { db.Exec("ROLLBACK"); } catch {} throw; }
        }
        internal static void Validate(Db db)
        {
            if(db.ScalarLong("SELECT COUNT(*) FROM schema_migrations WHERE version=2")!=1 || db.ScalarLong("SELECT COUNT(*) FROM products p LEFT JOIN product_details d ON p.code=d.code WHERE d.product_id IS NULL")!=0)
                throw new System.IO.InvalidDataException("Catalogo v2 incompleto");
        }
    }
}
