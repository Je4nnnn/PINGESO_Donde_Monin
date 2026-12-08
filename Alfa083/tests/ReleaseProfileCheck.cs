using System;
using System.IO;
using System.Reflection;
using DondeMonin.Alfa01.Persistence;
using DondeMonin.Alfa01.Infrastructure;
using DondeMonin.Alfa04.Reports;
class ReleaseProfileCheck
{
    static int Main()
    {
        try
        {
            string path=Path.Combine(ProjectPaths.FindRoot(),"Alfa083","Perfiles","Ficticio","alfa01.sqlite");
            Type type=typeof(SaleStore).Assembly.GetType("DondeMonin.Alfa01.Persistence.Db");
            using(var db=(IDisposable)Activator.CreateInstance(type,BindingFlags.Instance|BindingFlags.NonPublic,null,new object[]{path,true,false},null))
            {
                var scalar=type.GetMethod("ScalarLong",BindingFlags.Instance|BindingFlags.NonPublic);
                Func<string,long> query=delegate(string sql){return (long)scalar.Invoke(db,new object[]{sql,new object[0]});};
                if(query("SELECT COUNT(*) FROM sales")!=0||query("SELECT COUNT(*) FROM products")!=3||query("SELECT COUNT(*) FROM tax_products WHERE code='TEST-A' AND treatment='AFECTA'")!=1||query("SELECT COUNT(*) FROM tax_products WHERE code='TEST-B' AND treatment='EXENTA'")!=1||query("SELECT COUNT(*) FROM tax_products WHERE code='TEST-C'")!=0)throw new Exception("Perfil de entrega inesperado");
                Console.WriteLine("PASS perfil Ficticio: 3 productos, 0 ventas, A afecta demo, B exenta demo, C sin clasificar");
            }
            if(new SalesReports(path).Query(SalesReports.Today,SalesReports.Today).Gross!=0)throw new Exception("No vacio");
            Console.WriteLine("PASS reporte inicial de entrega vacio");return 0;
        }
        catch(Exception e){Console.Error.WriteLine(e);return 1;}
    }
}
