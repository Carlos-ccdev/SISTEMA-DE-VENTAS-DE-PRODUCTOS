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
using System.Net;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace CapaPresentacion
{
    public partial class frmDetalleCompra : Form
    {
        // The purchase on screen, or null
        private Compra _purchase;

        // Null unless the signed in user may void purchases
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
            Text = "Anular compra",
            IconChar = FontAwesome.Sharp.IconChar.Ban,
            IconColor = Color.Firebrick,
            IconSize = 17,
            TextImageRelation = TextImageRelation.ImageBeforeText,
            UseVisualStyleBackColor = true,
            Enabled = false
        };

        public frmDetalleCompra(Usuario administrator = null)
        {
            InitializeComponent();
            _administrator = administrator;
            SetUpLayout();
            search = new DocumentSearch(txtbusqueda, text => new CN_DocumentSearch().Purchases(text),
                suggestion => LoadPurchase(suggestion.Id), ClearPurchase);
        }

        private readonly DocumentSearch search;

        private void SetUpLayout()
        {
            FormLayout.RowEndingAt(btnborrar.Right, FormLayout.CenterOf(btnbuscar),
                label26, txtbusqueda, btnbuscar, btnborrar);
            FormLayout.Row(label1.Left, FormLayout.CenterOf(txtmontototal), label1, txtmontototal);
            int right = btndescargar.Right;
            FormLayout.FitButton(btndescargar);
            btndescargar.Left = right - btndescargar.Width;
            FormLayout layout = new FormLayout(this, label10.Bounds, new Size(label10.Width, 504), 12);
            FormLayout.StretchInside(txtusuario, txtnombreproveedor);
            FormLayout.PinRight(txtnumerodocumento);
            layout.Set(Fit.Wide | Fit.Tall, label10, dgvdata);
            layout.Set(Fit.Wide, groupBox1, groupBox2);
            layout.Set(Fit.Right, label26, txtbusqueda, btnbuscar, btnborrar);
            layout.Set(Fit.Bottom, label1, txtmontototal);
            layout.Set(Fit.Right | Fit.Bottom, btndescargar);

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
                btnanular.Click += (s, e) => VoidPurchase();
                Controls.Add(btnanular);
                btnanular.BringToFront();
                layout.Add(btnanular, button, Fit.None);
            }
        }

        private void VoidPurchase()
        {
            if (_purchase == null)
                return;

            string reason;
            using (VoidPurchaseDialog dialog = new VoidPurchaseDialog(_purchase))
            {
                if (dialog.ShowDialog(this) != DialogResult.OK)
                    return;
                reason = dialog.Reason;
            }

            int id = _purchase.IdCompra;
            string message;
            bool done = new CN_Compra().Anular(id, _administrator.IdUsuario, reason, out message);
            MessageBox.Show(message, "Mensaje", MessageBoxButtons.OK, done ? MessageBoxIcon.Information : MessageBoxIcon.Exclamation);

            // Also after a rejection: the purchase may have been voided from another computer
            LoadPurchase(id);
        }

        private void ShowVoidState()
        {
            bool voided = _purchase != null && _purchase.Anulada;
            voidedNotice.Visible = voided;
            voidedNotice.Text = voided
                ? $"COMPRA ANULADA el {_purchase.FechaAnulacion:dd/MM/yyyy HH:mm} por {_purchase.UsuarioAnulacion}. Motivo: {_purchase.MotivoAnulacion}"
                : "";
            voidedDetail.SetToolTip(voidedNotice, voidedNotice.Text);
            btnanular.Enabled = _purchase != null && !voided;
        }

        private void btnbuscar_Click(object sender, EventArgs e)
        {
            search.Submit();
        }

        private void LoadPurchase(int purchaseId)
        {
            ClearPurchase();
            Compra oCompra = new CN_Compra().ObtenerCompra(purchaseId);

            if (oCompra.IdCompra != 0) {

                txtnumerodocumento.Text = oCompra.NumeroDocumento;

                txtfecha.Text = oCompra.FechaRegistro;
                txttipodocumento.Text = oCompra.TipoDocumento;
                txtusuario.Text = oCompra.oUsuario.NombreCompleto;
                txtdocproveedor.Text = oCompra.oProveedor.Documento;
                txtnombreproveedor.Text = oCompra.oProveedor.RazonSocial;

                dgvdata.Rows.Clear();
                foreach (Detalle_Compra dc in oCompra.oDetalleCompra) {
                    dgvdata.Rows.Add(new object[] { dc.oProducto.Nombre, dc.PrecioCompra, dc.Cantidad, dc.MontoTotal });
                }

                txtmontototal.Text = oCompra.MontoTotal.ToString("0.00");
                _purchase = oCompra;
                ShowVoidState();

            }
            else
            {
                MessageBox.Show("No se pudo cargar la compra", "Mensaje", MessageBoxButtons.OK, MessageBoxIcon.Exclamation);
            }

        }

        private void btnborrar_Click(object sender, EventArgs e)
        {
            txtbusqueda.Text = "";
            ClearPurchase();
            txtbusqueda.Focus();
        }

        private void ClearPurchase()
        {
            txtnumerodocumento.Text = "";
            txtfecha.Text = "";
            txttipodocumento.Text = "";
            txtusuario.Text = "";
            txtdocproveedor.Text = "";
            txtnombreproveedor.Text = "";
            dgvdata.Rows.Clear();
            txtmontototal.Text = "0.00";
            _purchase = null;
            ShowVoidState();
        }

        private void btndescargar_Click(object sender, EventArgs e)
        {
            if (txttipodocumento.Text == "") {
                MessageBox.Show("No se encontraron resultados", "Mensaje", MessageBoxButtons.OK, MessageBoxIcon.Exclamation);
                return;
            }

            string Texto_Html = Properties.Resources.PlantillaCompra.ToString();
            Negocio odatos = new CN_Negocio().ObtenerDatos();

            Texto_Html = Texto_Html.Replace("@nombrenegocio", WebUtility.HtmlEncode(odatos.Nombre.ToUpper()));
            Texto_Html = Texto_Html.Replace("@docnegocio", WebUtility.HtmlEncode(odatos.RUC));
            Texto_Html = Texto_Html.Replace("@direcnegocio", WebUtility.HtmlEncode(odatos.Direccion));

            Texto_Html = Texto_Html.Replace("@tipodocumento", WebUtility.HtmlEncode(txttipodocumento.Text.ToUpper()));
            Texto_Html = Texto_Html.Replace("@numerodocumento", WebUtility.HtmlEncode(txtnumerodocumento.Text));


            Texto_Html = Texto_Html.Replace("@docproveedor", WebUtility.HtmlEncode(txtdocproveedor.Text));
            Texto_Html = Texto_Html.Replace("@nombreproveedor", WebUtility.HtmlEncode(txtnombreproveedor.Text));
            Texto_Html = Texto_Html.Replace("@fecharegistro", WebUtility.HtmlEncode(txtfecha.Text));
            Texto_Html = Texto_Html.Replace("@usuarioregistro", WebUtility.HtmlEncode(txtusuario.Text));

            string filas = string.Empty;
            foreach (DataGridViewRow row in dgvdata.Rows)
            {
                filas += "<tr>";
                filas += "<td>" + WebUtility.HtmlEncode(row.Cells["Producto"].Value.ToString()) + "</td>";
                filas += "<td>" + WebUtility.HtmlEncode(row.Cells["PrecioCompra"].Value.ToString()) + "</td>";
                filas += "<td>" + WebUtility.HtmlEncode(row.Cells["Cantidad"].Value.ToString()) + "</td>";
                filas += "<td>" + WebUtility.HtmlEncode(row.Cells["SubTotal"].Value.ToString()) + "</td>";
                filas += "</tr>";
            }
            Texto_Html = Texto_Html.Replace("@filas", filas);
            Texto_Html = Texto_Html.Replace("@montototal", WebUtility.HtmlEncode(txtmontototal.Text));

            // Last, so a reason that contains a placeholder is not replaced
            string voided = _purchase != null && _purchase.Anulada
                ? "<div style=\"color:#C00000;text-align:center;border:2px solid #C00000;padding:6px\">" +
                  "<span style=\"font-size:24px;font-weight:bold\">ANULADA</span><br />" +
                  WebUtility.HtmlEncode($"{_purchase.FechaAnulacion:dd/MM/yyyy HH:mm} - {_purchase.UsuarioAnulacion} - Motivo: {_purchase.MotivoAnulacion}") +
                  "</div>"
                : "";
            Texto_Html = Texto_Html.Replace("@anulada", voided);

            SaveFileDialog savefile = new SaveFileDialog();
            savefile.FileName = string.Format("Compra_{0}.pdf", txtnumerodocumento.Text);
            savefile.Filter = "Pdf Files|*.pdf";

            if (savefile.ShowDialog() == DialogResult.OK) {
                try {
                    bool obtenido;
                    byte[] byteImage = new CN_Negocio().ObtenerLogo(out obtenido);

                    PdfExporter.Save(savefile.FileName, Texto_Html, obtenido ? byteImage : null);
                    MessageBox.Show("Documento Generado", "Mensaje", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                catch (Exception ex) {
                    MessageBox.Show($"Error al generar el documento: {ex.Message}", "Mensaje", MessageBoxButtons.OK, MessageBoxIcon.Exclamation);
                }
            }
        }

        private sealed class VoidPurchaseDialog : SetupDialog
        {
            private readonly TextBox reason;

            public string Reason => reason.Text.Trim();

            public VoidPurchaseDialog(Compra purchase)
                : base("Anular compra",
                       $"Se anulará la compra {purchase.NumeroDocumento} por {purchase.MontoTotal:0.00}. El stock se descuenta " +
                       "del inventario, los precios de los productos no cambian y la anulación no se puede deshacer.")
            {
                StartPosition = FormStartPosition.CenterParent;
                ShowInTaskbar = false;

                reason = AddField("Motivo (obligatorio):", 250);

                Button accept = new Button { Text = "Anular compra" };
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
    }
}
