$ErrorActionPreference='Stop'
$p=Join-Path (Split-Path $PSScriptRoot) 'src\UI\ReportsForm.cs'
$s=[IO.File]::ReadAllText($p)
$s=$s.Replace('bool working;','bool working; public Action ReturnToSales {get;set;} readonly Label[] amounts=new Label[7]; static readonly CultureInfo Chile=CultureInfo.GetCultureInfo("es-CL");')
$s=$s.Replace('ALFA 0.4','ALFA 0.4.1')
$a=$s.IndexOf('            var layout=');$b=$s.IndexOf('            var filters=', $a)
$s=$s.Substring(0,$a)+@'
            var layout=new TableLayoutPanel{Dock=DockStyle.Fill,Padding=new Padding(12),ColumnCount=1,RowCount=5};Controls.Add(layout);
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute,36));layout.RowStyles.Add(new RowStyle(SizeType.Absolute,48));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute,vat?198:100));layout.RowStyles.Add(new RowStyle(SizeType.Percent,100));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute,48));
            layout.Controls.Add(new Label {Text=vat?"IVA estimado  /  Resumen administrativo":"Reportes  /  Ventas confirmadas",Dock=DockStyle.Fill,Font=new Font("Segoe UI",17,FontStyle.Bold)});
'@+$s.Substring($b)
$s=$s.Replace('filters.Controls.Add(from);filters.Controls.Add(to);','filters.Controls.Add(new Label{Text="Desde",AutoSize=true,Padding=new Padding(0,5,0,0)});filters.Controls.Add(from);filters.Controls.Add(new Label{Text="Hasta",AutoSize=true,Padding=new Padding(0,5,0,0)});filters.Controls.Add(to);')
$s=$s.Replace('picker.CustomFormat="yyyy-MM-dd"','picker.CustomFormat="dd-MM-yyyy"').Replace('picker.Width=115','picker.Width=110')
$s=$s.Replace('query.Text="Consultar";query.Width=95','query.Text="Consultar rango";query.Width=140').Replace('export.Text="CSV"','export.Text="Exportar CSV";export.Width=115')
$a=$s.IndexOf('            summary.Name=');$b=$s.IndexOf('            var tabs=', $a)
$s=$s.Substring(0,$a)+@'
            var overview=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=1,RowCount=2,Margin=Padding.Empty};
            overview.RowStyles.Add(new RowStyle(SizeType.Percent,100));overview.RowStyles.Add(new RowStyle(SizeType.Absolute,vat?38:30));
            var cards=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=vat?4:2,RowCount=vat?2:1,Margin=Padding.Empty};
            for(int i=0;i<(vat?4:2);i++)cards.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,vat?25:50));
            if(vat){cards.RowStyles.Add(new RowStyle(SizeType.Percent,50));cards.RowStyles.Add(new RowStyle(SizeType.Percent,50));}
            string[] names=vat?new[]{"Total bruto del período","Ventas afectas","Ventas exentas","Sin clasificación","Base neta imponible estimada","IVA contenido estimado","Reserva administrativa estimada"}:new[]{"Total vendido","Operaciones confirmadas"};
            for(int i=0;i<names.Length;i++){
                var card=new TableLayoutPanel{Dock=DockStyle.Fill,BackColor=Color.White,ColumnCount=1,RowCount=2,Margin=new Padding(3),Padding=new Padding(8,3,8,3)};
                card.RowStyles.Add(new RowStyle(SizeType.Absolute,24));card.RowStyles.Add(new RowStyle(SizeType.Percent,100));
                card.Controls.Add(new Label{Text=names[i],Dock=DockStyle.Fill,Font=new Font("Segoe UI",9),AutoEllipsis=true});
                amounts[i]=new Label{Name="Metric"+i,Text="—",Dock=DockStyle.Fill,Font=new Font("Segoe UI",18,FontStyle.Bold),ForeColor=Color.FromArgb(12,101,99)};card.Controls.Add(amounts[i]);cards.Controls.Add(card,i%(vat?4:2),i/(vat?4:2));
            }
            if(vat)cards.Controls.Add(new Label{Text="Impuesto definitivo\r\nNO DETERMINADO",Dock=DockStyle.Fill,Padding=new Padding(8),BackColor=Color.FromArgb(255,238,211),Font=new Font("Segoe UI",11,FontStyle.Bold)},3,1);
            summary.Name="ReportSummary";summary.Dock=DockStyle.Fill;summary.TextAlign=ContentAlignment.MiddleLeft;
            overview.Controls.Add(cards);overview.Controls.Add(summary);layout.Controls.Add(overview);
'@+$s.Substring($b)
$a=$s.IndexOf('            assumptions.Text="LABORATORIO.');$b=$s.IndexOf('            Shown+=', $a)
$s=$s.Substring(0,$a)+@'
            var calculation=new TabPage(vat?"Detalles del cálculo":"Detalles del período");calculation.Controls.Add(assumptions);tabs.TabPages.Add(calculation);
            status.Name="ReportStatus";status.Dock=DockStyle.Fill;status.ForeColor=Color.FromArgb(140,63,13);layout.Controls.Add(status);
'@+$s.Substring($b)
$s=$s.Replace('new[]{"Fecha Chile (offset)","UUID","Total CLP","Líneas"}','new[]{"Fecha y hora Chile","Operación","Monto CLP","Líneas"}')
$s=$s.Replace('sale.Id,sale.Total,sale.Lines.Count','sale.Id.Substring(0,8),sale.Total,sale.Lines.Count')
$s=$s.Replace('sale.Local.ToString("yyyy-MM-dd HH:mm:ss zzz")','sale.Local.ToString("dd-MM-yyyy HH:mm:ss")')
$s=$s.Replace('summary.Text="Consultando...";','summary.Text="Consultando...";foreach(var amount in amounts)if(amount!=null)amount.Text="—";')
$a=$s.IndexOf('                summary.Text="Período ');$b=$s.IndexOf('                assumptions.Text=', $a)
$s=$s.Substring(0,$a)+@'
                long[] values=vat?new[]{result.Gross,result.Taxable,result.Exempt,result.Unknown,result.Net,result.Tax,result.Reserve}:new[]{result.Gross,(long)result.Sales.Count};
                for(int i=0;i<values.Length;i++)amounts[i].Text=(!vat&&i==1?"":"$ ")+values[i].ToString("N0",Chile);
                summary.Text=vat?"Estimación administrativa · No es impuesto a pagar ni documento tributario.":"Período: "+start.ToString("dd-MM-yyyy")+" al "+end.ToString("dd-MM-yyyy")+" · Vuelva a consultar después de vender.";
'@+$s.Substring($b)
$s=$s.Replace('status.Text="Consulta completa · Solo lectura · "+(result.Unknown>0?"ADVERTENCIA: tratamiento tributario pendiente.":"Datos de laboratorio; sin validez tributaria.");','status.Text=(result.Sales.Count==0?"Sin ventas confirmadas en el período seleccionado. Pruebe otro rango.":"Consulta completa · "+result.Sales.Count+" operaciones · Tablas: hasta 500 filas; CSV: resultado completo.")+"\r\n"+(result.Unknown>0?"ADVERTENCIA: hay ventas sin clasificación; la estimación tributaria está incompleta.":"Laboratorio · Sin validez tributaria. Validar supuestos con contador.");')
$s=$s.Replace('status.Text="Error de consulta ("+error.GetType().Name+"). Ventas sigue disponible. Conserve logs y reintente.";','status.Text="Error de consulta. No pudimos obtener las ventas. Reintente; si persiste, conserve el perfil y solicite revisión del registro local.";')
$s=$s.Replace('            foreach(string column in columns)grid.Columns.Add',@'
            grid.BorderStyle=BorderStyle.None;grid.AllowUserToResizeRows=false;grid.RowTemplate.Height=30;grid.ColumnHeadersHeight=34;
            grid.AlternatingRowsDefaultCellStyle.BackColor=Color.FromArgb(239,246,244);grid.SelectionMode=DataGridViewSelectionMode.FullRowSelect;grid.MultiSelect=false;
            foreach(string column in columns)grid.Columns.Add
'@)
$s=$s.Replace('SortMode=DataGridViewColumnSortMode.NotSortable});','SortMode=DataGridViewColumnSortMode.NotSortable});'+@'

            for(int i=0;i<columns.Length;i++){
                string title=columns[i];var col=grid.Columns[i];
                if(title.Contains("Precio")||title.Contains("Monto")||title.Contains("Total")||title=="Importe") {col.DefaultCellStyle.Format="N0";col.DefaultCellStyle.FormatProvider=Chile;col.DefaultCellStyle.Alignment=DataGridViewContentAlignment.MiddleRight;}
                if(title.Contains("histórica"))col.FillWeight=200;
                if(title.Contains("Fecha")){col.MinimumWidth=160;col.FillWeight=180;}
                if(title=="Líneas"){col.MinimumWidth=55;col.FillWeight=55;}
            }
'@)
$s=$s.Replace('if(keyData==Keys.Escape){Close();return true;}','if(keyData==Keys.Escape||keyData==Keys.F1){if(ReturnToSales!=null)ReturnToSales();else Close();return true;}')
[IO.File]::WriteAllText($p,$s,[Text.UTF8Encoding]::new($true))
