using System;
using System.Drawing;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Forms;
using DondeMonin.Alfa083.Reports;

namespace DondeMonin.Alfa03.UI {
    public sealed class SimpleVatView : UserControl {
        readonly Label[] values = new Label[6];
        readonly Label warning = new Label(), hypothesis = new Label(), purchasesNote = new Label(), scope = new Label();
        public SimpleVatView() {
            Name = "SimpleVatSummary"; Dock = DockStyle.Fill; AutoScroll = true;
            var layout = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true, ColumnCount = 1, Padding = new Padding(6) };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            Controls.Add(layout);
            layout.Controls.Add(new Label { Text = "Tu IVA, explicado de forma sencilla · Solo laboratorio", AutoSize = true, ForeColor = Color.Navy });
            var cards = new TableLayoutPanel { Dock = DockStyle.Top, Height = 285, ColumnCount = 2, RowCount = 3 };
            cards.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            cards.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            for (int i = 0; i < 3; i++) cards.RowStyles.Add(new RowStyle(SizeType.Percent, 100F / 3));
            string[] titles = { "Cuánto vendí este mes", "IVA generado estimado", "IVA de compras (respaldo lab / SII)", "IVA aproximado a pagar", "Reserva sugerida para IVA", "Ventas pendientes de clasificar" };
            for (int i = 0; i < 6; i++) {
                var card = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, BackColor = Color.White, Margin = new Padding(3), Padding = new Padding(5) };
                card.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
                card.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
                card.Controls.Add(new Label { Name = "SimpleVatTitle" + i, Text = titles[i], Dock = DockStyle.Fill, Font = new Font("Segoe UI", 10) });
                values[i] = new Label { Name = "SimpleVatValue" + i, Text = "—", Dock = DockStyle.Fill, Font = new Font("Segoe UI", 13, FontStyle.Bold), ForeColor = Color.Navy };
                card.Controls.Add(values[i]);
                cards.Controls.Add(card, i % 2, i / 2);
            }
            layout.Controls.Add(cards);
            foreach (var label in new[] { warning, hypothesis, purchasesNote, scope }) {
                label.AutoSize = true; label.MaximumSize = new Size(900, 0); label.Padding = new Padding(5);
                layout.Controls.Add(label);
            }
            warning.Name = "SimpleVatWarning";
            hypothesis.Name = "SimpleVatHypothesis";
            purchasesNote.Name = "SimpleVatPurchasesNote";
            scope.Name = "SimpleVatScope";
            hypothesis.BackColor = Color.FromArgb(255, 241, 201);
            purchasesNote.BackColor = Color.FromArgb(234, 243, 250);
        }
        public void ClearResult() {
            foreach (var v in values) v.Text = "—";
            warning.Text = "Consultando registros confirmados…";
            hypothesis.Text = "";
            purchasesNote.Text = "";
            scope.Text = "";
        }
        public void Render(VatSummary s) {
            values[0].Text = Money(s.Source.Gross);
            values[1].Text = s.KnownText;
            values[2].Text = s.CreditCardText;
            values[3].Text = "NO DETERMINADO";
            values[4].Text = (s.Incomplete || s.PurchasesPending) ? "Estimación incompleta" : Money(s.Source.Reserve) + " · orientativa";
            values[5].Text = Money(s.Source.Unknown);
            warning.Text = s.Warning + "\r\nEste es el IVA estimado que contienen tus ventas clasificadas. De este importe podrían descontarse créditos fiscales válidos de tus compras.";
            hypothesis.Text = "Solo hipótesis: si TODAS las ventas sin clasificar estuvieran afectas al 19%, contendrían " + Money(s.HypotheticalUnknown) + " de IVA. No se suma al IVA conocido ni determina cuánto pagar.";
            purchasesNote.Text = s.PurchasesNote;
            scope.Text = "SQLite local · Confirmadas del " + s.Source.Start.ToString("dd-MM-yyyy") + " al " + s.Source.End.ToString("dd-MM-yyyy") + " · Generado UTC " + s.Source.GeneratedUtc.ToString("o") + "\r\nRégimen: " + s.Regime + ". Declaración de antecedentes, sin habilitación tributaria real.";
            FindTitle().Text = s.Source.Start == new DateTime(DondeMonin.Alfa04.Reports.SalesReports.Today.Year, DondeMonin.Alfa04.Reports.SalesReports.Today.Month, 1) && s.Source.End == s.Source.Start.AddMonths(1).AddDays(-1) ? "Cuánto vendí este mes" : "Cuánto vendí en el período";
        }
        Label FindTitle() { return (Label)Controls.Find("SimpleVatTitle0", true)[0]; }
        static string Money(long n) { return "$ " + n.ToString("N0", System.Globalization.CultureInfo.GetCultureInfo("es-CL")); }
    }
}
