using System;
using System.Globalization;
using System.IO;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Security.Cryptography;
using System.Text;
using DondeMonin.Alfa01.Infrastructure;

namespace DondeMonin.Alfa06.Inventory
{
    [DataContract] public sealed class StockCommand
    {
        [DataMember] public string Id {get;private set;}
        [DataMember] public string Local {get;private set;}
        [DataMember] public string Label {get;private set;}
        [DataMember] public string Code {get;private set;}
        [DataMember] public string Kind {get;private set;}
        [DataMember] public long Delta {get;private set;}
        [DataMember] public long Minimum {get;private set;}
        [DataMember] public bool Tracked {get;private set;}
        [DataMember] public string Policy {get;private set;}
        [DataMember] public string Reason {get;private set;}
        [DataMember] public string Utc {get;private set;}
        public StockCommand(Guid id,string local,string label,string code,string kind,long delta,long minimum,bool tracked,string policy,string reason)
        {Id=id.ToString("D");Local=local;Label=label??"";Code=code??"";Kind=kind;Delta=delta;Minimum=minimum;Tracked=tracked;Policy=policy;Reason=reason;Utc=DateTime.UtcNow.ToString("o",CultureInfo.InvariantCulture);Validate();}
        public void Validate()
        {
            StockIdentity.Validate(Local);StockIdentity.Validate(Id);DateTime utc;
            if(!DateTime.TryParse(Utc,CultureInfo.InvariantCulture,DateTimeStyles.RoundtripKind,out utc)||utc.Kind!=DateTimeKind.Utc)throw new InvalidDataException("Fecha UTC invalida");
            if(Kind!="BIND"&&Kind!="INIT"&&Kind!="IN"&&Kind!="OUT"&&Kind!="WASTE"&&Kind!="ADJUST"&&Kind!="SET")throw new ArgumentException("Tipo de inventario invalido");
            if(Code==null||Label==null||Reason==null||Reason.Length>160||String.IsNullOrWhiteSpace(Reason)||Reason.IndexOf('\0')>=0||Code.Length>40||Label.Length>40||Code.IndexOf('\0')>=0||Label.IndexOf('\0')>=0)throw new ArgumentException("Producto, local o motivo invalido");
            if(Kind=="BIND"){if(String.IsNullOrWhiteSpace(Label)||Delta!=0)throw new ArgumentException("Identificacion local requerida");}
            else if(String.IsNullOrWhiteSpace(Code))throw new ArgumentException("Codigo requerido");
            if(Delta < -1000000000L||Delta>1000000000L||Minimum<0||Minimum>1000000000L||(Policy!="REJECT"&&Policy!="ALLOW_NEGATIVE"))throw new ArgumentException("Cantidad, minimo o politica fuera de limites");
            if(Kind=="INIT"&&Delta<0||Kind=="IN"&&Delta<=0||(Kind=="OUT"||Kind=="WASTE")&&Delta>=0||Kind=="ADJUST"&&Delta==0||Kind=="SET"&&Delta!=0)throw new ArgumentException("Signo de movimiento invalido");
        }
        public string Fingerprint(){Validate();using(var bytes=new MemoryStream())using(var w=new BinaryWriter(bytes,Encoding.UTF8)){w.Write(1);foreach(string s in new[]{Id,Local,Label,Code,Kind,Policy,Reason,Utc})w.Write(s);w.Write(Delta);w.Write(Minimum);w.Write(Tracked);w.Flush();using(var hash=SHA256.Create())return BitConverter.ToString(hash.ComputeHash(bytes.ToArray())).Replace("-","");}}
    }
    public static class StockIdentity
    {
        public static void Validate(string value){Guid id;if(!Guid.TryParse(value,out id)||id==Guid.Empty||value!=id.ToString("D"))throw new ArgumentException("UUID de inventario invalido");}
        public static string Fingerprint(string local,string saleFingerprint){Validate(local);using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes("STOCK1:"+local+":"+saleFingerprint))).Replace("-","");}
    }
    [DataContract] sealed class StockEnvelope
    {
        [DataMember] internal int Version;
        [DataMember] internal StockCommand Command;
        [DataMember] internal string Hash;
    }
    public sealed class StockJournal
    {
        readonly string folder;
        public StockJournal(string profile){folder=ProjectPaths.Inside(profile);Directory.CreateDirectory(folder);}
        public string PendingPath {get{return Path.Combine(folder,"stock-pendiente.json");}}
        public StockCommand Load(){if(!File.Exists(PendingPath))return null;using(var file=File.OpenRead(PendingPath)){if(file.Length>16384)throw new InvalidDataException("Pendiente de stock demasiado grande");var e=(StockEnvelope)new DataContractJsonSerializer(typeof(StockEnvelope)).ReadObject(file);if(e==null||e.Version!=1||e.Command==null||e.Hash!=e.Command.Fingerprint())throw new InvalidDataException("Pendiente stock no integro");return e.Command;}}
        public void Save(StockCommand command){command.Validate();var previous=Load();if(previous!=null){if(previous.Fingerprint()!=command.Fingerprint())throw new InvalidOperationException("Resolver stock pendiente");return;}string temp=PendingPath+"."+Guid.NewGuid().ToString("N")+".tmp";using(var file=new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None,4096,FileOptions.WriteThrough)){new DataContractJsonSerializer(typeof(StockEnvelope)).WriteObject(file,new StockEnvelope{Version=1,Command=command,Hash=command.Fingerprint()});file.Flush(true);}File.Move(temp,PendingPath);}
        public void Archive(StockCommand command){var previous=Load();if(previous==null)return;if(previous.Fingerprint()!=command.Fingerprint())throw new InvalidOperationException("Stock pendiente diferente");File.Move(PendingPath,Path.Combine(folder,"stock-ok-"+command.Id+"-"+Guid.NewGuid().ToString("N")+".json"));}
    }
    public sealed class StockLocal {public string Id,Label;}
    public sealed class StockRow {public string ProductId,Code,Name,Policy;public long Quantity,Minimum;public bool Initialized,Tracked;public bool Low {get{return Initialized&&Tracked&&Quantity<=Minimum;}}}
    public sealed class StockMovement {public string Id,Local,ProductId,Code,Name,Utc,Kind,Reference,Reason;public long Delta,Balance,Price;}
}
