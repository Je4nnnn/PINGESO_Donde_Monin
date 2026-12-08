using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

[assembly: DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
namespace DondeMonin.Alfa01.Persistence
{
    public sealed class StorageException : Exception
    {
        public int Code { get; private set; }
        public StorageException(int code, string stage) : base("Almacenamiento: " + stage + " (SQLite " + code + ")") { Code = code; }
    }
    // Adaptador original minimo. winsqlite3 exporta StdCall, no Cdecl.
    internal static class Native
    {
        const string Dll = "winsqlite3.dll";
        [DllImport(Dll, CallingConvention=CallingConvention.StdCall)] internal static extern IntPtr sqlite3_libversion();
        [DllImport(Dll, CallingConvention=CallingConvention.StdCall)] internal static extern int sqlite3_libversion_number();
        [DllImport(Dll, CallingConvention=CallingConvention.StdCall)] internal static extern int sqlite3_open_v2(byte[] name, out IntPtr db, int flags, IntPtr vfs);
        [DllImport(Dll, CallingConvention=CallingConvention.StdCall)] internal static extern int sqlite3_close_v2(IntPtr db);
        [DllImport(Dll, CallingConvention=CallingConvention.StdCall)] internal static extern int sqlite3_busy_timeout(IntPtr db, int ms);
        [DllImport(Dll, CallingConvention=CallingConvention.StdCall)] internal static extern int sqlite3_prepare_v2(IntPtr db, byte[] sql, int length, out IntPtr stmt, out IntPtr tail);
        [DllImport(Dll, CallingConvention=CallingConvention.StdCall)] internal static extern int sqlite3_step(IntPtr stmt);
        [DllImport(Dll, CallingConvention=CallingConvention.StdCall)] internal static extern int sqlite3_finalize(IntPtr stmt);
        [DllImport(Dll, CallingConvention=CallingConvention.StdCall)] internal static extern int sqlite3_bind_null(IntPtr stmt, int index);
        [DllImport(Dll, CallingConvention=CallingConvention.StdCall)] internal static extern int sqlite3_column_type(IntPtr stmt, int col);
        [DllImport(Dll, CallingConvention=CallingConvention.StdCall)] internal static extern int sqlite3_bind_int64(IntPtr stmt, int index, long value);
        [DllImport(Dll, CallingConvention=CallingConvention.StdCall)] internal static extern int sqlite3_bind_text(IntPtr stmt, int index, byte[] value, int size, IntPtr destructor);
        [DllImport(Dll, CallingConvention=CallingConvention.StdCall)] internal static extern long sqlite3_column_int64(IntPtr stmt, int col);
        [DllImport(Dll, CallingConvention=CallingConvention.StdCall)] internal static extern IntPtr sqlite3_column_text(IntPtr stmt, int col);
        [DllImport(Dll, CallingConvention=CallingConvention.StdCall)] internal static extern int sqlite3_column_bytes(IntPtr stmt, int col);
        [DllImport(Dll, CallingConvention=CallingConvention.StdCall)] internal static extern IntPtr sqlite3_backup_init(IntPtr dest, byte[] destName, IntPtr source, byte[] sourceName);
        [DllImport(Dll, CallingConvention=CallingConvention.StdCall)] internal static extern int sqlite3_backup_step(IntPtr backup, int pages);
        [DllImport(Dll, CallingConvention=CallingConvention.StdCall)] internal static extern int sqlite3_backup_finish(IntPtr backup);
        internal static byte[] Utf8(string value) { return Encoding.UTF8.GetBytes(value + "\0"); }
        internal static string Text(IntPtr ptr, int bytes)
        {
            if (ptr == IntPtr.Zero) return "";
            byte[] data = new byte[bytes]; Marshal.Copy(ptr, data, 0, bytes); return Encoding.UTF8.GetString(data);
        }
        internal static void Check(int code, string stage) { if (code != 0) throw new StorageException(code, stage); }
    }
    internal sealed class Db : IDisposable
    {
        internal IntPtr Handle { get; private set; }
        internal Db(string path, bool readOnly, bool create)
        {
            IntPtr handle;
            int rc = Native.sqlite3_open_v2(Native.Utf8(path), out handle, (readOnly ? 1 : 2 | (create ? 4 : 0)) | 65536, IntPtr.Zero);
            Handle = handle;
            if (rc != 0) { if (handle != IntPtr.Zero) Native.sqlite3_close_v2(handle); Handle=IntPtr.Zero; throw new StorageException(rc, "abrir"); }
            try { Native.Check(Native.sqlite3_busy_timeout(Handle, 1500), "timeout"); Exec("PRAGMA foreign_keys=ON"); }
            catch { Dispose(); throw; }
        }
        internal void Durable()
        {
            Exec("PRAGMA synchronous=EXTRA"); Exec("PRAGMA temp_store=MEMORY"); Exec("PRAGMA cache_size=-2048");
            if (ScalarLong("PRAGMA synchronous") != 3 || ScalarLong("PRAGMA foreign_keys") != 1 || ScalarText("PRAGMA journal_mode") != "delete")
                throw new StorageException(-1, "pragmas de seguridad no disponibles");
        }
        internal Statement Query(string sql, params object[] args) { return new Statement(this, sql, args); }
        internal void Exec(string sql, params object[] args)
        { using (Statement stmt=Query(sql,args)) { if (stmt.Row()) throw new StorageException(-1,"se esperaba comando sin filas"); } }
        internal long ScalarLong(string sql, params object[] args)
        { using (Statement stmt=Query(sql,args)) { if (!stmt.Row()) throw new StorageException(-1,"falta escalar"); return stmt.Long(0); } }
        internal string ScalarText(string sql, params object[] args)
        { using (Statement stmt=Query(sql,args)) { if (!stmt.Row()) throw new StorageException(-1,"falta texto"); return stmt.Text(0); } }
        public void Dispose() { if (Handle!=IntPtr.Zero) { Native.sqlite3_close_v2(Handle); Handle=IntPtr.Zero; } }
    }
    internal sealed class Statement : IDisposable
    {
        IntPtr handle;
        internal Statement(Db db, string sql, object[] args)
        {
            IntPtr tail;
            int rc=Native.sqlite3_prepare_v2(db.Handle,Native.Utf8(sql),-1,out handle,out tail);
            if (rc!=0) { Dispose(); throw new StorageException(rc,"preparar"); }
            try
            {
                for(int i=0;i<args.Length;i++)
                {
                    if(args[i]==null || args[i]==DBNull.Value) rc=Native.sqlite3_bind_null(handle,i+1);
                    else if(args[i] is string) { byte[] bytes=Native.Utf8((string)args[i]); rc=Native.sqlite3_bind_text(handle,i+1,bytes,bytes.Length-1,new IntPtr(-1)); }
                    else if(args[i] is long || args[i] is int) rc=Native.sqlite3_bind_int64(handle,i+1,Convert.ToInt64(args[i]));
                    else throw new ArgumentException("Tipo de parametro no permitido");
                    Native.Check(rc,"parametro");
                }
            }
            catch { Dispose(); throw; }
        }
        internal bool Row() { int rc=Native.sqlite3_step(handle); if(rc==100)return true; if(rc==101)return false; throw new StorageException(rc,"ejecutar"); }
        internal bool IsNull(int col) { return Native.sqlite3_column_type(handle,col)==5; }
        internal long Long(int col) { return Native.sqlite3_column_int64(handle,col); }
        internal string Text(int col) { return Native.Text(Native.sqlite3_column_text(handle,col),Native.sqlite3_column_bytes(handle,col)); }
        public void Dispose() { if(handle!=IntPtr.Zero) { Native.sqlite3_finalize(handle); handle=IntPtr.Zero; } }
    }
}
