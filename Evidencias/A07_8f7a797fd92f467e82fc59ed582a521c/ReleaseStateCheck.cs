using System;
using System.IO;
using DondeMonin.Alfa01.Infrastructure;
using DondeMonin.Alfa01.Persistence;
using DondeMonin.Alfa05.Cash;
using DondeMonin.Alfa06.Inventory;
using DondeMonin.Alfa07.Admin;
class ReleaseStateCheck {
 static int Main(){try{string path=Path.Combine(ProjectPaths.FindRoot(),"Alfa07","Perfiles","Ficticio","alfa01.sqlite");new SaleStore(path,false).CheckIntegrity();if(new StockService(path).Local()!=null||new CashService(path).Current()!=null||new AdminService(path).Configured())throw new Exception("Estado inicial inesperado");Console.WriteLine("PASS perfil entregado integro, sin local/turno/usuarios implicitos");return 0;}catch(Exception e){Console.Error.WriteLine(e);return 1;}}
}