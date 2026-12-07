using System.Windows.Forms;

using CapaNegocio;

namespace CapaPresentacion
{
    // Shown when the database cannot be used
    internal sealed class ConnectionSetupDialog : SetupDialog
    {
        private readonly TextBox txtServer;
        private readonly TextBox txtDatabase;

        public ConnectionSetupDialog()
            : base("Configurar conexión",
                   "No se pudo usar la base de datos. Revise que SQL Server esté iniciado e indique dónde está.")
        {
            txtServer = AddField(@"Servidor (por ejemplo .\SQLEXPRESS):");
            txtDatabase = AddField("Base de datos:");

            string server, database;
            new CN_Conexion().ObtenerDestino(out server, out database);
            txtServer.Text = server;
            txtDatabase.Text = database;

            Button test = new Button { Text = "Probar conexión" };
            test.Click += (s, e) => Test();
            Button save = new Button { Text = "Guardar" };
            save.Click += (s, e) => Save();
            AddButtons(test, save);
        }

        private void Test()
        {
            string message;
            Cursor.Current = Cursors.WaitCursor;

            if (new CN_Conexion().Probar(txtServer.Text, txtDatabase.Text, out message))
                MessageBox.Show(this, "Conexión correcta.", "Mensaje", MessageBoxButtons.OK, MessageBoxIcon.Information);
            else
                Warn("No se pudo conectar: " + message);
        }

        private void Save()
        {
            string message;
            Cursor.Current = Cursors.WaitCursor;

            if (new CN_Conexion().Guardar(txtServer.Text, txtDatabase.Text, out message))
                DialogResult = DialogResult.OK;
            else
                Warn("No se pudo conectar: " + message);
        }
    }
}
