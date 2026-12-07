using CapaDatos;
using CapaEntidad;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CapaNegocio
{
    public class CN_Categoria
    {
       
        private CD_Categoria objcd_Categoria = new CD_Categoria();

        public List<Categoria> Listar()
        {
            return objcd_Categoria.Listar();
        }

        // Normalizes the description and returns what is wrong with it
        private string Validate(Categoria obj)
        {
            obj.Descripcion = CN_Texto.Code(obj.Descripcion);

            if (obj.Descripcion.Length == 0)
                return "Es necesario la descripcion de la Categoria\n";

            string mensaje = InputRules.TooLong(obj.Descripcion, InputRules.ShortText, "La descripción");

            List<Categoria> records = Listar();
            string descripcion = obj.Descripcion;
            mensaje += InputRules.Unique(ref descripcion,
                records.FirstOrDefault(x => x.IdCategoria == obj.IdCategoria)?.Descripcion,
                records.Where(x => x.IdCategoria != obj.IdCategoria).Select(x => x.Descripcion),
                "Ya existe una categoría con esa descripción\n");
            obj.Descripcion = descripcion;

            return mensaje;
        }

        public int Registrar(Categoria obj, out string Mensaje)
        {
            Mensaje = Validate(obj);

            if (Mensaje != string.Empty)
            {
                return 0;
            }

            return objcd_Categoria.Registrar(obj, out Mensaje);
        }

        public bool Editar(Categoria obj, out string Mensaje)
        {
            Mensaje = Validate(obj);

            if (Mensaje != string.Empty)
            {
                return false;
            }

            return objcd_Categoria.Editar(obj, out Mensaje);
        }

        public bool Eliminar(Categoria obj, out string Mensaje)
        {
            return objcd_Categoria.Eliminar(obj, out Mensaje);
        }


    }
}
