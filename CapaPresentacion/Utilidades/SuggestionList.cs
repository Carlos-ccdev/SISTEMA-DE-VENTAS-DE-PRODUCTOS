using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace CapaPresentacion.Utilidades
{
    // Predictive suggestion list under a text box.
    // The list is a child of the box's form, so it can never float over other screens.
    internal sealed class SuggestionList<T> : IMessageFilter where T : class
    {
        public const int MinimumLength = 2;

        private const int LeftButtonDown = 0x201;
        private const int RightButtonDown = 0x204;
        private const int NonClientLeftButtonDown = 0xA1;

        private sealed class Item
        {
            public T Value;
            public string Label;
            public override string ToString() => Label;
        }

        private readonly TextBox box;
        private readonly Func<string, List<T>> query;
        private readonly Func<T, string> label;
        private readonly Action<T> pick;
        private readonly ListBox list = new ListBox() { Visible = false, TabStop = false, HorizontalScrollbar = true, IntegralHeight = false };
        private bool picking;
        private bool watching;

        // Lets a screen that shares the box with other filters switch the suggestions off
        public Func<bool> IsActive { get; set; } = () => true;

        // When set, Enter is handled here; otherwise the box keeps its own Enter handler
        public Action Enter { get; set; }

        public SuggestionList(TextBox box, Func<string, List<T>> query, Func<T, string> label, Action<T> pick)
        {
            this.box = box;
            this.query = query;
            this.label = label;
            this.pick = pick;

            box.TextChanged += (s, e) => Suggest();
            box.KeyDown += OnKeyDown;
            box.Leave += (s, e) => HideUnlessUsed();
            box.VisibleChanged += (s, e) => Hide();
            box.Disposed += (s, e) => Hide();
            list.Leave += (s, e) => HideUnlessUsed();
            list.KeyDown += OnKeyDown;
            list.MouseClick += (s, e) =>
            {
                int index = list.IndexFromPoint(e.Location);
                if (index >= 0 && list.Items[index] is Item item)
                    Choose(item.Value);
            };
        }

        // Picks the highlighted suggestion, if the list is open
        public bool TryPickSelected()
        {
            if (list.Visible && list.SelectedItem is Item item)
            {
                Choose(item.Value);
                return true;
            }

            Hide();
            return false;
        }

        public void Show(List<T> results)
        {
            Show(results.Select(r => (object)new Item() { Value = r, Label = label(r) }).ToArray());
        }

        public void Hide()
        {
            list.Visible = false;
            if (watching)
            {
                Application.RemoveMessageFilter(this);
                watching = false;
            }
        }

        // Closes the list on clicks outside it, including areas that never take the focus
        bool IMessageFilter.PreFilterMessage(ref Message m)
        {
            if ((m.Msg == LeftButtonDown || m.Msg == RightButtonDown || m.Msg == NonClientLeftButtonDown)
                && m.HWnd != box.Handle && m.HWnd != list.Handle)
                Hide();

            return false;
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
                List<T> results = query(text);
                if (results.Count > 0)
                    Show(results);
                else
                    Show(new object[] { "Sin coincidencias" });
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
            if (items[0] is Item)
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

            if (!watching)
            {
                Application.AddMessageFilter(this);
                watching = true;
            }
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
            if (e.KeyCode == Keys.Enter && Enter != null && IsActive())
            {
                e.Handled = e.SuppressKeyPress = true;
                Enter();
            }
            else if (e.KeyCode == Keys.Enter && Enter == null && sender == list)
            {
                e.Handled = e.SuppressKeyPress = true;
                TryPickSelected();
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
                if (next >= 0 && next < list.Items.Count && list.Items[next] is Item)
                    list.SelectedIndex = next;
            }
        }

        public void Choose(T value)
        {
            Hide();
            picking = true;
            try
            {
                pick(value);
            }
            finally
            {
                picking = false;
            }
        }
    }
}
