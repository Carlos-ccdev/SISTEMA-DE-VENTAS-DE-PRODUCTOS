using System;

namespace CapaEntidad
{
    // One sale or purchase offered while the user types a document number
    public class DocumentSuggestion
    {
        public int Id { get; set; }
        public string Number { get; set; }
        public string DocumentType { get; set; }
        public DateTime Date { get; set; }
        public string Party { get; set; }
        public decimal Total { get; set; }
        // Only sales have a payment method
        public string PaymentMethod { get; set; }

        public bool IsVoided { get; set; }

        public override string ToString()
        {
            string text = $"{Number}  |  {DocumentType}  |  {Date:dd/MM/yyyy}  |  {Party}  |  {Total:0.00}";
            if (!string.IsNullOrEmpty(PaymentMethod))
                text += "  |  " + PaymentMethod;

            return IsVoided ? text + "  |  ANULADA" : text;
        }
    }
}
