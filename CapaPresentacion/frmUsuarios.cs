using CapaEntidad;
using CapaNegocio;
using CapaPresentacion.Utilidades;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace CapaPresentacion
{
    public partial class frmUsuarios : Form
    {
        private readonly GridSearch gridSearch;

        private readonly int actingUserId;

        public frmUsuarios(int actingUserId)
        {
            this.actingUserId = actingUserId;
            InitializeComponent();
            gridSearch = new GridSearch(txtbusqueda, cbobusqueda, dgvdata);
            AddShowPasswordOption();
            SetUpLayout();
        }

        private readonly CheckBox chkmostrarclave = new CheckBox();

        // Sits on the caption row of the password field, aligned with its right edge
        private void AddShowPasswordOption()
        {
            chkmostrarclave.Text = "Mostrar";
            chkmostrarclave.AutoSize = true;
            chkmostrarclave.BackColor = Color.White;
            chkmostrarclave.TabIndex = txtconfirmarclave.TabIndex;
            chkmostrarclave.CheckedChanged += (s, e) =>
                txtclave.PasswordChar = txtconfirmarclave.PasswordChar = chkmostrarclave.Checked ? '\0' : '*';

            Controls.Add(chkmostrarclave);
            Size size = chkmostrarclave.PreferredSize;
            chkmostrarclave.Location = new Point(txtclave.Right - size.Width, txtclave.Top - size.Height - 1);
            chkmostrarclave.BringToFront();
        }


        private void SetUpLayout()
        {
            FormLayout.Maintenance(this, label10, dgvdata, btnlimpiarbuscador,
                label11, cbobusqueda, txtbusqueda, btnbuscar, btnlimpiarbuscador);
        }

        private void frmUsuarios_Load(object sender, EventArgs e)
        {
            txtdocumento.MaxLength = InputRules.ShortText;
            txtnombrecompleto.MaxLength = InputRules.ShortText;
            txtcorreo.MaxLength = InputRules.ShortText;

            cboestado.Items.Add(new OpcionCombo() { Valor = 1 , Texto = "Activo" });
            cboestado.Items.Add(new OpcionCombo() { Valor = 0 , Texto = "No Activo" });
            cboestado.DisplayMember = "Texto";
            cboestado.ValueMember = "Valor";
            cboestado.SelectedIndex = 0;


            List<Rol> listaRol = new CN_Rol().Listar();

            foreach (Rol item in listaRol) {
                cborol.Items.Add(new OpcionCombo() { Valor = item.IdRol, Texto = item.Descripcion });
            }
            cborol.DisplayMember = "Texto";
            cborol.ValueMember = "Valor";
            cborol.SelectedIndex = 0;


            foreach (DataGridViewColumn columna in dgvdata.Columns) {

                if (columna.Visible == true && columna.Name != "btnseleccionar") {
                    cbobusqueda.Items.Add(new OpcionCombo() { Valor = columna.Name, Texto = columna.HeaderText});
                }
            }
            cbobusqueda.DisplayMember = "Texto";
            cbobusqueda.ValueMember = "Valor";
            cbobusqueda.SelectedIndex = 0;



            //MOSTRAR TODOS LOS USUARIOS
            List<Usuario> listaUsuario = new CN_Usuario().Listar();

            foreach (Usuario item in listaUsuario)
            {

                dgvdata.Rows.Add(new object[] {"",item.IdUsuario,item.Documento,item.NombreCompleto,item.Correo,"",
                    item.oRol.IdRol,
                    item.oRol.Descripcion,
                    item.Estado == true ? 1 : 0 ,
                    item.Estado == true ? "Activo" : "No Activo"
                });
            }

        }

        private void btnguardar_Click(object sender, EventArgs e)
        {
            if (txtclave.Text != txtconfirmarclave.Text)
            {
                MessageBox.Show("Las contraseñas no coinciden.");
                return;
            }
            string mensaje = string.Empty;

            Usuario objusuario = new Usuario() {
                IdUsuario = Convert.ToInt32(txtid.Text),
                Documento = txtdocumento.Text,
                NombreCompleto = txtnombrecompleto.Text,
                Correo = txtcorreo.Text,
                Clave = txtclave.Text,
                oRol = new Rol() { IdRol = Convert.ToInt32(((OpcionCombo)cborol.SelectedItem).Valor) },
                Estado = Convert.ToInt32(((OpcionCombo)cboestado.SelectedItem).Valor) == 1 ? true : false



            };

            if (objusuario.IdUsuario == 0)
            {
                int idusuariogenerado = new CN_Usuario().Registrar(objusuario, out mensaje);

                if (idusuariogenerado != 0)
                {

                    dgvdata.Rows.Add(new object[] {"",idusuariogenerado,objusuario.Documento,objusuario.NombreCompleto,objusuario.Correo,"",
                ((OpcionCombo)cborol.SelectedItem).Valor.ToString(),
                ((OpcionCombo)cborol.SelectedItem).Texto.ToString(),
                ((OpcionCombo)cboestado.SelectedItem).Valor.ToString(),
                ((OpcionCombo)cboestado.SelectedItem).Texto.ToString()
                });

                    Limpiar();
                }
                else
                {
                    MessageBox.Show(mensaje);
                }


            }
            else {
                bool resultado = new CN_Usuario().Editar(objusuario, actingUserId, out mensaje);

                if (resultado)
                {
                    DataGridViewRow row = FindRowById(txtid.Text);
                    row.Cells["Id"].Value = txtid.Text;
                    row.Cells["Documento"].Value = objusuario.Documento;
                    row.Cells["NombreCompleto"].Value = objusuario.NombreCompleto;
                    row.Cells["Correo"].Value = objusuario.Correo;
                    row.Cells["IdRol"].Value = ((OpcionCombo)cborol.SelectedItem).Valor.ToString();
                    row.Cells["Rol"].Value = ((OpcionCombo)cborol.SelectedItem).Texto.ToString();
                    row.Cells["EstadoValor"].Value = ((OpcionCombo)cboestado.SelectedItem).Valor.ToString();
                    row.Cells["Estado"].Value = ((OpcionCombo)cboestado.SelectedItem).Texto.ToString();

                    Limpiar();
                }
                else {
                    MessageBox.Show(mensaje);
                }
            }


          
           
           
        }


        private void Limpiar() {

            txtindice.Text = "-1";
            txtid.Text = "0";
            txtdocumento.Text = "";
            txtnombrecompleto.Text = "";
            txtcorreo.Text = "";
            txtclave.Text = "";
            txtconfirmarclave.Text = "";
            chkmostrarclave.Checked = false;
            cborol.SelectedIndex = 0;
            cboestado.SelectedIndex = 0;

            txtdocumento.Select();

        }

        private void dgvdata_CellPainting(object sender, DataGridViewCellPaintingEventArgs e)
        {
            if (e.RowIndex < 0)
                return;

            if (e.ColumnIndex == 0) {

                e.Paint(e.CellBounds, DataGridViewPaintParts.All);

                var w = Properties.Resources.check20.Width;
                var h = Properties.Resources.check20.Height;
                var x = e.CellBounds.Left + (e.CellBounds.Width - w) / 2;
                var y = e.CellBounds.Top + (e.CellBounds.Height - h) / 2;

                e.Graphics.DrawImage(Properties.Resources.check20, new Rectangle(x,y,w,h));
                e.Handled = true;
            }

        }

        private void dgvdata_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {
            if (dgvdata.Columns[e.ColumnIndex].Name == "btnseleccionar") {

                int indice = e.RowIndex;

                if (indice >= 0) {

                    txtindice.Text = indice.ToString();
                    txtid.Text = dgvdata.Rows[indice].Cells["Id"].Value.ToString();
                    txtdocumento.Text = dgvdata.Rows[indice].Cells["Documento"].Value.ToString();
                    txtnombrecompleto.Text = dgvdata.Rows[indice].Cells["NombreCompleto"].Value.ToString();
                    txtcorreo.Text = dgvdata.Rows[indice].Cells["Correo"].Value.ToString();
                    // Left empty: saving without typing a password keeps the current one
                    txtclave.Text = "";
                    txtconfirmarclave.Text = "";
                    chkmostrarclave.Checked = false;

                    foreach (OpcionCombo oc in cborol.Items) {

                        if (Convert.ToInt32(oc.Valor) == Convert.ToInt32(dgvdata.Rows[indice].Cells["IdRol"].Value)) {
                            int indice_combo = cborol.Items.IndexOf(oc);
                            cborol.SelectedIndex = indice_combo;
                            break;
                        }
                    }


                    foreach (OpcionCombo oc in cboestado.Items)
                    {
                        if (Convert.ToInt32(oc.Valor) == Convert.ToInt32(dgvdata.Rows[indice].Cells["EstadoValor"].Value))
                        {
                            int indice_combo = cboestado.Items.IndexOf(oc);
                            cboestado.SelectedIndex = indice_combo;
                            break;
                        }
                    }


                }


            }
        }

        // Row positions change when the grid is sorted, so rows are located by id.
        private DataGridViewRow FindRowById(string id)
        {
            return dgvdata.Rows.Cast<DataGridViewRow>()
                .First(r => Convert.ToString(r.Cells["Id"].Value) == id);
        }

        private void btneliminar_Click(object sender, EventArgs e)
        {
            if (Convert.ToInt32(txtid.Text) != 0) {
                if (MessageBox.Show("¿Desea eliminar el usuario", "Mensaje", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes) {

                    string mensaje = string.Empty;
                    Usuario objusuario = new Usuario()
                    {
                        IdUsuario = Convert.ToInt32(txtid.Text)
                    };

                    bool respuesta = new CN_Usuario().Eliminar(objusuario, actingUserId, out mensaje);

                    if (respuesta)
                    {
                        dgvdata.Rows.Remove(FindRowById(txtid.Text));
                        Limpiar();
                    }
                    else {
                        MessageBox.Show(mensaje, "Mensaje", MessageBoxButtons.OK, MessageBoxIcon.Exclamation);
                    }

                }
            }
        }

        private void btnbuscar_Click(object sender, EventArgs e)
        {
            gridSearch.Apply(true);
        }

        private void btnlimpiarbuscador_Click(object sender, EventArgs e)
        {
            txtbusqueda.Text = "";
            foreach (DataGridViewRow row in dgvdata.Rows)
            {
                row.Visible = true;
            }
        }

        private void btnlimpiar_Click(object sender, EventArgs e)
        {
            Limpiar();
        }

        private void txtdocumento_KeyPress(object sender, KeyPressEventArgs e)
        {
            // Permitir letras, números y teclas de control como borrar
            if (!char.IsLetterOrDigit(e.KeyChar) && !char.IsControl(e.KeyChar))
            {
                e.Handled = true; // Bloquea el carácter no permitido
            }
        }

        private void txtnombrecompleto_KeyPress(object sender, KeyPressEventArgs e)
        {
            // Names accept any character (accents, apostrophes, hyphens, periods, digits)
            e.Handled = false;
        }

        private void txtclave_KeyPress(object sender, KeyPressEventArgs e)
        {
            // Passwords accept any character, including symbols
        }

        private void txtconfirmarclave_KeyPress(object sender, KeyPressEventArgs e)
        {
            // Passwords accept any character, including symbols
        }
    }

    // How a control follows the extra space of its form
    [Flags]
    internal enum Fit
    {
        None = 0,
        Right = 1,
        Bottom = 2,
        Wide = 4,
        Tall = 8,
        CenterX = 16,
        CenterY = 32
    }

    // Places the controls of a docked child form from their design bounds every time the form is resized.
    // "content" is the design area that must fill (or be centered in) the form, "minimum" is the
    // smallest size it accepts before the form shows scroll bars.
    internal sealed class FormLayout
    {
        private readonly Form form;
        private readonly Rectangle content;
        private readonly Size minimum;
        private readonly int margin;
        private readonly Dictionary<Control, Rectangle> bounds = new Dictionary<Control, Rectangle>();
        private readonly Dictionary<Control, Fit> fits = new Dictionary<Control, Fit>();
        private bool applying;

        public FormLayout(Form form, Rectangle content, Size minimum, int margin)
        {
            this.form = form;
            this.content = content;
            // Never ask for more than the design itself, which font scaling may have shrunk
            minimum = new Size(Math.Min(minimum.Width, content.Width), Math.Min(minimum.Height, content.Height));
            this.minimum = minimum;
            this.margin = margin;

            foreach (Control control in form.Controls)
            {
                if (control.Dock != DockStyle.None)
                    continue;

                control.Anchor = AnchorStyles.Top | AnchorStyles.Left;
                bounds[control] = control.Bounds;
                fits[control] = Fit.None;

                if (control is DataGridView grid)
                    FillColumns(grid);
            }

            form.AutoScroll = true;
            form.AutoScrollMinSize = new Size(minimum.Width + 2 * margin, minimum.Height + 2 * margin);
            form.Layout += (s, e) => Apply();
        }

        // List screens: input panel docked on the left, header with the search bar and a grid
        public static void Maintenance(Form form, Control header, DataGridView grid, Control lastSearchControl,
            params Control[] search)
        {
            RowEndingAt(header.Right - 16, CenterOf(lastSearchControl), search);

            Rectangle design = new Rectangle(0, 0, header.Right + 12, grid.Bottom + 12);
            int inputsBottom = form.Controls.Cast<Control>()
                .Where(c => c != grid && c.Dock == DockStyle.None)
                .Max(c => c.Bottom);

            FormLayout layout = new FormLayout(form, design, new Size(1120, inputsBottom + 8), 0);
            layout.Set(Fit.Wide, header);
            layout.Set(Fit.Wide | Fit.Tall, grid);
            layout.Set(Fit.Right, search);
        }

        // Design positions shrink with the form font but text does not, so rows of labels, fields and
        // buttons are placed from their real sizes. "middle" is the vertical center of the row.
        public static void Row(int left, int middle, params Control[] controls)
        {
            foreach (Control control in controls)
            {
                if (control is ButtonBase button)
                    FitButton(button);

                int width = control is Label label && label.AutoSize ? label.PreferredWidth : control.Width;
                control.Location = new Point(left, middle - control.Height / 2);
                left += width + (control is Label ? 4 : 10);
            }
        }

        public static void RowEndingAt(int right, int middle, params Control[] controls)
        {
            Row(0, middle, controls);
            int shift = right - controls[controls.Length - 1].Right;
            foreach (Control control in controls)
                control.Left += shift;
        }

        public static int CenterOf(Control control) => control.Top + control.Height / 2;

        // Grows a button until its icon and text are not clipped
        public static void FitButton(ButtonBase button)
        {
            if (button.Text.Length == 0)
                return;

            button.ImageAlign = ContentAlignment.MiddleCenter;
            button.TextAlign = ContentAlignment.MiddleCenter;
            Size needed = button.GetPreferredSize(Size.Empty);
            button.Size = new Size(Math.Max(button.Width, needed.Width + 8), Math.Max(button.Height, needed.Height + 4));
        }

        // For fields inside a group box that grows with the form
        public static void StretchInside(params Control[] controls)
        {
            foreach (Control control in controls)
                control.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        }

        public static void PinRight(params Control[] controls)
        {
            foreach (Control control in controls)
                control.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        }

        public void Set(Fit fit, params Control[] controls)
        {
            foreach (Control control in controls)
                fits[control] = fit;
        }

        // For controls created at runtime
        public void Add(Control control, Rectangle design, Fit fit)
        {
            bounds[control] = design;
            fits[control] = fit;
            Apply();
        }

        public Rectangle DesignOf(Control control) => bounds[control];

        private void Apply()
        {
            if (applying)
                return;

            applying = true;
            Size client;
            int passes = 0;
            do
            {
                // A scroll bar that appears or disappears changes the client size
                client = form.ClientSize;
                int extraWidth = Math.Max(client.Width - 2 * margin, minimum.Width) - content.Width;
                int extraHeight = Math.Max(client.Height - 2 * margin, minimum.Height) - content.Height;
                Point scroll = form.AutoScrollPosition;

                foreach (KeyValuePair<Control, Rectangle> item in bounds)
                {
                    Fit fit = fits[item.Key];
                    Rectangle r = item.Value;
                    r.Offset(scroll.X + margin - content.X, scroll.Y + margin - content.Y);

                    if (fit.HasFlag(Fit.Right)) r.X += extraWidth;
                    if (fit.HasFlag(Fit.Bottom)) r.Y += extraHeight;
                    if (fit.HasFlag(Fit.CenterX)) r.X += extraWidth / 2;
                    if (fit.HasFlag(Fit.CenterY)) r.Y += extraHeight / 2;
                    if (fit.HasFlag(Fit.Wide)) r.Width += extraWidth;
                    if (fit.HasFlag(Fit.Tall)) r.Height += extraHeight;

                    item.Key.Bounds = r;
                }
            }
            while (client != form.ClientSize && ++passes < 3);
            applying = false;
        }

        // Columns share the spare width and never get narrower than designed
        private static void FillColumns(DataGridView grid)
        {
            // An auto-sized header throws InvalidOperationException when the mouse is over the grid
            // while the filled columns are being resized, so its height is set once for a single line
            // and the columns are kept wide enough for their titles
            DataGridViewCellStyle header = grid.ColumnHeadersDefaultCellStyle;
            Font font = header.Font ?? grid.Font;
            header.WrapMode = DataGridViewTriState.False;
            grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.EnableResizing;
            grid.ColumnHeadersHeight = TextRenderer.MeasureText("Ag", font).Height + 12;

            foreach (DataGridViewColumn column in grid.Columns)
            {
                if (!column.Visible)
                    continue;

                if (column.Width <= 50)
                {
                    column.AutoSizeMode = DataGridViewAutoSizeColumnMode.None; // icon buttons
                    continue;
                }

                int width = Math.Max(column.Width, TextRenderer.MeasureText(column.HeaderText, font).Width + 16);
                column.MinimumWidth = width;
                column.FillWeight = width;
            }

            grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        }
    }
}
