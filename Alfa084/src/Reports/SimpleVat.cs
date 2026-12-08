using System;
using System.IO;
using System.Text;
using System.Globalization;
using DondeMonin.Alfa01.Persistence;
using DondeMonin.Alfa01.Infrastructure;
namespace DondeMonin.Alfa083.Reports {
    public sealed class VatSummary {
        public DondeMonin.Alfa04.Reports.ReportResult Source;
        public long HypotheticalUnknown;
        public bool Incomplete {get{return Source.Unknown>0;}}
        public string Regime,RegimeNote;
        public string KnownText {get{return Source.Unknown>0&&Source.Tax==0?"Sin determinar":"$ "+Source.Tax.ToString("N0",CultureInfo.GetCultureInfo("es-CL"))+(Incomplete?" (parcial)":"");}}
        public string Warning {get{return (Incomplete?"Estimación incompleta. Faltan ventas por clasificar. ":"")+"Crédito de compras no informado. IVA a pagar NO DETERMINADO. Esta reserva es orientativa, no el monto definitivo del SII.";}}
    }
    public sealed class PurchaseDraft {
        public DateTime Date;
        public string Supplier,DocumentType,Folio,Review;
        public long Net,Vat,Total;
        public void Validate(){if(Date.Year<2000||Date.Year>2099||String.IsNullOrWhiteSpace(Supplier)||Supplier.Length>120||String.IsNullOrWhiteSpace(DocumentType)||DocumentType.Length>40||Folio==null||Folio.Length>40||Net<0||Vat<0||Total<0||Total>1000000000000L||checked(Net+Vat)!=Total||(Review!="PENDIENTE"&&Review!="POTENCIAL"&&Review!="NO_ACREDITABLE"))throw new ArgumentException("Compra preliminar no valida");}
        public long RecognizedCredit {get{Validate();return 0;}} // No hay respaldos/validacion implementados.
    }
    public static class TaxAdministration {
        internal static void Ensure(Db db){db.Exec("BEGIN IMMEDIATE");try{db.Exec("CREATE TABLE IF NOT EXISTS tax_context(id INTEGER PRIMARY KEY CHECK(id=1),regime TEXT NOT NULL,note TEXT NOT NULL,revision INTEGER NOT NULL)");if(db.ScalarLong("SELECT count(*) FROM tax_context")==0)db.Exec("INSERT INTO tax_context VALUES(1,'SIN_CONFIGURAR','Solo laboratorio; antecedentes tributarios pendientes',1)");db.Exec("COMMIT");}catch{try{db.Exec("ROLLBACK");}catch{}throw;}}
        public static void SaveRegime(string path,string regime,string note){
            if((regime!="SIN_CONFIGURAR"&&regime!="GENERAL_DECLARADO"&&regime!="ESPECIAL_POR_REVISAR")||String.IsNullOrWhiteSpace(note)||note.Length>240)throw new ArgumentException("Regimen y antecedentes requeridos");
            using(var db=new Db(ProjectPaths.Inside(path),false,false)){db.Durable();db.Exec("BEGIN IMMEDIATE");try{DondeMonin.Alfa07.Admin.Access.Demand(db,path,"ADMIN");db.Exec("UPDATE tax_context SET regime=?,note=?,revision=revision+1 WHERE id=1",regime,note);DondeMonin.Alfa07.Admin.Access.Audit(db,path,"TAX_REGIME_DECLARED",regime);db.Exec("COMMIT");}catch{try{db.Exec("ROLLBACK");}catch{}throw;}}
        }
        public static void ClassifyFuture(string path,string code,string treatment,string evidence){
            if(treatment!="AFECTA"&&treatment!="EXENTA"&&treatment!="NO_AFECTA"&&treatment!="SIN_CLASIFICAR")throw new ArgumentException("Clasificacion invalida");
            if(String.IsNullOrWhiteSpace(evidence)||evidence.Length>160)throw new ArgumentException("Documentar motivo/antecedente");
            using(var db=new Db(ProjectPaths.Inside(path),false,false)){db.Durable();db.Exec("BEGIN IMMEDIATE");try{
                DondeMonin.Alfa07.Admin.Access.Demand(db,path,"ADMIN");if(db.ScalarLong("SELECT count(*) FROM products WHERE code=?",code)!=1)throw new ArgumentException("Producto inexistente");
                db.Exec("DELETE FROM tax_products WHERE code=?",code);if(treatment!="SIN_CLASIFICAR")db.Exec("INSERT INTO tax_products VALUES(?,?,?)",code,treatment,evidence);
                DondeMonin.Alfa07.Admin.Access.Audit(db,path,"TAX_FUTURE_CLASSIFICATION",code+":"+treatment);db.Exec("COMMIT");
            }catch{try{db.Exec("ROLLBACK");}catch{}throw;}}
        }
    }
    public static class SimpleVat {
        public static VatSummary Build(DondeMonin.Alfa04.Reports.ReportResult result){
            var summary=new VatSummary{Source=result,Regime="SIN_CONFIGURAR",RegimeNote="No habilita calculo para contribuyente real"};
            foreach(var sale in result.Sales){long unknown=0;foreach(var line in sale.Lines)if(line.Treatment=="SIN_CLASIFICAR")unknown=checked(unknown+line.Total);summary.HypotheticalUnknown=checked(summary.HypotheticalUnknown+DondeMonin.Alfa04.Reports.SalesReports.IncludedTax(unknown,1900));}
            return summary;
        }
        public static void Export(VatSummary value,string path){
            path=ProjectPaths.Inside(path);string temp=path+"."+Guid.NewGuid().ToString("N")+".incompleto";
            using(var f=new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None))using(var w=new StreamWriter(f,new UTF8Encoding(true))){
                w.WriteLine("Campo;Valor");w.WriteLine("GeneradoUTC;"+value.Source.GeneratedUtc.ToString("o"));w.WriteLine("Desde;"+value.Source.Start.ToString("yyyy-MM-dd"));w.WriteLine("Hasta;"+value.Source.End.ToString("yyyy-MM-dd"));w.WriteLine("Alcance;SQLite local - operaciones confirmadas, no consolidado");
                w.WriteLine("VentasCLP;"+value.Source.Gross);w.WriteLine("AfectasCLP;"+value.Source.Taxable);w.WriteLine("ExentasCLP;"+value.Source.Exempt);w.WriteLine("NoAfectasCLP;"+value.Source.NonTaxable);w.WriteLine("SinClasificarCLP;"+value.Source.Unknown);w.WriteLine("IVAConocidoParcialCLP;"+value.Source.Tax);w.WriteLine("HipoteticoSoloSinClasificar19CLP;"+value.HypotheticalUnknown);w.WriteLine("CreditoCompras;NO DETERMINADO");w.WriteLine("IVAAproximadoAPagar;NO DETERMINADO");w.WriteLine("Advertencia;"+value.Warning);w.Flush();f.Flush(true);
            }File.Move(temp,path); // No sobrescribe; conserva incompleto ante fallo.
        }
    }
}
