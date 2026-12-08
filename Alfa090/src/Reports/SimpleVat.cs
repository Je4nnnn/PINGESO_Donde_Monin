using System;
using System.IO;
using System.Text;
using System.Globalization;
using DondeMonin.Alfa01.Persistence;
using DondeMonin.Alfa01.Infrastructure;
using DondeMonin.Alfa085.Purchases;

namespace DondeMonin.Alfa083.Reports {
    public sealed class VatSummary {
        public DondeMonin.Alfa04.Reports.ReportResult Source;
        public PurchasePeriodSummary Purchases;
        public long HypotheticalUnknown;
        public bool Incomplete { get { return Source.Unknown > 0; } }
        public bool PurchasesPending { get { return Purchases != null && Purchases.PendingOrPotentialCount > 0; } }
        public long LabValidatedCredit { get { return Purchases == null ? 0 : Purchases.ValidatedCredit; } }
        public long PendingPurchasesVat { get { return Purchases == null ? 0 : Purchases.PendingOrPotentialVat; } }
        public string Regime, RegimeNote;

        static string Clp(long n) { return "$ " + n.ToString("N0", CultureInfo.GetCultureInfo("es-CL")); }

        public string KnownText {
            get {
                return Source.Unknown > 0 && Source.Tax == 0
                    ? "Sin determinar"
                    : Clp(Source.Tax) + (Incomplete ? " (parcial)" : "");
            }
        }
        public string CreditCardText {
            get {
                if (Purchases == null || Purchases.TotalDocuments == 0) return "NO DETERMINADO";
                if (Purchases.ValidatedCount == 0) return "NO DETERMINADO (" + Purchases.PendingOrPotentialCount + " por revisar)";
                return Clp(Purchases.ValidatedCredit) + (PurchasesPending ? " respaldo lab (parcial)" : " respaldo lab (ref.)");
            }
        }
        public string PurchasesNote {
            get {
                if (Purchases == null || (Purchases.TotalDocuments == 0 && Purchases.VoidedCount == 0))
                    return "Compras locales del período: sin documentos registrados. Las compras aún no se sincronizan con la central.";
                string baseInfo = "Compras locales (" + Purchases.Basis + "): " + Purchases.TotalDocuments + " activas (" +
                    Purchases.ValidatedCount + " validadas con respaldo, " + Purchases.PendingOrPotentialCount + " pendientes/potenciales, " +
                    Purchases.RejectedCount + " rechazadas; " + Purchases.VoidedCount + " anuladas). " +
                    "IVA en compras pendientes de revisión: " + Clp(Purchases.PendingOrPotentialVat) + " (no acreditado).";
                if (Purchases.ValidatedCount > 0 && !Incomplete && !PurchasesPending) {
                    long diff = checked(Source.Tax - Purchases.ValidatedCredit);
                    if (diff >= 0)
                        baseInfo += " Referencia administrativa lab (NO F29): débito conocido (" + Clp(Source.Tax) + ") - crédito respaldo lab (" + Clp(Purchases.ValidatedCredit) + ") = " + Clp(diff) + ".";
                    else
                        baseInfo += " Referencia administrativa lab (NO F29): crédito respaldo lab (" + Clp(Purchases.ValidatedCredit) + ") supera débito conocido (" + Clp(Source.Tax) + "); remanente orientativo " + Clp(-diff) + ".";
                } else if (Purchases.ValidatedCount > 0) {
                    baseInfo += " Referencia neta incompleta: faltan ventas por clasificar y/o compras por revisar.";
                }
                return baseInfo + " No equivale a crédito aprobado por el SII ni se sincroniza todavía.";
            }
        }
        public string Warning {
            get {
                string w = (Incomplete ? "Estimación incompleta. Faltan ventas por clasificar. " : "");
                if (Source.VoidedCount > 0)
                    w += "Ventas anuladas excluidas del total del período: " + Source.VoidedCount + " (" + Clp(Source.VoidedGross) + "; registro histórico conservado). ";
                if (Purchases == null || Purchases.TotalDocuments == 0)
                    w += "Crédito de compras no informado. ";
                else if (PurchasesPending)
                    w += "Existen compras locales pendientes de revisión documental (no acreditadas). ";
                else if (Purchases.ValidatedCount == 0)
                    w += "Sin compras validadas con respaldo documental en el período. ";
                else
                    w += "Crédito de compras corresponde solo a respaldo de laboratorio, sin validación SII ni remanentes previos. ";
                return w + "IVA a pagar NO DETERMINADO. Esta reserva es orientativa, no el monto definitivo del SII.";
            }
        }
    }

    public sealed class PurchaseDraft {
        public DateTime Date;
        public string Supplier, DocumentType, Folio, Review;
        public long Net, Vat, Total;
        public void Validate() {
            if (Date.Year < 2000 || Date.Year > 2099 || String.IsNullOrWhiteSpace(Supplier) || Supplier.Length > 120 ||
                String.IsNullOrWhiteSpace(DocumentType) || DocumentType.Length > 40 || Folio == null || Folio.Length > 40 ||
                Net < 0 || Vat < 0 || Total < 0 || Total > 1000000000000L || checked(Net + Vat) != Total ||
                (Review != "PENDIENTE" && Review != "POTENCIAL" && Review != "NO_ACREDITABLE"))
                throw new ArgumentException("Compra preliminar no valida");
        }
        public long RecognizedCredit { get { Validate(); return 0; } } // Contrato conservador heredado: compras preliminares sin respaldo nunca acreditan.
    }

    public static class TaxAdministration {
        internal static void Ensure(Db db) {
            db.Exec("BEGIN IMMEDIATE");
            try {
                db.Exec("CREATE TABLE IF NOT EXISTS tax_context(id INTEGER PRIMARY KEY CHECK(id=1),regime TEXT NOT NULL,note TEXT NOT NULL,revision INTEGER NOT NULL)");
                if (db.ScalarLong("SELECT count(*) FROM tax_context") == 0)
                    db.Exec("INSERT INTO tax_context VALUES(1,'SIN_CONFIGURAR','Solo laboratorio; antecedentes tributarios pendientes',1)");
                db.Exec("COMMIT");
            } catch { try { db.Exec("ROLLBACK"); } catch { } throw; }
        }
        public static void SaveRegime(string path, string regime, string note) {
            if ((regime != "SIN_CONFIGURAR" && regime != "GENERAL_DECLARADO" && regime != "ESPECIAL_POR_REVISAR") || String.IsNullOrWhiteSpace(note) || note.Length > 240)
                throw new ArgumentException("Regimen y antecedentes requeridos");
            using (var db = new Db(ProjectPaths.Inside(path), false, false)) {
                db.Durable(); db.Exec("BEGIN IMMEDIATE");
                try {
                    DondeMonin.Alfa07.Admin.Access.Demand(db, path, "ADMIN");
                    db.Exec("UPDATE tax_context SET regime=?,note=?,revision=revision+1 WHERE id=1", regime, note);
                    DondeMonin.Alfa07.Admin.Access.Audit(db, path, "TAX_REGIME_DECLARED", regime);
                    db.Exec("COMMIT");
                } catch { try { db.Exec("ROLLBACK"); } catch { } throw; }
            }
        }
        public static void ClassifyFuture(string path, string code, string treatment, string evidence) {
            if (treatment != "AFECTA" && treatment != "EXENTA" && treatment != "NO_AFECTA" && treatment != "SIN_CLASIFICAR")
                throw new ArgumentException("Clasificacion invalida");
            if (String.IsNullOrWhiteSpace(evidence) || evidence.Length > 160)
                throw new ArgumentException("Documentar motivo/antecedente");
            using (var db = new Db(ProjectPaths.Inside(path), false, false)) {
                db.Durable(); db.Exec("BEGIN IMMEDIATE");
                try {
                    DondeMonin.Alfa07.Admin.Access.Demand(db, path, "ADMIN");
                    if (db.ScalarLong("SELECT count(*) FROM products WHERE code=?", code) != 1) throw new ArgumentException("Producto inexistente");
                    db.Exec("DELETE FROM tax_products WHERE code=?", code);
                    if (treatment != "SIN_CLASIFICAR") db.Exec("INSERT INTO tax_products VALUES(?,?,?)", code, treatment, evidence);
                    DondeMonin.Alfa07.Admin.Access.Audit(db, path, "TAX_FUTURE_CLASSIFICATION", code + ":" + treatment);
                    db.Exec("COMMIT");
                } catch { try { db.Exec("ROLLBACK"); } catch { } throw; }
            }
        }
    }

    public static class SimpleVat {
        public static VatSummary Build(DondeMonin.Alfa04.Reports.ReportResult result) {
            return Build(result, null);
        }
        public static VatSummary Build(DondeMonin.Alfa04.Reports.ReportResult result, PurchasePeriodSummary purchases) {
            var summary = new VatSummary { Source = result, Purchases = purchases, Regime = "SIN_CONFIGURAR", RegimeNote = "No habilita calculo para contribuyente real" };
            foreach (var sale in result.Sales) {
                long unknown = 0;
                foreach (var line in sale.Lines) if (line.Treatment == "SIN_CLASIFICAR") unknown = checked(unknown + line.Total);
                summary.HypotheticalUnknown = checked(summary.HypotheticalUnknown + DondeMonin.Alfa04.Reports.SalesReports.IncludedTax(unknown, 1900));
            }
            return summary;
        }
        public static void Export(VatSummary value, string path) {
            path = ProjectPaths.Inside(path);
            string temp = path + "." + Guid.NewGuid().ToString("N") + ".incompleto";
            using (var f = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            using (var w = new StreamWriter(f, new UTF8Encoding(true))) {
                w.WriteLine("Campo;Valor");
                w.WriteLine("GeneradoUTC;" + value.Source.GeneratedUtc.ToString("o"));
                w.WriteLine("Desde;" + value.Source.Start.ToString("yyyy-MM-dd"));
                w.WriteLine("Hasta;" + value.Source.End.ToString("yyyy-MM-dd"));
                w.WriteLine("Alcance;SQLite local - operaciones confirmadas y compras locales, no consolidado");
                w.WriteLine("VentasCLP;" + value.Source.Gross);
                w.WriteLine("VentasAnuladasCantidad;" + value.Source.VoidedCount);
                w.WriteLine("VentasAnuladasBrutoCLP;" + value.Source.VoidedGross);
                w.WriteLine("AfectasCLP;" + value.Source.Taxable);
                w.WriteLine("ExentasCLP;" + value.Source.Exempt);
                w.WriteLine("NoAfectasCLP;" + value.Source.NonTaxable);
                w.WriteLine("SinClasificarCLP;" + value.Source.Unknown);
                w.WriteLine("IVAConocidoParcialCLP;" + value.Source.Tax);
                w.WriteLine("HipoteticoSoloSinClasificar19CLP;" + value.HypotheticalUnknown);
                w.WriteLine("ComprasActivasCantidad;" + (value.Purchases == null ? 0 : value.Purchases.TotalDocuments));
                w.WriteLine("ComprasValidadasRespaldoLabCantidad;" + (value.Purchases == null ? 0 : value.Purchases.ValidatedCount));
                w.WriteLine("ComprasPendientesRevisionCantidad;" + (value.Purchases == null ? 0 : value.Purchases.PendingOrPotentialCount));
                w.WriteLine("IVAComprasRespaldoLabCLP;" + value.LabValidatedCredit);
                w.WriteLine("IVAComprasPendienteRevisionCLP;" + value.PendingPurchasesVat);
                w.WriteLine("CreditoComprasSII;NO DETERMINADO");
                w.WriteLine("IVAAproximadoAPagar;NO DETERMINADO");
                w.WriteLine("Advertencia;" + value.Warning);
                w.Flush(); f.Flush(true);
            }
            File.Move(temp, path); // No sobrescribe; conserva incompleto ante fallo.
        }
    }
}
