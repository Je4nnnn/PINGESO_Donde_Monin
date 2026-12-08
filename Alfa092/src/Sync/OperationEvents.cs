using System;
using System.Runtime.Serialization;
using DondeMonin.Alfa01.Persistence;
namespace DondeMonin.Alfa08.Sync {
    [DataContract] internal sealed class ExportPayment {
        [DataMember] public string shift_id;
        [DataMember] public long cash,card,transfer,received;
        [DataMember(EmitDefaultValue=false)] public long? debit,credit;
    }
    [DataContract] internal sealed class ProductSnapshot {
        [DataMember] public string product_id,code,name,sale_type,treatment;
        [DataMember] public long price,revision,rate_bp;
        [DataMember] public bool active;
    }
    [DataContract] internal sealed class MovementSnapshot {
        [DataMember] public string movement_id,local_id,product_id,code,kind,source_reference,sale_id;
        [DataMember] public long delta,balance,position;
    }
    [DataContract] internal sealed class OpenSnapshot {
        [DataMember] public string shift_id;
        [DataMember] public long opening;
    }
    [DataContract] internal sealed class CashMovementSnapshot {
        [DataMember] public string shift_id,kind;
        [DataMember] public long amount;
    }
    [DataContract] internal sealed class CloseSnapshot {
        [DataMember] public string shift_id;
        [DataMember] public long opening,gross,sales,cash,card,transfer,entries,exits,expected,counted,difference;
        [DataMember(EmitDefaultValue=false)] public long? debit,credit;
    }
    [DataContract] internal sealed class SaleVoidSnapshot {
        [DataMember] public string void_id,sale_id,reason,cash_compensation;
        [DataMember] public bool restored_stock;
        [DataMember] public long cash_amount;
    }
    [DataContract] internal sealed class PurchaseRecordedSnapshot {
        [DataMember] public string purchase_id,local_code,supplier_id,supplier_name,doc_type,folio,issue_date,tax_period,evidence_ref,review_status;
        [DataMember] public long net,vat,total;
    }
    [DataContract] internal sealed class PurchaseReviewedSnapshot {
        [DataMember] public string purchase_id,review_status,evidence_ref,note,actor;
        [DataMember] public long revision;
    }
    [DataContract] internal sealed class PurchaseVoidedSnapshot {
        [DataMember] public string purchase_id,reason,actor;
        [DataMember] public long revision;
    }
    internal static class OperationEvents {
        internal static void Product(Db db,string code){
            if(!Outbox.Enabled(db))return;
            var p=DondeMonin.Alfa03.Catalog.ProductCatalog.Read(db,code);string treatment="SIN_CLASIFICAR";
            using(var r=db.Query("SELECT treatment FROM tax_products WHERE code=?",code))if(r.Row())treatment=r.Text(0);
            Outbox.Record(db,"PRODUCT_SNAPSHOT",Guid.NewGuid().ToString("D"),DateTime.UtcNow.ToString("o"),new ProductSnapshot{product_id=p.Id,code=p.Values.Code,name=p.Values.Description,price=p.Values.Price,revision=p.Revision,active=p.Values.Active,sale_type=p.Values.SaleType,treatment=treatment,rate_bp=treatment=="AFECTA"?db.ScalarLong("SELECT rate_bp FROM report_settings WHERE id=1"):0});
        }
        internal static void Movement(Db db,string id){
            if(!Outbox.Enabled(db))return;
            using(var r=db.Query("SELECT local_id,product_id,code,delta,balance,kind,reference,COALESCE(sale_id,''),COALESCE(position,-1),created_utc FROM stock_movements WHERE id=?",id)){
                if(!r.Row())throw new InvalidOperationException("Movimiento no confirmado");Outbox.AssertLocal(db,r.Text(0),null);
                Outbox.Record(db,"STOCK_MOVEMENT",id,r.Text(9),new MovementSnapshot{movement_id=id,local_id=r.Text(0),product_id=r.Text(1),code=r.Text(2),delta=r.Long(3),balance=r.Long(4),kind=r.Text(5),source_reference=r.Text(6),sale_id=r.Text(7),position=r.Long(8)});
            }
        }
        internal static void Cash(Db db,DondeMonin.Alfa05.Cash.CashCommand c){
            if(!Outbox.Enabled(db))return;
            string label=db.ScalarText("SELECT truck FROM cash_shifts WHERE id=?",c.ShiftId);
            if(label!=db.ScalarText("SELECT label FROM sync_installation"))throw new InvalidOperationException("Caja de otro origen");
            if(c.Kind=="OPEN")Outbox.Record(db,"CASH_OPEN",c.Id,c.Utc,new OpenSnapshot{shift_id=c.ShiftId,opening=c.Amount});
            else if(c.Kind=="CLOSE"){
                var s=DondeMonin.Alfa05.Cash.CashService.Read(db,c.ShiftId);
                var snap=new CloseSnapshot{shift_id=c.ShiftId,opening=s.Opening,gross=s.Gross,sales=s.Sales,cash=s.Cash,card=s.Card,transfer=s.Transfer,entries=s.Entries,exits=s.Exits,expected=s.Expected,counted=s.Counted,difference=s.Difference};
                if(s.Debit>0||s.Credit>0){snap.debit=s.Debit;snap.credit=s.Credit;}
                Outbox.Record(db,"CASH_CLOSE",c.Id,s.ClosedUtc,snap);
            }else Outbox.Record(db,"CASH_MOVEMENT",c.Id,c.Utc,new CashMovementSnapshot{shift_id=c.ShiftId,kind=c.Kind,amount=c.Amount});
        }
        internal static void SaleVoid(Db db,DondeMonin.Alfa086.Sales.SaleVoidRecord v){
            if(!Outbox.Enabled(db))return;
            Outbox.Record(db,"SALE_VOIDED",v.Id,v.CreatedUtc,new SaleVoidSnapshot{void_id=v.Id,sale_id=v.SaleId,reason=v.Reason,restored_stock=v.RestoredStock,cash_compensation=v.CashCompensation,cash_amount=v.CashAmount});
        }
        internal static void PurchaseRecorded(Db db,DondeMonin.Alfa085.Purchases.PurchaseDocument doc){
            if(!Outbox.Enabled(db))return;
            Outbox.Record(db,"PURCHASE_RECORDED",doc.Id,doc.CreatedUtc,new PurchaseRecordedSnapshot{
                purchase_id=doc.Id,local_code=doc.LocalCode,supplier_id=doc.SupplierId,supplier_name=doc.SupplierName,
                doc_type=doc.DocType,folio=doc.Folio,issue_date=doc.IssueDate,tax_period=doc.TaxPeriod,
                net=doc.Net,vat=doc.Vat,total=doc.Total,evidence_ref=doc.EvidenceRef??"",review_status=doc.ReviewStatus
            });
        }
        internal static void PurchaseReviewed(Db db,string historyId,DondeMonin.Alfa085.Purchases.PurchaseDocument doc,string actor,string note){
            if(!Outbox.Enabled(db))return;
            Outbox.Record(db,"PURCHASE_REVIEWED",historyId,doc.ReviewedUtc,new PurchaseReviewedSnapshot{
                purchase_id=doc.Id,revision=doc.Revision,review_status=doc.ReviewStatus,
                evidence_ref=doc.EvidenceRef??"",note=note??"",actor=actor
            });
        }
        internal static void PurchaseVoided(Db db,string historyId,DondeMonin.Alfa085.Purchases.PurchaseDocument doc,string actor,string reason){
            if(!Outbox.Enabled(db))return;
            Outbox.Record(db,"PURCHASE_VOIDED",historyId,doc.ReviewedUtc,new PurchaseVoidedSnapshot{
                purchase_id=doc.Id,revision=doc.Revision,reason=reason??"",actor=actor
            });
        }
    }
}
