using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Printing;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using DondeMonin.Alfa01.Domain;
using DondeMonin.Alfa01.Infrastructure;
using DondeMonin.Alfa01.Persistence;

namespace DondeMonin.Alfa090.Printing
{
    internal static class RawPrinterWin32
    {
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        sealed class DOCINFOW
        {
            [MarshalAs(UnmanagedType.LPWStr)] public string pDocName;
            [MarshalAs(UnmanagedType.LPWStr)] public string pOutputFile;
            [MarshalAs(UnmanagedType.LPWStr)] public string pDataType;
        }

        [DllImport("winspool.drv", EntryPoint = "OpenPrinterW", SetLastError = true, CharSet = CharSet.Unicode, ExactSpelling = true)]
        static extern bool OpenPrinter(string szPrinter, out IntPtr hPrinter, IntPtr pd);

        [DllImport("winspool.drv", EntryPoint = "ClosePrinter", SetLastError = true, ExactSpelling = true)]
        static extern bool ClosePrinter(IntPtr hPrinter);

        [DllImport("winspool.drv", EntryPoint = "StartDocPrinterW", SetLastError = true, CharSet = CharSet.Unicode, ExactSpelling = true)]
        static extern bool StartDocPrinter(IntPtr hPrinter, int level, [In] DOCINFOW di);

        [DllImport("winspool.drv", EntryPoint = "EndDocPrinter", SetLastError = true, ExactSpelling = true)]
        static extern bool EndDocPrinter(IntPtr hPrinter);

        [DllImport("winspool.drv", EntryPoint = "StartPagePrinter", SetLastError = true, ExactSpelling = true)]
        static extern bool StartPagePrinter(IntPtr hPrinter);

        [DllImport("winspool.drv", EntryPoint = "EndPagePrinter", SetLastError = true, ExactSpelling = true)]
        static extern bool EndPagePrinter(IntPtr hPrinter);

        [DllImport("winspool.drv", EntryPoint = "WritePrinter", SetLastError = true, ExactSpelling = true)]
        static extern bool WritePrinter(IntPtr hPrinter, IntPtr pBytes, int dwCount, out int dwWritten);

        public static void SendBytes(string printerName, byte[] bytes, string documentName)
        {
            if (string.IsNullOrWhiteSpace(printerName)) throw new ArgumentException("Nombre de impresora requerido");
            if (bytes == null || bytes.Length == 0) throw new ArgumentException("Datos de impresion vacios");

            IntPtr hPrinter = IntPtr.Zero;
            IntPtr unmanaged = IntPtr.Zero;
            try
            {
                if (!OpenPrinter(printerName, out hPrinter, IntPtr.Zero))
                    throw new IOException("No se pudo abrir la impresora '" + printerName + "' (Win32=" + Marshal.GetLastWin32Error() + ")");

                var di = new DOCINFOW { pDocName = documentName, pDataType = "RAW" };
                if (!StartDocPrinter(hPrinter, 1, di))
                    throw new IOException("No se pudo iniciar documento RAW (Win32=" + Marshal.GetLastWin32Error() + ")");
                try
                {
                    if (!StartPagePrinter(hPrinter))
                        throw new IOException("No se pudo iniciar pagina RAW (Win32=" + Marshal.GetLastWin32Error() + ")");
                    try
                    {
                        unmanaged = Marshal.AllocCoTaskMem(bytes.Length);
                        Marshal.Copy(bytes, 0, unmanaged, bytes.Length);
                        int written;
                        if (!WritePrinter(hPrinter, unmanaged, bytes.Length, out written) || written != bytes.Length)
                            throw new IOException("Escritura incompleta en impresora RAW (Win32=" + Marshal.GetLastWin32Error() + ")");
                    }
                    finally { EndPagePrinter(hPrinter); }
                }
                finally { EndDocPrinter(hPrinter); }
            }
            finally
            {
                if (unmanaged != IntPtr.Zero) Marshal.FreeCoTaskMem(unmanaged);
                if (hPrinter != IntPtr.Zero) ClosePrinter(hPrinter);
            }
        }
    }

    public sealed class PrinterService
    {
        readonly string dbPath;
        readonly string profileFolder;

        public PrinterService(string dbPath, string profileFolder)
        {
            this.dbPath = ProjectPaths.Inside(dbPath);
            this.profileFolder = ProjectPaths.Inside(profileFolder);
        }

        public static IList<string> InstalledPrinters()
        {
            var list = new List<string>();
            try
            {
                foreach (string name in PrinterSettings.InstalledPrinters)
                    if (!string.IsNullOrWhiteSpace(name)) list.Add(name);
            }
            catch { }
            list.Sort(delegate (string a, string b)
            {
                bool aXp = IsThermalName(a), bXp = IsThermalName(b);
                if (aXp != bXp) return aXp ? -1 : 1;
                return StringComparer.OrdinalIgnoreCase.Compare(a, b);
            });
            return list;
        }

        public static string SuggestThermalPrinter()
        {
            foreach (string p in InstalledPrinters())
                if (IsThermalName(p)) return p;
            return "";
        }

        static bool IsThermalName(string name)
        {
            string u = (name ?? "").ToUpperInvariant();
            return u.Contains("XP-80") || u.Contains("XP80") || u.Contains("XPRINTER") || u.Contains("POS-80") || u.Contains("POS80") || u.Contains("THERMAL");
        }

        public PrinterConfig Load()
        {
            using (var db = new Db(dbPath, true, false))
            {
                if (db.ScalarLong("SELECT count(*) FROM sqlite_master WHERE name='printer_settings'") == 0)
                    return new PrinterConfig();
                using (var r = db.Query("SELECT enabled,mode,printer_name,header_line1,header_line2,footer_line,paper_columns,auto_print,auto_cut,open_drawer_on_cash,revision FROM printer_settings WHERE id=1"))
                {
                    if (!r.Row()) return new PrinterConfig();
                    return new PrinterConfig
                    {
                        Enabled = r.Long(0) == 1,
                        Mode = r.Text(1),
                        PrinterName = r.Text(2),
                        HeaderLine1 = r.Text(3),
                        HeaderLine2 = r.Text(4),
                        FooterLine = r.Text(5),
                        PaperColumns = (int)r.Long(6),
                        AutoPrint = r.Long(7) == 1,
                        AutoCut = r.Long(8) == 1,
                        OpenDrawerOnCash = r.Long(9) == 1,
                        Revision = r.Long(10)
                    };
                }
            }
        }

        public PrinterConfig Save(PrinterConfig config)
        {
            if (config == null) throw new ArgumentNullException("config");
            config.NormalizeAndValidate();
            using (var db = new Db(dbPath, false, false))
            {
                db.Durable();
                db.Exec("BEGIN IMMEDIATE");
                try
                {
                    DondeMonin.Alfa07.Admin.Access.Demand(db, dbPath, "ADMIN");
                    db.Exec("UPDATE printer_settings SET enabled=?,mode=?,printer_name=?,header_line1=?,header_line2=?,footer_line=?,paper_columns=?,auto_print=?,auto_cut=?,open_drawer_on_cash=?,revision=revision+1 WHERE id=1",
                        config.Enabled ? 1L : 0L, config.Mode, config.PrinterName, config.HeaderLine1, config.HeaderLine2,
                        config.FooterLine, (long)config.PaperColumns, config.AutoPrint ? 1L : 0L, config.AutoCut ? 1L : 0L,
                        config.OpenDrawerOnCash ? 1L : 0L);
                    DondeMonin.Alfa07.Admin.Access.Audit(db, dbPath, "PRINTER_CONFIG", config.Mode + ":" + (config.Enabled ? "ON" : "OFF") + ":" + config.PrinterName);
                    db.Exec("COMMIT");
                }
                catch { try { db.Exec("ROLLBACK"); } catch { } throw; }
            }
            return Load();
        }

        public PrintResult PrintSale(SaleRequest sale, string truckLabel, string operatorName, bool isReprint)
        {
            var cfg = Load();
            var data = ReceiptData.FromSale(sale, truckLabel, operatorName, isReprint);
            return ExecutePrint(data, cfg, false);
        }

        public PrintResult PrintTestTicket(string truckLabel, PrinterConfig overrideConfig)
        {
            var cfg = overrideConfig ?? Load();
            cfg.NormalizeAndValidate();
            var data = ReceiptData.SampleTest(truckLabel);
            return ExecutePrint(data, cfg, true);
        }

        public PrintResult ExecutePrint(ReceiptData data, PrinterConfig cfg, bool allowWhenDisabled)
        {
            string preview = ReceiptFormatter.FormatText(data, cfg);
            byte[] escpos = ReceiptFormatter.BuildEscPos(data, cfg);

            if (!cfg.Enabled && !allowWhenDisabled)
            {
                return new PrintResult
                {
                    Success = false,
                    Mode = cfg.Mode,
                    Target = cfg.PrinterName,
                    Message = "Impresion desactivada en Configuracion.",
                    TextPreview = preview,
                    ByteCount = escpos.Length
                };
            }

            if (cfg.Mode == "FILE_PREVIEW")
            {
                string folder = ProjectPaths.Inside(Path.Combine(profileFolder, "Comprobantes"));
                Directory.CreateDirectory(folder);
                string stem = "ticket-" + DateTime.UtcNow.ToString("yyyyMMddHHmmss", CultureInfo.InvariantCulture) + "-" + data.ShortTicketNumber + "-" + Guid.NewGuid().ToString("N").Substring(0, 6);
                string txtPath = ProjectPaths.Inside(Path.Combine(folder, stem + ".txt"));
                string binPath = ProjectPaths.Inside(Path.Combine(folder, stem + ".escpos.bin"));
                WriteAtomic(txtPath, new UTF8Encoding(true).GetBytes(preview));
                WriteAtomic(binPath, escpos);
                return new PrintResult
                {
                    Success = true,
                    Mode = cfg.Mode,
                    Target = txtPath,
                    ArtifactPath = txtPath,
                    Message = "Comprobante guardado en " + Path.GetFileName(txtPath) + " (" + escpos.Length + " bytes ESC/POS).",
                    TextPreview = preview,
                    ByteCount = escpos.Length
                };
            }

            if (cfg.Mode == "ESC_POS_RAW")
            {
                RawPrinterWin32.SendBytes(cfg.PrinterName, escpos, "DONDE MONIN #" + data.ShortTicketNumber);
                return new PrintResult
                {
                    Success = true,
                    Mode = cfg.Mode,
                    Target = cfg.PrinterName,
                    Message = "Comprobante enviado (ESC/POS RAW) a " + cfg.PrinterName + ".",
                    TextPreview = preview,
                    ByteCount = escpos.Length
                };
            }

            if (cfg.Mode == "WINDOWS_GDI")
            {
                PrintGdi(cfg.PrinterName, preview, cfg.PaperColumns, "DONDE MONIN #" + data.ShortTicketNumber);
                return new PrintResult
                {
                    Success = true,
                    Mode = cfg.Mode,
                    Target = cfg.PrinterName,
                    Message = "Comprobante enviado (Windows GDI) a " + cfg.PrinterName + ".",
                    TextPreview = preview,
                    ByteCount = escpos.Length
                };
            }

            throw new InvalidOperationException("Modo de impresora no soportado: " + cfg.Mode);
        }

        static void WriteAtomic(string destination, byte[] bytes)
        {
            string temp = ProjectPaths.Inside(destination + "." + Guid.NewGuid().ToString("N") + ".tmp");
            using (var fs = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None, 4096, FileOptions.WriteThrough))
            {
                fs.Write(bytes, 0, bytes.Length);
                fs.Flush(true);
            }
            File.Move(temp, destination);
        }

        static void PrintGdi(string printerName, string text, int cols, string docName)
        {
            using (var doc = new PrintDocument())
            {
                doc.DocumentName = docName;
                doc.PrinterSettings.PrinterName = printerName;
                if (!doc.PrinterSettings.IsValid)
                    throw new IOException("Impresora Windows no valida o no instalada: " + printerName);
                doc.PrintController = new StandardPrintController();
                string[] lines = text.Replace("\r\n", "\n").Split('\n');
                int currentLine = 0;
                doc.PrintPage += delegate (object sender, PrintPageEventArgs e)
                {
                    float fontSize = cols == 32 ? 8.0f : 8.5f;
                    using (var font = new Font("Consolas", fontSize, FontStyle.Regular))
                    {
                        float y = 8f;
                        float lineHeight = font.GetHeight(e.Graphics) + 1f;
                        float maxY = e.PageBounds.Height - 16f;
                        while (currentLine < lines.Length)
                        {
                            if (y + lineHeight > maxY && currentLine > 0)
                            {
                                e.HasMorePages = true;
                                return;
                            }
                            e.Graphics.DrawString(lines[currentLine], font, Brushes.Black, 6f, y);
                            y += lineHeight;
                            currentLine++;
                        }
                        e.HasMorePages = false;
                    }
                };
                doc.Print();
            }
        }
    }
}
