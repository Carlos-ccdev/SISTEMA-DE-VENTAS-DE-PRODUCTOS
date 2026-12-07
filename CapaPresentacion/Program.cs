using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

using CapaNegocio;
using CapaPresentacion.Utilidades;

namespace CapaPresentacion
{
    static class Program
    {
        /// <summary>
        /// Punto de entrada principal para la aplicación.
        /// </summary>
        [STAThread]
        static void Main()
        {
            System.Threading.Thread.CurrentThread.CurrentCulture = new System.Globalization.CultureInfo("es-PE");
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            ErrorLog.Register();

            if (PrepareDatabase())
                Application.Run(new Login());
        }

        // Connection and first administrator. False when the user gives up.
        private static bool PrepareDatabase()
        {
            bool connected = new CN_Conexion().Conectar();

            while (true)
            {
                if (!connected)
                {
                    using (ConnectionSetupDialog setup = new ConnectionSetupDialog())
                    {
                        if (setup.ShowDialog() != DialogResult.OK)
                            return false;
                    }
                }

                try
                {
                    bool hasUsers = new CN_Usuario().ExistenUsuarios();

                    List<string> pending = new CN_Conexion().ParchesPendientes();
                    if (pending.Count > 0)
                    {
                        MessageBox.Show("La base de datos no está actualizada para esta versión del sistema.\n\n" +
                            "Haga un respaldo, ejecute sobre la base de datos, en este orden:\n\n" +
                            string.Join("\n", pending) + "\n\ny vuelva a abrir el sistema.","Actualización pendiente", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return false;
                    }

                    if (hasUsers)
                        return true;

                    break;
                }
                catch (Exception ex)
                {
                    ErrorLog.Report("No se pudo leer la base de datos. Verifique que esté instalada.", ex);
                    connected = false;
                }
            }

            using (FirstAdminDialog admin = new FirstAdminDialog())
            {
                return admin.ShowDialog() == DialogResult.OK;
            }
        }
    }
}
