using System.Drawing;
using System.Windows.Forms;

namespace CapaPresentacion
{
    // Base of the first start screens. Layout panels size everything from the font.
    internal abstract class SetupDialog : Form
    {
        private readonly TableLayoutPanel panel = new TableLayoutPanel
        {
            ColumnCount = 1,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Padding = new Padding(12)
        };

        protected SetupDialog(string title, string explanation)
        {
            SuspendLayout();
            AutoScaleDimensions = new SizeF(6F, 13F);
            AutoScaleMode = AutoScaleMode.Font;

            Text = title;
            BackColor = Theme.Surface;
            ForeColor = Theme.Text;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            // There is no window behind these screens yet
            StartPosition = FormStartPosition.CenterScreen;
            MaximizeBox = false;
            MinimizeBox = false;
            AutoSize = true;
            AutoSizeMode = AutoSizeMode.GrowAndShrink;

            panel.Controls.Add(new Label
            {
                Text = explanation,
                AutoSize = true,
                MaximumSize = new Size(320, 0),
                ForeColor = Theme.MutedText,
                Margin = new Padding(3, 0, 3, 10)
            });
        }

        protected TextBox AddField(string caption, int maxLength = 128)
        {
            TextBox box = new TextBox { Width = 320, MaxLength = maxLength };
            panel.Controls.Add(new Label { Text = caption, AutoSize = true });
            panel.Controls.Add(box);
            return box;
        }

        protected void AddControl(Control control)
        {
            panel.Controls.Add(control);
        }

        // Call once, after the fields. The last action is the default one.
        protected void AddButtons(params Button[] actions)
        {
            FlowLayoutPanel buttons = new FlowLayoutPanel { AutoSize = true, Anchor = AnchorStyles.Right };
            foreach (Button action in actions)
            {
                action.AutoSize = true;
                buttons.Controls.Add(action);
            }

            Button primary = actions[actions.Length - 1];
            primary.BackColor = Theme.Accent;
            primary.ForeColor = Color.White;
            primary.FlatStyle = FlatStyle.Flat;

            Button exit = new Button { Text = "Salir", AutoSize = true, DialogResult = DialogResult.Cancel };
            buttons.Controls.Add(exit);
            panel.Controls.Add(buttons);

            Controls.Add(panel);
            AcceptButton = primary;
            CancelButton = exit;
            ResumeLayout(false);
            PerformLayout();
        }

        protected void Warn(string message)
        {
            MessageBox.Show(this, message, "Mensaje", MessageBoxButtons.OK, MessageBoxIcon.Exclamation);
        }
    }
}
