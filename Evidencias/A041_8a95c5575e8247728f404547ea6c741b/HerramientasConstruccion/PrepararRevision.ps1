$ErrorActionPreference='Stop'
$base=Split-Path $PSScriptRoot
$p=Join-Path $base 'src\UI\Program.cs'
$s=[IO.File]::ReadAllText($p)
$s=$s.Replace('ALFA 0.4','ALFA 0.4.1').Replace('"Alfa04", "Perfiles"','"Alfa041", "Perfiles"')
$s=$s.Replace('ReportsForm reportWindow,vatWindow;','ReportsForm reportWindow,vatWindow; ProductsForm productWindow; readonly Panel moduleHost=new Panel {Dock=DockStyle.Fill}; Control salesView; Button salesNav; readonly System.Collections.Generic.List<Button> navigation=new System.Collections.Generic.List<Button>();')
$s=$s.Replace('sales.Click += delegate { FocusCode(); };','salesNav=sales; sales.Click += delegate { ShowSales(); };')
$needle='layout.Controls.Add(header);'
$replacement=@'
layout.Controls.Add(header);
            navigation.AddRange(new[]{sales,productsModule,reportsButton,vatButton});
            layout.Controls.Remove(header);layout.RowStyles[0].Height=0;
            Controls.Remove(layout);salesView=layout;moduleHost.Controls.Add(layout);
            var shell=new TableLayoutPanel {Dock=DockStyle.Fill,ColumnCount=1,RowCount=2,Padding=new Padding(8)};
            shell.RowStyles.Add(new RowStyle(SizeType.Absolute,44));shell.RowStyles.Add(new RowStyle(SizeType.Percent,100));
            shell.Controls.Add(header);shell.Controls.Add(moduleHost);Controls.Add(shell);
            SelectNavigation(salesNav);
'@
$s=$s.Replace($needle,$replacement)
$start=$s.IndexOf('        void OpenReports(bool vat)');$end=$s.IndexOf('        void ChangeQuantity()', $start)
$s=$s.Substring(0,$start)+@'
        void SelectNavigation(Button selected)
        {
            foreach(var button in navigation){button.BackColor=button==selected?Teal:Color.White;button.ForeColor=button==selected?Color.White:Ink;}
        }
        void ShowModule(Form form, string buttonName)
        {
            if(form.Parent==null){form.TopLevel=false;form.FormBorderStyle=FormBorderStyle.None;form.MinimumSize=Size.Empty;form.Dock=DockStyle.Fill;moduleHost.Controls.Add(form);}
            foreach(Control view in moduleHost.Controls)view.Visible=view==form;
            form.Show();form.BringToFront();
            foreach(var button in navigation)if(button.Name==buttonName)SelectNavigation(button);
        }
        public void ShowSales()
        {
            foreach(Control view in moduleHost.Controls)view.Visible=view==salesView;
            salesView.BringToFront();SelectNavigation(salesNav);FocusCode();
        }
        void OpenReports(bool vat)
        {
            if(ReportsService==null||!initialized)return;
            var form=vat?vatWindow:reportWindow;
            if(form==null||form.IsDisposed){form=new ReportsForm(ReportsService,profile,log,vat);form.ReturnToSales=ShowSales;if(vat)vatWindow=form;else reportWindow=form;form.FormClosed+=delegate{ShowSales();};}
            ShowModule(form,vat?"VatModule":"ReportsModule");
        }
        void OpenProducts()
        {
            if(busy||!initialized||CatalogAdmin==null)return;
            try {
                if(productWindow==null||productWindow.IsDisposed){productWindow=new ProductsForm(CatalogAdmin,CatalogImport,log,prompts);productWindow.ReturnToSales=ShowSales;productWindow.FormClosed+=delegate{ShowSales();};}
                ShowModule(productWindow,"ProductsModule");
            }catch(Exception e){Record("productos",e);status.Text="Productos no disponible; conserve perfil y logs.";ShowSales();}
        }
'@+$s.Substring($end)
$s=$s.Replace('{ FocusCode(); return true; }','{ ShowSales(); return true; }')
$s=$s.Replace('if(keyData == Keys.F2)', 'if(keyData == Keys.Escape) { ShowSales(); return true; }'+"`r`n            if(keyData == Keys.F7) { OpenReports(false); return true; }`r`n            if(keyData == Keys.F9) { OpenReports(true); return true; }`r`n            if(keyData == Keys.F2)")
$s=$s.Replace('if(busy || (reportWindow','if(busy || (productWindow!=null&&productWindow.IsWorking) || (reportWindow')
[IO.File]::WriteAllText($p,$s,[Text.UTF8Encoding]::new($true))
$p=Join-Path $base 'src\UI\ProductsForm.cs';$s=[IO.File]::ReadAllText($p)
$s=$s.Replace('bool busy,rendering;','bool busy,rendering; public bool IsWorking {get{return busy;}} public Action ReturnToSales {get;set;}')
$s=$s.Replace('if(keys==(Keys.Control|Keys.N))','if(keys==Keys.F1&&ReturnToSales!=null){ReturnToSales();return true;}if(keys==(Keys.Control|Keys.N))')
[IO.File]::WriteAllText($p,$s,[Text.UTF8Encoding]::new($true))
$p=Join-Path $base 'src\Version.cs';$s=[IO.File]::ReadAllText($p).Replace('0.4.0','0.4.1');[IO.File]::WriteAllText($p,$s,[Text.UTF8Encoding]::new($true))
