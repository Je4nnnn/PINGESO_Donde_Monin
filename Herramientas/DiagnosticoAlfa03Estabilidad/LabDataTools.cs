using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Threading;
using DondeMonin.Alfa01.Infrastructure;
using DondeMonin.Alfa01.Persistence;
using DondeMonin.Alfa03.Catalog;
class LabDataTools
{
    static int Main(string[] args)
    {
        try
        {
            if(args.Length<2||!System.Text.RegularExpressions.Regex.IsMatch(args[1],"\\ADiagUi_[a-f0-9]{32}\\z"))throw new ArgumentException("Solo perfil propio ficticio DiagUi_UUID");
            string folder=ProjectPaths.Inside(Path.Combine(ProjectPaths.FindRoot(),"Alfa03","Perfiles",args[1]));string path=Path.Combine(folder,"alfa01.sqlite");
            if(args[0]=="seed")
            {
                if(Directory.Exists(folder))throw new IOException("No usar un perfil existente");Directory.CreateDirectory(folder);ProfileData.Open(folder,true);Console.WriteLine("SEEDED "+folder);return 0;
            }
            if(args[0]=="lock"&&args.Length==5)
            {
                Type type=typeof(SaleStore).Assembly.GetType("DondeMonin.Alfa01.Persistence.Db");
                using(var db=(IDisposable)Activator.CreateInstance(type,BindingFlags.Instance|BindingFlags.NonPublic,null,new object[]{path,false,false},null))
                {
                    MethodInfo exec=type.GetMethod("Exec",BindingFlags.Instance|BindingFlags.NonPublic);
                    exec.Invoke(db,new object[]{"BEGIN IMMEDIATE",new object[0]});
                    File.WriteAllText(ProjectPaths.Inside(args[3]),"READY");Thread.Sleep(Int32.Parse(args[2]));
                    exec.Invoke(db,new object[]{"ROLLBACK",new object[0]});
                }
                File.WriteAllText(ProjectPaths.Inside(args[4]),"RELEASED");return 0;
            }
            if(args[0]=="check")
            {
                var store=new SaleStore(path,false);store.CheckIntegrity();var sales=store.Recent(100);var ids=new HashSet<Guid>();long total=0;int lines=0;
                foreach(var sale in sales){if(!ids.Add(sale.Id))throw new Exception("UUID duplicado");total+=sale.Total;lines+=sale.Lines.Count;Console.WriteLine("SALE uuid="+sale.Id+" amount="+sale.Total+" lines="+sale.Lines.Count);}
                var product=new ProductCatalog(path).Find("TEST-B");
                Console.WriteLine("SUMMARY sales="+sales.Count+" lines="+lines+" total="+total+" productB="+product.Values.Price+" pending="+File.Exists(Path.Combine(folder,"pendiente.json")));
                if(args.Length==3&&args[2]=="final"&&(sales.Count!=3||lines!=12||total!=22080||product.Values.Price!=2700||File.Exists(Path.Combine(folder,"pendiente.json"))))throw new Exception("Conciliacion inesperada");
                return 0;
            }
            if(args[0]=="pending")
            {var pending=new IntentJournal(folder).Load();Console.WriteLine(pending==null?"NONE":pending.Id.ToString("D"));return pending==null?2:0;}
            throw new ArgumentException("Operacion no admitida");
        }
        catch(Exception e){Console.Error.WriteLine(e);return 1;}
    }
}
