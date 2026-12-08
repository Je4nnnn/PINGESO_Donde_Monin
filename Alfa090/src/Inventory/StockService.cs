using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using DondeMonin.Alfa01.Infrastructure;
using DondeMonin.Alfa01.Persistence;
using DondeMonin.Alfa03.Catalog;

namespace DondeMonin.Alfa06.Inventory
{
    public sealed class StockService
    {
        readonly string path;internal Action<string> TestCheckpoint=null;
        public StockService(string db){path=ProjectPaths.Inside(db);}
        internal static StockLocal ReadLocal(Db db){using(var row=db.Query("SELECT id,label FROM stock_local WHERE slot=1"))return row.Row()?new StockLocal{Id=row.Text(0),Label=row.Text(1)}:null;}
        public StockLocal Local(){using(var db=new Db(path,true,false))return ReadLocal(db);}
        public void Execute(StockCommand command)
        {
            command.Validate();using(var db=new Db(path,false,false)){
                db.Durable();db.Exec("BEGIN IMMEDIATE");bool committed=false;try{DondeMonin.Alfa07.Admin.Access.Demand(db,path,"STOCK");
                    if(db.ScalarLong("SELECT COUNT(*) FROM stock_cancelled WHERE id=?",command.Id)!=0)throw new InvalidOperationException("Comando de stock cancelado explicitamente");
                    using(var row=db.Query("SELECT fingerprint FROM stock_commands WHERE id=?",command.Id)){if(row.Row()){if(row.Text(0)!=command.Fingerprint())throw new InvalidOperationException("UUID stock reutilizado con otros datos");db.Exec("COMMIT");committed=true;return;}}
                    var local=ReadLocal(db);
                    if(command.Kind=="BIND"){
                        DondeMonin.Alfa08.Sync.Outbox.AssertLocal(db,command.Local,command.Label);
                        if(local!=null)throw new InvalidOperationException("Local ya vinculado; no se cambia ni mezcla");
                        if(new IntentJournal(Path.GetDirectoryName(path)).Load()!=null||new DondeMonin.Alfa05.Cash.CashJournal(Path.GetDirectoryName(path)).Load()!=null)throw new InvalidOperationException("Resolver pendientes antes de vincular local");
                        if(db.ScalarLong("SELECT COUNT(*) FROM cash_active a JOIN cash_shifts s ON s.id=a.shift_id WHERE s.truck<>?",command.Label)!=0)throw new InvalidOperationException("Turno activo pertenece a otra etiqueta local");
                        db.Exec("INSERT INTO stock_local VALUES(1,?,?)",command.Local,command.Label);
                    }else{
                        if(local==null||local.Id!=command.Local)throw new InvalidOperationException("Local no vinculado o diferente");
                        if(new IntentJournal(Path.GetDirectoryName(path)).Load()!=null&&command.Kind!="IN")throw new InvalidOperationException("Resolver venta pendiente; se permite entrada explicita para reponer faltantes");
                        var p=ProductCatalog.Read(db,command.Code);if(p==null||p.Values.SaleType!="UNIDAD")throw new InvalidOperationException("Producto o unidad no validada");
                        long exists=db.ScalarLong("SELECT COUNT(*) FROM stock_accounts WHERE local_id=? AND product_id=?",local.Id,p.Id);
                        if(command.Kind=="INIT"){
                            if(exists!=0)throw new InvalidOperationException("Producto ya inicializado; usar movimiento o ajuste");
                            db.Exec("INSERT INTO stock_accounts VALUES(?,?,?,?,?,?)",local.Id,p.Id,command.Delta,command.Minimum,command.Tracked?1:0,command.Policy);
                        }else{
                            if(exists!=1)throw new InvalidOperationException("Inicializacion explicita requerida");
                            if(command.Kind=="SET")db.Exec("UPDATE stock_accounts SET minimum=?,tracked=?,policy=? WHERE local_id=? AND product_id=?",command.Minimum,command.Tracked?1:0,command.Policy,local.Id,p.Id);
                            else StockSchema.Change(db,local.Id,p.Id,command.Delta);
                        }
                        if(command.Kind!="SET")StockSchema.Movement(db,command.Id,local.Id,p.Id,p.Values.Code,p.Values.Description,p.Values.Price,command.Delta,command.Kind,command.Id,command.Reason,null,null);
                    }
                    db.Exec("INSERT INTO stock_commands VALUES(?,?,?,?,?,?)",command.Id,command.Local,command.Fingerprint(),command.Kind,command.Utc,command.Reason);
                    DondeMonin.Alfa07.Admin.Access.Audit(db,path,"STOCK_"+command.Kind,command.Id);
                    if(TestCheckpoint!=null)TestCheckpoint("before-commit");db.Exec("COMMIT");committed=true;if(TestCheckpoint!=null)TestCheckpoint("after-commit");
                }catch{if(!committed)try{db.Exec("ROLLBACK");}catch{}throw;}
            }
        }
        public void Cancel(StockCommand command)
        {
            command.Validate();using(var db=new Db(path,false,false)){db.Durable();db.Exec("BEGIN IMMEDIATE");try{DondeMonin.Alfa07.Admin.Access.Demand(db,path,"STOCK");if(db.ScalarLong("SELECT COUNT(*) FROM stock_commands WHERE id=?",command.Id)!=0)throw new InvalidOperationException("Comando ya confirmado: reconciliar por reintento");using(var row=db.Query("SELECT fingerprint FROM stock_cancelled WHERE id=?",command.Id)){if(row.Row()){if(row.Text(0)!=command.Fingerprint())throw new InvalidOperationException("UUID cancelado diferente");db.Exec("COMMIT");return;}}db.Exec("INSERT INTO stock_cancelled VALUES(?,?,?)",command.Id,command.Fingerprint(),DateTime.UtcNow.ToString("o"));DondeMonin.Alfa07.Admin.Access.Audit(db,path,"STOCK_CANCEL",command.Id);db.Exec("COMMIT");}catch{try{db.Exec("ROLLBACK");}catch{}throw;}}
        }
        public IList<StockRow> List(string search,bool low,bool zero)
        {
            var result=new List<StockRow>();using(var db=new Db(path,true,false))using(var rows=db.Query("SELECT d.product_id,p.code,p.name,a.quantity,a.minimum,a.tracked,a.policy FROM products p JOIN product_details d ON d.code=p.code LEFT JOIN stock_accounts a ON a.product_id=d.product_id AND a.local_id=(SELECT id FROM stock_local WHERE slot=1) WHERE instr(lower(p.code),lower(?))>0 OR instr(lower(p.name),lower(?))>0 ORDER BY p.code",search??"",search??"")){
                while(rows.Row()){var r=new StockRow{ProductId=rows.Text(0),Code=rows.Text(1),Name=rows.Text(2),Initialized=!rows.IsNull(3),Quantity=rows.IsNull(3)?0:rows.Long(3),Minimum=rows.IsNull(4)?0:rows.Long(4),Tracked=!rows.IsNull(5)&&rows.Long(5)==1,Policy=rows.Text(6)};if(low&&!r.Low||zero&&(!r.Initialized||!r.Tracked||r.Quantity>0))continue;result.Add(r);}
            }return result.AsReadOnly();
        }
        public IList<StockMovement> History(string code)
        {
            var result=new List<StockMovement>();using(var db=new Db(path,true,false))using(var rows=db.Query("SELECT id,local_id,product_id,code,name,price,created_utc,delta,balance,kind,reference,reason FROM stock_movements WHERE (?='' OR code=? COLLATE NOCASE) ORDER BY rowid DESC LIMIT 5000",code??"",code??""))while(rows.Row())result.Add(new StockMovement{Id=rows.Text(0),Local=rows.Text(1),ProductId=rows.Text(2),Code=rows.Text(3),Name=rows.Text(4),Price=rows.Long(5),Utc=rows.Text(6),Delta=rows.Long(7),Balance=rows.Long(8),Kind=rows.Text(9),Reference=rows.Text(10),Reason=rows.Text(11)});return result.AsReadOnly();
        }
        public void Export(string code,string destination)
        {
            destination=ProjectPaths.Inside(destination);var rows=History(code);using(var file=new FileStream(destination,FileMode.CreateNew,FileAccess.Write,FileShare.None))using(var writer=new StreamWriter(file,new UTF8Encoding(true))){writer.WriteLine("id;local;producto;codigo;descripcion;utc;tipo;cantidad;saldo;precio_historico;referencia;motivo");foreach(var m in rows)writer.WriteLine(String.Join(";",new[]{Quote(m.Id),Quote(m.Local),Quote(m.ProductId),Quote(m.Code),Quote(m.Name),Quote(m.Utc),Quote(m.Kind),m.Delta.ToString(CultureInfo.InvariantCulture),m.Balance.ToString(CultureInfo.InvariantCulture),m.Price.ToString(CultureInfo.InvariantCulture),Quote(m.Reference),Quote(m.Reason)}));}
        }
        static string Quote(string text){return "\"'"+(text??"").Replace("\"","\"\"")+"\"";}
    }
}
