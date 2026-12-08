
using CapaEntidad;
using CapaNegocio;
using CapaPresentacion.Modales;
using CapaPresentacion.Utilidades;
using System;
using System.Data;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace CapaPresentacion
{
    public partial class frmVentas : Form
    {
        private Usuario _Usuario;
        private string _MetodoPago;




        // ============================
        // CONSTRUCTORES
        // ============================
        public frmVentas(Usuario oUsuario = null)
        {
            _Usuario = oUsuario;
            InitializeComponent();
            txtcantidad = quantityBox = QuantityBox.Replace(txtcantidad);
            SetUpLayout();
            productSearch = SetUpProductSearch();
        }

        public frmVentas(string metodoPago = null)
        {
            InitializeComponent();
            _MetodoPago = metodoPago;
            txtcantidad = quantityBox = QuantityBox.Replace(txtcantidad);
            SetUpLayout();
            productSearch = SetUpProductSearch();
        }

        // ============================
        // LOAD
        // ============================

        private ProductSearch productSearch;
        private QuantityBox quantityBox;

        private ProductSearch SetUpProductSearch()
        {
            return new ProductSearch(txtcodproducto, product =>
            {
                txtcodproducto.BackColor = Color.Honeydew;
                CargarProductoSeleccionado(product);
            });
        }

        private void SetUpLayout()
        {
            FormLayout layout = new FormLayout(this, label10.Bounds, label10.Size, 8);
            FormLayout.StretchInside(txtnombrecliente);
            FormLayout.StretchInside(txtproducto);
            FormLayout.PinRight(label5, label6, label7, txtprecio, txtstock, txtcantidad);
            layout.Set(Fit.Wide | Fit.Tall, label10, dgvdata);
            layout.Set(Fit.Wide, groupBox2, groupBox3);
            layout.Set(Fit.Right, btnagregarproducto, cbometodopago, label1, txttotalpagar, label13, txtpagocon,
                label16, txtcambio, btnpagarqr, btncrearventa);
        }

        private void frmVentas_Load(object sender, EventArgs e)
        {
            try
            {
                // Tipo de documento
                cbotipodocumento.Items.Add(new OpcionCombo() { Valor = "Nota de venta", Texto = "Nota de venta" });
                cbotipodocumento.DisplayMember = "Texto";
                cbotipodocumento.ValueMember = "Valor";
                cbotipodocumento.SelectedIndex = 0;

                // Fecha
                txtfecha.Text = DateTime.Now.ToString("dd/MM/yyyy");

                // Campos iniciales
                txtidproducto.Text = "0";
                cbometodopago.SelectedIndex = 0;
                txtpagocon.Text = "";
                txtcambio.Text = "";
                txttotalpagar.Text = "0";
                txtnombrecliente.Text = CN_Cliente.GenericName;

                // Si viene el método desde frmPago
                if (!string.IsNullOrEmpty(_MetodoPago))
                    cbometodopago.SelectedItem = _MetodoPago;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error cargando formulario: " + ex.Message);
            }
        }
        // ============================
        // BUSCAR CLIENTE
        // ============================
        #region Buscar Cliente / Producto
        private void btnbuscarcliente_Click(object sender, EventArgs e)
        {
           try
            {
                using (var modal = new mdCliente())
                {
                    if (modal.ShowDialog() == DialogResult.OK)
                    {
                        txtdocumentocliente.Text = modal._Cliente.Documento;
                        txtnombrecliente.Text = modal._Cliente.NombreCompleto;
                        txtcodproducto.Select();
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error al seleccionar cliente: " + ex.Message);
            }
        }

        private void btnbuscarproducto_Click(object sender, EventArgs e)
        {
            try
            {
                using (var modal = new mdProducto())
                {
                    if (modal.ShowDialog() == DialogResult.OK)
                    {
                        CargarProductoSeleccionado(modal._Producto);
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error al seleccionar producto: " + ex.Message);
            }
        }
        private void CargarProductoSeleccionado(Producto p)
        {
            txtidproducto.Text = p.IdProducto.ToString();
            txtcodproducto.Text = p.Codigo;
            txtproducto.Text = p.Nombre;
            txtprecio.Text = p.PrecioVenta.ToString("0.00");
            txtstock.Text = p.Stock.ToString();
            txtcantidad.Select();
        }

        private void txtcodproducto_KeyDown(object sender, KeyEventArgs e)
        {
            try
            {
                if (e.KeyData != Keys.Enter) return;

                if (productSearch.TryPickSelected())
                {
                    e.SuppressKeyPress = true;
                    return;
                }

                Producto oProducto = new CN__Producto()
                    .Listar()
                    .Where(p => p.Estado && CN_Texto.Code(p.Codigo) == CN_Texto.Code(txtcodproducto.Text))
                    .FirstOrDefault();

                if (oProducto != null)
                {
                    txtcodproducto.BackColor = Color.Honeydew;
                    CargarProductoSeleccionado(oProducto);
                }
                else
                {
                    txtcodproducto.BackColor = Color.MistyRose;
                    limpiarProducto();
                }
            }
            catch
            {
                MessageBox.Show("Error buscando producto.");
            }
        }
        #endregion

        #region Agregar / Quitar productos
        private void btnagregarproducto_Click(object sender, EventArgs e)
        {
            try
            {
                // Validar producto
                if (!int.TryParse(txtidproducto.Text, out int idprod) || idprod == 0)
                {
                    MessageBox.Show("Debe seleccionar un producto.", "Advertencia");
                    return;
                }

                // Validar precio
                if (!Amount.TryParse(txtprecio.Text, out decimal precio) || precio <= 0)
                {
                    MessageBox.Show("El producto no tiene un precio de venta válido. Registre una compra para asignarle precio.", "Error");
                    txtprecio.Select();
                    return;
                }

                // Validar stock
                if (!quantityBox.TryGet(out int cantidad)) return;

                if (Convert.ToInt32(txtstock.Text) < cantidad)
                {
                    MessageBox.Show("La cantidad supera al stock.", "Error");
                    return;
                }

                // Validar productos repetidos
                foreach (DataGridViewRow fila in dgvdata.Rows)
                {
                    if (fila.Cells["IdProducto"].Value.ToString() == txtidproducto.Text)
                    {
                        MessageBox.Show("El producto ya fue agregado.", "Error");
                        return;
                    }
                }

                decimal subtotal = cantidad * precio;
                decimal.TryParse(txttotalpagar.Text, out decimal totalActual);
                if (totalActual + subtotal > CN_Venta.MaxAmount)
                {
                    MessageBox.Show("El total de la venta supera el máximo permitido (" + CN_Venta.MaxAmount.ToString("0.00") + ").", "Error");
                    return;
                }

                // Add row (stock is deducted by usp_RegistrarVenta when the sale is confirmed)
                dgvdata.Rows.Add(new object[]
                {
                    txtidproducto.Text,
                    txtproducto.Text,
                    precio.ToString("0.00"),
                    cantidad.ToString(),
                    subtotal.ToString("0.00")
                });

                // Habilitar pagos
                if (dgvdata.Rows.Count == 1)
                    HabilitarControlesDePago(true);

                calcularTotal();
                limpiarProducto();
                txtcodproducto.Select();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error al agregar producto: " + ex.Message);
            }
        }

        private void dgvdata_CellPainting(object sender, DataGridViewCellPaintingEventArgs e)
        {
            if (e.RowIndex < 0) return;

            // Asumiendo que tu columna de eliminar es la 5 (index 5) - deja tal cual si coincide
            if (e.ColumnIndex == 5)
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
                int index = e.RowIndex;
                if (index >= 0)
                {
                    dgvdata.Rows.RemoveAt(index);
                    calcularTotal();

                    // Disable payment controls when the cart is empty
                    if (dgvdata.Rows.Count == 0)
                    {
                        cbometodopago.Enabled = false;
                        txtpagocon.Enabled = false;
                        txtcambio.Enabled = false;
                        btncrearventa.Enabled = false;
                        btnpagarqr.Enabled = false;
                        limpiarProducto();
                    }
                }
            }
        }
        #endregion

        #region Validaciones UI
        private void txtprecio_KeyPress(object sender, KeyPressEventArgs e)
        {
            e.Handled = !Amount.IsAllowedKey(e.KeyChar);
        }

        private void txtpagocon_KeyPress(object sender, KeyPressEventArgs e)
        {
            e.Handled = !Amount.IsAllowedKey(e.KeyChar);
        }

        private void calcularcambio()
        {
            if (!decimal.TryParse(txttotalpagar.Text, out decimal total)) return;

            if (string.IsNullOrWhiteSpace(txtpagocon.Text))
            {
                txtpagocon.Text = "0";
            }

            if (!Amount.TryParse(txtpagocon.Text, out decimal pagacon))
            {
                MessageBox.Show("El valor ingresado en 'Paga con' no es un número válido.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            if (pagacon < total)
            {
                MessageBox.Show("El monto con el que se paga no puede ser menor al total a pagar.", "Advertencia", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtcambio.Text = "0.00";
                return;
            }

            txtcambio.Text = (pagacon - total).ToString("0.00");
        }

        private void txtpagocon_Leave(object sender, EventArgs e)
        {
            if (!string.IsNullOrWhiteSpace(txtpagocon.Text) && txtpagocon.Text != "0")
                calcularcambio();
        }
        #endregion

        private void calcularTotal()
        {
            try
            {
                decimal total = 0;
                foreach (DataGridViewRow row in dgvdata.Rows)
                    total += Convert.ToDecimal(row.Cells["SubTotal"].Value.ToString());

                txttotalpagar.Text = total.ToString("0.00");
            }
            catch
            {
                txttotalpagar.Text = "0.00";
            }
        }

        private void limpiarProducto()
        {
            txtidproducto.Text = "0";
            txtcodproducto.Text = "";
            txtproducto.Text = "";
            txtprecio.Text = "";
            txtstock.Text = "";
            quantityBox.Reset();
        }


        // ============================
        // LIMPIAR FORMULARIO
        // ============================
        private void LimpiarFormulario()
        {
            txtdocumentocliente.Text = "";
            txtnombrecliente.Text = CN_Cliente.GenericName;
            txtpagocon.Text = "";
            txtcambio.Text = "";
            txttotalpagar.Text = "0";
            dgvdata.Rows.Clear();
            HabilitarControlesDePago(false);
        }
        private void HabilitarControlesDePago(bool estado)
        {
            bool isQr = cbometodopago.SelectedItem?.ToString() == "QR";

            cbometodopago.Enabled = estado;
            txtpagocon.Enabled = estado && !isQr;
            txtcambio.Enabled = estado && !isQr;
            btncrearventa.Enabled = estado && !isQr;
            btnpagarqr.Enabled = estado && isQr;
        }

        #region Método de pago: QR
        private void cbometodopago_SelectedIndexChanged(object sender, EventArgs e)
        {
            txtpagocon.Text = "";
            txtcambio.Text = "";
            HabilitarControlesDePago(dgvdata.Rows.Count > 0);
            cbometodopago.Enabled = true;
        }

        private void btnpagarqr_Click(object sender, EventArgs e)
        {
            RegistrarVenta("QR");
        }
        #endregion

        #region Crear Venta unificada
        private void btncrearventa_Click(object sender, EventArgs e)
        {
            try
            {
                RegistrarVenta(cbometodopago.SelectedItem.ToString());
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error al crear venta: " + ex.Message);
            }

        }

        private void RegistrarVenta(string metodoPago)
        {
            try
            {
                // Validar productos
                if (dgvdata.Rows.Count < 1)
                {
                    MessageBox.Show("Debe agregar productos.", "Error");
                    return;
                }

                // Validate the cash payment at confirmation time and compute the change from it,
                // so a short or outdated amount can never be registered.
                decimal total = decimal.Parse(txttotalpagar.Text);
                decimal amountPaid = 0;
                decimal change = 0;

                if (metodoPago == "Efectivo")
                {
                    if (!Amount.TryParse(txtpagocon.Text, out amountPaid))
                    {
                        MessageBox.Show("Ingrese un monto de pago válido, con máximo 2 decimales y sin separador de miles.", "Error");
                        txtpagocon.Select();
                        return;
                    }

                    if (amountPaid < total)
                    {
                        MessageBox.Show("El monto con el que se paga no puede ser menor al total a pagar.", "Advertencia",
                            MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        txtpagocon.Select();
                        return;
                    }

                    change = amountPaid - total;
                    txtcambio.Text = change.ToString("0.00");
                }

                string transactionNumber = null;
                if (metodoPago == "QR")
                {
                    using (frmPago chargeScreen = new frmPago(_Usuario, new Venta() { MontoTotal = total }, true))
                    {
                        if (chargeScreen.ShowDialog(this) != DialogResult.OK) return;
                        transactionNumber = chargeScreen.TransactionNumber;
                    }
                }

                // Crear objeto venta
                Venta oVenta = new Venta()
                {
                    oUsuario = _Usuario,
                    TipoDocumento = ((OpcionCombo)cbotipodocumento.SelectedItem).Texto,
                    DocumentoCliente = txtdocumentocliente.Text,
                    NombreCliente = txtnombrecliente.Text,
                    MontoTotal = total,
                    MontoPago = amountPaid,
                    MontoCambio = change,
                    MetodoPago = metodoPago,
                    NumeroTransaccion = transactionNumber,
                    FechaRegistro = DateTime.Now.ToString()
                };

                // Detalle venta
                DataTable detalle_venta = new DataTable();
                detalle_venta.Columns.Add("IdProducto", typeof(int));
                detalle_venta.Columns.Add("PrecioVenta", typeof(decimal));
                detalle_venta.Columns.Add("Cantidad", typeof(int));
                detalle_venta.Columns.Add("SubTotal", typeof(decimal));

                foreach (DataGridViewRow row in dgvdata.Rows)
                {
                    detalle_venta.Rows.Add(
                        Convert.ToInt32(row.Cells["IdProducto"].Value),
                        Convert.ToDecimal(row.Cells["Precio"].Value),
                        Convert.ToInt32(row.Cells["Cantidad"].Value),
                        Convert.ToDecimal(row.Cells["SubTotal"].Value)
                    );
                }

                // Registrar venta
                string mensaje = "";
                bool ventaRegistrada = new CN_Venta().Registrar(oVenta, detalle_venta, out mensaje);

                if (ventaRegistrada)
                {
                    // Cleared first, so nothing below can register the same cart again
                    LimpiarFormulario();
                    OfferSaleNote(oVenta.NumeroDocumento);
                }
                else
                {
                    MessageBox.Show("Error al registrar: " + mensaje);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error al registrar venta: " + ex.Message);
            }
        }

        // The sale is already registered: every message here has to keep that clear
        private void OfferSaleNote(string documentNumber)
        {
            if (MessageBox.Show("Venta registrada.\nN°: " + documentNumber + "\n\n¿Desea guardar la nota de venta en PDF?",
                    "Éxito", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;

            string registered = $"La venta N° {documentNumber} quedó registrada (no la registre de nuevo)";
            string path;
            while (true)
            {
                try
                {
                    Venta sale = new CN_Venta().ObtenerVenta(documentNumber);
                    if (sale.IdVenta == 0)
                        throw new InvalidOperationException("No se pudieron leer los datos de la venta.");

                    path = SaleNote.SaveAs(sale, this);
                    break;
                }
                catch (Exception ex)
                {
                    if (MessageBox.Show($"{registered}, pero no se pudo generar la nota de venta.\n\n{ex.Message}\n\n" +
                            "Si el archivo está abierto, ciérrelo, o elija otra carpeta u otro nombre. ¿Desea reintentar?",
                            "Mensaje", MessageBoxButtons.RetryCancel, MessageBoxIcon.Exclamation) != DialogResult.Retry)
                        return;
                }
            }

            // Null when the user cancelled the save dialog
            if (path == null)
                return;

            try
            {
                Process.Start(path);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"{registered}, pero no se pudo abrir la nota de venta guardada en {path}.\n\n{ex.Message}",
                    "Mensaje", MessageBoxButtons.OK, MessageBoxIcon.Exclamation);
            }
        }

        

        #endregion
    }
}
