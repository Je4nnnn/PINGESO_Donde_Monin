using System;
using System.Collections.Generic;
using System.Globalization;
using DondeMonin.Alfa01.Infrastructure;
using DondeMonin.Alfa01.Persistence;

namespace DondeMonin.Alfa085.Purchases
{
    public sealed class PurchaseService
    {
        readonly string path;
        public string Database { get { return path; } }
        public PurchaseService(string path) { this.path = ProjectPaths.Inside(path); }

        static PurchaseDocument ReadRow(Statement r)
        {
            return new PurchaseDocument
            {
                Id = r.Text(0), LocalCode = r.Text(1), SupplierId = r.Text(2), SupplierName = r.Text(3),
                DocType = r.Text(4), Folio = r.Text(5), IssueDate = r.Text(6), TaxPeriod = r.Text(7),
                Net = r.Long(8), Vat = r.Long(9), Total = r.Long(10), EvidenceRef = r.Text(11),
                ReviewStatus = r.Text(12), ReviewedBy = r.Text(13), ReviewedUtc = r.Text(14),
                ReviewNote = r.Text(15), CreatedUtc = r.Text(16), Revision = r.Long(17), Fingerprint = r.Text(18)
            };
        }

        const string SelectCols = "SELECT id,local_code,supplier_id,supplier_name,doc_type,folio,issue_date,tax_period,net,vat,total,evidence_ref,review_status,reviewed_by,reviewed_utc,review_note,created_utc,revision,fingerprint FROM purchases";

        static string CurrentActor(string dbPath)
        {
            string user = DondeMonin.Alfa07.Admin.Access.User(dbPath);
            return String.IsNullOrEmpty(user) ? "LAB_UNCONFIGURED" : user;
        }

        internal static PurchaseDocument InsertInside(Db db, string dbPath, PurchaseInput input)
        {
            if (input == null) throw new ArgumentNullException("input");
            PurchaseDocument doc = input.NormalizeAndValidate();
            using (var existing = db.Query(SelectCols + " WHERE id=?", doc.Id))
            {
                if (existing.Row())
                {
                    PurchaseDocument stored = ReadRow(existing);
                    if (stored.Fingerprint != doc.Fingerprint)
                        throw new InvalidOperationException("UUID de compra ya existe con distinto contenido");
                    stored.WasAlreadyStored = true;
                    return stored;
                }
            }
            if (db.ScalarLong("SELECT COUNT(*) FROM purchases WHERE supplier_id=? AND doc_type=? AND folio=? AND review_status<>'ANULADO'",
                    doc.SupplierId, doc.DocType, doc.Folio) > 0)
                throw new InvalidOperationException("Documento duplicado para este emisor, tipo y folio");

            string now = DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture);
            string actor = CurrentActor(dbPath);
            doc.CreatedUtc = now; doc.ReviewedBy = ""; doc.ReviewedUtc = "";
            db.Exec("INSERT INTO purchases VALUES(?,?,?,?,?,?,?,?,?,?,?,?,?,?,?,?,?,?,?)",
                doc.Id, doc.LocalCode, doc.SupplierId, doc.SupplierName, doc.DocType, doc.Folio,
                doc.IssueDate, doc.TaxPeriod, doc.Net, doc.Vat, doc.Total, doc.EvidenceRef,
                "REGISTRADO", "", "", doc.ReviewNote, now, 1L, doc.Fingerprint);
            db.Exec("INSERT INTO purchase_history VALUES(?,?,?,?,?,?,?,?,?)",
                Guid.NewGuid().ToString("D"), doc.Id, now, actor, "REGISTER", "", "REGISTRADO", doc.EvidenceRef,
                String.IsNullOrEmpty(doc.ReviewNote) ? "Registro inicial de laboratorio" : doc.ReviewNote);
            DondeMonin.Alfa08.Sync.OperationEvents.PurchaseRecorded(db, doc);
            DondeMonin.Alfa07.Admin.Access.Audit(db, dbPath, "PURCHASE_REGISTER", doc.SupplierId + ":" + doc.DocType + ":" + doc.Folio);
            return doc;
        }

        public PurchaseDocument Register(PurchaseInput input)
        {
            using (var db = new Db(path, false, false))
            {
                db.Durable();
                db.Exec("BEGIN IMMEDIATE");
                try
                {
                    DondeMonin.Alfa07.Admin.Access.Demand(db, path, "ADMIN");
                    PurchaseDocument doc = InsertInside(db, path, input);
                    db.Exec("COMMIT");
                    return doc;
                }
                catch { try { db.Exec("ROLLBACK"); } catch { } throw; }
            }
        }

        public PurchaseDocument Review(string purchaseId, string targetStatus, string evidenceRef, string note, long expectedRevision)
        {
            if (String.IsNullOrWhiteSpace(purchaseId)) throw new ArgumentException("ID de compra requerido");
            string nextStatus = PurchaseRules.NormalizeStatus(targetStatus);
            if (nextStatus == "REGISTRADO") throw new ArgumentException("Use un estado de revision o anulacion");
            string cleanEvidence = PurchaseRules.NormalizeText(evidenceRef, 200, "Referencia de respaldo", false);
            string cleanNote = PurchaseRules.NormalizeText(note, 240, "Fundamento / motivo", true);
            using (var db = new Db(path, false, false))
            {
                db.Durable();
                db.Exec("BEGIN IMMEDIATE");
                try
                {
                    DondeMonin.Alfa07.Admin.Access.Demand(db, path, "ADMIN");
                    PurchaseDocument current = null;
                    using (var r = db.Query(SelectCols + " WHERE id=?", purchaseId))
                        if (r.Row()) current = ReadRow(r);
                    if (current == null) throw new ArgumentException("Compra no encontrada");
                    if (current.ReviewStatus == "ANULADO") throw new InvalidOperationException("Compra anulada no admite cambios");
                    if (current.Revision != expectedRevision) throw new InvalidOperationException("Revision obsoleta; recargue la compra");

                    string effectiveEvidence = String.IsNullOrEmpty(cleanEvidence) ? current.EvidenceRef : cleanEvidence;
                    if (nextStatus == "VALIDADO_CON_RESPALDO")
                    {
                        if (!PurchaseRules.CanCreditDocument(current.DocType, current.Vat))
                            throw new InvalidOperationException("Este documento no es acreditable (requiere factura afecta/nota con IVA > 0)");
                        if (String.IsNullOrWhiteSpace(effectiveEvidence))
                            throw new ArgumentException("Se requiere referencia de respaldo documental para validar");
                    }

                    string now = DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture);
                    string actor = CurrentActor(db, path);
                    string action = nextStatus == "ANULADO" ? "VOID" : "REVIEW";
                    db.Exec("UPDATE purchases SET evidence_ref=?, review_status=?, reviewed_by=?, reviewed_utc=?, review_note=?, revision=revision+1 WHERE id=? AND revision=?",
                        effectiveEvidence, nextStatus, actor, now, cleanNote, current.Id, expectedRevision);
                    if (db.ScalarLong("SELECT changes()") != 1) throw new InvalidOperationException("No se pudo actualizar revision");
                    string histId = Guid.NewGuid().ToString("D");
                    db.Exec("INSERT INTO purchase_history VALUES(?,?,?,?,?,?,?,?,?)",
                        histId, current.Id, now, actor, action, current.ReviewStatus, nextStatus, effectiveEvidence, cleanNote);
                    DondeMonin.Alfa07.Admin.Access.Audit(db, path, nextStatus == "ANULADO" ? "PURCHASE_VOID" : "PURCHASE_REVIEW",
                        current.SupplierId + ":" + current.Folio + ":" + current.ReviewStatus + "->" + nextStatus);
                    PurchaseDocument updated;
                    using (var r = db.Query(SelectCols + " WHERE id=?", current.Id))
                    {
                        if (!r.Row()) throw new InvalidOperationException("Compra no recuperada");
                        updated = ReadRow(r);
                    }
                    if (nextStatus == "ANULADO")
                        DondeMonin.Alfa08.Sync.OperationEvents.PurchaseVoided(db, histId, updated, actor, cleanNote);
                    else
                        DondeMonin.Alfa08.Sync.OperationEvents.PurchaseReviewed(db, histId, updated, actor, cleanNote);
                    db.Exec("COMMIT");
                    return updated;
                }
                catch { try { db.Exec("ROLLBACK"); } catch { } throw; }
            }
        }

        static string CurrentActor(Db db, string dbPath)
        {
            string user = DondeMonin.Alfa07.Admin.Access.User(dbPath);
            if (!String.IsNullOrEmpty(user)) return user;
            return db.ScalarLong("SELECT COUNT(*) FROM admin_users") == 0 ? "LAB_UNCONFIGURED" : "UNKNOWN";
        }

        public PurchaseDocument Void(string purchaseId, string reason, long expectedRevision)
        {
            return Review(purchaseId, "ANULADO", "", reason, expectedRevision);
        }

        public PurchaseDocument Find(string purchaseId)
        {
            using (var db = new Db(path, true, false))
            using (var r = db.Query(SelectCols + " WHERE id=?", purchaseId))
                return r.Row() ? ReadRow(r) : null;
        }

        public IList<PurchaseHistoryEntry> History(string purchaseId)
        {
            var list = new List<PurchaseHistoryEntry>();
            using (var db = new Db(path, true, false))
            using (var r = db.Query("SELECT id,purchase_id,occurred_utc,actor,action,from_status,to_status,evidence_ref,note FROM purchase_history WHERE purchase_id=? ORDER BY occurred_utc, rowid", purchaseId))
            {
                while (r.Row())
                    list.Add(new PurchaseHistoryEntry
                    {
                        Id = r.Text(0), PurchaseId = r.Text(1), OccurredUtc = r.Text(2), Actor = r.Text(3),
                        Action = r.Text(4), FromStatus = r.Text(5), ToStatus = r.Text(6), EvidenceRef = r.Text(7), Note = r.Text(8)
                    });
            }
            return list.AsReadOnly();
        }

        public PurchasePeriodSummary Query(DateTime start, DateTime end)
        {
            start = start.Date; end = end.Date;
            if (start.Year < 2000 || end.Year > 2099 || end < start || (end - start).TotalDays > 3660)
                throw new ArgumentException("Rango de compras invalido");
            bool fullMonths = start.Day == 1 && end.Day == DateTime.DaysInMonth(end.Year, end.Month);
            var summary = new PurchasePeriodSummary
            {
                Start = start, End = end,
                Basis = fullMonths ? "Periodo tributario (AAAA-MM)" : "Fecha de emision del documento (AAAA-MM-DD)"
            };
            string sql = fullMonths
                ? SelectCols + " WHERE tax_period>=? AND tax_period<=? ORDER BY issue_date, supplier_id, folio"
                : SelectCols + " WHERE issue_date>=? AND issue_date<=? ORDER BY issue_date, supplier_id, folio";
            string p1 = fullMonths ? start.ToString("yyyy-MM", CultureInfo.InvariantCulture) : start.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            string p2 = fullMonths ? end.ToString("yyyy-MM", CultureInfo.InvariantCulture) : end.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            using (var db = new Db(path, true, false))
            using (var r = db.Query(sql, p1, p2))
            {
                while (r.Row())
                {
                    PurchaseDocument doc = ReadRow(r);
                    summary.Documents.Add(doc);
                    if (doc.ReviewStatus == "ANULADO") { summary.VoidedCount++; continue; }
                    summary.TotalDocuments++;
                    summary.TotalGross = checked(summary.TotalGross + doc.Total);
                    if (doc.ReviewStatus == "VALIDADO_CON_RESPALDO")
                    {
                        summary.ValidatedCount++;
                        summary.ValidatedCredit = checked(summary.ValidatedCredit + doc.RecognizedLabCredit);
                    }
                    else if (doc.ReviewStatus == "RECHAZADO")
                    {
                        summary.RejectedCount++;
                    }
                    else
                    {
                        summary.PendingOrPotentialCount++;
                        summary.PendingOrPotentialVat = checked(summary.PendingOrPotentialVat + doc.Vat);
                    }
                }
            }
            return summary;
        }
    }
}
