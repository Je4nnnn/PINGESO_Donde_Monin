using System;
using System.IO;
using DondeMonin.Alfa01.Persistence;
using DondeMonin.Alfa01.Infrastructure;
namespace DondeMonin.Alfa05.Cash {
    public sealed class CashViewSnapshot {
        public string BoundLabel;
        public System.Collections.Generic.IList<CashSummary> History;
        public bool CanArchiveRejectedOpen;
    }
    internal static class CashRecovery {
        internal static void Ensure(Db db){
            db.Exec("CREATE TABLE IF NOT EXISTS cash_rejected_opens(id TEXT PRIMARY KEY NOT NULL,fingerprint TEXT NOT NULL,rejected_utc TEXT NOT NULL,code TEXT NOT NULL CHECK(code='WRONG_BOUND_ORIGIN'))");
            foreach(string action in new[]{"UPDATE","DELETE"})db.Exec("CREATE TRIGGER IF NOT EXISTS cash_rejected_no_"+action.ToLowerInvariant()+" BEFORE "+action+" ON cash_rejected_opens BEGIN SELECT RAISE(ABORT,'Immutable rejected request'); END");
        }
        internal static string BoundLabel(Db db){
            string stock=null,sync=null;
            if(db.ScalarLong("SELECT count(*) FROM sqlite_master WHERE name='stock_local'")!=0)using(var r=db.Query("SELECT label FROM stock_local"))if(r.Row())stock=r.Text(0);
            if(db.ScalarLong("SELECT count(*) FROM sqlite_master WHERE name='sync_installation'")!=0)using(var r=db.Query("SELECT label FROM sync_installation"))if(r.Row())sync=r.Text(0);
            if(stock!=null&&sync!=null&&stock!=sync)throw new InvalidDataException("Identidades de caja/inventario/sync inconsistentes");
            return stock??sync;
        }
        internal static void CheckOrigin(Db db,CashCommand c){string label=BoundLabel(db);if(c.Kind=="OPEN"&&label!=null&&c.Truck!=label)throw new InvalidOperationException("La caja debe usar el food truck vinculado al inventario de este perfil");}
        internal static bool NoEffect(Db db,CashCommand c){
            if(db.ScalarLong("SELECT count(*) FROM cash_shifts WHERE id=?",c.ShiftId)!=0||db.ScalarLong("SELECT count(*) FROM cash_commands WHERE id=? OR shift_id=?",c.Id,c.ShiftId)!=0||db.ScalarLong("SELECT count(*) FROM cash_active WHERE shift_id=?",c.ShiftId)!=0||db.ScalarLong("SELECT count(*) FROM cash_payments WHERE shift_id=?",c.ShiftId)!=0||db.ScalarLong("SELECT count(*) FROM cash_movements WHERE id=? OR shift_id=?",c.Id,c.ShiftId)!=0||db.ScalarLong("SELECT count(*) FROM cash_closures WHERE id=? OR shift_id=?",c.Id,c.ShiftId)!=0)return false;
            if(db.ScalarLong("SELECT count(*) FROM sqlite_master WHERE name='sync_outbox'")!=0&&db.ScalarLong("SELECT count(*) FROM sync_outbox WHERE reference=? OR (type IN ('CASH_OPEN','CASH_MOVEMENT','CASH_CLOSE','SALE_CONFIRMED') AND instr(payload,?)>0)",c.Id,c.ShiftId)!=0)return false;
            return true;
        }
        internal static bool CanArchive(Db db,CashCommand c,string path){
            if(c==null||c.Kind!="OPEN")return false;c.Validate();string label=BoundLabel(db);
            if(label==null||c.Truck==label||!NoEffect(db,c))return false;
            string folder=Path.GetDirectoryName(path);var pending=new CashJournal(folder).Load();
            if(pending==null||pending.Fingerprint()!=c.Fingerprint())return false;
            var sale=new IntentJournal(folder).Load();if(sale!=null&&sale.Payment!=null&&sale.Payment.ShiftId==c.ShiftId)return false;
            return true;
        }
    }
}
