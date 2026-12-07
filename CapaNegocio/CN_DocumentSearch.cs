using CapaDatos;
using CapaEntidad;
using System.Collections.Generic;

namespace CapaNegocio
{
    public class CN_DocumentSearch
    {
        private readonly CD_DocumentSearch data = new CD_DocumentSearch();

        public List<DocumentSuggestion> Sales(string text) => data.Sales(text);

        public List<DocumentSuggestion> Purchases(string text) => data.Purchases(text);
    }
}
