using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using CapaDatos;
using CapaEntidad;
namespace CapaNegocio
{
    // Input rules shared by the maintenance screens and their business classes
    public static class InputRules
    {
        // Each limit is the smaller of the column size and the procedure parameter
        public const int ShortText = 50;
        public const int ClientPhone = 20;
        public const int BusinessName = 60; // also the RUC
        public const int Address = 150;

        internal static string TooLong(string value, int max, string field) =>
            value.Length > max ? field + " admite como máximo " + max + " caracteres\n" : string.Empty;

        internal static string Email(string value) =>
            System.Text.RegularExpressions.Regex.IsMatch(value, @"^[a-zA-Z0-9._%+-]+@[a-zA-Z0-9.-]+\.[a-zA-Z]{2,}\z")
                ? string.Empty
                : "Correo electrónico no válido\n";

        // A document the record already had is accepted, so older rows stay editable
        internal static string Document(string value, string stored, string field) =>
            value.All(char.IsLetterOrDigit) || value == CN_Texto.Code(stored)
                ? string.Empty
                : field + " solo admite letras y números\n";

        // Duplicates ignore case and outer spaces. When older rows already collide, a record that
        // keeps its own value gets it back exactly as stored, so it can still be saved.
        internal static string Unique(ref string value, string stored, IEnumerable<string> others, string message)
        {
            string key = CN_Texto.Code(value);
            if (!others.Any(other => CN_Texto.Code(other) == key))
                return string.Empty;

            if (stored == null || CN_Texto.Code(stored) != key)
                return message;

            value = stored;
            return string.Empty;
        }
    }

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
            documento = CN_Texto.Clean(documento);

            if (SecondsLocked > 0 || documento.Length == 0 || string.IsNullOrEmpty(clave))
                return null;

            Usuario usuario = objcd_usuario.BuscarPorDocumento(documento)
                .FirstOrDefault(u => u.Estado
                    && string.Equals(CN_Texto.Clean(u.Documento), documento, StringComparison.OrdinalIgnoreCase)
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
                Mensaje = "Es necesario el usuario y la contraseña actual";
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
                    : "Usuario o contraseña actual incorrectos, o la cuenta está inactiva.";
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

        // Normalizes the typed fields and returns what is wrong with them. Passwords are not touched.
        private string Validate(Usuario obj)
        {
            obj.Documento = CN_Texto.Code(obj.Documento);
            obj.NombreCompleto = CN_Texto.Clean(obj.NombreCompleto);
            obj.Correo = CN_Texto.Email(obj.Correo);

            string mensaje = string.Empty;

            if (obj.Documento.Length == 0)
                mensaje += "Es necesario el nombre de usuario\n";

            if (obj.NombreCompleto.Length == 0)
                mensaje += "Es necesario el nombre completo del usuario\n";

            if (obj.Correo.Length == 0)
                mensaje += "Es necesario el Correo del usuario\n";

            mensaje += InputRules.TooLong(obj.Documento, InputRules.ShortText, "El usuario");
            mensaje += InputRules.TooLong(obj.NombreCompleto, InputRules.ShortText, "El nombre completo");
            mensaje += InputRules.TooLong(obj.Correo, InputRules.ShortText, "El correo");

            List<Usuario> users = Listar();
            Usuario stored = users.FirstOrDefault(u => u.IdUsuario == obj.IdUsuario);
            // A stored email left unchanged is accepted, so old records stay editable
            if (obj.Correo.Length > 0 && obj.Correo != CN_Texto.Email(stored?.Correo))
                mensaje += InputRules.Email(obj.Correo);
            List<Usuario> others = users.Where(u => u.IdUsuario != obj.IdUsuario).ToList();

            mensaje += InputRules.Document(obj.Documento, stored?.Documento, "El usuario");

            string correo = obj.Correo;
            mensaje += InputRules.Unique(ref correo, stored?.Correo, others.Select(u => u.Correo), "El correo ya está registrado\n");
            obj.Correo = correo;

            string documento = obj.Documento;
            mensaje += InputRules.Unique(ref documento, stored?.Documento, others.Select(u => u.Documento), "El usuario ya está registrado\n");
            obj.Documento = documento;

            return mensaje;
        }

        public int Registrar(Usuario obj, out string Mensaje)
        {
            Mensaje = Validate(obj);

            if (string.IsNullOrWhiteSpace(obj.Clave))
                Mensaje += "Es necesario la clave del usuario\n";
            else
                Mensaje += ValidatePassword(obj.Clave);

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


        public bool Editar(Usuario obj, int actingUserId, out string Mensaje)
        {

            Mensaje = Validate(obj);

            // An empty password keeps the current one
            if (!string.IsNullOrEmpty(obj.Clave))
                Mensaje += ValidatePassword(obj.Clave);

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
                return objcd_usuario.Editar(obj, actingUserId, out Mensaje);
            }



        }


        public bool Eliminar(Usuario obj, int actingUserId, out string Mensaje)
        {
            return objcd_usuario.Eliminar(obj, actingUserId, out Mensaje);
        }

    }
}
