using System;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Forms;
using DondeMonin.Alfa01.Infrastructure;
using DondeMonin.Alfa04.Reports;

namespace DondeMonin.Alfa03.UI
{
    public sealed class ReportsForm : Form
    {
        readonly SalesReports service;
        readonly IErrorLog log;
        readonly string folder;
        readonly bool vat;
        readonly DateTimePicker from=new DateTimePicker(),to=new DateTimePicker();
        readonly Button query=new Button(),export=new Button(),day=new Button(),month=new Button();
        readonly Label summary=new Label(),status=new Label();
        readonly DataGridView operations=new DataGridView(),products=new DataGridView(),lines=new DataGridView();
        readonly TextBox assumptions=new TextBox();
        ReportResult result;
        bool working;
        public bool IsWorking {get{return working;}}
        public ReportsForm(SalesReports service,string folder,IErrorLog log,bool vat)
        {
            this.service=service;this.folder=folder;this.log=log;this.vat=vat;
            Text="DONDE MONIN · ALFA 0.4 · "+(vat?"IVA ESTIMADO":"REPORTES")+" · LABORATORIO";
            ClientSize=new Size(1050,650);MinimumSize=new Size(760,560);StartPosition=FormStartPosition.CenterParent;
            Font=new Font("Segoe UI",10);BackColor=Color.FromArgb(244,247,246);ForeColor=Color.FromArgb(24,51,56);
            var layout=new TableLayoutPanel{Dock=DockStyle.Fill,Padding=new Padding(10),ColumnCount=1,RowCount=6};Controls.Add(layout);
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute,38));layout.RowStyles.Add(new RowStyle(SizeType.Absolute,42));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute,vat?132:65));layout.RowStyles.Add(new RowStyle(SizeType.Percent,100));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute,vat?120:70));layout.RowStyles.Add(new RowStyle(SizeType.Absolute,42));
            var nav=new FlowLayoutPanel{Dock=DockStyle.Fill,WrapContents=false,AutoScroll=true};
            var sales=new Button{Text="Ventas (F1)",AutoSize=true};sales.Click+=delegate{if(Owner!=null){Owner.Activate();Owner.Focus();}};
            var close=new Button{Text="Volver / Esc",AutoSize=true};close.Click+=delegate{Close();};nav.Controls.Add(sales);nav.Controls.Add(close);
            nav.Controls.Add(new Label{Text="CONSULTA LOCAL · SOLO VENTAS CONFIRMADAS",AutoSize=true,Padding=new Padding(5)});layout.Controls.Add(nav);
            var filters=new FlowLayoutPanel{Dock=DockStyle.Fill,WrapContents=false,AutoScroll=true};
            from.Name="ReportFrom";to.Name="ReportTo";
            foreach(var picker in new[]{from,to}){picker.Format=DateTimePickerFormat.Custom;picker.CustomFormat="yyyy-MM-dd";picker.Width=115;picker.MinDate=new DateTime(2000,1,1);picker.MaxDate=new DateTime(2099,12,31);picker.Value=SalesReports.Today;}
            filters.Controls.Add(from);filters.Controls.Add(to);
            day.Name="ReportDay";day.Text="Hoy";day.Click+=async delegate{from.Value=to.Value=SalesReports.Today;await LoadReport();};
            month.Name="ReportMonth";month.Text="Mes";month.Click+=async delegate{var today=SalesReports.Today;from.Value=new DateTime(today.Year,today.Month,1);to.Value=from.Value.AddMonths(1).AddDays(-1);await LoadReport();};
            query.Name="ReportQuery";query.Text="Consultar";query.Width=95;query.Click+=async delegate{await LoadReport();};
            export.Name="ReportExport";export.Text="CSV";export.Enabled=false;export.Click+=async delegate{await Export();};
            foreach(var button in new[]{day,month,query,export})filters.Controls.Add(button);layout.Controls.Add(filters);
            summary.Name="ReportSummary";summary.Dock=DockStyle.Fill;summary.Font=new Font(Font,FontStyle.Bold);layout.Controls.Add(summary);
            var tabs=new TabControl{Dock=DockStyle.Fill};
            Grid(operations,"ReportOperations",new[]{"Fecha Chile (offset)","UUID","Total CLP","Líneas"});
            Grid(products,"ReportProducts",new[]{"Código","Descripción histórica","Precio histórico","Cantidad","Total CLP"});
            Grid(lines,"ReportLines",new[]{"UUID","Código","Descripción histórica","Precio","Cantidad","Importe","Tratamiento","Tasa %"});
            foreach(var pair in new[]{new object[]{"Operaciones",operations},new object[]{"Por producto / precio",products},new object[]{"Detalle histórico",lines}})
            {var page=new TabPage((string)pair[0]);page.Controls.Add((Control)pair[1]);tabs.TabPages.Add(page);}layout.Controls.Add(tabs);
            assumptions.Name="ReportAssumptions";assumptions.Multiline=true;assumptions.ReadOnly=true;assumptions.ScrollBars=ScrollBars.Vertical;assumptions.Dock=DockStyle.Fill;
            assumptions.Text="LABORATORIO. Fechas de Chile continental: Pacific SA Standard Time; rango de días inclusivo. Sin devoluciones, anulaciones ni medios de pago modelados. No se recalculan precios desde el catálogo.";
            layout.Controls.Add(assumptions);status.Name="ReportStatus";status.Dock=DockStyle.Fill;layout.Controls.Add(status);
            Shown+=async delegate{await LoadReport();};
            FormClosing+=delegate(object sender,FormClosingEventArgs e){if(working){e.Cancel=true;status.Text="Espere la consulta/exportación; Ventas permanece disponible.";}};
        }
        static void Grid(DataGridView grid,string name,string[] columns)
        {
            grid.Name=name;grid.Dock=DockStyle.Fill;grid.ReadOnly=true;grid.AllowUserToAddRows=grid.AllowUserToDeleteRows=false;
            grid.RowHeadersVisible=false;grid.AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill;grid.BackgroundColor=Color.White;
            foreach(string column in columns)grid.Columns.Add(new DataGridViewTextBoxColumn{HeaderText=column,MinimumWidth=85,SortMode=DataGridViewColumnSortMode.NotSortable});
        }
        void Busy(bool value){working=value;query.Enabled=day.Enabled=month.Enabled=from.Enabled=to.Enabled=!value;export.Enabled=!value&&result!=null;}
        public async Task LoadReport()
        {
            if(working)return;
            DateTime start=from.Value.Date,end=to.Value.Date;
            Busy(true);result=null;export.Enabled=false;operations.Rows.Clear();products.Rows.Clear();lines.Rows.Clear();summary.Text="Consultando...";status.Text="Consulta en segundo plano; puede atender en Ventas.";
            try
            {
                var snapshot=await Task.Run(delegate{return service.Query(start,end);});
                if(IsDisposed||Disposing)return;
                result=snapshot;
                foreach(var sale in result.Sales)
                {
                    if(operations.Rows.Count<500)operations.Rows.Add(sale.Local.ToString("yyyy-MM-dd HH:mm:ss zzz"),sale.Id,sale.Total,sale.Lines.Count);
                    foreach(var line in sale.Lines)if(lines.Rows.Count<500)lines.Rows.Add(sale.Id,line.Code,line.Description,line.Price,line.Quantity,line.Total,line.Treatment,line.Rate/100m);
                }
                foreach(var product in result.Products)if(products.Rows.Count<500)products.Rows.Add(product.Code,product.Description,product.Price,product.Quantity,product.Total);
                summary.Text="Período "+start.ToString("yyyy-MM-dd")+" a "+end.ToString("yyyy-MM-dd")+" · Ventas confirmadas: "+result.Sales.Count+" · Bruto CLP: "+result.Gross.ToString("N0");
                if(vat)summary.Text+="\r\nAfectas: $"+result.Taxable.ToString("N0")+" · Base neta imponible estimada: $"+result.Net.ToString("N0")+" · IVA contenido estimado: $"+result.Tax.ToString("N0")+
                    "\r\nExentas: $"+result.Exempt.ToString("N0")+" · SIN CLASIFICAR: $"+result.Unknown.ToString("N0")+" · Reserva administrativa estimada: $"+result.Reserve.ToString("N0")+
                    "\r\nAcumulado del período mostrado. Impuesto definitivo pagadero: NO DETERMINADO.";
                assumptions.Text="Zona: "+result.Zone+"; días inclusivos; fecha UTC de creación de la solicitud confirmada, no hora de commit. Una pendiente creada antes de medianoche pertenece a ese día al confirmarse. Generado UTC: "+result.GeneratedUtc.ToString("o")+". Vista no se actualiza automáticamente: vuelva a consultar tras vender."+
                    "\r\nTasa configurada para NUEVAS ventas clasificadas afectas: "+(result.ConfiguredRate/100m).ToString(CultureInfo.InvariantCulture)+"%; históricos usan su snapshot. Redondeo al peso AwayFromZero por venta y grupo de tasa, sumado al período. Neto = bruto afecto - IVA estimado."+
                    "\r\nReserva = "+(result.ReserveBasisPoints/100m).ToString(CultureInfo.InvariantCulture)+"% del IVA estimado identificado, redondeada al peso por período. Escenario administrativo, NO impuesto a pagar. Sin compras/crédito fiscal/ajustes. Sin clasificar NO equivale a exento: estimación incompleta si hay importes desconocidos."+
                    "\r\nSolo TEST-A afecto y TEST-B exento del perfil Ficticio NUEVO tienen clasificación demostrativa; TEST-C, creaciones e importados permanecen desconocidos. Validar con Don Marco/contador tasas, afectación, redondeo, reserva, zona y obligaciones."+
                    "\r\nVentas con líneas afectas: "+result.TaxableSales+"; con exentas: "+result.ExemptSales+"; con desconocidas: "+result.UnknownSales+" (una venta mixta puede pertenecer a varias categorías). Totales por producto separan precio y descripción históricos. Tablas muestran hasta 500 filas cada una; resumen y CSV incluyen TODO el resultado validado (máximo 100000 líneas; reduzca rango si se supera).";
                status.Text="Consulta completa · Solo lectura · "+(result.Unknown>0?"ADVERTENCIA: tratamiento tributario pendiente.":"Datos de laboratorio; sin validez tributaria.");
            }
            catch(Exception error)
            {
                if(IsDisposed||Disposing)return;
                result=null;operations.Rows.Clear();products.Rows.Clear();lines.Rows.Clear();summary.Text="Sin resultado válido; no se muestra un parcial.";
                log.Record("reportes_consulta",error);status.Text="Error de consulta ("+error.GetType().Name+"). Ventas sigue disponible. Conserve logs y reintente.";
            }
            finally{if(!IsDisposed&&!Disposing)Busy(false);}
        }
        async Task Export()
        {
            if(working||result==null)return;
            using(var dialog=new SaveFileDialog{Filter="CSV (*.csv)|*.csv",InitialDirectory=folder,FileName="ventas-"+DateTime.UtcNow.ToString("yyyyMMddHHmmss")+"-"+Guid.NewGuid().ToString("N")+".csv",OverwritePrompt=true})
            {
                if(dialog.ShowDialog(this)!=DialogResult.OK)return;
                string destination=dialog.FileName;var snapshot=result;Busy(true);
                try{await Task.Run(delegate{SalesReports.Export(snapshot,destination);});if(!IsDisposed)status.Text="CSV exportado localmente: "+Path.GetFileName(destination)+". Códigos protegidos como texto; no es documento tributario.";}
                catch(Exception error){log.Record("reportes_csv",error);if(!IsDisposed)status.Text="CSV no confirmado ("+error.GetType().Name+"); no se sobrescriben archivos. Revise destino dentro del proyecto.";}
                finally{if(!IsDisposed&&!Disposing)Busy(false);}
            }
        }
        protected override bool ProcessCmdKey(ref Message msg,Keys keyData)
        {
            if(keyData==Keys.Escape){Close();return true;}
            if(keyData==Keys.F1){if(Owner!=null)Owner.Activate();return true;}
            return base.ProcessCmdKey(ref msg,keyData);
        }
    }
}
