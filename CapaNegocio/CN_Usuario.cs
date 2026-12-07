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


        private const int MaxFailedAttempts = 5;
        private const int LockSeconds = 30;
        private const int MinPasswordLength = 8;

        // Shared by every instance: the limit applies to the running application
        private static int failedAttempts;
        private static System.Diagnostics.Stopwatch lockTimer;

        // Seconds to wait before another password attempt is accepted, 0 when not locked
        public static int SecondsLocked
        {
            get
            {
                if (lockTimer == null)
                    return 0;

                double remaining = LockSeconds - lockTimer.Elapsed.TotalSeconds;
                if (remaining > 0)
                    return (int)Math.Ceiling(remaining);

                lockTimer = null;
                return 0;
            }
        }

        // Rule for new or changed passwords only; stored ones are never re-checked at login
        private static string ValidatePassword(string clave)
        {
            if (clave.Length >= MinPasswordLength && clave.Any(char.IsLetter) && clave.Any(char.IsDigit))
                return string.Empty;

            return "La contraseña debe tener al menos " + MinPasswordLength + " caracteres, con letras y números\n";
        }

        // Active user whose document and password match, or null. Failures count towards the lock.
        private Usuario Authenticate(string documento, string clave)
        {
            if (SecondsLocked > 0 || string.IsNullOrEmpty(documento) || string.IsNullOrEmpty(clave))
                return null;

            Usuario usuario = objcd_usuario.BuscarPorDocumento(documento)
                .FirstOrDefault(u => u.Estado
                    && string.Equals(u.Documento, documento, StringComparison.OrdinalIgnoreCase)
                    && PasswordHasher.Verify(clave, u.Clave));

            if (usuario != null)
            {
                failedAttempts = 0;
            }
            else if (++failedAttempts >= MaxFailedAttempts)
            {
                failedAttempts = 0;
                lockTimer = System.Diagnostics.Stopwatch.StartNew();
            }

            return usuario;
        }

        // Lets a user replace their own password after proving the current one
        public bool CambiarClave(string documento, string claveActual, string claveNueva, string confirmacion, out string Mensaje)
        {
            if (string.IsNullOrWhiteSpace(documento) || string.IsNullOrEmpty(claveActual))
            {
                Mensaje = "Es necesario el documento y la contraseña actual";
                return false;
            }

            Mensaje = ValidatePassword(claveNueva ?? string.Empty);
            if (claveNueva != confirmacion)
                Mensaje += "Las contraseñas nuevas no coinciden";

            if (Mensaje != string.Empty)
                return false;

            Usuario usuario = Authenticate(documento, claveActual);
            if (usuario == null)
            {
                Mensaje = SecondsLocked > 0
                    ? "Demasiados intentos fallidos. Espere " + SecondsLocked + " segundos."
                    : "Documento o contraseña actual incorrectos, o el usuario está inactivo.";
                return false;
            }

            objcd_usuario.ActualizarClave(usuario.IdUsuario, usuario.Clave, PasswordHasher.Hash(claveNueva));

            // The update is skipped if the stored value changed meanwhile, so confirm it
            if (!PasswordHasher.Verify(claveNueva, objcd_usuario.ObtenerClave(usuario.IdUsuario)))
            {
                Mensaje = "No se pudo cambiar la contraseña. Intente de nuevo.";
                return false;
            }

            return true;
        }

        // Returns the active user whose document and password match, or null.
        public Usuario Login(string documento, string clave)
        {
            Usuario usuario = Authenticate(documento, clave);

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

        public bool ExistenUsuarios()
        {
            return objcd_usuario.ExistenUsuarios();
        }

        // First start only: creates the administrator when the user table is empty
        public bool RegistrarPrimerAdministrador(Usuario obj, string confirmacion, out string Mensaje)
        {
            if (objcd_usuario.ExistenUsuarios())
            {
                Mensaje = "Ya existe un usuario registrado. Cierre y vuelva a abrir el sistema.";
                return false;
            }

            // The login screen only accepts letters and digits in the document
            if (!string.IsNullOrEmpty(obj.Documento) && !obj.Documento.All(char.IsLetterOrDigit))
            {
                Mensaje = "El documento solo admite letras y números";
                return false;
            }

            if (obj.Clave != confirmacion)
            {
                Mensaje = "Las contraseñas no coinciden";
                return false;
            }

            int idRol = new CD_Rol().ObtenerIdAdministrador();
            if (idRol == 0)
            {
                Mensaje = "La base de datos no tiene un rol de administrador. Ejecute el script de instalación.";
                return false;
            }

            obj.oRol = new Rol() { IdRol = idRol };
            obj.Estado = true;
            return Registrar(obj, out Mensaje) != 0;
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
            else
                Mensaje += ValidatePassword(obj.Clave);

            ////Validación de duplicados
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
            if (!string.IsNullOrEmpty(obj.Clave))
                Mensaje += ValidatePassword(obj.Clave);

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
