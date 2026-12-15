using System;
using System.Runtime.InteropServices;

namespace TeleArchiveNative
{
    internal static class SqliteNative
    {
        internal const int Ok = 0;
        internal const int Row = 100;
        internal const int Done = 101;
        internal static readonly IntPtr Transient = new IntPtr(-1);

        [DllImport("winsqlite3.dll", CallingConvention = CallingConvention.Cdecl)]
        internal static extern int sqlite3_open16([MarshalAs(UnmanagedType.LPWStr)] string filename, out IntPtr database);

        [DllImport("winsqlite3.dll", CallingConvention = CallingConvention.Cdecl)]
        internal static extern int sqlite3_close(IntPtr database);

        [DllImport("winsqlite3.dll", CallingConvention = CallingConvention.Cdecl)]
        internal static extern int sqlite3_busy_timeout(IntPtr database, int milliseconds);

        [DllImport("winsqlite3.dll", CallingConvention = CallingConvention.Cdecl)]
        internal static extern IntPtr sqlite3_errmsg16(IntPtr database);

        [DllImport("winsqlite3.dll", CallingConvention = CallingConvention.Cdecl)]
        internal static extern int sqlite3_exec(IntPtr database, [MarshalAs(UnmanagedType.LPStr)] string sql, IntPtr callback, IntPtr context, out IntPtr error);

        [DllImport("winsqlite3.dll", CallingConvention = CallingConvention.Cdecl)]
        internal static extern void sqlite3_free(IntPtr pointer);

        [DllImport("winsqlite3.dll", CallingConvention = CallingConvention.Cdecl)]
        internal static extern int sqlite3_prepare16_v2(IntPtr database, [MarshalAs(UnmanagedType.LPWStr)] string sql, int bytes, out IntPtr statement, IntPtr tail);

        [DllImport("winsqlite3.dll", CallingConvention = CallingConvention.Cdecl)]
        internal static extern int sqlite3_step(IntPtr statement);

        [DllImport("winsqlite3.dll", CallingConvention = CallingConvention.Cdecl)]
        internal static extern int sqlite3_finalize(IntPtr statement);

        [DllImport("winsqlite3.dll", CallingConvention = CallingConvention.Cdecl)]
        internal static extern int sqlite3_reset(IntPtr statement);

        [DllImport("winsqlite3.dll", CallingConvention = CallingConvention.Cdecl)]
        internal static extern int sqlite3_clear_bindings(IntPtr statement);

        [DllImport("winsqlite3.dll", CallingConvention = CallingConvention.Cdecl)]
        internal static extern int sqlite3_bind_null(IntPtr statement, int index);

        [DllImport("winsqlite3.dll", CallingConvention = CallingConvention.Cdecl)]
        internal static extern int sqlite3_bind_int(IntPtr statement, int index, int value);

        [DllImport("winsqlite3.dll", CallingConvention = CallingConvention.Cdecl)]
        internal static extern int sqlite3_bind_int64(IntPtr statement, int index, long value);

        [DllImport("winsqlite3.dll", CallingConvention = CallingConvention.Cdecl)]
        internal static extern int sqlite3_bind_text16(IntPtr statement, int index, [MarshalAs(UnmanagedType.LPWStr)] string value, int bytes, IntPtr destructor);

        [DllImport("winsqlite3.dll", CallingConvention = CallingConvention.Cdecl)]
        internal static extern long sqlite3_column_int64(IntPtr statement, int column);

        [DllImport("winsqlite3.dll", CallingConvention = CallingConvention.Cdecl)]
        internal static extern int sqlite3_column_int(IntPtr statement, int column);

        [DllImport("winsqlite3.dll", CallingConvention = CallingConvention.Cdecl)]
        internal static extern IntPtr sqlite3_column_text16(IntPtr statement, int column);

        [DllImport("winsqlite3.dll", CallingConvention = CallingConvention.Cdecl)]
        internal static extern long sqlite3_last_insert_rowid(IntPtr database);
    }

    public sealed class SqliteDatabase : IDisposable
    {
        private IntPtr _handle;

        public SqliteDatabase(string path)
        {
            int result = SqliteNative.sqlite3_open16(path, out _handle);
            if (result != SqliteNative.Ok || _handle == IntPtr.Zero)
                throw new InvalidOperationException("Не удалось открыть локальную базу SQLite (код " + result + ").");
            SqliteNative.sqlite3_busy_timeout(_handle, 5000);
        }

        internal IntPtr Handle { get { return _handle; } }

        public void Execute(string sql)
        {
            IntPtr error;
            int result = SqliteNative.sqlite3_exec(_handle, sql, IntPtr.Zero, IntPtr.Zero, out error);
            if (error != IntPtr.Zero) SqliteNative.sqlite3_free(error);
            if (result != SqliteNative.Ok) ThrowError("Ошибка выполнения SQL");
        }

        public SqliteStatement Prepare(string sql)
        {
            IntPtr statement;
            int result = SqliteNative.sqlite3_prepare16_v2(_handle, sql, -1, out statement, IntPtr.Zero);
            if (result != SqliteNative.Ok || statement == IntPtr.Zero) ThrowError("Ошибка подготовки SQL");
            return new SqliteStatement(this, statement);
        }

        public long LastInsertRowId
        {
            get { return SqliteNative.sqlite3_last_insert_rowid(_handle); }
        }

        internal void ThrowError(string prefix)
        {
            string message = "Неизвестная ошибка SQLite";
            IntPtr pointer = SqliteNative.sqlite3_errmsg16(_handle);
            if (pointer != IntPtr.Zero) message = Marshal.PtrToStringUni(pointer);
            throw new InvalidOperationException(prefix + ": " + message);
        }

        public void Dispose()
        {
            if (_handle == IntPtr.Zero) return;
            SqliteNative.sqlite3_close(_handle);
            _handle = IntPtr.Zero;
        }
    }

    public sealed class SqliteStatement : IDisposable
    {
        private SqliteDatabase _database;
        private IntPtr _handle;

        internal SqliteStatement(SqliteDatabase database, IntPtr handle)
        {
            _database = database;
            _handle = handle;
        }

        public void Bind(int index, string value)
        {
            int result = value == null
                ? SqliteNative.sqlite3_bind_null(_handle, index)
                : SqliteNative.sqlite3_bind_text16(_handle, index, value, -1, SqliteNative.Transient);
            if (result != SqliteNative.Ok) _database.ThrowError("Ошибка записи текста");
        }

        public void Bind(int index, long value)
        {
            if (SqliteNative.sqlite3_bind_int64(_handle, index, value) != SqliteNative.Ok)
                _database.ThrowError("Ошибка записи числа");
        }

        public void Bind(int index, int value)
        {
            if (SqliteNative.sqlite3_bind_int(_handle, index, value) != SqliteNative.Ok)
                _database.ThrowError("Ошибка записи числа");
        }

        public bool Read()
        {
            int result = SqliteNative.sqlite3_step(_handle);
            if (result == SqliteNative.Row) return true;
            if (result == SqliteNative.Done) return false;
            _database.ThrowError("Ошибка чтения базы");
            return false;
        }

        public void Execute()
        {
            int result = SqliteNative.sqlite3_step(_handle);
            if (result != SqliteNative.Done) _database.ThrowError("Ошибка изменения базы");
        }

        public long Long(int column)
        {
            return SqliteNative.sqlite3_column_int64(_handle, column);
        }

        public int Int(int column)
        {
            return SqliteNative.sqlite3_column_int(_handle, column);
        }

        public string Text(int column)
        {
            IntPtr pointer = SqliteNative.sqlite3_column_text16(_handle, column);
            return pointer == IntPtr.Zero ? "" : Marshal.PtrToStringUni(pointer);
        }

        public void Reset()
        {
            SqliteNative.sqlite3_reset(_handle);
            SqliteNative.sqlite3_clear_bindings(_handle);
        }

        public void Dispose()
        {
            if (_handle == IntPtr.Zero) return;
            SqliteNative.sqlite3_finalize(_handle);
            _handle = IntPtr.Zero;
        }
    }
}
