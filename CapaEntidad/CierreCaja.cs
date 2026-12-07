using System;

namespace CapaEntidad
{
    // A saved cash closing, or the figures of the one still open
    public class CierreCaja
    {
        public int IdCierre { get; set; }
        public DateTime FechaCierre { get; set; }
        // Only for the open period: null when there is no earlier closing
        public DateTime? FechaCierreAnterior { get; set; }
        public string UsuarioRegistro { get; set; }
        public decimal MontoApertura { get; set; }
        public decimal VentasEfectivo { get; set; }
        public int CantidadEfectivo { get; set; }
        public decimal VentasQR { get; set; }
        public int CantidadQR { get; set; }
        public decimal MontoEsperado { get; set; }
        public decimal MontoContado { get; set; }
        public decimal Diferencia { get; set; }
        public string Observacion { get; set; }
    }
}
