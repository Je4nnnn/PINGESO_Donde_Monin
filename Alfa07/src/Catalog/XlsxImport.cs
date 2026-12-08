using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;
using DondeMonin.Alfa01.Persistence;

namespace DondeMonin.Alfa03.Catalog
{
    public sealed class ImportRow
    {
        public string Sheet, Stock, Minimum, Maximum;
        public int Number;
        public ProductEdit Product;
        public string Fingerprint
        {
            get { using(var stream=new MemoryStream()) { using(var writer=new BinaryWriter(stream,Encoding.UTF8)) { writer.Write(Product.Code);writer.Write(Product.Description);writer.Write(Product.Price);writer.Write(Product.Cost.HasValue);if(Product.Cost.HasValue)writer.Write(Product.Cost.Value);writer.Write(Product.Wholesale.HasValue);if(Product.Wholesale.HasValue)writer.Write(Product.Wholesale.Value);writer.Write(Product.Department??"");writer.Write(Product.SaleType);writer.Write(Product.Active);writer.Flush();using(var hash=SHA256.Create())return BitConverter.ToString(hash.ComputeHash(stream.ToArray())).Replace("-",""); } } }
        }
    }
    public sealed class ImportPreview
    {
        public string SourcePath, SourceName, Hash;
        public readonly List<ImportRow> Rows=new List<ImportRow>();
        public readonly List<string> Errors=new List<string>(), Warnings=new List<string>();
        public readonly List<string> Sheets=new List<string>();
        public int NewCount, ExistingCount, ChangedCount;
        public bool AlreadyImported;
        public bool Valid { get {return Errors.Count==0 && Rows.Count>0;} }
    }
    public static class ChileanValues
    {
        public static long? Price(string text,bool numeric,bool optional)
        {
            text=(text??"").Trim();
            if(optional&&(text==""||text=="-"))return null;
            string digits=text;
            if(numeric) { if(!Regex.IsMatch(text,@"\A[0-9]+(?:\.0+)?\z")) throw new FormatException("Numero XLSX debe ser entero exacto"); digits=text.Split('.')[0]; }
            else
            {
                if(text.StartsWith("$",StringComparison.Ordinal))text=text.Substring(1).Trim();
                if(!Regex.IsMatch(text,@"\A(?:[0-9]+|[1-9][0-9]{0,2}(?:\.[0-9]{3})+)\z"))throw new FormatException("Precio CLP ambiguo");
                digits=text.Replace(".","");
            }
            long value;
            if(!Int64.TryParse(digits,NumberStyles.None,CultureInfo.InvariantCulture,out value)||value>1000000000 || (!optional&&value==0))throw new FormatException("Precio fuera de limites");
            return value;
        }
        public static decimal? HistoricalQuantity(string text)
        {
            text=(text??"").Trim();if(text==""||text=="-")return null;
            if(!Regex.IsMatch(text,@"\A-?[0-9]+(?:[,.][0-9]+)?\z"))throw new FormatException("Existencia historica ambigua");
            decimal value;if(!Decimal.TryParse(text.Replace(',','.'),NumberStyles.AllowLeadingSign|NumberStyles.AllowDecimalPoint,CultureInfo.InvariantCulture,out value))throw new FormatException("Existencia fuera de rango");return value;
        }
    }
    public static class XlsxCatalogReader
    {
        static readonly XNamespace Main="http://schemas.openxmlformats.org/spreadsheetml/2006/main";
        static readonly XNamespace Rel="http://schemas.openxmlformats.org/officeDocument/2006/relationships";
        public static readonly string[] Headers={"Código","Producto","P. Costo","P. Venta","P. Mayoreo","Departamento","Existencia","Inv. Mínimo","Inv. Máximo","Tipo de Venta"};
        sealed class Cell {internal string Text;internal bool Numeric;}
        static XDocument Xml(ZipArchive zip,string name)
        {
            ZipArchiveEntry entry=zip.GetEntry(name);if(entry==null||entry.Length>8000000)throw new InvalidDataException("Parte XML ausente o excesiva");
            var settings=new XmlReaderSettings {DtdProcessing=DtdProcessing.Prohibit,XmlResolver=null,MaxCharactersInDocument=8000000};
            using(Stream stream=entry.Open())using(XmlReader reader=XmlReader.Create(stream,settings))return XDocument.Load(reader);
        }
        public static string FileHash(string path)
        {using(var file=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.Read))using(var hash=SHA256.Create())return BitConverter.ToString(hash.ComputeHash(file)).Replace("-","");}
        public static ImportPreview Read(string path)
        {
            var preview=new ImportPreview {SourcePath=Path.GetFullPath(path),SourceName=Path.GetFileName(path)};
            try
            {
                if(preview.SourcePath.StartsWith(@"\\",StringComparison.Ordinal)||!String.Equals(Path.GetExtension(path),".xlsx",StringComparison.OrdinalIgnoreCase))throw new InvalidDataException("Se requiere XLSX local");
                using(var file=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.Read))
                {
                    if(file.Length>10000000)throw new InvalidDataException("Archivo excesivo");
                    using(var hash=SHA256.Create()) preview.Hash=BitConverter.ToString(hash.ComputeHash(file)).Replace("-","");file.Position=0;
                    using(var zip=new ZipArchive(file,ZipArchiveMode.Read,true))
                    {
                        long total=0;var entries=new HashSet<string>(StringComparer.Ordinal);
                        foreach(var entry in zip.Entries){total+=entry.Length;if(!entries.Add(entry.FullName)||entry.Length>8000000||total>32000000||entries.Count>200)throw new InvalidDataException("Paquete excesivo o ambiguo");}
                        var strings=new List<string>();
                        if(zip.GetEntry("xl/sharedStrings.xml")!=null) foreach(var si in Xml(zip,"xl/sharedStrings.xml").Root.Elements(Main+"si"))
                        {var text=new StringBuilder();foreach(var t in si.Descendants(Main+"t"))text.Append(t.Value);strings.Add(text.ToString());if(strings.Count>50000)throw new InvalidDataException("Tabla de strings excesiva");}
                        var relationships=new Dictionary<string,string>();
                        foreach(var relationship in Xml(zip,"xl/_rels/workbook.xml.rels").Root.Elements())
                        {
                            if((string)relationship.Attribute("TargetMode")=="External")throw new InvalidDataException("Relaciones externas no admitidas");
                            string target=(string)relationship.Attribute("Target");
                            if(target==null||target.Contains("..")||target.Contains(":")||target.Contains("\\"))throw new InvalidDataException("Ruta de hoja insegura");
                            relationships.Add((string)relationship.Attribute("Id"),target.StartsWith("/",StringComparison.Ordinal)?target.TrimStart('/'):("xl/"+target));
                        }
                        var codes=new HashSet<string>(StringComparer.OrdinalIgnoreCase);int sheetCount=0;
                        foreach(var sheet in Xml(zip,"xl/workbook.xml").Root.Element(Main+"sheets").Elements(Main+"sheet"))
                        {
                            if(++sheetCount>16)throw new InvalidDataException("Demasiadas hojas");
                            string name=(string)sheet.Attribute("name"),target;
                            if(!relationships.TryGetValue((string)sheet.Attribute(Rel+"id"),out target))throw new InvalidDataException("Relacion de hoja ausente");
                            preview.Sheets.Add(name);bool header=false;var rowNumbers=new HashSet<int>();
                            foreach(var row in Xml(zip,target).Root.Element(Main+"sheetData").Elements(Main+"row"))
                            {
                                int number=Int32.Parse((string)row.Attribute("r"),CultureInfo.InvariantCulture);if(number<1||!rowNumbers.Add(number))throw new InvalidDataException("Fila repetida o invalida");
                                var cells=new Cell[10];bool populated=false;
                                foreach(var cell in row.Elements(Main+"c"))
                                {
                                    string address=(string)cell.Attribute("r");Match match=Regex.Match(address??"",@"\A([A-Z]+)([0-9]+)\z");
                                    if(!match.Success||match.Groups[2].Value!=number.ToString(CultureInfo.InvariantCulture))throw new InvalidDataException("Referencia de celda invalida");
                                    int col=0;foreach(char c in match.Groups[1].Value)col=checked(col*26+c-'A'+1);
                                    string type=(string)cell.Attribute("t"),value=cell.Element(Main+"v")==null?"":cell.Element(Main+"v").Value;
                                    if(cell.Element(Main+"f")!=null)throw new InvalidDataException("Formulas no admitidas");
                                    if(type=="s"){int index=Int32.Parse(value,CultureInfo.InvariantCulture);if(index<0||index>=strings.Count)throw new InvalidDataException("String fuera de tabla");value=strings[index];}
                                    else if(type=="inlineStr"){var text=new StringBuilder();foreach(var t in cell.Descendants(Main+"t"))text.Append(t.Value);value=text.ToString();}
                                    else if(type!=null&&type!="n")throw new InvalidDataException("Tipo de celda no admitido");
                                    if(!String.IsNullOrWhiteSpace(value))populated=true;
                                    if(col>10){if(!String.IsNullOrWhiteSpace(value))throw new InvalidDataException("Columnas adicionales no admitidas");continue;}
                                    if(col<1||cells[col-1]!=null)throw new InvalidDataException("Celda duplicada");cells[col-1]=new Cell {Text=value,Numeric=type==null||type=="n"};
                                }
                                if(!populated)continue;
                                if(!header)
                                {
                                    for(int i=0;i<10;i++)if(cells[i]==null||cells[i].Text.Trim().Normalize()!=Headers[i])throw new InvalidDataException("Encabezados no coinciden");header=true;continue;
                                }
                                if(preview.Rows.Count>=10000)throw new InvalidDataException("Demasiadas filas");
                                string location="Hoja "+sheetCount+", fila "+number;
                                try
                                {
                                    for(int i=0;i<10;i++)if(cells[i]==null)cells[i]=new Cell {Text="",Numeric=false};
                                    if(cells[0].Numeric)throw new FormatException("Codigo numerico XLSX: convertir a texto y verificar contra origen");
                                    var edit=new ProductEdit {Code=cells[0].Text,Description=cells[1].Text,Cost=ChileanValues.Price(cells[2].Text,cells[2].Numeric,true),Price=ChileanValues.Price(cells[3].Text,cells[3].Numeric,false).Value,Wholesale=ChileanValues.Price(cells[4].Text,cells[4].Numeric,true),Department=cells[5].Text,SaleType=cells[9].Text};
                                    edit.Validate();if(String.IsNullOrWhiteSpace(edit.Department))throw new FormatException("Departamento obligatorio");
                                    if(!codes.Add(edit.Code))throw new FormatException("Codigo duplicado en archivo (incluye hojas)");
                                    for(int i=6;i<=8;i++){decimal? stock=ChileanValues.HistoricalQuantity(cells[i].Text);if(!stock.HasValue)preview.Warnings.Add(location+": valor historico desconocido en columna "+(i+1));else if(stock.Value<0)preview.Warnings.Add(location+": existencia historica negativa; no operativa");}
                                    if(edit.Wholesale==0)preview.Warnings.Add(location+": mayoreo cero conservado como dato, no precio de venta");
                                    if(edit.SaleType!="UNIDAD")preview.Warnings.Add(location+": tipo de venta sin operacion validada; no se agrega a Ventas");
                                    if(Regex.IsMatch(edit.Code,@"\A[0-9]{8,14}\z")&&!BarcodeChecksum(edit.Code))preview.Warnings.Add(location+": codigo numerico largo sin checksum GTIN valido; conservar como identificador, no corregir");
                                    preview.Rows.Add(new ImportRow {Sheet=name,Number=number,Product=edit,Stock=cells[6].Text,Minimum=cells[7].Text,Maximum=cells[8].Text});
                                }
                                catch(Exception e){if(!(e is FormatException||e is ArgumentException||e is OverflowException))throw;preview.Errors.Add(location+": "+e.Message);}
                            }
                            if(!header)preview.Errors.Add("Hoja "+sheetCount+": sin encabezado valido");
                        }
                        if(sheetCount==0||preview.Rows.Count==0)preview.Errors.Add("Sin productos validos");
                    }
                }
            }
            catch(Exception e){if(!(e is IOException||e is InvalidDataException||e is XmlException||e is FormatException||e is ArgumentException||e is OverflowException||e is NullReferenceException||e is KeyNotFoundException))throw;preview.Errors.Add("Archivo rechazado: "+e.GetType().Name+"; estructura no admitida o malformada");}
            return preview;
        }
        public static bool BarcodeChecksum(string code)
        {if(!Regex.IsMatch(code??"",@"\A(?:[0-9]{8}|[0-9]{12}|[0-9]{13}|[0-9]{14})\z"))return false;int sum=0,weight=3;for(int i=code.Length-2;i>=0;i--){sum+=(code[i]-'0')*weight;weight=4-weight;}return (10-sum%10)%10==code[code.Length-1]-'0';}
    }
    public sealed class CatalogImporter
    {
        readonly string path;
        internal Action<string> TestCheckpoint=null;
        public CatalogImporter(string path){this.path=DondeMonin.Alfa01.Infrastructure.ProjectPaths.Inside(path);}
        static string Fingerprint(ProductEdit values){return new ImportRow {Product=values}.Fingerprint;}
        public ImportPreview Preview(string source)
        {
            ImportPreview preview=XlsxCatalogReader.Read(source);if(!preview.Valid)return preview;
            using(Db db=new Db(path,true,false))
            {
                preview.AlreadyImported=db.ScalarLong("SELECT COUNT(*) FROM import_batches WHERE source_hash=?",preview.Hash)>0;
                foreach(var row in preview.Rows){ProductRecord old=ProductCatalog.Read(db,row.Product.Code);if(old==null)preview.NewCount++;else{preview.ExistingCount++;if(Fingerprint(old.Values)!=row.Fingerprint)preview.ChangedCount++;}}
            }
            return preview;
        }
        public int Apply(ImportPreview preview)
        {
            if(preview==null||!preview.Valid)throw new InvalidOperationException("Vista previa invalida");
            // Bloqueo de solo lectura durante relectura: no confiar en objetos editables de la UI.
            using(var locked=new FileStream(preview.SourcePath,FileMode.Open,FileAccess.Read,FileShare.Read))
            {
                ImportPreview fresh=XlsxCatalogReader.Read(preview.SourcePath);
                if(!fresh.Valid||fresh.Hash!=preview.Hash)throw new InvalidDataException("Archivo cambio despues de vista previa");
                using(Db db=new Db(path,false,false))
                {
                    db.Durable();db.Exec("BEGIN IMMEDIATE");
                    try
                    {
                        DondeMonin.Alfa07.Admin.Access.Demand(db,path,"CATALOG");
                        if(db.ScalarLong("SELECT COUNT(*) FROM import_batches WHERE source_hash=?",fresh.Hash)>0){db.Exec("COMMIT");return 0;}
                        int added=0,existing=0;string batch=Guid.NewGuid().ToString("D");
                        db.Exec("INSERT INTO import_batches VALUES(?,?,?,?,0,0,0,?)",batch,fresh.Hash,fresh.SourceName,DateTime.UtcNow.ToString("o"),"INSERT_NEW_SKIP_EXISTING_V1");
                        foreach(var row in fresh.Rows)
                        {
                            ProductRecord old=ProductCatalog.Read(db,row.Product.Code);string id;
                            if(old==null){id=ProductCatalog.Insert(db,row.Product);added++;}else{id=old.Id;existing++;}
                            db.Exec("INSERT INTO import_rows VALUES(?,?,?,?,?,?,?,?)",batch,row.Sheet,row.Number,id,row.Fingerprint,row.Stock,row.Minimum,row.Maximum);
                            if(TestCheckpoint!=null)TestCheckpoint("after-import-row");
                        }
                        db.Exec("UPDATE import_batches SET row_count=?,new_count=?,existing_count=? WHERE id=?",fresh.Rows.Count,added,existing,batch);
                        DondeMonin.Alfa07.Admin.Access.Audit(db,path,"IMPORT",batch);
                        if(TestCheckpoint!=null)TestCheckpoint("before-import-commit");db.Exec("COMMIT");
                        if(TestCheckpoint!=null)TestCheckpoint("after-import-commit");return added;
                    }
                    catch {try{db.Exec("ROLLBACK");}catch{}throw;}
                }
            }
        }
    }
}
