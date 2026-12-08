using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Forms;
using DondeMonin.Alfa01.Infrastructure;
using DondeMonin.Alfa04.Reports;
using DondeMonin.Alfa085.Purchases;
using DondeMonin.Alfa086.Sales;
using DondeMonin.Alfa092.Reports;

namespace DondeMonin.Alfa03.UI
{
    public sealed class ReportsForm : Form
    {
        readonly SalesReports service;
        readonly IErrorLog log;
        readonly string folder;
        readonly bool vat;
        readonly SimpleVatView simple;
        DondeMonin.Alfa083.Reports.VatSummary simpleResult;
        readonly Button previous = new Button();
        readonly DateTimePicker from = new DateTimePicker(), to = new DateTimePicker();
        readonly Button query = new Button(), export = new Button(), exportHtml = new Button(), day = new Button(), month = new Button();
        IList<DondeMonin.Alfa05.Cash.CashSummary> loadedShifts;
        readonly Label summary = new Label(), status = new Label();
        readonly DataGridView operations = new DataGridView(), products = new DataGridView(), lines = new DataGridView();
        readonly TextBox assumptions = new TextBox();
        readonly TabControl tabs = new TabControl { Dock = DockStyle.Fill };
        DondeMonin.Alfa05.Cash.CashService cashService;
        readonly DataGridView cuts = new DataGridView();
        readonly DataGridView voidedGrid = new DataGridView();
        readonly List<ReportSale> loadedSales = new List<ReportSale>();
        readonly SaleVoidService voidService;
        DataGridView purchasesGrid;
        readonly List<PurchaseDocument> loadedPurchases = new List<PurchaseDocument>();
        PurchaseService purchasesService;
        PurchaseImporter purchasesImporter;
        VatControlService vatControl;

        public void AttachCash(DondeMonin.Alfa05.Cash.CashService service)
        {
            if (cashService != null) return; cashService = service;
            var page = new TabPage("Cortes · fecha cierre");
            var content = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2 };
            content.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            content.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));
            content.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            content.Controls.Add(new Label { Text = "Cierres en el período (Chile). Hasta 1000 turnos recientes; CSV exporta ventas, no cortes. Historial completo disponible en la base.", Dock = DockStyle.Fill });
            Grid(cuts, "ReportCuts", new[] { "Turno", "Local", "Cierre Chile", "Vendido CLP", "Operaciones", "Esperado CLP", "Contado CLP", "Diferencia CLP" });
            ClassicTheme.Grid(cuts); content.Controls.Add(cuts); page.Controls.Add(content); tabs.TabPages.Add(page);
        }

        ReportResult result;
        bool working;
        public Action ReturnToSales { get; set; }
        readonly Label[] amounts = new Label[7];
        static readonly CultureInfo Chile = CultureInfo.GetCultureInfo("es-CL");
        public bool IsWorking { get { return working; } }

        public ReportsForm(SalesReports service, string folder, IErrorLog log, bool vat)
        {
            this.service = service; this.folder = folder; this.log = log; this.vat = vat;
            string dbPath = Path.Combine(folder, "alfa01.sqlite");
            voidService = new SaleVoidService(dbPath);
            if (vat)
            {
                purchasesService = new PurchaseService(dbPath);
                purchasesImporter = new PurchaseImporter(dbPath);
                vatControl = new VatControlService(dbPath);
            }
            Text = "DONDE MONIN · ALFA 0.9.2 · " + (vat ? "IVA ESTIMADO" : "REPORTES") + " · LABORATORIO";
            ClientSize = new Size(1050, 650); MinimumSize = new Size(760, 560); StartPosition = FormStartPosition.CenterParent;
            Font = new Font("Segoe UI", 10); BackColor = Color.FromArgb(244, 247, 246); ForeColor = Color.FromArgb(24, 51, 56);
            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(6), ColumnCount = 1, RowCount = 5 }; Controls.Add(layout);
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, vat ? 180 : 112));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
            layout.Controls.Add(ClassicTheme.Section(vat ? "IVA · ESTIMACIÓN ADMINISTRATIVA" : "REPORTES"));
            var filters = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = true, AutoScroll = false, Margin = Padding.Empty };
            from.Name = "ReportFrom"; to.Name = "ReportTo";
            foreach (var picker in new[] { from, to }) { picker.Format = DateTimePickerFormat.Custom; picker.CustomFormat = "dd-MM-yyyy"; picker.Width = 110; picker.MinDate = new DateTime(2000, 1, 1); picker.MaxDate = new DateTime(2099, 12, 31); picker.Value = SalesReports.Today; }
            filters.Controls.Add(new Label { Text = "Desde", AutoSize = true, Padding = new Padding(0, 5, 0, 0) }); filters.Controls.Add(from);
            filters.Controls.Add(new Label { Text = "Hasta", AutoSize = true, Padding = new Padding(0, 5, 0, 0) }); filters.Controls.Add(to);
            day.Name = "ReportDay"; day.Text = "Hoy"; day.Click += async delegate { from.Value = to.Value = SalesReports.Today; await LoadReport(); };
            month.Name = "ReportMonth"; month.Text = "Mes actual"; month.Width = 100; month.Click += async delegate { var today = SalesReports.Today; from.Value = new DateTime(today.Year, today.Month, 1); to.Value = from.Value.AddMonths(1).AddDays(-1); await LoadReport(); };
            query.Name = "ReportQuery"; query.Text = "Consultar rango"; query.Width = 140; query.Click += async delegate { await LoadReport(); };
            export.Name = "ReportExport"; export.Text = "Exportar CSV"; export.Width = 115; export.Enabled = false; export.Click += async delegate { await Export(); };
            exportHtml.Name = "ReportExportHtml"; exportHtml.Text = "Exportar HTML"; exportHtml.Width = 120; exportHtml.Enabled = false; exportHtml.Click += async delegate { await ExportHtml(); };
            previous.Name = "ReportPreviousMonth"; previous.Text = "Mes anterior"; previous.Width = 105; previous.Click += async delegate { var d = SalesReports.Today.AddMonths(-1); from.Value = new DateTime(d.Year, d.Month, 1); to.Value = from.Value.AddMonths(1).AddDays(-1); await LoadReport(); };
            foreach (var button in new[] { day, month, previous, query, export, exportHtml }) { button.Height = 30; filters.Controls.Add(button); }
            layout.Controls.Add(filters);

            var overview = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, Margin = Padding.Empty };
            overview.RowStyles.Add(new RowStyle(SizeType.Percent, 100)); overview.RowStyles.Add(new RowStyle(SizeType.Absolute, vat ? 34 : 26));
            var cards = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = vat ? 4 : 2, RowCount = vat ? 2 : 1, Margin = Padding.Empty };
            for (int i = 0; i < (vat ? 4 : 2); i++) cards.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, vat ? 25 : 50));
            if (vat) { cards.RowStyles.Add(new RowStyle(SizeType.Percent, 50)); cards.RowStyles.Add(new RowStyle(SizeType.Percent, 50)); }
            string[] names = vat ? new[] { "Total bruto del período", "Ventas afectas", "Ventas exentas", "Sin clasificación", "Base neta imponible estimada", "IVA contenido estimado", "Reserva administrativa estimada" } : new[] { "Total vendido", "Operaciones confirmadas" };
            for (int i = 0; i < names.Length; i++)
            {
                var card = new TableLayoutPanel { Dock = DockStyle.Fill, BackColor = Color.White, ColumnCount = 1, RowCount = 2, Margin = new Padding(3), Padding = new Padding(6, 1, 6, 1), CellBorderStyle = TableLayoutPanelCellBorderStyle.Single };
                card.RowStyles.Add(new RowStyle(SizeType.Absolute, 30)); card.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
                card.Controls.Add(new Label { Text = names[i], Dock = DockStyle.Fill, Font = new Font("Segoe UI", 9), AutoEllipsis = false });
                amounts[i] = new Label { Name = "Metric" + i, Text = "—", Dock = DockStyle.Fill, Font = new Font("Segoe UI", 16, FontStyle.Bold), ForeColor = Color.FromArgb(12, 101, 99) };
                card.Controls.Add(amounts[i]); cards.Controls.Add(card, i % (vat ? 4 : 2), i / (vat ? 4 : 2));
            }
            if (vat) cards.Controls.Add(new Label { Text = "Impuesto definitivo\r\nNO DETERMINADO", Dock = DockStyle.Fill, Padding = new Padding(8), BackColor = Color.FromArgb(255, 238, 211), Font = new Font("Segoe UI", 11, FontStyle.Bold) }, 3, 1);
            summary.Name = "ReportSummary"; summary.Dock = DockStyle.Fill; summary.TextAlign = ContentAlignment.MiddleLeft;
            overview.Controls.Add(cards); overview.Controls.Add(summary); layout.Controls.Add(overview);

            Grid(operations, "ReportOperations", new[] { "Fecha y hora Chile", "Operación", "Monto CLP", "Líneas" });
            Grid(products, "ReportProducts", new[] { "Código", "Descripción histórica", "Precio histórico", "Cantidad", "Total CLP" });
            Grid(lines, "ReportLines", new[] { "UUID", "Código", "Descripción histórica", "Precio", "Cantidad", "Importe", "Tratamiento", "Tasa %" });
            Grid(voidedGrid, "ReportVoidedGrid", new[] { "Fecha venta Chile", "UUID venta", "Monto CLP", "Motivo anulación", "Stock devuelto", "Compensación caja", "Autorizó" });
            if (vat) { simple = new SimpleVatView(); var first = new TabPage("Resumen sencillo"); first.Controls.Add(simple); tabs.TabPages.Add(first); }
            var opsPage = new TabPage("Operaciones");
            var opsLayout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2 };
            opsLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            opsLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
            opsLayout.Controls.Add(operations, 0, 0);
            var voidBar = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false };
            var voidReason = new TextBox { Name = "VoidSaleReason", Width = 320, MaxLength = 200 };
            var voidSaleBtn = new Button { Name = "VoidSaleButton", Text = "Anular venta seleccionada (ADMIN)", AutoSize = true, Height = 30 };
            voidBar.Controls.Add(new Label { Text = "Motivo anulación:", AutoSize = true, Padding = new Padding(0, 6, 0, 0) });
            voidBar.Controls.Add(voidReason);
            voidBar.Controls.Add(voidSaleBtn);
            opsLayout.Controls.Add(voidBar, 0, 1);
            opsPage.Controls.Add(opsLayout);
            tabs.TabPages.Add(opsPage);
            voidSaleBtn.Click += async delegate {
                if (working) return;
                int idx = operations.CurrentRow == null ? -1 : operations.CurrentRow.Index;
                if (idx < 0 || idx >= loadedSales.Count) { status.Text = "Seleccione una venta vigente en la tabla de Operaciones."; return; }
                var chosen = loadedSales[idx];
                string why = voidReason.Text;
                Busy(true);
                try
                {
                    var rec = await Task.Run(delegate { return voidService.VoidSale(Guid.NewGuid(), chosen.Id, why); });
                    voidReason.Clear();
                    status.Text = "Venta anulada con trazabilidad (sin borrar historial). Stock devuelto: " + (rec.RestoredStock ? "Sí" : "No") + " · Caja: " + rec.CashCompensation;
                }
                catch (Exception e) { log.Record("venta_anular", e); status.Text = "Anulación rechazada: " + e.Message; }
                finally { Busy(false); }
                await LoadReport();
            };
            foreach (var pair in new[] { new object[] { "Por producto / precio", products }, new object[] { "Detalle histórico", lines }, new object[] { "Ventas anuladas", voidedGrid } })
            { var page = new TabPage((string)pair[0]); page.Controls.Add((Control)pair[1]); tabs.TabPages.Add(page); }
            layout.Controls.Add(tabs);

            assumptions.Name = "ReportAssumptions"; assumptions.Multiline = true; assumptions.ReadOnly = true; assumptions.ScrollBars = ScrollBars.Vertical; assumptions.Dock = DockStyle.Fill;
            var calculation = new TabPage(vat ? "Ver detalle del cálculo" : "Detalles del período");
            if (vat)
            {
                layout.Controls.Remove(overview); layout.Controls.Add(new Panel(), 0, 2); layout.RowStyles[2].Height = 0;
                var detail = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2 };
                detail.RowStyles.Add(new RowStyle(SizeType.Absolute, 180)); detail.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
                detail.Controls.Add(overview); detail.Controls.Add(assumptions); calculation.Controls.Add(detail);
                tabs.SelectedIndex = 0;
                var today = SalesReports.Today; from.Value = new DateTime(today.Year, today.Month, 1); to.Value = from.Value.AddMonths(1).AddDays(-1);
                AddTaxSettings();
                AddPurchasesTab();
            }
            else calculation.Controls.Add(assumptions);
            tabs.TabPages.Add(calculation);

            status.Name = "ReportStatus"; status.Dock = DockStyle.Fill; status.ForeColor = Color.FromArgb(140, 63, 13); layout.Controls.Add(status);
            Shown += async delegate { if (vat) tabs.SelectedIndex = 0; await LoadReport(); };
            Resize += delegate { layout.RowStyles[1].Height = ClientSize.Width < 950 ? 80 : 42; };
            ClassicTheme.Apply(this);
            FormClosing += delegate (object sender, FormClosingEventArgs e) { if (working) { e.Cancel = true; status.Text = "Espere la consulta/exportación; Ventas permanece disponible."; } };
        }

        void AddTaxSettings()
        {
            var page = new TabPage("Antecedentes y clasificación futura");
            var panel = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true };
            page.Controls.Add(panel);
            panel.Controls.Add(new Label { Text = "Solo ventas NUEVAS. No cambia snapshots anteriores ni valida documentos ante el SII.", AutoSize = true });
            var code = new TextBox { Name = "TaxProductCode", Width = 220 };
            var treatment = new ComboBox { Name = "TaxTreatment", Width = 250, DropDownStyle = ComboBoxStyle.DropDownList };
            treatment.Items.AddRange(new object[] { "SIN_CLASIFICAR", "AFECTA", "EXENTA", "NO_AFECTA" }); treatment.SelectedIndex = 0;
            var note = new TextBox { Name = "TaxEvidence", Width = 450, MaxLength = 160 };
            panel.Controls.Add(new Label { Text = "Código de producto", AutoSize = true }); panel.Controls.Add(code); panel.Controls.Add(treatment);
            panel.Controls.Add(new Label { Text = "Motivo / antecedentes declarados", AutoSize = true }); panel.Controls.Add(note);
            var save = new Button { Name = "SaveTaxClassification", Text = "Guardar para ventas nuevas", AutoSize = true }; panel.Controls.Add(save);
            save.Click += async delegate { if (working) return; string c = code.Text, t = (string)treatment.SelectedItem, n = note.Text; Busy(true); try { await Task.Run(delegate { DondeMonin.Alfa083.Reports.TaxAdministration.ClassifyFuture(Path.Combine(folder, "alfa01.sqlite"), c, t, n); }); status.Text = "Clasificación futura guardada; históricos conservados."; } catch (Exception e) { log.Record("tax_clasificacion", e); status.Text = "No se guardó: revise permisos, código y antecedentes."; } finally { Busy(false); } await LoadReport(); };
            panel.Controls.Add(new Label { Text = "Régimen declarado (no habilita impuesto a pagar real)", AutoSize = true });
            var regime = new ComboBox { Name = "TaxRegime", Width = 300, DropDownStyle = ComboBoxStyle.DropDownList };
            regime.Items.AddRange(new object[] { "SIN_CONFIGURAR", "GENERAL_DECLARADO", "ESPECIAL_POR_REVISAR" }); regime.SelectedIndex = 0; panel.Controls.Add(regime);
            var explanation = new TextBox { Name = "TaxRegimeNote", Width = 450, MaxLength = 240 }; panel.Controls.Add(explanation);
            var record = new Button { Name = "SaveTaxRegime", Text = "Documentar régimen", AutoSize = true }; panel.Controls.Add(record);
            record.Click += async delegate { if (working) return; string r = (string)regime.SelectedItem, n = explanation.Text; Busy(true); try { await Task.Run(delegate { DondeMonin.Alfa083.Reports.TaxAdministration.SaveRegime(Path.Combine(folder, "alfa01.sqlite"), r, n); }); } catch (Exception e) { log.Record("tax_regimen", e); } finally { Busy(false); } await LoadReport(); };
            tabs.TabPages.Add(page);
        }

        void AddPurchasesTab()
        {
            var page = new TabPage("Compras y respaldo (admin)");
            var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4, Padding = new Padding(4) };
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 26));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 118));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 78));
            root.Controls.Add(new Label { Text = "Registro local de compras ficticias (permiso ADMIN). Toda compra entra como REGISTRADO; validar requiere respaldo externo y motivo. No es aprobación del SII.", Dock = DockStyle.Fill });

            var entry = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = true, AutoScroll = true };
            var localBox = new TextBox { Name = "PurchaseLocal", Text = "NEGOCIO_GENERAL", Width = 125 };
            var supId = new TextBox { Name = "PurchaseSupplierId", Width = 100 };
            var supName = new TextBox { Name = "PurchaseSupplierName", Width = 150 };
            var docType = new ComboBox { Name = "PurchaseDocType", Width = 135, DropDownStyle = ComboBoxStyle.DropDownList };
            docType.Items.AddRange(PurchaseRules.DocumentTypes); docType.SelectedIndex = 0;
            var folio = new TextBox { Name = "PurchaseFolio", Width = 95 };
            var issueDate = new TextBox { Name = "PurchaseDate", Text = SalesReports.Today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), Width = 90 };
            var period = new TextBox { Name = "PurchasePeriod", Text = SalesReports.Today.ToString("yyyy-MM", CultureInfo.InvariantCulture), Width = 70 };
            var net = new NumericUpDown { Name = "PurchaseNet", Maximum = 1000000000000m, Width = 95 };
            var vatBox = new NumericUpDown { Name = "PurchaseVat", Maximum = 1000000000000m, Width = 85 };
            var totalBox = new NumericUpDown { Name = "PurchaseTotal", Maximum = 1000000000000m, Width = 95 };
            var evRef = new TextBox { Name = "PurchaseEvidence", Width = 150 };
            var addBtn = new Button { Name = "RegisterPurchase", Text = "Registrar compra", AutoSize = true };
            var importBtn = new Button { Name = "ImportPurchases", Text = "Importar CSV/XLSX", AutoSize = true };

            Action<string, Control> addField = delegate (string lbl, Control c) {
                entry.Controls.Add(new Label { Text = lbl, AutoSize = true, Padding = new Padding(4, 6, 0, 0) });
                entry.Controls.Add(c);
            };
            addField("Local", localBox); addField("ID Prov.", supId); addField("Proveedor", supName);
            addField("Tipo", docType); addField("Folio", folio); addField("Fecha", issueDate); addField("Período", period);
            addField("Neto", net); addField("IVA", vatBox); addField("Total", totalBox); addField("Ref. respaldo", evRef);
            entry.Controls.Add(addBtn); entry.Controls.Add(importBtn);
            root.Controls.Add(entry);

            purchasesGrid = new DataGridView();
            Grid(purchasesGrid, "PurchasesGrid", new[] { "Fecha", "Período", "Local", "Proveedor", "Tipo", "Folio", "Neto", "IVA", "Total", "Estado", "Ref. respaldo" });
            root.Controls.Add(purchasesGrid);

            var reviewBar = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = true, AutoScroll = true };
            var reviewStatus = new ComboBox { Name = "ReviewStatus", Width = 185, DropDownStyle = ComboBoxStyle.DropDownList };
            reviewStatus.Items.AddRange(new object[] { "PENDIENTE", "POTENCIAL", "RECHAZADO", "VALIDADO_CON_RESPALDO" }); reviewStatus.SelectedIndex = 0;
            var reviewEv = new TextBox { Name = "ReviewEvidence", Width = 175 };
            var reviewNote = new TextBox { Name = "ReviewNote", Width = 220 };
            var applyRev = new Button { Name = "ApplyPurchaseReview", Text = "Aplicar revisión", AutoSize = true };
            var voidBtn = new Button { Name = "VoidPurchase", Text = "Anular compra", AutoSize = true };
            reviewBar.Controls.Add(new Label { Text = "Estado:", AutoSize = true, Padding = new Padding(0, 6, 0, 0) }); reviewBar.Controls.Add(reviewStatus);
            reviewBar.Controls.Add(new Label { Text = "Respaldo:", AutoSize = true, Padding = new Padding(4, 6, 0, 0) }); reviewBar.Controls.Add(reviewEv);
            reviewBar.Controls.Add(new Label { Text = "Motivo / fundamento:", AutoSize = true, Padding = new Padding(4, 6, 0, 0) }); reviewBar.Controls.Add(reviewNote);
            reviewBar.Controls.Add(applyRev); reviewBar.Controls.Add(voidBtn);
            root.Controls.Add(reviewBar);

            addBtn.Click += async delegate {
                if (working) return;
                var input = new PurchaseInput
                {
                    LocalCode = localBox.Text, SupplierId = supId.Text, SupplierName = supName.Text,
                    DocType = (string)docType.SelectedItem, Folio = folio.Text, IssueDate = issueDate.Text,
                    TaxPeriod = period.Text, Net = (long)net.Value, Vat = (long)vatBox.Value, Total = (long)totalBox.Value,
                    EvidenceRef = evRef.Text
                };
                Busy(true);
                try
                {
                    await Task.Run(delegate { purchasesService.Register(input); });
                    folio.Clear(); net.Value = vatBox.Value = totalBox.Value = 0;
                    status.Text = "Compra registrada en estado REGISTRADO (requiere revisión documental para crédito de laboratorio).";
                }
                catch (Exception e) { log.Record("compra_registrar", e); status.Text = "No se registró la compra: " + e.Message; }
                finally { Busy(false); }
                await LoadReport();
            };

            applyRev.Click += async delegate {
                if (working) return;
                int idx = purchasesGrid.CurrentRow == null ? -1 : purchasesGrid.CurrentRow.Index;
                if (idx < 0 || idx >= loadedPurchases.Count) { status.Text = "Seleccione una compra en la tabla."; return; }
                var selected = loadedPurchases[idx];
                string st = (string)reviewStatus.SelectedItem, ev = reviewEv.Text, nt = reviewNote.Text;
                Busy(true);
                try
                {
                    await Task.Run(delegate { purchasesService.Review(selected.Id, st, ev, nt, selected.Revision); });
                    reviewNote.Clear();
                    status.Text = "Revisión aplicada (" + st + ") con auditoría local.";
                }
                catch (Exception e) { log.Record("compra_revisar", e); status.Text = "Revisión rechazada: " + e.Message; }
                finally { Busy(false); }
                await LoadReport();
            };

            voidBtn.Click += async delegate {
                if (working) return;
                int idx = purchasesGrid.CurrentRow == null ? -1 : purchasesGrid.CurrentRow.Index;
                if (idx < 0 || idx >= loadedPurchases.Count) { status.Text = "Seleccione una compra en la tabla."; return; }
                var selected = loadedPurchases[idx];
                string reason = reviewNote.Text;
                Busy(true);
                try
                {
                    await Task.Run(delegate { purchasesService.Void(selected.Id, reason, selected.Revision); });
                    reviewNote.Clear();
                    status.Text = "Compra anulada con trazabilidad (registro histórico conservado).";
                }
                catch (Exception e) { log.Record("compra_anular", e); status.Text = "Anulación rechazada: " + e.Message; }
                finally { Busy(false); }
                await LoadReport();
            };

            importBtn.Click += async delegate {
                if (working) return;
                using (var dlg = new OpenFileDialog { Filter = "Compras (*.csv;*.xlsx)|*.csv;*.xlsx", InitialDirectory = folder })
                {
                    if (dlg.ShowDialog(this) != DialogResult.OK) return;
                    string file = dlg.FileName;
                    Busy(true);
                    try
                    {
                        var preview = await Task.Run(delegate { return purchasesImporter.Preview(file); });
                        if (!preview.Valid)
                        {
                            status.Text = "Importación rechazada (" + preview.Errors.Count + " errores): " + (preview.Errors.Count > 0 ? preview.Errors[0] : "sin filas");
                            return;
                        }
                        if (MessageBox.Show(this, "Se importarán " + preview.NewCount + " compras en estado REGISTRADO (sin crédito acreditado). ¿Confirmar?", "Importar compras · Laboratorio", MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) != DialogResult.Yes)
                        { status.Text = "Importación cancelada."; return; }
                        int saved = await Task.Run(delegate { return purchasesImporter.Commit(preview); });
                        status.Text = "Importadas " + saved + " compras en estado REGISTRADO.";
                    }
                    catch (Exception e) { log.Record("compra_importar", e); status.Text = "Importación no confirmada: " + e.Message; }
                    finally { Busy(false); }
                    await LoadReport();
                }
            };

            page.Controls.Add(root);
            tabs.TabPages.Add(page);
        }

        static void Grid(DataGridView grid, string name, string[] columns)
        {
            grid.Name = name; grid.Dock = DockStyle.Fill; grid.ReadOnly = true; grid.AllowUserToAddRows = grid.AllowUserToDeleteRows = false;
            grid.RowHeadersVisible = false; grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill; grid.BackgroundColor = Color.White;
            grid.BorderStyle = BorderStyle.None; grid.AllowUserToResizeRows = false; grid.RowTemplate.Height = 30; grid.ColumnHeadersHeight = 34;
            grid.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(239, 246, 244); grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect; grid.MultiSelect = false;
            foreach (string column in columns) grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = column, MinimumWidth = 75, SortMode = DataGridViewColumnSortMode.NotSortable });
            for (int i = 0; i < columns.Length; i++)
            {
                string title = columns[i]; var col = grid.Columns[i];
                if (title.Contains("Precio") || title.Contains("Monto") || title.Contains("Total") || title == "Importe" || title == "Neto" || title == "IVA") { col.DefaultCellStyle.Format = "N0"; col.DefaultCellStyle.FormatProvider = Chile; col.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight; }
                if (title.Contains("histórica")) col.FillWeight = 200;
                if (title.Contains("Fecha")) { col.MinimumWidth = 100; col.FillWeight = 130; }
                if (title == "Líneas") { col.MinimumWidth = 55; col.FillWeight = 55; }
            }
        }

        void Busy(bool value) { working = value; query.Enabled = day.Enabled = month.Enabled = previous.Enabled = from.Enabled = to.Enabled = !value; export.Enabled = exportHtml.Enabled = !value && result != null; }

        public async Task LoadReport()
        {
            if (working) return;
            DateTime start = from.Value.Date, end = to.Value.Date;
            Busy(true); simpleResult = null; if (simple != null) simple.ClearResult(); result = null; loadedShifts = null; export.Enabled = exportHtml.Enabled = false;
            operations.Rows.Clear(); loadedSales.Clear(); products.Rows.Clear(); lines.Rows.Clear(); voidedGrid.Rows.Clear();
            if (purchasesGrid != null) { purchasesGrid.Rows.Clear(); loadedPurchases.Clear(); }
            summary.Text = "Consultando..."; foreach (var amount in amounts) if (amount != null) amount.Text = "—";
            status.Text = "Consulta en segundo plano; puede atender en Ventas.";
            try
            {
                var snapshot = await Task.Run(delegate { return service.Query(start, end); });
                if (IsDisposed || Disposing) return;
                result = snapshot;
                if (simple != null)
                {
                    var v = await Task.Run(delegate {
                        PurchasePeriodSummary pSum = purchasesService == null ? null : purchasesService.Query(start, end);
                        var built = DondeMonin.Alfa083.Reports.SimpleVat.Build(snapshot, pSum);
                        using (var db = new DondeMonin.Alfa01.Persistence.Db(Path.Combine(folder, "alfa01.sqlite"), true, false))
                        using (var r = db.Query("SELECT regime,note FROM tax_context WHERE id=1"))
                            if (r.Row()) { built.Regime = r.Text(0); built.RegimeNote = r.Text(1); }
                        return built;
                    });
                    MonthlyVatControl ctrl = vatControl == null ? null : await Task.Run(delegate {
                        return vatControl.QueryMonth(start.Year, start.Month);
                    });
                    if (IsDisposed || Disposing) return;
                    simpleResult = v; simple.Render(v); simple.RenderControl(ctrl);
                    if (purchasesGrid != null && v.Purchases != null)
                    {
                        foreach (var p in v.Purchases.Documents)
                        {
                            loadedPurchases.Add(p);
                            if (purchasesGrid.Rows.Count < 500)
                                purchasesGrid.Rows.Add(p.IssueDate, p.TaxPeriod, p.LocalCode, p.SupplierName + " (" + p.SupplierId + ")", p.DocType, p.Folio, p.Net, p.Vat, p.Total, p.ReviewStatus, p.EvidenceRef);
                        }
                    }
                }
                cuts.Rows.Clear();
                if (cashService != null) { var closed = await Task.Run(delegate { return cashService.History(); }); loadedShifts = closed; foreach (var cut in closed) if (cut.Closed) { var local = TimeZoneInfo.ConvertTimeFromUtc(DateTime.Parse(cut.ClosedUtc, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind), SalesReports.BusinessZone); if (local.Date >= start && local.Date <= end) cuts.Rows.Add(cut.Id.Substring(0, 8), cut.Truck, local.ToString("dd-MM-yyyy HH:mm:ss"), cut.Gross, cut.Sales, cut.Expected, cut.Counted, cut.Difference); } }
                foreach (var sale in result.Sales)
                {
                    if (operations.Rows.Count < 500) { loadedSales.Add(sale); operations.Rows.Add(sale.Local.ToString("dd-MM-yyyy HH:mm:ss"), sale.Id.ToString("N").Substring(0, 8), sale.Total, sale.Lines.Count); }
                    foreach (var line in sale.Lines) if (lines.Rows.Count < 500) lines.Rows.Add(sale.Id, line.Code, line.Description, line.Price, line.Quantity, line.Total, line.Treatment, line.Rate / 100m);
                }
                foreach (var vItem in result.VoidedSales)
                    if (voidedGrid.Rows.Count < 500)
                        voidedGrid.Rows.Add(vItem.SaleLocal.ToString("dd-MM-yyyy HH:mm:ss"), vItem.SaleId.ToString("D"), vItem.Total, vItem.Reason, vItem.RestoredStock ? "Sí" : "No", vItem.CashCompensation, vItem.Actor);
                foreach (var product in result.Products) if (products.Rows.Count < 500) products.Rows.Add(product.Code, product.Description, product.Price, product.Quantity, product.Total);
                long[] values = vat ? new[] { result.Gross, result.Taxable, result.Exempt, result.Unknown, result.Net, result.Tax, result.Reserve } : new[] { result.Gross, (long)result.Sales.Count };
                for (int i = 0; i < values.Length; i++) amounts[i].Text = (!vat && i == 1 ? "" : "$ ") + values[i].ToString("N0", Chile);
                summary.Text = vat ? "Estimación administrativa · No es impuesto a pagar ni documento tributario." : "Período: " + start.ToString("dd-MM-yyyy") + " al " + end.ToString("dd-MM-yyyy") + " · Vuelva a consultar después de vender.";
                assumptions.Text = "Zona: " + result.Zone + "; días inclusivos; fecha UTC de creación de la solicitud confirmada, no hora de commit. Una pendiente creada antes de medianoche pertenece a ese día al confirmarse. Generado UTC: " + result.GeneratedUtc.ToString("o") + ". Vista no se actualiza automáticamente: vuelva a consultar tras vender." +
                    "\r\nTasa configurada para NUEVAS ventas clasificadas afectas: " + (result.ConfiguredRate / 100m).ToString(CultureInfo.InvariantCulture) + "%; históricos usan su snapshot. Redondeo al peso AwayFromZero por venta y grupo de tasa, sumado al período. Neto = bruto afecto - IVA estimado." +
                    "\r\nReserva = " + (result.ReserveBasisPoints / 100m).ToString(CultureInfo.InvariantCulture) + "% del IVA estimado identificado, redondeada al peso por período. Escenario administrativo, NO impuesto a pagar. Sin clasificar NO equivale a exento: estimación incompleta si hay importes desconocidos." +
                    "\r\nSolo TEST-A afecto y TEST-B exento del perfil Ficticio NUEVO tienen clasificación demostrativa; TEST-C, creaciones e importados permanecen desconocidos. Validar con Don Marco y antecedentes tributarios tasas, afectación, redondeo, reserva, zona y obligaciones." +
                    "\r\nVentas con líneas afectas: " + result.TaxableSales + "; con exentas: " + result.ExemptSales + "; con desconocidas: " + result.UnknownSales + " (una venta mixta puede pertenecer a varias categorías). Tablas muestran hasta 500 filas cada una; resumen y CSV incluyen TODO el resultado validado (máximo 100000 líneas)." +
                    "\r\nSeparación del período: afectas " + result.Taxable.ToString("N0", Chile) + "; exentas " + result.Exempt.ToString("N0", Chile) + "; no afectas " + result.NonTaxable.ToString("N0", Chile) + "; sin clasificar " + result.Unknown.ToString("N0", Chile) + " CLP. IVA conocido no es IVA a pagar." +
                    (simpleResult != null ? "\r\n" + simpleResult.PurchasesNote : "");
                status.Text = (result.Sales.Count == 0 ? "Sin ventas confirmadas en el período seleccionado. Pruebe otro rango." : "Consulta completa · " + result.Sales.Count + " operaciones · Tablas: hasta 500 filas; CSV: resultado completo.") + "\r\n" + (result.Unknown > 0 ? "ADVERTENCIA: hay ventas sin clasificación; la estimación tributaria está incompleta." : "Laboratorio · Sin validez tributaria. Validar antecedentes tributarios con Don Marco.");
            }
            catch (Exception error)
            {
                if (IsDisposed || Disposing) return;
                result = null; simpleResult = null; if (simple != null) simple.ClearResult(); cuts.Rows.Clear(); operations.Rows.Clear(); loadedSales.Clear(); products.Rows.Clear(); lines.Rows.Clear(); voidedGrid.Rows.Clear();
                if (purchasesGrid != null) { purchasesGrid.Rows.Clear(); loadedPurchases.Clear(); }
                summary.Text = "Sin resultado válido; no se muestra un parcial.";
                log.Record("reportes_consulta", error);
                status.Text = "Error de consulta. No pudimos obtener las ventas. Reintente; si persiste, conserve el perfil y solicite revisión del registro local.";
            }
            finally { if (!IsDisposed && !Disposing) Busy(false); }
        }

        async Task Export()
        {
            if (working || result == null) return;
            using (var dialog = new SaveFileDialog { Filter = "CSV (*.csv)|*.csv", InitialDirectory = folder, FileName = "ventas-" + DateTime.UtcNow.ToString("yyyyMMddHHmmss") + "-" + Guid.NewGuid().ToString("N") + ".csv", OverwritePrompt = true })
            {
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                string destination = dialog.FileName; var snapshot = result; Busy(true);
                try { await Task.Run(delegate { if (vat) DondeMonin.Alfa083.Reports.SimpleVat.Export(simpleResult, destination); else SalesReports.Export(snapshot, destination); }); if (!IsDisposed) status.Text = "CSV exportado localmente: " + Path.GetFileName(destination) + ". Códigos protegidos como texto; no es documento tributario."; }
                catch (Exception error) { log.Record("reportes_csv", error); if (!IsDisposed) status.Text = "CSV no confirmado (" + error.GetType().Name + "); no se sobrescriben archivos. Revise destino dentro del proyecto."; }
                finally { if (!IsDisposed && !Disposing) Busy(false); }
            }
        }

        async Task ExportHtml()
        {
            if (working || result == null) return;
            using (var dialog = new SaveFileDialog { Filter = "HTML imprimible (*.html)|*.html", InitialDirectory = folder, FileName = "resumen-" + DateTime.UtcNow.ToString("yyyyMMddHHmmss") + "-" + Guid.NewGuid().ToString("N") + ".html", OverwritePrompt = true })
            {
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                string destination = dialog.FileName; var snapshot = result; var vatSnap = simpleResult; var shiftsSnap = loadedShifts; Busy(true);
                try { await Task.Run(delegate { ShareableReport.ExportHtml(vatSnap, snapshot, shiftsSnap, destination); }); if (!IsDisposed) status.Text = "Resumen HTML exportado localmente: " + Path.GetFileName(destination) + ". Autocontenido e imprimible a PDF; no es documento tributario."; }
                catch (Exception error) { log.Record("reportes_html", error); if (!IsDisposed) status.Text = "HTML no confirmado (" + error.GetType().Name + "); no se sobrescriben archivos. Revise destino dentro del proyecto."; }
                finally { if (!IsDisposed && !Disposing) Busy(false); }
            }
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == Keys.Escape || keyData == Keys.F1) { if (ReturnToSales != null) ReturnToSales(); else Close(); return true; }
            if (keyData == Keys.F1) { if (Owner != null) Owner.Activate(); return true; }
            return base.ProcessCmdKey(ref msg, keyData);
        }
    }
}
