using System;
using System.Windows.Forms;

namespace CapaPresentacion.Utilidades
{
    // Filters the grid rows by the chosen column while the user types
    internal sealed class GridSearch
    {
        private readonly TextBox box;
        private readonly ComboBox column;
        private readonly DataGridView grid;
        private readonly Action filtered;

        // Lets a screen that shares the box with a lookup keep its own Enter key
        public Func<bool> HandlesEnter { get; set; } = () => true;

        public GridSearch(TextBox box, ComboBox column, DataGridView grid, Action filtered = null)
        {
            this.box = box;
            this.column = column;
            this.grid = grid;
            this.filtered = filtered;

            box.TextChanged += (s, e) => Apply();
            column.SelectedIndexChanged += (s, e) => Apply();
            box.KeyDown += (s, e) =>
            {
                if (e.KeyCode != Keys.Enter || !HandlesEnter())
                    return;

                e.Handled = e.SuppressKeyPress = true;
                Apply(true);
            };
        }

        // Typing needs two characters; the search button and Enter accept any text
        public void Apply(bool requested = false)
        {
            if (!(column.SelectedItem is OpcionCombo option))
                return;

            string name = option.Valor.ToString();
            string text = box.Text.Trim();
            bool all = text.Length < (requested ? 1 : SuggestionList<object>.MinimumLength);

            foreach (DataGridViewRow row in grid.Rows)
            {
                if (!row.IsNewRow)
                    row.Visible = all || TextMatch.Contains(row.Cells[name].Value, text);
            }

            filtered?.Invoke();
        }
    }
}
