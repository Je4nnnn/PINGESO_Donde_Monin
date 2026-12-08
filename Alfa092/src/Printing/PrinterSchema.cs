using System;
using System.IO;
using DondeMonin.Alfa01.Persistence;

namespace DondeMonin.Alfa092.Printing
{
    internal static class PrinterSchema
    {
        internal static void Ensure(Db db)
        {
            db.Exec("BEGIN IMMEDIATE");
            try
            {
                db.Exec("CREATE TABLE IF NOT EXISTS printer_migrations(version INTEGER PRIMARY KEY CHECK(version=1))");
                if (db.ScalarLong("SELECT count(*) FROM printer_migrations") == 0)
                    db.Exec("INSERT INTO printer_migrations VALUES(1)");
                db.Exec("CREATE TABLE IF NOT EXISTS printer_settings(" +
                    "id INTEGER PRIMARY KEY CHECK(id=1)," +
                    "enabled INTEGER NOT NULL CHECK(enabled IN (0,1))," +
                    "mode TEXT NOT NULL CHECK(mode IN ('ESC_POS_RAW','WINDOWS_GDI','FILE_PREVIEW'))," +
                    "printer_name TEXT NOT NULL," +
                    "header_line1 TEXT NOT NULL," +
                    "header_line2 TEXT NOT NULL," +
                    "footer_line TEXT NOT NULL," +
                    "paper_columns INTEGER NOT NULL CHECK(paper_columns IN (32,48))," +
                    "auto_print INTEGER NOT NULL CHECK(auto_print IN (0,1))," +
                    "auto_cut INTEGER NOT NULL CHECK(auto_cut IN (0,1))," +
                    "open_drawer_on_cash INTEGER NOT NULL CHECK(open_drawer_on_cash IN (0,1))," +
                    "revision INTEGER NOT NULL CHECK(revision>=1))");
                if (db.ScalarLong("SELECT count(*) FROM printer_settings") == 0)
                    db.Exec("INSERT INTO printer_settings VALUES(1,0,'ESC_POS_RAW','','DONDE MONIN','COMPROBANTE INTERNO - LABORATORIO','Gracias por su compra!',48,1,1,0,1)");
                Validate(db);
                db.Exec("COMMIT");
            }
            catch { try { db.Exec("ROLLBACK"); } catch { } throw; }
        }

        internal static void Validate(Db db)
        {
            if (db.ScalarLong("SELECT count(*) FROM printer_migrations") != 1 || db.ScalarLong("SELECT version FROM printer_migrations") != 1)
                throw new InvalidDataException("Esquema de impresora incompatible");
            if (db.ScalarLong("SELECT count(*) FROM printer_settings") != 1)
                throw new InvalidDataException("Configuracion de impresora ausente");
        }
    }
}
