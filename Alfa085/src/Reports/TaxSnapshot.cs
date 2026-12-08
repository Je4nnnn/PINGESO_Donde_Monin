using System;
using DondeMonin.Alfa01.Domain;
using DondeMonin.Alfa01.Persistence;

namespace DondeMonin.Alfa04.Reports
{
    // Extension versionada independiente del esquema comercial v2; no reescribe ventas.
    public static class TaxSnapshot
    {
        internal static void Ensure(Db db)
        {
            db.Durable(); db.Exec("BEGIN IMMEDIATE");
            try
            {
                db.Exec("CREATE TABLE IF NOT EXISTS report_migrations(version INTEGER PRIMARY KEY,applied_utc TEXT NOT NULL)");
                if(db.ScalarLong("SELECT COUNT(*) FROM report_migrations")==0)
                {
                    db.Exec("CREATE TABLE report_settings(id INTEGER PRIMARY KEY CHECK(id=1),rate_bp INTEGER NOT NULL CHECK(rate_bp BETWEEN 0 AND 10000),reserve_bp INTEGER NOT NULL CHECK(reserve_bp BETWEEN 0 AND 10000),rounding TEXT NOT NULL CHECK(rounding='SALE_RATE_AWAY_FROM_ZERO'))");
                    db.Exec("INSERT INTO report_settings VALUES(1,1900,10000,'SALE_RATE_AWAY_FROM_ZERO')");
                    db.Exec("CREATE TABLE tax_products(code TEXT PRIMARY KEY REFERENCES products(code),treatment TEXT NOT NULL CHECK(treatment IN ('AFECTA','EXENTA','NO_AFECTA')),evidence TEXT NOT NULL CHECK(length(evidence)>0))");
                    db.Exec("CREATE TABLE sale_tax(sale_id TEXT NOT NULL,position INTEGER NOT NULL,treatment TEXT NOT NULL CHECK(treatment IN ('AFECTA','EXENTA','NO_AFECTA','SIN_CLASIFICAR')),rate_bp INTEGER NOT NULL CHECK(rate_bp BETWEEN 0 AND 10000),evidence TEXT NOT NULL,PRIMARY KEY(sale_id,position),FOREIGN KEY(sale_id,position) REFERENCES sale_lines(sale_id,position))");
                    db.Exec("INSERT INTO report_migrations VALUES(1,?)",DateTime.UtcNow.ToString("o"));
                }
                Validate(db); db.Exec("COMMIT");
            }
            catch {try{db.Exec("ROLLBACK");}catch{} throw;}
        }
        internal static void Validate(Db db)
        {
            if(db.ScalarLong("SELECT COUNT(*) FROM report_migrations")!=1 || db.ScalarLong("SELECT version FROM report_migrations")!=1)
                throw new InvalidOperationException("Version de reportes incompatible");
            ReadSettings(db);
            if(db.ScalarLong("SELECT COUNT(*) FROM sale_tax t LEFT JOIN sale_lines l ON l.sale_id=t.sale_id AND l.position=t.position WHERE l.sale_id IS NULL")!=0)
                throw new InvalidOperationException("Snapshot tributario inconsistente");
        }
        internal static int[] ReadSettings(Db db)
        {
            using(Statement s=db.Query("SELECT rate_bp,reserve_bp,rounding FROM report_settings WHERE id=1"))
            {
                if(!s.Row())throw new InvalidOperationException("Falta configuracion estimativa");
                int rate=checked((int)s.Long(0)),reserve=checked((int)s.Long(1));
                if(rate<0||rate>10000||reserve<0||reserve>10000||s.Text(2)!="SALE_RATE_AWAY_FROM_ZERO")throw new InvalidOperationException("Configuracion no validada");
                return new[]{rate,reserve};
            }
        }
        // Solo se invoca al crear un perfil Ficticio NUEVO. Nunca clasifica importaciones.
        public static void SeedFictional(string path)
        {
            using(Db db=new Db(path,false,false))
            {
                db.Durable();db.Exec("BEGIN IMMEDIATE");
                try
                {
                    if(db.ScalarLong("SELECT COUNT(*) FROM sales")!=0)throw new InvalidOperationException("No clasificar retrospectivamente");
                    db.Exec("INSERT INTO tax_products VALUES('TEST-A','AFECTA','EJEMPLO_FICTICIO_NO_VALIDACION_TRIBUTARIA')");
                    db.Exec("INSERT INTO tax_products VALUES('TEST-B','EXENTA','EJEMPLO_FICTICIO_NO_VALIDACION_TRIBUTARIA')");
                    db.Exec("COMMIT");
                }
                catch {try{db.Exec("ROLLBACK");}catch{} throw;}
            }
        }
        internal static void Capture(Db db,SaleRequest sale)
        {
            int rate=ReadSettings(db)[0];
            for(int i=0;i<sale.Lines.Count;i++)
            {
                string treatment="SIN_CLASIFICAR",evidence="SIN_EVIDENCIA";
                using(Statement row=db.Query("SELECT treatment,evidence FROM tax_products WHERE code=?",sale.Lines[i].Product.Code))
                    if(row.Row()){treatment=row.Text(0);evidence=row.Text(1);}
                db.Exec("INSERT INTO sale_tax VALUES(?,?,?,?,?)",sale.Id.ToString("D"),i,treatment,treatment=="AFECTA"?rate:0,evidence);
            }
        }
    }
}
