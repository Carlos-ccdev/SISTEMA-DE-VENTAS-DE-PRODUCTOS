using CapaDatos;
using CapaEntidad;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CapaNegocio
{
    public class CN_Negocio
    {


        private CD_Negocio objcd_negocio = new CD_Negocio();


        public Negocio ObtenerDatos()
        {
            return objcd_negocio.ObtenerDatos();
        }

        public bool GuardarDatos(Negocio obj, out string Mensaje)
        {
            obj.Nombre = CN_Texto.Clean(obj.Nombre);
            obj.RUC = CN_Texto.Code(obj.RUC);
            obj.Direccion = CN_Texto.Clean(obj.Direccion);

            Mensaje = string.Empty;

            if (obj.Nombre.Length == 0)
            {
                Mensaje += "Es necesario el nombre\n";
            }

            if (obj.RUC.Length == 0)
            {
                Mensaje += "Es necesario el numero de RUC\n";
            }

            if (obj.Direccion.Length == 0)
            {
                Mensaje += "Es necesario la direccion\n";
            }

            Mensaje += InputRules.TooLong(obj.Nombre, InputRules.BusinessName, "El nombre");
            Mensaje += InputRules.TooLong(obj.RUC, InputRules.BusinessName, "El RUC");
            Mensaje += InputRules.TooLong(obj.Direccion, InputRules.Address, "La dirección");

            if (Mensaje != string.Empty)
            {
                return false;
            }
            else
            {
                return objcd_negocio.GuardarDatos(obj, out Mensaje);
            }


        }

        public byte[] GetPaymentQr() => objcd_negocio.GetPaymentQr();

        public void SavePaymentQr(byte[] image) => objcd_negocio.SavePaymentQr(image);

        public byte[] ObtenerLogo(out bool obtenido)
        {
            return objcd_negocio.ObtenerLogo(out obtenido);
        }


        public bool ActualizarLogo(byte[] imagen, out string mensaje)
        {
            return objcd_negocio.ActualizarLogo(imagen, out mensaje);
        }


    }
}
