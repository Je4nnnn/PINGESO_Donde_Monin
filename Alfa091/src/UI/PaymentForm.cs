using System;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using DondeMonin.Alfa05.Cash;

namespace DondeMonin.Alfa03.UI
{
    public sealed class PaymentForm : Form
    {
        readonly NumericUpDown cash = new NumericUpDown(), card = new NumericUpDown(), credit = new NumericUpDown(), transfer = new NumericUpDown(), received = new NumericUpDown();
        readonly CheckBox printReceipt = new CheckBox();
        readonly Label status = new Label();
        readonly Button accept = new Button();
        readonly long total;
        readonly string shift;
        public CashPlan Plan { get; private set; }
        public bool PrintRequested { get { return printReceipt.Checked; } }

        public PaymentForm(long total, string shift) : this(total, shift, false) { }

        public PaymentForm(long total, string shift, bool defaultPrint)
        {
            this.total = total; this.shift = shift;
            Text = "Confirmar pagos · DONDE MONIN";
            ClientSize = new Size(650, 490); MinimumSize = new Size(620, 460); StartPosition = FormStartPosition.CenterParent;
            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 11, Padding = new Padding(12) };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 68));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 54));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 46));
            Controls.Add(layout);

            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 40)); // 0: heading
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 38)); // 1: quick buttons
            for (int i = 0; i < 5; i++) layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42)); // 2..6: payment rows with figures
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 34)); // 7: print checkbox
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 32)); // 8: status
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 38)); // 9: cancel/accept
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100)); // 10: notice

            var heading = ClassicTheme.Section("TOTAL A PAGAR: $ " + total.ToString("N0", CultureInfo.GetCultureInfo("es-CL")) + " CLP");
            layout.Controls.Add(heading, 0, 0); layout.SetColumnSpan(heading, 3);

            // Atajos rapidos 1-clic con iconos
            var quick = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false, Margin = new Padding(0, 2, 0, 2) };
            AddQuick(quick, "QuickCash", "Todo Efectivo", delegate { SetExact(total, 0, 0, 0); });
            AddQuick(quick, "QuickDebit", "Todo Débito", delegate { SetExact(0, total, 0, 0); });
            AddQuick(quick, "QuickCredit", "Todo Crédito", delegate { SetExact(0, 0, total, 0); });
            AddQuick(quick, "QuickTransfer", "Todo Transferencia", delegate { SetExact(0, 0, 0, total); });
            layout.Controls.Add(quick, 0, 1); layout.SetColumnSpan(quick, 3);

            string[] captions = { "Efectivo aplicado", "Tarjeta débito (simulada)", "Tarjeta crédito (simulada)", "Transferencia simulada", "Efectivo recibido" };
            string[] iconKinds = { "CASH", "DEBIT", "CREDIT", "TRANSFER", "CHANGE" };
            string[] iconNames = { "IconPaymentCash", "IconPaymentDebit", "IconPaymentCredit", "IconPaymentTransfer", "IconPaymentReceived" };
            var values = new[] { cash, card, credit, transfer, received };
            string[] names = { "PaymentCash", "PaymentCard", "PaymentCredit", "PaymentTransfer", "PaymentReceived" };

            for (int i = 0; i < 5; i++)
            {
                var pic = new PictureBox
                {
                    Name = iconNames[i],
                    Image = IconArt.PaymentBadge(iconKinds[i]),
                    SizeMode = PictureBoxSizeMode.CenterImage,
                    Dock = DockStyle.Fill,
                    Margin = new Padding(2)
                };
                layout.Controls.Add(pic, 0, i + 2);
                layout.Controls.Add(new Label { Text = captions[i], Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, Font = ClassicTheme.Bold }, 1, i + 2);
                values[i].Name = names[i];
                values[i].Maximum = 1000000000000m;
                values[i].ThousandsSeparator = true;
                values[i].Dock = DockStyle.Fill;
                values[i].Margin = new Padding(3, 8, 3, 4);
                values[i].ValueChanged += delegate { Render(); };
                layout.Controls.Add(values[i], 2, i + 2);
            }

            cash.Value = received.Value = total;

            var printPic = new PictureBox { Name = "IconPaymentPrint", Image = IconArt.PaymentBadge("PRINTER"), SizeMode = PictureBoxSizeMode.CenterImage, Dock = DockStyle.Fill };
            printReceipt.Name = "PaymentPrintReceipt";
            printReceipt.Text = "Imprimir comprobante térmico al confirmar (Xprinter XP-80U / configurada)";
            printReceipt.Checked = defaultPrint;
            printReceipt.Dock = DockStyle.Fill;
            layout.Controls.Add(printPic, 0, 7);
            layout.Controls.Add(printReceipt, 1, 7); layout.SetColumnSpan(printReceipt, 2);

            status.Name = "PaymentStatus"; status.Dock = DockStyle.Fill; status.TextAlign = ContentAlignment.MiddleLeft;
            layout.Controls.Add(status, 0, 8); layout.SetColumnSpan(status, 3);

            accept.Name = "ConfirmPayments"; accept.Text = "Confirmar pago"; accept.Dock = DockStyle.Fill;
            accept.Click += delegate { try { Plan = BuildPlan(); Plan.Validate(total); DialogResult = DialogResult.OK; Close(); } catch (ArgumentException) { Render(); } };
            var cancel = new Button { Name = "CancelPayments", Text = "Cancelar · Esc", Dock = DockStyle.Fill, DialogResult = DialogResult.Cancel };
            layout.Controls.Add(cancel, 0, 9); layout.SetColumnSpan(cancel, 2);
            layout.Controls.Add(accept, 2, 9);
            CancelButton = cancel;

            var notice = new Label { Text = "Sin conexión bancaria. Cambio solo sobre efectivo. Débito y crédito se suman al total de tarjetas. Si la impresora falla, la venta igual queda guardada y puede reimprimir.", Dock = DockStyle.Fill };
            layout.Controls.Add(notice, 0, 10); layout.SetColumnSpan(notice, 3);

            ClassicTheme.Apply(this);
            accept.Font = ClassicTheme.Bold;
            accept.BackColor = Color.FromArgb(212, 239, 223);
            Render();
        }

        void AddQuick(FlowLayoutPanel panel, string name, string text, EventHandler click)
        {
            var b = new Button { Name = name, Text = text, AutoSize = true, Height = 30, Margin = new Padding(0, 2, 6, 2) };
            b.Click += click;
            panel.Controls.Add(b);
        }

        void SetExact(long c, long d, long cr, long tr)
        {
            cash.Value = c;
            card.Value = d;
            credit.Value = cr;
            transfer.Value = tr;
            received.Value = c;
            Render();
        }

        CashPlan BuildPlan()
        {
            long d = (long)card.Value, cr = (long)credit.Value;
            return new CashPlan(shift, (long)cash.Value, d, cr, (long)transfer.Value, (long)received.Value);
        }

        void Render()
        {
            try
            {
                var plan = BuildPlan(); plan.Validate(total);
                status.Text = "Cambio: $ " + plan.Change.ToString("N0", CultureInfo.GetCultureInfo("es-CL")) + " · Tarjetas: $ " + plan.Card.ToString("N0", CultureInfo.GetCultureInfo("es-CL"));
                accept.Enabled = true;
            }
            catch (ArgumentException)
            {
                status.Text = "Los pagos deben sumar el total; recibido debe cubrir efectivo aplicado.";
                accept.Enabled = false;
            }
        }
    }
}
