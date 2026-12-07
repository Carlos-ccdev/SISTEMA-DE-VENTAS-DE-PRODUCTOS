using CapaEntidad;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace CapaPresentacion.Utilidades
{
    // Adds predictive document number suggestions to a search text box.
    // The list is a child of the box's form, so it can never float over other screens.
    internal sealed class DocumentSearch
    {
        private const int MinimumLength = 2;

        private readonly TextBox box;
        private readonly Func<string, List<DocumentSuggestion>> query;
        private readonly Action<DocumentSuggestion> load;
        private readonly Action notFound;
        private readonly ListBox list = new ListBox() { Visible = false, TabStop = false, HorizontalScrollbar = true, IntegralHeight = false };
        private bool picking;

        // Lets a screen that shares the box with other filters switch the suggestions off
        public Func<bool> IsActive { get; set; } = () => true;

        public DocumentSearch(TextBox box, Func<string, List<DocumentSuggestion>> query,
            Action<DocumentSuggestion> load, Action notFound)
        {
            this.box = box;
            this.query = query;
            this.load = load;
            this.notFound = notFound;

            box.TextChanged += (s, e) => Suggest();
            box.KeyDown += OnKeyDown;
            box.Leave += (s, e) => HideUnlessUsed();
            box.VisibleChanged += (s, e) => Hide();
            list.Leave += (s, e) => HideUnlessUsed();
            list.KeyDown += OnKeyDown;
            list.MouseClick += (s, e) =>
            {
                int index = list.IndexFromPoint(e.Location);
                if (index >= 0 && list.Items[index] is DocumentSuggestion suggestion)
                    Pick(suggestion);
            };
        }

        // For the search button and the Enter key
        public void Submit()
        {
            if (list.Visible && list.SelectedItem is DocumentSuggestion selected)
            {
                Pick(selected);
                return;
            }

            Hide();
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
                Pick(exact[0]);
                return;
            }

            box.Focus();
            Show(results.Cast<object>().ToArray());
        }

        private void Suggest()
        {
            string text = box.Text.Trim();
            // Text set by code (a pick, a PDF export) must not open the list
            if (picking || !box.Focused || !IsActive() || text.Length < MinimumLength)
            {
                Hide();
                return;
            }

            try
            {
                List<DocumentSuggestion> results = query(text);
                Show(results.Count > 0 ? results.Cast<object>().ToArray() : new object[] { "Sin coincidencias" });
            }
            catch (Exception)
            {
                // Enter or the search button shows the error detail
                Show(new object[] { "No se pudo consultar la base de datos" });
            }
        }

        private void Show(object[] items)
        {
            Form form = box.FindForm();
            if (form == null)
                return;

            if (list.Parent != form)
            {
                list.Font = box.Font;
                form.Controls.Add(list);
            }

            list.Items.Clear();
            list.Items.AddRange(items);
            if (items[0] is DocumentSuggestion)
                list.SelectedIndex = 0;

            int widest = items.Max(i => TextRenderer.MeasureText(i.ToString(), list.Font).Width) + 12;
            int width = Math.Min(Math.Max(widest, box.Width), form.ClientSize.Width);
            Point below = form.PointToClient(box.Parent.PointToScreen(new Point(box.Left, box.Bottom)));
            int left = Math.Max(0, Math.Min(below.X, form.ClientSize.Width - width));
            list.HorizontalExtent = widest;
            int height = Math.Min(items.Length, 8) * list.ItemHeight + 6 + (widest > width ? SystemInformation.HorizontalScrollBarHeight : 0);
            list.SetBounds(left, below.Y, width, height);
            list.Visible = true;
            list.BringToFront();
        }

        private void Hide()
        {
            list.Visible = false;
        }

        private void HideUnlessUsed()
        {
            if (!box.IsHandleCreated)
                return;

            // The next control only has the focus after this event ends
            box.BeginInvoke(new Action(() =>
            {
                if (!box.Focused && !list.Focused)
                    Hide();
            }));
        }

        private void OnKeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter && IsActive())
            {
                e.Handled = e.SuppressKeyPress = true;
                Submit();
            }
            else if (e.KeyCode == Keys.Escape && list.Visible)
            {
                e.Handled = e.SuppressKeyPress = true;
                Hide();
                box.Focus();
            }
            else if (sender == box && list.Visible && (e.KeyCode == Keys.Down || e.KeyCode == Keys.Up))
            {
                e.Handled = e.SuppressKeyPress = true;
                int next = list.SelectedIndex + (e.KeyCode == Keys.Down ? 1 : -1);
                if (next >= 0 && next < list.Items.Count && list.Items[next] is DocumentSuggestion)
                    list.SelectedIndex = next;
            }
        }

        private void Pick(DocumentSuggestion suggestion)
        {
            picking = true;
            try
            {
                box.Text = suggestion.Number;
                box.SelectionStart = box.TextLength;
            }
            finally
            {
                picking = false;
            }

            Hide();
            load(suggestion);
        }
    }
}
