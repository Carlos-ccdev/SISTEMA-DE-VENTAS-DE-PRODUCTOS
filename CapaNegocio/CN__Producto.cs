using CapaDatos;
using CapaEntidad;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CapaNegocio
{
    public class CN__Producto
    {


        private CD_Producto objcd_Producto = new CD_Producto();


        public List<Producto> Listar()
        {
            return objcd_Producto.Listar();
        }

        // Lengths of the parameters of sp_RegistrarProducto and sp_ModificarProducto
        public const int CodeLength = 20;
        public const int NameLength = 30;
        public const int DescriptionLength = 30;

        public int Registrar(Producto obj, out string Mensaje)
        {
            Mensaje = Validate(obj);

            if (Mensaje != string.Empty)
                return 0;

            return objcd_Producto.Registrar(obj, out Mensaje);
        }


        public bool Editar(Producto obj, out string Mensaje)
        {
            Mensaje = Validate(obj);

            if (Mensaje != string.Empty)
                return false;

            return objcd_Producto.Editar(obj, out Mensaje);
        }

        // The rules (administrator, above zero, not below the purchase price) live in the procedure
        public bool CambiarPrecioVenta(int idProducto, decimal precioVenta, int actingUserId, out string Mensaje)
        {
            return objcd_Producto.CambiarPrecioVenta(idProducto, precioVenta, actingUserId, out Mensaje);
        }

        // Normalizes the typed values and returns what is wrong with them
        private string Validate(Producto obj)
        {
            obj.Codigo = CN_Texto.Code(obj.Codigo);
            obj.Nombre = CN_Texto.Clean(obj.Nombre);
            obj.Descripcion = CN_Texto.Clean(obj.Descripcion);

            string message = string.Empty;

            if (obj.Codigo.Length == 0 || obj.Codigo.Length > CodeLength)
                message += $"El código es obligatorio y debe tener máximo {CodeLength} caracteres\n";
            else if (IsCodeTaken(obj))
                message += "Ya existe un producto con el mismo código\n";

            if (obj.Nombre.Length == 0 || obj.Nombre.Length > NameLength)
                message += $"El nombre es obligatorio y debe tener máximo {NameLength} caracteres\n";

            if (obj.Descripcion.Length == 0 || obj.Descripcion.Length > DescriptionLength)
                message += $"La descripción es obligatoria y debe tener máximo {DescriptionLength} caracteres\n";

            if (obj.oCategoria == null || obj.oCategoria.IdCategoria <= 0)
                message += "Debe seleccionar una categoría válida\n";

            return message;
        }

        // Codes that differ only in spaces or casing are the same code.
        // A product that keeps its code can still be edited.
        private bool IsCodeTaken(Producto obj)
        {
            List<Producto> products = Listar();
            string key = CodeKey(obj.Codigo);

            if (products.Any(p => p.IdProducto == obj.IdProducto && CodeKey(p.Codigo) == key))
                return false;

            return products.Any(p => p.IdProducto != obj.IdProducto && CodeKey(p.Codigo) == key);
        }

        private static string CodeKey(string code) =>
            new string(CN_Texto.Code(code).Where(c => !char.IsWhiteSpace(c)).ToArray());


        public bool Eliminar(Producto obj, out string Mensaje)
        {
            return objcd_Producto.Eliminar(obj, out Mensaje);
        }
    }
}
