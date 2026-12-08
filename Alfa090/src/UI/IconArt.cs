using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;

namespace DondeMonin.Alfa03.UI
{
    // Figuras vectoriales originales dibujadas con GDI+ y cacheadas por proceso (sin copiar recursos externos).
    public static class IconArt
    {
        static readonly Dictionary<string, Image> cache = new Dictionary<string, Image>(StringComparer.Ordinal);

        public static Image PaymentBadge(string kind)
        {
            string key = "pay:" + kind;
            Image img;
            if (cache.TryGetValue(key, out img)) return img;

            var bmp = new Bitmap(56, 32);
            using (var g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                g.Clear(Color.Transparent);

                if (kind == "CASH")
                    DrawCashBill(g, 2, 3, 52, 26);
                else if (kind == "DEBIT")
                    DrawCard(g, 2, 3, 52, 26, Color.FromArgb(24, 90, 157), Color.FromArgb(46, 134, 193), "DEBITO");
                else if (kind == "CREDIT")
                    DrawCard(g, 2, 3, 52, 26, Color.FromArgb(175, 96, 26), Color.FromArgb(230, 126, 34), "CREDITO");
                else if (kind == "TRANSFER")
                    DrawTransfer(g, 2, 3, 52, 26);
                else if (kind == "CHANGE")
                    DrawCashChange(g, 2, 3, 52, 26);
                else
                    DrawPrinterBadge(g, 2, 3, 52, 26);
            }
            cache[key] = bmp;
            return bmp;
        }

        static GraphicsPath RoundedRect(float x, float y, float w, float h, float r)
        {
            var path = new GraphicsPath();
            float d = r * 2f;
            path.AddArc(x, y, d, d, 180, 90);
            path.AddArc(x + w - d, y, d, d, 270, 90);
            path.AddArc(x + w - d, y + h - d, d, d, 0, 90);
            path.AddArc(x, y + h - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        static void DrawCashBill(Graphics g, int x, int y, int w, int h)
        {
            using (var path = RoundedRect(x, y, w, h, 4))
            using (var bg = new LinearGradientBrush(new Rectangle(x, y, w, h), Color.FromArgb(39, 174, 96), Color.FromArgb(25, 111, 61), 90f))
            using (var border = new Pen(Color.FromArgb(20, 90, 50), 1.4f))
            using (var inner = new Pen(Color.FromArgb(170, 255, 255, 255), 1f))
            using (var circle = new SolidBrush(Color.FromArgb(55, 255, 255, 255)))
            using (var font = new Font("Segoe UI", 11.5f, FontStyle.Bold))
            {
                g.FillPath(bg, path);
                g.DrawPath(border, path);
                g.DrawRectangle(inner, x + 4, y + 4, w - 8, h - 8);
                g.FillEllipse(circle, x + w / 2 - 8, y + h / 2 - 8, 16, 16);
                var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                g.DrawString("$", font, Brushes.White, new RectangleF(x, y + 1, w, h), sf);
            }
        }

        static void DrawCard(Graphics g, int x, int y, int w, int h, Color c1, Color c2, string caption)
        {
            using (var path = RoundedRect(x, y, w, h, 4))
            using (var bg = new LinearGradientBrush(new Rectangle(x, y, w, h), c2, c1, 45f))
            using (var border = new Pen(Color.FromArgb(30, 35, 45), 1.2f))
            using (var stripe = new SolidBrush(Color.FromArgb(75, 0, 0, 0)))
            using (var chip = new SolidBrush(Color.FromArgb(247, 220, 111)))
            using (var font = new Font("Segoe UI", 6.5f, FontStyle.Bold))
            {
                g.FillPath(bg, path);
                g.DrawPath(border, path);
                g.FillRectangle(stripe, x + 1, y + 5, w - 2, 5);
                g.FillRectangle(chip, x + 5, y + 12, 8, 6);
                g.DrawRectangle(Pens.Goldenrod, x + 5, y + 12, 8, 6);
                var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                g.DrawString(caption, font, Brushes.White, new RectangleF(x + 12, y + 11, w - 14, 13), sf);
            }
        }

        static void DrawTransfer(Graphics g, int x, int y, int w, int h)
        {
            using (var path = RoundedRect(x, y, w, h, 4))
            using (var bg = new LinearGradientBrush(new Rectangle(x, y, w, h), Color.FromArgb(22, 160, 133), Color.FromArgb(14, 98, 81), 90f))
            using (var border = new Pen(Color.FromArgb(11, 83, 69), 1.3f))
            using (var pen = new Pen(Color.White, 1.8f))
            using (var font = new Font("Segoe UI", 6.5f, FontStyle.Bold))
            {
                g.FillPath(bg, path);
                g.DrawPath(border, path);
                // Flechas de transferencia
                g.DrawLine(pen, x + 7, y + 9, x + 22, y + 9);
                g.DrawLine(pen, x + 18, y + 6, x + 22, y + 9);
                g.DrawLine(pen, x + 18, y + 12, x + 22, y + 9);
                g.DrawLine(pen, x + 22, y + 17, x + 7, y + 17);
                g.DrawLine(pen, x + 11, y + 14, x + 7, y + 17);
                g.DrawLine(pen, x + 11, y + 20, x + 7, y + 17);
                var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                g.DrawString("TRF", font, Brushes.White, new RectangleF(x + 24, y + 4, w - 26, h - 8), sf);
            }
        }

        static void DrawCashChange(Graphics g, int x, int y, int w, int h)
        {
            DrawCashBill(g, x, y + 3, w - 12, h - 4);
            using (var coin = new SolidBrush(Color.FromArgb(241, 196, 15)))
            using (var border = new Pen(Color.FromArgb(154, 125, 10), 1.4f))
            using (var font = new Font("Segoe UI", 8f, FontStyle.Bold))
            {
                g.FillEllipse(coin, x + w - 18, y + 1, 17, 17);
                g.DrawEllipse(border, x + w - 18, y + 1, 17, 17);
                var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                g.DrawString("$", font, Brushes.SaddleBrown, new RectangleF(x + w - 18, y + 1, 17, 17), sf);
            }
        }

        static void DrawPrinterBadge(Graphics g, int x, int y, int w, int h)
        {
            using (var body = new SolidBrush(Color.FromArgb(52, 73, 94)))
            using (var paper = new SolidBrush(Color.White))
            {
                g.FillRectangle(paper, x + 14, y + 2, 24, 9);
                g.DrawRectangle(Pens.DimGray, x + 14, y + 2, 24, 9);
                g.FillRectangle(body, x + 8, y + 9, 36, 12);
                g.FillRectangle(paper, x + 14, y + 17, 24, 8);
                g.DrawRectangle(Pens.DimGray, x + 14, y + 17, 24, 8);
                g.FillEllipse(Brushes.LimeGreen, x + 38, y + 11, 3, 3);
            }
        }

        public static Image ActionIcon(string action)
        {
            string key = "act:" + (action ?? "");
            Image cached;
            if (cache.TryGetValue(key, out cached)) return cached;

            var bmp = new Bitmap(18, 18);
            using (var g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                g.Clear(Color.Transparent);
                string a = action ?? "";

                if (a.Contains("Print") || a.Contains("Reprint"))
                {
                    g.FillRectangle(Brushes.White, 4, 1, 10, 5);
                    g.DrawRectangle(Pens.DimGray, 4, 1, 10, 5);
                    using (var b = new SolidBrush(Color.FromArgb(44, 62, 80))) g.FillRectangle(b, 2, 5, 14, 7);
                    g.FillRectangle(Brushes.White, 5, 10, 8, 6);
                    g.DrawRectangle(Pens.DimGray, 5, 10, 8, 6);
                    g.FillEllipse(Brushes.LimeGreen, 13, 6, 2, 2);
                }
                else if (a.Contains("QuickCash") || a.Contains("Cut") || a.Contains("OpenShift"))
                {
                    using (var b = new SolidBrush(Color.FromArgb(39, 174, 96))) g.FillRectangle(b, 1, 4, 16, 10);
                    g.DrawRectangle(Pens.DarkGreen, 1, 4, 16, 10);
                    using (var f = new Font("Segoe UI", 7.5f, FontStyle.Bold))
                        g.DrawString("$", f, Brushes.White, 5, 3);
                }
                else if (a.Contains("QuickDebit"))
                {
                    using (var b = new SolidBrush(Color.FromArgb(41, 128, 185))) g.FillRectangle(b, 1, 4, 16, 10);
                    g.FillRectangle(Brushes.Gold, 3, 8, 4, 3);
                }
                else if (a.Contains("QuickCredit"))
                {
                    using (var b = new SolidBrush(Color.FromArgb(230, 126, 34))) g.FillRectangle(b, 1, 4, 16, 10);
                    g.FillRectangle(Brushes.LightGray, 3, 8, 4, 3);
                }
                else if (a.Contains("QuickTransfer"))
                {
                    using (var b = new SolidBrush(Color.FromArgb(22, 160, 133))) g.FillRectangle(b, 1, 4, 16, 10);
                    using (var p = new Pen(Color.White, 1.5f)) { g.DrawLine(p, 4, 7, 14, 7); g.DrawLine(p, 14, 11, 4, 11); }
                }
                else if (a.Contains("CashEntry"))
                {
                    using (var p = new Pen(Color.FromArgb(30, 132, 73), 2.2f))
                    { g.DrawLine(p, 9, 2, 9, 14); g.DrawLine(p, 4, 10, 9, 15); g.DrawLine(p, 14, 10, 9, 15); }
                }
                else if (a.Contains("CashExit"))
                {
                    using (var p = new Pen(Color.FromArgb(192, 57, 43), 2.2f))
                    { g.DrawLine(p, 9, 15, 9, 3); g.DrawLine(p, 4, 7, 9, 2); g.DrawLine(p, 14, 7, 9, 2); }
                }
                else if (a.Contains("ConfirmPayments") || a.Contains("CloseShift"))
                {
                    using (var b = new SolidBrush(Color.FromArgb(39, 174, 96))) g.FillEllipse(b, 1, 1, 16, 16);
                    using (var p = new Pen(Color.White, 2.1f)) { g.DrawLine(p, 5, 9, 8, 12); g.DrawLine(p, 8, 12, 13, 6); }
                }
                else if (a.Contains("Cancel") || a.Contains("Remove") || a.Contains("Clear") || a.Contains("Void"))
                {
                    using (var p = new Pen(Color.FromArgb(192, 57, 43), 2f))
                    { g.DrawLine(p, 4, 4, 14, 14); g.DrawLine(p, 4, 14, 14, 4); }
                }
                else if (a.Contains("Sales") || a.Contains("Checkout"))
                {
                    using (var p = new Pen(Color.FromArgb(32, 63, 110), 1.7f))
                    {
                        g.DrawLines(p, new[] { new Point(1, 3), new Point(4, 3), new Point(6, 11), new Point(15, 11), new Point(16, 5), new Point(5, 5) });
                        g.FillEllipse(Brushes.SeaGreen, 6, 13, 3, 3);
                        g.FillEllipse(Brushes.SeaGreen, 12, 13, 3, 3);
                    }
                }
                else if (a.Contains("Products"))
                {
                    using (var b = new SolidBrush(Color.FromArgb(46, 134, 193)))
                        g.FillPolygon(b, new[] { new Point(2, 8), new Point(8, 2), new Point(16, 2), new Point(16, 10), new Point(10, 16) });
                    g.FillEllipse(Brushes.White, 11, 5, 3, 3);
                }
                else if (a.Contains("Inventory") || a.Contains("Stock"))
                {
                    using (var b = new SolidBrush(Color.FromArgb(211, 148, 63))) g.FillRectangle(b, 2, 5, 14, 11);
                    g.DrawRectangle(Pens.SaddleBrown, 2, 5, 14, 11);
                    g.DrawLine(Pens.SaddleBrown, 2, 8, 16, 8);
                    g.FillRectangle(Brushes.WhiteSmoke, 7, 5, 4, 5);
                }
                else if (a.Contains("Reports"))
                {
                    using (var b1 = new SolidBrush(Color.FromArgb(41, 128, 185))) g.FillRectangle(b1, 2, 10, 3, 6);
                    using (var b2 = new SolidBrush(Color.FromArgb(39, 174, 96))) g.FillRectangle(b2, 7, 6, 3, 10);
                    using (var b3 = new SolidBrush(Color.FromArgb(230, 126, 34))) g.FillRectangle(b3, 12, 2, 3, 14);
                }
                else if (a.Contains("Vat"))
                {
                    using (var b = new SolidBrush(Color.FromArgb(14, 102, 85))) g.FillEllipse(b, 1, 1, 16, 16);
                    using (var f = new Font("Segoe UI", 8.5f, FontStyle.Bold))
                        g.DrawString("%", f, Brushes.White, 3, 2);
                }
                else if (a.Contains("Configuration"))
                {
                    using (var p = new Pen(Color.FromArgb(52, 73, 94), 1.8f))
                    {
                        g.DrawEllipse(p, 3, 3, 12, 12);
                        g.DrawEllipse(p, 7, 7, 4, 4);
                        g.DrawLine(p, 9, 1, 9, 4); g.DrawLine(p, 9, 14, 9, 17);
                        g.DrawLine(p, 1, 9, 4, 9); g.DrawLine(p, 14, 9, 17, 9);
                    }
                }
                else if (a.Contains("Search") || a.Contains("Query"))
                {
                    using (var p = new Pen(Color.FromArgb(32, 63, 110), 1.8f))
                    { g.DrawEllipse(p, 2, 2, 9, 9); g.DrawLine(p, 10, 10, 16, 16); }
                }
                else if (a.Contains("Add") || a.Contains("New"))
                {
                    using (var b = new SolidBrush(Color.FromArgb(39, 174, 96))) g.FillEllipse(b, 1, 1, 16, 16);
                    using (var p = new Pen(Color.White, 2f)) { g.DrawLine(p, 9, 4, 9, 14); g.DrawLine(p, 4, 9, 14, 9); }
                }
                else if (a.Contains("ExportHtml"))
                {
                    using (var b = new SolidBrush(Color.FromArgb(211, 84, 0))) g.FillRectangle(b, 2, 2, 14, 14);
                    using (var f = new Font("Segoe UI", 6f, FontStyle.Bold)) g.DrawString("PDF", f, Brushes.White, 1, 5);
                }
                else if (a.Contains("Export") || a.Contains("Import"))
                {
                    using (var b = new SolidBrush(Color.FromArgb(30, 132, 73))) g.FillRectangle(b, 2, 2, 10, 14);
                    using (var p = new Pen(Color.FromArgb(32, 63, 110), 1.8f))
                    { g.DrawLine(p, 8, 9, 16, 9); g.DrawLine(p, 13, 6, 16, 9); g.DrawLine(p, 13, 12, 16, 9); }
                }
                else if (a.Contains("Save") || a.Contains("Backup"))
                {
                    using (var b = new SolidBrush(Color.FromArgb(32, 63, 110))) g.FillRectangle(b, 2, 2, 14, 14);
                    g.FillRectangle(Brushes.White, 5, 2, 8, 5);
                    g.FillRectangle(Brushes.LightGray, 5, 10, 8, 6);
                }
                else
                {
                    using (var p = new Pen(Color.FromArgb(32, 63, 110), 1.4f))
                    { g.DrawRectangle(p, 2, 3, 14, 12); g.DrawLine(p, 2, 7, 16, 7); g.DrawLine(p, 7, 3, 7, 15); }
                }
            }
            cache[key] = bmp;
            return bmp;
        }
    }
}
