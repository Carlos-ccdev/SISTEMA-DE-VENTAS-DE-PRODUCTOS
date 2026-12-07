using System;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;

using CapaNegocio;

namespace CapaPresentacion
{
    // Backup and restore, for administrators. Layout panels size everything from the font.
    internal sealed class BackupDialog : Form
    {
        private const int FieldWidth = 420;
        private const string ConfirmationWord = "RESTAURAR";

        private readonly TableLayoutPanel panel = new TableLayoutPanel
        {
            ColumnCount = 2,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Padding = new Padding(12)
        };

        private readonly TextBox txtFolder = new TextBox { Width = FieldWidth };
        private readonly ComboBox cboFile = new ComboBox { Width = FieldWidth };
        private bool busy;

        public BackupDialog()
        {
            SuspendLayout();
            AutoScaleDimensions = new SizeF(6F, 13F);
            AutoScaleMode = AutoScaleMode.Font;

            Text = "Respaldo de la base de datos";
            BackColor = Theme.Surface;
            ForeColor = Theme.Text;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterParent;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            AutoSize = true;
            AutoSizeMode = AutoSizeMode.GrowAndShrink;

            AddText("Las rutas son del equipo donde está SQL Server.", Theme.MutedText);

            AddText("Carpeta para el respaldo (vacía: la predeterminada de SQL Server):", Theme.Text);
            AddRow(txtFolder, CreateButton("Examinar...", BrowseFolder));
            Button backup = CreateButton("Crear respaldo", CreateBackup);
            backup.BackColor = Theme.Accent;
            backup.ForeColor = Color.White;
            backup.FlatStyle = FlatStyle.Flat;
            AddWide(backup);

            AddText("Archivo de respaldo a restaurar:", Theme.Text);
            AddRow(cboFile, CreateButton("Examinar...", BrowseFile));
            AddWide(CreateButton("Restaurar...", RestoreBackup));

            Button close = new Button { Text = "Cerrar", AutoSize = true, DialogResult = DialogResult.Cancel, Anchor = AnchorStyles.Right };
            AddWide(close);

            Controls.Add(panel);
            CancelButton = close;
            ResumeLayout(false);
            PerformLayout();

            Load += (s, e) => LoadDefaults();
            // Closing in the middle of a restore would hide whether it finished
            FormClosing += (s, e) => e.Cancel = busy;
        }

        private void LoadDefaults()
        {
            CN_Respaldo service = new CN_Respaldo();
            txtFolder.Text = service.CarpetaPredeterminada();
            cboFile.Items.Clear();
            cboFile.Items.AddRange(service.RespaldosRecientes().ToArray());
        }

        private void BrowseFolder()
        {
            using (FolderBrowserDialog browser = new FolderBrowserDialog())
            {
                if (browser.ShowDialog(this) == DialogResult.OK)
                    txtFolder.Text = browser.SelectedPath;
            }
        }

        private void BrowseFile()
        {
            using (OpenFileDialog browser = new OpenFileDialog { Filter = "Respaldos (*.bak)|*.bak|Todos los archivos|*.*" })
            {
                if (browser.ShowDialog(this) == DialogResult.OK)
                    cboFile.Text = browser.FileName;
            }
        }

        private async void CreateBackup()
        {
            string folder = txtFolder.Text;
            string message = null;

            bool done = await Run(() => new CN_Respaldo().Respaldar(folder, out message));

            Notify(message, done ? MessageBoxIcon.Information : MessageBoxIcon.Error);
            if (done)
                LoadDefaults();
        }

        private async void RestoreBackup()
        {
            string file = cboFile.Text;
            string message = null;
            int position = 0;
            DateTime date = DateTime.MinValue;

            if (!await Run(() => new CN_Respaldo().Validar(file, out position, out date, out message)))
            {
                Notify(message, MessageBoxIcon.Exclamation);
                return;
            }

            if (!Confirm(date))
                return;

            bool restart = false;
            bool done = await Run(() => new CN_Respaldo().Restaurar(file, position, out restart, out message));

            if (restart)
                message += "\n\nEl sistema se reiniciará.";

            Notify(message, done ? MessageBoxIcon.Information : MessageBoxIcon.Error);

            if (restart)
                Application.Restart();
        }

        // The user types a word, so a restore cannot be accepted by pressing Enter
        private bool Confirm(DateTime date)
        {
            using (RestoreConfirmationDialog dialog = new RestoreConfirmationDialog(date, ConfirmationWord))
                return dialog.ShowDialog(this) == DialogResult.OK;
        }

        // Off the UI thread, so a long operation does not look like a frozen program
        private async Task<bool> Run(Func<bool> operation)
        {
            busy = true;
            panel.Enabled = false;
            UseWaitCursor = true;
            try
            {
                return await Task.Run(operation);
            }
            finally
            {
                busy = false;
                panel.Enabled = true;
                UseWaitCursor = false;
            }
        }

        private void Notify(string message, MessageBoxIcon icon)
        {
            MessageBox.Show(this, message, "Mensaje", MessageBoxButtons.OK, icon);
        }

        private static Button CreateButton(string text, Action action)
        {
            Button button = new Button { Text = text, AutoSize = true };
            button.Click += (s, e) => action();
            return button;
        }

        private void AddText(string text, Color color)
        {
            AddWide(new Label { Text = text, AutoSize = true, ForeColor = color, Margin = new Padding(3, 8, 3, 3) });
        }

        private void AddWide(Control control)
        {
            panel.Controls.Add(control);
            panel.SetColumnSpan(control, 2);
        }

        private void AddRow(Control field, Control button)
        {
            panel.Controls.Add(field);
            panel.Controls.Add(button);
        }

        private sealed class RestoreConfirmationDialog : SetupDialog
        {
            public RestoreConfirmationDialog(DateTime date, string word)
                : base("Confirmar restauración",
                       "Se reemplazarán TODOS los datos actuales con el respaldo del " +
                       date.ToString("dd/MM/yyyy HH:mm") + ". Lo registrado después de esa fecha se perderá y los " +
                       "demás equipos se desconectarán. Antes se guardará un respaldo de seguridad.")
            {
                StartPosition = FormStartPosition.CenterParent;
                ShowInTaskbar = false;

                TextBox typed = AddField("Escriba " + word + " para continuar:", word.Length);
                typed.CharacterCasing = CharacterCasing.Upper;

                Button accept = new Button { Text = "Restaurar" };
                accept.Click += (s, e) =>
                {
                    if (typed.Text == word)
                        DialogResult = DialogResult.OK;
                    else
                        Warn("Escriba " + word + " para confirmar.");
                };
                AddButtons(accept);
            }
        }
    }
}
