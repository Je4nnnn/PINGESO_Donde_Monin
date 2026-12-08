using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Forms;
using DondeMonin.Alfa01.Infrastructure;
using DondeMonin.Alfa03.Catalog;

namespace DondeMonin.Alfa03.UI
{
    public class ProductsForm : Form
    {
        readonly ProductCatalog catalog;
        readonly CatalogImporter importer;
        readonly IErrorLog log;
        readonly IUserPrompts prompts;
        readonly DataGridView grid=new DataGridView();
        readonly TextBox filter=new TextBox(),code=new TextBox(),description=new TextBox(),cost=new TextBox(),wholesale=new TextBox(),type=new TextBox();
        readonly NumericUpDown price=new NumericUpDown();
        readonly ComboBox department=new ComboBox();
        readonly CheckBox active=new CheckBox();
        readonly Label detail=new Label(),stock=new Label(),status=new Label();
        readonly Button save=new Button(),create=new Button(),import=new Button(),back=new Button();
        readonly TableLayoutPanel editor=new TableLayoutPanel();
        IList<ProductRecord> records=new List<ProductRecord>();
        ProductRecord selected;
        bool busy,rendering; public bool IsWorking {get{return busy;}} public Action ReturnToSales {get;set;}
        public ProductsForm(ProductCatalog catalog,CatalogImporter importer,IErrorLog log,IUserPrompts prompts)
        {
            this.catalog=catalog;this.importer=importer;this.log=log;this.prompts=prompts;
            Text="DONDE MONIN · ALFA 0.8.9 · PRODUCTOS · LABORATORIO";ClientSize=new Size(1120,680);MinimumSize=new Size(800,600);StartPosition=FormStartPosition.CenterParent;Font=new Font("Segoe UI",10);BackColor=Color.FromArgb(244,247,246);
            var layout=new TableLayoutPanel {Dock=DockStyle.Fill,Padding=new Padding(10),ColumnCount=1,RowCount=5};
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute,28));layout.RowStyles.Add(new RowStyle(SizeType.Absolute,36));layout.RowStyles.Add(new RowStyle(SizeType.Absolute,42));layout.RowStyles.Add(new RowStyle(SizeType.Percent,100));layout.RowStyles.Add(new RowStyle(SizeType.Absolute,52));Controls.Add(layout);
            layout.Controls.Add(ClassicTheme.Section("PRODUCTOS"));
            var actions=new FlowLayoutPanel {Dock=DockStyle.Fill};
            Button(create,"NewProduct","Nuevo (Ctrl+N)",delegate {New();});Button(save,"SaveProduct","Guardar (Ctrl+S)",delegate {Save();});Button(import,"ImportExcel","Importar Excel (F8)",delegate {ChooseImport();});Button(back,"BackToSales","Ventas (Esc)",delegate {Close();});
            actions.Controls.AddRange(new Control[]{create,save,import,back});layout.Controls.Add(actions);
            filter.Name="FilterProducts";filter.AccessibleName="Buscar producto por codigo o descripcion";filter.Dock=DockStyle.Fill;filter.TextChanged+=delegate {RenderList();};var searchRow=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=2};searchRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,150));searchRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));searchRow.Controls.Add(new Label{Text="Buscar código / descripción",Dock=DockStyle.Fill,TextAlign=ContentAlignment.MiddleLeft});searchRow.Controls.Add(filter);layout.Controls.Add(searchRow);
            var content=new TableLayoutPanel {Dock=DockStyle.Fill,ColumnCount=2,RowCount=1};content.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,62));content.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,38));layout.Controls.Add(content);
            grid.Name="ProductList";grid.Dock=DockStyle.Fill;grid.ReadOnly=true;grid.AllowUserToAddRows=grid.AllowUserToDeleteRows=false;grid.MultiSelect=false;grid.SelectionMode=DataGridViewSelectionMode.FullRowSelect;grid.RowHeadersVisible=false;grid.AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill;
            foreach(string column in new[]{"Código","Descripción","Venta $","Departamento","Tipo","Activo"})grid.Columns.Add(column,column);
            grid.Columns[0].MinimumWidth=95;grid.Columns[1].MinimumWidth=140;grid.Columns[2].MinimumWidth=80;grid.Columns[3].MinimumWidth=110;grid.Columns[4].MinimumWidth=70;grid.Columns[5].MinimumWidth=55;
            foreach(DataGridViewColumn col in grid.Columns)col.SortMode=DataGridViewColumnSortMode.NotSortable;
            grid.SelectionChanged+=delegate {if(!rendering&&grid.CurrentRow!=null)LoadRecord((ProductRecord)grid.CurrentRow.Tag);};content.Controls.Add(grid);
            editor.Dock=DockStyle.Top;editor.Height=390;editor.ColumnCount=2;editor.RowCount=11;editor.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,95));editor.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
            for(int i=0;i<9;i++)editor.RowStyles.Add(new RowStyle(SizeType.Absolute,32));editor.RowStyles.Add(new RowStyle(SizeType.Percent,50));editor.RowStyles.Add(new RowStyle(SizeType.Percent,50));var scroll=new Panel{Name="ProductEditorScroll",Dock=DockStyle.Fill,AutoScroll=true};scroll.Controls.Add(editor);content.Controls.Add(scroll);
            code.Name="EditCode";code.MaxLength=40;description.Name="EditDescription";description.MaxLength=120;price.Name="EditPrice";price.Minimum=1;price.Maximum=1000000000;price.Value=1;price.ThousandsSeparator=true;
            cost.Name="EditCost";wholesale.Name="EditWholesale";department.Name="EditDepartment";department.MaxLength=120;type.Name="EditSaleType";type.ReadOnly=true;active.Name="EditActive";active.Text="Activo (no indica stock)";
            Field(0,"Código",code);Field(1,"Descripción",description);Field(2,"Venta CLP",price);Field(3,"Costo opcional",cost);Field(4,"Mayoreo opc.",wholesale);Field(5,"Departamento",department);Field(6,"Tipo venta",type);Field(7,"Estado",active);
            var hint=new Label {Text="Código/identidad inmutables. Mayoreo no se usa para cobrar.",Dock=DockStyle.Fill};editor.Controls.Add(hint,0,8);editor.SetColumnSpan(hint,2);
            detail.Name="ProductIdentity";detail.Dock=DockStyle.Fill;detail.AutoEllipsis=true;editor.Controls.Add(detail,0,9);editor.SetColumnSpan(detail,2);stock.Name="HistoricalStock";stock.Dock=DockStyle.Fill;editor.Controls.Add(stock,0,10);editor.SetColumnSpan(stock,2);
            status.Name="ProductsStatus";status.Dock=DockStyle.Fill;status.Text="Laboratorio · Sin stock operativo. Existencias históricas en la ficha (desplácese si es necesario).";layout.Controls.Add(status);
            FormClosing+=delegate(object sender,FormClosingEventArgs e){if(busy)e.Cancel=true;};Shown+=async delegate {await Reload();};
            ClassicTheme.Apply(this);grid.Columns[4].Visible=false;grid.Columns[0].MinimumWidth=75;grid.Columns[1].MinimumWidth=110;grid.Columns[2].MinimumWidth=70;grid.Columns[3].MinimumWidth=80;grid.Columns[5].MinimumWidth=45;grid.Columns[1].FillWeight=180;grid.Columns[2].DefaultCellStyle.Format="N0";grid.Columns[2].DefaultCellStyle.Alignment=DataGridViewContentAlignment.MiddleRight;
            SetBusy(true);
        }
        void Button(Button button,string name,string text,EventHandler click){button.Name=name;button.Text=text;button.AutoSize=true;button.Click+=click;}
        void Field(int row,string label,Control control){editor.Controls.Add(new Label {Text=label,Dock=DockStyle.Fill,TextAlign=ContentAlignment.MiddleLeft},0,row);control.Dock=DockStyle.Fill;editor.Controls.Add(control,1,row);}
        void SetBusy(bool value){busy=value;editor.Enabled=grid.Enabled=filter.Enabled=create.Enabled=save.Enabled=import.Enabled=back.Enabled=!value;}
        async Task Reload()
        {
            SetBusy(true);
            try {records=await Task.Factory.StartNew(delegate {return catalog.List();});department.Items.Clear();var names=new SortedSet<string>(StringComparer.Ordinal);foreach(var record in records)if(!String.IsNullOrWhiteSpace(record.Values.Department))names.Add(record.Values.Department);foreach(string name in names)department.Items.Add(name);RenderList();if(records.Count==0)ClearEditor();}
            catch(Exception e){Record("listar_productos",e);status.Text="No se pudo listar catálogo. Conserve perfil y logs.";}
            finally {SetBusy(false);}
        }
        void RenderList()
        {
            rendering=true;try {grid.Rows.Clear();string query=filter.Text.Trim();foreach(var record in records)if(record.Values.Code.IndexOf(query,StringComparison.OrdinalIgnoreCase)>=0||record.Values.Description.IndexOf(query,StringComparison.OrdinalIgnoreCase)>=0){var p=record.Values;int index=grid.Rows.Add(p.Code,p.Description,p.Price,p.Department,p.SaleType,p.Active?"Sí":"No");grid.Rows[index].Tag=record;}if(grid.Rows.Count>0){grid.CurrentCell=grid.Rows[0].Cells[0];LoadRecord((ProductRecord)grid.Rows[0].Tag);}else ClearEditor();}finally{rendering=false;}
        }
        void ClearEditor(){selected=null;code.ReadOnly=false;code.Clear();description.Clear();price.Value=1;cost.Clear();wholesale.Clear();department.Text="";type.Text="UNIDAD";active.Checked=true;detail.Text="Nuevo: ProductId se genera al guardar.";stock.Text="Sin existencias operativas.";}
        void New(){if(busy)return;ClearEditor();code.Focus();}
        void LoadRecord(ProductRecord record)
        {
            selected=record;var p=record.Values;code.Text=p.Code;code.ReadOnly=true;description.Text=p.Description;price.Value=p.Price;cost.Text=p.Cost.HasValue?p.Cost.Value.ToString():"";wholesale.Text=p.Wholesale.HasValue?p.Wholesale.Value.ToString():"";department.Text=p.Department;type.Text=p.SaleType;active.Checked=p.Active;detail.Text="ID "+record.Id+"\nRevisión "+record.Revision+" · Modificado "+record.ModifiedUtc;
            try {stock.Text=catalog.HistoricalStock(record.Id);}catch(Exception e){Record("metadatos",e);stock.Text="No se pudo consultar fotografía histórica.";}
        }
        async void Save()
        {
            if(busy)return;
            try
            {
                var edit=new ProductEdit {Code=code.Text,Description=description.Text,Price=(long)price.Value,Cost=ChileanValues.Price(cost.Text,false,true),Wholesale=ChileanValues.Price(wholesale.Text,false,true),Department=department.Text,SaleType=type.Text,Active=active.Checked};edit.Validate();
                string id=selected==null?null:selected.Id;int revision=selected==null?0:selected.Revision;SetBusy(true);
                await Task.Factory.StartNew(delegate {catalog.Save(edit,id,revision);});status.Text="Producto guardado. Ventas nuevas usarán el catálogo vigente; históricos intactos.";await Reload();
            }
            catch(Exception e){Record("guardar_producto",e);status.Text="No se confirmó el cambio. Revise campos, código duplicado, revisión o almacenamiento. Datos editados conservados.";}
            finally {SetBusy(false);}
        }
        async void ChooseImport()
        {
            if(busy)return;
            using(var choose=new OpenFileDialog {Filter="Catálogo Excel (*.xlsx)|*.xlsx",CheckFileExists=true,Multiselect=false,Title="Seleccionar copia de catálogo · Solo lectura"})
            {
                if(choose.ShowDialog(this)!=DialogResult.OK)return;SetBusy(true);
                try {var preview=await Task.Factory.StartNew(delegate {return importer.Preview(choose.FileName);});using(var dialog=new ImportPreviewForm(importer,preview,log,prompts))dialog.ShowDialog(this);await Reload();}
                catch(Exception e){Record("vista_previa",e);status.Text="No se pudo preparar importación. Excel original sin modificar.";}
                finally {SetBusy(false);}
            }
        }
        protected override bool ProcessCmdKey(ref Message message,Keys keys)
        {
            if(keys==Keys.F1&&ReturnToSales!=null){ReturnToSales();return true;}if(keys==(Keys.Control|Keys.N)){New();return true;}if(keys==(Keys.Control|Keys.S)){Save();return true;}if(keys==Keys.F8){ChooseImport();return true;}if(keys==Keys.Escape){if(!busy)Close();return true;}return base.ProcessCmdKey(ref message,keys);
        }
        void Record(string stage,Exception e){try{log.Record(stage,e);}catch{}}
    }
}
