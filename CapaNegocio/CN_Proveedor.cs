using CapaDatos;
using CapaEntidad;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CapaNegocio
{
    public class CN_Proveedor
    {

        private CD_Proveedor objcd_Proveedor = new CD_Proveedor();


        public List<Proveedor> Listar()
        {
            return objcd_Proveedor.Listar();
        }

        // Normalizes the typed fields and returns what is wrong with them
        private string Validate(Proveedor obj)
        {
            obj.Documento = CN_Texto.Code(obj.Documento);
            obj.RazonSocial = CN_Texto.Clean(obj.RazonSocial);
            obj.Correo = CN_Texto.Email(obj.Correo);
            obj.Telefono = CN_Texto.Clean(obj.Telefono);

            string mensaje = string.Empty;

            if (obj.Documento.Length == 0)
                mensaje += "Es necesario el documento del Proveedor\n";

            if (obj.RazonSocial.Length == 0)
                mensaje += "Es necesaria la razón social del Proveedor\n";

            if (obj.Correo.Length == 0)
                mensaje += "Es necesario el Correo del Proveedor\n";

            mensaje += InputRules.TooLong(obj.Documento, InputRules.ShortText, "El documento");
            mensaje += InputRules.TooLong(obj.RazonSocial, InputRules.ShortText, "La razón social");
            mensaje += InputRules.TooLong(obj.Correo, InputRules.ShortText, "El correo");
            mensaje += InputRules.TooLong(obj.Telefono, InputRules.ShortText, "El teléfono");

            List<Proveedor> records = Listar();
            Proveedor stored = records.FirstOrDefault(x => x.IdProveedor == obj.IdProveedor);
            // A stored email left unchanged is accepted, so old records stay editable
            if (obj.Correo.Length > 0 && obj.Correo != CN_Texto.Email(stored?.Correo))
                mensaje += InputRules.Email(obj.Correo);
            List<Proveedor> others = records.Where(x => x.IdProveedor != obj.IdProveedor).ToList();

            mensaje += InputRules.Document(obj.Documento, stored?.Documento, "El documento");

            string correo = obj.Correo;
            mensaje += InputRules.Unique(ref correo, stored?.Correo, others.Select(x => x.Correo), "El correo ya está registrado\n");
            obj.Correo = correo;

            string documento = obj.Documento;
            mensaje += InputRules.Unique(ref documento, stored?.Documento, others.Select(x => x.Documento), "El documento ya está registrado\n");
            obj.Documento = documento;

            string razonSocial = obj.RazonSocial;
            mensaje += InputRules.Unique(ref razonSocial, stored?.RazonSocial, others.Select(x => x.RazonSocial), "La razón social ya está registrada\n");
            obj.RazonSocial = razonSocial;

            return mensaje;
        }

        public int Registrar(Proveedor obj, out string Mensaje)
        {
            Mensaje = Validate(obj);

            // Si hubo errores en las validaciones
            if (Mensaje != string.Empty)
            {
                return 0; // no registra
            }

            // llama al procedimiento de registro en la capa de datos
            return objcd_Proveedor.Registrar(obj, out Mensaje);
        }

        public bool Editar(Proveedor obj, out string Mensaje)
        {
            Mensaje = Validate(obj);

            // Si hubo errores en las validaciones
            if (Mensaje != string.Empty)
            {
                return false; // no registra
            }

            // llama al procedimiento de registro en la capa de datos
            return objcd_Proveedor.Editar(obj, out Mensaje);
        }


        public bool Eliminar(Proveedor obj, out string Mensaje)
        {
            return objcd_Proveedor.Eliminar(obj, out Mensaje);
        }


    }
}
