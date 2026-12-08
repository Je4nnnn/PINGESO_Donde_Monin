using System;
using System.Globalization;
using System.IO;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Security.Cryptography;
using System.Text;
using DondeMonin.Alfa01.Infrastructure;

namespace DondeMonin.Alfa05.Cash
{
    [DataContract] public sealed class CashPlan
    {
        [DataMember] public string ShiftId {get;private set;}
        [DataMember] public long Cash {get;private set;}
        [DataMember] public long Card {get;private set;}
        [DataMember] public long Transfer {get;private set;}
        [DataMember] public long Received {get;private set;}
        [DataMember] public long Debit {get;private set;}
        [DataMember] public long Credit {get;private set;}
        [DataMember] public bool HasCardBreakdown {get;private set;}
        public long Change {get{return checked(Received-Cash);}}
        public CashPlan(string shift,long cash,long card,long transfer,long received)
        {ShiftId=shift;Cash=cash;Card=card;Transfer=transfer;Received=received;Debit=0;Credit=0;HasCardBreakdown=false;Validate(checked(cash+card+transfer));}
        public CashPlan(string shift,long cash,long debit,long credit,long transfer,long received)
        {if(debit<0||credit<0)throw new ArgumentException("Tarjeta negativa");ShiftId=shift;Cash=cash;Debit=debit;Credit=credit;Card=checked(debit+credit);Transfer=transfer;Received=received;HasCardBreakdown=true;Validate(checked(cash+Card+transfer));}
        public void Validate(long total)
        {
            Guid id;if(!Guid.TryParse(ShiftId,out id)||id==Guid.Empty||total<1||total>1000000000000L)throw new ArgumentException("Turno o total invalido");
            foreach(long value in new[]{Cash,Card,Transfer,Received,Debit,Credit})if(value<0||value>1000000000000L)throw new ArgumentException("Pago fuera de limites");
            if(HasCardBreakdown&&checked(Debit+Credit)!=Card)throw new ArgumentException("Debito y credito no suman tarjeta");
            if(checked(Cash+Card+Transfer)!=total||Received<Cash||(Cash==0&&Received!=0))throw new ArgumentException("Pagos no cuadran o efectivo insuficiente");
            if(ShiftId!=id.ToString("D"))throw new ArgumentException("Turno no canonico");
        }
        public static bool Same(CashPlan a,CashPlan b)
        {return a==null?b==null:b!=null&&a.ShiftId==b.ShiftId&&a.Cash==b.Cash&&a.Card==b.Card&&a.Transfer==b.Transfer&&a.Received==b.Received&&a.HasCardBreakdown==b.HasCardBreakdown&&a.Debit==b.Debit&&a.Credit==b.Credit;}
        public string Fingerprint(string saleFingerprint)
        {
            using(var bytes=new MemoryStream())using(var writer=new BinaryWriter(bytes,Encoding.UTF8)){
                writer.Write(1);writer.Write(saleFingerprint);writer.Write(ShiftId);writer.Write(Cash);writer.Write(Card);writer.Write(Transfer);writer.Write(Received);writer.Flush();
                using(var hash=SHA256.Create())return BitConverter.ToString(hash.ComputeHash(bytes.ToArray())).Replace("-","");
            }
        }
    }
    [DataContract] public sealed class CashCommand
    {
        [DataMember] public string Id {get;private set;}
        [DataMember] public string Kind {get;private set;}
        [DataMember] public string ShiftId {get;private set;}
        [DataMember] public string Truck {get;private set;}
        [DataMember] public string Operator {get;private set;}
        [DataMember] public string Reason {get;private set;}
        [DataMember] public long Amount {get;private set;}
        [DataMember] public string Utc {get;private set;}
        public CashCommand(Guid id,string kind,Guid shift,string truck,string actor,long amount,string reason)
        {Id=id.ToString("D");Kind=kind;ShiftId=shift.ToString("D");Truck=truck??"";Operator=actor??"";Amount=amount;Reason=reason??"";Utc=DateTime.UtcNow.ToString("o",CultureInfo.InvariantCulture);Validate();}
        public void Validate()
        {
            Guid id,shift;DateTime utc;
            if(!Guid.TryParse(Id,out id)||id==Guid.Empty||Id!=id.ToString("D")||!Guid.TryParse(ShiftId,out shift)||shift==Guid.Empty||ShiftId!=shift.ToString("D")||!DateTime.TryParse(Utc,CultureInfo.InvariantCulture,DateTimeStyles.RoundtripKind,out utc)||utc.Kind!=DateTimeKind.Utc)throw new InvalidDataException("Comando de caja invalido");
            if(Kind!="OPEN"&&Kind!="IN"&&Kind!="OUT"&&Kind!="CLOSE")throw new ArgumentException("Accion de caja invalida");
            if(Amount<0||Amount>1000000000000L||((Kind=="IN"||Kind=="OUT")&&Amount==0))throw new ArgumentException("Importe de caja invalido");
            if(Truck==null||Operator==null||Reason==null||Truck.Length>40||Operator.Length>40||Reason.Length>160||Truck.IndexOf('\0')>=0||Operator.IndexOf('\0')>=0||Reason.IndexOf('\0')>=0)throw new ArgumentException("Campos de caja invalidos");
            if(Kind=="OPEN"&&(String.IsNullOrWhiteSpace(Truck)||String.IsNullOrWhiteSpace(Operator)||Id!=ShiftId))throw new ArgumentException("Identificacion de apertura requerida");
            if((Kind=="IN"||Kind=="OUT")&&String.IsNullOrWhiteSpace(Reason))throw new ArgumentException("Motivo obligatorio");
        }
        public string Fingerprint()
        {
            Validate();using(var bytes=new MemoryStream()){
                using(var writer=new BinaryWriter(bytes,Encoding.UTF8)){writer.Write(1);foreach(string s in new[]{Id,Kind,ShiftId,Truck,Operator,Reason,Utc})writer.Write(s);writer.Write(Amount);writer.Flush();using(var hash=SHA256.Create())return BitConverter.ToString(hash.ComputeHash(bytes.ToArray())).Replace("-","");}
            }
        }
    }
    [DataContract] internal sealed class CashEnvelope
    {
        [DataMember] internal int Version;
        [DataMember] internal CashCommand Command;
        [DataMember] internal string Hash;
    }
    public sealed class CashJournal
    {
        readonly string folder;
        public CashJournal(string folder){this.folder=ProjectPaths.Inside(folder);Directory.CreateDirectory(this.folder);}
        public string PendingPath {get{return Path.Combine(folder,"caja-pendiente.json");}}
        public CashCommand Load()
        {
            if(!File.Exists(PendingPath))return null;
            using(var file=File.OpenRead(PendingPath)){if(file.Length>16384)throw new InvalidDataException("Comando de caja excede limite");var envelope=(CashEnvelope)new DataContractJsonSerializer(typeof(CashEnvelope)).ReadObject(file);if(envelope==null||envelope.Version!=1||envelope.Command==null)throw new InvalidDataException("Caja pendiente ilegible");envelope.Command.Validate();if(envelope.Hash!=envelope.Command.Fingerprint())throw new InvalidDataException("Caja pendiente no integra");return envelope.Command;}
        }
        public void Save(CashCommand command)
        {
            command.Validate();var previous=Load();if(previous!=null){if(previous.Fingerprint()!=command.Fingerprint())throw new InvalidOperationException("Resolver caja pendiente antes de otra accion");return;}
            string temp=PendingPath+"."+Guid.NewGuid().ToString("N")+".tmp";
            using(var file=new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None,4096,FileOptions.WriteThrough)){new DataContractJsonSerializer(typeof(CashEnvelope)).WriteObject(file,new CashEnvelope{Version=1,Command=command,Hash=command.Fingerprint()});file.Flush(true);}File.Move(temp,PendingPath);
        }
        public void Archive(CashCommand command)
        {
            var previous=Load();if(previous==null)return;if(previous.Fingerprint()!=command.Fingerprint())throw new InvalidOperationException("Caja pendiente diferente");
            File.Move(PendingPath,Path.Combine(folder,"caja-confirmada-"+command.Id+"-"+Guid.NewGuid().ToString("N")+".json"));
        }
        public void ArchiveRejected(CashCommand command){
            var previous=Load();if(previous==null)return;if(previous.Fingerprint()!=command.Fingerprint())throw new InvalidOperationException("Caja pendiente diferente");
            File.Move(PendingPath,Path.Combine(folder,"caja-no-aplicada-"+command.Id+"-"+Guid.NewGuid().ToString("N")+".json"));
        }
    }
    public sealed class CashSummary
    {
        public string Id,Truck,Operator,OpenedUtc,ClosedUtc;
        public long Opening,Gross,Sales,Cash,Card,Debit,Credit,Transfer,Entries,Exits,Expected,Counted,Difference;
        public bool Closed {get{return ClosedUtc!=null;}}
    }
}
