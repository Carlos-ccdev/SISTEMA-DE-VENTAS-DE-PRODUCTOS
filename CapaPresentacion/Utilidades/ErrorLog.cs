using System;
using System.IO;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace CapaPresentacion.Utilidades
{
    // Local error log and the message shown for errors nobody handled
    internal static class ErrorLog
    {
        private const long MaxBytes = 1024 * 1024;

        public static readonly string FilePath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SistemaVentas", "errors.log");

        // Connection string credentials must never reach the file
        private static readonly Regex Secrets = new Regex(
            @"\b(password|pwd|user id|uid)\s*=\s*(""[^""]*""|'[^']*'|[^;\r\n]*)", RegexOptions.IgnoreCase);

        // Must run before the first window is created
        public static void Register()
        {
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += (s, e) =>
                Report("Ocurrió un error inesperado. Revise si la última operación se completó.", e.Exception);
            AppDomain.CurrentDomain.UnhandledException += (s, e) =>
                Report("Ocurrió un error grave y el sistema debe cerrarse.", e.ExceptionObject as Exception);
        }

        public static void Report(string message, Exception exception)
        {
            string detail = Write(exception)
                ? "El detalle quedó registrado en:\n" + FilePath
                : "No se pudo registrar el detalle del error.";

            MessageBox.Show(message + "\n\n" + detail, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }

        private static bool Write(Exception exception)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(FilePath));

                // One previous file is kept, so the log cannot grow without limit
                FileInfo file = new FileInfo(FilePath);
                if (file.Exists && file.Length > MaxBytes)
                {
                    File.Copy(FilePath, FilePath + ".old", true);
                    File.Delete(FilePath);
                }

                string text = Secrets.Replace(Convert.ToString(exception), "$1=***");
                File.AppendAllText(FilePath, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " " + text +
                                             Environment.NewLine + Environment.NewLine);
                return true;
            }
            catch (Exception)
            {
                // Logging must not raise a second error while one is being reported
                return false;
            }
        }
    }
}
