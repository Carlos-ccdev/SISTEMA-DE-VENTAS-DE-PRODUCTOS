using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using CapaDatos;
using CapaEntidad;

namespace CapaNegocio
{
    public class CN_Rol
    {

        private CD_Rol objcd_rol = new CD_Rol();

        // Método para listar los roles
        public List<Rol> Listar()
        {
            return objcd_rol.Listar();
        }

        // Normalizes the description and returns what is wrong with it
        private string Validate(Rol obj)
        {
            obj.Descripcion = CN_Texto.Code(obj.Descripcion);

            if (obj.Descripcion.Length == 0)
                return "Es necesario la descripción del rol.\n";

            string mensaje = InputRules.TooLong(obj.Descripcion, InputRules.ShortText, "La descripción");

            List<Rol> records = Listar();
            string descripcion = obj.Descripcion;
            mensaje += InputRules.Unique(ref descripcion,
                records.FirstOrDefault(x => x.IdRol == obj.IdRol)?.Descripcion,
                records.Where(x => x.IdRol != obj.IdRol).Select(x => x.Descripcion),
                "Ya existe un rol con esa descripción\n");
            obj.Descripcion = descripcion;

            return mensaje;
        }

        public int Registrar(Rol obj, out string Mensaje)
        {
            Mensaje = Validate(obj);

            if (Mensaje != string.Empty)
            {
                return 0;
            }

            return objcd_rol.Registrar(obj, out Mensaje);
        }

        public bool Editar(Rol obj, out string Mensaje)
        {
            Mensaje = Validate(obj);

            if (Mensaje != string.Empty)
            {
                return false;
            }

            return objcd_rol.Editar(obj, out Mensaje);
        }

        // Método para eliminar un rol
        public bool Eliminar(Rol obj, out string Mensaje)
        {
            return objcd_rol.Eliminar(obj, out Mensaje);
        }
    }
}
