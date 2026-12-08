using System;
using System.Drawing;
using System.Globalization;
using System.Threading.Tasks;
using System.Windows.Forms;
using DondeMonin.Alfa01.Infrastructure;
using DondeMonin.Alfa05.Cash;

namespace DondeMonin.Alfa03.UI
{
    public sealed class CashForm:Form
    {
        readonly CashService service;readonly CashJournal journal;readonly IErrorLog log;readonly IUserPrompts prompts;
        readonly TextBox truck=new TextBox{Text="LAB-01",MaxLength=40},actor=new TextBox{Text="Operador ficticio",MaxLength=40},reason=new TextBox{MaxLength=160};
        readonly NumericUpDown opening=new NumericUpDown(),amount=new NumericUpDown(),counted=new NumericUpDown();
        readonly Button open=new Button(),entry=new Button(),exit=new Button(),close=new Button(),retry=new Button(),refresh=new Button(),archiveRejected=new Button();
        readonly Label status=new Label();readonly TextBox summary=new TextBox{ReadOnly=true,Multiline=true,ScrollBars=ScrollBars.Vertical,Dock=DockStyle.Fill};
        readonly DataGridView history=new DataGridView{Dock=DockStyle.Fill,ReadOnly=true,AllowUserToAddRows=false,AllowUserToDeleteRows=false,RowHeadersVisible=false,AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill};
        CashCommand pending;CashSummary current;bool working;
        bool rendering;
        bool loaded;
        bool canArchiveRejected;
        string boundLabel;
        public bool IsWorking {get{return working;}}
        public bool IsWriting {get;private set;}
        public Action ReturnToSales {get;set;}
        public CashForm(CashService service,string profile,IErrorLog log,IUserPrompts prompts)
        {
            this.service=service;this.journal=new CashJournal(profile);this.log=log;this.prompts=prompts;pending=journal.Load();
            Name="CashView";Text="CORTE · ALFA 0.8.8 · Laboratorio";ClientSize=new Size(1100,650);Font=ClassicTheme.Body;
            var layout=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=1,RowCount=6,Padding=new Padding(6)};layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));Controls.Add(layout);
            foreach(int height in new[]{28,100,72,112})layout.RowStyles.Add(new RowStyle(SizeType.Absolute,height));layout.RowStyles.Add(new RowStyle(SizeType.Percent,100));layout.RowStyles.Add(new RowStyle(SizeType.Absolute,44));layout.Controls.Add(ClassicTheme.Section("CORTE DE CAJA · TURNOS Y PAGOS SIMULADOS"));
            var fields=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=4,RowCount=3};fields.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,110));fields.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,50));fields.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,110));fields.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,50));
            for(int i=0;i<3;i++)fields.RowStyles.Add(new RowStyle(SizeType.Percent,100F/3));
            var inputs=new Control[]{truck,actor,opening,amount,counted,reason};string[] names={"CashTruck","CashOperator","CashOpening","CashAmount","CashCounted","CashReason"};string[] labels={"Food truck","Operador laboratorio","Fondo inicial CLP","Entrada / salida CLP","Contado al cerrar CLP","Motivo movimiento"};
            for(int i=0;i<inputs.Length;i++){int col=(i%2)*2,row=i/2;inputs[i].Name=names[i];inputs[i].Dock=DockStyle.Fill;fields.Controls.Add(new Label{Text=labels[i],Dock=DockStyle.Fill},col,row);fields.Controls.Add(inputs[i],col+1,row);var number=inputs[i] as NumericUpDown;if(number!=null){number.Maximum=1000000000000m;number.ThousandsSeparator=true;}}
            layout.Controls.Add(fields);var actions=new FlowLayoutPanel{Dock=DockStyle.Fill,WrapContents=true};
            Add(actions,open,"OpenShift","Abrir turno",delegate{Begin("OPEN");});Add(actions,entry,"CashEntry","Entrada",delegate{Begin("IN");});Add(actions,exit,"CashExit","Salida",delegate{Begin("OUT");});Add(actions,close,"CloseShift","Cerrar turno",delegate{Begin("CLOSE");});Add(actions,retry,"RetryCash","Reintentar pendiente",async delegate{await Write();});Add(actions,refresh,"RefreshCash","Consultar",async delegate{await Reload();});
            Add(actions,archiveRejected,"ArchiveRejectedOpen","Archivar solicitud no aplicada",async delegate{await ArchiveRejected();});
            var back=new Button();Add(actions,back,"CashBack","Ventas · F1",delegate{if(ReturnToSales!=null)ReturnToSales();});layout.Controls.Add(actions);summary.Name="CashSummary";layout.Controls.Add(summary);
            history.Name="CashHistory";foreach(string label in new[]{"Turno","Food truck","Apertura Chile","Cierre Chile","Vendido CLP","Esperado CLP","Contado CLP","Diferencia CLP"})history.Columns.Add(label,label);
            history.AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.None;int[] widths={95,90,150,150,115,115,115,115};for(int i=0;i<widths.Length;i++)history.Columns[i].Width=widths[i];
            history.SelectionMode=DataGridViewSelectionMode.FullRowSelect;history.MultiSelect=false;history.SelectionChanged+=delegate{if(!rendering&&history.CurrentRow!=null&&history.CurrentRow.Tag is CashSummary)Display((CashSummary)history.CurrentRow.Tag);};
            foreach(int i in new[]{2,3})history.Columns[i].MinimumWidth=145;foreach(int i in new[]{4,5,6,7}){history.Columns[i].DefaultCellStyle.Format="N0";history.Columns[i].DefaultCellStyle.Alignment=DataGridViewContentAlignment.MiddleRight;}layout.Controls.Add(history);
            status.Name="CashStatus";status.Dock=DockStyle.Fill;layout.Controls.Add(status);ClassicTheme.Apply(this);Shown+=async delegate{await Reload();};FormClosing+=delegate(object sender,FormClosingEventArgs e){if(working)e.Cancel=true;};SetControls();
        }
        static void Add(FlowLayoutPanel panel,Button b,string name,string text,EventHandler handler){b.Name=name;b.Text=text;b.AutoSize=true;b.Height=30;b.Click+=handler;panel.Controls.Add(b);}
        void SetControls()
        {
            bool editable=!working&&pending==null&&loaded;open.Enabled=editable&&current==null;entry.Enabled=exit.Enabled=close.Enabled=editable&&current!=null;retry.Enabled=!working&&pending!=null&&!canArchiveRejected;refresh.Enabled=!working;
            archiveRejected.Visible=canArchiveRejected;archiveRejected.Enabled=!working&&loaded&&canArchiveRejected;
            foreach(Control input in new Control[]{truck,actor,opening,amount,counted,reason})input.Enabled=editable;
            truck.ReadOnly=boundLabel!=null;truck.TabStop=boundLabel==null;
        }
        async void Begin(string kind)
        {
            if(working||pending!=null||!loaded)return;
            working=true;IsWriting=true;SetControls();
            try{
                Guid id=Guid.NewGuid();Guid shift=kind=="OPEN"?id:Guid.Parse(current.Id);long value=kind=="OPEN"?(long)opening.Value:kind=="CLOSE"?(long)counted.Value:(long)amount.Value;
                var command=new CashCommand(id,kind,shift,truck.Text,actor.Text,value,reason.Text);
                await Task.Run(delegate{service.Preflight(command);});
                if(!prompts.Confirm(this,kind=="CLOSE"?"¿Cerrar definitivamente este turno ficticio con el efectivo contado indicado? No se modificarán las ventas.":"¿Registrar esta operación de caja ficticia?"))return;
                pending=command;
            }catch(Exception error){log.Record("caja_preparar",error);status.Text="No se preparó la operación. Consulte el local vinculado, permisos, importe y motivo; no se creó un pendiente.";}
            finally{working=false;IsWriting=false;SetControls();}
            if(pending!=null)await Write();
        }
        async Task ArchiveRejected(){
            if(working||pending==null||!canArchiveRejected)return;
            working=true;IsWriting=true;SetControls();var command=pending;
            try{
                if(!prompts.Confirm(this,"¿Archivar esta solicitud de apertura no aplicada y de origen incompatible? Se conservará el archivo y su UUID. No se borrarán turnos, ventas ni movimientos."))return;
                await Task.Run(delegate{service.ArchiveRejectedOpen(command);journal.ArchiveRejected(command);});pending=null;canArchiveRejected=false;status.Text="Solicitud no aplicada archivada y auditada. Ahora puede abrir un turno con el local vinculado.";
            }catch(Exception error){log.Record("caja_archivar_no_aplicada",error);status.Text="No se completó el archivo de la solicitud. Conserve el perfil y consulte de nuevo; no cambie su UUID.";}
            finally{working=false;IsWriting=false;SetControls();}
            await Reload();
        }
        async Task Write()
        {
            if(working||pending==null)return;working=true;IsWriting=true;SetControls();var command=pending;
            try{await Task.Run(delegate{journal.Save(command);service.Execute(command);journal.Archive(command);});pending=null;status.Text="Operación de caja confirmada. Solo laboratorio.";}
            catch(Exception error){log.Record("caja_guardar",error);status.Text="Sin confirmación. Conserve el perfil; Reintentar usa el mismo UUID y los mismos datos. Resuelva ventas pendientes antes de cerrar.";}
            finally{working=false;IsWriting=false;SetControls();}
            await Reload();
        }
        static string Money(long value){return "$ "+value.ToString("N0",CultureInfo.GetCultureInfo("es-CL"));}
        void Display(CashSummary selected)
        {
            if(selected==null){summary.Text="Sin turno abierto. Historial: hasta 1000 turnos. Las ventas anteriores sin información de pago no se asignan a caja.";return;}
            summary.Text="Turno "+selected.Id+" · "+selected.Truck+" · "+selected.Operator+" · Apertura "+CashService.Local(selected.OpenedUtc)+"\r\n"+
                "Vendido "+Money(selected.Gross)+" · Operaciones "+selected.Sales+" · Efectivo "+Money(selected.Cash)+" · Tarjeta "+Money(selected.Card)+(selected.Debit>0||selected.Credit>0?" (Débito "+Money(selected.Debit)+" / Crédito "+Money(selected.Credit)+")":"")+" · Transferencia "+Money(selected.Transfer)+"\r\n"+
                "Fondo "+Money(selected.Opening)+" · Entradas "+Money(selected.Entries)+" · Salidas "+Money(selected.Exits)+" · Esperado "+Money(selected.Expected)+"\r\n"+
                (selected.Closed?"Cerrado "+CashService.Local(selected.ClosedUtc)+" · Contado "+Money(selected.Counted)+" · Diferencia "+Money(selected.Difference):"Abierto · Pagos simulados; no es conciliación bancaria.");
        }
        public async Task Reload()
        {
            if(working)return;working=true;SetControls();
            try{
                var view=await Task.Run(delegate{return service.View(pending);});var rows=view.History;boundLabel=view.BoundLabel;canArchiveRejected=view.CanArchiveRejectedOpen;if(boundLabel!=null)truck.Text=boundLabel;current=null;rendering=true;history.Rows.Clear();
                foreach(var s in rows){if(!s.Closed)current=s;int index=history.Rows.Add(s.Id.Substring(0,8),s.Truck,CashService.Local(s.OpenedUtc),CashService.Local(s.ClosedUtc),s.Gross,s.Expected,s.Closed?(object)s.Counted:null,s.Closed?(object)s.Difference:null);history.Rows[index].Tag=s;}
                Display(current??(rows.Count==0?null:rows[0]));rendering=false;loaded=true;
                if(pending!=null)status.Text="CAJA PENDIENTE: "+pending.Kind+" · UUID "+pending.Id+(canArchiveRejected?". Origen incompatible; ausencia de efecto comprobada. Puede archivar la solicitud conservando su evidencia.":". Resultado sin confirmar; reintente el mismo UUID y los mismos datos. No cree otra operación.");
            }catch(Exception error){loaded=false;rendering=false;current=null;history.Rows.Clear();summary.Text="No se pudo consultar caja; no se muestra un resultado parcial.";log.Record("caja_consultar",error);status.Text="Consulta no disponible. Reintente; no repita operaciones como nuevas.";}
            finally{working=false;SetControls();}
        }
        protected override bool ProcessCmdKey(ref Message message,Keys keys){if((keys==Keys.F1||keys==Keys.Escape)&&ReturnToSales!=null){ReturnToSales();return true;}return base.ProcessCmdKey(ref message,keys);}
    }
}
