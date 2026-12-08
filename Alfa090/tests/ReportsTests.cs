using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;
using DondeMonin.Alfa01.Domain;
using DondeMonin.Alfa01.Persistence;
using DondeMonin.Alfa01.Recovery;
using DondeMonin.Alfa04.Reports;
class ReportsTests
{
    static int count;
    static void Check(bool condition,string message){if(!condition)throw new Exception("FAIL "+message);count++;Console.WriteLine("PASS "+message);}
    static void Reject(Action action,string message){bool failed=false;try{action();}catch{failed=true;}Check(failed,message);}
    static SaleRequest Sale(DateTime utc,params SaleLine[] lines){return new SaleRequest(Guid.NewGuid(),utc,lines);}
    static SaleLine Line(string code,long price,int quantity){return new SaleLine(new Product(code,"Ficticio "+code,price),quantity);}
    static DateTime Utc(int month,int day,int hour,int minute){return new DateTime(2026,month,day,hour,minute,0,DateTimeKind.Utc);}
    static string Hash(string path){using(var file=File.OpenRead(path))using(var sha=System.Security.Cryptography.SHA256.Create())return BitConverter.ToString(sha.ComputeHash(file));}
    static int Main(string[] args)
    {
        try
        {
            if(args.Length==2&&args[0]=="--probe")
            {
                var probeReport=new SalesReports(args[1]).Query(new DateTime(2026,6,1),new DateTime(2026,6,30));
                Check(probeReport.Gross==6950&&probeReport.Sales.Count==3&&probeReport.Tax==570&&probeReport.Exempt==2380&&probeReport.Unknown==1000,"nuevo proceso recupera reporte y snapshots IVA");return 0;
            }
            string root=args[0];if(Directory.Exists(root))throw new IOException("Solo directorio nuevo");Directory.CreateDirectory(root);
            string dbPath=Path.Combine(root,"alfa01.sqlite");var store=new SaleStore(dbPath,true,true);TaxSnapshot.SeedFictional(dbPath);var service=new SalesReports(dbPath);
            var start=new DateTime(2026,6,1);var end=new DateTime(2026,6,30);
            var empty=service.Query(start,end);Check(empty.Sales.Count==0&&empty.Gross==0&&empty.Tax==0,"reporte sin ventas");
            Reject(delegate{service.Query(end,start);},"rechaza rango invertido");Reject(delegate{service.Query(new DateTime(1999,1,1),end);},"rechaza fechas fuera del presupuesto");
            var previous=Sale(Utc(6,1,3,59),Line("TEST-A",1190,1));store.Commit(previous);
            var a=Sale(Utc(6,1,4,0),Line("TEST-A",1190,1));store.Commit(a);
            var b=Sale(Utc(6,15,16,0),Line("TEST-A",1190,1),Line("TEST-B",2380,1));store.Commit(b);
            var c=Sale(Utc(7,1,3,59),Line("TEST-C",1000,1));store.Commit(c);
            var next=Sale(Utc(7,1,4,0),Line("TEST-A",1190,1));store.Commit(next);
            string before=Hash(dbPath);var report=service.Query(start,end);
            Check(report.Sales.Count==3&&report.Gross==5760,"mes Chile excluye fronteras UTC del mes vecino");
            Check(report.Taxable==2380&&report.Net==2000&&report.Tax==380,"bruto afecto neto IVA separados");
            Check(report.Exempt==2380&&report.Unknown==1000&&report.Reserve==380,"exento desconocido reserva y pagadero no se confunden");
            Check(report.TaxableSales==2&&report.ExemptSales==1&&report.UnknownSales==1,"conteos mixtos explicitos");
            Check(service.Query(start,start).Gross==1190&&service.Query(end,end).Gross==1000,"limites inclusivos dia Chile");
            Check(service.Query(new DateTime(2026,5,31),new DateTime(2026,5,31)).Gross==1190,"antes de medianoche pertenece a mayo");
            Check(service.Query(new DateTime(2026,7,1),new DateTime(2026,7,1)).Gross==1190,"despues medianoche pertenece a julio");
            Check(report.Products.Count==3&&report.Products.Find(delegate(ProductTotal p){return p.Code=="TEST-A";}).Quantity==2,"totales por producto desde lineas historicas");
            Check(Hash(dbPath)==before,"consultas no alteran bytes de base confirmada");
            using(var db=new Db(dbPath,false,false)){db.Exec("UPDATE products SET price=9999,name='Precio actual distinto' WHERE code='TEST-A'");db.Exec("UPDATE tax_products SET treatment='EXENTA' WHERE code='TEST-A'");db.Exec("UPDATE report_settings SET rate_bp=1000,reserve_bp=5000 WHERE id=1");}
            report=service.Query(start,end);Check(report.Tax==380&&report.Taxable==2380&&report.Products.Find(delegate(ProductTotal p){return p.Code=="TEST-A";}).Price==1190,"precio descripcion clasificacion y tasa historicos inmutables por consulta");
            Check(report.Reserve==190&&report.ConfiguredRate==1000,"reserva configurada se declara como escenario del periodo");
            Check(store.Commit(b).WasAlreadyStored&&service.Query(start,end).Gross==5760,"reintento UUID no duplica reportes ni cambia snapshot");
            string csv=Path.Combine(root,"detalle.csv");SalesReports.Export(report,csv);string text=File.ReadAllText(csv);
            Check(text.Split(new[]{'\n'},StringSplitOptions.RemoveEmptyEntries).Length==5&&text.Contains("AFECTA")&&text.Contains("1900"),"CSV exporta todas las lineas con tasa historica");
            Reject(delegate{SalesReports.Export(report,csv);},"CSV no sobrescribe evidencia");
            var special=Sale(Utc(8,1,16,0),new SaleLine(new Product("001234567890123456789","=FICT;\"texto\"\nlinea",119),1));store.Commit(special);
            string specialCsv=Path.Combine(root,"texto.csv");SalesReports.Export(service.Query(new DateTime(2026,8,1),new DateTime(2026,8,1)),specialCsv);text=File.ReadAllText(specialCsv);
            Check(text.Contains("'001234567890123456789")&&text.Contains("'=FICT;\"\"texto\"\"")&&text.Contains("\nlinea"),"CSV protege codigos largos ceros formulas comillas y saltos");
            Check(SalesReports.IncludedTax(1190,1900)==190&&SalesReports.IncludedTax(1,10000)==1,"calculo decimal y AwayFromZero explicitos");
            Reject(delegate{SalesReports.IncludedTax(1,-1);},"rechaza tasa invalida");
            using(var db=new Db(dbPath,false,false)){db.Exec("UPDATE tax_products SET treatment='AFECTA' WHERE code='TEST-A'");db.Exec("UPDATE report_settings SET rate_bp=1900,reserve_bp=10000 WHERE id=1");}
            var rounding=Sale(Utc(8,2,16,0),Line("TEST-A",3,1),Line("TEST-A",3,1));store.Commit(rounding);
            Check(service.Query(new DateTime(2026,8,2),new DateTime(2026,8,2)).Tax==1,"redondea por venta y tasa no cada linea");
            var failed=Sale(Utc(8,3,16,0),Line("TEST-A",1190,1));store.TestCheckpoint=delegate(string stage){if(stage=="before-commit")throw new IOException("Fallo ficticio");};
            Reject(delegate{store.Commit(failed);},"interrupcion antes commit visible");store.TestCheckpoint=null;
            using(var db=new Db(dbPath,true,false))Check(db.ScalarLong("SELECT COUNT(*) FROM sale_tax WHERE sale_id=?",failed.Id.ToString("D"))==0&&store.Find(failed.Id)==null,"rollback atomico venta lineas y snapshot tributario");
            store.TestCheckpoint=delegate(string stage){if(stage=="after-commit")throw new IOException("Respuesta perdida ficticia");};Reject(delegate{store.Commit(failed);},"interrupcion despues commit visible");store.TestCheckpoint=null;
            Check(store.Commit(failed).WasAlreadyStored&&service.Query(new DateTime(2026,8,3),new DateTime(2026,8,3)).Tax==190,"recupera commit con mismo UUID y snapshot unico");
            // Venta anterior al esquema de reportes: NO se le inventa afectacion.
            using(var db=new Db(dbPath,false,false)){db.Exec("DELETE FROM sale_tax WHERE sale_id=?",a.Id.ToString("D"));}
            Check(service.Query(start,start).Unknown==1190&&service.Query(start,start).Tax==0,"historico sin metadata queda desconocido");
            // Este cambio simula solo un historico ficticio aislado, no un procedimiento operativo.
            var restoredHistorical=service.Query(start,end);Check(restoredHistorical.Gross==5760&&restoredHistorical.Tax==190,"historico sin metadata no desaparece del reporte");
            // DST: 23h/25h se resuelven desde UTC, sin convertir una medianoche invalida.
            Check(SalesReports.BusinessZone.IsInvalidTime(new DateTime(2026,9,6,0,30,0)),"zona Windows identifica salto chileno de medianoche");
            var dst=Sale(Utc(9,6,4,0),Line("TEST-C",1000,1));store.Commit(dst);
            Check(service.Query(new DateTime(2026,9,6),new DateTime(2026,9,6)).Gross==1000,"dia con medianoche inexistente consultable");
            foreach(int hour in new[]{2,3})store.Commit(Sale(new DateTime(2026,4,5,hour,30,0,DateTimeKind.Utc),Line("TEST-C",1000,1)));
            var repeated=service.Query(new DateTime(2026,4,4),new DateTime(2026,4,4));
            Check(repeated.Sales.Count==2&&repeated.Gross==2000&&repeated.Sales[0].Local.Offset!=repeated.Sales[1].Local.Offset,"hora repetida DST conserva ambas ventas y offsets sin duplicarlas");
            store.Commit(Sale(Utc(11,1,16,0),Line("TEST-A",1000000000,119)));
            var large=service.Query(new DateTime(2026,11,1),new DateTime(2026,11,1));
            Check(large.Gross==119000000000L&&large.Tax==19000000000L,"totales grandes CLP sin punto flotante ni overflow");
            Reject(delegate{SalesReports.Export(report,Path.Combine(Path.GetPathRoot(root),"fuera-proyecto.csv"));},"CSV rechaza destinos fuera del proyecto");
            using(var locked=new Db(dbPath,false,false))
            {
                locked.Exec("BEGIN EXCLUSIVE");Reject(delegate{service.Query(start,end);},"error consulta SQLite BUSY no se oculta");locked.Exec("ROLLBACK");
            }
            Check(service.Query(start,end).Gross==5760,"consulta recuperable despues de SQLite BUSY");
            var writer=Task.Run(delegate{for(int i=0;i<30;i++)store.Commit(Sale(Utc(10,1,16,0),Line("TEST-C",1000,1)));});
            for(int i=0;i<20;i++){var concurrent=service.Query(new DateTime(2026,10,1),new DateTime(2026,10,1));if(concurrent.Gross!=concurrent.Sales.Count*1000L)throw new Exception("Snapshot parcial concurrente");}writer.GetAwaiter().GetResult();
            Check(service.Query(new DateTime(2026,10,1),new DateTime(2026,10,1)).Sales.Count==30,"consultas concurrentes con ventas atomicas");
            string backup=new SqliteBackup(dbPath).Create(Path.Combine(root,"Respaldos"));string restored=Path.Combine(root,"restaurada.sqlite");SqliteBackup.RestoreToNew(backup,restored).CheckIntegrity();
            var backupReport=new SalesReports(restored).Query(start,end);Check(backupReport.Gross==5760&&backupReport.Tax==190,"restauracion real conserva reportes y snapshots tributarios");
            // Ensaya migracion aditiva sobre una copia ficticia sin tocar ventas.
            string migration=Path.Combine(root,"migracion.sqlite");File.Copy(restored,migration);
            using(var db=new Db(migration,false,false)){db.Exec("DROP TABLE sale_tax");db.Exec("DROP TABLE tax_products");db.Exec("DROP TABLE report_settings");db.Exec("DROP TABLE report_migrations");db.Exec("CREATE TABLE tax_products(conflicto TEXT)");}
            Reject(delegate{new SaleStore(migration,false);},"conflicto de migracion se informa sin regenerar base");
            using(var db=new Db(migration,false,false))
            {
                Check(db.ScalarLong("SELECT COUNT(*) FROM sqlite_master WHERE name IN ('report_settings','report_migrations')")==0&&db.ScalarLong("SELECT COUNT(*) FROM sales")>0,"rollback migracion sin extension parcial ni perdida de ventas");
                db.Exec("DROP TABLE tax_products");
            }
            new SaleStore(migration,false).CheckIntegrity();
            var migrated=new SalesReports(migration).Query(start,end);
            Check(migrated.Gross==5760&&migrated.Unknown==5760&&migrated.Tax==0,"migracion v2 preserva importes historicos sin inventar clasificacion");
            // Nuevo proceso sobre otro conjunto ficticio de cantidades esperadas conocido.
            string probeDb=Path.Combine(root,"reinicio.sqlite");var probeStore=new SaleStore(probeDb,true);TaxSnapshot.SeedFictional(probeDb);
            probeStore.Commit(Sale(Utc(6,15,16,0),Line("TEST-A",1190,1)));probeStore.Commit(Sale(Utc(6,15,16,1),Line("TEST-A",2380,1),Line("TEST-B",2380,1)));probeStore.Commit(Sale(Utc(6,15,16,2),Line("TEST-C",1000,1)));
            var info=new ProcessStartInfo(Process.GetCurrentProcess().MainModule.FileName,"--probe \""+probeDb+"\""){UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true};
            using(var child=Process.Start(info)){var output=child.StandardOutput.ReadToEndAsync();var error=child.StandardError.ReadToEndAsync();if(!child.WaitForExit(15000)){child.Kill();throw new Exception("Timeout hijo propio");}Console.Write(output.Result);Console.Error.Write(error.Result);Check(child.ExitCode==0,"reapertura en proceso propio nuevo");}
            byte[] bytesBeforeQueries=File.ReadAllBytes(dbPath);var watch=Stopwatch.StartNew();
            for(int i=0;i<20;i++){var left=service.Query(start,end);var right=service.Query(start,end);Check(left.Gross==right.Gross&&left.Sales.Count==right.Sales.Count,"Reportes e IVA misma fuente confirmada lectura "+i);}
            watch.Stop();Check(Convert.ToBase64String(bytesBeforeQueries)==Convert.ToBase64String(File.ReadAllBytes(dbPath)),"consultar no cambia bytes SQLite ni ventas");
            Console.WriteLine("METRICA_40_CONSULTAS_MS="+watch.ElapsedMilliseconds);
            store.CheckIntegrity();Check(true,"integrity_check y foreign_key_check finales");Console.WriteLine("PASS TOTAL "+count);return 0;
        }
        catch(Exception error){Console.Error.WriteLine(error);return 1;}
    }
}
