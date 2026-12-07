using CapaEntidad;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CapaDatos
{
    public class CD_Reporte
    {
        public List<ReporteCompra> Compra(string fechainicio, string fechafin, int idproveedor)
        {
            List<ReporteCompra> lista = new List<ReporteCompra>();

            using (SqlConnection oconexion = new SqlConnection(Conexion.cadena))
            {
                StringBuilder query = new StringBuilder();
                SqlCommand cmd = new SqlCommand("sp_ReporteCompras", oconexion);
                cmd.Parameters.AddWithValue("fechainicio", fechainicio);
                cmd.Parameters.AddWithValue("fechafin", fechafin);
                cmd.Parameters.AddWithValue("idproveedor", idproveedor);
                cmd.CommandType = CommandType.StoredProcedure;

                oconexion.Open();

                using (SqlDataReader dr = cmd.ExecuteReader())
                {
                    while (dr.Read())
                    {

                        lista.Add(new ReporteCompra()
                        {
                            FechaRegistro = dr["FechaRegistro"].ToString(),
                            TipoDocumento = dr["TipoDocumento"].ToString(),
                            NumeroDocumento = dr["NumeroDocumento"].ToString(),
                            MontoTotal = dr["MontoTotal"].ToString(),
                            UsuarioRegistro = dr["UsuarioRegistro"].ToString(),
                            DocumentoProveedor = dr["DocumentoProveedor"].ToString(),
                            RazonSocial = dr["RazonSocial"].ToString(),
                            CodigoProducto = dr["CodigoProducto"].ToString(),
                            NombreProducto = dr["NombreProducto"].ToString(),
                            Categoria = dr["Categoria"].ToString(),
                            PrecioCompra = dr["PrecioCompra"].ToString(),
                            Estado = dr["Estado"].ToString(),
                            PrecioVenta = dr["PrecioVenta"].ToString(),
                            Cantidad = dr["Cantidad"].ToString(),
                            SubTotal = dr["SubTotal"].ToString(),
                        });
                    }
                }
            }

            return lista;

        }

        public List<ReporteVenta> Venta(string fechainicio, string fechafin)
        {
            List<ReporteVenta> lista = new List<ReporteVenta>();

            using (SqlConnection oconexion = new SqlConnection(Conexion.cadena))
            {
                StringBuilder query = new StringBuilder();
                SqlCommand cmd = new SqlCommand("sp_ReporteVentas", oconexion);
                cmd.Parameters.AddWithValue("fechainicio", fechainicio);
                cmd.Parameters.AddWithValue("fechafin", fechafin);
                cmd.CommandType = CommandType.StoredProcedure;

                oconexion.Open();

                using (SqlDataReader dr = cmd.ExecuteReader())
                {
                    while (dr.Read())
                    {
                        lista.Add(new ReporteVenta()
                        {
                            FechaRegistro = dr["FechaRegistro"].ToString(),
                            TipoDocumento = dr["TipoDocumento"].ToString(),
                            NumeroDocumento = dr["NumeroDocumento"].ToString(),
                            MontoTotal = dr["MontoTotal"].ToString(),
                            UsuarioRegistro = dr["UsuarioRegistro"].ToString(),
                            DocumentoCliente = dr["DocumentoCliente"].ToString(),
                            NombreCliente = dr["NombreCliente"].ToString(),
                            CodigoProducto = dr["CodigoProducto"].ToString(),
                            NombreProducto = dr["NombreProducto"].ToString(),
                            Categoria = dr["Categoria"].ToString(),
                            PrecioVenta = dr["PrecioVenta"].ToString(),
                            Cantidad = dr["Cantidad"].ToString(),
                            SubTotal = dr["SubTotal"].ToString(),
                            Estado = dr["Estado"].ToString(),
                        });
                    }
                }
            }

            return lista;

        }
        // Same columns as sp_ReportePago for one sale, with no date range and keeping sales without a PAGO row
        public ReportePago PaymentBySale(int saleId)
        {
            const string query =
                "SELECT p.IdPago, CONVERT(CHAR(10), COALESCE(p.FechaRegistro, v.FechaRegistro), 103) AS FechaRegistro, " +
                "COALESCE(p.MetodoPago, v.MetodoPago) AS MetodoPago, p.NumeroTransaccion, v.TipoDocumento, v.NumeroDocumento, " +
                "v.DocumentoCliente, v.NombreCliente, COALESCE(p.TotalAPagar, v.MontoTotal) AS MontoTotal, u.NombreCompleto, " +
                "CASE WHEN v.Anulada = 1 THEN 'ANULADA' ELSE '' END AS Estado " +
                "FROM VENTA v INNER JOIN USUARIO u ON u.IdUsuario = v.IdUsuario " +
                "LEFT JOIN PAGO p ON p.IdVenta = v.IdVenta WHERE v.IdVenta = @IdVenta";

            using (SqlConnection oconexion = new SqlConnection(Conexion.cadena))
            using (SqlCommand cmd = new SqlCommand(query, oconexion))
            {
                cmd.Parameters.Add("@IdVenta", SqlDbType.Int).Value = saleId;
                oconexion.Open();

                using (SqlDataReader dr = cmd.ExecuteReader())
                {
                    if (!dr.Read())
                        return null;

                    return new ReportePago()
                    {
                        IdPago = dr["IdPago"].ToString(),
                        FechaRegistro = dr["FechaRegistro"].ToString(),
                        MetodoPago = dr["MetodoPago"].ToString(),
                        NumeroTransaccion = dr["NumeroTransaccion"].ToString(),
                        TipoDocumento = dr["TipoDocumento"].ToString(),
                        NumeroDocumento = dr["NumeroDocumento"].ToString(),
                        DocumentoCliente = dr["DocumentoCliente"].ToString(),
                        NombreCliente = dr["NombreCliente"].ToString(),
                        MontoTotal = dr["MontoTotal"].ToString(),
                        UsuarioRegistro = dr["NombreCompleto"].ToString(),
                        Estado = dr["Estado"].ToString(),
                    };
                }
            }
        }

        public List<ReportePago> Pago(DateTime startDate, DateTime endDate, string paymentMethod)
        {
            List<ReportePago> lista = new List<ReportePago>();

            using (SqlConnection oconexion = new SqlConnection(Conexion.cadena))
            {
                SqlCommand cmd = new SqlCommand("sp_ReportePago", oconexion);
                cmd.Parameters.AddWithValue("fechainicio", startDate.Date);
                cmd.Parameters.AddWithValue("fechafin", endDate.Date);
                cmd.Parameters.AddWithValue("metodopago", paymentMethod);
                cmd.CommandType = CommandType.StoredProcedure;

                oconexion.Open();

                using (SqlDataReader dr = cmd.ExecuteReader())
                {
                    while (dr.Read())
                    {
                        lista.Add(new ReportePago()
                        {
                            IdPago = dr["IdPago"].ToString(),
                            FechaRegistro = dr["FechaRegistro"].ToString(),
                            MetodoPago = dr["MetodoPago"].ToString(),
                            NumeroTransaccion = dr["NumeroTransaccion"].ToString(),
                            TipoDocumento = dr["TipoDocumento"].ToString(),
                            NumeroDocumento = dr["NumeroDocumento"].ToString(),
                            DocumentoCliente = dr["DocumentoCliente"].ToString(),
                            NombreCliente = dr["NombreCliente"].ToString(),
                            MontoTotal = dr["MontoTotal"].ToString(),
                            UsuarioRegistro = dr["UsuarioRegistro"].ToString(),
                            Estado = dr["Estado"].ToString(),
                        });
                    }
                }
            }

            return lista;
        }
    }
}
