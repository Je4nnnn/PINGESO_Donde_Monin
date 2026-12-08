$ErrorActionPreference='Stop'
$base=Split-Path $PSScriptRoot
$p=Join-Path $base 'src\UI\Program.cs';$s=[IO.File]::ReadAllText($p)
$s=$s.Replace('ClientSize = new Size(1100, 650); MinimumSize = new Size(780, 580);','ClientSize = new Size(1200, 690); MinimumSize = new Size(780, 580);')
$s=$s.Replace('static readonly Color Ink = Color.FromArgb(24, 51, 56);','static readonly Color Ink = ClassicTheme.Ink;').Replace('static readonly Color Teal = Color.FromArgb(12, 101, 99);','static readonly Color Teal = ClassicTheme.Navy;')
$a=$s.IndexOf('            var header =');$b=$s.IndexOf('            var entry =',$a)
$s=$s.Substring(0,$a)+@'
            var header=new TableLayoutPanel{Name="ModuleNavigation",Dock=DockStyle.Fill,ColumnCount=7,RowCount=1,Margin=Padding.Empty,Padding=new Padding(0,2,0,2)};
            for(int col=0;col<7;col++)header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100F/7));
            var sales=new Button();Configure(sales,"SalesModule","Ventas (F1)",delegate{ShowSales();});salesNav=sales;
            Configure(productsModule,"ProductsModule","Productos (F6)",delegate{OpenProducts();});
            var reportsButton=new Button();Configure(reportsButton,"ReportsModule","Reportes (F7)",delegate{OpenReports(false);});
            var vatButton=new Button();Configure(vatButton,"VatModule","IVA (F9)",delegate{OpenReports(true);});
            var inventory=new Button{Name="InventoryPending",Text="Inventario\r\nPendiente",Enabled=false,Dock=DockStyle.Fill};
            var cut=new Button{Name="CutPending",Text="Corte\r\nPendiente",Enabled=false,Dock=DockStyle.Fill};
            var settings=new Button{Name="ConfigurationPending",Text="Configuración\r\nPendiente",Enabled=false,Dock=DockStyle.Fill};
            navigation.AddRange(new[]{sales,productsModule,inventory,cut,reportsButton,vatButton,settings});
            foreach(var button in navigation){button.Margin=new Padding(2);header.Controls.Add(button);}
            layout.Controls.Add(new Panel(),0,0);layout.RowStyles[0].Height=0;
            Controls.Remove(layout);salesView=layout;moduleHost.Controls.Add(layout);
            var shell=new TableLayoutPanel {Name="ClassicShell",Dock=DockStyle.Fill,ColumnCount=1,RowCount=4,Padding=new Padding(6)};
            shell.RowStyles.Add(new RowStyle(SizeType.Absolute,40));shell.RowStyles.Add(new RowStyle(SizeType.Absolute,3));
            shell.RowStyles.Add(new RowStyle(SizeType.Absolute,66));shell.RowStyles.Add(new RowStyle(SizeType.Percent,100));
            var brand=new TableLayoutPanel {Dock=DockStyle.Fill,ColumnCount=2,BackColor=Color.White,Margin=Padding.Empty};
            brand.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,60));brand.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,40));
            brand.Controls.Add(new Label{Name="BrandTitle",Text="DONDE MONIN  /  PUNTO DE VENTA",Dock=DockStyle.Fill,TextAlign=ContentAlignment.MiddleLeft});
            brand.Controls.Add(new Label {Text="ALFA 0.4.2 · ESTILO CLÁSICO · LABORATORIO",Dock=DockStyle.Fill,TextAlign=ContentAlignment.MiddleRight});
            shell.Controls.Add(brand);shell.Controls.Add(new Panel{Name="VioletAccent",Dock=DockStyle.Fill,Margin=Padding.Empty});
            shell.Controls.Add(header);shell.Controls.Add(moduleHost);Controls.Add(shell);
            layout.Controls.Add(ClassicTheme.Section("VENTAS · COBRO SIMULADO · LABORATORIO"));
'@+$s.Substring($b)
$s=$s.Replace('foreach(int height in new[]{42, 26, 58})','foreach(int height in new[]{0, 28, 54})').Replace('new[]{44, 64, 100, 44}','new[]{38, 58, 70, 30}')
$s=$s.Replace('Column("Position", "#", 30, 30);','Column("Position", "#", 30, 30);ticket.Columns["Position"].Visible=false;')
$s=$s.Replace('            Render(-1);','            Render(-1);'+"`r`n            ClassicTheme.Apply(this);total.Font=ClassicTheme.Amount;total.ForeColor=ClassicTheme.Navy;confirm.Font=ClassicTheme.Heading;confirm.BackColor=Color.FromArgb(214,227,249);SelectNavigation(salesNav);")
$s=$s.Replace('foreach(var button in navigation){button.BackColor=button==selected?Teal:Color.White;button.ForeColor=button==selected?Color.White:Ink;}','foreach(var button in navigation)ClassicTheme.Navigation(button,button==selected);')
$s=$s.Replace('"TOTAL $ "','"TOTAL: $ "')
[IO.File]::WriteAllText($p,$s,[Text.UTF8Encoding]::new($true))
$p=Join-Path $base 'src\UI\ProductsForm.cs';$s=[IO.File]::ReadAllText($p).Replace('ALFA 0.3','ALFA 0.4.2')
$s=$s.Replace('RowCount=4','RowCount=5').Replace('layout.RowStyles.Add(new RowStyle(SizeType.Absolute,44));','layout.RowStyles.Add(new RowStyle(SizeType.Absolute,28));layout.RowStyles.Add(new RowStyle(SizeType.Absolute,36));')
$s=$s.Replace('            var actions=', '            layout.Controls.Add(ClassicTheme.Section("PRODUCTOS"));'+"`r`n            var actions=")
$s=$s.Replace('actions.Controls.Add(new Label {Text="PRODUCTOS",AutoSize=true,Padding=new Padding(0,8,12,0)});','')
$s=$s.Replace('filter.TextChanged+=delegate {RenderList();};layout.Controls.Add(filter);','filter.TextChanged+=delegate {RenderList();};var searchRow=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=2};searchRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,150));searchRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));searchRow.Controls.Add(new Label{Text="Buscar código / descripción",Dock=DockStyle.Fill,TextAlign=ContentAlignment.MiddleLeft});searchRow.Controls.Add(filter);layout.Controls.Add(searchRow);')
$s=$s.Replace('SizeType.Percent,58','SizeType.Percent,62').Replace('SizeType.Percent,42','SizeType.Percent,38').Replace('SizeType.Absolute,110','SizeType.Absolute,95')
$s=$s.Replace('            SetBusy(true);','            ClassicTheme.Apply(this);grid.Columns[4].Visible=false;grid.Columns[0].MinimumWidth=75;grid.Columns[1].MinimumWidth=110;grid.Columns[2].MinimumWidth=70;grid.Columns[3].MinimumWidth=80;grid.Columns[5].MinimumWidth=45;grid.Columns[1].FillWeight=180;grid.Columns[2].DefaultCellStyle.Format="N0";grid.Columns[2].DefaultCellStyle.Alignment=DataGridViewContentAlignment.MiddleRight;'+"`r`n            SetBusy(true);")
[IO.File]::WriteAllText($p,$s,[Text.UTF8Encoding]::new($true))
$p=Join-Path $base 'src\UI\ReportsForm.cs';$s=[IO.File]::ReadAllText($p).Replace('ALFA 0.4.1','ALFA 0.4.2')
$s=$s.Replace('SizeType.Absolute,36','SizeType.Absolute,28').Replace('vat?198:100','vat?180:84').Replace('SizeType.Absolute,48','SizeType.Absolute,42').Replace('Padding=new Padding(12)','Padding=new Padding(6)')
$a=$s.IndexOf('            layout.Controls.Add(new Label {Text=vat?');$b=$s.IndexOf('            from.Name=', $a)
$s=$s.Substring(0,$a)+'            layout.Controls.Add(ClassicTheme.Section(vat?"IVA · ESTIMACIÓN ADMINISTRATIVA":"REPORTES"));var filters=new FlowLayoutPanel{Dock=DockStyle.Fill,WrapContents=true,AutoScroll=true};'+"`r`n"+$s.Substring($b)
$s=$s.Replace('vat?38:30','vat?34:26').Replace('SizeType.Absolute,34','SizeType.Absolute,30').Replace('Padding=new Padding(8,3,8,3)','Padding=new Padding(6,1,6,1),CellBorderStyle=TableLayoutPanelCellBorderStyle.Single')
$s=$s.Replace('ClientSize.Width<950?80:48','ClientSize.Width<950?72:42')
$s=$s.Replace('            FormClosing+=delegate','            ClassicTheme.Apply(this);'+"`r`n            FormClosing+=delegate")
[IO.File]::WriteAllText($p,$s,[Text.UTF8Encoding]::new($true))
foreach($file in @('ProductSearchForm.cs','ImportPreviewForm.cs')){
 $p=Join-Path $base ('src\UI\'+$file);$s=[IO.File]::ReadAllText($p)
 # Apply once after the controls have been built, in the first shown event.
 $index=$s.IndexOf('        protected override')
 if($index -lt 0){$index=$s.LastIndexOf('    }')}
 $s=$s.Substring(0,$index)+"        protected override void OnShown(EventArgs e){ClassicTheme.Apply(this);base.OnShown(e);}`r`n"+$s.Substring($index)
 [IO.File]::WriteAllText($p,$s,[Text.UTF8Encoding]::new($true))
}
