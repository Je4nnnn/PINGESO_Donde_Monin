using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace DondeMonin.Alfa092.Printing
{
    public static class ReceiptFormatter
    {
        static readonly CultureInfo Chile = CultureInfo.GetCultureInfo("es-CL");

        static string Clp(long amount)
        {
            return "$ " + amount.ToString("N0", Chile);
        }

        // Normaliza caracteres para compatibilidad total con impresoras termicas ESC/POS (Xprinter XP-80U).
        public static string SafeThermalText(string text)
        {
            if (string.IsNullOrEmpty(text)) return "";
            var sb = new StringBuilder(text.Length);
            foreach (char c in text)
            {
                if (c == 'á') sb.Append('a');
                else if (c == 'é') sb.Append('e');
                else if (c == 'í') sb.Append('i');
                else if (c == 'ó') sb.Append('o');
                else if (c == 'ú' || c == 'ü') sb.Append('u');
                else if (c == 'Á') sb.Append('A');
                else if (c == 'É') sb.Append('E');
                else if (c == 'Í') sb.Append('I');
                else if (c == 'Ó') sb.Append('O');
                else if (c == 'Ú' || c == 'Ü') sb.Append('U');
                else if (c == 'ñ') sb.Append('n');
                else if (c == 'Ñ') sb.Append('N');
                else if (c == '·') sb.Append('-');
                else if (c == '—' || c == '–') sb.Append('-');
                else if (c == '«' || c == '»' || c == '“' || c == '”') sb.Append('"');
                else if (c >= 32 && c <= 126) sb.Append(c);
                else sb.Append(' ');
            }
            return sb.ToString();
        }

        static string Center(string text, int width)
        {
            string s = SafeThermalText(text).Trim();
            if (s.Length >= width) return s.Substring(0, width);
            int pad = (width - s.Length) / 2;
            return new string(' ', pad) + s;
        }

        static string LeftRight(string left, string right, int width)
        {
            string l = SafeThermalText(left);
            string r = SafeThermalText(right);
            if (r.Length >= width) return r.Substring(0, width);
            int maxLeft = width - r.Length - 1;
            if (maxLeft < 1) return r.PadLeft(width);
            if (l.Length > maxLeft) l = l.Substring(0, maxLeft);
            return l + new string(' ', width - l.Length - r.Length) + r;
        }

        static IEnumerable<string> Wrap(string text, int width)
        {
            string s = SafeThermalText(text).Trim();
            if (s.Length == 0) yield break;
            int idx = 0;
            while (idx < s.Length)
            {
                int len = Math.Min(width, s.Length - idx);
                yield return s.Substring(idx, len);
                idx += len;
            }
        }

        public static string FormatText(ReceiptData data, PrinterConfig config)
        {
            if (data == null) throw new ArgumentNullException("data");
            if (config == null) throw new ArgumentNullException("config");
            int w = config.PaperColumns == 32 ? 32 : 48;
            string sep = new string('-', w);
            string dbl = new string('=', w);
            var sb = new StringBuilder(1024);

            sb.AppendLine(Center(config.HeaderLine1, w));
            sb.AppendLine(Center(config.HeaderLine2, w));
            sb.AppendLine(Center("NO VALIDO COMO BOLETA SII", w));
            if (data.IsTestTicket) sb.AppendLine(Center("*** PRUEBA IMPRESORA XP-80U ***", w));
            if (data.IsReprint) sb.AppendLine(Center("*** REIMPRESION ***", w));
            sb.AppendLine(dbl);
            sb.AppendLine(LeftRight("Local:", data.TruckLabel, w));
            sb.AppendLine(LeftRight("Fecha Chile:", data.LocalTime.ToString("dd-MM-yyyy HH:mm:ss", CultureInfo.InvariantCulture), w));
            sb.AppendLine(LeftRight("Comprobante:", "#" + data.ShortTicketNumber, w));
            if (!string.IsNullOrWhiteSpace(data.OperatorName))
                sb.AppendLine(LeftRight("Operador:", data.OperatorName, w));
            sb.AppendLine(sep);
            sb.AppendLine(LeftRight("DETALLE", "IMPORTE", w));
            sb.AppendLine(sep);

            foreach (var line in data.Lines)
            {
                string qtyPrefix = line.Quantity.ToString(CultureInfo.InvariantCulture) + "x ";
                string desc = SafeThermalText(line.Description);
                string amount = Clp(line.Total);
                if (qtyPrefix.Length + desc.Length + 1 + amount.Length <= w)
                {
                    sb.AppendLine(LeftRight(qtyPrefix + desc, amount, w));
                }
                else
                {
                    foreach (string part in Wrap(qtyPrefix + desc, w))
                        sb.AppendLine(part);
                    sb.AppendLine(LeftRight("  (" + Clp(line.Price) + " c/u)", amount, w));
                }
            }

            sb.AppendLine(dbl);
            sb.AppendLine(LeftRight("TOTAL CLP", Clp(data.Total), w));
            sb.AppendLine(dbl);

            if (data.HasPayment)
            {
                sb.AppendLine("MEDIOS DE PAGO:");
                if (data.Cash > 0) sb.AppendLine(LeftRight("  Efectivo aplicado", Clp(data.Cash), w));
                if (data.HasCardBreakdown)
                {
                    if (data.Debit > 0) sb.AppendLine(LeftRight("  Tarjeta Debito", Clp(data.Debit), w));
                    if (data.Credit > 0) sb.AppendLine(LeftRight("  Tarjeta Credito", Clp(data.Credit), w));
                }
                else if (data.Card > 0)
                {
                    sb.AppendLine(LeftRight("  Tarjeta", Clp(data.Card), w));
                }
                if (data.Transfer > 0) sb.AppendLine(LeftRight("  Transferencia", Clp(data.Transfer), w));
                if (data.Cash > 0)
                {
                    sb.AppendLine(LeftRight("  Efectivo recibido", Clp(data.Received), w));
                    sb.AppendLine(LeftRight("  Vuelto", Clp(data.Change), w));
                }
            }
            else
            {
                sb.AppendLine(Center("SIN MEDIO DE PAGO INFORMADO", w));
            }

            sb.AppendLine(sep);
            sb.AppendLine("ID: " + SafeThermalText(data.SaleId));
            sb.AppendLine(Center(config.FooterLine, w));
            sb.AppendLine(Center("SOLO LABORATORIO - SIN VALIDEZ SII", w));
            return sb.ToString();
        }

        public static byte[] BuildEscPos(ReceiptData data, PrinterConfig config)
        {
            if (data == null) throw new ArgumentNullException("data");
            if (config == null) throw new ArgumentNullException("config");
            int w = config.PaperColumns == 32 ? 32 : 48;
            string sep = new string('-', w);
            string dbl = new string('=', w);

            using (var ms = new MemoryStream(1024))
            {
                // ESC @ -> Inicializar impresora (Xprinter XP-80U ESC/POS)
                WriteRaw(ms, 0x1B, 0x40);
                // ESC t 0 -> Tabla PC437 / ASCII limpio
                WriteRaw(ms, 0x1B, 0x74, 0x00);

                // Encabezado centrado, negrita, doble ancho y alto
                WriteRaw(ms, 0x1B, 0x61, 0x01); // Align center
                WriteRaw(ms, 0x1B, 0x45, 0x01); // Bold on
                WriteRaw(ms, 0x1D, 0x21, 0x11); // Double width + height
                WriteLine(ms, SafeThermalText(config.HeaderLine1));
                WriteRaw(ms, 0x1D, 0x21, 0x00); // Normal size
                WriteRaw(ms, 0x1B, 0x45, 0x00); // Bold off
                WriteLine(ms, SafeThermalText(config.HeaderLine2));
                WriteLine(ms, "NO VALIDO COMO BOLETA SII");
                if (data.IsTestTicket)
                {
                    WriteRaw(ms, 0x1B, 0x45, 0x01);
                    WriteLine(ms, "*** PRUEBA IMPRESORA XP-80U ***");
                    WriteRaw(ms, 0x1B, 0x45, 0x00);
                }
                if (data.IsReprint)
                {
                    WriteRaw(ms, 0x1B, 0x45, 0x01);
                    WriteLine(ms, "*** REIMPRESION ***");
                    WriteRaw(ms, 0x1B, 0x45, 0x00);
                }

                // Cuerpo alineado a la izquierda
                WriteRaw(ms, 0x1B, 0x61, 0x00);
                WriteLine(ms, dbl);
                WriteLine(ms, LeftRight("Local:", data.TruckLabel, w));
                WriteLine(ms, LeftRight("Fecha Chile:", data.LocalTime.ToString("dd-MM-yyyy HH:mm:ss", CultureInfo.InvariantCulture), w));
                WriteLine(ms, LeftRight("Comprobante:", "#" + data.ShortTicketNumber, w));
                if (!string.IsNullOrWhiteSpace(data.OperatorName))
                    WriteLine(ms, LeftRight("Operador:", data.OperatorName, w));
                WriteLine(ms, sep);
                WriteRaw(ms, 0x1B, 0x45, 0x01);
                WriteLine(ms, LeftRight("DETALLE", "IMPORTE", w));
                WriteRaw(ms, 0x1B, 0x45, 0x00);
                WriteLine(ms, sep);

                foreach (var line in data.Lines)
                {
                    string qtyPrefix = line.Quantity.ToString(CultureInfo.InvariantCulture) + "x ";
                    string desc = SafeThermalText(line.Description);
                    string amount = Clp(line.Total);
                    if (qtyPrefix.Length + desc.Length + 1 + amount.Length <= w)
                    {
                        WriteLine(ms, LeftRight(qtyPrefix + desc, amount, w));
                    }
                    else
                    {
                        foreach (string part in Wrap(qtyPrefix + desc, w))
                            WriteLine(ms, part);
                        WriteLine(ms, LeftRight("  (" + Clp(line.Price) + " c/u)", amount, w));
                    }
                }

                WriteLine(ms, dbl);
                WriteRaw(ms, 0x1B, 0x45, 0x01); // Bold
                WriteRaw(ms, 0x1D, 0x21, 0x01); // Double height
                WriteLine(ms, LeftRight("TOTAL CLP", Clp(data.Total), w));
                WriteRaw(ms, 0x1D, 0x21, 0x00);
                WriteRaw(ms, 0x1B, 0x45, 0x00);
                WriteLine(ms, dbl);

                if (data.HasPayment)
                {
                    WriteLine(ms, "MEDIOS DE PAGO:");
                    if (data.Cash > 0) WriteLine(ms, LeftRight("  Efectivo aplicado", Clp(data.Cash), w));
                    if (data.HasCardBreakdown)
                    {
                        if (data.Debit > 0) WriteLine(ms, LeftRight("  Tarjeta Debito", Clp(data.Debit), w));
                        if (data.Credit > 0) WriteLine(ms, LeftRight("  Tarjeta Credito", Clp(data.Credit), w));
                    }
                    else if (data.Card > 0)
                    {
                        WriteLine(ms, LeftRight("  Tarjeta", Clp(data.Card), w));
                    }
                    if (data.Transfer > 0) WriteLine(ms, LeftRight("  Transferencia", Clp(data.Transfer), w));
                    if (data.Cash > 0)
                    {
                        WriteLine(ms, LeftRight("  Efectivo recibido", Clp(data.Received), w));
                        WriteRaw(ms, 0x1B, 0x45, 0x01);
                        WriteLine(ms, LeftRight("  Vuelto", Clp(data.Change), w));
                        WriteRaw(ms, 0x1B, 0x45, 0x00);
                    }
                }
                else
                {
                    WriteLine(ms, Center("SIN MEDIO DE PAGO INFORMADO", w));
                }

                WriteLine(ms, sep);
                WriteLine(ms, "ID: " + SafeThermalText(data.SaleId));
                WriteRaw(ms, 0x1B, 0x61, 0x01); // Center
                WriteLine(ms, SafeThermalText(config.FooterLine));
                WriteLine(ms, "SOLO LABORATORIO - SIN VALIDEZ SII");

                // Avance de papel (4 lineas) para despejar cuchilla
                WriteRaw(ms, 0x1B, 0x64, 0x04);

                // Corte automatico parcial estandar Xprinter XP-80U: GS V 66 0
                if (config.AutoCut)
                    WriteRaw(ms, 0x1D, 0x56, 0x42, 0x00);

                // Pulso opcional apertura cajon de dinero RJ11 (24V): ESC p 0 25 250
                if (config.OpenDrawerOnCash && data.HasPayment && data.Cash > 0 && !data.IsReprint)
                    WriteRaw(ms, 0x1B, 0x70, 0x00, 0x19, 0xFA);

                return ms.ToArray();
            }
        }

        static void WriteRaw(MemoryStream ms, params byte[] bytes)
        {
            ms.Write(bytes, 0, bytes.Length);
        }

        static void WriteLine(MemoryStream ms, string asciiLine)
        {
            byte[] data = Encoding.ASCII.GetBytes(asciiLine + "\n");
            ms.Write(data, 0, data.Length);
        }
    }
}
