using System;
using System.IO;
using DondeMonin.Alfa090.Printing;
class VerifyPrinter {
    static int Main(string[] args) {
        string profile = args[0];
        string printerName = args[1];
        string db = Path.Combine(profile, "alfa01.sqlite");
        var svc = new PrinterService(db, profile);
        var cfg = new PrinterConfig {
            Enabled = true, Mode = "ESC_POS_RAW", PrinterName = printerName,
            HeaderLine1 = "DONDE MONIN", HeaderLine2 = "COMPROBANTE INTERNO - LABORATORIO",
            FooterLine = "Gracias por su compra!", PaperColumns = 48,
            AutoPrint = true, AutoCut = true, OpenDrawerOnCash = false
        };
        var saved = svc.Save(cfg);
        Console.WriteLine("SAVED_REV=" + saved.Revision + " ENABLED=" + saved.Enabled + " MODE=" + saved.Mode + " PRINTER=" + saved.PrinterName);
        var res = svc.PrintTestTicket("Ficticio", null);
        Console.WriteLine("PRINT_SUCCESS=" + res.Success);
        Console.WriteLine("PRINT_TARGET=" + res.Target);
        Console.WriteLine("PRINT_BYTES=" + res.ByteCount);
        Console.WriteLine("PRINT_MSG=" + res.Message);
        Console.WriteLine("--- TICKET PREVIEW ---");
        Console.WriteLine(res.TextPreview);
        return res.Success ? 0 : 1;
    }
}
