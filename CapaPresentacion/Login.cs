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

namespace CapaPresentacion
{
    public partial class Login : Form
    {
        public Login()
        {
            InitializeComponent();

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

        private void btningresar_Click(object sender, EventArgs e)
        {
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
            else
            {
                MessageBox.Show("Usuario o contraseña incorrectos, o el usuario está inactivo.",
                                "Mensaje", MessageBoxButtons.OK, MessageBoxIcon.Exclamation);
            }
        }


        private void frm_closing(object sender, FormClosingEventArgs e) {

            txtdocumento.Text = "";
            txtclave.Text = "";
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

        private void txtclave_KeyPress(object sender, KeyPressEventArgs e)
        {
            // Permitir letras, números y teclas de control como borrar
            if (!char.IsLetterOrDigit(e.KeyChar) && !char.IsControl(e.KeyChar))
            {
                e.Handled = true; // Bloquea el carácter no permitido
            }
        }
    }
}
