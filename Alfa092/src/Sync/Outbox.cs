using System;
using System.IO;
using System.Text;
using System.Collections.Generic;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using DondeMonin.Alfa01.Persistence;
using DondeMonin.Alfa01.Domain;

namespace DondeMonin.Alfa08.Sync
{
    [DataContract] internal sealed class ExportLine {
        [DataMember] public string code;
        [DataMember] public long price;
        [DataMember] public int quantity;
        [DataMember] public string treatment;
        [DataMember] public int rate_bp;
    }
    [DataContract] internal sealed class ExportSale {
        [DataMember] public long total;
        [DataMember] public ExportLine[] lines;
        [DataMember] public string business_date;
        [DataMember] public string zone;
        [DataMember] public ExportPayment payment;
    }
    // No red en este ensamblado. Worker externo, solo perfiles de laboratorio habilitados.
    public static class Outbox {
        public static void ValidateLabel(string label) {
            if(String.IsNullOrEmpty(label)||!Regex.IsMatch(label,"\\A[A-Za-z0-9][A-Za-z0-9_-]{0,39}\\z"))throw new ArgumentException("Codigo de local invalido");
        }
        static void ValidateUuid(string value) {
            Guid parsed;
            if(String.IsNullOrEmpty(value)||!Guid.TryParse(value,out parsed)||parsed==Guid.Empty||value!=parsed.ToString("D"))throw new ArgumentException("UUID de instalacion invalido");
        }
        internal static void Ensure(Db db) {
            db.Exec("BEGIN IMMEDIATE");
            try {
                if(db.ScalarLong("SELECT count(*) FROM sqlite_master WHERE name='sync_outbox'")!=0&&db.ScalarLong("SELECT count(*) FROM sqlite_master WHERE name='sync_schema'")==0)throw new InvalidDataException("Perfil de transporte anterior; conservarlo y usar laboratorio 0.9.2 nuevo");
                db.Exec("CREATE TABLE IF NOT EXISTS sync_installation(id INTEGER PRIMARY KEY CHECK(id=1),device_id TEXT NOT NULL UNIQUE,truck_id TEXT NOT NULL UNIQUE,label TEXT NOT NULL CHECK(length(label) BETWEEN 1 AND 40 AND label NOT GLOB '*[^A-Za-z0-9_-]*'))");
                db.Exec("CREATE TABLE IF NOT EXISTS sync_outbox(sequence INTEGER PRIMARY KEY AUTOINCREMENT,event_id TEXT NOT NULL UNIQUE,device_id TEXT NOT NULL,truck_id TEXT NOT NULL,reference TEXT NOT NULL,type TEXT NOT NULL,schema_version INTEGER NOT NULL,occurred_utc TEXT NOT NULL,payload TEXT NOT NULL,payload_hash TEXT NOT NULL,state TEXT NOT NULL DEFAULT 'PENDING' CHECK(state IN ('PENDING','ACKNOWLEDGED','FAILED_REVIEW','AUTH_REQUIRED')),attempts INTEGER NOT NULL DEFAULT 0 CHECK(attempts>=0),next_attempt_utc TEXT,last_error_code TEXT,acknowledged_utc TEXT,central_receipt TEXT,UNIQUE(type,reference),CHECK(state<>'ACKNOWLEDGED' OR (acknowledged_utc IS NOT NULL AND central_receipt IS NOT NULL)))");
                db.Exec("CREATE TABLE IF NOT EXISTS sync_schema(version INTEGER PRIMARY KEY CHECK(version=4))");
                if(db.ScalarLong("SELECT count(*) FROM sync_schema")==0)db.Exec("INSERT INTO sync_schema VALUES(4)");
                db.Exec("CREATE TRIGGER IF NOT EXISTS sync_identity_update BEFORE UPDATE ON sync_installation BEGIN SELECT RAISE(ABORT,'IDENTITY_IMMUTABLE'); END");
                db.Exec("CREATE TRIGGER IF NOT EXISTS sync_identity_delete BEFORE DELETE ON sync_installation BEGIN SELECT RAISE(ABORT,'IDENTITY_IMMUTABLE'); END");
                db.Exec("CREATE TRIGGER IF NOT EXISTS sync_event_update BEFORE UPDATE OF event_id,device_id,truck_id,reference,type,schema_version,occurred_utc,payload,payload_hash,sequence ON sync_outbox BEGIN SELECT RAISE(ABORT,'EVENT_IMMUTABLE'); END");
                db.Exec("CREATE TRIGGER IF NOT EXISTS sync_event_delete BEFORE DELETE ON sync_outbox BEGIN SELECT RAISE(ABORT,'EVENT_IMMUTABLE'); END");
                Validate(db);db.Exec("COMMIT");
            } catch {try{db.Exec("ROLLBACK");}catch{}throw;}
        }
        public static void EnableLaboratory(string path,string label) {
            EnableLaboratory(path,label,Guid.NewGuid().ToString("D"),Guid.NewGuid().ToString("D"));
        }
        public static void EnableLaboratory(string path,string label,string truckId,string deviceId) {
            ValidateLabel(label);ValidateUuid(truckId);ValidateUuid(deviceId);
            if(truckId==deviceId)throw new ArgumentException("UUID de local y dispositivo deben diferir");
            using(var db=new Db(path,false,false)) {
                db.Exec("BEGIN IMMEDIATE");try {
                    if(db.ScalarLong("SELECT count(*) FROM sales")!=0||db.ScalarLong("SELECT count(*) FROM sync_installation")!=0)throw new InvalidOperationException("Solo perfil nuevo sin ventas ni identidad");
                    if(db.ScalarLong("SELECT count(*) FROM stock_local")!=0||db.ScalarLong("SELECT count(*) FROM cash_commands")!=0)throw new InvalidOperationException("Habilitar antes de inventario/caja; no inventar historicos");
                    if(db.ScalarLong("SELECT count(*) FROM sqlite_master WHERE name='purchases'")!=0&&db.ScalarLong("SELECT count(*) FROM purchases")!=0)throw new InvalidOperationException("Habilitar antes de compras; no inventar historicos");
                    db.Exec("INSERT INTO sync_installation VALUES(1,?,?,?)",deviceId,truckId,label);
                    var codes=new List<string>();using(var r=db.Query("SELECT code FROM products ORDER BY code"))while(r.Row())codes.Add(r.Text(0));
                    foreach(string code in codes)OperationEvents.Product(db,code);
                    db.Exec("COMMIT");
                }catch{try{db.Exec("ROLLBACK");}catch{}throw;}
            }
        }
        internal static void Capture(Db db,SaleRequest sale) {
            if(db.ScalarLong("SELECT count(*) FROM sync_installation")==0)return;
            string device=db.ScalarText("SELECT device_id FROM sync_installation"),truck=db.ScalarText("SELECT truck_id FROM sync_installation");
            var lines=new List<ExportLine>();int position=0;
            foreach(var x in sale.Lines) {
                using(var r=db.Query("SELECT treatment,rate_bp FROM sale_tax WHERE sale_id=? AND position=?",sale.Id.ToString("D"),position++)) {
                    if(!r.Row())throw new InvalidDataException("Snapshot tributario ausente");
                    lines.Add(new ExportLine{code=x.Product.Code,price=x.Product.Price,quantity=x.Quantity,treatment=r.Text(0),rate_bp=(int)r.Long(1)});
                }
            }
            string payload;
            var payment=sale.Payment;
            ExportPayment exportPay=null;
            if(payment!=null){
                exportPay=new ExportPayment{shift_id=payment.ShiftId,cash=payment.Cash,card=payment.Card,transfer=payment.Transfer,received=payment.Received};
                if(payment.HasCardBreakdown){exportPay.debit=payment.Debit;exportPay.credit=payment.Credit;}
            }
            var data=new ExportSale{total=sale.Total,lines=lines.ToArray(),business_date=TimeZoneInfo.ConvertTimeFromUtc(sale.CreatedUtc,TimeZoneInfo.FindSystemTimeZoneById("Pacific SA Standard Time")).ToString("yyyy-MM-dd",System.Globalization.CultureInfo.InvariantCulture),zone="Pacific SA Standard Time",payment=exportPay};
            payload=Serialize(data);Insert(db,"SALE_CONFIRMED",sale.Id.ToString("D"),sale.CreatedUtc.ToString("o"),payload,2,device,truck);
        }
        internal static bool Enabled(Db db){return db.ScalarLong("SELECT count(*) FROM sqlite_master WHERE name='sync_installation' AND type='table'")!=0&&db.ScalarLong("SELECT count(*) FROM sync_installation")==1;}
        internal static string Serialize(object data){using(var m=new MemoryStream()){new DataContractJsonSerializer(data.GetType()).WriteObject(m,data);return Encoding.UTF8.GetString(m.ToArray());}}
        internal static void Insert(Db db,string type,string reference,string utc,string payload,int version,string device,string truck){
            string hash;using(var h=SHA256.Create())hash=BitConverter.ToString(h.ComputeHash(Encoding.UTF8.GetBytes(payload))).Replace("-","").ToLowerInvariant();
            db.Exec("INSERT INTO sync_outbox(event_id,device_id,truck_id,reference,type,schema_version,occurred_utc,payload,payload_hash) VALUES(?,?,?,?,?,?,?,?,?)",Guid.NewGuid().ToString("D"),device,truck,reference,type,version,utc,payload,hash);
        }
        internal static void Record(Db db,string type,string reference,string utc,object data){if(!Enabled(db))return;Insert(db,type,reference,utc,Serialize(data),1,db.ScalarText("SELECT device_id FROM sync_installation"),db.ScalarText("SELECT truck_id FROM sync_installation"));}
        internal static void AssertLocal(Db db,string local,string label){if(Enabled(db)&&(db.ScalarText("SELECT truck_id FROM sync_installation")!=local||label!=null&&db.ScalarText("SELECT label FROM sync_installation")!=label))throw new InvalidOperationException("Origen sync no coincide con local");}
        internal static void Validate(Db db){
            if(db.ScalarLong("SELECT count(*) FROM sync_schema")!=1||db.ScalarLong("SELECT version FROM sync_schema")!=4||db.ScalarLong("SELECT count(*) FROM sqlite_master WHERE type='trigger' AND name IN ('sync_identity_update','sync_identity_delete','sync_event_update','sync_event_delete')")!=4)throw new InvalidDataException("Outbox incompatible");
            if(Enabled(db)){string label=db.ScalarText("SELECT label FROM sync_installation");if(!Regex.IsMatch(label,"\\A[A-Za-z0-9][A-Za-z0-9_-]{0,39}\\z"))throw new InvalidDataException("Codigo de instalacion invalido");}
            if(db.ScalarLong("SELECT count(*) FROM sync_outbox o WHERE NOT EXISTS(SELECT 1 FROM sync_installation i WHERE i.device_id=o.device_id AND i.truck_id=o.truck_id)")!=0)throw new InvalidDataException("Origen outbox inconsistente");
            if(Enabled(db)&&db.ScalarLong("SELECT count(*) FROM sales s WHERE NOT EXISTS(SELECT 1 FROM sync_outbox o WHERE o.type='SALE_CONFIRMED' AND o.reference=s.id)")!=0)throw new InvalidDataException("Venta sin outbox");
            if(Enabled(db)){
                if(db.ScalarLong("SELECT count(*) FROM stock_movements m WHERE NOT EXISTS(SELECT 1 FROM sync_outbox o WHERE o.type='STOCK_MOVEMENT' AND o.reference=m.id)")!=0)throw new InvalidDataException("Movimiento sin outbox");
                if(db.ScalarLong("SELECT count(*) FROM cash_commands c WHERE NOT EXISTS(SELECT 1 FROM sync_outbox o WHERE o.reference=c.id AND o.type=CASE c.kind WHEN 'OPEN' THEN 'CASH_OPEN' WHEN 'CLOSE' THEN 'CASH_CLOSE' ELSE 'CASH_MOVEMENT' END)")!=0)throw new InvalidDataException("Caja sin outbox");
                if(db.ScalarLong("SELECT count(*) FROM sqlite_master WHERE name='sale_voids'")!=0&&db.ScalarLong("SELECT count(*) FROM sale_voids v WHERE NOT EXISTS(SELECT 1 FROM sync_outbox o WHERE o.type='SALE_VOIDED' AND o.reference=v.id)")!=0)throw new InvalidDataException("Anulacion sin outbox");
                if(db.ScalarLong("SELECT count(*) FROM sqlite_master WHERE name='purchases'")!=0&&db.ScalarLong("SELECT count(*) FROM purchases p WHERE NOT EXISTS(SELECT 1 FROM sync_outbox o WHERE o.type='PURCHASE_RECORDED' AND o.reference=p.id)")!=0)throw new InvalidDataException("Compra sin outbox");
                if(db.ScalarLong("SELECT count(*) FROM sqlite_master WHERE name='purchase_history'")!=0&&db.ScalarLong("SELECT count(*) FROM purchase_history h WHERE h.action IN ('REVIEW','VOID') AND NOT EXISTS(SELECT 1 FROM sync_outbox o WHERE o.reference=h.id AND o.type=CASE h.action WHEN 'VOID' THEN 'PURCHASE_VOIDED' ELSE 'PURCHASE_REVIEWED' END)")!=0)throw new InvalidDataException("Revision/anulacion de compra sin outbox");
                using(var rows=db.Query("SELECT payload,payload_hash FROM sync_outbox"))while(rows.Row()){
                    string actual;using(var h=SHA256.Create())actual=BitConverter.ToString(h.ComputeHash(Encoding.UTF8.GetBytes(rows.Text(0)))).Replace("-","").ToLowerInvariant();
                    if(actual!=rows.Text(1))throw new InvalidDataException("Payload outbox no integro");
                }
            }
        }
    }
}
