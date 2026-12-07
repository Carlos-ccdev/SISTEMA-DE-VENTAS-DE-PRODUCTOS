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
    public class CD_Venta
    {

        public bool RestarStock(int idproducto, int cantidad)
        {
            bool respuesta = true;

            using (SqlConnection oconexion = new SqlConnection(Conexion.cadena))
            {
                try
                {
                    StringBuilder query = new StringBuilder();
                    query.AppendLine("update producto set stock = stock - @cantidad where idproducto = @idproducto");

                    SqlCommand cmd = new SqlCommand(query.ToString(), oconexion);
                    cmd.Parameters.AddWithValue("@cantidad", cantidad);
                    cmd.Parameters.AddWithValue("@idproducto", idproducto);
                    cmd.CommandType = CommandType.Text;
                    oconexion.Open();

                    respuesta = cmd.ExecuteNonQuery() > 0 ? true : false;
                }
                catch (Exception ex)
                {
                    respuesta = false;
                }
            }
            return respuesta;

        }


        public bool SumarStock(int idproducto, int cantidad)
        {
            bool respuesta = true;

            using (SqlConnection oconexion = new SqlConnection(Conexion.cadena))
            {
                try
                {
                    StringBuilder query = new StringBuilder();
                    query.AppendLine("update producto set stock = stock + @cantidad where idproducto = @idproducto");
                    SqlCommand cmd = new SqlCommand(query.ToString(), oconexion);
                    cmd.Parameters.AddWithValue("@cantidad", cantidad);
                    cmd.Parameters.AddWithValue("@idproducto", idproducto);
                    cmd.CommandType = CommandType.Text;
                    oconexion.Open();

                    respuesta = cmd.ExecuteNonQuery() > 0 ? true : false;
                }
                catch (Exception ex)
                {
                    respuesta = false;
                }
            }
            return respuesta;

        }
        public bool Registrar(Venta obj, DataTable DetalleVenta, out string Mensaje)
        {
            bool Respuesta = false;
            Mensaje = string.Empty;

            try
            {
                using (SqlConnection oconexion = new SqlConnection(Conexion.cadena))
                {
                    SqlCommand cmd = new SqlCommand("usp_RegistrarVenta", oconexion);
                    cmd.CommandType = CommandType.StoredProcedure;

                    cmd.Parameters.AddWithValue("IdUsuario", obj.oUsuario.IdUsuario);
                    cmd.Parameters.AddWithValue("TipoDocumento", obj.TipoDocumento);
                    // The sale number is assigned by the database inside the sale transaction
                    cmd.Parameters.Add("NumeroDocumento", SqlDbType.VarChar, 50).Direction = ParameterDirection.Output;
                    cmd.Parameters.AddWithValue("DocumentoCliente", obj.DocumentoCliente);
                    cmd.Parameters.AddWithValue("NombreCliente", obj.NombreCliente);
                    cmd.Parameters.AddWithValue("MontoPago", obj.MontoPago);
                    cmd.Parameters.AddWithValue("MontoCambio", obj.MontoCambio);
                    cmd.Parameters.AddWithValue("MontoTotal", obj.MontoTotal);
                    cmd.Parameters.AddWithValue("MetodoPago", obj.MetodoPago);
                    cmd.Parameters.AddWithValue("NumeroTransaccion",(object)obj.NumeroTransaccion ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("DetalleVenta", DetalleVenta);

                    cmd.Parameters.Add("Resultado", SqlDbType.Bit).Direction = ParameterDirection.Output;
                    cmd.Parameters.Add("Mensaje", SqlDbType.VarChar, 500).Direction = ParameterDirection.Output;

                    // ← NUEVO: recibir IdVenta desde el SP
                    cmd.Parameters.Add("IdVenta", SqlDbType.Int).Direction = ParameterDirection.Output;

                    oconexion.Open();
                    cmd.ExecuteNonQuery();

                    Respuesta = Convert.ToBoolean(cmd.Parameters["Resultado"].Value);
                    Mensaje = cmd.Parameters["Mensaje"].Value.ToString();

                    if (Respuesta)
                    {
                        obj.IdVenta = Convert.ToInt32(cmd.Parameters["IdVenta"].Value);
                        obj.NumeroDocumento = cmd.Parameters["NumeroDocumento"].Value.ToString();
                    }
                }
            }
            catch (Exception ex)
            {
                Respuesta = false;
                Mensaje = ex.Message;
            }

            return Respuesta;
        }

        //public bool Registrar(Venta obj, DataTable DetalleVenta, out string Mensaje)
        //{
        //    bool Respuesta = false;
        //    Mensaje = string.Empty;
        //    try
        //    {
        //        using (SqlConnection oconexion = new SqlConnection(Conexion.cadena))
        //        {
        //            SqlCommand cmd = new SqlCommand("usp_RegistrarVenta", oconexion);
        //            cmd.Parameters.AddWithValue("IdUsuario", obj.oUsuario.IdUsuario);
        //            cmd.Parameters.AddWithValue("TipoDocumento", obj.TipoDocumento);
        //            cmd.Parameters.AddWithValue("NumeroDocumento", obj.NumeroDocumento);
        //            cmd.Parameters.AddWithValue("DocumentoCliente", obj.DocumentoCliente);
        //            cmd.Parameters.AddWithValue("NombreCliente", obj.NombreCliente);
        //            cmd.Parameters.AddWithValue("MontoPago", obj.MontoPago);
        //            cmd.Parameters.AddWithValue("MontoCambio", obj.MontoCambio);
        //            cmd.Parameters.AddWithValue("MontoTotal", obj.MontoTotal);
        //            cmd.Parameters.AddWithValue("MetodoPago", obj.MetodoPago); // Incluir el método de pago
        //            cmd.Parameters.AddWithValue("DetalleVenta", DetalleVenta);
        //            cmd.Parameters.Add("Resultado", SqlDbType.Bit).Direction = ParameterDirection.Output;
        //            cmd.Parameters.Add("Mensaje", SqlDbType.VarChar, 500).Direction = ParameterDirection.Output;
        //            cmd.CommandType = CommandType.StoredProcedure;

        //            oconexion.Open();
        //            cmd.ExecuteNonQuery();

        //            Respuesta = Convert.ToBoolean(cmd.Parameters["Resultado"].Value);
        //            Mensaje = cmd.Parameters["Mensaje"].Value.ToString();
        //        }

        //    }
        //    catch (Exception ex)
        //    {
        //        Respuesta = false;
        //        Mensaje = ex.Message;
        //    }

        //    return Respuesta;
        //}

        // The database checks the permission and returns the stock in the same transaction
        public bool Anular(int saleId, int userId, string reason, out string message)
        {
            using (SqlConnection connection = new SqlConnection(Conexion.cadena))
            using (SqlCommand cmd = new SqlCommand("usp_AnularVenta", connection))
            {
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.Parameters.Add("@IdVenta", SqlDbType.Int).Value = saleId;
                cmd.Parameters.Add("@IdUsuario", SqlDbType.Int).Value = userId;
                cmd.Parameters.Add("@Motivo", SqlDbType.VarChar, 500).Value = reason;
                cmd.Parameters.Add("@Resultado", SqlDbType.Bit).Direction = ParameterDirection.Output;
                cmd.Parameters.Add("@Mensaje", SqlDbType.VarChar, 500).Direction = ParameterDirection.Output;

                connection.Open();
                cmd.ExecuteNonQuery();

                message = cmd.Parameters["@Mensaje"].Value.ToString();
                return Convert.ToBoolean(cmd.Parameters["@Resultado"].Value);
            }
        }

        public Venta ObtenerVenta(string numero)
        {
            Venta obj = new Venta();
            using (SqlConnection conexion = new SqlConnection(Conexion.cadena))
            {
                try
                {
                    conexion.Open();
                    StringBuilder query = new StringBuilder();
                    query.AppendLine("SELECT v.IdVenta, u.NombreCompleto, v.DocumentoCliente, v.NombreCliente,");
                    query.AppendLine("v.TipoDocumento, v.NumeroDocumento, v.MontoPago, v.MontoCambio,");
                    query.AppendLine("v.MontoTotal, v.FechaRegistro,");
                    query.AppendLine("COALESCE(v.MetodoPago, p.MetodoPago) AS MetodoPago, p.NumeroTransaccion,");
                    query.AppendLine("v.Anulada, v.FechaAnulacion, v.MotivoAnulacion, v.IdCierre, a.NombreCompleto AS UsuarioAnulacion");
                    query.AppendLine("FROM VENTA v");
                    query.AppendLine("INNER JOIN USUARIO u ON u.IdUsuario = v.IdUsuario");
                    query.AppendLine("LEFT JOIN USUARIO a ON a.IdUsuario = v.IdUsuarioAnulacion");
                    query.AppendLine("LEFT JOIN PAGO p ON p.IdVenta = v.IdVenta");
                    query.AppendLine("WHERE v.NumeroDocumento = @numero");

                    SqlCommand cmd = new SqlCommand(query.ToString(), conexion);
                    cmd.Parameters.AddWithValue("@numero", numero);
                    cmd.CommandType = CommandType.Text;

                    using (SqlDataReader dr = cmd.ExecuteReader())
                    {
                        if (dr.Read())
                        {
                            obj = new Venta()
                            {
                                IdVenta = Convert.ToInt32(dr["IdVenta"]),
                                oUsuario = new Usuario() { NombreCompleto = dr["NombreCompleto"].ToString() },
                                DocumentoCliente = dr["DocumentoCliente"].ToString(),
                                NombreCliente = dr["NombreCliente"].ToString(),
                                TipoDocumento = dr["TipoDocumento"].ToString(),
                                NumeroDocumento = dr["NumeroDocumento"].ToString(),
                                MontoPago = Convert.ToDecimal(dr["MontoPago"]),
                                MontoCambio = Convert.ToDecimal(dr["MontoCambio"]),
                                MontoTotal = Convert.ToDecimal(dr["MontoTotal"]),
                                FechaRegistro = dr["FechaRegistro"].ToString(),
                                MetodoPago = dr["MetodoPago"].ToString(),
                                NumeroTransaccion = dr["NumeroTransaccion"].ToString(),
                                Anulada = Convert.ToBoolean(dr["Anulada"]),
                                FechaAnulacion = dr["FechaAnulacion"] as DateTime?,
                                UsuarioAnulacion = dr["UsuarioAnulacion"].ToString(),
                                MotivoAnulacion = dr["MotivoAnulacion"].ToString(),
                                InCashClosing = dr["IdCierre"] != DBNull.Value
                            };
                        }
                    }
                }
                catch
                {
                    obj = new Venta();
                }
            }
            return obj;
        }

        public List<Detalle_Venta> ObtenerDetalleVenta(int idVenta)
        {
            List<Detalle_Venta> oLista = new List<Detalle_Venta>();

            using (SqlConnection conexion = new SqlConnection(Conexion.cadena))
            {
                try
                {
                    conexion.Open();
                    StringBuilder query = new StringBuilder();
                    query.AppendLine("SELECT p.Nombre, dv.PrecioVenta, dv.Cantidad, dv.SubTotal");
                    query.AppendLine("FROM DETALLE_VENTA dv");
                    query.AppendLine("INNER JOIN PRODUCTO p ON p.IdProducto = dv.IdProducto");
                    query.AppendLine("WHERE dv.IdVenta = @idventa");

                    SqlCommand cmd = new SqlCommand(query.ToString(), conexion);
                    cmd.Parameters.AddWithValue("@idventa", idVenta);
                    cmd.CommandType = CommandType.Text;

                    using (SqlDataReader dr = cmd.ExecuteReader())
                    {
                        while (dr.Read())
                        {
                            oLista.Add(new Detalle_Venta()
                            {
                                oProducto = new Producto() { Nombre = dr["Nombre"].ToString() },
                                PrecioVenta = Convert.ToDecimal(dr["PrecioVenta"]),
                                Cantidad = Convert.ToInt32(dr["Cantidad"]),
                                SubTotal = Convert.ToDecimal(dr["SubTotal"])
                            });
                        }
                    }
                }
                catch
                {
                    oLista = new List<Detalle_Venta>();
                }
            }
            return oLista;
        }

    }
}
