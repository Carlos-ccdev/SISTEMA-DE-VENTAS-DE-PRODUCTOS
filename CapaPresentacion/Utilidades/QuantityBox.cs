using System.Globalization;
using System.Windows.Forms;

namespace CapaPresentacion.Utilidades
{
    // A NumericUpDown silently rounds or clamps what was typed as soon as it loses the focus.
    // This one leaves invalid text on screen, so it can be reported when the product is added.
    internal sealed class QuantityBox : NumericUpDown
    {
        // Takes the place and settings of the control created by the designer
        public static QuantityBox Replace(NumericUpDown original)
        {
            QuantityBox box = new QuantityBox
            {
                Name = original.Name,
                Bounds = original.Bounds,
                Margin = original.Margin,
                Anchor = original.Anchor,
                TabIndex = original.TabIndex,
                Minimum = original.Minimum,
                Maximum = original.Maximum,
                Value = original.Value
            };

            Control parent = original.Parent;
            int index = parent.Controls.GetChildIndex(original);
            parent.Controls.Add(box);
            parent.Controls.SetChildIndex(box, index);
            original.Dispose();
            return box;
        }

        // False, with a warning, when the text is not a whole number inside the limits
        public bool TryGet(out int quantity)
        {
            if (IsValid(out quantity))
                return true;

            MessageBox.Show($"La cantidad debe ser un número entero entre {Minimum:0} y {Maximum:0}.",
                "Mensaje", MessageBoxButtons.OK, MessageBoxIcon.Exclamation);
            Select();
            return false;
        }

        public void Reset()
        {
            Value = Minimum;
            Text = Minimum.ToString("0"); // also replaces empty or rejected text
            UserEdit = false;
        }

        protected override void ValidateEditText()
        {
            if (IsValid(out _))
                base.ValidateEditText();
        }

        protected override void UpdateEditText()
        {
            if (!UserEdit || IsValid(out _))
                base.UpdateEditText();
        }

        private bool IsValid(out int quantity) =>
            int.TryParse(Text.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out quantity)
            && quantity >= Minimum && quantity <= Maximum;
    }
}
