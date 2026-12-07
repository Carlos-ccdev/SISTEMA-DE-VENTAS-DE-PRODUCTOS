using CapaNegocio;
using System.Globalization;
using System.Text.RegularExpressions;

namespace CapaPresentacion.Utilidades
{
    // Single parser for typed money: comma or point as decimal separator, never a thousands separator
    internal static class Amount
    {
        private static readonly Regex Format = new Regex(@"^([0-9]+([.,][0-9]{0,2})?|[.,][0-9]{1,2})$");

        // The default limit is what a DECIMAL(10,2) column holds
        public static bool TryParse(string text, out decimal amount, decimal max = CN_Venta.MaxAmount)
        {
            amount = 0;
            string value = (text ?? string.Empty).Trim();
            return Format.IsMatch(value)
                   && decimal.TryParse(value.Replace(',', '.'), NumberStyles.AllowDecimalPoint,
                       CultureInfo.InvariantCulture, out amount)
                   && amount <= max;
        }

        // Keys a money box accepts; pasted text is still checked by TryParse
        public static bool IsAllowedKey(char key) =>
            char.IsDigit(key) || char.IsControl(key) || key == '.' || key == ',';
    }
}
