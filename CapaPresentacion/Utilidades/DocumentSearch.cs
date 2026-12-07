using CapaEntidad;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;

namespace CapaPresentacion.Utilidades
{
    // Adds predictive document number suggestions to a search text box.
    internal sealed class DocumentSearch
    {
        private readonly TextBox box;
        private readonly Func<string, List<DocumentSuggestion>> query;
        private readonly Action<DocumentSuggestion> load;
        private readonly Action notFound;
        private readonly SuggestionList<DocumentSuggestion> suggestions;

        // Lets a screen that shares the box with other filters switch the suggestions off
        public Func<bool> IsActive
        {
            get => suggestions.IsActive;
            set => suggestions.IsActive = value;
        }

        public DocumentSearch(TextBox box, Func<string, List<DocumentSuggestion>> query,
            Action<DocumentSuggestion> load, Action notFound)
        {
            this.box = box;
            this.query = query;
            this.load = load;
            this.notFound = notFound;
            suggestions = new SuggestionList<DocumentSuggestion>(box, query, s => s.ToString(), Pick) { Enter = Submit };
        }

        // For the search button and the Enter key
        public void Submit()
        {
            if (suggestions.TryPickSelected())
                return;

            string text = box.Text.Trim();
            if (text.Length == 0)
            {
                MessageBox.Show("Ingrese un número de documento.", "Mensaje", MessageBoxButtons.OK, MessageBoxIcon.Exclamation);
                return;
            }

            List<DocumentSuggestion> results;
            try
            {
                results = query(text);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"No se pudo buscar el documento: {ex.Message}", "Mensaje", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            if (results.Count == 0)
            {
                notFound();
                MessageBox.Show($"No se encontró ningún documento con el número {text}.", "Mensaje", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            // "32" means 00032; a repeated or partial number is chosen from the list
            List<DocumentSuggestion> exact = results.Where(r => r.Number == text || r.Number == text.PadLeft(5, '0')).ToList();
            if (exact.Count == 1)
            {
                suggestions.Choose(exact[0]);
                return;
            }

            box.Focus();
            suggestions.Show(results);
        }

        private void Pick(DocumentSuggestion suggestion)
        {
            box.Text = suggestion.Number;
            box.SelectionStart = box.TextLength;
            load(suggestion);
        }
    }
}
