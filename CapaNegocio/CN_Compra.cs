using CapaDatos;
using CapaEntidad;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CapaNegocio
{
    public class CN_Compra
    {

        private CD_Compra objcd_compra = new CD_Compra();


        public int ObtenerCorrelativo()
        {
            return objcd_compra.ObtenerCorrelativo();
        }

        public bool Registrar(Compra obj, DataTable DetalleCompra, out string Mensaje)
        {
            Mensaje = string.Empty;

            if (obj.oProveedor.IdProveedor == 0)
            {
                Mensaje = "El proveedor no es válido.";
                return false;
            }

            if (DetalleCompra.Rows.Count == 0)
            {
                Mensaje = "Debe registrar al menos un producto en la compra.";
                return false;
            }

            // The procedure skips invalid lines but still moves their stock, so none may reach it
            decimal total = 0;
            HashSet<int> products = new HashSet<int>();
            foreach (DataRow line in DetalleCompra.Rows)
            {
                decimal cost = line.Field<decimal>("PrecioCompra");
                decimal price = line.Field<decimal>("PrecioVenta");
                int quantity = line.Field<int>("Cantidad");
                decimal subtotal = line.Field<decimal>("MontoTotal");

                if (!products.Add(line.Field<int>("IdProducto")) || !IsPrice(cost) || !IsPrice(price) ||
                    price < cost || quantity <= 0 || subtotal != cost * quantity)
                {
                    Mensaje = "La compra tiene un producto repetido o con precio, cantidad o subtotal no válido.";
                    return false;
                }

                total += subtotal;
            }

            if (total > CN_Venta.MaxAmount || obj.MontoTotal != total)
            {
                Mensaje = "El total de la compra no es válido.";
                return false;
            }

            obj.NumeroDocumento = CN_Texto.Code(obj.NumeroDocumento);

            return objcd_compra.Registrar(obj, DetalleCompra, out Mensaje);
        }

        private static bool IsPrice(decimal value) =>
            value >= 0.01m && value <= CN_Venta.MaxAmount && decimal.Round(value, 2) == value;

        //public bool Registrar(Compra obj,DataTable DetalleCompra, out string Mensaje)
        //{


        //    return objcd_compra.Registrar(obj,DetalleCompra, out Mensaje);
        //}

        public bool Anular(int purchaseId, int userId, string reason, out string message)
        {
            reason = (reason ?? "").Trim();
            if (reason.Length == 0)
            {
                message = "Indique el motivo de la anulación.";
                return false;
            }

            try
            {
                return objcd_compra.Anular(purchaseId, userId, reason, out message);
            }
            catch (Exception ex)
            {
                message = "No se pudo anular la compra: " + ex.Message;
                return false;
            }
        }

        public Compra ObtenerCompra(int idCompra) {

            Compra oCompra = objcd_compra.ObtenerCompra(idCompra);

            if (oCompra.IdCompra != 0) {
                List<Detalle_Compra> oDetalleCompra = objcd_compra.ObtenerDetalleCompra(oCompra.IdCompra);

                oCompra.oDetalleCompra = oDetalleCompra;
            }
            return oCompra;
        }


    }
}
