using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

using CapaNegocio;
using CapaEntidad;
using FontAwesome.Sharp;

namespace CapaPresentacion
{
    public partial class Login : Form
    {
        public Login()
        {
            InitializeComponent();

            // Generic icon: each shop shows its own logo and name once configured
            pictureBox1.Image = IconChar.Store.ToBitmap(Color.White, 160);
            defaultImage = pictureBox1.Image;
            defaultImageBounds = pictureBox1.Bounds;

            lblbusiness.UseMnemonic = false;
            lblbusiness.ForeColor = Color.White;
            lblbusiness.Font = new Font("Segoe UI", 12F, FontStyle.Bold);
            lblbusiness.TextAlign = ContentAlignment.MiddleCenter;
            Controls.Add(lblbusiness);

            Load += (sender, e) => ApplyTheme();
        }

        private readonly Label lblbusiness = new Label();
        private readonly Image defaultImage;
        private readonly Rectangle defaultImageBounds;

        private void ApplyTheme()
        {
            Theme.Load();

            label1.BackColor = Theme.Accent;
            lblbusiness.BackColor = Theme.Accent;
            btningresar.BackColor = Theme.Accent;
            label5.ForeColor = Theme.Accent;

            int nameHeight = label1.Height / 3;
            lblbusiness.Bounds = new Rectangle(0, label1.Height - nameHeight, label1.Width, nameHeight);
            lblbusiness.Text = Theme.BusinessName;
            lblbusiness.BringToFront();

            if (Theme.Logo != null)
            {
                pictureBox1.Image = Theme.Logo;
                pictureBox1.BackColor = Theme.Surface;
                pictureBox1.Bounds = new Rectangle(16, 16, label1.Width - 32, label1.Height - nameHeight - 16);
            }
            else
            {
                pictureBox1.Image = defaultImage;
                pictureBox1.BackColor = Theme.Accent;
                pictureBox1.Bounds = new Rectangle(defaultImageBounds.X, defaultImageBounds.Y,
                                                   defaultImageBounds.Width, defaultImageBounds.Height - nameHeight);
            }
        }

        private void btncancelar_Click(object sender, EventArgs e)
        {
            this.Close();
        }

        private bool ShowLockMessage()
        {
            int seconds = CN_Usuario.SecondsLocked;
            if (seconds == 0)
                return false;

            MessageBox.Show("Demasiados intentos fallidos. Espere " + seconds + " segundos e intente de nuevo.",
                            "Mensaje", MessageBoxButtons.OK, MessageBoxIcon.Exclamation);
            return true;
        }

        private void chkmostrarclave_CheckedChanged(object sender, EventArgs e)
        {
            txtclave.PasswordChar = chkmostrarclave.Checked ? '\0' : '*';
        }

        private void lnkcambiarclave_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e)
        {
            using (ChangePasswordDialog dialog = new ChangePasswordDialog(txtdocumento.Text))
            {
                if (dialog.ShowDialog(this) == DialogResult.OK)
                    txtclave.Text = "";
            }
        }

        private void btningresar_Click(object sender, EventArgs e)
        {
            if (ShowLockMessage())
                return;

            Usuario ousuario;
            try
            {
                // Solo permite usuarios activos
                ousuario = new CN_Usuario().Login(txtdocumento.Text, txtclave.Text);
            }
            catch (Exception ex)
            {
                MessageBox.Show("No se pudo iniciar sesión: " + ex.Message,
                                "Mensaje", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            if (ousuario != null)
            {
                Inicio form = new Inicio(ousuario);

                form.Show();
                this.Hide();

                form.FormClosing += frm_closing;
            }
            else if (!ShowLockMessage())
            {
                MessageBox.Show("Usuario o contraseña incorrectos, o el usuario está inactivo.",
                                "Mensaje", MessageBoxButtons.OK, MessageBoxIcon.Exclamation);
            }
        }


        private void frm_closing(object sender, FormClosingEventArgs e) {

            txtdocumento.Text = "";
            txtclave.Text = "";
            chkmostrarclave.Checked = false;
            ApplyTheme();
            this.Show();
        }

        private void txtdocumento_KeyPress(object sender, KeyPressEventArgs e)
        {
            
            // Permitir letras, números y teclas de control como borrar
            if (!char.IsLetterOrDigit(e.KeyChar) && !char.IsControl(e.KeyChar))
            {
                e.Handled = true; // Bloquea el carácter no permitido
            }
        }
    }

    // Lets a user change their own password from the login screen.
    // Layout panels size everything from the font, so nothing overlaps at higher DPI.
    internal sealed class ChangePasswordDialog : Form
    {
        private readonly TextBox txtDocument = new TextBox();
        private readonly TextBox txtCurrent = new TextBox { PasswordChar = '*' };
        private readonly TextBox txtNew = new TextBox { PasswordChar = '*' };
        private readonly TextBox txtConfirm = new TextBox { PasswordChar = '*' };

        public ChangePasswordDialog(string document)
        {
            SuspendLayout();
            AutoScaleDimensions = new SizeF(6F, 13F);
            AutoScaleMode = AutoScaleMode.Font;

            Text = "Cambiar contraseña";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterParent;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            AutoSize = true;
            AutoSizeMode = AutoSizeMode.GrowAndShrink;

            TableLayoutPanel panel = new TableLayoutPanel
            {
                ColumnCount = 1,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Padding = new Padding(12)
            };

            txtDocument.Text = document;
            AddField(panel, "Documento:", txtDocument);
            AddField(panel, "Contraseña actual:", txtCurrent);
            AddField(panel, "Contraseña nueva (mínimo 8, letras y números):", txtNew);
            AddField(panel, "Confirmar contraseña nueva:", txtConfirm);

            CheckBox show = new CheckBox { Text = "Mostrar contraseñas", AutoSize = true };
            show.CheckedChanged += (s, e) =>
                txtCurrent.PasswordChar = txtNew.PasswordChar = txtConfirm.PasswordChar = show.Checked ? '\0' : '*';
            panel.Controls.Add(show);

            Button save = new Button { Text = "Guardar", AutoSize = true };
            Button cancel = new Button { Text = "Cancelar", AutoSize = true, DialogResult = DialogResult.Cancel };
            save.Click += (s, e) => Save();

            FlowLayoutPanel buttons = new FlowLayoutPanel { AutoSize = true, Anchor = AnchorStyles.Right };
            buttons.Controls.Add(save);
            buttons.Controls.Add(cancel);
            panel.Controls.Add(buttons);

            Controls.Add(panel);
            AcceptButton = save;
            CancelButton = cancel;
            ResumeLayout(false);
            PerformLayout();

            Shown += (s, e) => (txtDocument.Text.Length == 0 ? txtDocument : txtCurrent).Focus();
        }

        private static void AddField(TableLayoutPanel panel, string caption, TextBox box)
        {
            panel.Controls.Add(new Label { Text = caption, AutoSize = true });
            box.Width = 280;
            panel.Controls.Add(box);
        }

        private void Save()
        {
            string message;
            try
            {
                if (!new CN_Usuario().CambiarClave(txtDocument.Text, txtCurrent.Text, txtNew.Text, txtConfirm.Text, out message))
                {
                    MessageBox.Show(this, message, "Mensaje", MessageBoxButtons.OK, MessageBoxIcon.Exclamation);
                    return;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "No se pudo cambiar la contraseña: " + ex.Message,
                                "Mensaje", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            MessageBox.Show(this, "Contraseña actualizada.", "Mensaje", MessageBoxButtons.OK, MessageBoxIcon.Information);
            DialogResult = DialogResult.OK;
        }
    }
}
