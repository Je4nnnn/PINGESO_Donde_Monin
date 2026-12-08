using System;
using System.IO;
using System.Security.Cryptography;
using DondeMonin.Alfa01.Infrastructure;
using DondeMonin.Alfa01.Persistence;

namespace DondeMonin.Alfa01.Recovery
{
    public interface IBackupService { string Create(string folder); }
    public sealed class SqliteBackup : IBackupService
    {
        readonly string path;
        public SqliteBackup(string source){path=ProjectPaths.Inside(source);}
        static string Hash(string file){using(FileStream stream=File.OpenRead(file))using(SHA256 hash=SHA256.Create())return BitConverter.ToString(hash.ComputeHash(stream)).Replace("-","");}
        public string Create(string folder)
        {return CreateCore(folder,false);}
        public string CreateExternal(string folder)
        {return CreateCore(folder,true);}
        string CreateCore(string folder,bool external)
        {
            DondeMonin.Alfa07.Admin.Access.Demand(path,"BACKUP");
            folder=external?DondeMonin.Alfa07.Admin.BackupPaths.Check(folder):ProjectPaths.Inside(folder);Directory.CreateDirectory(folder);
            string dest=Path.Combine(folder,"backup-"+DateTime.UtcNow.ToString("yyyyMMddHHmmss")+"-"+Guid.NewGuid().ToString("N")+".sqlite");
            using(FileStream reserved=new FileStream(dest,FileMode.CreateNew,FileAccess.Write,FileShare.None)){}
            long count,total,schema;
            using(Db source=new Db(path,true,false))using(Db target=new Db(dest,false,false))
            {
                target.Durable();
                IntPtr backup=Native.sqlite3_backup_init(target.Handle,Native.Utf8("main"),source.Handle,Native.Utf8("main"));
                if(backup==IntPtr.Zero)throw new StorageException(-1,"iniciar respaldo");
                int rc;int finish;
                try{rc=Native.sqlite3_backup_step(backup,-1);}finally{finish=Native.sqlite3_backup_finish(backup);}
                if(rc!=101||finish!=0)throw new StorageException(rc!=101?rc:finish,"respaldo incompleto; conservar como fallido");
                SaleStore.Validate(target); schema=target.ScalarLong("PRAGMA user_version");
                count=target.ScalarLong("SELECT COUNT(*) FROM sales");total=target.ScalarLong("SELECT COALESCE(SUM(total),0) FROM sales");
            }
            string manifest="ALFA01_BACKUP_V1\nSHA256="+Hash(dest)+"\nSCHEMA="+schema+"\nUTC="+DateTime.UtcNow.ToString("o")+"\nSALES="+count+"\nTOTAL="+total+"\n";
            using(FileStream file=new FileStream(dest+".manifest.txt",FileMode.CreateNew,FileAccess.Write,FileShare.None,4096,FileOptions.WriteThrough))
            {byte[] data=System.Text.Encoding.UTF8.GetBytes(manifest);file.Write(data,0,data.Length);file.Flush(true);}
            return dest;
        }
        public static SaleStore RestoreToNew(string backup,string destination)
        {return RestoreCore(backup,destination,false);}
        public static SaleStore RestoreExternalToNew(string backup,string destination)
        {return RestoreCore(backup,destination,true);}
        static SaleStore RestoreCore(string backup,string destination,bool external)
        {
            backup=external?DondeMonin.Alfa07.Admin.BackupPaths.Check(backup):ProjectPaths.Inside(backup);destination=ProjectPaths.Inside(destination);
            if(external)DondeMonin.Alfa07.Admin.BackupPaths.Check(backup+".manifest.txt");
            string[] manifest=File.ReadAllLines(backup+".manifest.txt");
            if(manifest.Length<3||manifest[0]!="ALFA01_BACKUP_V1"||manifest[1]!="SHA256="+Hash(backup)||(manifest[2]!="SCHEMA=1" && manifest[2]!="SCHEMA=2"))throw new InvalidDataException("Respaldo sin manifiesto integro de alfa");
            using(Db db=new Db(backup,true,false)){SaleStore.Validate(db); if(manifest[2]!="SCHEMA="+db.ScalarLong("PRAGMA user_version")) throw new InvalidDataException("Esquema de manifiesto diferente");}
            if(File.Exists(destination))throw new IOException("No reemplazar base existente");
            // Snapshot cerrado creado por Backup API, nunca copia de base activa con journal.
            File.Copy(backup,destination,false);
            using(FileStream file=new FileStream(destination,FileMode.Open,FileAccess.ReadWrite,FileShare.None)){file.Flush(true);}
            if(Hash(destination)!=Hash(backup))throw new InvalidDataException("Copia restaurada no coincide");
            SaleStore store=new SaleStore(destination,false);store.CheckIntegrity();return store;
        }
    }
}
