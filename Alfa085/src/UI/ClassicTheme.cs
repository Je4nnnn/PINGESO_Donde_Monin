using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Windows.Forms;

namespace DondeMonin.Alfa03.UI
{
    // Recursos originales dibujados con GDI+, compartidos durante la vida del proceso.
    public static class ClassicTheme
    {
        public static readonly Color Navy=Color.FromArgb(32,63,110), Ink=Color.FromArgb(30,35,43),
            Surface=Color.FromArgb(242,242,242), Border=Color.FromArgb(179,184,192),
            Selection=Color.FromArgb(45,93,166), Violet=Color.FromArgb(123,83,164);
        public static readonly Font Body=new Font("Segoe UI",9F), Bold=new Font("Segoe UI",9F,FontStyle.Bold),
            Heading=new Font("Segoe UI",11F,FontStyle.Bold), Amount=new Font("Segoe UI",19F,FontStyle.Bold), Metric=new Font("Segoe UI",16F,FontStyle.Bold);
        public const int Gap=6, SectionHeight=28, ButtonHeight=30, GridRowHeight=25;
        static readonly Dictionary<string,Image> icons=new Dictionary<string,Image>();
        public static Label Section(string title)
        {
            return new Label {Name="SectionTitle",Text=title,Dock=DockStyle.Fill,BackColor=Navy,ForeColor=Color.White,
                Font=Heading,TextAlign=ContentAlignment.MiddleLeft,Padding=new Padding(10,0,0,0),Margin=Padding.Empty};
        }
        public static void Button(Button b)
        {
            b.FlatStyle=FlatStyle.Standard;b.UseVisualStyleBackColor=false;b.BackColor=Color.FromArgb(232,232,232);
            b.ForeColor=Ink;b.Font=Body;b.Image=Icon(b.Name);b.ImageAlign=ContentAlignment.MiddleLeft;
            b.TextImageRelation=TextImageRelation.ImageBeforeText;b.Padding=new Padding(4,0,4,0);
            b.AccessibleName=b.Text.Replace("\r\n"," ");
        }
        public static void Navigation(Button b,bool selected)
        {
            Button(b);b.Font=Bold;b.TextImageRelation=TextImageRelation.ImageAboveText;
            b.ImageAlign=ContentAlignment.MiddleCenter;b.TextAlign=ContentAlignment.MiddleCenter;
            b.BackColor=selected?Color.FromArgb(218,228,245):Surface;b.ForeColor=selected?Navy:Ink;
            b.FlatStyle=FlatStyle.Flat;b.FlatAppearance.BorderColor=selected?Selection:Border;b.FlatAppearance.BorderSize=1;
        }
        public static void Grid(DataGridView grid)
        {
            grid.EnableHeadersVisualStyles=false;grid.BackgroundColor=Color.White;grid.BorderStyle=BorderStyle.FixedSingle;
            grid.GridColor=Color.FromArgb(216,219,223);grid.ColumnHeadersDefaultCellStyle.BackColor=Color.FromArgb(228,229,232);
            grid.ColumnHeadersDefaultCellStyle.ForeColor=Ink;grid.ColumnHeadersDefaultCellStyle.Font=Bold;
            grid.ColumnHeadersHeight=28;grid.RowTemplate.Height=GridRowHeight;
            grid.DefaultCellStyle.Font=Body;grid.DefaultCellStyle.BackColor=Color.White;grid.DefaultCellStyle.ForeColor=Ink;
            grid.DefaultCellStyle.SelectionBackColor=Selection;grid.DefaultCellStyle.SelectionForeColor=Color.White;
            grid.DefaultCellStyle.FormatProvider=CultureInfo.GetCultureInfo("es-CL");
            grid.AlternatingRowsDefaultCellStyle.BackColor=Color.FromArgb(248,248,248);
        }
        public static void Apply(Control root)
        {
            root.SuspendLayout();
            try {
                root.Font=Body;root.ForeColor=Ink;
                if(root is Form){root.BackColor=Surface;((Form)root).AutoScaleMode=AutoScaleMode.Font;}
                foreach(Control child in root.Controls)Apply(child);
                var button=root as Button;if(button!=null)Button(button);
                var grid=root as DataGridView;if(grid!=null)Grid(grid);
                var label=root as Label;
                if(label!=null){
                    if(label.Name.StartsWith("SimpleVatValue",StringComparison.Ordinal)){label.Font=Metric;label.ForeColor=Navy;}
                    if(label.Name.StartsWith("Metric",StringComparison.Ordinal)){label.Font=Metric;label.ForeColor=Navy;}
                    if(label.Name=="SectionTitle"){label.Font=Heading;label.ForeColor=Color.White;label.BackColor=Navy;}
                    if(label.Name=="BrandTitle"){label.Font=Heading;label.ForeColor=Navy;}
                    if(label.Name.EndsWith("Status",StringComparison.Ordinal)||label.Name=="Status"){
                        label.BorderStyle=BorderStyle.Fixed3D;label.BackColor=Color.FromArgb(235,235,235);label.Padding=new Padding(5,2,5,0);
                    }
                }
                var table=root as TableLayoutPanel;
                if(table!=null){
                    if(table.ColumnCount==1&&table.ColumnStyles.Count==0)table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
                    if(root.BackColor!=Color.White)root.BackColor=Surface;
                }
                if(root.Name=="VioletAccent")root.BackColor=Violet;
            }finally{root.ResumeLayout();}
        }
        public static Image Icon(string action)
        {
            Image cached;if(icons.TryGetValue(action,out cached))return cached;
            var bitmap=new Bitmap(16,16);
            using(var g=Graphics.FromImage(bitmap))using(var pen=new Pen(Navy,1.4F)){
                g.SmoothingMode=SmoothingMode.AntiAlias;
                if(action.Contains("Search")||action.Contains("Query")){g.DrawEllipse(pen,2,2,8,8);g.DrawLine(pen,9,9,14,14);}
                else if(action.Contains("Vat")){g.DrawEllipse(pen,2,2,3,3);g.DrawEllipse(pen,10,10,3,3);g.DrawLine(pen,3,13,13,3);}
                else if(action.Contains("Sales")||action.Contains("Checkout")){g.DrawLines(pen,new[]{new Point(1,2),new Point(3,2),new Point(5,10),new Point(13,10),new Point(15,4),new Point(4,4)});g.DrawEllipse(pen,5,12,2,2);g.DrawEllipse(pen,11,12,2,2);}
                else if(action.Contains("Reports")){g.DrawRectangle(pen,2,9,2,5);g.DrawRectangle(pen,7,5,2,9);g.DrawRectangle(pen,12,2,2,12);}
                else if(action.Contains("Remove")||action.Contains("Clear")){g.DrawLine(pen,3,3,13,13);g.DrawLine(pen,3,13,13,3);}
                else if(action.Contains("New")||action.Contains("Add")){g.DrawLine(pen,8,2,8,14);g.DrawLine(pen,2,8,14,8);}
                else if(action.Contains("Save")||action.Contains("Backup")){g.DrawRectangle(pen,2,2,12,12);g.DrawRectangle(pen,5,2,6,4);g.DrawRectangle(pen,5,9,6,5);}
                else if(action.Contains("Import")||action.Contains("Export")){g.DrawRectangle(pen,2,1,9,13);g.DrawLine(pen,7,8,15,8);g.DrawLine(pen,12,5,15,8);g.DrawLine(pen,12,11,15,8);}
                else if(action.Contains("Configuration")){g.DrawEllipse(pen,2,2,12,12);g.DrawEllipse(pen,6,6,4,4);g.DrawLine(pen,8,0,8,4);g.DrawLine(pen,8,12,8,16);}
                else {g.DrawRectangle(pen,2,3,12,11);g.DrawLine(pen,2,6,14,6);g.DrawLine(pen,6,3,6,14);}
            }
            icons.Add(action,bitmap);return bitmap;
        }
    }
}
