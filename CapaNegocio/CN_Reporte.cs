using CapaDatos;
using CapaEntidad;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CapaNegocio
{
    public class CN_Reporte
    {
        private CD_Reporte objcd_reporte = new CD_Reporte();

        public List<ReporteCompra> Compra(string fechainicio, string fechafin, int idproveedor)
        {
            return objcd_reporte.Compra(fechainicio, fechafin, idproveedor);
        }

        public List<ReporteVenta> Venta(string fechainicio, string fechafin)
        {
            return objcd_reporte.Venta(fechainicio, fechafin);
        }
        public ReportePago PaymentBySale(int saleId) => new CD_Reporte().PaymentBySale(saleId);

        public List<ReportePago> Pago(DateTime startDate, DateTime endDate, string paymentMethod)
        {
            return objcd_reporte.Pago(startDate, endDate, paymentMethod);
        }
    }
}
