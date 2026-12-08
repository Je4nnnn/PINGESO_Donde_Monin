using System;
using System.IO;

namespace DondeMonin.Alfa07.Admin
{
    public static class BackupPaths
    {
        public static string Check(string path)
        {
            if(String.IsNullOrWhiteSpace(path)||!Path.IsPathRooted(path))throw new ArgumentException("Destino absoluto requerido");
            string full=Path.GetFullPath(path);if(full.StartsWith(@"\\",StringComparison.Ordinal)||full.Length>=240)throw new ArgumentException("Sin red ni rutas demasiado largas");
            var drive=new DriveInfo(Path.GetPathRoot(full));if(drive.DriveType!=DriveType.Fixed&&drive.DriveType!=DriveType.Removable)throw new ArgumentException("Disco local o extraible requerido");
            string current=full;while(current!=null){if((File.Exists(current)||Directory.Exists(current))&&(File.GetAttributes(current)&FileAttributes.ReparsePoint)!=0)throw new ArgumentException("No usar destinos redirigidos");current=Path.GetDirectoryName(current);}return full;
        }
    }
}
