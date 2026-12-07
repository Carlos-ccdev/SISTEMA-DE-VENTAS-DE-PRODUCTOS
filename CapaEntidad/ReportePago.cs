using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CapaEntidad
{
    public class ReportePago
    {
        public string IdPago { get; set; }
        public string FechaRegistro { get; set; }
        public string MetodoPago { get; set; }
        public string NumeroTransaccion { get; set; }
        public string TipoDocumento { get; set; }
        public string NumeroDocumento { get; set; }
        public string DocumentoCliente { get; set; }
        public string NombreCliente { get; set; }
        public string MontoTotal { get; set; }
        public string UsuarioRegistro { get; set; }
        // "ANULADA" or empty
        public string Estado { get; set; }
    }
}
