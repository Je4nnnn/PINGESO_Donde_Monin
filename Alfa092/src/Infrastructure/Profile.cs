using System;
using System.IO;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using DondeMonin.Alfa01.Domain;

namespace DondeMonin.Alfa01.Infrastructure
{
    public static class ProjectPaths
    {
        public static string FindRoot()
        {
            DirectoryInfo dir=new DirectoryInfo(AppDomain.CurrentDomain.BaseDirectory);
            while(dir!=null){if(File.Exists(Path.Combine(dir.FullName,"AGENTS.md"))&&Directory.Exists(Path.Combine(dir.FullName,"Prototipo")))return dir.FullName;dir=dir.Parent;}
            throw new InvalidOperationException("Ejecutable debe permanecer dentro del proyecto");
        }
        public static string Inside(string path)
        {
            string root=FindRoot();string full=Path.GetFullPath(path);
            if(!full.StartsWith(root+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase)||full.StartsWith(@"\\"))throw new ArgumentException("Ruta fuera del proyecto");
            DriveInfo drive=new DriveInfo(Path.GetPathRoot(full));
            if(drive.DriveType!=DriveType.Fixed)throw new ArgumentException("Se requiere disco local fijo");
            string current=full;
            while(current.Length>=root.Length)
            {
                if((File.Exists(current)||Directory.Exists(current))&&(File.GetAttributes(current)&FileAttributes.ReparsePoint)!=0)throw new ArgumentException("Ruta redirigida no permitida");
                current=Path.GetDirectoryName(current);if(current==null)break;
            }
            return full;
        }
    }
    public sealed class ProfileLease : IDisposable
    {
        readonly FileStream stream;
        public ProfileLease(string folder)
        {
            folder=ProjectPaths.Inside(folder);Directory.CreateDirectory(folder);
            stream=new FileStream(Path.Combine(folder,"instancia.lock"),FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None);
        }
        public void Dispose(){stream.Dispose();}
    }
    public interface IErrorLog { void Record(string stage,Exception error); }
    public sealed class ErrorLog : IErrorLog
    {
        readonly string folder;
        public bool Failed { get; private set; }
        public ErrorLog(string path){folder=ProjectPaths.Inside(path);}
        public void Record(string stage,Exception error)
        {
            try
            {
                Directory.CreateDirectory(folder);
                // Sin payload, SQL, nombres, valores, credenciales o contenido del carrito.
                File.AppendAllText(Path.Combine(folder,"errores-"+DateTime.UtcNow.ToString("yyyyMMdd")+".log"),DateTime.UtcNow.ToString("o")+" "+stage+" "+error.GetType().FullName+" hresult="+error.HResult+Environment.NewLine);
            }
            catch { Failed=true; } // No falsear el resultado del commit por fallo del log.
        }
    }
    [DataContract] internal sealed class IntentData
    {
        [DataMember] public int Version;
        [DataMember] public string Id;
        [DataMember] public string Utc;
        [DataMember] public LineData[] Lines;
        [DataMember(EmitDefaultValue=false)] public DondeMonin.Alfa05.Cash.CashPlan Payment;
        [DataMember(EmitDefaultValue=false)] public string PaymentFingerprint;
        [DataMember(EmitDefaultValue=false)] public string StockLocal;
        [DataMember(EmitDefaultValue=false)] public string StockFingerprint;
    }
    [DataContract] internal sealed class LineData
    {
        [DataMember] public string Code;
        [DataMember] public string Name;
        [DataMember] public long Price;
        [DataMember] public int Quantity;
    }
    public sealed class IntentJournal
    {
        readonly string folder;
        public string PendingPath { get { return Path.Combine(folder,"pendiente.json"); } }
        public IntentJournal(string folder){this.folder=ProjectPaths.Inside(folder);Directory.CreateDirectory(this.folder);}
        public SaleRequest Load()
        {
            if(!File.Exists(PendingPath))return null;
            using(FileStream file=File.OpenRead(PendingPath))
            {
                if(file.Length>131072)throw new InvalidDataException("Solicitud excede limite");
                IntentData data=(IntentData)new DataContractJsonSerializer(typeof(IntentData)).ReadObject(file);
                if(data==null||data.Version!=1||data.Lines==null||data.Lines.Length>100)throw new InvalidDataException("Solicitud no reconocida; conservar archivo");
                var lines=new System.Collections.Generic.List<SaleLine>();
                foreach(LineData x in data.Lines)lines.Add(new SaleLine(new Product(x.Code,x.Name,x.Price),x.Quantity));
                DateTime utc=DateTime.Parse(data.Utc,System.Globalization.CultureInfo.InvariantCulture,System.Globalization.DateTimeStyles.RoundtripKind);
                var request=new SaleRequest(Guid.Parse(data.Id),utc,lines,data.Payment,data.StockLocal);
                if((data.StockLocal==null)!=(data.StockFingerprint==null)||data.StockLocal!=null&&data.StockFingerprint!=DondeMonin.Alfa06.Inventory.StockIdentity.Fingerprint(data.StockLocal,request.Fingerprint))throw new InvalidDataException("Local de pendiente no integro");
                if((data.Payment==null)!=(data.PaymentFingerprint==null)||(data.Payment!=null&&data.PaymentFingerprint!=data.Payment.Fingerprint(request.Fingerprint)))throw new InvalidDataException("Pago pendiente no integro");
                return request;
            }
        }
        public void Save(SaleRequest sale)
        {
            SaleRequest existing=Load();
            if(existing!=null){if(existing.Fingerprint!=sale.Fingerprint||existing.StockLocal!=sale.StockLocal||!DondeMonin.Alfa05.Cash.CashPlan.Same(existing.Payment,sale.Payment))throw new InvalidOperationException("Ya existe otra solicitud pendiente");return;}
            var lines=new System.Collections.Generic.List<LineData>();
            foreach(SaleLine x in sale.Lines)lines.Add(new LineData{Code=x.Product.Code,Name=x.Product.Name,Price=x.Product.Price,Quantity=x.Quantity});
            IntentData data=new IntentData{Version=1,Id=sale.Id.ToString("D"),Utc=sale.CreatedUtc.ToString("o",System.Globalization.CultureInfo.InvariantCulture),Lines=lines.ToArray(),StockLocal=sale.StockLocal,StockFingerprint=sale.StockLocal==null?null:DondeMonin.Alfa06.Inventory.StockIdentity.Fingerprint(sale.StockLocal,sale.Fingerprint),Payment=sale.Payment,PaymentFingerprint=sale.Payment==null?null:sale.Payment.Fingerprint(sale.Fingerprint)};
            string temp=PendingPath+"."+Guid.NewGuid().ToString("N")+".tmp";
            using(FileStream file=new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None,4096,FileOptions.WriteThrough))
            {new DataContractJsonSerializer(typeof(IntentData)).WriteObject(file,data);file.Flush(true);}
            File.Move(temp,PendingPath); // No reemplaza una solicitud existente.
        }
        public void Archive(SaleRequest sale)
        {
            SaleRequest existing=Load();
            if(existing==null)return;
            if(existing.Fingerprint!=sale.Fingerprint||existing.StockLocal!=sale.StockLocal||!DondeMonin.Alfa05.Cash.CashPlan.Same(existing.Payment,sale.Payment))throw new InvalidOperationException("Solicitud pendiente distinta");
            File.Move(PendingPath,Path.Combine(folder,"confirmada-"+sale.Id.ToString("N")+"-"+Guid.NewGuid().ToString("N")+".json"));
        }
    }
}
