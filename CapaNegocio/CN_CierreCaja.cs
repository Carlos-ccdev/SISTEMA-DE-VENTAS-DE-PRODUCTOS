using CapaDatos;
using CapaEntidad;
using System;
using System.Collections.Generic;

namespace CapaNegocio
{
    public class CN_CierreCaja
    {
        private readonly CD_CierreCaja data = new CD_CierreCaja();

        public CierreCaja OpenPeriod() => data.OpenPeriod();

        public List<CierreCaja> History() => data.History();

        public bool Register(int userId, decimal openingAmount, decimal countedAmount, string note,
            out int closingId, out string message)
        {
            closingId = 0;
            note = string.IsNullOrWhiteSpace(note) ? null : note.Trim();

            try
            {
                return data.Register(userId, openingAmount, countedAmount, note, out closingId, out message);
            }
            catch (Exception ex)
            {
                message = "No se pudo registrar el cierre de caja: " + ex.Message;
                return false;
            }
        }
    }
}
