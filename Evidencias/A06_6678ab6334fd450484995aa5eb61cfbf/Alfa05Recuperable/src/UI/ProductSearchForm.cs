using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using DondeMonin.Alfa01.Domain;

namespace DondeMonin.Alfa03.UI
{
    public sealed class ProductSearchForm : Form
    {
        readonly IList<Product> catalog;
        readonly TextBox filter = new TextBox();
        readonly ListBox results = new ListBox();
        public Product SelectedProduct { get; private set; }
        public ProductSearchForm(IList<Product> catalog)
        {
            this.catalog = catalog;
            Text = "Buscar producto · Laboratorio"; ClientSize = new Size(640, 360);
            MinimumSize = new Size(540, 320); StartPosition = FormStartPosition.CenterParent;
            Font = new Font("Segoe UI", 10); MinimizeBox = MaximizeBox = false;
            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(12), RowCount = 4, ColumnCount = 1 };
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 28)); layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100)); layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
            layout.Controls.Add(new Label { Text = "Código o descripción · Enter agrega · Esc vuelve", Dock = DockStyle.Fill });
            filter.Name = "SearchText"; filter.AccessibleName = "Buscar por codigo o descripcion"; filter.Dock = DockStyle.Fill;
            filter.MaxLength = 120; filter.TextChanged += delegate { Filter(); }; layout.Controls.Add(filter);
            results.Name = "SearchResults"; results.AccessibleName = "Resultados de productos del catalogo";
            results.Dock = DockStyle.Fill; results.HorizontalScrollbar = true; results.DoubleClick += delegate { Choose(); }; layout.Controls.Add(results);
            var buttons = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft };
            var cancel = new Button { Text = "Volver (Esc)", AutoSize = true, DialogResult = DialogResult.Cancel };
            var choose = new Button { Name = "ChooseProduct", Text = "Agregar (Enter)", AutoSize = true };
            choose.Click += delegate { Choose(); }; buttons.Controls.Add(cancel); buttons.Controls.Add(choose); layout.Controls.Add(buttons);
            Controls.Add(layout); AcceptButton = choose; CancelButton = cancel;
            filter.KeyDown += delegate(object sender, KeyEventArgs e) {
                if(e.KeyCode == Keys.Down && results.Items.Count > 0) { results.Focus(); e.SuppressKeyPress = true; }
            };
            Shown += delegate { filter.Focus(); }; Filter();
        }
        void Filter()
        {
            results.Items.Clear(); string query = filter.Text.Trim();
            foreach(Product p in catalog)
                if(p.Code.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0 || p.Name.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0)
                    results.Items.Add(p);
            if(results.Items.Count > 0) results.SelectedIndex = 0;
        }
        void Choose()
        {
            SelectedProduct = results.SelectedItem as Product;
            if(SelectedProduct == null) return;
            DialogResult = DialogResult.OK; Close();
        }
        protected override void OnShown(EventArgs e){ClassicTheme.Apply(this);base.OnShown(e);}
    }
}
