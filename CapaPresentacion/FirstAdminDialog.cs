using System;
using System.Windows.Forms;

using CapaEntidad;
using CapaNegocio;
using CapaPresentacion.Utilidades;

namespace CapaPresentacion
{
    // First start: there is no default user, so the administrator is created here
    internal sealed class FirstAdminDialog : SetupDialog
    {
        private readonly TextBox txtDocument;
        private readonly TextBox txtName;
        private readonly TextBox txtEmail;
        private readonly TextBox txtPassword;
        private readonly TextBox txtConfirm;

        public FirstAdminDialog()
            : base("Crear administrador",
                   "Todavía no hay usuarios. Cree la cuenta del administrador para empezar a usar el sistema.")
        {
            // Lengths match the USUARIO columns
            txtDocument = AddField("Documento:", 50);
            txtName = AddField("Nombre completo:", 50);
            txtEmail = AddField("Correo:", 50);
            txtPassword = AddField("Contraseña (mínimo 8, letras y números):");
            txtConfirm = AddField("Confirmar contraseña:");
            txtPassword.PasswordChar = txtConfirm.PasswordChar = '*';

            CheckBox show = new CheckBox { Text = "Mostrar contraseñas", AutoSize = true };
            show.CheckedChanged += (s, e) =>
                txtPassword.PasswordChar = txtConfirm.PasswordChar = show.Checked ? '\0' : '*';
            AddControl(show);

            Button create = new Button { Text = "Crear administrador" };
            create.Click += (s, e) => Create();
            AddButtons(create);
        }

        private void Create()
        {
            if (!frmUsuarios.EsCorreoValido(txtEmail.Text))
            {
                Warn("Correo electrónico no válido.");
                return;
            }

            Usuario user = new Usuario()
            {
                Documento = txtDocument.Text,
                NombreCompleto = txtName.Text,
                Correo = txtEmail.Text,
                Clave = txtPassword.Text
            };

            try
            {
                string message;
                if (!new CN_Usuario().RegistrarPrimerAdministrador(user, txtConfirm.Text, out message))
                {
                    Warn(message);
                    return;
                }
            }
            catch (Exception ex)
            {
                ErrorLog.Report("No se pudo crear el administrador.", ex);
                return;
            }

            MessageBox.Show(this, "Administrador creado. Ingrese con su documento y contraseña.",
                            "Mensaje", MessageBoxButtons.OK, MessageBoxIcon.Information);
            DialogResult = DialogResult.OK;
        }
    }
}
