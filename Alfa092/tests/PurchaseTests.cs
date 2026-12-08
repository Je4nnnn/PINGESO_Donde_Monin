using System;
using System.IO;
using System.IO.Compression;
using System.Text;
using DondeMonin.Alfa01.Domain;
using DondeMonin.Alfa01.Persistence;
using DondeMonin.Alfa04.Reports;
using DondeMonin.Alfa07.Admin;
using DondeMonin.Alfa083.Reports;
using DondeMonin.Alfa085.Purchases;

class PurchaseTests
{
    static int count;
    static void Check(bool ok, string name) { if (!ok) throw new Exception("FAIL " + name); count++; Console.WriteLine("PASS " + name); }
    static void Reject(Action action, string name)
    {
        bool rejected = false;
        try { action(); }
        catch (ArgumentException) { rejected = true; }
        catch (InvalidOperationException) { rejected = true; }
        catch (UnauthorizedAccessException) { rejected = true; }
        catch (StorageException) { rejected = true; }
        catch (IOException) { rejected = true; }
        Check(rejected, name);
    }

    static void CreateSampleXlsx(string path, string[][] rows)
    {
        using (var fs = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None))
        using (var zip = new ZipArchive(fs, ZipArchiveMode.Create))
        {
            Action<string, string> add = delegate (string name, string content) {
                var e = zip.CreateEntry(name);
                using (var w = new StreamWriter(e.Open(), new UTF8Encoding(false))) w.Write(content);
            };
            add("[Content_Types].xml", "<?xml version=\"1.0\" encoding=\"UTF-8\"?><Types xmlns=\"http://schemas.openxmlformats.org/package/2006/content-types\"><Default Extension=\"rels\" ContentType=\"application/vnd.openxmlformats-package.relationships+xml\"/><Default Extension=\"xml\" ContentType=\"application/xml\"/><Override PartName=\"/xl/workbook.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml\"/><Override PartName=\"/xl/worksheets/sheet1.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml\"/></Types>");
            add("_rels/.rels", "<?xml version=\"1.0\" encoding=\"UTF-8\"?><Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\"><Relationship Id=\"rId1\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument\" Target=\"xl/workbook.xml\"/></Relationships>");
            add("xl/workbook.xml", "<?xml version=\"1.0\" encoding=\"UTF-8\"?><workbook xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\" xmlns:r=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships\"><sheets><sheet name=\"Compras\" sheetId=\"1\" r:id=\"rId1\"/></sheets></workbook>");
            add("xl/_rels/workbook.xml.rels", "<?xml version=\"1.0\" encoding=\"UTF-8\"?><Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\"><Relationship Id=\"rId1\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet\" Target=\"worksheets/sheet1.xml\"/></Relationships>");
            var sb = new StringBuilder();
            sb.Append("<?xml version=\"1.0\" encoding=\"UTF-8\"?><worksheet xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\"><sheetData>");
            for (int r = 0; r < rows.Length; r++)
            {
                sb.Append("<row r=\"").Append(r + 1).Append("\">");
                for (int c = 0; c < rows[r].Length; c++)
                {
                    char col = (char)('A' + c);
                    string val = rows[r][c].Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;");
                    sb.Append("<c r=\"").Append(col).Append(r + 1).Append("\" t=\"inlineStr\"><is><t>").Append(val).Append("</t></is></c>");
                }
                sb.Append("</row>");
            }
            sb.Append("</sheetData></worksheet>");
            add("xl/worksheets/sheet1.xml", sb.ToString());
        }
    }

    static int Main(string[] args)
    {
        try
        {
            string folder = DondeMonin.Alfa01.Infrastructure.ProjectPaths.Inside(args[0]);
            Directory.CreateDirectory(folder);
            string path = Path.Combine(folder, "alfa01.sqlite");
            var store = new SaleStore(path, true);
            var svc = new PurchaseService(path);
            var importer = new PurchaseImporter(path);
            var reports = new SalesReports(path);
            string today = SalesReports.Today.ToString("yyyy-MM-dd");
            string period = SalesReports.Today.ToString("yyyy-MM");

            // 1. Registro basico e idempotencia por UUID
            var input1 = new PurchaseInput
            {
                LocalCode = "CarroNorte", SupplierId = "prov-001", SupplierName = "Distribuidora Insumos Ficticia",
                DocType = "FACTURA_AFECTA", Folio = "f-1001", IssueDate = today, TaxPeriod = period,
                Net = 10000, Vat = 1900, Total = 11900, EvidenceRef = "", Note = "Compra ficticia vasos"
            };
            var doc1 = svc.Register(input1);
            Check(doc1.ReviewStatus == "REGISTRADO" && doc1.RecognizedLabCredit == 0 && doc1.SupplierId == "PROV-001" && doc1.Folio == "F-1001",
                "Compra nueva entra como REGISTRADO con credito 0 y normalizacion");
            var dupRetry = svc.Register(input1);
            Check(dupRetry.WasAlreadyStored && dupRetry.Id == doc1.Id, "Reintento con mismo UUID y contenido es idempotente");

            // Rechaza colision UUID con contenido alterado y duplicado por (emisor, tipo, folio)
            var badSameId = new PurchaseInput
            {
                Id = input1.Id, LocalCode = "CarroNorte", SupplierId = "PROV-001", SupplierName = "Otro",
                DocType = "FACTURA_AFECTA", Folio = "F-1001", IssueDate = today, TaxPeriod = period,
                Net = 10000, Vat = 1900, Total = 11900
            };
            Reject(delegate { svc.Register(badSameId); }, "Rechaza mismo UUID con distinto contenido");
            var dupFolio = new PurchaseInput
            {
                LocalCode = "CarroNorte", SupplierId = "PROV-001", SupplierName = "Distribuidora Insumos Ficticia",
                DocType = "FACTURA_AFECTA", Folio = "F-1001", IssueDate = today, TaxPeriod = period,
                Net = 20000, Vat = 3800, Total = 23800
            };
            Reject(delegate { svc.Register(dupFolio); }, "Rechaza folio duplicado para mismo emisor y tipo");

            // 2. Validaciones aritmeticas y documentales estrictas
            Reject(delegate { svc.Register(new PurchaseInput { SupplierId = "PROV-002", SupplierName = "X", DocType = "FACTURA_AFECTA", Folio = "1", IssueDate = today, Net = 1000, Vat = 190, Total = 1200 }); },
                "Rechaza Neto + IVA distinto de Total");
            Reject(delegate { svc.Register(new PurchaseInput { SupplierId = "PROV-002", SupplierName = "X", DocType = "FACTURA_EXENTA", Folio = "2", IssueDate = today, Net = 1000, Vat = 190, Total = 1190 }); },
                "Rechaza factura exenta con IVA mayor a cero");

            // 3. Boleta nunca puede acreditarse; factura exige respaldo y motivo para VALIDADO_CON_RESPALDO
            var boleta = svc.Register(new PurchaseInput { LocalCode = "COMPARTIDO", SupplierId = "PROV-002", SupplierName = "Feria Ficticia", DocType = "BOLETA", Folio = "B-55", IssueDate = today, TaxPeriod = period, Net = 5000, Vat = 950, Total = 5950 });
            Reject(delegate { svc.Review(boleta.Id, "VALIDADO_CON_RESPALDO", "CARPETA-01", "Intento invalido", boleta.Revision); },
                "Boleta no puede validarse como credito fiscal");
            var boletaRej = svc.Review(boleta.Id, "RECHAZADO", "", "Boleta no da derecho a credito", boleta.Revision);
            Check(boletaRej.ReviewStatus == "RECHAZADO" && boletaRej.RecognizedLabCredit == 0, "Boleta marcada RECHAZADO sin credito");

            Reject(delegate { svc.Review(doc1.Id, "VALIDADO_CON_RESPALDO", "", "Sin respaldo", doc1.Revision); },
                "Validacion exige referencia de respaldo documental");
            Reject(delegate { svc.Review(doc1.Id, "VALIDADO_CON_RESPALDO", "ARCHIVADOR-NOV-01", "", doc1.Revision); },
                "Validacion exige motivo o fundamento");
            var doc1Pot = svc.Review(doc1.Id, "POTENCIAL", "", "Factura recibida, pendiente cotejo", doc1.Revision);
            Check(doc1Pot.ReviewStatus == "POTENCIAL" && doc1Pot.RecognizedLabCredit == 0 && doc1Pot.Revision == 2,
                "Estado POTENCIAL no acredita credito automaticamente");
            Reject(delegate { svc.Review(doc1.Id, "VALIDADO_CON_RESPALDO", "ARCHIVADOR-NOV-01", "Revision obsoleta", 1); },
                "Control de concurrencia optimista rechaza revision obsoleta");
            var doc1Val = svc.Review(doc1.Id, "VALIDADO_CON_RESPALDO", "ARCHIVADOR-NOV-01", "Factura revisada fisicamente en lab", doc1Pot.Revision);
            Check(doc1Val.ReviewStatus == "VALIDADO_CON_RESPALDO" && doc1Val.RecognizedLabCredit == 1900 && doc1Val.Revision == 3,
                "Factura validada con respaldo reconoce credito de referencia lab");

            // 4. Nota de credito validada resta del credito respaldado
            var nc = svc.Register(new PurchaseInput { LocalCode = "CarroNorte", SupplierId = "PROV-001", SupplierName = "Distribuidora Insumos Ficticia", DocType = "NOTA_CREDITO", Folio = "NC-10", IssueDate = today, TaxPeriod = period, Net = 2000, Vat = 380, Total = 2380 });
            var ncVal = svc.Review(nc.Id, "VALIDADO_CON_RESPALDO", "ARCHIVADOR-NOV-02", "Descuento de factura F-1001", nc.Revision);
            Check(ncVal.RecognizedLabCredit == -380, "Nota de credito validada resta del credito referencial");

            // 5. Anulacion auditable permite re-registrar mismo folio y bloquea mutaciones posteriores
            var toVoid = svc.Register(new PurchaseInput { SupplierId = "PROV-003", SupplierName = "Proveedor Error", DocType = "FACTURA_AFECTA", Folio = "E-77", IssueDate = today, TaxPeriod = period, Net = 1000, Vat = 190, Total = 1190 });
            var voided = svc.Void(toVoid.Id, "Digitacion erronea de monto", toVoid.Revision);
            Check(voided.ReviewStatus == "ANULADO", "Anulacion logica registrada sin borrar fila");
            Reject(delegate { svc.Review(voided.Id, "VALIDADO_CON_RESPALDO", "REF", "Intentar revivir", voided.Revision); },
                "Compra anulada no admite cambios posteriores");
            var rereg = svc.Register(new PurchaseInput { SupplierId = "PROV-003", SupplierName = "Proveedor Corregido", DocType = "FACTURA_AFECTA", Folio = "E-77", IssueDate = today, TaxPeriod = period, Net = 3000, Vat = 570, Total = 3570 });
            Check(rereg.Id != toVoid.Id && rereg.ReviewStatus == "REGISTRADO", "Tras anular permite registrar folio corregido conservando historial");

            // 6. Triggers SQLite impiden DELETE y UPDATE de campos inmutables e historial
            using (var db = new Db(path, false, false))
            {
                Reject(delegate { db.Exec("DELETE FROM purchases WHERE id=?", doc1.Id); }, "Trigger impide borrar compras");
                Reject(delegate { db.Exec("UPDATE purchases SET vat=9999 WHERE id=?", doc1.Id); }, "Trigger impide alterar montos historicos de compra");
                Reject(delegate { db.Exec("DELETE FROM purchase_history"); }, "Trigger impide borrar historial de compras");
                Reject(delegate { db.Exec("UPDATE purchase_history SET note='alterado'"); }, "Trigger impide modificar historial de compras");
            }
            Check(svc.History(doc1.Id).Count == 3, "Historial inmutable conserva las 3 transiciones de doc1");

            // 7. Integracion SimpleVat + CSV (venta afecta 23800 => IVA 3800; credito respaldo lab 1900 - 380 = 1520; pendiente rereg 570)
            TaxAdministration.ClassifyFuture(path, "TEST-C", "AFECTA", "Prueba afecta lab");
            store.Commit(new SaleRequest(Guid.NewGuid(), DateTime.UtcNow, new[] { new SaleLine(new Product("TEST-C", "Ficticio", 23800), 1) }));
            var monthStart = new DateTime(SalesReports.Today.Year, SalesReports.Today.Month, 1);
            var monthEnd = monthStart.AddMonths(1).AddDays(-1);
            var pSummary = svc.Query(monthStart, monthEnd);
            Check(pSummary.TotalDocuments == 4 && pSummary.VoidedCount == 1 && pSummary.ValidatedCount == 2 && pSummary.PendingOrPotentialCount == 1 && pSummary.RejectedCount == 1 && pSummary.ValidatedCredit == 1520 && pSummary.PendingOrPotentialVat == 570,
                "Resumen de compras separa validadas, pendientes, rechazadas, anuladas y NC");
            var vatSum = SimpleVat.Build(reports.Query(monthStart, monthEnd), pSummary);
            Check(vatSum.CreditCardText.Contains("1.520") && vatSum.CreditCardText.Contains("parcial") && vatSum.Warning.Contains("NO DETERMINADO"),
                "SimpleVat marca credito respaldo parcial mientras existan compras pendientes y pago NO DETERMINADO");
            // Si rechazamos rereg (sin pendientes), aparece nota de referencia neta (3800 - 1520 = 2280) sin determinar SII
            svc.Review(rereg.Id, "RECHAZADO", "", "Sin factura valida", rereg.Revision);
            var vatClean = SimpleVat.Build(reports.Query(monthStart, monthEnd), svc.Query(monthStart, monthEnd));
            Check(vatClean.PurchasesNote.Contains("2.280") && vatClean.Warning.Contains("NO DETERMINADO"),
                "Con ventas clasificadas y sin compras pendientes muestra referencia neta lab manteniendo SII NO DETERMINADO");
            string csvOut = Path.Combine(folder, "vat_compras.csv");
            SimpleVat.Export(vatClean, csvOut);
            string csvText = File.ReadAllText(csvOut);
            Check(csvText.Contains("IVAComprasRespaldoLabCLP;1520") && csvText.Contains("CreditoComprasSII;NO DETERMINADO") && csvText.Contains("IVAAproximadoAPagar;NO DETERMINADO"),
                "CSV separa credito respaldo lab de CreditoComprasSII y IVAAproximadoAPagar NO DETERMINADO");

            // 8. Importacion controlada CSV y XLSX (todo entra REGISTRADO; errores son todo-o-nada)
            string csvIn = Path.Combine(folder, "compras_ok.csv");
            File.WriteAllText(csvIn,
                "Fecha;Periodo;Local;ProveedorID;Proveedor;TipoDocumento;Folio;Neto;IVA;Total;RespaldoRef\r\n" +
                today + ";" + period + ";CarroNorte;PROV-010;Frutas Ficticias;FACTURA_AFECTA;CSV-1;10000;1900;11900;CARPETA-CSV1\r\n" +
                today + ";" + period + ";CarroSur;PROV-011;Helados Ficticios;FACTURA_EXENTA;CSV-2;5000;0;5000;\r\n",
                new UTF8Encoding(true));
            var prevCsv = importer.Preview(csvIn);
            Check(prevCsv.Valid && prevCsv.NewCount == 2 && prevCsv.Warnings.Count > 0, "Vista previa CSV valida 2 filas con advertencia de estado REGISTRADO");
            int countCsv = importer.Commit(prevCsv);
            Check(countCsv == 2, "Importacion CSV guarda 2 compras atomicamente");
            var afterCsv = svc.Query(monthStart, monthEnd);
            Check(afterCsv.ValidatedCredit == 1520 && afterCsv.PendingOrPotentialCount == 2,
                "Importacion CSV nunca acredita credito automaticamente (ingresan como REGISTRADO)");

            // Re-importar mismo CSV detecta duplicados contra SQLite y rechaza
            var prevDup = importer.Preview(csvIn);
            Check(!prevDup.Valid && prevDup.DuplicateInDbCount == 2, "Re-importacion detecta duplicados contra SQLite");

            // Archivo modificado tras vista previa es rechazado por hash
            string csvTamper = Path.Combine(folder, "compras_tamper.csv");
            File.WriteAllText(csvTamper, "Fecha;ProveedorID;Proveedor;TipoDocumento;Folio;Neto;IVA;Total\r\n" + today + ";PROV-012;Pan Ficticio;FACTURA_AFECTA;T-1;1000;190;1190\r\n", Encoding.UTF8);
            var prevTamper = importer.Preview(csvTamper);
            File.AppendAllText(csvTamper, today + ";PROV-012;Pan Ficticio;FACTURA_AFECTA;T-2;1000;190;1190\r\n", Encoding.UTF8);
            Reject(delegate { importer.Commit(prevTamper); }, "Rechaza commit si el archivo cambio despues de la vista previa");

            // XLSX real con lector XML seguro (DtdProcessing.Prohibit)
            string xlsxIn = Path.Combine(folder, "compras_ok.xlsx");
            CreateSampleXlsx(xlsxIn, new[] {
                new[] { "Fecha", "Periodo", "Local", "ProveedorID", "Proveedor", "TipoDocumento", "Folio", "Neto", "IVA", "Total", "RespaldoRef" },
                new[] { today, period, "COMPARTIDO", "PROV-020", "Envases XLSX Ficticio", "FACTURA_AFECTA", "XLS-1", "20000", "3800", "23800", "CARPETA-XLS1" }
            });
            var prevXlsx = importer.Preview(xlsxIn);
            Check(prevXlsx.Valid && prevXlsx.NewCount == 1 && importer.Commit(prevXlsx) == 1, "Importacion controlada XLSX lee y persiste compra en estado REGISTRADO");

            // 9. Seguridad RBAC: OPERATOR bloqueado; ADMIN permitido
            var admin = new AdminService(path);
            admin.Bootstrap("adminlab", "ClaveAdminLab12345");
            admin.SaveUser("cajerolab", "ClaveCajeroLab1234", "OPERATOR", true);
            admin.Login("cajerolab", "ClaveCajeroLab1234");
            Reject(delegate { svc.Register(new PurchaseInput { SupplierId = "PROV-099", SupplierName = "Bloqueado", DocType = "FACTURA_AFECTA", Folio = "OP-1", IssueDate = today, Net = 1000, Vat = 190, Total = 1190 }); },
                "RBAC: OPERATOR no puede registrar compras");
            Reject(delegate { svc.Review(doc1.Id, "PENDIENTE", "", "Intento operador", doc1Val.Revision); },
                "RBAC: OPERATOR no puede revisar compras");
            admin.Login("adminlab", "ClaveAdminLab12345");
            var byAdmin = svc.Register(new PurchaseInput { SupplierId = "PROV-099", SupplierName = "Autorizado Admin", DocType = "FACTURA_AFECTA", Folio = "AD-1", IssueDate = today, Net = 1000, Vat = 190, Total = 1190 });
            Check(byAdmin.ReviewStatus == "REGISTRADO", "RBAC: ADMIN puede registrar compras con auditoria");

            // 10. Reinicio e integridad SQLite completa
            store = new SaleStore(path, false);
            store.CheckIntegrity();
            var reloaded = new PurchaseService(path).Query(monthStart, monthEnd);
            Check(reloaded.TotalDocuments == 8 && reloaded.ValidatedCredit == 1520 && reloaded.VoidedCount == 1,
                "Reinicio conserva todas las compras, estados, integridad y credito referencial");

            Console.WriteLine("PASS TOTAL " + count);
            return 0;
        }
        catch (Exception e) { Console.Error.WriteLine(e); return 1; }
    }
}
