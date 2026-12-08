using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using DondeMonin.Alfa01.Infrastructure;
using DondeMonin.Alfa01.Persistence;

namespace DondeMonin.Alfa05.Cash
{
    public sealed class CashService
    {
        readonly string path;
        internal Action<string> TestCheckpoint=null;
        public CashService(string path){this.path=ProjectPaths.Inside(path);}
        public void Execute(CashCommand command)
        {
            command.Validate();string hash=command.Fingerprint();
            using(var db=new Db(path,false,false)){
                db.Durable();db.Exec("BEGIN IMMEDIATE");bool committed=false;
                try{
                    DondeMonin.Alfa07.Admin.Access.Demand(db,path,"CASH");
                    using(var existing=db.Query("SELECT fingerprint FROM cash_commands WHERE id=?",command.Id)){
                        if(existing.Row()){
                            if(existing.Text(0)!=hash)throw new InvalidOperationException("UUID de caja ya usado con otros datos");
                            db.Exec("COMMIT");committed=true;return;
                        }
                    }
                    if(db.ScalarLong("SELECT count(*) FROM cash_rejected_opens WHERE id=?",command.Id)!=0)throw new InvalidOperationException("Solicitud archivada como no aplicada; no reintentar ese UUID");
                    if(command.Kind=="OPEN"){
                        CashRecovery.CheckOrigin(db,command);
                        DondeMonin.Alfa06.Inventory.StockSchema.CheckTruck(db,command.Truck);
                        if(db.ScalarLong("SELECT COUNT(*) FROM cash_active")!=0)throw new InvalidOperationException("Ya existe un turno abierto en este perfil");
                        db.Exec("INSERT INTO cash_shifts VALUES(?,?,?,?,?)",command.ShiftId,command.Truck,command.Operator,DateTime.UtcNow.ToString("o",CultureInfo.InvariantCulture),command.Amount);
                        db.Exec("INSERT INTO cash_active VALUES(1,?)",command.ShiftId);
                    }else{
                        if(db.ScalarLong("SELECT COUNT(*) FROM cash_active WHERE shift_id=?",command.ShiftId)!=1)throw new InvalidOperationException("Turno cerrado o no activo");
                        if(command.Kind=="CLOSE"){
                            var pending=new IntentJournal(Path.GetDirectoryName(path)).Load();
                            if(pending!=null&&pending.Payment!=null&&pending.Payment.ShiftId==command.ShiftId)throw new InvalidOperationException("Resolver la venta pendiente antes del cierre");
                            var summary=Read(db,command.ShiftId);
                            db.Exec("INSERT INTO cash_closures VALUES(?,?,?,?,?,?,?,?,?,?,?,?,?)",command.ShiftId,command.Id,DateTime.UtcNow.ToString("o",CultureInfo.InvariantCulture),command.Amount,summary.Gross,summary.Sales,summary.Cash,summary.Card,summary.Transfer,summary.Entries,summary.Exits,summary.Expected,checked(command.Amount-summary.Expected));
                            db.Exec("DELETE FROM cash_active WHERE shift_id=?",command.ShiftId);
                        }else db.Exec("INSERT INTO cash_movements VALUES(?,?,?,?,?,?)",command.Id,command.ShiftId,command.Kind,command.Amount,command.Reason,DateTime.UtcNow.ToString("o",CultureInfo.InvariantCulture));
                    }
                    db.Exec("INSERT INTO cash_commands VALUES(?,?,?,?,?)",command.Id,hash,command.Kind,command.ShiftId,command.Utc);
                    DondeMonin.Alfa07.Admin.Access.Audit(db,path,"CASH_"+command.Kind,command.Id);
                    DondeMonin.Alfa08.Sync.OperationEvents.Cash(db,command);
                    if(TestCheckpoint!=null)TestCheckpoint("before-commit");
                    db.Exec("COMMIT");committed=true;
                    if(TestCheckpoint!=null)TestCheckpoint("after-commit");
                }catch{if(!committed)try{db.Exec("ROLLBACK");}catch{}throw;}
            }
        }
        internal static CashSummary Read(Db db,string id)
        {
            var s=new CashSummary{Id=id};
            using(var row=db.Query("SELECT truck,operator,opened_utc,opening FROM cash_shifts WHERE id=?",id)){
                if(!row.Row())throw new InvalidOperationException("Turno no encontrado");s.Truck=row.Text(0);s.Operator=row.Text(1);s.OpenedUtc=row.Text(2);s.Opening=row.Long(3);
            }
            using(var row=db.Query("SELECT COUNT(*),COALESCE(SUM(cash),0),COALESCE(SUM(card),0),COALESCE(SUM(transfer),0) FROM cash_payments WHERE shift_id=?",id)){
                if(!row.Row())throw new InvalidOperationException("Sin agregado");s.Sales=row.Long(0);s.Cash=row.Long(1);s.Card=row.Long(2);s.Transfer=row.Long(3);s.Gross=checked(s.Cash+s.Card+s.Transfer);
            }
            if(db.ScalarLong("SELECT COUNT(*) FROM sqlite_master WHERE name='cash_card_breakdown'")!=0){
                using(var br=db.Query("SELECT COALESCE(SUM(b.debit),0),COALESCE(SUM(b.credit),0) FROM cash_card_breakdown b JOIN cash_payments p ON p.sale_id=b.sale_id WHERE p.shift_id=?",id))
                    if(br.Row()){s.Debit=br.Long(0);s.Credit=br.Long(1);}
            }
            s.Entries=db.ScalarLong("SELECT COALESCE(SUM(amount),0) FROM cash_movements WHERE shift_id=? AND kind='IN'",id);
            s.Exits=db.ScalarLong("SELECT COALESCE(SUM(amount),0) FROM cash_movements WHERE shift_id=? AND kind='OUT'",id);
            s.Expected=checked(s.Opening+s.Cash+s.Entries-s.Exits);
            using(var row=db.Query("SELECT closed_utc,counted,difference FROM cash_closures WHERE shift_id=?",id)){if(row.Row()){s.ClosedUtc=row.Text(0);s.Counted=row.Long(1);s.Difference=row.Long(2);}}
            return s;
        }
        public CashSummary Current()
        {
            using(var db=new Db(path,true,false)){
                db.Exec("BEGIN");string id=db.ScalarText("SELECT COALESCE((SELECT shift_id FROM cash_active WHERE slot=1),'')");var result=id==""?null:Read(db,id);db.Exec("COMMIT");return result;
            }
        }
        public CashSummary Get(string id){using(var db=new Db(path,true,false)){db.Exec("BEGIN");var result=Read(db,id);db.Exec("COMMIT");return result;}}
        public IList<CashSummary> History()
        {
            using(var db=new Db(path,true,false)){
                db.Exec("BEGIN");var ids=new List<string>();using(var rows=db.Query("SELECT id FROM cash_shifts ORDER BY rowid DESC LIMIT 1000")){while(rows.Row())ids.Add(rows.Text(0));}
                var result=new List<CashSummary>();foreach(string id in ids)result.Add(Read(db,id));db.Exec("COMMIT");return result.AsReadOnly();
            }
        }
        public CashViewSnapshot View(CashCommand pending){
            using(var db=new Db(path,true,false)){
                db.Exec("BEGIN");var result=new CashViewSnapshot{BoundLabel=CashRecovery.BoundLabel(db),History=new System.Collections.Generic.List<CashSummary>(),CanArchiveRejectedOpen=CashRecovery.CanArchive(db,pending,path)};
                var ids=new System.Collections.Generic.List<string>();using(var rows=db.Query("SELECT id FROM cash_shifts ORDER BY rowid DESC LIMIT 1000"))while(rows.Row())ids.Add(rows.Text(0));foreach(string id in ids)result.History.Add(Read(db,id));db.Exec("COMMIT");return result;
            }
        }
        public void Preflight(CashCommand command){command.Validate();using(var db=new Db(path,true,false)){DondeMonin.Alfa07.Admin.Access.Demand(db,path,"CASH");CashRecovery.CheckOrigin(db,command);}}
        public void ArchiveRejectedOpen(CashCommand command){
            command.Validate();using(var db=new Db(path,false,false)){
                db.Durable();db.Exec("BEGIN IMMEDIATE");try{
                    DondeMonin.Alfa07.Admin.Access.Demand(db,path,"CASH");
                    if(!CashRecovery.CanArchive(db,command,path))throw new InvalidOperationException("No se comprobo ausencia de efecto u origen incompatible; conservar solicitud");
                    using(var r=db.Query("SELECT fingerprint FROM cash_rejected_opens WHERE id=?",command.Id)){
                        if(r.Row()){if(r.Text(0)!=command.Fingerprint())throw new InvalidOperationException("UUID archivado con otro contenido");db.Exec("COMMIT");return;}
                    }
                    db.Exec("INSERT INTO cash_rejected_opens VALUES(?,?,?,'WRONG_BOUND_ORIGIN')",command.Id,command.Fingerprint(),DateTime.UtcNow.ToString("o"));
                    DondeMonin.Alfa07.Admin.Access.Audit(db,path,"CASH_OPEN_NOT_APPLIED",command.Id);
                    if(TestCheckpoint!=null)TestCheckpoint("before-rejected-commit");db.Exec("COMMIT");
                    if(TestCheckpoint!=null)TestCheckpoint("after-rejected-commit");
                }catch{try{db.Exec("ROLLBACK");}catch{}throw;}
            }
        }
        public static string Local(string utc){return utc==null?"Abierto":TimeZoneInfo.ConvertTimeFromUtc(DateTime.Parse(utc,CultureInfo.InvariantCulture,DateTimeStyles.RoundtripKind),DondeMonin.Alfa04.Reports.SalesReports.BusinessZone).ToString("dd-MM-yyyy HH:mm:ss");}
    }
}
