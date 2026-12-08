using CapaEntidad;
using CapaNegocio;
using CapaPresentacion.Modales;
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
    public partial class frmCompras : Form
    {

        private Usuario _Usuario;

        public frmCompras(Usuario oUsuario = null)
        {
            _Usuario = oUsuario;
            InitializeComponent();
            txtcantidad = quantityBox = QuantityBox.Replace(txtcantidad);
            SetUpLayout();
            productSearch = SetUpProductSearch();
        }

        private ProductSearch productSearch;
        private QuantityBox quantityBox;

        private ProductSearch SetUpProductSearch()
        {
            return new ProductSearch(txtcodproducto, product =>
            {
                txtcodproducto.Text = product.Codigo;
                txtcodproducto.BackColor = Color.Honeydew;
                txtidproducto.Text = product.IdProducto.ToString();
                txtproducto.Text = product.Nombre;
                txtpreciocompra.Select();
            });
        }

        private void SetUpLayout()
        {
            // The full words do not fit above these narrow fields
            label6.Text = "P. Compra:";
            label7.Text = "P. Venta:";
            btnregistrar.IconSize = 20;
            FormLayout.FitButton(btnregistrar);
            FormLayout layout = new FormLayout(this, label10.Bounds, new Size(label10.Width, 504), 12);
            FormLayout.StretchInside(txtnombreproveedor);
            FormLayout.StretchInside(txtproducto);
            FormLayout.PinRight(label5, label6, label7, txtpreciocompra, txtprecioventa, txtcantidad);
            layout.Set(Fit.Wide | Fit.Tall, label10, dgvdata);
            layout.Set(Fit.Wide, groupBox2, groupBox3);
            layout.Set(Fit.Right, btnagregarproducto);
            layout.Set(Fit.Right | Fit.Bottom, label1, txttotalpagar, btnregistrar);
        }

        private void frmCompras_Load(object sender, EventArgs e)
        {
            cbotipodocumento.Items.Add(new OpcionCombo() { Valor = "Boleta", Texto = "Boleta" });
            cbotipodocumento.Items.Add(new OpcionCombo() { Valor = "Factura", Texto = "Factura" });
            cbotipodocumento.DisplayMember = "Texto";
            cbotipodocumento.ValueMember = "Valor";
            cbotipodocumento.SelectedIndex = 0;

            txtfecha.Text = DateTime.Now.ToString("dd/MM/yyyy");

            txtidproveedor.Text = "0";
            txtidproducto.Text = "0";
        }

        private void btnbuscarproveedor_Click(object sender, EventArgs e)
        {
            using (var modal = new mdProveedor()) {
                var result = modal.ShowDialog();

                if (result == DialogResult.OK)
                {
                    txtidproveedor.Text = modal._Proveedor.IdProveedor.ToString();
                    txtdocproveedor.Text = modal._Proveedor.Documento;
                    txtnombreproveedor.Text = modal._Proveedor.RazonSocial;
                }
                else {
                    txtdocproveedor.Select();
                }

            }
        }

        private void btnbuscarproducto_Click(object sender, EventArgs e)
        {
            using (var modal = new mdProducto())
            {
                var result = modal.ShowDialog();

                if (result == DialogResult.OK)
                {
                    txtidproducto.Text = modal._Producto.IdProducto.ToString();
                    txtcodproducto.Text = modal._Producto.Codigo;
                    txtproducto.Text = modal._Producto.Nombre;
                    txtpreciocompra.Select();
                }
                else
                {
                    txtcodproducto.Select();
                }

            }
        }

        private void txtcodproducto_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyData == Keys.Enter) {

                if (productSearch.TryPickSelected())
                {
                    e.SuppressKeyPress = true;
                    return;
                }

                Producto oProducto = new CN__Producto().Listar().Where(p => p.Estado && CN_Texto.Code(p.Codigo) == CN_Texto.Code(txtcodproducto.Text)).FirstOrDefault();

                if (oProducto != null)
                {
                    txtcodproducto.BackColor = Color.Honeydew;
                    txtidproducto.Text = oProducto.IdProducto.ToString();
                    txtproducto.Text = oProducto.Nombre;
                    txtpreciocompra.Select();
                }
                else {
                    txtcodproducto.BackColor = Color.MistyRose;
                    txtidproducto.Text = "0";
                    txtproducto.Text = "";
                }


            }
        }

        private void btnagregarproducto_Click(object sender, EventArgs e)
        {
            decimal preciocompra;
            decimal precioventa;

            if (int.Parse(txtidproducto.Text) == 0)
            {
                MessageBox.Show("Debe seleccionar un producto", "Mensaje", MessageBoxButtons.OK, MessageBoxIcon.Exclamation);
                return;
            }

            int cantidad;
            if (!quantityBox.TryGet(out cantidad))
                return;

            if (!TryPrice(txtpreciocompra, "Precio Compra", out preciocompra) ||
                !TryPrice(txtprecioventa, "Precio Venta", out precioventa))
                return;

            if (precioventa < preciocompra)
            {
                MessageBox.Show("El precio de venta no puede ser menor al precio de compra", "Mensaje", MessageBoxButtons.OK, MessageBoxIcon.Exclamation);
                return;
            }
            if (precioventa < preciocompra * 1.05m)
            {
                MessageBox.Show("El precio de venta es muy cercano al de compra. Verifique el margen de ganancia.", "Advertencia", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }


            foreach (DataGridViewRow fila in dgvdata.Rows)
            {
                if (fila.Cells["IdProducto"].Value.ToString() == txtidproducto.Text)
                {
                    MessageBox.Show("El producto ya está en la lista. Quítelo para cambiar la cantidad o los precios.",
                        "Mensaje", MessageBoxButtons.OK, MessageBoxIcon.Exclamation);
                    return;
                }
            }

            // Prices have at most 2 decimals and quantities are whole, so the subtotal is exact
            decimal subtotal = cantidad * preciocompra;
            if (Convert.ToDecimal(txttotalpagar.Text.Length == 0 ? "0" : txttotalpagar.Text) + subtotal > CN_Venta.MaxAmount)
            {
                MessageBox.Show("El total de la compra supera el máximo permitido (" + CN_Venta.MaxAmount.ToString("0.00") + ").",
                    "Mensaje", MessageBoxButtons.OK, MessageBoxIcon.Exclamation);
                return;
            }

            dgvdata.Rows.Add(new object[] {
                txtidproducto.Text,
                txtproducto.Text,
                preciocompra.ToString("0.00"),
                precioventa.ToString("0.00"),
                cantidad.ToString(),
                subtotal.ToString("0.00")
            });

            calcularTotal();
            limpiarProducto();
            txtcodproducto.Select();
        }

        private bool TryPrice(TextBox box, string name, out decimal price)
        {
            if (Amount.TryParse(box.Text, out price) && price > 0)
                return true;

            MessageBox.Show(name + " - Ingrese un monto entre 0.01 y " + CN_Venta.MaxAmount.ToString("0.00") +
                ", con máximo 2 decimales y sin separador de miles.", "Mensaje", MessageBoxButtons.OK, MessageBoxIcon.Exclamation);
            box.Select();
            return false;
        }

        private void limpiarProducto()
        {
            txtidproducto.Text = "0";
            txtcodproducto.Text = "";
            txtcodproducto.BackColor = Color.White;
            txtproducto.Text = "";
            txtpreciocompra.Text = "";
            txtprecioventa.Text = "";
            quantityBox.Reset();
        }

        private void calcularTotal()
        {
            decimal total = 0;
            if (dgvdata.Rows.Count > 0)
            {
                foreach (DataGridViewRow row in dgvdata.Rows)
                    total += Convert.ToDecimal(row.Cells["SubTotal"].Value.ToString());
            }
            txttotalpagar.Text = total.ToString("0.00");
        }

        private void dgvdata_CellPainting(object sender, DataGridViewCellPaintingEventArgs e)
        {
            if (e.RowIndex < 0)
                return;

            if (e.ColumnIndex == 6)
            {

                e.Paint(e.CellBounds, DataGridViewPaintParts.All);

                var w = Properties.Resources.delete25.Width;
                var h = Properties.Resources.delete25.Height;
                var x = e.CellBounds.Left + (e.CellBounds.Width - w) / 2;
                var y = e.CellBounds.Top + (e.CellBounds.Height - h) / 2;

                e.Graphics.DrawImage(Properties.Resources.delete25, new Rectangle(x, y, w, h));
                e.Handled = true;
            }
        }

        private void dgvdata_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {

            if (dgvdata.Columns[e.ColumnIndex].Name == "btneliminar")
            {
                int indice = e.RowIndex;

                if (indice >= 0)
                {
                    dgvdata.Rows.RemoveAt(indice);
                    calcularTotal();
                }
            }
        }

        private void txtpreciocompra_KeyPress(object sender, KeyPressEventArgs e)
        {
            e.Handled = !Amount.IsAllowedKey(e.KeyChar);
        }

        private void txtprecioventa_KeyPress(object sender, KeyPressEventArgs e)
        {
            e.Handled = !Amount.IsAllowedKey(e.KeyChar);
        }

        private void btnregistrar_Click(object sender, EventArgs e)
        {
           

            if (Convert.ToInt32(txtidproveedor.Text) == 0)
            {
                MessageBox.Show("Debe seleccionar un proveedor", "Mensaje", MessageBoxButtons.OK, MessageBoxIcon.Exclamation);
                return;
            }

            if (dgvdata.Rows.Count < 1)
            {
                MessageBox.Show("Debe ingresar productos en la compra", "Mensaje", MessageBoxButtons.OK, MessageBoxIcon.Exclamation);
                return;
            }

            DataTable detalle_compra = new DataTable();

            detalle_compra.Columns.Add("IdProducto", typeof(int));
            detalle_compra.Columns.Add("PrecioCompra", typeof(decimal));
            detalle_compra.Columns.Add("PrecioVenta", typeof(decimal));
            detalle_compra.Columns.Add("Cantidad", typeof(int));
            detalle_compra.Columns.Add("MontoTotal", typeof(decimal));

            foreach (DataGridViewRow row in dgvdata.Rows) {
            detalle_compra.Rows.Add(
                Convert.ToInt32(row.Cells["IdProducto"].Value),
                Convert.ToDecimal(row.Cells["PrecioCompra"].Value),
                Convert.ToDecimal(row.Cells["PrecioVenta"].Value),
                Convert.ToInt32(row.Cells["Cantidad"].Value),
                Convert.ToDecimal(row.Cells["SubTotal"].Value)
                );


                //detalle_compra.Rows.Add(
                //    new object[] {
                //       Convert.ToInt32(row.Cells["IdProducto"].Value.ToString()),
                //       row.Cells["PrecioCompra"].Value.ToString(),
                //       row.Cells["PrecioVenta"].Value.ToString(),
                //       row.Cells["Cantidad"].Value.ToString(),
                //       row.Cells["SubTotal"].Value.ToString()
                //    });

            }

            int idcorrelativo = new CN_Compra().ObtenerCorrelativo();
            string numerodocumento = string.Format("{0:00000}", idcorrelativo);

            Compra oCompra = new Compra()
            {
                oUsuario = new Usuario() {IdUsuario = _Usuario.IdUsuario },
                oProveedor = new Proveedor() { IdProveedor = Convert.ToInt32(txtidproveedor.Text) },
                TipoDocumento = ((OpcionCombo)cbotipodocumento.SelectedItem).Texto,
                NumeroDocumento = numerodocumento,
                MontoTotal = Convert.ToDecimal(txttotalpagar.Text)
            };

            string mensaje = string.Empty;
            bool respuesta = new CN_Compra().Registrar(oCompra,detalle_compra, out mensaje);

            if (respuesta)
            {
                var result = MessageBox.Show("Numero de compra generada:\n" + numerodocumento + "\n\n¿Desea copiar al portapapeles?", "Mensaje", MessageBoxButtons.YesNo, MessageBoxIcon.Information);

                if (result == DialogResult.Yes)
                    Clipboard.SetText(numerodocumento);

                txtidproveedor.Text = "0";
                txtdocproveedor.Text = "";
                txtnombreproveedor.Text = "";
                dgvdata.Rows.Clear();
                calcularTotal();
                
            }
            else {
                MessageBox.Show(mensaje, "Mensaje", MessageBoxButtons.OK, MessageBoxIcon.Exclamation);
            }

        }
    }
}
