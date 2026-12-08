using CapaEntidad;
using CapaNegocio;
using CapaPresentacion.Utilidades;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Drawing.Printing;
using ClosedXML.Excel; // Para el manejo de la impresión


namespace CapaPresentacion
{
    public partial class frmDetalleVenta : Form
    {
        // The sale on screen, or null
        private Venta _sale;

        // Null unless the signed in user may void sales
        private readonly Usuario _administrator;
        private readonly Label voidedNotice = new Label
        {
            AutoSize = false,
            AutoEllipsis = true,
            UseMnemonic = false,
            BackColor = Color.White,
            ForeColor = Color.Firebrick,
            Font = new Font("Microsoft Sans Serif", 11F, FontStyle.Bold),
            TextAlign = ContentAlignment.MiddleLeft,
            Visible = false
        };
        private readonly ToolTip voidedDetail = new ToolTip();
        // Same look as the other action buttons; only the icon marks it as destructive
        private readonly FontAwesome.Sharp.IconButton btnanular = new FontAwesome.Sharp.IconButton
        {
            Text = "Anular venta",
            IconChar = FontAwesome.Sharp.IconChar.Ban,
            IconColor = Color.Firebrick,
            IconSize = 17,
            TextImageRelation = TextImageRelation.ImageBeforeText,
            UseVisualStyleBackColor = true,
            Enabled = false
        };

        public frmDetalleVenta(Usuario administrator = null)
        {
            InitializeComponent();
            _administrator = administrator;
            SetUpLayout();
            search = new DocumentSearch(txtbusqueda, text => new CN_DocumentSearch().Sales(text),
                suggestion => LoadSale(), ClearSale);
        }

        private readonly DocumentSearch search;

        private void SetUpLayout()
        {
            FormLayout.RowEndingAt(btnborrar.Right, FormLayout.CenterOf(btnbuscar),
                label26, txtbusqueda, btnbuscar, btnborrar);
            txtmontototal.Width = txtmontopago.Width = txtmontocambio.Width = 90;
            FormLayout.Row(label5.Left, FormLayout.CenterOf(txtmontototal),
                label5, txtmontototal, label6, txtmontopago, label1, txtmontocambio);
            FormLayout layout = new FormLayout(this, label10.Bounds, new Size(label10.Width, 504), 12);
            FormLayout.StretchInside(txtusuario, txtnombrecliente);
            FormLayout.PinRight(txtnumerodocumento);
            layout.Set(Fit.Wide | Fit.Tall, label10, dgvdata);
            layout.Set(Fit.Wide, groupBox1, groupBox2);
            layout.Set(Fit.Right, label26, txtbusqueda, btnbuscar, btnborrar);
            layout.Set(Fit.Bottom, label5, txtmontopago, label6, txtmontototal, label1, txtmontocambio);
            layout.Set(Fit.Right | Fit.Bottom, btndescargar, btnimprimir);

            // The voided notice sits in the title row; the button for administrators shares the search row
            Rectangle title = layout.DesignOf(label9);
            Controls.Add(voidedNotice);
            voidedNotice.BringToFront();
            layout.Add(voidedNotice,
                Rectangle.FromLTRB(title.Right + 16, title.Top, layout.DesignOf(btnborrar).Right, title.Top + 28), Fit.Wide);
            Rectangle searchRow = layout.DesignOf(btnbuscar);
            Rectangle button = new Rectangle(layout.DesignOf(groupBox1).Left, searchRow.Top, 140, searchRow.Height);

            if (_administrator != null)
            {
                btnanular.Click += (s, e) => VoidSale();
                Controls.Add(btnanular);
                btnanular.BringToFront();
                layout.Add(btnanular, button, Fit.None);
            }
        }

        private void VoidSale()
        {
            if (_sale == null)
                return;

            string reason;
            using (VoidSaleDialog dialog = new VoidSaleDialog(_sale))
            {
                if (dialog.ShowDialog(this) != DialogResult.OK)
                    return;
                reason = dialog.Reason;
            }

            string number = _sale.NumeroDocumento;
            string message;
            bool done = new CN_Venta().Anular(_sale.IdVenta, _administrator.IdUsuario, reason, out message);
            MessageBox.Show(message, "Mensaje", MessageBoxButtons.OK, done ? MessageBoxIcon.Information : MessageBoxIcon.Exclamation);

            // Also after a rejection: the sale may have been voided from another computer
            txtbusqueda.Text = number;
            LoadSale();
        }

        private void ShowVoidState()
        {
            bool voided = _sale != null && _sale.Anulada;
            voidedNotice.Visible = voided;
            voidedNotice.Text = voided
                ? $"VENTA ANULADA el {_sale.FechaAnulacion:dd/MM/yyyy HH:mm} por {_sale.UsuarioAnulacion}. Motivo: {_sale.MotivoAnulacion}"
                : "";
            voidedDetail.SetToolTip(voidedNotice, voidedNotice.Text);
            btnanular.Enabled = _sale != null && !voided;
        }

        private void frmDetalleVenta_Load(object sender, EventArgs e)
        {
            txtbusqueda.Select();
        }

        // Generates the boleta or factura PDF of a sale without showing this screen
        public void ExportPdf(string documentNumber)
        {
            txtbusqueda.Text = documentNumber;
            if (LoadSale())
                btndescargar_Click(this, EventArgs.Empty);
        }

        private void btnbuscar_Click(object sender, EventArgs e)
        {
            search.Submit();
        }

        private bool LoadSale()
        {
            Venta oVenta;
            try
            {
                oVenta = new CN_Venta().ObtenerVenta(txtbusqueda.Text);
            }
            catch (Exception ex)
            {
                ClearSale();
                MessageBox.Show($"No se pudo leer la venta. Inténtelo de nuevo.\n\n{ex.Message}",
                    "Mensaje", MessageBoxButtons.OK, MessageBoxIcon.Exclamation);
                return false;
            }

            if (oVenta.IdVenta != 0)
            {
                txtnumerodocumento.Text = oVenta.NumeroDocumento;
                txtfecha.Text = oVenta.FechaRegistro;
                txttipodocumento.Text = oVenta.TipoDocumento;
                txtusuario.Text = oVenta.oUsuario.NombreCompleto;
                txtdoccliente.Text = oVenta.DocumentoCliente;
                txtnombrecliente.Text = oVenta.NombreCliente;

                dgvdata.Rows.Clear();
                foreach (Detalle_Venta dv in oVenta.oDetalle_Venta)
                {
                    dgvdata.Rows.Add(new object[] { dv.oProducto.Nombre, dv.PrecioVenta, dv.Cantidad, dv.SubTotal });
                }

                txtmontototal.Text = oVenta.MontoTotal.ToString("0.00");
                txtmontopago.Text = oVenta.MontoPago.ToString("0.00");
                txtmontocambio.Text = oVenta.MontoCambio.ToString("0.00");
                _sale = oVenta;
                ShowVoidState();
                return true;
            }

            ClearSale();
            MessageBox.Show("No se encontraron resultados", "Mensaje", MessageBoxButtons.OK, MessageBoxIcon.Exclamation);
            return false;
        }

        private void btnborrar_Click(object sender, EventArgs e)
        {
            txtbusqueda.Text = "";
            ClearSale();
            txtbusqueda.Focus();
        }

        private void ClearSale()
        {
            txtnumerodocumento.Text = "";
            txtfecha.Text = "";
            txttipodocumento.Text = "";
            txtusuario.Text = "";
            txtdoccliente.Text = "";
            txtnombrecliente.Text = "";
            dgvdata.Rows.Clear();
            txtmontototal.Text = "0.00";
            txtmontopago.Text = "0.00";
            txtmontocambio.Text = "0.00";
            _sale = null;
            ShowVoidState();
        }

        private void btndescargar_Click(object sender, EventArgs e)
        {
            if (_sale == null)
            {
                MessageBox.Show("No se encontraron resultados", "Mensaje", MessageBoxButtons.OK, MessageBoxIcon.Exclamation);
                return;
            }

            try
            {
                if (SaleNote.SaveAs(_sale) != null)
                    MessageBox.Show("Documento Generado", "Mensaje", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error al generar el documento: {ex.Message}", "Mensaje", MessageBoxButtons.OK, MessageBoxIcon.Exclamation);
            }
        }
        private void btnimprimir_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrEmpty(txtnumerodocumento.Text))
            {
                MessageBox.Show("No se encontraron datos para exportar", "Mensaje", MessageBoxButtons.OK, MessageBoxIcon.Exclamation);
                return;
            }

            using (SaveFileDialog savefile = new SaveFileDialog())
            {
                savefile.FileName = $"DetalleVenta_{txtnumerodocumento.Text}.xlsx";
                savefile.Filter = "Excel Files | *.xlsx";

                if (savefile.ShowDialog() == DialogResult.OK)
                {
                    try
                    {
                        using (XLWorkbook wb = new XLWorkbook())
                        {
                            var hoja = wb.Worksheets.Add("DetalleVenta");

                            // Encabezado de columnas
                            hoja.Cell("A1").Value = "Número de Documento";
                            hoja.Cell("B1").Value = "Fecha";
                            hoja.Cell("C1").Value = "Tipo de Documento";
                            hoja.Cell("D1").Value = "Usuario";
                            hoja.Cell("E1").Value = "Documento Cliente";
                            hoja.Cell("F1").Value = "Nombre Cliente";
                            hoja.Cell("G1").Value = "Producto";
                            hoja.Cell("H1").Value = "Precio";
                            hoja.Cell("I1").Value = "Cantidad";
                            hoja.Cell("J1").Value = "SubTotal";
                            hoja.Cell("K1").Value = "Monto Total";
                            hoja.Cell("L1").Value = "Monto Pagado";
                            hoja.Cell("M1").Value = "Monto Cambio";
                            hoja.Cell("N1").Value = "Estado";
                            hoja.Cell("O1").Value = "Motivo de anulación";
                            if (_sale != null && _sale.Anulada)
                            {
                                hoja.Cell("N2").Value = "ANULADA";
                                hoja.Cell("O2").Value = _sale.MotivoAnulacion;
                            }

                            // Información principal de la venta
                            hoja.Cell("A2").Value = txtnumerodocumento.Text;
                            hoja.Cell("B2").Value = txtfecha.Text;
                            hoja.Cell("C2").Value = txttipodocumento.Text;
                            hoja.Cell("D2").Value = txtusuario.Text;
                            hoja.Cell("E2").Value = txtdoccliente.Text;
                            hoja.Cell("F2").Value = txtnombrecliente.Text;

                            int row = 2;

                            // Agregar detalles de la venta
                            foreach (DataGridViewRow dgvRow in dgvdata.Rows)
                            {
                                hoja.Cell(row, 7).Value = dgvRow.Cells["Producto"].Value?.ToString() ?? "";
                                hoja.Cell(row, 8).Value = dgvRow.Cells["Precio"].Value?.ToString() ?? "";
                                hoja.Cell(row, 9).Value = dgvRow.Cells["Cantidad"].Value?.ToString() ?? "";
                                hoja.Cell(row, 10).Value = dgvRow.Cells["SubTotal"].Value?.ToString() ?? "";
                                row++;
                            }

                            // Totales en las filas finales
                            hoja.Cell($"K2").Value = txtmontototal.Text;
                            hoja.Cell($"L2").Value = txtmontopago.Text;
                            hoja.Cell($"M2").Value = txtmontocambio.Text;

                            // Ajuste de ancho de columnas
                            hoja.Columns().AdjustToContents();
                            wb.SaveAs(savefile.FileName);
                        }

                        MessageBox.Show("Reporte Generado", "Mensaje", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show($"Error al generar reporte: {ex.Message}", "Mensaje", MessageBoxButtons.OK, MessageBoxIcon.Exclamation);
                    }
                }
            }

        }

        private void txtbusqueda_KeyPress(object sender, KeyPressEventArgs e)
        {
            // Solo permitir números y controlar longitud
            if (!char.IsControl(e.KeyChar) && !char.IsDigit(e.KeyChar))
            {
                e.Handled = true; // Bloquea letras u otros caracteres
            }

            // Bloquea si ya hay 5 dígitos
            if (char.IsDigit(e.KeyChar) && txtbusqueda.Text.Length >= 5)
            {
                e.Handled = true;
            }
        }

        private sealed class VoidSaleDialog : SetupDialog
        {
            private readonly TextBox reason;

            public string Reason => reason.Text.Trim();

            public VoidSaleDialog(Venta sale)
                : base("Anular venta",
                       $"Se anulará la venta {sale.NumeroDocumento} por {sale.MontoTotal:0.00}. El stock vuelve al inventario " +
                       "y la anulación no se puede deshacer." +
                       (sale.InCashClosing
                           ? " Esta venta ya está en un cierre de caja, que no se modificará: si devuelve efectivo, anótelo en el próximo cierre."
                           : ""))
            {
                StartPosition = FormStartPosition.CenterParent;
                ShowInTaskbar = false;

                reason = AddField("Motivo (obligatorio):", 250);

                Button accept = new Button { Text = "Anular venta" };
                accept.Click += (s, e) =>
                {
                    if (Reason.Length > 0)
                        DialogResult = DialogResult.OK;
                    else
                        Warn("Indique el motivo de la anulación.");
                };
                AddButtons(accept);
            }
        }
    }
}
