using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;

namespace CapaDatos
{
    // Backup and restore of the database in use. Every path is read and written by the
    // SQL Server service, on the server machine.
    public class CD_Respaldo
    {
        public string NombreBaseDatos => new SqlConnectionStringBuilder(Conexion.cadena).InitialCatalog;

        // Empty when the server does not tell: a bare file name then goes to that same folder
        public string CarpetaPredeterminada()
        {
            DataTable table = Query(
                "DECLARE @folder nvarchar(512); " +
                "EXEC master.dbo.xp_instance_regread N'HKEY_LOCAL_MACHINE', " +
                "N'Software\\Microsoft\\MSSQLServer\\MSSQLServer', N'BackupDirectory', @folder OUTPUT; " +
                "SELECT @folder;");

            return table.Rows.Count == 0 ? string.Empty : Convert.ToString(table.Rows[0][0]);
        }

        // Newest first, as recorded by this server
        public List<string> RespaldosRecientes()
        {
            DataTable table = Query(
                "SELECT TOP 15 f.physical_device_name " +
                "FROM msdb.dbo.backupset b " +
                "JOIN msdb.dbo.backupmediafamily f ON f.media_set_id = b.media_set_id " +
                "WHERE b.database_name = @database AND b.type = 'D' AND f.device_type = 2 " +
                "GROUP BY f.physical_device_name ORDER BY MAX(b.backup_finish_date) DESC;",
                new SqlParameter("@database", NombreBaseDatos));

            List<string> files = new List<string>();
            foreach (DataRow row in table.Rows)
                files.Add(Convert.ToString(row[0]));

            return files;
        }

        // COPY_ONLY leaves any backup plan of the server untouched
        public void Respaldar(string path)
        {
            Execute("BACKUP DATABASE " + Quoted(NombreBaseDatos) +
                    " TO DISK = @path WITH COPY_ONLY, INIT, CHECKSUM;",
                    new SqlParameter("@path", path));
        }

        public DataTable Encabezado(string path)
        {
            return Query("RESTORE HEADERONLY FROM DISK = @path;", new SqlParameter("@path", path));
        }

        // Throws when the backup cannot be restored
        public void Verificar(string path, int position)
        {
            Execute("RESTORE VERIFYONLY FROM DISK = @path WITH FILE = @position;",
                    new SqlParameter("@path", path), new SqlParameter("@position", position));
        }

        // Replaces the database. Other sessions are disconnected, and the database is
        // returned to multi user mode whatever happens.
        public void Restaurar(string path, int position)
        {
            string name = NombreBaseDatos;
            List<SqlParameter> parameters = new List<SqlParameter>
            {
                new SqlParameter("@path", path),
                new SqlParameter("@position", position)
            };
            string moves = Moves(path, position, parameters);

            SqlConnection.ClearAllPools();
            try
            {
                using (SqlConnection connection = Open())
                {
                    // A database left half restored does not accept ALTER, and RESTORE replaces it anyway
                    if (IsOnline(name))
                        Execute(connection, "ALTER DATABASE " + Quoted(name) + " SET SINGLE_USER WITH ROLLBACK IMMEDIATE;");

                    // Same session as the ALTER, so nobody else can take the single connection
                    Execute(connection, "RESTORE DATABASE " + Quoted(name) +
                                        " FROM DISK = @path WITH FILE = @position, REPLACE, RECOVERY" + moves + ";",
                            parameters.ToArray());
                }
            }
            finally
            {
                MultiUser(name);
                SqlConnection.ClearAllPools();
            }
        }

        // True when the database is open to everyone and holds the tables of this system
        public bool EstaUtilizable()
        {
            string name = NombreBaseDatos;
            if (!IsOnline(name))
                return false;

            // The checks after the base tables are markers of patches 001-008: an older backup
            // restores without errors but the application cannot work on it.
            string catalog = Quoted(name);
            DataTable table = Query(
                "SELECT CASE WHEN " +
                "(SELECT COUNT(*) FROM " + catalog + ".sys.tables WHERE name IN " +
                "('USUARIO', 'ROL', 'PERMISO', 'NEGOCIO', 'PRODUCTO', 'VENTA', 'COMPRA', 'PAGO', 'CORRELATIVO_VENTA', 'CIERRE_CAJA')) = 10 " +
                "AND (SELECT COUNT(*) FROM " + catalog + ".sys.procedures WHERE name IN " +
                "('sp_ReportePago', 'usp_AnularVenta', 'usp_RegistrarCierreCaja', 'usp_AnularCompra', 'usp_CambiarPrecioVenta')) = 5 " +
                "AND (SELECT COUNT(*) FROM " + catalog + ".sys.columns c JOIN " + catalog + ".sys.tables t " +
                "ON t.object_id = c.object_id WHERE (t.name = 'PAGO' AND c.name = 'NumeroTransaccion') " +
                "OR (t.name = 'NEGOCIO' AND c.name = 'ImagenQR') " +
                "OR (t.name = 'VENTA' AND c.name IN ('Anulada', 'IdCierre')) " +
                "OR (t.name = 'COMPRA' AND c.name = 'Anulada')) = 5 " +
                "AND (SELECT COUNT(*) FROM " + catalog + ".sys.parameters a JOIN " + catalog + ".sys.procedures p " +
                "ON p.object_id = a.object_id WHERE a.name = '@IdUsuarioActual' " +
                "AND p.name IN ('SP_ELIMINARUSUARIO', 'SP_ELIMINARPERMISO', 'SP_EDITARUSUARIO', 'SP_EDITARPERMISO')) = 4 " +
                "THEN 1 ELSE 0 END;");

            return Convert.ToInt32(table.Rows[0][0]) == 1;
        }

        // A failure here must not hide the error of the restore itself
        private static void MultiUser(string name)
        {
            try
            {
                if (IsOnline(name))
                    Execute("ALTER DATABASE " + Quoted(name) + " SET MULTI_USER WITH ROLLBACK IMMEDIATE;");
            }
            catch (SqlException ex)
            {
                System.Diagnostics.Trace.TraceError("Database not returned to multi user mode: " + ex.Message);
            }
        }

        private static bool IsOnline(string name)
        {
            return Query("SELECT 1 FROM sys.databases WHERE name = @database AND state_desc = 'ONLINE';",
                         new SqlParameter("@database", name)).Rows.Count > 0;
        }

        // A backup from another PC carries that PC's file paths: each file is placed
        // where the current database keeps the equivalent one
        private string Moves(string path, int position, List<SqlParameter> parameters)
        {
            DataTable current = Query(
                "SELECT type_desc, physical_name FROM sys.master_files " +
                "WHERE database_id = DB_ID(@database) ORDER BY file_id;",
                new SqlParameter("@database", NombreBaseDatos));

            if (current.Rows.Count == 0)
                return string.Empty;

            DataTable files = Query("RESTORE FILELISTONLY FROM DISK = @path WITH FILE = @position;",
                                    new SqlParameter("@path", path), new SqlParameter("@position", position));

            Queue<string> data = new Queue<string>();
            Queue<string> log = new Queue<string>();
            foreach (DataRow row in current.Rows)
                (Convert.ToString(row["type_desc"]) == "LOG" ? log : data).Enqueue(Convert.ToString(row["physical_name"]));

            string first = Convert.ToString(current.Rows[0]["physical_name"]);
            string folder = first.Substring(0, first.LastIndexOf('\\') + 1);

            string moves = string.Empty;
            for (int i = 0; i < files.Rows.Count; i++)
            {
                bool isLog = Convert.ToString(files.Rows[i]["Type"]) == "L";
                Queue<string> available = isLog ? log : data;
                string logical = Convert.ToString(files.Rows[i]["LogicalName"]);
                string target = available.Count > 0
                    ? available.Dequeue()
                    : folder + NombreBaseDatos + "_" + i + (isLog ? ".ldf" : ".ndf");

                moves += ", MOVE @logical" + i + " TO @target" + i;
                parameters.Add(new SqlParameter("@logical" + i, logical));
                parameters.Add(new SqlParameter("@target" + i, target));
            }

            return moves;
        }

        private static string Quoted(string name)
        {
            return "[" + name.Replace("]", "]]") + "]";
        }

        // Connected to master and not pooled: a restore needs the database free
        private static SqlConnection Open()
        {
            SqlConnectionStringBuilder builder = new SqlConnectionStringBuilder(Conexion.cadena)
            {
                InitialCatalog = "master",
                Pooling = false
            };

            SqlConnection connection = new SqlConnection(builder.ConnectionString);
            try
            {
                connection.Open();
                return connection;
            }
            catch
            {
                connection.Dispose();
                throw;
            }
        }

        // No timeout: large databases take longer than the default 30 seconds
        private static SqlCommand Command(SqlConnection connection, string sql, SqlParameter[] parameters)
        {
            SqlCommand command = new SqlCommand(sql, connection) { CommandTimeout = 0 };
            foreach (SqlParameter parameter in parameters)
                command.Parameters.Add((SqlParameter)((ICloneable)parameter).Clone());

            return command;
        }

        private static void Execute(string sql, params SqlParameter[] parameters)
        {
            using (SqlConnection connection = Open())
                Execute(connection, sql, parameters);
        }

        private static void Execute(SqlConnection connection, string sql, params SqlParameter[] parameters)
        {
            using (SqlCommand command = Command(connection, sql, parameters))
                command.ExecuteNonQuery();
        }

        private static DataTable Query(string sql, params SqlParameter[] parameters)
        {
            using (SqlConnection connection = Open())
            using (SqlCommand command = Command(connection, sql, parameters))
            using (SqlDataAdapter adapter = new SqlDataAdapter(command))
            {
                DataTable table = new DataTable();
                adapter.Fill(table);
                return table;
            }
        }
    }
}
