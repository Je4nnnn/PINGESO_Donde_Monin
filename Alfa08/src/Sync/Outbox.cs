using System;
using System.IO;
using System.Text;
using System.Collections.Generic;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Security.Cryptography;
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
    }
    // No red en este ensamblado. Worker externo, solo perfiles de laboratorio habilitados.
    public static class Outbox {
        internal static void Ensure(Db db) {
            db.Exec("BEGIN IMMEDIATE");
            try {
                db.Exec("CREATE TABLE IF NOT EXISTS sync_installation(id INTEGER PRIMARY KEY CHECK(id=1),device_id TEXT NOT NULL UNIQUE,truck_id TEXT NOT NULL UNIQUE,label TEXT NOT NULL CHECK(label IN ('FoodTruck01','FoodTruck02','FoodTruck03')))");
                db.Exec("CREATE TABLE IF NOT EXISTS sync_outbox(sequence INTEGER PRIMARY KEY AUTOINCREMENT,event_id TEXT NOT NULL UNIQUE,device_id TEXT NOT NULL,truck_id TEXT NOT NULL,reference TEXT NOT NULL UNIQUE,type TEXT NOT NULL,schema_version INTEGER NOT NULL,occurred_utc TEXT NOT NULL,payload TEXT NOT NULL,payload_hash TEXT NOT NULL,state TEXT NOT NULL DEFAULT 'PENDING',attempts INTEGER NOT NULL DEFAULT 0,next_attempt_utc TEXT,last_error_code TEXT,acknowledged_utc TEXT,central_receipt TEXT)");
                db.Exec("CREATE TRIGGER IF NOT EXISTS sync_identity_update BEFORE UPDATE ON sync_installation BEGIN SELECT RAISE(ABORT,'IDENTITY_IMMUTABLE'); END");
                db.Exec("CREATE TRIGGER IF NOT EXISTS sync_identity_delete BEFORE DELETE ON sync_installation BEGIN SELECT RAISE(ABORT,'IDENTITY_IMMUTABLE'); END");
                db.Exec("CREATE TRIGGER IF NOT EXISTS sync_event_update BEFORE UPDATE OF event_id,device_id,truck_id,reference,type,schema_version,occurred_utc,payload,payload_hash,sequence ON sync_outbox BEGIN SELECT RAISE(ABORT,'EVENT_IMMUTABLE'); END");
                db.Exec("CREATE TRIGGER IF NOT EXISTS sync_event_delete BEFORE DELETE ON sync_outbox BEGIN SELECT RAISE(ABORT,'EVENT_IMMUTABLE'); END");
                db.Exec("COMMIT");
            } catch {try{db.Exec("ROLLBACK");}catch{}throw;}
        }
        public static void EnableLaboratory(string path,string label) {
            if(label!="FoodTruck01"&&label!="FoodTruck02"&&label!="FoodTruck03")throw new ArgumentException("Origen no permitido");
            using(var db=new Db(path,false,false)) {
                db.Exec("BEGIN IMMEDIATE");try {
                    if(db.ScalarLong("SELECT count(*) FROM sales")!=0||db.ScalarLong("SELECT count(*) FROM sync_installation")!=0)throw new InvalidOperationException("Solo perfil nuevo sin ventas ni identidad");
                    db.Exec("INSERT INTO sync_installation VALUES(1,?,?,?)",Guid.NewGuid().ToString("D"),Guid.NewGuid().ToString("D"),label);db.Exec("COMMIT");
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
            using(var m=new MemoryStream()){new DataContractJsonSerializer(typeof(ExportSale)).WriteObject(m,new ExportSale{total=sale.Total,lines=lines.ToArray(),business_date=TimeZoneInfo.ConvertTimeFromUtc(sale.CreatedUtc,TimeZoneInfo.FindSystemTimeZoneById("Pacific SA Standard Time")).ToString("yyyy-MM-dd",System.Globalization.CultureInfo.InvariantCulture),zone="Pacific SA Standard Time"});payload=Encoding.UTF8.GetString(m.ToArray());}
            string hash;using(var h=SHA256.Create())hash=BitConverter.ToString(h.ComputeHash(Encoding.UTF8.GetBytes(payload))).Replace("-","").ToLowerInvariant();
            db.Exec("INSERT INTO sync_outbox(event_id,device_id,truck_id,reference,type,schema_version,occurred_utc,payload,payload_hash) VALUES(?,?,?,?,?,1,?,?,?)",Guid.NewGuid().ToString("D"),device,truck,sale.Id.ToString("D"),"SALE_CONFIRMED",sale.CreatedUtc.ToString("o"),payload,hash);
        }
    }
}
