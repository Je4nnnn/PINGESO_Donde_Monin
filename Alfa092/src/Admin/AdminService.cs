using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using DondeMonin.Alfa01.Infrastructure;
using DondeMonin.Alfa01.Persistence;

namespace DondeMonin.Alfa07.Admin
{
    internal static class AdminSchema
    {
        internal static void Ensure(Db db){db.Durable();db.Exec("BEGIN IMMEDIATE");try{if(db.ScalarLong("SELECT COUNT(*) FROM sqlite_master WHERE name='admin_migrations'")==0){
            db.Exec("CREATE TABLE admin_migrations(version INTEGER PRIMARY KEY CHECK(version=1))");
            db.Exec("CREATE TABLE admin_users(username TEXT PRIMARY KEY NOT NULL,role TEXT NOT NULL CHECK(role IN ('ADMIN','OPERATOR')),salt TEXT NOT NULL,hash TEXT NOT NULL,iterations INTEGER NOT NULL CHECK(iterations BETWEEN 120000 AND 1000000),active INTEGER NOT NULL CHECK(active IN (0,1)),revision INTEGER NOT NULL CHECK(revision>=1))");
            db.Exec("CREATE TABLE admin_preferences(key TEXT PRIMARY KEY NOT NULL,value TEXT NOT NULL,revision INTEGER NOT NULL CHECK(revision>=1))");
            db.Exec("CREATE TABLE admin_audit(id TEXT PRIMARY KEY NOT NULL,created_utc TEXT NOT NULL,actor TEXT NOT NULL,action TEXT NOT NULL,detail TEXT NOT NULL)");
            db.Exec("CREATE TABLE admin_login_failures(username TEXT PRIMARY KEY NOT NULL,attempts INTEGER NOT NULL,last_utc TEXT NOT NULL)");
            foreach(string action in new[]{"UPDATE","DELETE"})db.Exec("CREATE TRIGGER admin_audit_no_"+action.ToLowerInvariant()+" BEFORE "+action+" ON admin_audit BEGIN SELECT RAISE(ABORT,'Immutable audit'); END");
            foreach(var pair in new[]{new[]{"Brand","DONDE MONIN"},new[]{"Currency","CLP"},new[]{"Zone","Pacific SA Standard Time"},new[]{"RequireShift","0"},new[]{"StockPolicy","REJECT"},new[]{"StockMinimum","0"},new[]{"BackupFolder",""}})db.Exec("INSERT INTO admin_preferences VALUES(?,?,1)",pair[0],pair[1]);
            db.Exec("INSERT INTO admin_migrations VALUES(1)");}Validate(db);db.Exec("COMMIT");}catch{try{db.Exec("ROLLBACK");}catch{}throw;}}
        internal static void Validate(Db db){if(db.ScalarLong("SELECT COUNT(*) FROM admin_migrations")!=1||db.ScalarLong("SELECT version FROM admin_migrations")!=1||db.ScalarLong("SELECT COUNT(*) FROM sqlite_master WHERE type='table' AND name IN ('admin_users','admin_preferences','admin_audit','admin_login_failures')")!=4||db.ScalarLong("SELECT COUNT(*) FROM admin_preferences")!=7||db.ScalarLong("SELECT COUNT(*) FROM admin_preferences WHERE key IN ('Brand','Currency','Zone','RequireShift','StockPolicy','StockMinimum','BackupFolder')")!=7||db.ScalarLong("SELECT COUNT(*) FROM sqlite_master WHERE type='trigger' AND name IN ('admin_audit_no_update','admin_audit_no_delete')")!=2)throw new InvalidDataException("Administracion incompleta");if(db.ScalarText("SELECT value FROM admin_preferences WHERE key='Currency'")!="CLP"||db.ScalarText("SELECT value FROM admin_preferences WHERE key='Zone'")!="Pacific SA Standard Time")throw new InvalidDataException("Moneda o zona incompatible");if(db.ScalarLong("SELECT COUNT(*) FROM admin_users")>0&&db.ScalarLong("SELECT COUNT(*) FROM admin_users WHERE role='ADMIN' AND active=1")==0)throw new InvalidDataException("Sin administrador activo");using(var rows=db.Query("SELECT salt,hash,iterations FROM admin_users"))while(rows.Row()){try{if(Convert.FromBase64String(rows.Text(0)).Length!=32||Convert.FromBase64String(rows.Text(1)).Length!=32||rows.Long(2)<120000||rows.Long(2)>1000000)throw new InvalidDataException("Credencial incompatible");}catch(FormatException){throw new InvalidDataException("Credencial no integra");}}}
    }
    sealed class Ticket {internal string User,Role;internal long Revision;}
    public static class Access
    {
        static readonly Dictionary<string,Ticket> sessions=new Dictionary<string,Ticket>(StringComparer.OrdinalIgnoreCase);static readonly object gate=new object();
        [ThreadStatic] static string auditPath;
        [ThreadStatic] static string auditActor;
        internal static void Set(string path,string user,string role,long revision){lock(gate)sessions[Path.GetFullPath(path)]=new Ticket{User=user,Role=role,Revision=revision};}
        public static void Logout(string path){lock(gate)sessions.Remove(Path.GetFullPath(path));}
        public static string Role(string path){lock(gate){Ticket t;return sessions.TryGetValue(Path.GetFullPath(path),out t)?t.Role:"";}}
        public static string User(string path){lock(gate){Ticket t;return sessions.TryGetValue(Path.GetFullPath(path),out t)?t.User:"";}}
        internal static void Demand(Db db,string path,string permission)
        {
            if(db.ScalarLong("SELECT COUNT(*) FROM admin_users")==0){auditPath=Path.GetFullPath(path);auditActor="LAB_UNCONFIGURED";return;}Ticket ticket;lock(gate){if(!sessions.TryGetValue(Path.GetFullPath(path),out ticket))throw new UnauthorizedAccessException("Identifiquese en Configuracion");}
            using(var row=db.Query("SELECT role,active,revision FROM admin_users WHERE username=?",ticket.User)){if(!row.Row()||row.Long(1)!=1||row.Long(2)!=ticket.Revision||row.Text(0)!=ticket.Role)throw new UnauthorizedAccessException("Sesion revocada o modificada");}
            if(ticket.Role!="ADMIN"&&permission!="SALE"&&permission!="CASH"&&permission!="READ")throw new UnauthorizedAccessException("Permiso administrativo requerido");
            auditPath=Path.GetFullPath(path);auditActor=ticket.User;
        }
        public static void Demand(string path,string permission){using(var db=new Db(ProjectPaths.Inside(path),true,false))Demand(db,path,permission);}
        internal static void Audit(Db db,string path,string action,string detail){string actor=String.Equals(auditPath,Path.GetFullPath(path),StringComparison.OrdinalIgnoreCase)?auditActor:User(path);if(action.StartsWith("LOGIN",StringComparison.Ordinal)||action=="BOOTSTRAP")actor=detail;db.Exec("INSERT INTO admin_audit VALUES(?,?,?,?,?)",Guid.NewGuid().ToString("D"),DateTime.UtcNow.ToString("o"),String.IsNullOrEmpty(actor)?"LAB_UNCONFIGURED":actor,action,detail);}
    }
    public sealed class AdminPreference {public string Key,Value;public long Revision;}
    public sealed class AdminUser {public string Username,Role;public bool Active;public long Revision;}
    public sealed class SyncStatusSnapshot {public bool Enabled;public string Label,TruckId,DeviceId,LastAckUtc,LastErrorCode;public long TotalEvents,Acknowledged,Pending,FailedReview,AuthRequired;}
    public sealed class AuditEntry {public string Id,CreatedUtc,Actor,Action,Detail;}
    public sealed class AdminService
    {
        readonly string path;public string Database {get{return path;}}
        public AdminService(string path){this.path=ProjectPaths.Inside(path);}
        public bool Configured(){using(var db=new Db(path,true,false))return db.ScalarLong("SELECT COUNT(*) FROM admin_users")>0;}
        static void Username(string name){if(name==null||!Regex.IsMatch(name,"\\A[a-z0-9_-]{3,40}\\z"))throw new ArgumentException("Usuario: 3 a 40 letras minusculas, numeros, guion");}
        static void Password(string secret){if(secret==null||secret.Length<12||secret.Length>128)throw new ArgumentException("Clave de laboratorio: 12 a 128 caracteres");}
        static string Derive(string password,string salt,int iterations){using(var kdf=new Rfc2898DeriveBytes(password,Convert.FromBase64String(salt),iterations,HashAlgorithmName.SHA256))return Convert.ToBase64String(kdf.GetBytes(32));}
        static string Salt(){byte[] bytes=new byte[32];using(var rng=RandomNumberGenerator.Create())rng.GetBytes(bytes);return Convert.ToBase64String(bytes);}
        static bool Equal(string a,string b){byte[] x=Convert.FromBase64String(a),y=Convert.FromBase64String(b);if(x.Length!=y.Length)return false;int v=0;for(int i=0;i<x.Length;i++)v|=x[i]^y[i];return v==0;}
        public void Bootstrap(string username,string password)
        {
            Username(username);Password(password);string salt=Salt(),hash=Derive(password,salt,120000);
            using(var db=new Db(path,false,false)){db.Durable();db.Exec("BEGIN IMMEDIATE");try{if(db.ScalarLong("SELECT COUNT(*) FROM admin_users")!=0)throw new InvalidOperationException("Administrador ya creado");db.Exec("INSERT INTO admin_users VALUES(?,?,?,?,?,1,1)",username,"ADMIN",salt,hash,120000);Access.Audit(db,path,"BOOTSTRAP",username);db.Exec("COMMIT");}catch{try{db.Exec("ROLLBACK");}catch{}throw;}}Login(username,password);
        }
        public void Login(string username,string password)
        {
            Access.Logout(path);Username(username);if(password==null||password.Length>128)throw new UnauthorizedAccessException("Credenciales invalidas");
            using(var db=new Db(path,false,false)){db.Durable();db.Exec("BEGIN IMMEDIATE");try{
                using(var failed=db.Query("SELECT attempts,last_utc FROM admin_login_failures WHERE username=?",username))if(failed.Row()&&failed.Long(0)>=5&&DateTime.UtcNow-DateTime.Parse(failed.Text(1),CultureInfo.InvariantCulture,DateTimeStyles.RoundtripKind)<TimeSpan.FromMinutes(2))throw new UnauthorizedAccessException("Espere antes de reintentar");
                string role=null,hash=null,salt=null;long revision=0;int iterations=120000;
                using(var row=db.Query("SELECT role,salt,hash,iterations,active,revision FROM admin_users WHERE username=?",username)){if(row.Row()&&row.Long(4)==1){role=row.Text(0);salt=row.Text(1);hash=row.Text(2);iterations=checked((int)row.Long(3));revision=row.Long(5);}}
                if(role==null||!Equal(hash,Derive(password,salt,iterations))){db.Exec("INSERT OR REPLACE INTO admin_login_failures VALUES(?,COALESCE((SELECT attempts FROM admin_login_failures WHERE username=?),0)+1,?)",username,username,DateTime.UtcNow.ToString("o"));Access.Audit(db,path,"LOGIN_FAILED",username);db.Exec("COMMIT");throw new UnauthorizedAccessException("Credenciales invalidas");}
                db.Exec("DELETE FROM admin_login_failures WHERE username=?",username);Access.Audit(db,path,"LOGIN_OK",username);db.Exec("COMMIT");Access.Set(path,username,role,revision);
            }catch{try{db.Exec("ROLLBACK");}catch{}throw;}}
        }
        public IList<AdminUser> Users(){Access.Demand(path,"ADMIN");var list=new List<AdminUser>();using(var db=new Db(path,true,false))using(var rows=db.Query("SELECT username,role,active,revision FROM admin_users ORDER BY username"))while(rows.Row())list.Add(new AdminUser{Username=rows.Text(0),Role=rows.Text(1),Active=rows.Long(2)==1,Revision=rows.Long(3)});return list.AsReadOnly();}
        public void SaveUser(string username,string password,string role,bool active)
        {
            Username(username);if(role!="ADMIN"&&role!="OPERATOR")throw new ArgumentException("Rol invalido");string salt=null,hash=null;if(!String.IsNullOrEmpty(password)){Password(password);salt=Salt();hash=Derive(password,salt,120000);}
            using(var db=new Db(path,false,false)){db.Durable();db.Exec("BEGIN IMMEDIATE");try{Access.Demand(db,path,"ADMIN");if(db.ScalarLong("SELECT COUNT(*) FROM admin_users")==0)throw new InvalidOperationException("Configure primero administrador");
                bool exists=db.ScalarLong("SELECT COUNT(*) FROM admin_users WHERE username=?",username)>0;
                if(exists){db.Exec("UPDATE admin_users SET role=?,active=?,revision=revision+1 WHERE username=?",role,active?1:0,username);if(hash!=null)db.Exec("UPDATE admin_users SET salt=?,hash=?,iterations=120000 WHERE username=?",salt,hash,username);}
                else{if(hash==null)throw new ArgumentException("Clave requerida para usuario nuevo");db.Exec("INSERT INTO admin_users VALUES(?,?,?,?,?,?,1)",username,role,salt,hash,120000,active?1:0);}
                if(db.ScalarLong("SELECT COUNT(*) FROM admin_users WHERE role='ADMIN' AND active=1")==0)throw new InvalidOperationException("No desactivar ultimo administrador");Access.Audit(db,path,"USER_CHANGE",username+":"+role+":"+(active?"ACTIVE":"DISABLED"));db.Exec("COMMIT");
            }catch{try{db.Exec("ROLLBACK");}catch{}throw;}}
        }
        public IList<AdminPreference> Preferences(){var list=new List<AdminPreference>();using(var db=new Db(path,true,false))using(var rows=db.Query("SELECT key,value,revision FROM admin_preferences ORDER BY key"))while(rows.Row())list.Add(new AdminPreference{Key=rows.Text(0),Value=rows.Text(1),Revision=rows.Long(2)});return list.AsReadOnly();}
        public string Value(string key){using(var db=new Db(path,true,false))return db.ScalarText("SELECT value FROM admin_preferences WHERE key=?",key);}
        public void Save(string key,string value,long revision)
        {
            if(!Configured())throw new UnauthorizedAccessException("Cree administrador antes de configurar");if(value==null||value.Length>240||value.IndexOf('\0')>=0)throw new ArgumentException("Preferencia invalida");
            if(key=="BackupFolder"&&value!="")BackupPaths.Check(value);
            long n;if(key=="Currency"&&value!="CLP"||key=="Zone"&&value!="Pacific SA Standard Time"||key=="RequireShift"&&value!="0"&&value!="1"||key=="StockPolicy"&&value!="REJECT"&&value!="ALLOW_NEGATIVE"||key=="StockMinimum"&&(!long.TryParse(value,out n)||n<0||n>1000000000)||key=="Brand"&&(String.IsNullOrWhiteSpace(value)||value.Length>40))throw new ArgumentException("Valor de configuracion no admitido");
            using(var db=new Db(path,false,false)){db.Durable();db.Exec("BEGIN IMMEDIATE");try{Access.Demand(db,path,"ADMIN");if(key=="RequireShift"&&new IntentJournal(Path.GetDirectoryName(path)).Load()!=null)throw new InvalidOperationException("Resolver venta pendiente antes de cambiar regla de turno");db.Exec("UPDATE admin_preferences SET value=?,revision=revision+1 WHERE key=? AND revision=?",value,key,revision);if(db.ScalarLong("SELECT changes()")!=1)throw new InvalidOperationException("Preferencia o revision obsoleta");Access.Audit(db,path,"PREFERENCE",key+"="+value);db.Exec("COMMIT");}catch{try{db.Exec("ROLLBACK");}catch{}throw;}}
        }
        public void Record(string action,string detail){using(var db=new Db(path,false,false)){db.Durable();db.Exec("BEGIN IMMEDIATE");try{Access.Demand(db,path,"ADMIN");Access.Audit(db,path,action,detail);db.Exec("COMMIT");}catch{try{db.Exec("ROLLBACK");}catch{}throw;}}}
        public string Backup(string folder,bool external)
        {
            if(!Configured())throw new UnauthorizedAccessException("Administrador requerido");Access.Demand(path,"BACKUP");try{var service=new DondeMonin.Alfa01.Recovery.SqliteBackup(path);string saved=external?service.CreateExternal(folder):service.Create(folder);Record("BACKUP_OK",saved);return saved;}catch{try{Record("BACKUP_FAILED","Destino no confirmado");}catch{}throw;}
        }
        public string Restore(string backup,string profileName,bool external)
        {
            Access.Demand(path,"ADMIN");if(!Configured())throw new UnauthorizedAccessException("Administrador requerido");if(profileName==null||!Regex.IsMatch(profileName,"\\A[A-Za-z0-9_-]{1,40}\\z"))throw new ArgumentException("Nombre simple de perfil nuevo");
            string folder=ProjectPaths.Inside(Path.Combine(ProjectPaths.FindRoot(),"Alfa092","Perfiles",profileName));if(Directory.Exists(folder)||File.Exists(folder))throw new IOException("No sobrescribir perfil existente");Directory.CreateDirectory(folder);
            try{string dest=Path.Combine(folder,"alfa01.sqlite");if(external)DondeMonin.Alfa01.Recovery.SqliteBackup.RestoreExternalToNew(backup,dest);else DondeMonin.Alfa01.Recovery.SqliteBackup.RestoreToNew(backup,dest);Record("RESTORE_OK",profileName);return folder;}catch{try{Record("RESTORE_FAILED",profileName);}catch{}throw;}
        }
        public string Diagnostic()
        {
            using(var db=new Db(path,true,false)){SaleStore.Validate(db);if(db.ScalarText("PRAGMA integrity_check")!="ok")throw new InvalidDataException("Integridad fallida");}var local=new DondeMonin.Alfa06.Inventory.StockService(path).Local();bool available=System.Net.NetworkInformation.NetworkInterface.GetIsNetworkAvailable();
            return "SQLite íntegro · "+path+Environment.NewLine+"Food truck: "+(local==null?"Sin vincular; configurar en Inventario":local.Label+" / "+local.Id)+Environment.NewLine+"CLP · Zona Pacific SA Standard Time · Hora local: "+TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow,DondeMonin.Alfa04.Reports.SalesReports.BusinessZone).ToString("dd-MM-yyyy HH:mm:ss")+Environment.NewLine+"Interfaz de red: "+(available?"disponible; no prueba acceso a internet":"sin disponibilidad detectada")+". Sin conexiones remotas implementadas."+Environment.NewLine+"Cliente actual: Windows Forms/Windows. macOS: futuro cliente compatible, no ejecución nativa de este binario."+Environment.NewLine+"Lector: teclado simulado pendiente de hardware. Impresora/cajón: información solamente, sin integración ni comandos a dispositivos.";
        }
        public string Errors()
        {
            Access.Demand(path,"READ");string folder=Path.Combine(Path.GetDirectoryName(path),"Logs");if(!Directory.Exists(folder))return "Sin registros locales de errores.";var lines=new List<string>();foreach(string file in Directory.GetFiles(folder,"*.log")){var info=new FileInfo(file);if(info.Length>1048576){lines.Add("Archivo grande omitido: "+info.Name);continue;}lines.AddRange(File.ReadAllLines(file));}if(lines.Count>200)lines.RemoveRange(0,lines.Count-200);return String.Join(Environment.NewLine,lines.ToArray());
        }
        public SyncStatusSnapshot SyncStatus()
        {
            Access.Demand(path,"READ");
            var snap=new SyncStatusSnapshot{Label="",TruckId="",DeviceId="",LastAckUtc="",LastErrorCode=""};
            using(var db=new Db(path,true,false))
            {
                if(db.ScalarLong("SELECT COUNT(*) FROM sqlite_master WHERE type='table' AND name='sync_installation'")==0)return snap;
                using(var r=db.Query("SELECT device_id,truck_id,label FROM sync_installation WHERE id=1"))
                    if(r.Row()){snap.Enabled=true;snap.DeviceId=r.Text(0);snap.TruckId=r.Text(1);snap.Label=r.Text(2);}
                if(!snap.Enabled)return snap;
                snap.TotalEvents=db.ScalarLong("SELECT COUNT(*) FROM sync_outbox");
                snap.Acknowledged=db.ScalarLong("SELECT COUNT(*) FROM sync_outbox WHERE state='ACKNOWLEDGED'");
                snap.Pending=db.ScalarLong("SELECT COUNT(*) FROM sync_outbox WHERE state='PENDING'");
                snap.FailedReview=db.ScalarLong("SELECT COUNT(*) FROM sync_outbox WHERE state='FAILED_REVIEW'");
                snap.AuthRequired=db.ScalarLong("SELECT COUNT(*) FROM sync_outbox WHERE state='AUTH_REQUIRED'");
                using(var r=db.Query("SELECT COALESCE(MAX(acknowledged_utc),'') FROM sync_outbox WHERE state='ACKNOWLEDGED'"))if(r.Row())snap.LastAckUtc=r.Text(0);
                using(var r=db.Query("SELECT COALESCE(last_error_code,'') FROM sync_outbox WHERE last_error_code IS NOT NULL ORDER BY sequence DESC LIMIT 1"))if(r.Row())snap.LastErrorCode=r.Text(0);
            }
            return snap;
        }
        public IList<AuditEntry> AuditHistory(int limit=100)
        {
            if(limit<1||limit>1000)throw new ArgumentException("Limite de auditoria invalido");
            Access.Demand(path,"ADMIN");
            var list=new List<AuditEntry>();
            using(var db=new Db(path,true,false))
            using(var r=db.Query("SELECT id,created_utc,actor,action,detail FROM admin_audit ORDER BY rowid DESC LIMIT ?",limit))
                while(r.Row())list.Add(new AuditEntry{Id=r.Text(0),CreatedUtc=r.Text(1),Actor=r.Text(2),Action=r.Text(3),Detail=r.Text(4)});
            return list.AsReadOnly();
        }
    }
}
