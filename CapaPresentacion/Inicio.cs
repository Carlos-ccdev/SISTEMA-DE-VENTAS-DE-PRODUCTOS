using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

using CapaEntidad;
using CapaNegocio;
using CapaPresentacion.Modales;
using FontAwesome.Sharp;


namespace CapaPresentacion
{
    public partial class Inicio : Form
    {
        private static Usuario usuarioActual;
        private static IconMenuItem MenuActivo = null;
        private static Form FormularioActivo = null;

        private readonly Dashboard dashboard = new Dashboard();
        private readonly Label lblbusiness = new Label();
        private bool canSeeMoney;


        public Inicio(Usuario objusuario = null)
        {
            if (objusuario == null)
                usuarioActual = new Usuario() { NombreCompleto = "ADMIN PREDEFINIDO", IdUsuario = 1 };
            else
                usuarioActual = objusuario;

            // The static references may still point to the previous session
            MenuActivo = null;
            FormularioActivo = null;

            InitializeComponent();

            lblbusiness.AutoSize = false;
            lblbusiness.AutoEllipsis = true;
            lblbusiness.UseMnemonic = false;
            lblbusiness.ForeColor = Color.White;
            lblbusiness.Font = new Font("Segoe UI", 16F, FontStyle.Bold);
            lblbusiness.TextAlign = ContentAlignment.MiddleLeft;
            lblbusiness.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            paneltoptitulo.Controls.Add(lblbusiness);
            lblbusiness.BringToFront();

            // Inside the administrator menu, so only users with that permission reach it
            IconMenuItem submenurespaldo = new IconMenuItem { Name = "submenurespaldo", Text = "Respaldo", IconChar = IconChar.None };
            submenurespaldo.Click += submenurespaldo_Click;
            menuusuarios.DropDownItems.Add(submenurespaldo);

            // Inside the sales menu: whoever sells may close the till
            IconMenuItem submenucierre = new IconMenuItem { Name = "submenucierre", Text = "Cierre de caja", IconChar = IconChar.None };
            submenucierre.Click += (s, e) => AbrirFormulario(menuventas, new frmCierreCaja(usuarioActual));
            menuventas.DropDownItems.Add(submenucierre);
        }

        private void submenurespaldo_Click(object sender, EventArgs e)
        {
            using (BackupDialog dialog = new BackupDialog())
                dialog.ShowDialog(this);
        }

        private void Inicio_Load(object sender, EventArgs e)
        {
            List<Permiso> ListaPermisos = new CN_Permiso().Listar(usuarioActual.IdUsuario);

            foreach (IconMenuItem iconmenu in menu.Items)
            {

                bool encontrado = ListaPermisos.Any(m => m.NombreMenu == iconmenu.Name);

                if (encontrado == false && iconmenu != menuinicio)
                {
                    iconmenu.Visible = false;
                }

            }



            lblusuario.Text = usuarioActual.NombreCompleto;
            // Keeps a long user name clear of the exit button
            lblusuario.Left = btnsalir.Left - lblusuario.Width - 12;
            label2.Left = lblusuario.Left - label2.Width - 4;

            canSeeMoney = ListaPermisos.Any(m => m.NombreMenu == menureportes.Name);
            contenedor.Controls.Add(dashboard);
            ShowDashboard();
        }

        private void menuinicio_Click(object sender, EventArgs e)
        {
            Form formulario = FormularioActivo;
            FormularioActivo = null;
            // The dashboard covers the screen before it closes, so the panel is never blank
            ShowDashboard();
            if (formulario != null)
                formulario.Close();
        }

        private void ShowDashboard()
        {
            // Reloaded each time so a logo or name changed in Negocio is picked up
            Theme.Load();
            ApplyTheme();
            SetActiveMenu(menuinicio);

            // Filled before it comes to the front
            dashboard.Visible = true;
            dashboard.RefreshData(canSeeMoney);
            dashboard.BringToFront();
        }

        private void ApplyTheme()
        {
            Text = Theme.BusinessName;
            BackColor = Theme.Background;
            contenedor.BackColor = Theme.Background;

            foreach (Control control in new Control[] { paneltoptitulo, menutitulo, label2, lblusuario, btnsalir, lblbusiness, pictureBox2 })
                control.BackColor = Theme.Accent;

            panelmenu.BackColor = Theme.Surface;
            menu.BackColor = Theme.Surface;
            foreach (IconMenuItem item in menu.Items)
            {
                item.BackColor = Theme.Surface;
                item.ForeColor = Theme.Text;
                item.IconColor = Theme.Accent;
            }

            int height = paneltoptitulo.Height;
            // Without a logo of its own the header shows only the business name
            pictureBox2.Visible = Theme.Logo != null;
            pictureBox2.Image = Theme.Logo;
            pictureBox2.BackColor = Theme.Surface;
            pictureBox2.Bounds = new Rectangle(12, 8, (height - 16) * 3 / 2, height - 16);

            lblbusiness.Text = Theme.BusinessName;
            int left = pictureBox2.Visible ? pictureBox2.Right + 16 : 16;
            lblbusiness.Bounds = new Rectangle(left, 0, Math.Max(0, label2.Left - left - 16), height);
        }

        private void SetActiveMenu(IconMenuItem item)
        {
            if (MenuActivo != null)
            {
                MenuActivo.BackColor = Theme.Surface;
            }
            item.BackColor = Theme.AccentSoft;
            MenuActivo = item;
        }

        private void Formulario_FormClosed(object sender, FormClosedEventArgs e)
        {
            // Only when the visible screen closes itself, not when another one replaces it
            if (sender == FormularioActivo)
            {
                FormularioActivo = null;
                ShowDashboard();
            }
        }


        private void AbrirFormulario(IconMenuItem menu, Form formulario)
        {

            SetActiveMenu(menu);

            Form anterior = FormularioActivo;
            FormularioActivo = null;
            FormularioActivo = formulario;
            formulario.TopLevel = false;
            formulario.FormBorderStyle = FormBorderStyle.None;
            formulario.Dock = DockStyle.Fill;
            formulario.BackColor = Theme.Accent;
            formulario.FormClosed += Formulario_FormClosed;

            // Added behind the current screen and already at full size: Show loads it out of sight,
            // and Dock alone would only resize it after it is visible
            contenedor.Controls.Add(formulario);
            formulario.Bounds = contenedor.ClientRectangle;
            formulario.Show();
            formulario.BringToFront();
            formulario.Select();

            // The previous screen is removed only once the new one covers it
            dashboard.Visible = false;
            if (anterior != null)
                anterior.Close();


        }
        private void submenuregistrarventa_Click(object sender, EventArgs e)
        {
            AbrirFormulario(menuventas, new frmVentas(usuarioActual));
        }

        private void submenuregistrarcompra_Click(object sender, EventArgs e)
        {
            AbrirFormulario(menucompras, new frmCompras(usuarioActual));
        }

        private void submenureportecompras_Click(object sender, EventArgs e)
        {
            AbrirFormulario(menureportes, new frmReporteCompras());
        }

        private void submenureporteventas_Click(object sender, EventArgs e)
        {
            AbrirFormulario(menureportes, new frmReporteVentas());
        }

        private void menuacercade_Click(object sender, EventArgs e)
        {
            mdAcercade md = new mdAcercade();
            md.ShowDialog();
        }

        private void btnsalir_Click(object sender, EventArgs e)
        {
            if (MessageBox.Show("¿Desea salir?", "Mensaje", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
            {
                this.Close();
            }
        }

        private void submenuusuario_Click(object sender, EventArgs e)
        {
            AbrirFormulario(menuusuarios, new frmUsuarios(usuarioActual.IdUsuario));
        }

        private void submenurol_Click(object sender, EventArgs e)
        {
            AbrirFormulario(menuusuarios, new frmRol());
        }

        private void submenuclientes_Click(object sender, EventArgs e)
        {
            AbrirFormulario(menuventas, new frmClientes());
        }

        private void submenuproveedores_Click(object sender, EventArgs e)
        {
            AbrirFormulario(menucompras, new frmProveedores());
        }

        private void submenuproductos_Click(object sender, EventArgs e)
        {
            AbrirFormulario(menucompras, new frmProducto(AdministratorOrNull()));
        }

        private void submenucategoria_Click(object sender, EventArgs e)
        {
            AbrirFormulario(menucompras, new frmCategoria());
        }

        private void submenupermiso_Click(object sender, EventArgs e)
        {
            AbrirFormulario(menuusuarios, new frmPermiso(usuarioActual.IdUsuario));
        }

        private void submenureportepago_Click(object sender, EventArgs e)
        {
            AbrirFormulario(menureportes, new frmDetallePago());
        }

        private void submenupago_Click(object sender, EventArgs e)
        {
            // Crea una venta con el usuario actual
            Venta venta = new Venta()
            {
                oUsuario = usuarioActual,  // Asegúrate de asignar el usuario actual
                FechaRegistro = DateTime.Now.ToString("dd/MM/yyyy"),
                TipoDocumento = "Nota de venta",
                DocumentoCliente = "",  // Puedes dejar vacío o manejarlo según la lógica
                NombreCliente = "",
                MontoTotal = 0
            };

            // Abre el formulario con los parámetros Usuario y Venta
            AbrirFormulario(menuventas, new frmPago(usuarioActual, venta));
            
        }

        private void submenunegocio_Click(object sender, EventArgs e)
        {
            AbrirFormulario(menuusuarios, new frmNegocio());
        }

        // Only administrators (users with the menuusuarios permission) may void documents or change prices
        private Usuario AdministratorOrNull()
        {
            bool isAdministrator = new CN_Permiso().Listar(usuarioActual.IdUsuario).Any(p => p.NombreMenu == menuusuarios.Name);
            return isAdministrator ? usuarioActual : null;
        }

        private void submenuverdetallecompra_Click(object sender, EventArgs e)
        {
            AbrirFormulario(menureportes, new frmDetalleCompra(AdministratorOrNull()));
        }

        private void submenuverdetalleventa_Click(object sender, EventArgs e)
        {
            AbrirFormulario(menureportes, new frmDetalleVenta(AdministratorOrNull()));
        }

        private void contenedor_Paint(object sender, PaintEventArgs e)
        {

        }
    }
}