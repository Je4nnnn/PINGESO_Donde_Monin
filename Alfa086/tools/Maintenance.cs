using System;
using System.IO;
using DondeMonin.Alfa01.Infrastructure;
using DondeMonin.Alfa01.Persistence;
using DondeMonin.Alfa01.Recovery;
class Maintenance
{
    static int Main(string[] args)
    {
        try
        {
            if(args.Length!=3||args[0]!="restore")throw new ArgumentException("restore snapshot perfil-nuevo");
            string source=ProjectPaths.Inside(args[1]),profile=ProjectPaths.Inside(args[2]);
            if(Directory.Exists(profile)||File.Exists(profile))throw new IOException("Perfil destino debe ser nuevo");
            Directory.CreateDirectory(profile);
            using(ProfileLease lease=new ProfileLease(profile))
            {
                SqliteBackup.RestoreToNew(source,Path.Combine(profile,"alfa01.sqlite"));
                ProfileData.Open(profile);
            }
            Console.WriteLine("PERFIL_FICTICIO_RESTAURADO="+profile);return 0;
        }
        catch(Exception e){Console.Error.WriteLine("Restore no confirmado: "+e.GetType().FullName+". Conservar fuente/destino para diagnostico; no se reemplaza activo.");return 1;}
    }
}
