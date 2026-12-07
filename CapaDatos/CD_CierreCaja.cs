using CapaEntidad;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;

namespace CapaDatos
{
    // Cash closings. Errors reach the caller.
    public class CD_CierreCaja
    {
        // The same sales usp_RegistrarCierreCaja would take now: not voided and in no closing
        public CierreCaja OpenPeriod()
        {
            const string query =
                "SELECT (SELECT MAX(FechaCierre) FROM CIERRE_CAJA) AS FechaCierreAnterior, " +
                "ISNULL(SUM(CASE WHEN m.Method = 'Efectivo' THEN m.MontoTotal ELSE 0 END), 0) AS VentasEfectivo, " +
                "ISNULL(SUM(CASE WHEN m.Method = 'Efectivo' THEN 1 ELSE 0 END), 0) AS CantidadEfectivo, " +
                "ISNULL(SUM(CASE WHEN m.Method = 'QR' THEN m.MontoTotal ELSE 0 END), 0) AS VentasQR, " +
                "ISNULL(SUM(CASE WHEN m.Method = 'QR' THEN 1 ELSE 0 END), 0) AS CantidadQR " +
                "FROM (SELECT v.MontoTotal, COALESCE(v.MetodoPago, " +
                "(SELECT TOP 1 p.MetodoPago FROM PAGO p WHERE p.IdVenta = v.IdVenta)) AS Method " +
                "FROM VENTA v WHERE v.IdCierre IS NULL AND v.Anulada = 0) m";

            using (SqlConnection connection = new SqlConnection(Conexion.cadena))
            using (SqlCommand cmd = new SqlCommand(query, connection))
            {
                connection.Open();

                using (SqlDataReader dr = cmd.ExecuteReader())
                {
                    dr.Read();
                    return new CierreCaja()
                    {
                        FechaCierreAnterior = dr["FechaCierreAnterior"] as DateTime?,
                        VentasEfectivo = Convert.ToDecimal(dr["VentasEfectivo"]),
                        CantidadEfectivo = Convert.ToInt32(dr["CantidadEfectivo"]),
                        VentasQR = Convert.ToDecimal(dr["VentasQR"]),
                        CantidadQR = Convert.ToInt32(dr["CantidadQR"])
                    };
                }
            }
        }

        public bool Register(int userId, decimal openingAmount, decimal countedAmount, string note,
            out int closingId, out string message)
        {
            using (SqlConnection connection = new SqlConnection(Conexion.cadena))
            using (SqlCommand cmd = new SqlCommand("usp_RegistrarCierreCaja", connection))
            {
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.Parameters.Add("@IdUsuario", SqlDbType.Int).Value = userId;
                cmd.Parameters.Add("@MontoApertura", SqlDbType.Decimal).Value = openingAmount;
                cmd.Parameters.Add("@MontoContado", SqlDbType.Decimal).Value = countedAmount;
                cmd.Parameters.Add("@Observacion", SqlDbType.VarChar, 500).Value = (object)note ?? DBNull.Value;
                foreach (string name in new[] { "@MontoApertura", "@MontoContado" })
                {
                    cmd.Parameters[name].Precision = 12;
                    cmd.Parameters[name].Scale = 2;
                }
                cmd.Parameters.Add("@Resultado", SqlDbType.Bit).Direction = ParameterDirection.Output;
                cmd.Parameters.Add("@Mensaje", SqlDbType.VarChar, 500).Direction = ParameterDirection.Output;
                cmd.Parameters.Add("@IdCierre", SqlDbType.Int).Direction = ParameterDirection.Output;

                connection.Open();
                cmd.ExecuteNonQuery();

                message = cmd.Parameters["@Mensaje"].Value.ToString();
                closingId = Convert.ToInt32(cmd.Parameters["@IdCierre"].Value);
                return Convert.ToBoolean(cmd.Parameters["@Resultado"].Value);
            }
        }

        // Newest first
        public List<CierreCaja> History()
        {
            const string query =
                "SELECT c.IdCierre, c.FechaCierre, u.NombreCompleto, c.MontoApertura, c.VentasEfectivo, c.CantidadEfectivo, " +
                "c.VentasQR, c.CantidadQR, c.MontoEsperado, c.MontoContado, c.Diferencia, c.Observacion " +
                "FROM CIERRE_CAJA c INNER JOIN USUARIO u ON u.IdUsuario = c.IdUsuario ORDER BY c.IdCierre DESC";

            List<CierreCaja> list = new List<CierreCaja>();

            using (SqlConnection connection = new SqlConnection(Conexion.cadena))
            using (SqlCommand cmd = new SqlCommand(query, connection))
            {
                connection.Open();

                using (SqlDataReader dr = cmd.ExecuteReader())
                {
                    while (dr.Read())
                    {
                        list.Add(new CierreCaja()
                        {
                            IdCierre = Convert.ToInt32(dr["IdCierre"]),
                            FechaCierre = Convert.ToDateTime(dr["FechaCierre"]),
                            UsuarioRegistro = dr["NombreCompleto"].ToString(),
                            MontoApertura = Convert.ToDecimal(dr["MontoApertura"]),
                            VentasEfectivo = Convert.ToDecimal(dr["VentasEfectivo"]),
                            CantidadEfectivo = Convert.ToInt32(dr["CantidadEfectivo"]),
                            VentasQR = Convert.ToDecimal(dr["VentasQR"]),
                            CantidadQR = Convert.ToInt32(dr["CantidadQR"]),
                            MontoEsperado = Convert.ToDecimal(dr["MontoEsperado"]),
                            MontoContado = Convert.ToDecimal(dr["MontoContado"]),
                            Diferencia = Convert.ToDecimal(dr["Diferencia"]),
                            Observacion = dr["Observacion"].ToString()
                        });
                    }
                }
            }

            return list;
        }
    }
}
