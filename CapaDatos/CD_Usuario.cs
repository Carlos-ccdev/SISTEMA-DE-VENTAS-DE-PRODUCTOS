using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using System.Data;
using System.Data.SqlClient;
using CapaEntidad;

namespace CapaDatos
{
    public class CD_Usuario
    {

        public List<Usuario> Listar() {
            List<Usuario> lista = new List<Usuario>();

            using (SqlConnection oconexion = new SqlConnection(Conexion.cadena)) {

                try
                {

                    StringBuilder query = new StringBuilder();
                    query.AppendLine("select u.IdUsuario,u.Documento,u.NombreCompleto,u.Correo,u.Estado,r.IdRol,r.Descripcion from usuario u");
                    query.AppendLine("inner join rol r on r.IdRol = u.IdRol");


                    SqlCommand cmd = new SqlCommand(query.ToString(), oconexion);
                    cmd.CommandType = CommandType.Text;

                    oconexion.Open();

                    using (SqlDataReader dr = cmd.ExecuteReader()) {

                        while (dr.Read()) {

                            lista.Add(new Usuario()
                            {
                                IdUsuario = Convert.ToInt32(dr["IdUsuario"]),
                                Documento = dr["Documento"].ToString(),
                                NombreCompleto = dr["NombreCompleto"].ToString(),
                                Correo = dr["Correo"].ToString(),
                                Estado = Convert.ToBoolean(dr["Estado"]),
                                oRol = new Rol() { IdRol = Convert.ToInt32(dr["IdRol"]) ,Descripcion = dr["Descripcion"].ToString() }
                            });

                        }

                    }


                }
                catch (Exception ex) {

                    lista = new List<Usuario>();
                }
            }

            return lista;

        }


        // Errors are thrown: a failed query must never look like an empty table
        public bool ExistenUsuarios()
        {
            using (SqlConnection oconexion = new SqlConnection(Conexion.cadena))
            {
                SqlCommand cmd = new SqlCommand("SELECT COUNT(*) FROM USUARIO", oconexion);

                oconexion.Open();
                return (int)cmd.ExecuteScalar() > 0;
            }
        }

        // Only the typed document is read, including its stored password, for the login check.
        public List<Usuario> BuscarPorDocumento(string documento)
        {
            List<Usuario> lista = new List<Usuario>();

            using (SqlConnection oconexion = new SqlConnection(Conexion.cadena))
            {
                string query = "SELECT u.IdUsuario,u.Documento,u.NombreCompleto,u.Correo,u.Clave,u.Estado,r.IdRol,r.Descripcion " +
                               "FROM USUARIO u INNER JOIN ROL r ON r.IdRol = u.IdRol WHERE UPPER(LTRIM(RTRIM(u.Documento))) = UPPER(@Documento)";
                SqlCommand cmd = new SqlCommand(query, oconexion);
                cmd.Parameters.Add("@Documento", SqlDbType.VarChar, 50).Value = documento;

                oconexion.Open();

                using (SqlDataReader dr = cmd.ExecuteReader())
                {
                    while (dr.Read())
                    {
                        lista.Add(new Usuario()
                        {
                            IdUsuario = Convert.ToInt32(dr["IdUsuario"]),
                            Documento = dr["Documento"].ToString(),
                            NombreCompleto = dr["NombreCompleto"].ToString(),
                            Correo = dr["Correo"].ToString(),
                            Clave = dr["Clave"].ToString(),
                            Estado = Convert.ToBoolean(dr["Estado"]),
                            oRol = new Rol() { IdRol = Convert.ToInt32(dr["IdRol"]), Descripcion = dr["Descripcion"].ToString() }
                        });
                    }
                }
            }

            return lista;
        }

        public string ObtenerClave(int idUsuario)
        {
            using (SqlConnection oconexion = new SqlConnection(Conexion.cadena))
            {
                SqlCommand cmd = new SqlCommand("SELECT Clave FROM USUARIO WHERE IdUsuario = @IdUsuario", oconexion);
                cmd.Parameters.AddWithValue("@IdUsuario", idUsuario);

                oconexion.Open();
                return Convert.ToString(cmd.ExecuteScalar());
            }
        }

        // Replaces the stored value only if it has not changed since it was read.
        public void ActualizarClave(int idUsuario, string claveAnterior, string claveNueva)
        {
            using (SqlConnection oconexion = new SqlConnection(Conexion.cadena))
            {
                SqlCommand cmd = new SqlCommand("UPDATE USUARIO SET Clave = @Nueva WHERE IdUsuario = @IdUsuario AND Clave = @Anterior", oconexion);
                cmd.Parameters.Add("@Nueva", SqlDbType.VarChar, 200).Value = claveNueva;
                cmd.Parameters.Add("@Anterior", SqlDbType.VarChar, 200).Value = claveAnterior;
                cmd.Parameters.AddWithValue("@IdUsuario", idUsuario);

                oconexion.Open();
                cmd.ExecuteNonQuery();
            }
        }

        public bool ExisteCorreo(string correo, int idUsuario = 0)
        {
            using (SqlConnection oconexion = new SqlConnection(Conexion.cadena))
            {
                string query = "SELECT COUNT(*) FROM Usuario WHERE Correo = @Correo AND IdUsuario != @IdUsuario";
                SqlCommand cmd = new SqlCommand(query, oconexion);
                cmd.Parameters.AddWithValue("@Correo", correo);
                cmd.Parameters.AddWithValue("@IdUsuario", idUsuario);

                oconexion.Open();
                int count = (int)cmd.ExecuteScalar();
                return count > 0;
            }
        }

        public bool ExisteDocumento(string documento, int idUsuario = 0)
        {
            using (SqlConnection oconexion = new SqlConnection(Conexion.cadena))
            {
                string query = "SELECT COUNT(*) FROM Usuario WHERE Documento = @Documento AND IdUsuario != @IdUsuario";
                SqlCommand cmd = new SqlCommand(query, oconexion);
                cmd.Parameters.AddWithValue("@Documento", documento);
                cmd.Parameters.AddWithValue("@IdUsuario", idUsuario);

                oconexion.Open();
                int count = (int)cmd.ExecuteScalar();
                return count > 0;
            }
        }


        //public int Registrar(Usuario obj ,out string Mensaje) {
        //    int idusuariogenerado = 0;
        //    Mensaje = string.Empty;


        //    try {

        //        using (SqlConnection oconexion = new SqlConnection(Conexion.cadena)) {

        //            SqlCommand cmd = new SqlCommand("SP_REGISTRARUSUARIO", oconexion);
        //            cmd.Parameters.AddWithValue("Documento",obj.Documento);
        //            cmd.Parameters.AddWithValue("NombreCompleto", obj.NombreCompleto);
        //            cmd.Parameters.AddWithValue("Correo", obj.Correo);
        //            cmd.Parameters.AddWithValue("Clave", obj.Clave);
        //            cmd.Parameters.AddWithValue("IdRol", obj.oRol.IdRol);
        //            cmd.Parameters.AddWithValue("Estado", obj.Estado);
        //            cmd.Parameters.Add("IdUsuarioResultado", SqlDbType.Int).Direction = ParameterDirection.Output;
        //            cmd.Parameters.Add("Mensaje", SqlDbType.VarChar,500).Direction = ParameterDirection.Output;
        //            cmd.CommandType = CommandType.StoredProcedure;

        //            oconexion.Open();

        //            cmd.ExecuteNonQuery();

        //            idusuariogenerado = Convert.ToInt32(cmd.Parameters["IdUsuarioResultado"].Value);
        //            Mensaje = cmd.Parameters["Mensaje"].Value.ToString();

        //        }

        //    }
        //    catch (Exception ex) {
        //        idusuariogenerado = 0;
        //        Mensaje = ex.Message;
        //    }



        //    return idusuariogenerado;
        //}

        public int Registrar(Usuario obj, out string Mensaje)
        {
            int idUsuarioGenerado = 0;
            Mensaje = string.Empty;

            try
            {
                using (SqlConnection oconexion = new SqlConnection(Conexion.cadena))
                {
                    using (SqlCommand cmd = new SqlCommand("SP_REGISTRARUSUARIO", oconexion))
                    {
                        cmd.CommandType = CommandType.StoredProcedure;

                        // Parámetros de entrada (mismo orden que en el SP)
                        cmd.Parameters.AddWithValue("@Documento", obj.Documento);
                        cmd.Parameters.AddWithValue("@NombreCompleto", obj.NombreCompleto);
                        cmd.Parameters.AddWithValue("@Correo", obj.Correo);
                        cmd.Parameters.AddWithValue("@Clave", obj.Clave);
                        cmd.Parameters.AddWithValue("@IdRol", obj.oRol.IdRol);
                        cmd.Parameters.AddWithValue("@Estado", obj.Estado);

                        // Parámetros de salida
                        cmd.Parameters.Add("@IdUsuarioResultado", SqlDbType.Int).Direction = ParameterDirection.Output;
                        cmd.Parameters.Add("@Mensaje", SqlDbType.VarChar, 500).Direction = ParameterDirection.Output;

                        oconexion.Open();
                        cmd.ExecuteNonQuery();

                        // Recuperar valores de salida
                        idUsuarioGenerado = Convert.ToInt32(cmd.Parameters["@IdUsuarioResultado"].Value);
                        Mensaje = cmd.Parameters["@Mensaje"].Value.ToString();
                    }
                }
            }
            catch (Exception ex)
            {
                idUsuarioGenerado = 0;
                Mensaje = "Error al registrar usuario: " + ex.Message;
            }

            return idUsuarioGenerado;
        }


        public bool Editar(Usuario obj, out string Mensaje)
        {
            bool respuesta = false;
            Mensaje = string.Empty;


            try
            {

                using (SqlConnection oconexion = new SqlConnection(Conexion.cadena))
                {

                    SqlCommand cmd = new SqlCommand("SP_EDITARUSUARIO", oconexion);
                    cmd.Parameters.AddWithValue("IdUsuario", obj.IdUsuario);
                    cmd.Parameters.AddWithValue("Documento", obj.Documento);
                    cmd.Parameters.AddWithValue("NombreCompleto", obj.NombreCompleto);
                    cmd.Parameters.AddWithValue("Correo", obj.Correo);
                    cmd.Parameters.AddWithValue("Clave", obj.Clave);
                    cmd.Parameters.AddWithValue("IdRol", obj.oRol.IdRol);
                    cmd.Parameters.AddWithValue("Estado", obj.Estado);
                    cmd.Parameters.Add("Respuesta", SqlDbType.Int).Direction = ParameterDirection.Output;
                    cmd.Parameters.Add("Mensaje", SqlDbType.VarChar,500).Direction = ParameterDirection.Output;
                    cmd.CommandType = CommandType.StoredProcedure;

                    oconexion.Open();

                    cmd.ExecuteNonQuery();

                    respuesta = Convert.ToBoolean(cmd.Parameters["Respuesta"].Value);
                    Mensaje = cmd.Parameters["Mensaje"].Value.ToString();

                }

            }
            catch (Exception ex)
            {
                respuesta = false;
                Mensaje = ex.Message;
            }



            return respuesta;
        }


        public bool Eliminar(Usuario obj, out string Mensaje)
        {
            bool respuesta = false;
            Mensaje = string.Empty;


            try
            {

                using (SqlConnection oconexion = new SqlConnection(Conexion.cadena))
                {


                    oconexion.Open();

                    // The procedure does not check these two and would fail with a raw constraint error
                    SqlCommand history = new SqlCommand(
                        "SELECT CASE WHEN EXISTS (SELECT 1 FROM VENTA WHERE IdUsuarioAnulacion = @IdUsuario) " +
                        "OR EXISTS (SELECT 1 FROM COMPRA WHERE IdUsuarioAnulacion = @IdUsuario) " +
                        "OR EXISTS (SELECT 1 FROM CIERRE_CAJA WHERE IdUsuario = @IdUsuario) THEN 1 ELSE 0 END", oconexion);
                    history.Parameters.AddWithValue("@IdUsuario", obj.IdUsuario);

                    if ((int)history.ExecuteScalar() == 1)
                    {
                        Mensaje = "No se puede eliminar el usuario porque tiene ventas o compras anuladas o cierres de caja registrados. " +
                                  "Puede marcarlo como No Activo.";
                        return false;
                    }

                    SqlCommand cmd = new SqlCommand("SP_ELIMINARUSUARIO", oconexion);
                    cmd.Parameters.AddWithValue("IdUsuario", obj.IdUsuario);
                    cmd.Parameters.Add("Respuesta", SqlDbType.Int).Direction = ParameterDirection.Output;
                    cmd.Parameters.Add("Mensaje", SqlDbType.VarChar,500).Direction = ParameterDirection.Output;
                    cmd.CommandType = CommandType.StoredProcedure;

                    cmd.ExecuteNonQuery();

                    respuesta = Convert.ToBoolean(cmd.Parameters["Respuesta"].Value);
                    Mensaje = cmd.Parameters["Mensaje"].Value.ToString();

                }

            }
            catch (Exception ex)
            {
                respuesta = false;
                Mensaje = ex.Message;
            }
            
            return respuesta;
        }


    }
}
