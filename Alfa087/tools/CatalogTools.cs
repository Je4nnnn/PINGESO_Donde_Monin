using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using DondeMonin.Alfa01.Infrastructure;
using DondeMonin.Alfa01.Persistence;
using DondeMonin.Alfa03.Catalog;
class CatalogTools
{
    static int Main(string[] args)
    {
        try
        {
            if(args.Length!=3)throw new ArgumentException("analyze Excel informe-local | prepare Excel nombre-perfil");
            if(args[0]=="analyze")
            {
                var p=XlsxCatalogReader.Read(args[1]);string destination=ProjectPaths.Inside(args[2]);
                if(File.Exists(destination))throw new IOException("No sobrescribir informe");
                var departments=new SortedDictionary<string,int>();var types=new SortedDictionary<string,int>();var lengths=new SortedDictionary<int,int>();int zero=0,negative=0,unknown=0,wholesaleZero=0,invalidBarcode=0;
                foreach(var row in p.Rows){string dep=row.Product.Department;if(!departments.ContainsKey(dep))departments[dep]=0;departments[dep]++;string type=row.Product.SaleType;if(!types.ContainsKey(type))types[type]=0;types[type]++;int len=row.Product.Code.Length;if(!lengths.ContainsKey(len))lengths[len]=0;lengths[len]++;decimal? stock=ChileanValues.HistoricalQuantity(row.Stock);if(!stock.HasValue)unknown++;else if(stock==0)zero++;else if(stock<0)negative++;if(row.Product.Wholesale==0)wholesaleZero++;if(len>=8&&!XlsxCatalogReader.BarcodeChecksum(row.Product.Code))invalidBarcode++;}
                var text=new StringBuilder("INFORME LOCAL PRIVADO - NO DISTRIBUIR\nSHA256="+p.Hash+"\nHOJAS="+p.Sheets.Count+"\nFILAS_VALIDAS="+p.Rows.Count+"\nERRORES="+p.Errors.Count+"\nADVERTENCIAS="+p.Warnings.Count+"\nEXISTENCIA_CERO="+zero+"\nEXISTENCIA_NEGATIVA="+negative+"\nEXISTENCIA_DESCONOCIDA="+unknown+"\nMAYOREO_CERO="+wholesaleZero+"\nCODIGOS_LARGOS_NO_GTIN_VALIDO="+invalidBarcode+"\n");
                foreach(var pair in departments)text.AppendLine("DEPARTAMENTO="+pair.Key+"; CANTIDAD="+pair.Value);
                foreach(var pair in types)text.AppendLine("TIPO="+pair.Key+"; CANTIDAD="+pair.Value);
                foreach(var pair in lengths)text.AppendLine("LONGITUD="+pair.Key+"; CANTIDAD="+pair.Value);
                foreach(string error in p.Errors)text.AppendLine("ERROR="+error);foreach(string warning in p.Warnings)text.AppendLine("ADVERTENCIA="+warning);
                File.WriteAllText(destination,text.ToString(),Encoding.UTF8);
                Console.WriteLine("ANALISIS_LOCAL filas="+p.Rows.Count+" errores="+p.Errors.Count+" advertencias="+p.Warnings.Count);return p.Valid?0:1;
            }
            if(args[0]!="prepare"||!System.Text.RegularExpressions.Regex.IsMatch(args[2],"\\A[A-Za-z0-9_-]{1,40}\\z"))throw new ArgumentException("Operacion no admitida");
            string folder=ProjectPaths.Inside(Path.Combine(ProjectPaths.FindRoot(),"Alfa03","Perfiles",args[2]));
            if(Directory.Exists(folder))throw new IOException("Preparacion exige perfil nuevo");Directory.CreateDirectory(folder);
            using(var lease=new ProfileLease(folder))
            {
                var store=ProfileData.Open(folder,false);var importer=new CatalogImporter(Path.Combine(folder,"alfa01.sqlite"));var preview=importer.Preview(args[1]);
                if(!preview.Valid)throw new InvalidDataException("Catalogo no validado");int count=importer.Apply(preview);store.CheckIntegrity();
                File.WriteAllText(Path.Combine(folder,"origen-historico.txt"),"CATALOGO COMERCIAL HISTORICO LOCAL; SOLO VENTAS SIMULADAS\nSHA256="+preview.Hash+"\nFILAS="+preview.Rows.Count+"\nNUEVOS="+count+"\nADVERTENCIAS="+preview.Warnings.Count+"\n",Encoding.UTF8);
                var report=new StringBuilder("INFORME PRIVADO LOCAL - NO DISTRIBUIR\nPolitica: INSERTAR NUEVOS, NO SOBRESCRIBIR EXISTENTES\n");
                foreach(var row in preview.Rows)report.AppendLine("IMPORTADO\t"+row.Product.Code+"\t"+row.Product.Description+"\t"+row.Product.Department);
                foreach(var warning in preview.Warnings)report.AppendLine("ADVERTENCIA\t"+warning);
                File.WriteAllText(Path.Combine(folder,"informe-importacion-privado.txt"),report.ToString(),Encoding.UTF8);
                Console.WriteLine("PERFIL_HISTORICO_PREPARADO nuevos="+count+" rechazados=0 ventas=0");return 0;
            }
        }
        catch(Exception error){Console.Error.WriteLine("Operacion no confirmada: "+error.GetType().Name);return 1;}
    }
}
