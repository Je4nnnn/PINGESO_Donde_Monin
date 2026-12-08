using System;
using System.IO;
using DondeMonin.Alfa01.Domain;
using DondeMonin.Alfa01.Persistence;
using DondeMonin.Alfa04.Reports;
using DondeMonin.Alfa083.Reports;
class SimpleVatTests {
    static int count;static void Check(bool ok,string name){if(!ok)throw new Exception("FAIL "+name);count++;Console.WriteLine("PASS "+name);}
    static void Reject(Action action,string name){bool rejected=false;try{action();}catch(ArgumentException){rejected=true;}catch(IOException){rejected=true;}catch(StorageException){rejected=true;}Check(rejected,name);}
    static int Main(string[] args){try{
        string folder=DondeMonin.Alfa01.Infrastructure.ProjectPaths.Inside(args[0]);Directory.CreateDirectory(folder);string path=Path.Combine(folder,"alfa01.sqlite");var store=new SaleStore(path,true);var reports=new SalesReports(path);
        Func<long,SaleRequest> sale=delegate(long price){var r=new SaleRequest(Guid.NewGuid(),DateTime.UtcNow,new[]{new SaleLine(new Product("TEST-C","Ficticio",price),1)});store.Commit(r);return r;};
        Func<VatSummary> query=delegate{return SimpleVat.Build(reports.Query(SalesReports.Today,SalesReports.Today));};
        Check(query().Source.Gross==0&&query().KnownText.Contains("0"),"Periodo vacio sin ventas, pago sigue no determinado");
        var first=sale(15000);store.Commit(first);var v=query();
        Check(v.Source.Gross==15000&&v.Source.Sales.Count==1,"Venta de 15000 confirmada y reintento sin duplicar");
        Check(v.Source.Tax==0&&v.Source.Unknown==15000&&v.Source.Exempt==0&&v.KnownText=="Sin determinar","Sin clasificar no se interpreta como exenta ni IVA cero definitivo");
        Check(v.HypotheticalUnknown==2395&&v.Incomplete,"Hipotesis 15000 x19/119 =2395, separada del conocido");
        string fingerprint=store.Find(first.Id).Fingerprint;
        TaxAdministration.ClassifyFuture(path,"TEST-C","AFECTA","Supuesto ficticio revisado para prueba");sale(15000);v=query();
        Check(v.Source.Tax==2395&&v.Source.Unknown==15000&&v.HypotheticalUnknown==2395,"Cambiar catalogo futuro no reclasifica venta anterior");
        TaxAdministration.ClassifyFuture(path,"TEST-C","EXENTA","Ejemplo exento ficticio");sale(15000);
        TaxAdministration.ClassifyFuture(path,"TEST-C","NO_AFECTA","Ejemplo no afecto ficticio");sale(15000);v=query();
        Check(v.Source.Gross==60000&&v.Source.Exempt==15000&&v.Source.NonTaxable==15000&&v.Source.Taxable==15000&&v.Source.Unknown==15000,"Periodo mixto separa cuatro tratamientos");
        Check(store.Find(first.Id).Fingerprint==fingerprint,"Precios UUID y fingerprint historico intactos");
        TaxAdministration.ClassifyFuture(path,"TEST-C","SIN_CLASIFICAR","Retirar supuesto futuro");sale(3);sale(3);v=query();
        Check(v.HypotheticalUnknown==2395,"Hipotesis redondea por venta, no sobre bruto mensual agregado");
        TaxAdministration.SaveRegime(path,"GENERAL_DECLARADO","Antecedente ficticio, sin validar para contribuyente real");
        Check(query().Warning.Contains("NO DETERMINADO"),"Regimen declarado no habilita un impuesto real");
        Reject(delegate{TaxAdministration.ClassifyFuture(path,"TEST-C","OTRA","Ficticio");},"Tratamiento invalido rechazado");
        Reject(delegate{TaxAdministration.ClassifyFuture(path,"NO-EXISTE","AFECTA","Ficticio");},"Producto inexistente rechazado");
        Reject(delegate{TaxAdministration.SaveRegime(path,"GENERAL_DECLARADO","");},"Regimen exige documentacion");
        var draft=new PurchaseDraft{Date=SalesReports.Today,Supplier="Proveedor ficticio",DocumentType="FACTURA",Folio="",Net=10000,Vat=1900,Total=11900,Review="PENDIENTE"};
        Check(draft.RecognizedCredit==0,"Compra sin documento validado no crea credito");draft.Review="POTENCIAL";draft.Folio="FICTICIO-001";Check(draft.RecognizedCredit==0,"Potencial no equivale a credito fiscal respaldado");draft.Review="NO_ACREDITABLE";Check(draft.RecognizedCredit==0,"Compra no acreditable excluida");draft.Total=1;Reject(delegate{draft.Validate();},"Compra con montos inconsistentes rechazada");
        string csv=Path.Combine(folder,"resumen.csv");SimpleVat.Export(query(),csv);string text=File.ReadAllText(csv);
        Check(text.Contains("HipoteticoSoloSinClasificar19CLP;2395")&&text.Contains("NO DETERMINADO")&&text.Contains("GeneradoUTC")&&text.Contains("Alcance"),"CSV identifica fecha alcance hipotesis y advertencias");
        Reject(delegate{SimpleVat.Export(query(),csv);},"CSV no sobrescribe evidencia anterior");
        using(var locked=new Db(path,false,false)){locked.Exec("BEGIN EXCLUSIVE");Reject(delegate{TaxAdministration.ClassifyFuture(path,"TEST-C","AFECTA","Fallo de escritura ficticio");},"Bloqueo de escritura no confirma clasificacion");locked.Exec("ROLLBACK");}
        Check(query().Source.Unknown==15006,"Escritura fallida conserva clasificacion y ventas");
        store=new SaleStore(path,false);store.CheckIntegrity();Check(query().Source.Gross==60006&&store.Find(first.Id).Fingerprint==fingerprint,"Reinicio conserva historial y calculo");
        Console.WriteLine("PASS TOTAL "+count);return 0;
    }catch(Exception e){Console.Error.WriteLine(e);return 1;}}
}
