using System;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;
using DondeMonin.Alfa01.Infrastructure;
using DondeMonin.Alfa03.Catalog;

namespace DondeMonin.Alfa03.UI
{
    public sealed class ImportPreviewForm : Form
    {
        readonly CatalogImporter importer;
        readonly ImportPreview preview;
        readonly IUserPrompts prompts;
        readonly IErrorLog log;
        readonly Button apply=new Button();
        readonly Button back=new Button();
        readonly Label status=new Label();
        bool busy;
        public bool Imported {get;private set;}
        public ImportPreviewForm(CatalogImporter importer,ImportPreview preview,IErrorLog log,IUserPrompts prompts)
        {
            this.importer=importer;this.preview=preview;this.log=log;this.prompts=prompts;
            Text="ALFA 0.3 · Vista previa de importación local";ClientSize=new Size(1000,620);MinimumSize=new Size(780,550);Font=new Font("Segoe UI",10);StartPosition=FormStartPosition.CenterParent;
            var layout=new TableLayoutPanel {Dock=DockStyle.Fill,Padding=new Padding(10),RowCount=5,ColumnCount=1};
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute,66));layout.RowStyles.Add(new RowStyle(SizeType.Percent,100));layout.RowStyles.Add(new RowStyle(SizeType.Absolute,130));layout.RowStyles.Add(new RowStyle(SizeType.Absolute,44));layout.RowStyles.Add(new RowStyle(SizeType.Absolute,55));Controls.Add(layout);
            layout.Controls.Add(new Label {Dock=DockStyle.Fill,Text=preview.SourceName+" · "+preview.Sheets.Count+" hojas · "+preview.Rows.Count+" filas válidas\nNuevos "+preview.NewCount+" · Existentes "+preview.ExistingCount+" · Potencialmente modificados "+preview.ChangedCount+" · Errores "+preview.Errors.Count+" · Advertencias "+preview.Warnings.Count});
            var grid=new DataGridView {Name="ImportRows",Dock=DockStyle.Fill,ReadOnly=true,AllowUserToAddRows=false,AllowUserToDeleteRows=false,AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill,RowHeadersVisible=false};
            foreach(string name in new[]{"Hoja","Fila","Código","Descripción","Venta CLP","Departamento"})grid.Columns.Add(name,name);
            foreach(var row in preview.Rows)grid.Rows.Add(row.Sheet,row.Number,row.Product.Code,row.Product.Description,row.Product.Price,row.Product.Department);layout.Controls.Add(grid);
            var messages=new TextBox {Name="ImportMessages",Dock=DockStyle.Fill,Multiline=true,ReadOnly=true,ScrollBars=ScrollBars.Vertical};
            messages.Text="POLÍTICA: insertar nuevos; no sobrescribir existentes. Existencias solo históricas. Mayoreo cero NO autoriza venta gratis.\r\n"+String.Join("\r\n",preview.Errors.ToArray())+"\r\n"+String.Join("\r\n",preview.Warnings.ToArray());layout.Controls.Add(messages);
            var actions=new FlowLayoutPanel {Dock=DockStyle.Fill};
            apply.Name="ApplyImport";apply.Text="Confirmar importación";apply.AutoSize=true;apply.Enabled=preview.Valid&&!preview.AlreadyImported;apply.Click+=delegate {Apply();};
            back.Name="ImportBack";back.Text="Volver (Esc)";back.AutoSize=true;back.DialogResult=DialogResult.Cancel;actions.Controls.Add(apply);actions.Controls.Add(back);layout.Controls.Add(actions);CancelButton=back;
            status.Name="ImportStatus";status.Dock=DockStyle.Fill;status.Text=preview.AlreadyImported?"Este archivo ya fue importado. No se duplicarán ni actualizarán productos.":"Revise todas las advertencias antes de confirmar. No modifica el Excel original.";layout.Controls.Add(status);
            FormClosing+=delegate(object sender,FormClosingEventArgs e){if(busy)e.Cancel=true;};
        }
        async void Apply()
        {
            if(busy||!preview.Valid||Imported)return;
            if(!prompts.Confirm(this,"¿Importar solo los códigos nuevos? Los existentes se conservan sin cambios. Las existencias son históricas y no se usarán como inventario."))return;
            busy=true;apply.Enabled=back.Enabled=false;status.Text="Importando transacción local... espere.";
            try {int added=await Task.Factory.StartNew(delegate {return importer.Apply(preview);});Imported=true;status.Text="Importación confirmada: "+added+" nuevos. Sin sobrescribir existentes ni modificar Excel.";}
            catch(Exception e){try{log.Record("importar",e);}catch{}status.Text="Importación no confirmada. Conserve perfil y revise origen; reabrir vista previa permite reconciliar por hash sin duplicar.";}
            finally{busy=false;back.Enabled=true;apply.Enabled=!Imported;}
        }
        protected override void OnShown(EventArgs e){ClassicTheme.Apply(this);base.OnShown(e);}
    }
}
