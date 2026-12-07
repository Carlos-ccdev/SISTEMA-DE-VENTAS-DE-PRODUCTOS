using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data.SqlClient;
using System.IO;

namespace CapaDatos
{
    // The connection string saved on this machine wins over the one shipped in App.config.
    public class Conexion
    {
        private const string FallbackConnection =
            @"Data Source=.\SQLEXPRESS;Initial Catalog=DBSISTEMA;Integrated Security=True;Encrypt=True;TrustServerCertificate=True";

        private const string FileName = "connection.txt";

        // ProgramData is shared by every Windows user of the PC. A user who cannot overwrite a file
        // created by somebody else keeps their own copy in AppData, which then takes precedence.
        private static readonly string SharedFile = SettingsFile(Environment.SpecialFolder.CommonApplicationData);
        private static readonly string UserFile = SettingsFile(Environment.SpecialFolder.LocalApplicationData);

        // Declared after the paths it reads: static fields are initialized in order
        public static string cadena = ReadSaved() ?? Default;

        public static string Default
        {
            get
            {
                ConnectionStringSettings settings = ConfigurationManager.ConnectionStrings["cadena_conexion"];
                return string.IsNullOrWhiteSpace(settings?.ConnectionString) ? FallbackConnection : settings.ConnectionString;
            }
        }

        public static bool HasSaved => ReadSaved() != null;

        // Throws when the server or the database cannot be opened
        public static void Probar(string connectionString)
        {
            SqlConnectionStringBuilder builder = new SqlConnectionStringBuilder(connectionString)
            {
                ConnectTimeout = 5,
                Pooling = false
            };

            using (SqlConnection connection = new SqlConnection(builder.ConnectionString))
            {
                connection.Open();
            }
        }

        // Patch files the database still lacks, in the order they must run; empty when up to date
        public static List<string> PendingPatches()
        {
            const string query =
                "SELECT CASE WHEN COL_LENGTH('dbo.VENTA', 'Anulada') IS NOT NULL " +
                "AND COL_LENGTH('dbo.VENTA', 'IdCierre') IS NOT NULL " +
                "AND OBJECT_ID('dbo.CIERRE_CAJA', 'U') IS NOT NULL " +
                "AND OBJECT_ID('dbo.usp_AnularVenta', 'P') IS NOT NULL " +
                "AND OBJECT_ID('dbo.usp_RegistrarCierreCaja', 'P') IS NOT NULL THEN 1 ELSE 0 END, " +
                "CASE WHEN COL_LENGTH('dbo.COMPRA', 'Anulada') IS NOT NULL " +
                "AND OBJECT_ID('dbo.usp_AnularCompra', 'P') IS NOT NULL THEN 1 ELSE 0 END, " +
                "CASE WHEN (SELECT COUNT(*) FROM sys.parameters WHERE name = '@IdUsuarioActual' " +
                "AND object_id IN (OBJECT_ID('dbo.SP_ELIMINARUSUARIO'), OBJECT_ID('dbo.SP_ELIMINARPERMISO'))) = 2 " +
                "THEN 1 ELSE 0 END, " +
                "CASE WHEN OBJECT_ID('dbo.usp_CambiarPrecioVenta', 'P') IS NOT NULL " +
                "AND (SELECT COUNT(*) FROM sys.parameters WHERE name = '@IdUsuarioActual' " +
                "AND object_id IN (OBJECT_ID('dbo.SP_EDITARUSUARIO'), OBJECT_ID('dbo.SP_EDITARPERMISO'))) = 2 " +
                "THEN 1 ELSE 0 END";

            List<string> pending = new List<string>();

            using (SqlConnection connection = new SqlConnection(cadena))
            using (SqlCommand command = new SqlCommand(query, connection))
            {
                connection.Open();

                using (SqlDataReader reader = command.ExecuteReader())
                {
                    reader.Read();
                    if (reader.GetInt32(0) == 0)
                        pending.Add("005_void_and_cash_closing.sql");
                    if (reader.GetInt32(1) == 0)
                        pending.Add("006_void_purchase.sql");
                    if (reader.GetInt32(2) == 0)
                        pending.Add("007_delete_protection.sql");
                    if (reader.GetInt32(3) == 0)
                        pending.Add("008_price_and_admin_guard.sql");
                }
            }

            return pending;
        }

        public static void Guardar(string connectionString)
        {
            try
            {
                Write(SharedFile, connectionString);
                // File.Delete throws when the folder does not exist yet
                if (File.Exists(UserFile))
                    File.Delete(UserFile);
            }
            catch (Exception ex) when (ex is UnauthorizedAccessException || ex is IOException)
            {
                Write(UserFile, connectionString);
            }

            cadena = connectionString;
        }

        private static string SettingsFile(Environment.SpecialFolder folder)
        {
            return Path.Combine(Environment.GetFolderPath(folder), "SistemaVentas", FileName);
        }

        private static void Write(string path, string content)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(path, content);
        }

        private static string ReadSaved()
        {
            foreach (string path in new[] { UserFile, SharedFile })
            {
                try
                {
                    if (!File.Exists(path))
                        continue;

                    string content = File.ReadAllText(path).Trim();
                    if (content.Length > 0)
                        return content;
                }
                catch (Exception ex) when (ex is UnauthorizedAccessException || ex is IOException)
                {
                    // An unreadable file counts as not configured
                }
            }

            return null;
        }
    }
}
