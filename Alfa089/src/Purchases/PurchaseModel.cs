using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace DondeMonin.Alfa085.Purchases
{
    public static class PurchaseRules
    {
        public static readonly string[] DocumentTypes = { "FACTURA_AFECTA", "FACTURA_EXENTA", "BOLETA", "NOTA_CREDITO", "NOTA_DEBITO", "OTRO" };
        public static readonly string[] ReviewStatuses = { "REGISTRADO", "PENDIENTE", "POTENCIAL", "RECHAZADO", "VALIDADO_CON_RESPALDO", "ANULADO" };

        public static string NormalizeCode(string value, string field)
        {
            string s = (value ?? "").Trim();
            if (!Regex.IsMatch(s, "\\A[A-Za-z0-9][A-Za-z0-9_-]{0,39}\\z")) throw new ArgumentException(field + " invalido");
            return s;
        }
        public static string NormalizeSupplierId(string value)
        {
            string s = (value ?? "").Trim().ToUpperInvariant().Replace(" ", "");
            if (!Regex.IsMatch(s, "\\A[A-Z0-9._-]{3,30}\\z")) throw new ArgumentException("Identificador de proveedor invalido");
            return s;
        }
        public static string NormalizeText(string value, int max, string field, bool required)
        {
            string s = (value ?? "").Trim();
            if (s.IndexOf('\0') >= 0 || s.Length > max || (required && s.Length == 0)) throw new ArgumentException(field + " invalido");
            return s;
        }
        public static string NormalizeDocType(string value)
        {
            string s = (value ?? "").Trim().ToUpperInvariant().Replace(' ', '_');
            foreach (string t in DocumentTypes) if (t == s) return t;
            throw new ArgumentException("Tipo de documento no admitido");
        }
        public static string NormalizeFolio(string value)
        {
            string s = (value ?? "").Trim().ToUpperInvariant();
            if (!Regex.IsMatch(s, "\\A[A-Z0-9._/-]{1,40}\\z")) throw new ArgumentException("Folio invalido");
            return s;
        }
        public static string NormalizeDate(string value)
        {
            DateTime d;
            string s = (value ?? "").Trim();
            if (!DateTime.TryParseExact(s, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out d) || d.Year < 2000 || d.Year > 2099)
                throw new ArgumentException("Fecha debe ser AAAA-MM-DD (2000-2099)");
            return d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        }
        public static string NormalizePeriod(string value)
        {
            DateTime d;
            string s = (value ?? "").Trim();
            if (!DateTime.TryParseExact(s + "-01", "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out d) || d.Year < 2000 || d.Year > 2099)
                throw new ArgumentException("Periodo debe ser AAAA-MM (2000-2099)");
            return d.ToString("yyyy-MM", CultureInfo.InvariantCulture);
        }
        public static string NormalizeStatus(string value)
        {
            string s = (value ?? "").Trim().ToUpperInvariant();
            foreach (string st in ReviewStatuses) if (st == s) return st;
            throw new ArgumentException("Estado de revision invalido");
        }
        public static bool CanCreditDocument(string docType, long vat)
        {
            return vat > 0 && (docType == "FACTURA_AFECTA" || docType == "NOTA_DEBITO" || docType == "NOTA_CREDITO");
        }
        public static long SignedCreditAmount(string docType, long vat)
        {
            if (!CanCreditDocument(docType, vat)) return 0;
            return docType == "NOTA_CREDITO" ? checked(-vat) : vat;
        }
        public static string ComputeFingerprint(string id, string localCode, string supplierId, string supplierName, string docType, string folio, string issueDate, string taxPeriod, long net, long vat, long total)
        {
            using (var ms = new MemoryStream())
            using (var w = new BinaryWriter(ms, Encoding.UTF8))
            {
                w.Write(1);
                foreach (string s in new[] { id, localCode, supplierId, supplierName, docType, folio, issueDate, taxPeriod }) w.Write(s);
                w.Write(net); w.Write(vat); w.Write(total); w.Flush();
                using (var sha = SHA256.Create()) return BitConverter.ToString(sha.ComputeHash(ms.ToArray())).Replace("-", "");
            }
        }
    }

    public sealed class PurchaseInput
    {
        public Guid Id = Guid.NewGuid();
        public string LocalCode = "COMPARTIDO";
        public string SupplierId = "";
        public string SupplierName = "";
        public string DocType = "FACTURA_AFECTA";
        public string Folio = "";
        public string IssueDate = "";
        public string TaxPeriod = "";
        public long Net;
        public long Vat;
        public long Total;
        public string EvidenceRef = "";
        public string Note = "";

        public PurchaseDocument NormalizeAndValidate()
        {
            if (Id == Guid.Empty) throw new ArgumentException("UUID de compra requerido");
            string id = Id.ToString("D");
            string local = PurchaseRules.NormalizeCode(LocalCode, "Local titular");
            string supId = PurchaseRules.NormalizeSupplierId(SupplierId);
            string supName = PurchaseRules.NormalizeText(SupplierName, 120, "Nombre proveedor", true);
            string docType = PurchaseRules.NormalizeDocType(DocType);
            string folio = PurchaseRules.NormalizeFolio(Folio);
            string issueDate = PurchaseRules.NormalizeDate(IssueDate);
            string taxPeriod = String.IsNullOrWhiteSpace(TaxPeriod) ? issueDate.Substring(0, 7) : PurchaseRules.NormalizePeriod(TaxPeriod);
            string evidence = PurchaseRules.NormalizeText(EvidenceRef, 200, "Referencia de respaldo", false);
            string note = PurchaseRules.NormalizeText(Note, 240, "Nota", false);
            if (Net < 0 || Vat < 0 || Total <= 0 || Total > 1000000000000L || checked(Net + Vat) != Total)
                throw new ArgumentException("Montos de compra inconsistentes (Neto + IVA debe igualar Total > 0)");
            if (docType == "FACTURA_EXENTA" && Vat != 0)
                throw new ArgumentException("Factura exenta no puede tener IVA mayor que cero");
            string fp = PurchaseRules.ComputeFingerprint(id, local, supId, supName, docType, folio, issueDate, taxPeriod, Net, Vat, Total);
            return new PurchaseDocument
            {
                Id = id, LocalCode = local, SupplierId = supId, SupplierName = supName,
                DocType = docType, Folio = folio, IssueDate = issueDate, TaxPeriod = taxPeriod,
                Net = Net, Vat = Vat, Total = Total, EvidenceRef = evidence,
                ReviewStatus = "REGISTRADO", ReviewNote = note, Fingerprint = fp, Revision = 1
            };
        }
    }

    public sealed class PurchaseDocument
    {
        public string Id, LocalCode, SupplierId, SupplierName, DocType, Folio, IssueDate, TaxPeriod;
        public long Net, Vat, Total, Revision;
        public string EvidenceRef, ReviewStatus, ReviewedBy, ReviewedUtc, ReviewNote, CreatedUtc, Fingerprint;
        public bool WasAlreadyStored;
        public long RecognizedLabCredit { get { return ReviewStatus == "VALIDADO_CON_RESPALDO" ? PurchaseRules.SignedCreditAmount(DocType, Vat) : 0; } }
    }

    public sealed class PurchaseHistoryEntry
    {
        public string Id, PurchaseId, OccurredUtc, Actor, Action, FromStatus, ToStatus, EvidenceRef, Note;
    }

    public sealed class PurchasePeriodSummary
    {
        public DateTime Start, End;
        public string Basis;
        public int TotalDocuments, VoidedCount, ValidatedCount, PendingOrPotentialCount, RejectedCount;
        public long TotalGross, ValidatedCredit, PendingOrPotentialVat;
        public readonly List<PurchaseDocument> Documents = new List<PurchaseDocument>();
    }
}
