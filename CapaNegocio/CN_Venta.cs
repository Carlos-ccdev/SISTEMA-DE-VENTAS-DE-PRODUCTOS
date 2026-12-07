using CapaDatos;
using CapaEntidad;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace CapaNegocio
{
    public class CN_Venta
    {
        private CD_Venta objcd_venta = new CD_Venta();

        // Largest value of the DECIMAL(10,2) money columns
        public const decimal MaxAmount = 99999999.99m;

        public bool RestarStock(int idproducto, int cantidad) {
            return objcd_venta.RestarStock(idproducto, cantidad);
        }

        public bool SumarStock(int idproducto, int cantidad) {
            return objcd_venta.SumarStock(idproducto, cantidad);
        }

        //public int RegistrarVenta(Venta obj, DataGridView dgvdata)
        //{
        //    DataTable detalleVenta = new DataTable();
        //    detalleVenta.Columns.Add("IdProducto", typeof(int));
        //    detalleVenta.Columns.Add("PrecioVenta", typeof(decimal));
        //    detalleVenta.Columns.Add("Cantidad", typeof(int));
        //    detalleVenta.Columns.Add("SubTotal", typeof(decimal));

        //    foreach (DataGridViewRow row in dgvdata.Rows)
        //    {
        //        detalleVenta.Rows.Add(
        //            Convert.ToInt32(row.Cells["IdProducto"].Value),
        //            Convert.ToDecimal(row.Cells["Precio"].Value), // CORREGIDO
        //            Convert.ToInt32(row.Cells["Cantidad"].Value),
        //            Convert.ToDecimal(row.Cells["SubTotal"].Value)
        //        );
        //    }

        //    string mensaje;
        //    bool resultado = objcd_venta.Registrar(obj, detalleVenta, out mensaje);

        //    if (!resultado)
        //    {
        //        MessageBox.Show(mensaje, "Error al registrar venta", MessageBoxButtons.OK, MessageBoxIcon.Error);
        //        return -1;
        //    }

        //    return obj.IdVenta; // EL ID VIENE DEL SP
        //}


        public bool Registrar(Venta obj, DataTable DetalleVenta, out string Mensaje)
        {
            decimal total = 0;
            foreach (DataRow line in DetalleVenta.Rows)
            {
                decimal price = line.Field<decimal>("PrecioVenta");
                int quantity = line.Field<int>("Cantidad");
                decimal subtotal = line.Field<decimal>("SubTotal");

                if (price < 0.01m || price > MaxAmount || decimal.Round(price, 2) != price ||
                    quantity <= 0 || subtotal != price * quantity)
                {
                    Mensaje = "Hay un producto con precio, cantidad o subtotal no válido.";
                    return false;
                }

                total += subtotal;
            }

            if (total <= 0 || total > MaxAmount || obj.MontoTotal != total)
            {
                Mensaje = "El total de la venta no es válido.";
                return false;
            }

            obj.DocumentoCliente = CN_Texto.Clean(obj.DocumentoCliente);
            obj.NombreCliente = CN_Texto.Clean(obj.NombreCliente);
            if (obj.NombreCliente.Length == 0)
                obj.NombreCliente = CN_Cliente.GenericName;

            if (obj.NumeroTransaccion != null)
                obj.NumeroTransaccion = CN_Texto.Code(obj.NumeroTransaccion);

            return objcd_venta.Registrar(obj, DetalleVenta, out Mensaje);
        }

        public bool Anular(int saleId, int userId, string reason, out string message)
        {
            reason = (reason ?? "").Trim();
            if (reason.Length == 0)
            {
                message = "Indique el motivo de la anulación.";
                return false;
            }

            try
            {
                return objcd_venta.Anular(saleId, userId, reason, out message);
            }
            catch (Exception ex)
            {
                message = "No se pudo anular la venta: " + ex.Message;
                return false;
            }
        }

        public Venta ObtenerVenta(string numero)
        {
            Venta oVenta = objcd_venta.ObtenerVenta(numero);

            if (oVenta.IdVenta != 0)
            {
                List<Detalle_Venta> oDetalleVenta = objcd_venta.ObtenerDetalleVenta(oVenta.IdVenta);
                oVenta.oDetalle_Venta = oDetalleVenta;
            }

            return oVenta;
        }


    }
}
