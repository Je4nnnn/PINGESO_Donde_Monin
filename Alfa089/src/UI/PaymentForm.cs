using System;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using DondeMonin.Alfa05.Cash;

namespace DondeMonin.Alfa03.UI
{
    public sealed class PaymentForm:Form
    {
        readonly NumericUpDown cash=new NumericUpDown(),card=new NumericUpDown(),credit=new NumericUpDown(),transfer=new NumericUpDown(),received=new NumericUpDown();
        readonly Label status=new Label();readonly Button accept=new Button();readonly long total;readonly string shift;
        public CashPlan Plan {get;private set;}
        public PaymentForm(long total,string shift)
        {
            this.total=total;this.shift=shift;Text="Confirmar pagos SIMULADOS · Laboratorio";ClientSize=new Size(560,400);MinimumSize=new Size(560,400);StartPosition=FormStartPosition.CenterParent;
            var layout=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=2,RowCount=9,Padding=new Padding(12)};
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,55));layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,45));Controls.Add(layout);
            for(int i=0;i<8;i++)layout.RowStyles.Add(new RowStyle(SizeType.Absolute,i==0?40:34));layout.RowStyles.Add(new RowStyle(SizeType.Percent,100));
            var heading=ClassicTheme.Section("TOTAL: $ "+total.ToString("N0",CultureInfo.GetCultureInfo("es-CL"))+" CLP");layout.Controls.Add(heading);layout.SetColumnSpan(heading,2);
            string[] captions={"Efectivo aplicado","Tarjeta débito (simulada)","Tarjeta crédito (simulada)","Transferencia simulada","Efectivo recibido"};
            var values=new[]{cash,card,credit,transfer,received};
            string[] names={"PaymentCash","PaymentCard","PaymentCredit","PaymentTransfer","PaymentReceived"};
            for(int i=0;i<5;i++){values[i].Name=names[i];values[i].Maximum=1000000000000m;values[i].ThousandsSeparator=true;values[i].Dock=DockStyle.Fill;values[i].ValueChanged+=delegate{Render();};layout.Controls.Add(new Label{Text=captions[i],Dock=DockStyle.Fill},0,i+1);layout.Controls.Add(values[i],1,i+1);}
            cash.Value=received.Value=total;status.Name="PaymentStatus";status.Dock=DockStyle.Fill;layout.Controls.Add(status,0,6);layout.SetColumnSpan(status,2);
            accept.Name="ConfirmPayments";accept.Text="Confirmar pago SIMULADO";accept.Dock=DockStyle.Fill;accept.Click+=delegate{try{Plan=BuildPlan();Plan.Validate(total);DialogResult=DialogResult.OK;Close();}catch(ArgumentException){Render();}};
            var cancel=new Button{Name="CancelPayments",Text="Cancelar · Esc",Dock=DockStyle.Fill,DialogResult=DialogResult.Cancel};layout.Controls.Add(cancel,0,7);layout.Controls.Add(accept,1,7);CancelButton=cancel;
            var notice=new Label{Text="Sin conexión bancaria. Cambio solo sobre efectivo. Débito y crédito se suman al total de tarjetas. No se guardará la venta hasta confirmar.",Dock=DockStyle.Fill};layout.Controls.Add(notice,0,8);layout.SetColumnSpan(notice,2);ClassicTheme.Apply(this);Render();
        }
        CashPlan BuildPlan()
        {
            long d=(long)card.Value,cr=(long)credit.Value;
            return new CashPlan(shift,(long)cash.Value,d,cr,(long)transfer.Value,(long)received.Value);
        }
        void Render()
        {
            try{var plan=BuildPlan();plan.Validate(total);status.Text="Cambio: $ "+plan.Change.ToString("N0",CultureInfo.GetCultureInfo("es-CL"))+" · Tarjetas: $ "+plan.Card.ToString("N0",CultureInfo.GetCultureInfo("es-CL"));accept.Enabled=true;}
            catch(ArgumentException){status.Text="Los pagos deben sumar el total; recibido debe cubrir efectivo aplicado.";accept.Enabled=false;}
        }
    }
}
