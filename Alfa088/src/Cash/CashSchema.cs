using System;
using System.IO;
using DondeMonin.Alfa01.Domain;
using DondeMonin.Alfa01.Persistence;

namespace DondeMonin.Alfa05.Cash
{
    internal static class CashSchema
    {
        internal static void Ensure(Db db)
        {
            db.Durable();db.Exec("BEGIN IMMEDIATE");
            try {
                if(db.ScalarLong("SELECT COUNT(*) FROM sqlite_master WHERE name='cash_migrations'")==0){
                    db.Exec("CREATE TABLE cash_migrations(version INTEGER PRIMARY KEY CHECK(version=1))");
                    db.Exec("CREATE TABLE cash_shifts(id TEXT PRIMARY KEY NOT NULL,truck TEXT NOT NULL,operator TEXT NOT NULL,opened_utc TEXT NOT NULL,opening INTEGER NOT NULL CHECK(typeof(opening)='integer' AND opening BETWEEN 0 AND 1000000000000))");
                    db.Exec("CREATE TABLE cash_active(slot INTEGER PRIMARY KEY CHECK(slot=1),shift_id TEXT NOT NULL UNIQUE REFERENCES cash_shifts(id))");
                    db.Exec("CREATE TABLE cash_payments(sale_id TEXT PRIMARY KEY NOT NULL REFERENCES sales(id),shift_id TEXT NOT NULL REFERENCES cash_shifts(id),cash INTEGER NOT NULL CHECK(typeof(cash)='integer' AND cash>=0),card INTEGER NOT NULL CHECK(typeof(card)='integer' AND card>=0),transfer INTEGER NOT NULL CHECK(typeof(transfer)='integer' AND transfer>=0),received INTEGER NOT NULL CHECK(typeof(received)='integer' AND received>=cash),CHECK(cash+card+transfer>0 AND cash+card+transfer<=1000000000000),CHECK(cash>0 OR received=0))");
                    db.Exec("CREATE INDEX cash_payments_shift ON cash_payments(shift_id)");
                    db.Exec("CREATE TABLE cash_movements(id TEXT PRIMARY KEY NOT NULL,shift_id TEXT NOT NULL REFERENCES cash_shifts(id),kind TEXT NOT NULL CHECK(kind IN ('IN','OUT')),amount INTEGER NOT NULL CHECK(typeof(amount)='integer' AND amount BETWEEN 1 AND 1000000000000),reason TEXT NOT NULL,created_utc TEXT NOT NULL)");
                    db.Exec("CREATE INDEX cash_movements_shift ON cash_movements(shift_id)");
                    db.Exec("CREATE TABLE cash_closures(shift_id TEXT PRIMARY KEY NOT NULL REFERENCES cash_shifts(id),id TEXT NOT NULL UNIQUE,closed_utc TEXT NOT NULL,counted INTEGER NOT NULL CHECK(typeof(counted)='integer' AND counted BETWEEN 0 AND 1000000000000),gross INTEGER NOT NULL,sales INTEGER NOT NULL,cash INTEGER NOT NULL,card INTEGER NOT NULL,transfer INTEGER NOT NULL,entries INTEGER NOT NULL,exits INTEGER NOT NULL,expected INTEGER NOT NULL,difference INTEGER NOT NULL,CHECK(gross=cash+card+transfer),CHECK(difference=counted-expected))");
                    db.Exec("CREATE TABLE cash_commands(id TEXT PRIMARY KEY NOT NULL,fingerprint TEXT NOT NULL,kind TEXT NOT NULL,shift_id TEXT NOT NULL REFERENCES cash_shifts(id),created_utc TEXT NOT NULL)");
                    foreach(string table in new[]{"cash_shifts","cash_payments","cash_movements","cash_closures","cash_commands","cash_migrations"}){
                        db.Exec("CREATE TRIGGER "+table+"_no_update BEFORE UPDATE ON "+table+" BEGIN SELECT RAISE(ABORT,'Immutable cash record'); END");
                        db.Exec("CREATE TRIGGER "+table+"_no_delete BEFORE DELETE ON "+table+" BEGIN SELECT RAISE(ABORT,'Immutable cash record'); END");
                    }
                    foreach(string table in new[]{"cash_payments","cash_movements","cash_closures"})db.Exec("CREATE TRIGGER "+table+"_active BEFORE INSERT ON "+table+" WHEN NOT EXISTS(SELECT 1 FROM cash_active WHERE shift_id=NEW.shift_id) OR EXISTS(SELECT 1 FROM cash_closures WHERE shift_id=NEW.shift_id) BEGIN SELECT RAISE(ABORT,'Closed or inactive shift'); END");
                    db.Exec("INSERT INTO cash_migrations VALUES(1)");
                }
                if(db.ScalarLong("SELECT COUNT(*) FROM sqlite_master WHERE name='cash_card_breakdown'")==0){
                    db.Exec("CREATE TABLE cash_card_breakdown(sale_id TEXT PRIMARY KEY NOT NULL REFERENCES cash_payments(sale_id),debit INTEGER NOT NULL CHECK(typeof(debit)='integer' AND debit>=0),credit INTEGER NOT NULL CHECK(typeof(credit)='integer' AND credit>=0))");
                    db.Exec("CREATE TRIGGER cash_card_breakdown_no_update BEFORE UPDATE ON cash_card_breakdown BEGIN SELECT RAISE(ABORT,'Immutable cash record'); END");
                    db.Exec("CREATE TRIGGER cash_card_breakdown_no_delete BEFORE DELETE ON cash_card_breakdown BEGIN SELECT RAISE(ABORT,'Immutable cash record'); END");
                }
                CashRecovery.Ensure(db);Validate(db);db.Exec("COMMIT");
            }catch{try{db.Exec("ROLLBACK");}catch{}throw;}
        }
        internal static void Validate(Db db)
        {
            if(db.ScalarLong("SELECT count(*) FROM sqlite_master WHERE name='cash_rejected_opens'")!=0){
                if(db.ScalarLong("SELECT count(*) FROM sqlite_master WHERE type='trigger' AND name IN ('cash_rejected_no_update','cash_rejected_no_delete')")!=2||db.ScalarLong("SELECT count(*) FROM cash_rejected_opens r WHERE EXISTS(SELECT 1 FROM cash_shifts s WHERE s.id=r.id) OR EXISTS(SELECT 1 FROM cash_commands c WHERE c.id=r.id OR c.shift_id=r.id)")!=0)throw new InvalidDataException("Solicitud rechazada de caja inconsistente");
            }
            if(db.ScalarLong("SELECT COUNT(*) FROM cash_migrations")!=1||db.ScalarLong("SELECT version FROM cash_migrations")!=1)throw new InvalidDataException("Version de caja incompatible");
            if(db.ScalarLong("SELECT COUNT(*) FROM sqlite_master WHERE type='table' AND name IN ('cash_shifts','cash_active','cash_payments','cash_movements','cash_closures','cash_commands')")!=6)throw new InvalidDataException("Esquema de caja incompleto");
            foreach(string table in new[]{"cash_shifts","cash_payments","cash_movements","cash_closures","cash_commands","cash_migrations"})if(db.ScalarLong("SELECT COUNT(*) FROM sqlite_master WHERE type='trigger' AND name IN (?,?)",table+"_no_update",table+"_no_delete")!=2)throw new InvalidDataException("Proteccion de caja incompleta");
            foreach(string table in new[]{"cash_payments","cash_movements","cash_closures"})if(db.ScalarLong("SELECT COUNT(*) FROM sqlite_master WHERE type='trigger' AND name=?",table+"_active")!=1)throw new InvalidDataException("Proteccion de turno incompleta");
            if(db.ScalarLong("SELECT COUNT(*) FROM cash_payments p JOIN sales s ON s.id=p.sale_id WHERE p.cash+p.card+p.transfer<>s.total")!=0)throw new InvalidDataException("Venta y pagos no concilian");
            if(db.ScalarLong("SELECT COUNT(*) FROM sqlite_master WHERE name='cash_card_breakdown'")!=0){
                if(db.ScalarLong("SELECT COUNT(*) FROM sqlite_master WHERE type='trigger' AND name IN ('cash_card_breakdown_no_update','cash_card_breakdown_no_delete')")!=2)throw new InvalidDataException("Proteccion de desglose tarjeta incompleta");
                if(db.ScalarLong("SELECT COUNT(*) FROM cash_card_breakdown b JOIN cash_payments p ON p.sale_id=b.sale_id WHERE b.debit+b.credit<>p.card")!=0)throw new InvalidDataException("Desglose debito/credito no concilia con tarjeta");
            }
            if(db.ScalarLong("SELECT COUNT(*) FROM cash_active a JOIN cash_closures c ON c.shift_id=a.shift_id")!=0)throw new InvalidDataException("Turno cerrado figura activo");
            if(db.ScalarLong("SELECT COUNT(*) FROM cash_closures c JOIN cash_shifts s ON s.id=c.shift_id WHERE c.gross<>(SELECT COALESCE(SUM(p.cash+p.card+p.transfer),0) FROM cash_payments p WHERE p.shift_id=c.shift_id) OR c.sales<>(SELECT COUNT(*) FROM cash_payments p WHERE p.shift_id=c.shift_id) OR c.cash<>(SELECT COALESCE(SUM(p.cash),0) FROM cash_payments p WHERE p.shift_id=c.shift_id) OR c.card<>(SELECT COALESCE(SUM(p.card),0) FROM cash_payments p WHERE p.shift_id=c.shift_id) OR c.transfer<>(SELECT COALESCE(SUM(p.transfer),0) FROM cash_payments p WHERE p.shift_id=c.shift_id) OR c.entries<>(SELECT COALESCE(SUM(m.amount),0) FROM cash_movements m WHERE m.shift_id=c.shift_id AND m.kind='IN') OR c.exits<>(SELECT COALESCE(SUM(m.amount),0) FROM cash_movements m WHERE m.shift_id=c.shift_id AND m.kind='OUT') OR c.expected<>s.opening+c.cash+c.entries-c.exits OR c.difference<>c.counted-c.expected")!=0)throw new InvalidDataException("Corte no concilia con historial");
        }
        internal static CashPlan Read(Db db,Guid sale)
        {
            using(var row=db.Query("SELECT shift_id,cash,card,transfer,received FROM cash_payments WHERE sale_id=?",sale.ToString("D"))){
                if(!row.Row())return null;
                string sid=row.Text(0);long ca=row.Long(1),cd=row.Long(2),tr=row.Long(3),rc=row.Long(4);
                if(db.ScalarLong("SELECT COUNT(*) FROM sqlite_master WHERE name='cash_card_breakdown'")!=0){
                    using(var br=db.Query("SELECT debit,credit FROM cash_card_breakdown WHERE sale_id=?",sale.ToString("D")))
                        if(br.Row())return new CashPlan(sid,ca,br.Long(0),br.Long(1),tr,rc);
                }
                return new CashPlan(sid,ca,cd,tr,rc);
            }
        }
        internal static void Capture(Db db,SaleRequest sale)
        {
            if(sale.Payment==null)return;sale.Payment.Validate(sale.Total);var p=sale.Payment;
            db.Exec("INSERT INTO cash_payments VALUES(?,?,?,?,?,?)",sale.Id.ToString("D"),p.ShiftId,p.Cash,p.Card,p.Transfer,p.Received);
            if(p.HasCardBreakdown&&db.ScalarLong("SELECT COUNT(*) FROM sqlite_master WHERE name='cash_card_breakdown'")!=0)
                db.Exec("INSERT INTO cash_card_breakdown VALUES(?,?,?)",sale.Id.ToString("D"),p.Debit,p.Credit);
        }
    }
}
