using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;
using DondeMonin.Alfa01.Infrastructure;
using DondeMonin.Alfa01.Persistence;

namespace DondeMonin.Alfa085.Purchases
{
    public sealed class PurchaseImportRow
    {
        public int LineNumber;
        public PurchaseInput Input;
        public PurchaseDocument Normalized;
    }

    public sealed class PurchaseImportPreview
    {
        public string SourcePath, SourceName, Hash;
        public readonly List<PurchaseImportRow> Rows = new List<PurchaseImportRow>();
        public readonly List<string> Errors = new List<string>();
        public readonly List<string> Warnings = new List<string>();
        public int NewCount, DuplicateInDbCount;
        public bool Valid { get { return Errors.Count == 0 && Rows.Count > 0; } }
    }

    public sealed class PurchaseImporter
    {
        readonly string dbPath;
        static readonly XNamespace Main = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
        static readonly XNamespace Rel = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";

        public PurchaseImporter(string dbPath) { this.dbPath = ProjectPaths.Inside(dbPath); }

        public static string FileHash(string path)
        {
            using (var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read))
            using (var sha = SHA256.Create())
                return BitConverter.ToString(sha.ComputeHash(file)).Replace("-", "");
        }

        static string NormalizeHeader(string text)
        {
            string s = (text ?? "").Trim().ToLowerInvariant();
            s = s.Replace("á", "a").Replace("é", "e").Replace("í", "i").Replace("ó", "o").Replace("ú", "u").Replace("ñ", "n");
            var sb = new StringBuilder();
            foreach (char c in s) if (char.IsLetterOrDigit(c)) sb.Append(c);
            return sb.ToString();
        }

        static long ParseClp(string raw, string field, bool allowZero)
        {
            string s = (raw ?? "").Trim();
            if (s.StartsWith("$", StringComparison.Ordinal)) s = s.Substring(1).Trim();
            if (Regex.IsMatch(s, "\\A[0-9]+(?:\\.0+)?\\z")) s = s.Split('.')[0];
            else if (Regex.IsMatch(s, "\\A[1-9][0-9]{0,2}(?:\\.[0-9]{3})+\\z")) s = s.Replace(".", "");
            else if (!Regex.IsMatch(s, "\\A[0-9]+\\z")) throw new FormatException(field + " debe ser entero CLP");
            long value;
            if (!Int64.TryParse(s, NumberStyles.None, CultureInfo.InvariantCulture, out value) || value > 1000000000000L || (!allowZero && value == 0))
                throw new FormatException(field + " fuera de limites");
            return value;
        }

        static List<string> SplitCsvLine(string line, char delimiter)
        {
            var cols = new List<string>();
            var current = new StringBuilder();
            bool inQuotes = false;
            for (int i = 0; i < line.Length; i++)
            {
                char ch = line[i];
                if (inQuotes)
                {
                    if (ch == '"')
                    {
                        if (i + 1 < line.Length && line[i + 1] == '"') { current.Append('"'); i++; }
                        else inQuotes = false;
                    }
                    else current.Append(ch);
                }
                else
                {
                    if (ch == '"') inQuotes = true;
                    else if (ch == delimiter) { cols.Add(current.ToString()); current.Clear(); }
                    else current.Append(ch);
                }
            }
            if (inQuotes) throw new FormatException("Comillas sin cerrar en CSV");
            cols.Add(current.ToString());
            return cols;
        }

        static List<Tuple<int, List<string>>> ReadCsv(string path)
        {
            var info = new FileInfo(path);
            if (info.Length == 0 || info.Length > 2 * 1024 * 1024) throw new InvalidDataException("CSV vacio o supera 2 MB");
            string[] lines = File.ReadAllLines(path, Encoding.UTF8);
            var rows = new List<Tuple<int, List<string>>>();
            char delimiter = ';';
            bool detected = false;
            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i];
                if (i == 0 && line.Length > 0 && line[0] == '\uFEFF') line = line.Substring(1);
                if (String.IsNullOrWhiteSpace(line)) continue;
                if (!detected)
                {
                    int semis = line.Split(';').Length - 1, commas = line.Split(',').Length - 1;
                    delimiter = semis >= commas ? ';' : ',';
                    detected = true;
                }
                rows.Add(Tuple.Create(i + 1, SplitCsvLine(line, delimiter)));
            }
            return rows;
        }

        static XDocument ReadXml(ZipArchive zip, string name)
        {
            var entry = zip.GetEntry(name);
            if (entry == null || entry.Length > 8000000) throw new InvalidDataException("Parte XML ausente o excesiva");
            var settings = new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, MaxCharactersInDocument = 8000000 };
            using (var stream = entry.Open())
            using (var reader = XmlReader.Create(stream, settings))
                return XDocument.Load(reader);
        }

        static int ColIndex(string cellRef)
        {
            int col = 0;
            foreach (char ch in cellRef)
            {
                if (ch >= 'A' && ch <= 'Z') col = col * 26 + (ch - 'A' + 1);
                else if (ch >= 'a' && ch <= 'z') col = col * 26 + (ch - 'a' + 1);
                else break;
            }
            return col - 1;
        }

        static List<Tuple<int, List<string>>> ReadXlsx(string path)
        {
            var info = new FileInfo(path);
            if (info.Length == 0 || info.Length > 5 * 1024 * 1024) throw new InvalidDataException("XLSX vacio o supera 5 MB");
            using (var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read))
            using (var zip = new ZipArchive(fs, ZipArchiveMode.Read))
            {
                var shared = new List<string>();
                if (zip.GetEntry("xl/sharedStrings.xml") != null)
                {
                    var ss = ReadXml(zip, "xl/sharedStrings.xml");
                    foreach (var si in ss.Root.Elements(Main + "si"))
                    {
                        var sb = new StringBuilder();
                        foreach (var t in si.Descendants(Main + "t")) sb.Append(t.Value);
                        shared.Add(sb.ToString());
                    }
                }
                var wb = ReadXml(zip, "xl/workbook.xml");
                var rels = ReadXml(zip, "xl/_rels/workbook.xml.rels");
                var firstSheet = wb.Root.Element(Main + "sheets").Element(Main + "sheet");
                if (firstSheet == null) throw new InvalidDataException("XLSX sin hojas");
                string rid = (string)firstSheet.Attribute(Rel + "id");
                string target = null;
                foreach (var rel in rels.Root.Elements())
                    if ((string)rel.Attribute("Id") == rid) { target = (string)rel.Attribute("Target"); break; }
                if (String.IsNullOrEmpty(target)) throw new InvalidDataException("Hoja XLSX no resuelta");
                string sheetEntry = target.StartsWith("/", StringComparison.Ordinal) ? target.TrimStart('/') : "xl/" + target.TrimStart('/');
                var doc = ReadXml(zip, sheetEntry);
                var rows = new List<Tuple<int, List<string>>>();
                foreach (var row in doc.Root.Element(Main + "sheetData").Elements(Main + "row"))
                {
                    int rowNum = int.Parse((string)row.Attribute("r"), CultureInfo.InvariantCulture);
                    var vals = new List<string>();
                    foreach (var c in row.Elements(Main + "c"))
                    {
                        int idx = ColIndex((string)c.Attribute("r"));
                        while (vals.Count <= idx) vals.Add("");
                        string type = (string)c.Attribute("t") ?? "";
                        string text = "";
                        if (type == "s")
                        {
                            var v = c.Element(Main + "v");
                            int si = v == null ? -1 : int.Parse(v.Value, CultureInfo.InvariantCulture);
                            if (si >= 0 && si < shared.Count) text = shared[si];
                        }
                        else if (type == "inlineStr")
                        {
                            var isEl = c.Element(Main + "is");
                            if (isEl != null) text = isEl.Value;
                        }
                        else
                        {
                            var v = c.Element(Main + "v");
                            if (v != null) text = v.Value;
                        }
                        vals[idx] = text;
                    }
                    bool any = false;
                    foreach (string s in vals) if (!String.IsNullOrWhiteSpace(s)) { any = true; break; }
                    if (any) rows.Add(Tuple.Create(rowNum, vals));
                }
                return rows;
            }
        }

        public PurchaseImportPreview Preview(string filePath)
        {
            var preview = new PurchaseImportPreview { SourcePath = Path.GetFullPath(filePath), SourceName = Path.GetFileName(filePath) };
            try
            {
                if (preview.SourcePath.StartsWith(@"\\", StringComparison.Ordinal)) throw new InvalidDataException("Solo archivos locales");
                string ext = Path.GetExtension(filePath).ToLowerInvariant();
                if (ext != ".csv" && ext != ".xlsx") throw new InvalidDataException("Solo se admite CSV o XLSX local");
                preview.Hash = FileHash(preview.SourcePath);
                var rawRows = ext == ".csv" ? ReadCsv(preview.SourcePath) : ReadXlsx(preview.SourcePath);
                if (rawRows.Count < 2) { preview.Errors.Add("El archivo requiere cabecera y al menos una fila de compra."); return preview; }

                var headerMap = new Dictionary<string, int>(StringComparer.Ordinal);
                var headerCols = rawRows[0].Item2;
                for (int i = 0; i < headerCols.Count; i++)
                {
                    string norm = NormalizeHeader(headerCols[i]);
                    if (norm.Length > 0 && !headerMap.ContainsKey(norm)) headerMap[norm] = i;
                }
                string[] required = { "fecha", "proveedorid", "proveedor", "tipodocumento", "folio", "neto", "iva", "total" };
                foreach (string req in required)
                    if (!headerMap.ContainsKey(req)) preview.Errors.Add("Falta columna obligatoria: " + req);
                if (preview.Errors.Count > 0) return preview;

                var existingDocs = new HashSet<string>(StringComparer.Ordinal);
                using (var db = new Db(dbPath, true, false))
                using (var r = db.Query("SELECT supplier_id,doc_type,folio FROM purchases WHERE review_status<>'ANULADO'"))
                    while (r.Row()) existingDocs.Add(r.Text(0) + "|" + r.Text(1) + "|" + r.Text(2));

                var seenInFile = new HashSet<string>(StringComparer.Ordinal);
                Func<List<string>, string, string> cell = delegate(List<string> cols, string key)
                {
                    int idx;
                    return headerMap.TryGetValue(key, out idx) && idx < cols.Count ? cols[idx] : "";
                };

                for (int i = 1; i < rawRows.Count; i++)
                {
                    int lineNo = rawRows[i].Item1;
                    var cols = rawRows[i].Item2;
                    try
                    {
                        var input = new PurchaseInput
                        {
                            Id = Guid.NewGuid(),
                            IssueDate = cell(cols, "fecha"),
                            TaxPeriod = cell(cols, "periodo"),
                            LocalCode = String.IsNullOrWhiteSpace(cell(cols, "local")) ? "COMPARTIDO" : cell(cols, "local"),
                            SupplierId = cell(cols, "proveedorid"),
                            SupplierName = cell(cols, "proveedor"),
                            DocType = cell(cols, "tipodocumento"),
                            Folio = cell(cols, "folio"),
                            Net = ParseClp(cell(cols, "neto"), "Neto", true),
                            Vat = ParseClp(cell(cols, "iva"), "IVA", true),
                            Total = ParseClp(cell(cols, "total"), "Total", false),
                            EvidenceRef = cell(cols, "respaldoref"),
                            Note = String.IsNullOrWhiteSpace(cell(cols, "nota")) ? ("Importado de " + preview.SourceName) : cell(cols, "nota")
                        };
                        var norm = input.NormalizeAndValidate();
                        string key = norm.SupplierId + "|" + norm.DocType + "|" + norm.Folio;
                        if (!seenInFile.Add(key))
                        {
                            preview.Errors.Add("Fila " + lineNo + ": documento duplicado dentro del archivo (" + norm.SupplierId + " " + norm.DocType + " " + norm.Folio + ").");
                            continue;
                        }
                        if (existingDocs.Contains(key))
                        {
                            preview.DuplicateInDbCount++;
                            preview.Errors.Add("Fila " + lineNo + ": documento ya registrado en SQLite (" + norm.SupplierId + " " + norm.DocType + " " + norm.Folio + ").");
                            continue;
                        }
                        preview.Rows.Add(new PurchaseImportRow { LineNumber = lineNo, Input = input, Normalized = norm });
                        preview.NewCount++;
                    }
                    catch (Exception ex)
                    {
                        preview.Errors.Add("Fila " + lineNo + ": " + ex.Message);
                    }
                }
                if (preview.NewCount > 0)
                    preview.Warnings.Add("Todas las compras importadas ingresan en estado REGISTRADO; nunca se acreditan automaticamente sin revision documental.");
            }
            catch (Exception ex)
            {
                preview.Errors.Add("Archivo no valido: " + ex.Message);
            }
            return preview;
        }

        public int Commit(PurchaseImportPreview preview)
        {
            if (preview == null || !preview.Valid) throw new InvalidOperationException("La vista previa contiene errores o no tiene filas validas");
            if (FileHash(preview.SourcePath) != preview.Hash) throw new InvalidOperationException("El archivo cambio despues de la vista previa; vuelva a previsualizar");
            using (var db = new Db(dbPath, false, false))
            {
                db.Durable();
                db.Exec("BEGIN IMMEDIATE");
                try
                {
                    DondeMonin.Alfa07.Admin.Access.Demand(db, dbPath, "ADMIN");
                    int inserted = 0;
                    foreach (var row in preview.Rows)
                    {
                        PurchaseService.InsertInside(db, dbPath, row.Input);
                        inserted++;
                    }
                    DondeMonin.Alfa07.Admin.Access.Audit(db, dbPath, "PURCHASE_IMPORT", preview.SourceName + ":" + inserted + ":" + preview.Hash.Substring(0, 12));
                    db.Exec("COMMIT");
                    return inserted;
                }
                catch { try { db.Exec("ROLLBACK"); } catch { } throw; }
            }
        }
    }
}
