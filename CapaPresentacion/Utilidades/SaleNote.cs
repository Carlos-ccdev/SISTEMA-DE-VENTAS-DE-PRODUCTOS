using CapaEntidad;
using CapaNegocio;
using System.Net;
using System.Text;
using System.Windows.Forms;

namespace CapaPresentacion.Utilidades
{
    // The sale note PDF, shared by the sales screen and the sale detail screen
    internal static class SaleNote
    {
        // Asks where to save the PDF of a loaded sale. Returns the saved path, or null if cancelled; failures throw.
        public static string SaveAs(Venta sale, IWin32Window owner = null)
        {
            string html = BuildHtml(sale);

            using (SaveFileDialog savefile = new SaveFileDialog())
            {
                savefile.FileName = string.Format("Venta_{0}.pdf", sale.NumeroDocumento);
                savefile.Filter = "Pdf Files|*.pdf";

                if (savefile.ShowDialog(owner) != DialogResult.OK)
                    return null;

                bool found;
                byte[] logo = new CN_Negocio().ObtenerLogo(out found);

                PdfExporter.Save(savefile.FileName, html, found ? logo : null);
                return savefile.FileName;
            }
        }

        private static string BuildHtml(Venta sale)
        {
            string html = Properties.Resources.PlantillaVenta.ToString();
            Negocio business = new CN_Negocio().ObtenerDatos();

            html = html.Replace("@nombrenegocio", WebUtility.HtmlEncode(business.Nombre.ToUpper()));
            html = html.Replace("@docnegocio", WebUtility.HtmlEncode(business.RUC));
            html = html.Replace("@direcnegocio", WebUtility.HtmlEncode(business.Direccion));

            html = html.Replace("@numerodocumento", WebUtility.HtmlEncode(sale.NumeroDocumento));

            html = html.Replace("@lineadocumento", string.IsNullOrWhiteSpace(sale.DocumentoCliente)
                ? string.Empty
                : "<b>Documento:</b> " + WebUtility.HtmlEncode(sale.DocumentoCliente));
            html = html.Replace("@nombrecliente", WebUtility.HtmlEncode(sale.NombreCliente));
            html = html.Replace("@fecharegistro", WebUtility.HtmlEncode(sale.FechaRegistro));
            html = html.Replace("@usuarioregistro", WebUtility.HtmlEncode(sale.oUsuario.NombreCompleto));

            StringBuilder rows = new StringBuilder();
            foreach (Detalle_Venta line in sale.oDetalle_Venta)
            {
                rows.Append("<tr>");
                rows.Append("<td>" + WebUtility.HtmlEncode(line.oProducto.Nombre) + "</td>");
                rows.Append("<td class=\"number\">" + WebUtility.HtmlEncode(line.Cantidad.ToString()) + "</td>");
                rows.Append("<td class=\"number\">" + WebUtility.HtmlEncode(line.PrecioVenta.ToString()) + "</td>");
                rows.Append("<td class=\"number\">" + WebUtility.HtmlEncode(line.SubTotal.ToString()) + "</td>");
                rows.Append("</tr>");
            }
            html = html.Replace("@filas", rows.ToString());
            html = html.Replace("@montototal", WebUtility.HtmlEncode(sale.MontoTotal.ToString("0.00")));
            html = html.Replace("@pagocon", WebUtility.HtmlEncode(sale.MontoPago.ToString("0.00")));
            html = html.Replace("@cambio", WebUtility.HtmlEncode(sale.MontoCambio.ToString("0.00")));

            string payment = sale.MetodoPago == "QR"
                ? sale.MetodoPago + " (transacción " + sale.NumeroTransaccion + ")"
                : sale.MetodoPago;
            html = html.Replace("@metodopago", WebUtility.HtmlEncode(payment));

            // Last, so a reason that contains a placeholder is not replaced
            string voided = sale.Anulada
                ? "<div style=\"color:#C00000;text-align:center;border:2px solid #C00000;padding:6px\">" +
                  "<span style=\"font-size:24px;font-weight:bold\">ANULADA</span><br />" +
                  WebUtility.HtmlEncode($"{sale.FechaAnulacion:dd/MM/yyyy HH:mm} - {sale.UsuarioAnulacion} - Motivo: {sale.MotivoAnulacion}") +
                  "</div>"
                : "";
            return html.Replace("@anulada", voided);
        }
    }
}
