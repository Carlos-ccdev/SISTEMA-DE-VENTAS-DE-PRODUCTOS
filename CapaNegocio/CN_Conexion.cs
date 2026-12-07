using System;
using System.Collections.Generic;
using System.Data.SqlClient;

using CapaDatos;

namespace CapaNegocio
{
    public class CN_Conexion
    {
        // Server and database currently in use, for the setup screen
        public void ObtenerDestino(out string server, out string database)
        {
            SqlConnectionStringBuilder builder = Current();
            server = builder.DataSource;
            database = builder.InitialCatalog;
        }

        // True when the application can open its database. With nothing saved on this machine,
        // the local default instance is also tried and remembered if it answers.
        public bool Conectar()
        {
            string message;
            if (TryOpen(Conexion.cadena, out message))
                return true;

            if (Conexion.HasSaved)
                return false;

            SqlConnectionStringBuilder builder = Current();
            builder.DataSource = ".";
            string local = builder.ConnectionString;
            if (!TryOpen(local, out message))
                return false;

            try
            {
                Conexion.Guardar(local);
            }
            catch (Exception ex)
            {
                // Not remembering it only means it is detected again next time
                System.Diagnostics.Trace.TraceWarning("Connection not saved: " + ex.Message);
                Conexion.cadena = local;
            }

            return true;
        }

        public List<string> ParchesPendientes() => Conexion.PendingPatches();

        public bool Probar(string server, string database, out string Mensaje)
        {
            if (string.IsNullOrWhiteSpace(server) || string.IsNullOrWhiteSpace(database))
            {
                Mensaje = "Indique el servidor y la base de datos.";
                return false;
            }

            return TryOpen(Build(server, database), out Mensaje);
        }

        // Saves only a connection that works
        public bool Guardar(string server, string database, out string Mensaje)
        {
            if (!Probar(server, database, out Mensaje))
                return false;

            try
            {
                Conexion.Guardar(Build(server, database));
                return true;
            }
            catch (Exception ex)
            {
                Mensaje = "No se pudo guardar la configuración: " + ex.Message;
                return false;
            }
        }

        // Other settings of the current string (authentication, encryption) are kept
        private static string Build(string server, string database)
        {
            SqlConnectionStringBuilder builder = Current();
            builder.DataSource = server.Trim();
            builder.InitialCatalog = database.Trim();
            return builder.ConnectionString;
        }

        // A damaged saved value is replaced by the default
        private static SqlConnectionStringBuilder Current()
        {
            try
            {
                return new SqlConnectionStringBuilder(Conexion.cadena);
            }
            catch (Exception ex) when (ex is ArgumentException || ex is FormatException || ex is KeyNotFoundException)
            {
                return new SqlConnectionStringBuilder(Conexion.Default);
            }
        }

        private static bool TryOpen(string connectionString, out string Mensaje)
        {
            try
            {
                Conexion.Probar(connectionString);
                Mensaje = string.Empty;
                return true;
            }
            catch (Exception ex)
            {
                Mensaje = ex.Message;
                return false;
            }
        }
    }
}
