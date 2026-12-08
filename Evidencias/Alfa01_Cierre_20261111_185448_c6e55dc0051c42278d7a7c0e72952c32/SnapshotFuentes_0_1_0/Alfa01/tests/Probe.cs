using System;
using System.IO;
using System.Runtime.InteropServices;
using DondeMonin.Alfa01.Persistence;
class Probe
{
    static int Main(string[] args)
    {
        try
        {
            if(IntPtr.Size!=4)throw new Exception("Se requiere proceso x86 de prueba");
            string path=Path.Combine(args[0],"sonda-ficticia.sqlite");
            if(File.Exists(path))throw new Exception("No sobrescribir sonda");
            Console.WriteLine("SQLITE="+Marshal.PtrToStringAnsi(Native.sqlite3_libversion()));
            Console.WriteLine("SQLITE_NUMBER="+Native.sqlite3_libversion_number());
            using(Db db=new Db(path,false,true))
            {
                db.Durable(); db.Exec("CREATE TABLE probe(id INTEGER PRIMARY KEY, value TEXT NOT NULL)");
                db.Exec("BEGIN IMMEDIATE");db.Exec("INSERT INTO probe VALUES(?,?)",1,"FICTICIO \u00f1");db.Exec("COMMIT");
                db.Exec("BEGIN IMMEDIATE");db.Exec("INSERT INTO probe VALUES(?,?)",2,"rollback");db.Exec("ROLLBACK");
            }
            using(Db db=new Db(path,true,false))
            {
                if(db.ScalarLong("SELECT COUNT(*) FROM probe")!=1 || db.ScalarText("SELECT value FROM probe WHERE id=1")!="FICTICIO \u00f1" || db.ScalarText("PRAGMA integrity_check")!="ok")throw new Exception("Persistencia no verificada");
            }
            Console.WriteLine("PASS x86 + UTF8 + parametros + commit + rollback + reapertura + integrity_check");return 0;
        }
        catch(Exception e){Console.Error.WriteLine(e);return 1;}
    }
}
