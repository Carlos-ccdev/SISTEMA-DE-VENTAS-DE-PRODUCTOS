using CapaEntidad;
using CapaNegocio;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;

namespace CapaPresentacion.Utilidades
{
    // Suggests active products by any part of the code or the name
    internal sealed class ProductSearch
    {
        private readonly SuggestionList<Producto> suggestions;
        private List<Producto> products;

        public ProductSearch(TextBox box, Action<Producto> load)
        {
            suggestions = new SuggestionList<Producto>(box, Query, p => $"{p.Codigo} - {p.Nombre}", load);
            // Read again on every visit, so stock and prices are current
            box.Enter += (s, e) => products = null;
        }

        public bool TryPickSelected() => suggestions.TryPickSelected();

        private List<Producto> Query(string text)
        {
            if (products == null)
                products = new CN__Producto().Listar().Where(p => p.Estado).ToList();

            return products
                .Where(p => TextMatch.Contains(p.Codigo, text) || TextMatch.Contains(p.Nombre, text))
                .OrderByDescending(p => string.Equals(p.Codigo, text, StringComparison.OrdinalIgnoreCase))
                .Take(15)
                .ToList();
        }
    }
}
