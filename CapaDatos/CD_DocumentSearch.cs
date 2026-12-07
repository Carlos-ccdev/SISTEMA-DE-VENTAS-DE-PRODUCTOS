using CapaEntidad;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;

namespace CapaDatos
{
    // Read-only suggestions by any part of the document number. Errors reach the caller.
    public class CD_DocumentSearch
    {
        // Exact numbers first, so they are never cut off by TOP
        private const string Order =
            "ORDER BY CASE WHEN d.NumeroDocumento IN (@text, @padded) THEN 0 ELSE 1 END, d.FechaRegistro DESC";

        // Reads VENTA, not PAGO: a sale without a payment row must still be found
        public List<DocumentSuggestion> Sales(string text)
        {
            return Query(
                "SELECT TOP 15 d.IdVenta AS Id, d.NumeroDocumento, d.TipoDocumento, d.FechaRegistro, d.NombreCliente AS Party, d.MontoTotal, " +
                "COALESCE(d.MetodoPago, (SELECT TOP 1 p.MetodoPago FROM PAGO p WHERE p.IdVenta = d.IdVenta)) AS PaymentMethod, " +
                "d.Anulada AS IsVoided " +
                "FROM VENTA d WHERE CHARINDEX(@text, d.NumeroDocumento) > 0 " + Order, text);
        }

        public List<DocumentSuggestion> Purchases(string text)
        {
            return Query(
                "SELECT TOP 15 d.IdCompra AS Id, d.NumeroDocumento, d.TipoDocumento, d.FechaRegistro, pr.RazonSocial AS Party, d.MontoTotal, " +
                "'' AS PaymentMethod, CAST(0 AS BIT) AS IsVoided FROM COMPRA d INNER JOIN PROVEEDOR pr ON pr.IdProveedor = d.IdProveedor " +
                "WHERE CHARINDEX(@text, d.NumeroDocumento) > 0 " + Order, text);
        }

        private static List<DocumentSuggestion> Query(string query, string text)
        {
            List<DocumentSuggestion> list = new List<DocumentSuggestion>();

            using (SqlConnection connection = new SqlConnection(Conexion.cadena))
            using (SqlCommand cmd = new SqlCommand(query, connection))
            {
                cmd.Parameters.Add("@text", SqlDbType.VarChar, 50).Value = text;
                cmd.Parameters.Add("@padded", SqlDbType.VarChar, 50).Value = text.PadLeft(5, '0');
                connection.Open();

                using (SqlDataReader dr = cmd.ExecuteReader())
                {
                    while (dr.Read())
                    {
                        list.Add(new DocumentSuggestion()
                        {
                            Id = Convert.ToInt32(dr["Id"]),
                            Number = dr["NumeroDocumento"].ToString(),
                            DocumentType = dr["TipoDocumento"].ToString(),
                            Date = Convert.ToDateTime(dr["FechaRegistro"]),
                            Party = dr["Party"].ToString(),
                            Total = Convert.ToDecimal(dr["MontoTotal"]),
                            PaymentMethod = dr["PaymentMethod"].ToString(),
                            IsVoided = Convert.ToBoolean(dr["IsVoided"])
                        });
                    }
                }
            }

            return list;
        }
    }
}
