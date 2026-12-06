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
