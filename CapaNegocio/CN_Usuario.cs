using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using CapaDatos;
using CapaEntidad;
namespace CapaNegocio
{
    public class CN_Usuario
    {

        private CD_Usuario objcd_usuario = new CD_Usuario();


        public List<Usuario> Listar()
        {
            return objcd_usuario.Listar();
        }


        // Returns the active user whose document and password match, or null.
        public Usuario Login(string documento, string clave)
        {
            Usuario usuario = objcd_usuario.BuscarPorDocumento(documento)
                .FirstOrDefault(u => u.Estado
                    && string.Equals(u.Documento, documento, StringComparison.OrdinalIgnoreCase)
                    && PasswordHasher.Verify(clave, u.Clave));

            if (usuario == null)
                return null;

            if (!PasswordHasher.IsHash(usuario.Clave))
            {
                try
                {
                    objcd_usuario.ActualizarClave(usuario.IdUsuario, usuario.Clave, PasswordHasher.Hash(clave));
                }
                catch (Exception ex)
                {
                    // A failed upgrade must not block a valid login; it is retried next time
                    System.Diagnostics.Trace.TraceWarning("Password upgrade failed: " + ex.Message);
                }
            }

            usuario.Clave = null;
            return usuario;
        }

        public int Registrar(Usuario obj, out string Mensaje)
        {
            Mensaje = string.Empty;

            if (string.IsNullOrWhiteSpace(obj.Documento))
                Mensaje += "Es necesario el documento del usuario\n";

            if (string.IsNullOrWhiteSpace(obj.NombreCompleto))
                Mensaje += "Es necesario el nombre completo del usuario\n";

            if (string.IsNullOrWhiteSpace(obj.Correo))
                Mensaje += "Es necesario el Correo del usuario\n";

            if (string.IsNullOrWhiteSpace(obj.Clave))
                Mensaje += "Es necesario la clave del usuario\n";

            //// Validación de duplicados
            if (objcd_usuario.ExisteCorreo(obj.Correo, obj.IdUsuario))
                Mensaje += "El correo ya está registrado\n";

            if (objcd_usuario.ExisteDocumento(obj.Documento, obj.IdUsuario))
                Mensaje += "El documento ya está registrado\n";

            // Si hubo errores en las validaciones
            if (Mensaje != string.Empty)
            {
                return 0; // no registra
            }
            else
            {
                // llama al procedimiento de registro en la capa de datos
                obj.Clave = PasswordHasher.Hash(obj.Clave);
                return objcd_usuario.Registrar(obj, out Mensaje);
            }
        }


        public bool Editar(Usuario obj, out string Mensaje)
        {

            Mensaje = string.Empty;

            if (string.IsNullOrWhiteSpace(obj.Documento))
                Mensaje += "Es necesario el documento del usuario\n";

            if (string.IsNullOrWhiteSpace(obj.NombreCompleto))
                Mensaje += "Es necesario el nombre completo del usuario\n";

            if (string.IsNullOrWhiteSpace(obj.Correo))
                Mensaje += "Es necesario el Correo del usuario\n";

            // An empty password keeps the current one
            if (!string.IsNullOrEmpty(obj.Clave) && string.IsNullOrWhiteSpace(obj.Clave))
                Mensaje += "La clave no puede estar formada solo por espacios\n";

            // Validación de duplicados
            if (objcd_usuario.ExisteCorreo(obj.Correo, obj.IdUsuario))
                Mensaje += "El correo ya está registrado\n";

            if (objcd_usuario.ExisteDocumento(obj.Documento, obj.IdUsuario))
                Mensaje += "El documento ya está registrado\n";

            // Si hubo errores en las validaciones
            if (Mensaje != string.Empty)
            {
                return false; // no registra
            }
            else
            {
                try
                {
                    if (string.IsNullOrEmpty(obj.Clave))
                    {
                        // SP_EDITARUSUARIO requires a value: send the current one, hashed if it still is plain text
                        string current = objcd_usuario.ObtenerClave(obj.IdUsuario);
                        obj.Clave = PasswordHasher.IsHash(current) || string.IsNullOrEmpty(current)
                            ? current
                            : PasswordHasher.Hash(current);
                    }
                    else
                    {
                        obj.Clave = PasswordHasher.Hash(obj.Clave);
                    }
                }
                catch (Exception ex)
                {
                    Mensaje = "Error al editar usuario: " + ex.Message;
                    return false;
                }

                // llama al procedimiento de registro en la capa de datos
                return objcd_usuario.Editar(obj, out Mensaje);
            }



        }


        public bool Eliminar(Usuario obj, out string Mensaje)
        {
            return objcd_usuario.Eliminar(obj, out Mensaje);
        }

    }
}
