using System;
using System.IO;
using DondeMonin.Alfa01.Infrastructure;

namespace DondeMonin.Alfa01.Persistence
{
    public static class ProfileData
    {
        public static SaleStore Open(string folder) { return Open(folder,true); }
        public static SaleStore Open(string folder,bool seed)
        {
            folder=ProjectPaths.Inside(folder);
            string db=Path.Combine(folder,"alfa01.sqlite"),marker=Path.Combine(folder,"perfil-inicializado.txt");
            if(!File.Exists(db)&&(File.Exists(marker)||File.Exists(Path.Combine(folder,"pendiente.json"))||Directory.GetFiles(folder,"confirmada-*.json").Length>0))
                throw new InvalidDataException("Falta base de un perfil inicializado; no crear otra silenciosamente");
            var store=new SaleStore(db,!File.Exists(db),seed);
            if(!File.Exists(marker))
            {
                using(FileStream file=new FileStream(marker,FileMode.CreateNew,FileAccess.Write,FileShare.None,4096,FileOptions.WriteThrough))
                {byte[] text=System.Text.Encoding.UTF8.GetBytes("DONDE MONIN ALFA 0.3 - LABORATORIO, VENTAS SIMULADAS\n");file.Write(text,0,text.Length);file.Flush(true);}
            }
            return store;
        }
    }
}
