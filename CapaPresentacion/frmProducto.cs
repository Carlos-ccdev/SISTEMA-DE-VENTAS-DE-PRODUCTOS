using CapaEntidad;
using CapaNegocio;
using CapaPresentacion.Utilidades;
using ClosedXML.Excel;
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
    public partial class frmProducto : Form
    {
        private readonly GridSearch gridSearch;

        // Null when the user is not an administrator: the sale price cannot be changed then
        private readonly Usuario administrator;
        private readonly TextBox txtprecioventa = new TextBox();

        public frmProducto(Usuario administrator = null)
        {
            this.administrator = administrator;
            InitializeComponent();
            // Same lengths as the parameters of the product procedures
            txtcodigo.MaxLength = CN__Producto.CodeLength;
            txtnombre.MaxLength = CN__Producto.NameLength;
            txtdescripcion.MaxLength = CN__Producto.DescriptionLength;
            gridSearch = new GridSearch(txtbusqueda, cbobusqueda, dgvdata);
            // Before the layout, which measures the input column
            if (administrator != null)
                AddSalePriceEditor();
            SetUpLayout();
        }

        // Below the delete button, aligned with the other inputs
        private void AddSalePriceEditor()
        {
            Label caption = new Label
            {
                Text = "Precio de venta:",
                AutoSize = true,
                BackColor = Color.White,
                Font = label8.Font,
                Location = new Point(label8.Left, btneliminar.Bottom + 18)
            };

            txtprecioventa.Font = txtcodigo.Font;
            // Display only: "Guardar" does not save prices, so nothing can be typed here
            txtprecioventa.ReadOnly = true;
            txtprecioventa.TabStop = false;
            txtprecioventa.Bounds = new Rectangle(txtcodigo.Left, caption.Top + 20, txtcodigo.Width, txtcodigo.Height);

            Button button = new Button
            {
                Text = "Cambiar precio",
                Font = btnguardar.Font,
                Bounds = new Rectangle(btneliminar.Left, txtprecioventa.Bottom + 8, btneliminar.Width, btneliminar.Height)
            };
            button.Click += ChangeSalePrice;

            Controls.AddRange(new Control[] { caption, txtprecioventa, button });
            caption.BringToFront();
            txtprecioventa.BringToFront();
            button.BringToFront();
        }

        private void ChangeSalePrice(object sender, EventArgs e)
        {
            if (Convert.ToInt32(txtid.Text) == 0)
            {
                MessageBox.Show("Seleccione un producto de la lista. Si es nuevo, guárdelo primero.",
                    "Mensaje", MessageBoxButtons.OK, MessageBoxIcon.Exclamation);
                return;
            }

            // The saved name, not the text box, which may hold unsaved edits
            string name = Convert.ToString(FindRowById(txtid.Text).Cells["Nombre"].Value);
            decimal price;
            using (SalePriceDialog dialog = new SalePriceDialog(name, txtprecioventa.Text))
            {
                if (dialog.ShowDialog(this) != DialogResult.OK)
                    return;
                price = dialog.Price;
            }

            bool changed = new CN__Producto().CambiarPrecioVenta(Convert.ToInt32(txtid.Text), price,
                administrator.IdUsuario, out string message);

            if (changed)
            {
                FindRowById(txtid.Text).Cells["PrecioVenta"].Value = price.ToString("0.00");
                txtprecioventa.Text = price.ToString("0.00");
            }

            MessageBox.Show(message, "Mensaje", MessageBoxButtons.OK,
                changed ? MessageBoxIcon.Information : MessageBoxIcon.Exclamation);
        }

        private void SetUpLayout()
        {
            FormLayout.Maintenance(this, label10, dgvdata, btnlimpiarbuscador,
                label11, cbobusqueda, txtbusqueda, btnbuscar, btnlimpiarbuscador);
        }

        private void frmProducto_Load(object sender, EventArgs e)
        {
            cboestado.Items.Add(new OpcionCombo() { Valor = 1, Texto = "Activo" });
            cboestado.Items.Add(new OpcionCombo() { Valor = 0, Texto = "No Activo" });
            cboestado.DisplayMember = "Texto";
            cboestado.ValueMember = "Valor";
            cboestado.SelectedIndex = 0;


            List<Categoria> listacategoria = new CN_Categoria().Listar();

            foreach (Categoria item in listacategoria)
            {
                cbocategoria.Items.Add(new OpcionCombo() { Valor = item.IdCategoria, Texto = item.Descripcion });
            }
            cbocategoria.DisplayMember = "Texto";
            cbocategoria.ValueMember = "Valor";
            SelectFirstCategory();


            foreach (DataGridViewColumn columna in dgvdata.Columns)
            {

                if (columna.Visible == true && columna.Name != "btnseleccionar")
                {
                    cbobusqueda.Items.Add(new OpcionCombo() { Valor = columna.Name, Texto = columna.HeaderText });
                }
            }
            cbobusqueda.DisplayMember = "Texto";
            cbobusqueda.ValueMember = "Valor";
            cbobusqueda.SelectedIndex = 0;



            //MOSTRAR TODOS LOS USUARIOS
            List<Producto> lista = new CN__Producto().Listar();

            foreach (Producto item in lista)
            {

                dgvdata.Rows.Add(new object[] {
                    "",
                    item.IdProducto,
                    item.Codigo,
                    item.Nombre,
                    item.Descripcion,
                    item.oCategoria.IdCategoria,
                    item.oCategoria.Descripcion,
                    item.Stock,
                    item.PrecioCompra,
                    item.PrecioVenta,
                    item.Estado == true ? 1 : 0 ,
                    item.Estado == true ? "Activo" : "No Activo"
                });
            }

            if (cbocategoria.Items.Count == 0)
                WarnNoCategories();

        }

        private void SelectFirstCategory()
        {
            if (cbocategoria.Items.Count > 0)
                cbocategoria.SelectedIndex = 0;
        }

        private static void WarnNoCategories()
        {
            MessageBox.Show("No hay categorías registradas. Registre una categoría antes de guardar productos.",
                "Mensaje", MessageBoxButtons.OK, MessageBoxIcon.Exclamation);
        }

        private bool ValidarFormulario()
        {
            bool valido = true;
            errorProvider1.Clear();

            if (string.IsNullOrWhiteSpace(txtcodigo.Text))
            {
                errorProvider1.SetError(txtcodigo, "Debe ingresar un código");
                valido = false;
            }
            if (string.IsNullOrWhiteSpace(txtnombre.Text))
            {
                errorProvider1.SetError(txtnombre, "Debe ingresar un nombre");
                valido = false;
            }
            if (string.IsNullOrWhiteSpace(txtdescripcion.Text))
            {
                errorProvider1.SetError(txtdescripcion, "Debe ingresar una descripción");
                valido = false;
            }

            return valido;
        }

        private void btnguardar_Click(object sender, EventArgs e)
        {
            if (cbocategoria.SelectedItem == null)
            {
                WarnNoCategories();
                return;
            }

            if (!ValidarFormulario())
                return;
             
            string mensaje = string.Empty;

            Producto obj = new Producto()
            {
                IdProducto = Convert.ToInt32(txtid.Text),
                Codigo = txtcodigo.Text,
                Nombre = txtnombre.Text,
                Descripcion = txtdescripcion.Text,
                oCategoria = new Categoria() { IdCategoria = Convert.ToInt32(((OpcionCombo)cbocategoria.SelectedItem).Valor) },
                Estado = Convert.ToInt32(((OpcionCombo)cboestado.SelectedItem).Valor) == 1 ? true : false
            };

            if (obj.IdProducto == 0)
            {
                int idgenerado = new CN__Producto().Registrar(obj, out mensaje);

                if (idgenerado != 0)
                {

                    dgvdata.Rows.Add(new object[] {
                        "",
                       idgenerado,
                       obj.Codigo,
                       obj.Nombre,
                       obj.Descripcion,
                       ((OpcionCombo)cbocategoria.SelectedItem).Valor.ToString(),
                       ((OpcionCombo)cbocategoria.SelectedItem).Texto.ToString(),
                       "0",
                       "0.00",
                       "0.00",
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
            else
            {
                bool resultado = new CN__Producto().Editar(obj, out mensaje);

                if (resultado)
                {
                    DataGridViewRow row = FindRowById(txtid.Text);
                    row.Cells["Id"].Value = txtid.Text;
                    row.Cells["Codigo"].Value = obj.Codigo;
                    row.Cells["Nombre"].Value = obj.Nombre;
                    row.Cells["Descripcion"].Value = obj.Descripcion;
                    row.Cells["IdCategoria"].Value = ((OpcionCombo)cbocategoria.SelectedItem).Valor.ToString();
                    row.Cells["Categoria"].Value = ((OpcionCombo)cbocategoria.SelectedItem).Texto.ToString();
                    row.Cells["EstadoValor"].Value = ((OpcionCombo)cboestado.SelectedItem).Valor.ToString();
                    row.Cells["Estado"].Value = ((OpcionCombo)cboestado.SelectedItem).Texto.ToString();

                    Limpiar();
                }
                else
                {
                    MessageBox.Show(mensaje);
                }
            }


        }



        private void Limpiar()
        {

            txtindice.Text = "-1";
            txtid.Text = "0";
            txtcodigo.Text = "";
            txtnombre.Text = "";
            txtdescripcion.Text = "";
            txtprecioventa.Text = "";
            SelectFirstCategory();
            cboestado.SelectedIndex = 0;

            txtcodigo.Select();

        }

        private void dgvdata_CellPainting(object sender, DataGridViewCellPaintingEventArgs e)
        {
            if (e.RowIndex < 0)
                return;

            if (e.ColumnIndex == 0)
            {

                e.Paint(e.CellBounds, DataGridViewPaintParts.All);

                var w = Properties.Resources.check20.Width;
                var h = Properties.Resources.check20.Height;
                var x = e.CellBounds.Left + (e.CellBounds.Width - w) / 2;
                var y = e.CellBounds.Top + (e.CellBounds.Height - h) / 2;

                e.Graphics.DrawImage(Properties.Resources.check20, new Rectangle(x, y, w, h));
                e.Handled = true;
            }
        }

        private void dgvdata_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {
            if (dgvdata.Columns[e.ColumnIndex].Name == "btnseleccionar")
            {

                int indice = e.RowIndex;

                if (indice >= 0)
                {

                    txtindice.Text = indice.ToString();
                    txtid.Text = dgvdata.Rows[indice].Cells["Id"].Value.ToString();

                    txtcodigo.Text = dgvdata.Rows[indice].Cells["Codigo"].Value.ToString();
                    txtnombre.Text = dgvdata.Rows[indice].Cells["Nombre"].Value.ToString();
                    txtdescripcion.Text = dgvdata.Rows[indice].Cells["Descripcion"].Value.ToString();
                    txtprecioventa.Text = Convert.ToDecimal(dgvdata.Rows[indice].Cells["PrecioVenta"].Value).ToString("0.00");
            

                    foreach (OpcionCombo oc in cbocategoria.Items)
                    {
                        if (Convert.ToInt32(oc.Valor) == Convert.ToInt32(dgvdata.Rows[indice].Cells["IdCategoria"].Value))
                        {
                            int indice_combo = cbocategoria.Items.IndexOf(oc);
                            cbocategoria.SelectedIndex = indice_combo;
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
            if (Convert.ToInt32(txtid.Text) != 0)
            {
                if (MessageBox.Show("¿Desea eliminar el producto", "Mensaje", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
                {

                    string mensaje = string.Empty;
                    Producto obj = new Producto()
                    {
                        IdProducto = Convert.ToInt32(txtid.Text)
                    };

                    bool respuesta = new CN__Producto().Eliminar(obj, out mensaje);

                    if (respuesta)
                    {
                        dgvdata.Rows.Remove(FindRowById(txtid.Text));
                        Limpiar();
                    }
                    else
                    {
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

        private void btnexportar_Click(object sender, EventArgs e)
        {
            if (dgvdata.Rows.Count < 1)
            {
                MessageBox.Show("No hay datos para exportar", "Mensaje", MessageBoxButtons.OK, MessageBoxIcon.Exclamation);
            }
            else {
                DataTable dt = new DataTable();

                foreach (DataGridViewColumn columna in dgvdata.Columns) {
                    if (columna.HeaderText != "" && columna.Visible)
                        dt.Columns.Add(columna.HeaderText, typeof(string));
                }

                foreach (DataGridViewRow row in dgvdata.Rows) {
                    if (row.Visible)
                        dt.Rows.Add(new object[] {
                            row.Cells[2].Value.ToString(),
                            row.Cells[3].Value.ToString(),
                            row.Cells[4].Value.ToString(),
                            row.Cells[6].Value.ToString(),
                            row.Cells[7].Value.ToString(),
                            row.Cells[8].Value.ToString(),
                            row.Cells[9].Value.ToString(),
                            row.Cells[11].Value.ToString(),

                        });
                }

                SaveFileDialog savefile = new SaveFileDialog();
                savefile.FileName = string.Format("ReporteProducto_{0}.xlsx",DateTime.Now.ToString("ddMMyyyyHHmmss"));
                savefile.Filter = "Excel Files | *.xlsx";

                if (savefile.ShowDialog() == DialogResult.OK) {

                    try {
                        XLWorkbook wb = new XLWorkbook();
                        var hoja = wb.Worksheets.Add(dt, "Informe");
                        hoja.ColumnsUsed().AdjustToContents();
                        wb.SaveAs(savefile.FileName);
                        MessageBox.Show("Reporte Generado", "Mensaje", MessageBoxButtons.OK, MessageBoxIcon.Information);

                    }
                    catch {
                        MessageBox.Show("Error al generar reporte", "Mensaje", MessageBoxButtons.OK, MessageBoxIcon.Exclamation);
                    }

                }

            }
        }

        private void txtnombre_KeyPress(object sender, KeyPressEventArgs e)
        {
            // Product names are free text: no characters are blocked.
        }

        private void txtdescripcion_KeyPress(object sender, KeyPressEventArgs e)
        {
            // Product descriptions are free text: no characters are blocked.
        }

        private void txtcodigo_KeyPress(object sender, KeyPressEventArgs e)
        {
            // Codes may contain letters: no characters are blocked.
        }

        private sealed class SalePriceDialog : SetupDialog
        {
            public decimal Price { get; private set; }

            public SalePriceDialog(string product, string currentPrice)
                : base("Cambiar precio", $"Nuevo precio de venta de {product}. Precio actual: {currentPrice}")
            {
                StartPosition = FormStartPosition.CenterParent;
                ShowInTaskbar = false;

                TextBox box = AddField("Precio de venta:", 11);
                box.KeyPress += (s, e) => e.Handled = !Amount.IsAllowedKey(e.KeyChar);

                Button accept = new Button { Text = "Cambiar precio" };
                accept.Click += (s, e) =>
                {
                    if (Amount.TryParse(box.Text, out decimal price) && price > 0)
                    {
                        Price = price;
                        DialogResult = DialogResult.OK;
                    }
                    else
                    {
                        Warn("Precio de venta - Ingrese un monto entre 0.01 y " + CN_Venta.MaxAmount.ToString("0.00") +
                            " (sin separador de miles).");
                    }
                };
                AddButtons(accept);
            }
        }
    }
}
