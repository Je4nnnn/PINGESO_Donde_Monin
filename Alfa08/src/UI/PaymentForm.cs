using System;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using DondeMonin.Alfa05.Cash;

namespace DondeMonin.Alfa03.UI
{
    public sealed class PaymentForm:Form
    {
        readonly NumericUpDown cash=new NumericUpDown(),card=new NumericUpDown(),transfer=new NumericUpDown(),received=new NumericUpDown();
        readonly Label status=new Label();readonly Button accept=new Button();readonly long total;readonly string shift;
        public CashPlan Plan {get;private set;}
        public PaymentForm(long total,string shift)
        {
            this.total=total;this.shift=shift;Text="Confirmar pagos SIMULADOS · Laboratorio";ClientSize=new Size(550,360);MinimumSize=new Size(550,360);StartPosition=FormStartPosition.CenterParent;
            var layout=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=2,RowCount=8,Padding=new Padding(12)};
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,55));layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,45));Controls.Add(layout);
            for(int i=0;i<7;i++)layout.RowStyles.Add(new RowStyle(SizeType.Absolute,i==0?40:34));layout.RowStyles.Add(new RowStyle(SizeType.Percent,100));
            var heading=ClassicTheme.Section("TOTAL: $ "+total.ToString("N0",CultureInfo.GetCultureInfo("es-CL"))+" CLP");layout.Controls.Add(heading);layout.SetColumnSpan(heading,2);
            string[] captions={"Efectivo aplicado","Tarjeta simulada","Transferencia simulada","Efectivo recibido"};var values=new[]{cash,card,transfer,received};
            for(int i=0;i<4;i++){values[i].Name=new[]{"PaymentCash","PaymentCard","PaymentTransfer","PaymentReceived"}[i];values[i].Maximum=1000000000000m;values[i].ThousandsSeparator=true;values[i].Dock=DockStyle.Fill;values[i].ValueChanged+=delegate{Render();};layout.Controls.Add(new Label{Text=captions[i],Dock=DockStyle.Fill},0,i+1);layout.Controls.Add(values[i],1,i+1);}
            cash.Value=received.Value=total;status.Name="PaymentStatus";status.Dock=DockStyle.Fill;layout.Controls.Add(status,0,5);layout.SetColumnSpan(status,2);
            accept.Name="ConfirmPayments";accept.Text="Confirmar pago SIMULADO";accept.Dock=DockStyle.Fill;accept.Click+=delegate{try{Plan=new CashPlan(shift,(long)cash.Value,(long)card.Value,(long)transfer.Value,(long)received.Value);Plan.Validate(total);DialogResult=DialogResult.OK;Close();}catch(ArgumentException){Render();}};
            var cancel=new Button{Name="CancelPayments",Text="Cancelar · Esc",Dock=DockStyle.Fill,DialogResult=DialogResult.Cancel};layout.Controls.Add(cancel,0,6);layout.Controls.Add(accept,1,6);CancelButton=cancel;
            var notice=new Label{Text="Sin conexión bancaria. Cambio solo sobre efectivo. No se guardará la venta hasta confirmar.",Dock=DockStyle.Fill};layout.Controls.Add(notice,0,7);layout.SetColumnSpan(notice,2);ClassicTheme.Apply(this);Render();
        }
        void Render()
        {
            try{var plan=new CashPlan(shift,(long)cash.Value,(long)card.Value,(long)transfer.Value,(long)received.Value);plan.Validate(total);status.Text="Cambio: $ "+plan.Change.ToString("N0",CultureInfo.GetCultureInfo("es-CL"));accept.Enabled=true;}
            catch(ArgumentException){status.Text="Los pagos deben sumar el total; recibido debe cubrir efectivo aplicado.";accept.Enabled=false;}
        }
    }
}
