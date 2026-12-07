using CapaDatos;
using CapaEntidad;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace CapaNegocio
{
    public class CN_Cliente
    {

        // Name recorded on a sale made without a registered client
        public const string GenericName = "Cliente general";

        private CD_Cliente objcd_Cliente = new CD_Cliente();


        public List<Cliente> Listar()
        {
            return objcd_Cliente.Listar();
        }

        // Normalizes the typed fields and returns what is wrong with them
        private string Validate(Cliente obj)
        {
            obj.Documento = CN_Texto.Code(obj.Documento);
            obj.NombreCompleto = CN_Texto.Clean(obj.NombreCompleto);
            obj.Correo = CN_Texto.Email(obj.Correo);
            obj.Telefono = CN_Texto.Clean(obj.Telefono);

            string mensaje = string.Empty;

            if (obj.NombreCompleto.Length == 0)
                mensaje += "Es necesario el nombre completo del Cliente\n";

            mensaje += InputRules.TooLong(obj.Documento, InputRules.ShortText, "El documento");
            mensaje += InputRules.TooLong(obj.NombreCompleto, InputRules.ShortText, "El nombre completo");
            mensaje += InputRules.TooLong(obj.Correo, InputRules.ShortText, "El correo");
            mensaje += InputRules.TooLong(obj.Telefono, InputRules.ClientPhone, "El teléfono");

            List<Cliente> records = Listar();
            Cliente stored = records.FirstOrDefault(x => x.IdCliente == obj.IdCliente);
            List<Cliente> others = records.Where(x => x.IdCliente != obj.IdCliente).ToList();

            // Document, phone and email are optional. A stored value left unchanged is accepted,
            // so old records stay editable.
            if (obj.Documento.Length > 0 && obj.Documento != CN_Texto.Code(stored?.Documento) &&
                !Regex.IsMatch(obj.Documento, @"^[0-9]+(-[0-9A-Z]+)?\z"))
                mensaje += "El documento solo admite números, con un complemento opcional (ejemplo: 1234567-1A)\n";

            if (obj.Telefono.Length > 0 && obj.Telefono != CN_Texto.Clean(stored?.Telefono) &&
                !Regex.IsMatch(obj.Telefono, @"^[0-9]{7,15}\z"))
                mensaje += "El teléfono debe tener solo números, entre 7 y 15\n";

            if (obj.Correo.Length > 0 && obj.Correo != CN_Texto.Email(stored?.Correo))
                mensaje += InputRules.Email(obj.Correo);

            // Empty values never count as duplicates
            if (obj.Correo.Length > 0)
            {
                string correo = obj.Correo;
                mensaje += InputRules.Unique(ref correo, stored?.Correo, others.Select(x => x.Correo), "El correo ya está registrado\n");
                obj.Correo = correo;
            }

            if (obj.Documento.Length > 0)
            {
                string documento = obj.Documento;
                mensaje += InputRules.Unique(ref documento, stored?.Documento, others.Select(x => x.Documento), "El documento ya está registrado\n");
                obj.Documento = documento;
            }

            return mensaje;
        }

        public int Registrar(Cliente obj, out string Mensaje)
        {
            Mensaje = Validate(obj);

            // Si hubo errores en las validaciones
            if (Mensaje != string.Empty)
            {
                return 0; // no registra
            }

            // llama al procedimiento de registro en la capa de datos
            return objcd_Cliente.Registrar(obj, out Mensaje);
        }

        public bool Editar(Cliente obj, out string Mensaje)
        {
            Mensaje = Validate(obj);

            // Si hubo errores en las validaciones
            if (Mensaje != string.Empty)
            {
                return false; // no registra
            }

            // llama al procedimiento de registro en la capa de datos
            return objcd_Cliente.Editar(obj, out Mensaje);
        }


        public bool Eliminar(Cliente obj, out string Mensaje)
        {
            return objcd_Cliente.Eliminar(obj, out Mensaje);
        }

    }
}
