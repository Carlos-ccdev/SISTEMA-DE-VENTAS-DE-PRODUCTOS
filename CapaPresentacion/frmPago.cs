using CapaEntidad;
using CapaNegocio;
using CapaPresentacion.Utilidades;
using AForge.Video;
using AForge.Video.DirectShow;
using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;


namespace CapaPresentacion
{
    public partial class frmPago : Form
    {
        private Usuario _Usuario;
        private Venta _venta;
        private Pago _pago;
        private VideoCaptureDevice videoSource;
        private bool camaraActiva = false;

        public bool PagoExitoso { get; private set; }
        public string MetodoPago { get; set; }
        // Bank transaction number typed by the cashier in charge mode
        public string TransactionNumber { get; private set; }

        private TextBox txtTransactionNumber;
        private TextBox txtPaymentTransaction;
        private GroupBox paymentBox;
        private DocumentSearch search;
        private readonly Label paymentNote = new Label { AutoSize = true, BackColor = Color.White };

        public frmPago(Usuario usuario, Venta venta, bool chargeMode = false)
        {
            InitializeComponent();
            _Usuario = usuario;
            _venta = venta ?? throw new ArgumentNullException(nameof(venta));
            PagoExitoso = false;

            CargarDatosVenta();
            pictureBox2.SizeMode = PictureBoxSizeMode.Zoom;
            btndescargar.Enabled = false;

            // The camera is not used to charge or to look up payments
            btnCapturarFoto.Visible = false;

            if (chargeMode)
            {
                SetUpChargeMode();
            }
            else
            {
                btncrearventa.Visible = false; // Sales are charged from frmVentas
                SetUpLookupLayout();
                // The lookup starts empty instead of showing today's date and a zero total
                ClearPayment();
                search = new DocumentSearch(txtbusqueda, text => new CN_DocumentSearch().Sales(text),
                    LoadPayment, ClearPayment);
            }
        }

        // Same structure as the sale detail screen: search, information blocks and actions at the bottom
        private void SetUpLookupLayout()
        {
            label9.Text = "Consultar pago";
            pictureBox1.Visible = false; // The business QR is only shown while charging
            pictureBox2.Visible = false; // No payment stores a receipt photo

            paymentBox = new GroupBox()
            {
                Text = "Información Pago",
                BackColor = Color.White,
                Font = groupBox1.Font,
                Bounds = new Rectangle(groupBox2.Left, groupBox2.Bottom + 8, groupBox2.Width, groupBox1.Height)
            };

            // Reuses the label and field positions of the sale block
            label1.Location = label3.Location;
            txttotalpagar.Location = txtfecha.Location;
            txttotalpagar.ReadOnly = true;
            Label transactionLabel = new Label()
            {
                Text = "Método / Transacción:",
                AutoSize = true,
                Location = label4.Location,
                Font = label4.Font
            };
            txtPaymentTransaction = new TextBox()
            {
                ReadOnly = true,
                Bounds = txttipodocumento.Bounds,
                Font = txttipodocumento.Font
            };
            paymentBox.Controls.AddRange(new Control[] { label1, txttotalpagar, transactionLabel, txtPaymentTransaction });
            Controls.Add(paymentBox);
            paymentBox.BringToFront();

            FormLayout.RowEndingAt(btnborrar.Right, FormLayout.CenterOf(btnbuscar),
                label26, txtbusqueda, btnbuscar, btnborrar);
            AlignColumns(groupBox1, (label3, txtfecha, 1), (label4, txttipodocumento, 1), (label2, txtusuario, 1));
            AlignColumns(groupBox2, (label14, txtdoccliente, 1), (label15, txtnombrecliente, 2));
            AlignColumns(paymentBox, (transactionLabel, txtPaymentTransaction, 1), (label1, txttotalpagar, 1));

            FormLayout.FitButton(btndescargar);
            btndescargar.Location = new Point(groupBox2.Right - btndescargar.Width,
                label10.Bottom - btndescargar.Height - 12);
            pictureBox2.SetBounds(paymentBox.Left, paymentBox.Bottom + 8, paymentBox.Width,
                btndescargar.Top - paymentBox.Bottom - 16);

            paymentNote.Location = new Point(pictureBox2.Left, pictureBox2.Top);
            Controls.Add(paymentNote);
            paymentNote.BringToFront();

            FormLayout layout = new FormLayout(this, label10.Bounds, new Size(label10.Width, 560), 12);
            layout.Set(Fit.Wide | Fit.Tall, label10, pictureBox2);
            layout.Set(Fit.Wide, groupBox1, groupBox2, paymentBox);
            layout.Set(Fit.Right, label26, txtbusqueda, btnbuscar, btnborrar);
            layout.Set(Fit.Right | Fit.Bottom, btndescargar);
        }

        // Every block shares the same three columns, which keep their proportion when the form grows
        private void AlignColumns(GroupBox box, params (Label Label, Control Field, int Span)[] cells)
        {
            const int padding = 16;
            int labelTop = label3.Top, fieldTop = txtfecha.Top;
            foreach (var cell in cells)
                cell.Label.Anchor = cell.Field.Anchor = AnchorStyles.Top | AnchorStyles.Left;

            EventHandler arrange = (s, e) =>
            {
                int column = (box.Width - 4 * padding) / 3;
                int left = padding;
                foreach (var cell in cells)
                {
                    int width = cell.Span * column + (cell.Span - 1) * padding;
                    cell.Label.Location = new Point(left, labelTop);
                    cell.Field.SetBounds(left, fieldTop, width, cell.Field.Height);
                    left += width + padding;
                }
            };
            box.Resize += arrange;
            arrange(box, EventArgs.Empty);
        }

        // Turns the form into a modal screen that shows the QR and asks for the transaction number.
        // It saves nothing: the caller registers the sale when the result is OK.
        private void SetUpChargeMode()
        {
            foreach (Control control in new Control[] { label10, label26, txtbusqueda, btnbuscar, btnborrar,
                         groupBox1, groupBox2, pictureBox2, btndescargar })
                control.Visible = false;

            // Without an uploaded business QR the charge cannot be confirmed
            byte[] businessQr = new CN_Negocio().GetPaymentQr();
            if (businessQr != null)
            {
                using (MemoryStream stream = new MemoryStream(businessQr))
                using (Image image = Image.FromStream(stream))
                {
                    pictureBox1.Image = new Bitmap(image);
                }
            }

            Text = "Cobro por QR";
            BackColor = Color.White;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterScreen;
            MaximizeBox = false;
            MinimizeBox = false;
            ClientSize = new Size(820, 660);

            pictureBox1.SizeMode = PictureBoxSizeMode.Zoom;
            pictureBox1.SetBounds(20, 20, 420, 620);

            label9.Text = "Cobro por QR";
            label9.Location = new Point(470, 40);
            label1.Text = "Total a cobrar:";
            label1.Location = new Point(470, 110);
            txttotalpagar.Font = new Font("Microsoft Sans Serif", 20F);
            txttotalpagar.SetBounds(470, 135, 320, 40);
            txttotalpagar.TabStop = false;

            Label instructions = new Label()
            {
                Text = "Cuando el cliente pague, verifique el monto en la app del banco y escriba el número de transacción:",
                Location = new Point(470, 220),
                Size = new Size(320, 60)
            };
            txtTransactionNumber = new TextBox() { Location = new Point(470, 285), Width = 320, MaxLength = 50, TabIndex = 0 };

            btncrearventa.Text = "Confirmar cobro";
            btncrearventa.SetBounds(470, 340, 180, 44);
            btncrearventa.TabIndex = 1;
            btncrearventa.Enabled = false;

            Button cancel = new Button() { Text = "Cancelar", Location = new Point(670, 340), Size = new Size(120, 44), TabIndex = 2, DialogResult = DialogResult.Cancel };

            txtTransactionNumber.TextChanged += (s, e) => btncrearventa.Enabled = CN_Texto.Code(txtTransactionNumber.Text).Length > 0;
            Controls.AddRange(new Control[] { instructions, txtTransactionNumber, cancel });
            AcceptButton = btncrearventa;
            CancelButton = cancel;
            ActiveControl = txtTransactionNumber;

            if (businessQr == null)
            {
                pictureBox1.Visible = false;
                Controls.Add(new Label()
                {
                    Text = "Primero suba su QR de cobro en Datos del negocio.",
                    Bounds = pictureBox1.Bounds,
                    TextAlign = ContentAlignment.MiddleCenter,
                    Font = new Font("Microsoft Sans Serif", 14F)
                });
                // The confirm button is only enabled by typing here
                txtTransactionNumber.Enabled = false;
                ActiveControl = cancel;
            }
        }

        // Evento que carga la información de la venta cuando el formulario se carga
        private void frmPago_Load(object sender, EventArgs e)
        {
            if (MetodoPago == "Efectivo")
            {
                paymentNote.Text = "Pago realizado en efectivo.";
                btnCapturarFoto.Enabled = false;
            }
            else if (MetodoPago == "QR")
            {
                btnCapturarFoto.Enabled = true;
            }
        }


        // Evento para asegurarse de detener la cámara cuando se cierra el formulario
        private void frmPago_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (videoSource != null && videoSource.IsRunning)
            {
                videoSource.SignalToStop();
                videoSource = null;
            }
        }

        // Método que selecciona la cámara y comienza a mostrar el video en tiempo real
       
        private Venta venta;
        private void btntomarfoto_Click(object sender, EventArgs e)
        {
            if (!camaraActiva)
            {
                FilterInfoCollection videoDevices = new FilterInfoCollection(FilterCategory.VideoInputDevice);
                if (videoDevices.Count > 0)
                {
                    videoSource = new VideoCaptureDevice(videoDevices[0].MonikerString);
                    videoSource.NewFrame += videoSource_NewFrame;
                    videoSource.Start();
                    camaraActiva = true;
                    btnCapturarFoto.Text = "Capturar Foto";
                }
                else
                {
                    MessageBox.Show("No hay cámara disponible", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
            else
            {
                if (videoSource != null && videoSource.IsRunning)
                {
                    videoSource.SignalToStop();
                    camaraActiva = false;
                    btnCapturarFoto.Text = "Tomar Foto";
                }
            }
        }

        // Evento para actualizar la imagen del PictureBox con el fotograma capturado por la cámara
        private void videoSource_NewFrame(object sender, NewFrameEventArgs eventArgs)
        {
            if (pictureBox2.InvokeRequired)
            {
                pictureBox2.Invoke(new Action(() =>
                {
                    pictureBox2.Image = (Bitmap)eventArgs.Frame.Clone();
                }));
            }
            else
            {
                pictureBox2.Image = (Bitmap)eventArgs.Frame.Clone();
            }
        }
        // Método del botón para capturar la foto y registrar el pago

        // Método que carga los datos de la venta en los controles correspondientes
        private void CargarDatosVenta() 
        {
            if (_venta != null)
            {
                txtfecha.Text = _venta.FechaRegistro;
                txttipodocumento.Text = _venta.TipoDocumento;
                txtusuario.Text = _Usuario?.NombreCompleto ?? "Usuario desconocido";
                txtdoccliente.Text = _venta.DocumentoCliente;
                txtnombrecliente.Text = _venta.NombreCliente;
                txttotalpagar.Text = _venta.MontoTotal.ToString("0.00");

                if (_pago != null)
                {
                    if (_pago.MetodoPago == "QR" && _pago.ComprobanteQR != null)
                    {
                        using (MemoryStream ms = new MemoryStream(_pago.ComprobanteQR))
                        {
                            pictureBox2.Image = Image.FromStream(ms);
                        }
                    }
                    else if (_pago.MetodoPago == "Efectivo")
                    {
                        paymentNote.Text = "Pago realizado en efectivo.";
                    }
                }
            }
        }

        // Confirms the charge; only reachable in charge mode
        private void btncrearventa_Click(object sender, EventArgs e)
        {
            TransactionNumber = CN_Texto.Code(txtTransactionNumber.Text);
            PagoExitoso = true;
            DialogResult = DialogResult.OK;
        }

        // Looks up the payment of a sale by its document number
        private void btnbuscar_Click(object sender, EventArgs e)
        {
            search.Submit();
        }

        private void LoadPayment(DocumentSuggestion suggestion)
        {
            // Nothing from the previous search may stay on screen
            ClearPayment();
            try
            {
                _pago = new CN_Pago().GetBySale(suggestion.Id);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"No se pudo consultar el pago: {ex.Message}", "Buscar", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            if (_pago == null)
            {
                MessageBox.Show("No se encontró la venta seleccionada.", "Buscar", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            txttipodocumento.Text = _pago.oVenta.TipoDocumento;
            txtusuario.Text = _pago.oVenta.oUsuario.NombreCompleto;
            txtdoccliente.Text = _pago.DocumentoCliente;
            txtnombrecliente.Text = _pago.NombreCliente;
            txttotalpagar.Text = _pago.TotalAPagar.ToString("0.00");
            txtfecha.Text = _pago.FechaRegistro.ToString("yyyy-MM-dd");
            txtPaymentTransaction.Text = _pago.MetodoPago != "QR" ? _pago.MetodoPago
                : _pago.IdPago == 0 ? "QR (sin registro de pago)" : _pago.NumeroTransaccion;
            if (_pago.oVenta.Anulada)
            {
                paymentBox.Text = "Información Pago - VENTA ANULADA";
                paymentBox.ForeColor = Color.Firebrick;
            }

            if (_pago.ComprobanteQR != null)
            {
                using (MemoryStream ms = new MemoryStream(_pago.ComprobanteQR))
                using (Image image = Image.FromStream(ms))
                {
                    pictureBox2.Image = new Bitmap(image);
                }
            }
            else if (_pago.MetodoPago == "Efectivo")
            {
                paymentNote.Text = "Pago realizado en efectivo.";
            }

            btndescargar.Enabled = true;
        }

        private void ClearPayment()
        {
            _pago = null;
            txtfecha.Clear();
            txttipodocumento.Clear();
            txtusuario.Clear();
            txtdoccliente.Clear();
            txtnombrecliente.Clear();
            txttotalpagar.Clear();
            txtPaymentTransaction.Clear();
            paymentBox.Text = "Información Pago";
            paymentBox.ForeColor = SystemColors.ControlText;
            pictureBox2.Image = null;
            paymentNote.Text = "";
            btndescargar.Enabled = false;
        }

        // Método para limpiar los campos de búsqueda
        private void btnborrar_Click(object sender, EventArgs e)
        {
            txtbusqueda.Clear();
            ClearPayment();
        }

        // Downloads the boleta or factura of the sale behind the payment
        private void btndescargar_Click(object sender, EventArgs e)
        {
            if (_pago == null)
            {
                MessageBox.Show("No se encontraron datos para generar el PDF.", "Mensaje", MessageBoxButtons.OK, MessageBoxIcon.Exclamation);
                return;
            }

            using (frmDetalleVenta detail = new frmDetalleVenta())
            {
                detail.ExportPdf(_pago.NumeroDocumento);
            }
        }

        private void txtbusqueda_KeyPress(object sender, KeyPressEventArgs e)
        {
            if (!char.IsDigit(e.KeyChar) && !char.IsControl(e.KeyChar))
            {
                e.Handled = true; // Solo permite números
            }
            // Bloquea si ya hay 5 dígitos
            if (char.IsDigit(e.KeyChar) && txtbusqueda.Text.Length >= 5)
            {
                e.Handled = true;
            }
        }

        private void txtbusqueda_TextChanged(object sender, EventArgs e)
        {

        }
    }
}




