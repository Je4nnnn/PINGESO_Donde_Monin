using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using DondeMonin.Alfa01.Infrastructure;
using DondeMonin.Alfa04.Reports;
using DondeMonin.Alfa05.Cash;
using DondeMonin.Alfa083.Reports;

namespace DondeMonin.Alfa089.Reports
{
    public static class ShareableReport
    {
        static readonly CultureInfo Chile = CultureInfo.GetCultureInfo("es-CL");

        public static string Escape(string text)
        {
            if (string.IsNullOrEmpty(text)) return "";
            var sb = new StringBuilder(text.Length + 16);
            foreach (char c in text)
            {
                if (c == '&') sb.Append("&amp;");
                else if (c == '<') sb.Append("&lt;");
                else if (c == '>') sb.Append("&gt;");
                else if (c == '"') sb.Append("&quot;");
                else if (c == '\'') sb.Append("&#39;");
                else sb.Append(c);
            }
            return sb.ToString();
        }

        static string Clp(long value)
        {
            return "$ " + value.ToString("N0", Chile);
        }

        public static void ExportHtml(VatSummary vat, ReportResult fallbackReport, IList<CashSummary> shifts, string destination)
        {
            var report = vat != null ? vat.Source : fallbackReport;
            if (report == null) throw new ArgumentNullException("report");
            destination = ProjectPaths.Inside(destination);
            if (File.Exists(destination)) throw new IOException("No sobrescribir reporte HTML anterior");

            var periodShifts = new List<CashSummary>();
            if (shifts != null)
            {
                foreach (var s in shifts)
                {
                    if (s == null || !s.Closed) continue;
                    var local = TimeZoneInfo.ConvertTimeFromUtc(DateTime.Parse(s.ClosedUtc, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind), SalesReports.BusinessZone);
                    if (local.Date >= report.Start.Date && local.Date <= report.End.Date)
                        periodShifts.Add(s);
                }
            }

            string html = BuildHtml(vat, report, periodShifts);
            string staging = ProjectPaths.Inside(destination + "." + Guid.NewGuid().ToString("N") + ".incompleto");
            using (var file = new FileStream(staging, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            using (var writer = new StreamWriter(file, new UTF8Encoding(true)))
            {
                writer.Write(html);
                writer.Flush();
                file.Flush(true);
            }
            File.Move(staging, destination);
        }

        public static string BuildHtml(VatSummary vat, ReportResult report, IList<CashSummary> periodShifts)
        {
            if (report == null) throw new ArgumentNullException("report");
            var sb = new StringBuilder(8192);
            sb.AppendLine("<!doctype html>");
            sb.AppendLine("<html lang=\"es\">");
            sb.AppendLine("<head>");
            sb.AppendLine("  <meta charset=\"utf-8\">");
            sb.AppendLine("  <meta name=\"viewport\" content=\"width=device-width,initial-scale=1\">");
            sb.AppendLine("  <title>DONDE MONIN · Resumen ejecutivo · " + Escape(report.Start.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)) + " a " + Escape(report.End.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)) + "</title>");
            sb.AppendLine("  <style>");
            sb.AppendLine("    :root{--bg:#f4f7f6;--card:#fff;--ink:#183338;--muted:#52696d;--accent:#0c6563;--warn:#7c3a00;--warnbg:#fff1d6;--line:#d5e0de;}");
            sb.AppendLine("    *{box-sizing:border-box;} body{margin:0;padding:24px;font-family:-apple-system,BlinkMacSystemFont,'Segoe UI',Roboto,sans-serif;background:var(--bg);color:var(--ink);line-height:1.45;}");
            sb.AppendLine("    .wrap{max-width:1040px;margin:0 auto;} .banner{background:var(--warnbg);border:1px solid #e6b86a;color:var(--warn);padding:12px 16px;border-radius:8px;font-weight:600;margin-bottom:18px;}");
            sb.AppendLine("    h1{margin:0 0 4px;font-size:22px;color:var(--accent);} h2{margin:22px 0 8px;font-size:16px;color:var(--accent);border-bottom:1px solid var(--line);padding-bottom:4px;}");
            sb.AppendLine("    .meta{color:var(--muted);font-size:13px;margin-bottom:14px;}");
            sb.AppendLine("    .grid{display:grid;grid-template-columns:repeat(auto-fit,minmax(200px,1fr));gap:10px;margin-bottom:14px;}");
            sb.AppendLine("    .card{background:var(--card);border:1px solid var(--line);border-radius:8px;padding:12px;} .card .lbl{font-size:12px;color:var(--muted);} .card .val{font-size:19px;font-weight:700;color:var(--accent);margin-top:4px;}");
            sb.AppendLine("    .card.warn{background:var(--warnbg);border-color:#e6b86a;} .card.warn .val{color:var(--warn);font-size:16px;}");
            sb.AppendLine("    table{width:100%;border-collapse:collapse;background:var(--card);border:1px solid var(--line);font-size:13px;margin-bottom:12px;}");
            sb.AppendLine("    th,td{padding:7px 9px;border-bottom:1px solid var(--line);text-align:left;} th{background:#eaf2f0;font-weight:600;} td.num,th.num{text-align:right;font-variant-numeric:tabular-nums;}");
            sb.AppendLine("    .note{background:var(--card);border:1px solid var(--line);border-radius:8px;padding:12px;font-size:13px;color:var(--muted);}");
            sb.AppendLine("    @media print{body{background:#fff;padding:0;} .card,table,.banner,.note{break-inside:avoid;} }");
            sb.AppendLine("  </style>");
            sb.AppendLine("</head>");
            sb.AppendLine("<body><div class=\"wrap\">");
            sb.AppendLine("  <h1>DONDE MONIN · ALFA 0.8.9 · Resumen ejecutivo local</h1>");
            sb.AppendLine("  <div class=\"meta\">Período (hora Chile): <strong>" + Escape(report.Start.ToString("dd-MM-yyyy", CultureInfo.InvariantCulture)) + "</strong> al <strong>" + Escape(report.End.ToString("dd-MM-yyyy", CultureInfo.InvariantCulture)) + "</strong> · Zona: " + Escape(report.Zone) + " · Generado UTC: " + Escape(report.GeneratedUtc.ToString("o", CultureInfo.InvariantCulture)) + "</div>");
            sb.AppendLine("  <div class=\"banner\">SOLO LABORATORIO · DATOS FICTICIOS · NO ES F29 NI DOCUMENTO TRIBUTARIO · IVA A PAGAR: NO DETERMINADO</div>");

            sb.AppendLine("  <h2>1. Resumen del período</h2>");
            sb.AppendLine("  <div class=\"grid\">");
            Card(sb, "Ventas vigentes (bruto)", Clp(report.Gross), false);
            Card(sb, "Operaciones vigentes", report.Sales.Count.ToString("N0", Chile), false);
            Card(sb, "Ventas anuladas excluidas", report.VoidedCount.ToString("N0", Chile) + " (" + Clp(report.VoidedGross) + ")", false);
            Card(sb, "Ventas afectas", Clp(report.Taxable), false);
            Card(sb, "Ventas exentas / no afectas", Clp(report.Exempt) + " / " + Clp(report.NonTaxable), false);
            Card(sb, "Ventas sin clasificar", Clp(report.Unknown), report.Unknown > 0);
            Card(sb, "Base neta imponible estimada", Clp(report.Net), false);
            Card(sb, "IVA contenido estimado", vat != null ? vat.KnownText : Clp(report.Tax), false);
            Card(sb, "Reserva administrativa estimada", Clp(report.Reserve), false);
            if (vat != null)
            {
                Card(sb, "Crédito compras (respaldo lab)", vat.CreditCardText, false);
                Card(sb, "IVA compras pendiente revisión", Clp(vat.PendingPurchasesVat), vat.PendingPurchasesVat > 0);
            }
            Card(sb, "IVA aproximado a pagar (SII)", "NO DETERMINADO", true);
            sb.AppendLine("  </div>");

            if (periodShifts != null && periodShifts.Count > 0)
            {
                sb.AppendLine("  <h2>2. Cortes de caja cerrados en el período (desglose por medio de pago)</h2>");
                sb.AppendLine("  <table><thead><tr><th>Turno</th><th>Local</th><th>Cierre Chile</th><th class=\"num\">Vendido</th><th class=\"num\">Efectivo</th><th class=\"num\">Débito</th><th class=\"num\">Crédito</th><th class=\"num\">Tarjeta total</th><th class=\"num\">Transferencia</th><th class=\"num\">Diferencia</th></tr></thead><tbody>");
                long sumGross = 0, sumCash = 0, sumDebit = 0, sumCredit = 0, sumCard = 0, sumTransfer = 0, sumDiff = 0;
                foreach (var s in periodShifts)
                {
                    sumGross = checked(sumGross + s.Gross);
                    sumCash = checked(sumCash + s.Cash);
                    sumDebit = checked(sumDebit + s.Debit);
                    sumCredit = checked(sumCredit + s.Credit);
                    sumCard = checked(sumCard + s.Card);
                    sumTransfer = checked(sumTransfer + s.Transfer);
                    sumDiff = checked(sumDiff + s.Difference);
                    sb.AppendLine("    <tr><td>" + Escape(s.Id.Length >= 8 ? s.Id.Substring(0, 8) : s.Id) + "</td><td>" + Escape(s.Truck) + "</td><td>" + Escape(CashService.Local(s.ClosedUtc)) + "</td><td class=\"num\">" + Escape(Clp(s.Gross)) + "</td><td class=\"num\">" + Escape(Clp(s.Cash)) + "</td><td class=\"num\">" + Escape(Clp(s.Debit)) + "</td><td class=\"num\">" + Escape(Clp(s.Credit)) + "</td><td class=\"num\">" + Escape(Clp(s.Card)) + "</td><td class=\"num\">" + Escape(Clp(s.Transfer)) + "</td><td class=\"num\">" + Escape(Clp(s.Difference)) + "</td></tr>");
                }
                sb.AppendLine("    <tr><th colspan=\"3\">Total turnos cerrados (" + periodShifts.Count + ")</th><th class=\"num\">" + Escape(Clp(sumGross)) + "</th><th class=\"num\">" + Escape(Clp(sumCash)) + "</th><th class=\"num\">" + Escape(Clp(sumDebit)) + "</th><th class=\"num\">" + Escape(Clp(sumCredit)) + "</th><th class=\"num\">" + Escape(Clp(sumCard)) + "</th><th class=\"num\">" + Escape(Clp(sumTransfer)) + "</th><th class=\"num\">" + Escape(Clp(sumDiff)) + "</th></tr>");
                sb.AppendLine("  </tbody></table>");
            }

            sb.AppendLine("  <h2>3. Productos vendidos (snapshot histórico)</h2>");
            if (report.Products.Count == 0)
                sb.AppendLine("  <p class=\"meta\">Sin ventas vigentes en el período.</p>");
            else
            {
                sb.AppendLine("  <table><thead><tr><th>Código</th><th>Descripción histórica</th><th class=\"num\">Precio CLP</th><th class=\"num\">Cantidad</th><th class=\"num\">Total CLP</th></tr></thead><tbody>");
                foreach (var p in report.Products)
                    sb.AppendLine("    <tr><td>" + Escape(p.Code) + "</td><td>" + Escape(p.Description) + "</td><td class=\"num\">" + Escape(Clp(p.Price)) + "</td><td class=\"num\">" + p.Quantity.ToString("N0", Chile) + "</td><td class=\"num\">" + Escape(Clp(p.Total)) + "</td></tr>");
                sb.AppendLine("  </tbody></table>");
            }

            if (report.VoidedSales.Count > 0)
            {
                sb.AppendLine("  <h2>4. Ventas anuladas en el período (historial inmutable)</h2>");
                sb.AppendLine("  <table><thead><tr><th>Fecha venta Chile</th><th>UUID venta</th><th class=\"num\">Monto CLP</th><th>Motivo</th><th>Stock devuelto</th><th>Caja</th><th>Autorizó</th></tr></thead><tbody>");
                foreach (var v in report.VoidedSales)
                    sb.AppendLine("    <tr><td>" + Escape(v.SaleLocal.ToString("dd-MM-yyyy HH:mm:ss", CultureInfo.InvariantCulture)) + "</td><td>" + Escape(v.SaleId.ToString("D")) + "</td><td class=\"num\">" + Escape(Clp(v.Total)) + "</td><td>" + Escape(v.Reason) + "</td><td>" + (v.RestoredStock ? "Sí" : "No") + "</td><td>" + Escape(v.CashCompensation) + "</td><td>" + Escape(v.Actor) + "</td></tr>");
                sb.AppendLine("  </tbody></table>");
            }

            if (vat != null && vat.Purchases != null && vat.Purchases.Documents.Count > 0)
            {
                sb.AppendLine("  <h2>5. Compras locales registradas (respaldo de laboratorio)</h2>");
                sb.AppendLine("  <table><thead><tr><th>Fecha</th><th>Período</th><th>Local</th><th>Proveedor</th><th>Tipo</th><th>Folio</th><th class=\"num\">Neto</th><th class=\"num\">IVA</th><th class=\"num\">Total</th><th>Estado</th><th>Respaldo</th></tr></thead><tbody>");
                foreach (var d in vat.Purchases.Documents)
                    sb.AppendLine("    <tr><td>" + Escape(d.IssueDate) + "</td><td>" + Escape(d.TaxPeriod) + "</td><td>" + Escape(d.LocalCode) + "</td><td>" + Escape(d.SupplierName + " (" + d.SupplierId + ")") + "</td><td>" + Escape(d.DocType) + "</td><td>" + Escape(d.Folio) + "</td><td class=\"num\">" + Escape(Clp(d.Net)) + "</td><td class=\"num\">" + Escape(Clp(d.Vat)) + "</td><td class=\"num\">" + Escape(Clp(d.Total)) + "</td><td>" + Escape(d.ReviewStatus) + "</td><td>" + Escape(d.EvidenceRef) + "</td></tr>");
                sb.AppendLine("  </tbody></table>");
            }

            sb.AppendLine("  <h2>Supuestos y advertencias</h2>");
            sb.AppendLine("  <div class=\"note\">");
            sb.AppendLine("    <p>" + Escape(vat != null ? vat.Warning : "Resumen local basado en SQLite. IVA a pagar: NO DETERMINADO. Sin validez tributaria ni emisión SII.") + "</p>");
            if (vat != null) sb.AppendLine("    <p>" + Escape(vat.PurchasesNote) + "</p>");
            sb.AppendLine("    <p>Documento HTML autocontenido (sin recursos externos), imprimible a PDF desde el navegador. Generado solo para laboratorio.</p>");
            sb.AppendLine("  </div>");
            sb.AppendLine("</div></body></html>");
            return sb.ToString();
        }

        static void Card(StringBuilder sb, string label, string value, bool warn)
        {
            sb.AppendLine("    <div class=\"card" + (warn ? " warn" : "") + "\"><div class=\"lbl\">" + Escape(label) + "</div><div class=\"val\">" + Escape(value) + "</div></div>");
        }
    }
}
