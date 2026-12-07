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
        public frmDetalleCompra()
        {
            InitializeComponent();
            SetUpLayout();
            search = new DocumentSearch(txtbusqueda, text => new CN_DocumentSearch().Purchases(text),
                LoadPurchase, ClearPurchase);
        }

        private readonly DocumentSearch search;

        private void SetUpLayout()
        {
            FormLayout layout = new FormLayout(this, label10.Bounds, new Size(label10.Width, 504), 12);
            FormLayout.StretchInside(txtusuario, txtnombreproveedor);
            FormLayout.PinRight(txtnumerodocumento);
            layout.Set(Fit.Wide | Fit.Tall, label10, dgvdata);
            layout.Set(Fit.Wide, groupBox1, groupBox2);
            layout.Set(Fit.Right, label26, txtbusqueda, btnbuscar, btnborrar);
            layout.Set(Fit.Bottom, label1, txtmontototal);
            layout.Set(Fit.Right | Fit.Bottom, btndescargar);
        }

        private void btnbuscar_Click(object sender, EventArgs e)
        {
            search.Submit();
        }

        private void LoadPurchase(DocumentSuggestion suggestion)
        {
            ClearPurchase();
            Compra oCompra = new CN_Compra().ObtenerCompra(suggestion.Id);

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
