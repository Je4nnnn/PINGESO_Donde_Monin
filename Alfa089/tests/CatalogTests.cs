using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Xml.Linq;
using DondeMonin.Alfa01.Application;
using DondeMonin.Alfa01.Domain;
using DondeMonin.Alfa01.Infrastructure;
using DondeMonin.Alfa01.Persistence;
using DondeMonin.Alfa01.Recovery;
using DondeMonin.Alfa03.Catalog;

class CatalogTests
{
    static int count;
    static void Check(bool ok,string label){if(!ok)throw new Exception("FAIL "+label);count++;Console.WriteLine("PASS "+label);}
    static void Reject(Action action,string label){bool rejected=false;try{action();}catch(Exception e){if(e is IOException||e is InvalidDataException||e is InvalidOperationException||e is ArgumentException||e is FormatException||e is StorageException)rejected=true;else throw;}Check(rejected,label);}
    internal static string[] Row(string code,string price){return new[]{code,"Producto ficticio "+code,"$500",price,"$0","Departamento ficticio","0","-","20","UNIDAD"};}
    internal static void Fixture(string file,List<string[]> rows,bool numericCode,bool formula,bool badHeader,bool twoSheets)
    {
        XNamespace ns="http://schemas.openxmlformats.org/spreadsheetml/2006/main",rel="http://schemas.openxmlformats.org/officeDocument/2006/relationships",pkg="http://schemas.openxmlformats.org/package/2006/relationships";
        using(var zip=ZipFile.Open(file,ZipArchiveMode.Create))
        {
            var sheets=new XElement(ns+"sheets");var links=new XElement(pkg+"Relationships");
            for(int sheet=1;sheet<=(twoSheets?2:1);sheet++)
            {
                sheets.Add(new XElement(ns+"sheet",new XAttribute("name","Ficticia"+sheet),new XAttribute("sheetId",sheet),new XAttribute(rel+"id","r"+sheet)));
                links.Add(new XElement(pkg+"Relationship",new XAttribute("Id","r"+sheet),new XAttribute("Target","worksheets/sheet"+sheet+".xml"),new XAttribute("Type",rel.NamespaceName+"/worksheet")));
                var data=new XElement(ns+"sheetData");var all=new List<string[]>();var headers=(string[])XlsxCatalogReader.Headers.Clone();if(badHeader)headers[0]="Otra";all.Add(headers);all.AddRange(rows);
                for(int row=0;row<all.Count;row++)
                {
                    var element=new XElement(ns+"row",new XAttribute("r",row+1));
                    for(int col=0;col<10;col++)
                    {
                        bool numeric=numericCode&&row>0&&col==0;
                        var cell=new XElement(ns+"c",new XAttribute("r",((char)('A'+col)).ToString()+(row+1)),new XAttribute("t",numeric?"n":"inlineStr"));
                        if(formula&&row>0&&col==3)cell.Add(new XElement(ns+"f","1+1"));
                        if(numeric)cell.Add(new XElement(ns+"v",all[row][col]));else cell.Add(new XElement(ns+"is",new XElement(ns+"t",all[row][col])));element.Add(cell);
                    }
                    data.Add(element);
                }
                Write(zip,"xl/worksheets/sheet"+sheet+".xml",new XDocument(new XElement(ns+"worksheet",data)));
            }
            Write(zip,"xl/workbook.xml",new XDocument(new XElement(ns+"workbook",sheets)));Write(zip,"xl/_rels/workbook.xml.rels",new XDocument(links));
        }
    }
    static void Write(ZipArchive zip,string name,XDocument xml){using(var stream=zip.CreateEntry(name).Open())xml.Save(stream);}
    static string Folder(string root,string name){string path=Path.Combine(root,name);Directory.CreateDirectory(path);return path;}
    static long Rows(string path,string table){using(var db=new Db(path,true,false))return db.ScalarLong("SELECT COUNT(*) FROM "+table);}
    static int Child(string folder,string source,string stage)
    {
        ProfileData.Open(folder,false);var importer=new CatalogImporter(Path.Combine(folder,"alfa01.sqlite"));
        if(stage!="resume")importer.TestCheckpoint=delegate(string point){if(point==stage)Environment.Exit(61);};
        importer.Apply(importer.Preview(source));return stage=="resume"?0:9;
    }
    static int RunChild(string folder,string source,string stage)
    {
        var info=new ProcessStartInfo(Process.GetCurrentProcess().MainModule.FileName,"child \""+folder+"\" \""+source+"\" "+stage);info.UseShellExecute=false;info.CreateNoWindow=true;
        using(var child=Process.Start(info)){if(!child.WaitForExit(15000)){child.Kill();child.WaitForExit();throw new Exception("Timeout hijo propio importador");}return child.ExitCode;}
    }
    static int Main(string[] args)
    {
        try
        {
            if(args.Length==4&&args[0]=="child")return Child(args[1],args[2],args[3]);
            if(args.Length!=1||Directory.Exists(args[0]))throw new ArgumentException("Directorio nuevo requerido");string root=ProjectPaths.Inside(args[0]);Directory.CreateDirectory(root);
            Check(ChileanValues.Price("$1.500",false,false)==1500,"precio CLP $1.500 exacto 1500");
            Check(ChileanValues.Price("$ 1.500.000",false,false)==1500000,"miles multiples sin punto flotante");
            Check(ChileanValues.Price("1500.00",true,false)==1500,"numero XLSX decimal entero exacto");
            Reject(delegate{ChileanValues.Price("$1,500",false,false);},"precio ambiguo rechazado");Reject(delegate{ChileanValues.Price("$1.50",false,false);},"grupo de miles invalido rechazado");Reject(delegate{ChileanValues.Price("1.5",true,false);},"fraccion CLP rechazada");Reject(delegate{ChileanValues.Price("0",false,false);},"venta cero rechazada");
            Check(ChileanValues.Price("$0",false,true)==0&&ChileanValues.Price("-",false,true)==null,"cero opcional se conserva y ausente no se inventa");
            Check(ChileanValues.HistoricalQuantity("-")==null&&ChileanValues.HistoricalQuantity("-2,5")==-2.5m,"stock historico desconocido y negativo sin operar inventario");
            Check(XlsxCatalogReader.BarcodeChecksum("4006381333931")&&!XlsxCatalogReader.BarcodeChecksum("4006381333932"),"validacion GTIN no corrige identificadores");
            string migration=Path.Combine(Folder(root,"migracion_v1"),"alfa01.sqlite");
            var oldSale=new SaleRequest(Guid.NewGuid(),DateTime.UtcNow,new[]{new SaleLine(new Product("OLD","Ficticio previo",1190),1)});
            using(var db=new Db(migration,false,true))
            {
                db.Durable();db.Exec("PRAGMA application_id=1145913649");db.Exec("PRAGMA user_version=1");
                db.Exec("CREATE TABLE products(code TEXT PRIMARY KEY NOT NULL,name TEXT NOT NULL,price INTEGER NOT NULL)");
                db.Exec("CREATE TABLE sales(id TEXT PRIMARY KEY NOT NULL,fingerprint TEXT NOT NULL,created_utc TEXT NOT NULL,total INTEGER NOT NULL)");
                db.Exec("CREATE TABLE sale_lines(sale_id TEXT NOT NULL REFERENCES sales(id),position INTEGER NOT NULL,code TEXT NOT NULL,name TEXT NOT NULL,price INTEGER NOT NULL,quantity INTEGER NOT NULL,total INTEGER NOT NULL,PRIMARY KEY(sale_id,position))");
                db.Exec("INSERT INTO products VALUES(?,?,?)","OLD","Ficticio previo",1190);
                db.Exec("INSERT INTO sales VALUES(?,?,?,?)",oldSale.Id.ToString("D"),oldSale.Fingerprint,oldSale.CreatedUtc.ToString("o"),oldSale.Total);
                db.Exec("INSERT INTO sale_lines VALUES(?,?,?,?,?,?,?)",oldSale.Id.ToString("D"),0,"OLD","Ficticio previo",1190,1,1190);
            }
            CatalogSchema.TestCheckpoint=delegate(string stage){throw new IOException("Interrupcion ficticia de migracion");};
            Reject(delegate{new SaleStore(migration,false);},"fallo de migracion se propaga");CatalogSchema.TestCheckpoint=null;
            using(var db=new Db(migration,true,false))Check(db.ScalarLong("PRAGMA user_version")==1&&db.ScalarLong("SELECT COUNT(*) FROM sqlite_master WHERE name='product_details'")==0,"migracion revertida completamente conserva v1");
            var migrated=new SaleStore(migration,false);Check(migrated.Find(oldSale.Id).Fingerprint==oldSale.Fingerprint,"migracion exitosa conserva venta v1 y su snapshot");
            using(var db=new Db(migration,true,false))Check(db.ScalarLong("PRAGMA user_version")==2,"migracion v1 a v2 durable");
            string source=Path.Combine(root,"ficticio.xlsx");Fixture(source,new List<string[]>{Row("0001234567890123456789012345678901234","$1.500"),Row("002","$2.000")},false,false,false,false);
            string profile=Folder(root,"perfil"),path=Path.Combine(profile,"alfa01.sqlite");SaleStore store=ProfileData.Open(profile,false);var catalog=new ProductCatalog(path);var importer=new CatalogImporter(path);
            using(var db=new Db(path,true,false))Check(db.ScalarLong("PRAGMA user_version")==2&&db.ScalarLong("SELECT COUNT(*) FROM schema_migrations")==1,"migracion versionada v2 registrada");
            var preview=importer.Preview(source);Check(preview.Valid&&preview.Rows.Count==2&&preview.NewCount==2&&preview.Warnings.Count>0,"XLSX valido con vista previa y advertencias");
            preview.Rows[0].Product.Price=1;Check(importer.Apply(preview)==2,"importacion atomica revalida archivo y no confia en preview mutable");
            var saved=catalog.List();Check(saved.Count==2&&saved[0].Values.Price==1500&&saved[0].Values.Code.StartsWith("000"),"codigo largo TEXT y ceros iniciales conservados");
            using(var db=new Db(path,true,false))Check(db.ScalarText("SELECT typeof(code) FROM products LIMIT 1")=="text"&&db.ScalarLong("SELECT COUNT(*) FROM import_rows")==2,"codigo TEXT y trazabilidad de filas");
            Check(importer.Apply(importer.Preview(source))==0&&catalog.List().Count==2&&Rows(path,"import_batches")==1,"importacion repetida idempotente por hash");
            string unstable=Path.Combine(root,"origen_modificado.xlsx");Fixture(unstable,new List<string[]>{Row("CH1","$100")},false,false,false,false);var beforeChange=importer.Preview(unstable);
            using(var stream=new FileStream(unstable,FileMode.Append,FileAccess.Write))stream.WriteByte(0);
            Reject(delegate{importer.Apply(beforeChange);},"cambio de origen despues de preview rechazado por hash");Check(catalog.Find("CH1")==null,"origen modificado no deja producto parcial");
            var record=catalog.Find("002");string id=record.Id;record.Values.Description="Descripcion editada ficticia";record.Values.Price=3000;catalog.Save(record.Values,record.Id,record.Revision);
            Check(new ProductCatalog(path).Find("002").Values.Price==3000&&catalog.Find("002").Id==id,"edicion durable conserva ProductId");
            Reject(delegate{catalog.Save(record.Values,record.Id,record.Revision);},"revision obsoleta no pisa cambios");
            string changed=Path.Combine(root,"cambiado.xlsx");Fixture(changed,new List<string[]>{Row("002","$4.000"),Row("003","$500")},false,false,false,false);
            var changedPreview=importer.Preview(changed);Check(changedPreview.ExistingCount==1&&changedPreview.ChangedCount==1,"existentes potencialmente modificados identificados");
            Check(importer.Apply(changedPreview)==1&&catalog.Find("002").Values.Price==3000,"no sobrescribe edicion manual al importar archivo nuevo");
            foreach(string mode in new[]{"duplicado","numerico","formula","encabezado","hojas","vacio","descripcion","precio"})
            {
                string file=Path.Combine(root,mode+".xlsx");var row=Row("010","$1.500");if(mode=="vacio")row[0]="";if(mode=="descripcion")row[1]="";if(mode=="precio")row[3]="$1.50";
                var rows=new List<string[]>{row};if(mode=="duplicado")rows.Add(Row("010","$2.000"));Fixture(file,rows,mode=="numerico",mode=="formula",mode=="encabezado",mode=="hojas");
                var bad=importer.Preview(file);Check(!bad.Valid,"rechaza XLSX "+mode);Reject(delegate{importer.Apply(bad);},"no importa parcialmente "+mode);
            }
            string malformed=Path.Combine(root,"malformado.xlsx");File.WriteAllText(malformed,"NO ZIP FICTICIO");Check(!importer.Preview(malformed).Valid,"archivo malformado rechazado");
            string rollback=Path.Combine(root,"rollback.xlsx");Fixture(rollback,new List<string[]>{Row("R1","$100"),Row("R2","$200")},false,false,false,false);
            int prior=catalog.List().Count;long batches=Rows(path,"import_batches");importer.TestCheckpoint=delegate(string stage){if(stage=="after-import-row")throw new IOException("Fallo ficticio");};
            Reject(delegate{importer.Apply(importer.Preview(rollback));},"fallo entre filas de importacion");importer.TestCheckpoint=null;
            Check(catalog.List().Count==prior&&Rows(path,"import_batches")==batches&&catalog.Find("R1")==null,"rollback revierte productos departamentos lote y filas");
            catalog.TestCheckpoint=delegate(string stage){throw new IOException("Fallo ficticio al editar");};record=catalog.Find("002");record.Values.Price=7000;
            Reject(delegate{catalog.Save(record.Values,record.Id,record.Revision);},"fallo al guardar producto");catalog.TestCheckpoint=null;Check(catalog.Find("002").Values.Price==3000,"edicion fallida preserva precio");
            var live=new CatalogSalesStore(store);var checkout=new Checkout(live,new IntentJournal(profile),new ErrorLog(Path.Combine(profile,"Logs")));var product=catalog.Find("002");
            var receipt=checkout.Confirm(new[]{new SaleLine(new Product(product.Values.Code,product.Values.Description,product.Values.Price),2)});string fingerprint=receipt.Sale.Fingerprint;
            record=catalog.Find("002");record.Values.Price=3500;record.Values.Description="Descripcion posterior ficticia";record.Values.Active=false;catalog.Save(record.Values,record.Id,record.Revision);
            Check(store.Find(receipt.Sale.Id).Fingerprint==fingerprint&&store.Find(receipt.Sale.Id).Total==6000,"precio descripcion y total historicos no cambian");
            Check(live.Commit(receipt.Sale).WasAlreadyStored,"reintento UUID confirmado funciona con producto desactivado");
            Reject(delegate{live.Commit(new SaleRequest(Guid.NewGuid(),DateTime.UtcNow,receipt.Sale.Lines));},"venta nueva bloquea producto inactivo");
            Reject(delegate{live.Commit(new SaleRequest(Guid.NewGuid(),DateTime.UtcNow,new[]{new SaleLine(new Product("INEXISTENTE","Ficticio",100),1)}));},"venta bloquea codigo inexistente");
            record=catalog.Find("002");record.Values.Active=true;catalog.Save(record.Values,record.Id,record.Revision);Check(catalog.Find("002").Id==id&&store.Catalog().Count==3,"reactivacion durable conserva identidad y vuelve a Ventas");
            store.CheckIntegrity();string backup=new SqliteBackup(path).Create(Folder(root,"backup"));string restored=Path.Combine(Folder(root,"restaurado"),"alfa01.sqlite");var restoredStore=SqliteBackup.RestoreToNew(backup,restored);
            Check(new ProductCatalog(restored).Find("002").Id==id&&Rows(restored,"import_rows")==Rows(path,"import_rows")&&restoredStore.Find(receipt.Sale.Id).Fingerprint==fingerprint,"backup restore real conserva catalogo IDs trazabilidad y ventas");restoredStore.CheckIntegrity();
            foreach(string stage in new[]{"after-import-row","before-import-commit","after-import-commit"})
            {
                string folder=Folder(root,stage);ProfileData.Open(folder,false);string db=Path.Combine(folder,"alfa01.sqlite");
                Check(RunChild(folder,source,stage)==61,"interrupcion solo de proceso propio "+stage);
                Check(Rows(db,"products")== (stage=="after-import-commit"?2:0),"atomicidad de importacion tras interrupcion "+stage);
                Check(RunChild(folder,source,"resume")==0&&Rows(db,"products")==2&&Rows(db,"import_batches")==1,"proceso nuevo reintenta sin duplicar "+stage);
                new SaleStore(db,false).CheckIntegrity();
            }
            FileAttributes attrs=File.GetAttributes(path);File.SetAttributes(path,attrs|FileAttributes.ReadOnly);
            try{Reject(delegate{importer.Apply(importer.Preview(rollback));},"SQLite solo lectura no confirma importacion");}finally{File.SetAttributes(path,attrs);}
            Check(catalog.Find("R1")==null,"error SQLite conserva catalogo anterior");store.CheckIntegrity();Console.WriteLine("PASS TOTAL "+count);return 0;
        }
        catch(Exception error){Console.Error.WriteLine(error);return 1;}
    }
}
