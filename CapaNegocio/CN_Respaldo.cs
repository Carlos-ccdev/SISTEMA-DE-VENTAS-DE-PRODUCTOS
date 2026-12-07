using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using System.Text.RegularExpressions;

using CapaDatos;

namespace CapaNegocio
{
    public class CN_Respaldo
    {
        private readonly CD_Respaldo data = new CD_Respaldo();

        // Both lists are conveniences: without them the user types the path
        public string CarpetaPredeterminada()
        {
            try
            {
                return data.CarpetaPredeterminada();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceWarning("Default backup folder unknown: " + ex.Message);
                return string.Empty;
            }
        }

        public List<string> RespaldosRecientes()
        {
            try
            {
                return data.RespaldosRecientes();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceWarning("Backup history unavailable: " + ex.Message);
                return new List<string>();
            }
        }

        public bool Respaldar(string folder, out string Mensaje)
        {
            string path = NewPath(folder, string.Empty);
            try
            {
                data.Respaldar(path);
                Mensaje = "Respaldo creado:\n" + path;
                return true;
            }
            catch (Exception ex)
            {
                Mensaje = "No se pudo crear el respaldo en:\n" + path + "\n\n" + Describe(ex);
                return false;
            }
        }

        // Checks that the file is a complete, readable backup of this system. Changes nothing.
        public bool Validar(string file, out int position, out DateTime date, out string Mensaje)
        {
            position = 0;
            date = DateTime.MinValue;

            if (string.IsNullOrWhiteSpace(file))
            {
                Mensaje = "Indique el archivo de respaldo.";
                return false;
            }

            try
            {
                // A file may hold several backups: the last complete one of this database is used
                DataRow header = data.Encabezado(file.Trim()).Rows.Cast<DataRow>()
                    .Where(row => Convert.ToInt32(row["BackupType"]) == 1 &&
                                  string.Equals(Convert.ToString(row["DatabaseName"]), data.NombreBaseDatos,
                                                StringComparison.OrdinalIgnoreCase))
                    .OrderBy(row => Convert.ToInt32(row["Position"]))
                    .LastOrDefault();

                if (header == null)
                {
                    Mensaje = "El archivo no es un respaldo completo de la base de datos " + data.NombreBaseDatos + ".";
                    return false;
                }

                position = Convert.ToInt32(header["Position"]);
                date = Convert.ToDateTime(header["BackupFinishDate"]);
                data.Verificar(file.Trim(), position);
                Mensaje = string.Empty;
                return true;
            }
            catch (Exception ex)
            {
                Mensaje = "No se pudo validar el respaldo.\n\n" + Describe(ex);
                return false;
            }
        }

        // restartRequired is true when the database changed or can no longer be used
        public bool Restaurar(string file, int position, out bool restartRequired, out string Mensaje)
        {
            restartRequired = false;
            string safety = NewPath(CarpetaPredeterminada(), "_antes_de_restaurar");

            try
            {
                data.Respaldar(safety);
            }
            catch (Exception ex)
            {
                Mensaje = "No se restauró nada, porque no se pudo crear el respaldo de seguridad.\n\n" + Describe(ex);
                return false;
            }

            string failure;
            try
            {
                data.Restaurar(file.Trim(), position);

                if (data.EstaUtilizable())
                {
                    restartRequired = true;
                    Mensaje = "La base de datos se restauró.\n\nEl estado anterior quedó guardado en:\n" + safety;
                    return true;
                }

                failure = "El respaldo no es de este sistema o es de una versión anterior.";
            }
            catch (Exception ex)
            {
                failure = Describe(ex);

                if (IsUsable())
                {
                    Mensaje = "No se pudo restaurar. La base de datos no se modificó.\n\n" + failure;
                    return false;
                }
            }

            restartRequired = true;
            try
            {
                data.Restaurar(safety, 1);
                Mensaje = "No se pudo restaurar. Se recuperó el estado anterior.\n\n" + failure;
            }
            catch (Exception ex)
            {
                Mensaje = "No se pudo restaurar ni recuperar el estado anterior. No siga trabajando y pida soporte.\n\n" +
                          "Respaldo de seguridad:\n" + safety + "\n\n" + failure + "\n" + Describe(ex);
            }

            return false;
        }

        private bool IsUsable()
        {
            try
            {
                return data.EstaUtilizable();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError("Database state unknown: " + ex.Message);
                return false;
            }
        }

        // The folder belongs to the server, so it is joined as text and not checked from here
        private string NewPath(string folder, string suffix)
        {
            string name = data.NombreBaseDatos + suffix + "_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".bak";
            folder = (folder ?? string.Empty).Trim();

            return folder.Length == 0 ? name : folder.TrimEnd('\\') + "\\" + name;
        }

        private static string Describe(Exception exception)
        {
            SqlException sql = exception as SqlException;
            if (sql == null)
                return exception.Message;

            List<SqlError> errors = sql.Errors.Cast<SqlError>().ToList();
            Func<int[], bool> has = numbers => errors.Any(e => numbers.Contains(e.Number));

            // Operating system error 5 is "access denied", in any language
            if (has(new[] { 3201 }) && Regex.IsMatch(sql.Message, @"\b5\s*\("))
                return "Acceso denegado. Los archivos los lee y escribe la cuenta del servicio de SQL Server, " +
                       "no su usuario de Windows. Use la carpeta predeterminada o dé permiso a esa cuenta " +
                       "sobre la carpeta.";

            if (has(new[] { 3201 }))
                return "SQL Server no pudo abrir el archivo. La ruta debe existir en el equipo donde está " +
                       "SQL Server.\n" + sql.Message;

            if (has(new[] { 262, 3110, 5011, 15247 }))
                return "Su usuario no tiene permiso en SQL Server para esta operación.\n" + sql.Message;

            if (has(new[] { 3241, 3242 }))
                return "El archivo no es un respaldo de SQL Server o está dañado.";

            if (has(new[] { 3169 }))
                return "El respaldo proviene de una versión más nueva de SQL Server.";

            return sql.Message;
        }
    }
}
