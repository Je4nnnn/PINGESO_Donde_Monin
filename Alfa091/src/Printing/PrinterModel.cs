using System;
using System.Collections.Generic;
using System.Globalization;
using DondeMonin.Alfa01.Domain;
using DondeMonin.Alfa04.Reports;

namespace DondeMonin.Alfa091.Printing
{
    public sealed class PrinterConfig
    {
        public bool Enabled;
        public string Mode = "ESC_POS_RAW";
        public string PrinterName = "";
        public string HeaderLine1 = "DONDE MONIN";
        public string HeaderLine2 = "COMPROBANTE INTERNO - LABORATORIO";
        public string FooterLine = "Gracias por su compra!";
        public int PaperColumns = 48;
        public bool AutoPrint = true;
        public bool AutoCut = true;
        public bool OpenDrawerOnCash = false;
        public long Revision = 1;

        public void NormalizeAndValidate()
        {
            Mode = (Mode ?? "").Trim().ToUpperInvariant();
            if (Mode != "ESC_POS_RAW" && Mode != "WINDOWS_GDI" && Mode != "FILE_PREVIEW")
                throw new ArgumentException("Modo de impresora invalido (use ESC_POS_RAW, WINDOWS_GDI o FILE_PREVIEW)");
            PrinterName = (PrinterName ?? "").Trim();
            if (PrinterName.Length > 160 || PrinterName.IndexOf('\0') >= 0)
                throw new ArgumentException("Nombre de impresora invalido");
            if (Enabled && (Mode == "ESC_POS_RAW" || Mode == "WINDOWS_GDI") && string.IsNullOrWhiteSpace(PrinterName))
                throw new ArgumentException("Seleccione una impresora Windows antes de activar este modo");
            HeaderLine1 = CleanText(HeaderLine1, 48, "DONDE MONIN");
            HeaderLine2 = CleanText(HeaderLine2, 64, "COMPROBANTE INTERNO - LABORATORIO");
            FooterLine = CleanText(FooterLine, 80, "Gracias por su compra!");
            if (PaperColumns != 32 && PaperColumns != 48)
                throw new ArgumentException("Ancho de papel permitido: 48 columnas (80mm) o 32 columnas (58mm)");
        }

        static string CleanText(string value, int max, string fallback)
        {
            string s = (value ?? "").Replace("\r", " ").Replace("\n", " ").Trim();
            if (s.IndexOf('\0') >= 0) throw new ArgumentException("Caracter no permitido");
            if (s.Length == 0) return fallback;
            return s.Length > max ? s.Substring(0, max) : s;
        }
    }

    public sealed class ReceiptLine
    {
        public string Code, Description;
        public long Price, Quantity, Total;
    }

    public sealed class ReceiptData
    {
        public string SaleId;
        public DateTime CreatedUtc;
        public string TruckLabel;
        public string OperatorName;
        public long Total;
        public bool HasPayment;
        public long Cash, Card, Debit, Credit, Transfer, Received, Change;
        public bool HasCardBreakdown;
        public bool IsReprint;
        public bool IsTestTicket;
        public readonly List<ReceiptLine> Lines = new List<ReceiptLine>();

        public string ShortTicketNumber
        {
            get
            {
                string clean = (SaleId ?? "").Replace("-", "");
                return clean.Length >= 8 ? clean.Substring(0, 8).ToUpperInvariant() : clean.ToUpperInvariant();
            }
        }

        public DateTimeOffset LocalTime
        {
            get { return TimeZoneInfo.ConvertTime(new DateTimeOffset(DateTime.SpecifyKind(CreatedUtc, DateTimeKind.Utc)), SalesReports.BusinessZone); }
        }

        public static ReceiptData FromSale(SaleRequest sale, string truckLabel, string operatorName, bool isReprint)
        {
            if (sale == null) throw new ArgumentNullException("sale");
            var data = new ReceiptData
            {
                SaleId = sale.Id.ToString("D"),
                CreatedUtc = sale.CreatedUtc,
                TruckLabel = string.IsNullOrWhiteSpace(truckLabel) ? "POS-LOCAL" : truckLabel.Trim(),
                OperatorName = string.IsNullOrWhiteSpace(operatorName) ? "" : operatorName.Trim(),
                Total = sale.Total,
                IsReprint = isReprint
            };
            foreach (var line in sale.Lines)
                data.Lines.Add(new ReceiptLine { Code = line.Product.Code, Description = line.Product.Name, Price = line.Product.Price, Quantity = line.Quantity, Total = line.Total });
            if (sale.Payment != null)
            {
                data.HasPayment = true;
                data.Cash = sale.Payment.Cash;
                data.Card = sale.Payment.Card;
                data.Debit = sale.Payment.Debit;
                data.Credit = sale.Payment.Credit;
                data.HasCardBreakdown = sale.Payment.HasCardBreakdown;
                data.Transfer = sale.Payment.Transfer;
                data.Received = sale.Payment.Received;
                data.Change = sale.Payment.Change;
            }
            return data;
        }

        public static ReceiptData SampleTest(string truckLabel)
        {
            var data = new ReceiptData
            {
                SaleId = Guid.NewGuid().ToString("D"),
                CreatedUtc = DateTime.UtcNow,
                TruckLabel = string.IsNullOrWhiteSpace(truckLabel) ? "PRUEBA-XP80U" : truckLabel.Trim(),
                OperatorName = "Prueba Impresora",
                Total = 4570,
                HasPayment = true,
                Cash = 2000,
                Debit = 1570,
                Credit = 1000,
                Card = 2570,
                HasCardBreakdown = true,
                Transfer = 0,
                Received = 5000,
                Change = 3000,
                IsTestTicket = true
            };
            data.Lines.Add(new ReceiptLine { Code = "TEST-A", Description = "Producto ficticio prueba 80mm", Price = 1190, Quantity = 1, Total = 1190 });
            data.Lines.Add(new ReceiptLine { Code = "TEST-B", Description = "Combo ficticio con tildes y N", Price = 1690, Quantity = 2, Total = 3380 });
            return data;
        }
    }

    public sealed class PrintResult
    {
        public bool Success;
        public string Mode;
        public string Target;
        public string Message;
        public string TextPreview;
        public string ArtifactPath;
        public int ByteCount;
    }
}
