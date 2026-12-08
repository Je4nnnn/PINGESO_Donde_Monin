using System;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;
using DondeMonin.Alfa01.Domain;
using DondeMonin.Alfa01.Infrastructure;
using DondeMonin.Alfa01.Persistence;
using DondeMonin.Alfa01.Recovery;
using DondeMonin.Alfa03.Catalog;
using DondeMonin.Alfa05.Cash;
using DondeMonin.Alfa06.Inventory;
using DondeMonin.Alfa07.Admin;

class AdminTests
{
    static int count;
    const string AdminPassword="Admin-ficticio-9876",OperatorPassword="Operador-ficticio-9876";
    static void Check(bool ok,string text){if(!ok)throw new Exception("FAIL "+text);count++;Console.WriteLine("PASS "+text);}
    static void Reject(Action action,string text){bool failed=false;try{action();}catch(Exception){failed=true;}Check(failed,text);}
    static long N(string db,string sql){using(var c=new Db(db,true,false))return c.ScalarLong(sql);}
    static SaleRequest Sale(){return new SaleRequest(Guid.NewGuid(),DateTime.UtcNow,new[]{new SaleLine(new Product("TEST-A","Ficticio",1190),1)});}
    static long Revision(AdminService service,string key){foreach(var p in service.Preferences())if(p.Key==key)return p.Revision;throw new Exception("Clave ausente");}
    static int Child(string[] args)
    {
        string db=args[1];var store=new SaleStore(db,false);Reject(delegate{store.CommitLive(Sale());},"proceso nuevo no hereda sesion");var admin=new AdminService(db);admin.Login("adminlab",AdminPassword);Check(admin.Value("Brand")=="Local ficticio","preferencias y credenciales persisten en proceso nuevo");store.CheckIntegrity();return 0;
    }
    static int Main(string[] args)
    {
        try{
            if(args[0]=="--probe")return Child(args);string root=args[0];if(Directory.Exists(root))return 2;Directory.CreateDirectory(root);string profile=Path.Combine(root,"Perfil");Directory.CreateDirectory(profile);string db=Path.Combine(profile,"alfa01.sqlite");var store=new SaleStore(db,true);var service=new AdminService(db);
            Check(!service.Configured()&&service.Value("Currency")=="CLP"&&service.Value("Zone")=="Pacific SA Standard Time","migracion admin defaults locales sin cuenta ni clave predeterminada");store.CommitLive(Sale());
            Reject(delegate{service.Save("Brand","No autorizado",1);},"configurar requiere primer administrador");Reject(delegate{service.Bootstrap("adminlab","corta");},"clave corta rechazada");
            var watch=Stopwatch.StartNew();service.Bootstrap("adminlab",AdminPassword);watch.Stop();Console.WriteLine("METRICA_BOOTSTRAP_PBKDF2_MS="+watch.ElapsedMilliseconds);
            Check(service.Configured()&&Access.Role(db)=="ADMIN"&&service.Users().Count==1,"bootstrap explicito y sesion admin");
            using(var c=new Db(db,true,false)){string hash=c.ScalarText("SELECT hash FROM admin_users WHERE username='adminlab'"),salt=c.ScalarText("SELECT salt FROM admin_users WHERE username='adminlab'");Check(hash!=AdminPassword&&Convert.FromBase64String(hash).Length==32&&Convert.FromBase64String(salt).Length==32&&c.ScalarLong("SELECT iterations FROM admin_users")==120000,"PBKDF2 SHA256 salt aleatoria y parametros guardados sin clave plana");}
            Reject(delegate{service.Bootstrap("otroadmin",AdminPassword);},"bootstrap no reemplaza administrador existente");
            Reject(delegate{service.Login("NO_VALID_USER",AdminPassword);},"usuario invalido tambien cierra sesion anterior");Check(Access.Role(db)=="","no conserva privilegio tras intento de login invalido");service.Login("adminlab",AdminPassword);
            service.SaveUser("operador",OperatorPassword,"OPERATOR",true);service.SaveUser("operador2",OperatorPassword,"OPERATOR",true);
            using(var c=new Db(db,true,false))Check(c.ScalarText("SELECT salt FROM admin_users WHERE username='operador'")!=c.ScalarText("SELECT salt FROM admin_users WHERE username='operador2'"),"misma clave usa sales diferentes");
            service.Save("Brand","Local ficticio",Revision(service,"Brand"));Reject(delegate{service.Save("Brand","Obsoleto",1);},"revision obsoleta no pisa configuracion");Reject(delegate{service.Save("Currency","USD",1);},"moneda incompatible rechazada");Reject(delegate{service.Save("Zone","UTC",1);},"zona no soportada no cambia reglas historicas");
            service.Save("StockMinimum","3",Revision(service,"StockMinimum"));service.Save("StockPolicy","ALLOW_NEGATIVE",Revision(service,"StockPolicy"));Check(service.Value("StockMinimum")=="3"&&service.Value("StockPolicy")=="ALLOW_NEGATIVE","plantillas de inventario persistentes sin modificar existencias");
            Access.Logout(db);Reject(delegate{store.CommitLive(Sale());},"sin sesion no confirma venta por API directa");Reject(delegate{new ProductCatalog(db).Save(new ProductEdit{Code="N",Description="Ficticio",Price=100,SaleType="UNIDAD"},null,0);},"sin sesion no modifica catalogo por API");
            Reject(delegate{service.Login("adminlab","Clave erronea");},"credenciales incorrectas no crean sesion");Check(Access.Role(db)=="","fallo de login deja sesion cerrada");service.Login("operador",OperatorPassword);Check(Access.Role(db)=="OPERATOR","login operador con rol desde base");
            store.CommitLive(Sale());Check(N(db,"SELECT COUNT(*) FROM sales")==2,"operador confirma venta de laboratorio");
            Reject(delegate{service.Save("Brand","Cambio operador",Revision(service,"Brand"));},"operador no cambia configuracion");Reject(delegate{service.SaveUser("intruso",AdminPassword,"ADMIN",true);},"operador no crea administrador");
            var stock=new StockService(db);string local=Guid.NewGuid().ToString("D");Reject(delegate{stock.Execute(new StockCommand(Guid.NewGuid(),local,"LAB-01","","BIND",0,0,true,"REJECT","Ficticio"));},"operador no modifica inventario por API directa");
            Reject(delegate{new SqliteBackup(db).Create(Path.Combine(root,"NoAutorizado"));},"operador no crea backup con credenciales");
            var cash=new CashService(db);var shift=Guid.NewGuid();cash.Execute(new CashCommand(shift,"OPEN",shift,"LAB-01","Etiqueta ficticia",0,""));Check(cash.Current()!=null,"operador accede a caja segun permiso basico de laboratorio");
            service.Login("adminlab",AdminPassword);service.Save("RequireShift","1",Revision(service,"RequireShift"));Reject(delegate{store.CommitLive(Sale());},"preferencia de turno se exige en servicio aunque UI se omita");
            var paid=new SaleRequest(Guid.NewGuid(),DateTime.UtcNow,new[]{new SaleLine(new Product("TEST-A","Ficticio",1190),1)},new CashPlan(shift.ToString("D"),1190,0,0,2000));store.CommitLive(paid);Check(store.Find(paid.Id).Payment.Change==810,"venta autorizada con turno y pago conserva cambio");
            var legacy=store.Recent(10)[2];Check(store.CommitLive(legacy).WasAlreadyStored,"regla nueva no invalida reintento historico ya confirmado");
            service.Save("RequireShift","0",Revision(service,"RequireShift"));
            Reject(delegate{service.SaveUser("adminlab",null,"OPERATOR",true);},"no degradar ultimo administrador activo");Check(service.Users()[0].Role=="ADMIN","rollback preserva ultimo administrador");
            service.SaveUser("operador",null,"OPERATOR",false);Reject(delegate{service.Login("operador",OperatorPassword);},"operador desactivado no inicia sesion");service.Login("adminlab",AdminPassword);
            for(int i=0;i<5;i++)Reject(delegate{service.Login("adminlab","Clave incorrecta");},"intento fallido registrado "+i);Reject(delegate{service.Login("adminlab",AdminPassword);},"enfriamiento tras cinco fallos evita reintento inmediato");
            // Reinicio de cooldown exclusivamente en fixture ficticia, no procedimiento UI.
            using(var c=new Db(db,false,false))c.Exec("DELETE FROM admin_login_failures WHERE username='adminlab'");service.Login("adminlab",AdminPassword);
            string folder=Path.Combine(root,"DestinoExternoSimulado");string backup=service.Backup(folder,true);Check(File.Exists(backup)&&File.Exists(backup+".manifest.txt"),"API de destino seleccionado crea backup y manifiesto verificados");
            Reject(delegate{BackupPaths.Check(@"\\servidor\respaldo");},"destino de red no autorizado rechazado");
            Reject(delegate{service.Save("BackupFolder",@"\\servidor\respaldo",Revision(service,"BackupFolder"));},"preferencia no dirige dialogo automaticamente a red");
            string badDestination=Path.Combine(root,"archivo_no_carpeta.txt");File.WriteAllText(badDestination,"Fixture ficticia");Reject(delegate{service.Backup(badDestination,true);},"fallo de destino registra respaldo fallido sin sobrescribir");Check(N(db,"SELECT COUNT(*) FROM admin_audit WHERE action='BACKUP_FAILED'")>0,"resultado fallido de respaldo auditado");
            string newName="R07_"+Guid.NewGuid().ToString("N");string restored=service.Restore(backup,newName,true);string restoredDb=Path.Combine(restored,"alfa01.sqlite");new SaleStore(restoredDb,false).CheckIntegrity();Check(N(restoredDb,"SELECT COUNT(*) FROM sales")==3&&N(restoredDb,"SELECT COUNT(*) FROM cash_payments")==1,"restauracion aislada preserva ventas pagos y usuarios");
            Reject(delegate{service.Restore(backup,newName,true);},"restauracion no reemplaza perfil existente");Reject(delegate{new SaleStore(restoredDb,false).CommitLive(Sale());},"perfil restaurado requiere identificarse de nuevo");
            string bad=Path.Combine(root,"corrupta.sqlite");File.Copy(backup,bad);File.Copy(backup+".manifest.txt",bad+".manifest.txt");using(var file=new FileStream(bad,FileMode.Append)){file.WriteByte(99);}Reject(delegate{service.Restore(bad,"Bad07_"+Guid.NewGuid().ToString("N"),true);},"backup alterado no se restaura como integro");
            Check(service.Diagnostic().Contains("Windows Forms/Windows")&&service.Diagnostic().Contains("no prueba acceso a internet"),"diagnostico no afirma internet ni macOS nativo");
            using(var c=new Db(db,false,false)){Reject(delegate{c.Exec("DELETE FROM admin_audit");},"auditoria administrativa inmutable");Check(c.ScalarLong("SELECT COUNT(*) FROM admin_audit WHERE action='BACKUP_OK'")>0&&c.ScalarLong("SELECT COUNT(*) FROM admin_audit WHERE action='RESTORE_OK'")>0,"fecha y resultado de backup y restore registrados");}
            string dump=System.Text.Encoding.UTF8.GetString(File.ReadAllBytes(db));Check(!dump.Contains(AdminPassword)&&!dump.Contains(OperatorPassword),"base no contiene claves ficticias en texto plano");
            store.TestCheckpoint=delegate(string stage){if(stage=="after-header")Access.Logout(db);};store.CommitLive(Sale());store.TestCheckpoint=null;using(var c=new Db(db,true,false))Check(c.ScalarText("SELECT actor FROM admin_audit WHERE action='SALE' ORDER BY rowid DESC LIMIT 1")=="adminlab","auditoria conserva actor autorizado aunque cierre sesion durante commit");service.Login("adminlab",AdminPassword);
            string conflict=Path.Combine(root,"admin_conflicto.sqlite");File.Copy(backup,conflict);using(var c=new Db(conflict,false,false)){foreach(string table in new[]{"admin_audit","admin_login_failures","admin_preferences","admin_users","admin_migrations"})c.Exec("DROP TABLE "+table);c.Exec("CREATE TABLE admin_preferences(conflicto TEXT)");}
            Reject(delegate{new SaleStore(conflict,false);},"migracion admin fallida no regenera base");using(var c=new Db(conflict,false,false)){Check(c.ScalarLong("SELECT COUNT(*) FROM sales")==3&&c.ScalarLong("SELECT COUNT(*) FROM sqlite_master WHERE name='admin_migrations'")==0,"rollback DDL administrativo conserva operaciones");c.Exec("DROP TABLE admin_preferences");}new SaleStore(conflict,false).CheckIntegrity();Check(!new AdminService(conflict).Configured(),"migracion nueva conserva modo sin cuenta hasta alta explicita");
            using(var process=Process.Start(new ProcessStartInfo(Process.GetCurrentProcess().MainModule.FileName,"--probe \""+db+"\""){UseShellExecute=false,CreateNoWindow=true})){if(!process.WaitForExit(20000)){process.Kill();throw new Exception("Timeout probe admin");}Check(process.ExitCode==0,"proceso nuevo conserva preferencias y restricciones");}
            store.CheckIntegrity();Check(true,"integridad SQLite despues de permisos configuracion backup y restauracion");Console.WriteLine("PASS TOTAL "+count);return 0;
        }catch(Exception e){Console.Error.WriteLine(e);return 1;}
    }
}
