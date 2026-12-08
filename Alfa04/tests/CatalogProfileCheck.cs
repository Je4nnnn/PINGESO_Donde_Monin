using System;
using System.Collections.Generic;
using System.IO;
using DondeMonin.Alfa01.Persistence;
using DondeMonin.Alfa03.Catalog;
class CatalogProfileCheck
{
    static int Main(string[] args)
    {
        try
        {
            if(args.Length!=2)throw new ArgumentException("perfil y copia origen");string db=Path.Combine(args[0],"alfa01.sqlite");
            var store=new SaleStore(db,false);store.CheckIntegrity();var records=new ProductCatalog(db).List();var preview=new CatalogImporter(db).Preview(args[1]);var departments=new HashSet<string>();foreach(var record in records)departments.Add(record.Values.Department);
            if(records.Count!=82||departments.Count!=7||!preview.Valid||!preview.AlreadyImported||preview.NewCount!=0||preview.ChangedCount!=0||store.Recent(20).Count!=0)throw new InvalidDataException("Perfil no coincide con origen");
            Console.WriteLine("PASS perfil local reabierto: 82 productos, 7 departamentos, 0 ventas; mismos campos que XLSX; integridad y hash de importacion correctos");return 0;
        }
        catch(Exception error){Console.Error.WriteLine("Verificacion no confirmada: "+error.GetType().Name);return 1;}
    }
}
