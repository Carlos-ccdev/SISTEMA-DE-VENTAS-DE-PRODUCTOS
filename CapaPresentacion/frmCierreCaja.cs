using CapaEntidad;
using CapaNegocio;
using CapaPresentacion.Utilidades;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace CapaPresentacion
{
    // Cash closing of the single till: the open period on the left, saved closings on the right
    internal sealed class frmCierreCaja : Form
    {
        private readonly Usuario user;

        private readonly Label period = new Label { AutoSize = true, MaximumSize = new Size(280, 0), ForeColor = Theme.MutedText };
        private readonly TextBox opening = new TextBox { Width = 280, MaxLength = 12 };
        private readonly TextBox cash = NewReadOnly();
        private readonly TextBox qr = NewReadOnly();
        private readonly TextBox expected = NewReadOnly();
        private readonly TextBox counted = new TextBox { Width = 280, MaxLength = 12 };
        private readonly TextBox difference = NewReadOnly();
        private readonly TextBox note = new TextBox { Width = 280, Height = 60, Multiline = true, MaxLength = 250 };
        private readonly Button close = new Button { Text = "Cerrar caja", Width = 280, Height = 36, FlatStyle = FlatStyle.Flat };

        private readonly DataGridView history = new DataGridView
        {
            Dock = DockStyle.Fill,
            ReadOnly = true,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            AllowUserToResizeRows = false,
            RowHeadersVisible = false,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            BackgroundColor = Theme.Surface,
            EnableHeadersVisualStyles = false,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.AllCells
        };

        // Individual closings, or their totals per period
        private readonly ComboBox view = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 130 };

        private CierreCaja current;
        private List<CierreCaja> closings = new List<CierreCaja>();

        public frmCierreCaja(Usuario user)
        {
            this.user = user;
            Text = "Cierre de caja";
            Font = new Font("Segoe UI", 9F);
            Padding = new Padding(12);

            FlowLayoutPanel inputs = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                AutoScroll = true
            };
            inputs.Controls.Add(NewTitle("Cierre de caja"));
            inputs.Controls.Add(period);
            AddField(inputs, "Monto de apertura:", opening);
            AddField(inputs, "Ventas en efectivo:", cash);
            AddField(inputs, "Ventas por QR (no están en la caja):", qr);
            AddField(inputs, "Efectivo esperado (apertura + efectivo):", expected);
            AddField(inputs, "Efectivo contado:", counted);
            AddField(inputs, "Diferencia (contado - esperado):", difference);
            AddField(inputs, "Observación (opcional):", note);
            close.BackColor = Theme.Accent;
            close.ForeColor = Color.White;
            close.Margin = new Padding(3, 12, 3, 3);
            inputs.Controls.Add(close);

            history.ColumnHeadersDefaultCellStyle.BackColor = Theme.Accent;
            history.ColumnHeadersDefaultCellStyle.SelectionBackColor = Theme.Accent;
            history.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
            history.DefaultCellStyle.SelectionBackColor = Theme.AccentSoft;
            history.DefaultCellStyle.SelectionForeColor = Theme.Text;
            view.Items.AddRange(new object[] { "Cada cierre", "Diario", "Semanal", "Mensual" });
            view.SelectedIndex = 0;
            view.SelectedIndexChanged += (s, e) => ShowHistory();

            FlowLayoutPanel heading = new FlowLayoutPanel { AutoSize = true, WrapContents = false };
            heading.Controls.Add(NewTitle("Historial de cierres"));
            heading.Controls.Add(new Label { Text = "Ver:", AutoSize = true, Margin = new Padding(20, 10, 3, 0) });
            view.Margin = new Padding(3, 7, 3, 3);
            heading.Controls.Add(view);

            TableLayoutPanel body = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 2, BackColor = Theme.Surface, ForeColor = Theme.Text, Padding = new Padding(12) };
            body.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 320));
            body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            body.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            body.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            body.Controls.Add(inputs, 0, 0);
            body.SetRowSpan(inputs, 2);
            body.Controls.Add(heading, 1, 0);
            body.Controls.Add(history, 1, 1);
            Controls.Add(body);

            opening.TextChanged += (s, e) => UpdateFigures();
            counted.TextChanged += (s, e) => UpdateFigures();
            close.Click += (s, e) => CloseTill();
            Load += (s, e) => Reload();
        }

        // Reads the open period and the history again. False when they could not be read.
        private bool Reload()
        {
            try
            {
                CN_CierreCaja service = new CN_CierreCaja();
                current = service.OpenPeriod();
                closings = service.History();
                ShowHistory();
            }
            catch (Exception ex)
            {
                current = null;
                Notify("No se pudo consultar la caja: " + ex.Message, MessageBoxIcon.Error);
            }

            close.Enabled = current != null;
            if (current != null)
            {
                period.Text = current.FechaCierreAnterior.HasValue
                    ? "Ventas desde el cierre del " + current.FechaCierreAnterior.Value.ToString("dd/MM/yyyy HH:mm") + "."
                    : "Aún no hay cierres: incluye todas las ventas registradas.";
            }
            UpdateFigures();
            return current != null;
        }

        private void ShowHistory()
        {
            history.Columns.Clear();

            if (view.SelectedIndex == 0)
            {
                AddColumns("Fecha", "Usuario", "Apertura", "Efectivo", "QR", "Esperado", "Contado", "Diferencia", "Observación");
                foreach (CierreCaja c in closings)
                {
                    history.Rows.Add(c.FechaCierre.ToString("dd/MM/yyyy HH:mm"), c.UsuarioRegistro,
                        Money(c.MontoApertura), Money(c.VentasEfectivo), Money(c.VentasQR), Money(c.MontoEsperado),
                        Money(c.MontoContado), Money(c.Diferencia), c.Observacion);
                }
            }
            else
            {
                // Opening and counted amounts are not added up: the same cash would be counted many times
                AddColumns("Período", "Cierres", "Efectivo", "QR", "Total vendido", "Diferencia");
                foreach (var group in closings.GroupBy(c => PeriodStart(c.FechaCierre)).OrderByDescending(g => g.Key))
                {
                    decimal cashSales = group.Sum(c => c.VentasEfectivo);
                    decimal qrSales = group.Sum(c => c.VentasQR);
                    history.Rows.Add(PeriodName(group.Key), group.Count(), Money(cashSales), Money(qrSales),
                        Money(cashSales + qrSales), Money(group.Sum(c => c.Diferencia)));
                }
            }

            history.ClearSelection();
        }

        private void AddColumns(params string[] headers)
        {
            foreach (string header in headers)
                history.Columns.Add(header, header);
        }

        // A closing belongs to the period of the day it was registered; weeks start on Monday
        private DateTime PeriodStart(DateTime date)
        {
            if (view.SelectedIndex == 2)
                return date.Date.AddDays(-(((int)date.DayOfWeek + 6) % 7));

            return view.SelectedIndex == 3 ? new DateTime(date.Year, date.Month, 1) : date.Date;
        }

        private string PeriodName(DateTime start)
        {
            if (view.SelectedIndex == 2)
                return start.ToString("dd/MM") + " - " + start.AddDays(6).ToString("dd/MM/yyyy");

            return start.ToString(view.SelectedIndex == 3 ? "MMMM yyyy" : "dd/MM/yyyy");
        }

        private void UpdateFigures()
        {
            cash.Text = current == null ? "" : Money(current.VentasEfectivo) + "   (" + current.CantidadEfectivo + " ventas)";
            qr.Text = current == null ? "" : Money(current.VentasQR) + "   (" + current.CantidadQR + " ventas)";

            decimal start, count;
            bool hasStart = TryAmount(opening.Text, out start) && current != null;
            expected.Text = hasStart ? Money(start + current.VentasEfectivo) : "";
            difference.Text = hasStart && TryAmount(counted.Text, out count)
                ? Money(count - start - current.VentasEfectivo)
                : "";
        }

        private void CloseTill()
        {
            decimal start, count;
            if (!TryAmount(opening.Text, out start) || !TryAmount(counted.Text, out count))
            {
                Notify("Ingrese el monto de apertura y el efectivo contado (por ejemplo 150.50).", MessageBoxIcon.Exclamation);
                return;
            }

            // A sale may have been registered since the screen was opened
            if (!Reload())
                return;

            string question = "Efectivo esperado: " + Money(start + current.VentasEfectivo) +
                "\nEfectivo contado: " + Money(count) +
                "\nDiferencia: " + Money(count - start - current.VentasEfectivo) +
                "\n\nUn cierre no se puede modificar después. ¿Registrar el cierre?";
            if (MessageBox.Show(question, "Cerrar caja", MessageBoxButtons.YesNo, MessageBoxIcon.Question,
                    MessageBoxDefaultButton.Button2) != DialogResult.Yes)
                return;

            int id;
            string message;
            if (!new CN_CierreCaja().Register(user.IdUsuario, start, count, note.Text, out id, out message))
            {
                Notify(message, MessageBoxIcon.Exclamation);
                return;
            }

            opening.Clear();
            counted.Clear();
            note.Clear();
            Reload();

            // The saved figures are the ones that count
            CierreCaja saved = closings.FirstOrDefault();
            if (saved != null)
                message += "\n\nEfectivo esperado: " + Money(saved.MontoEsperado) + "\nDiferencia: " + Money(saved.Diferencia);
            Notify(message, MessageBoxIcon.Information);
        }

        // The till columns are DECIMAL(12,2)
        private static bool TryAmount(string text, out decimal amount) =>
            Amount.TryParse(text, out amount, 9999999999m);

        private static string Money(decimal amount) => amount.ToString("0.00");

        private void Notify(string message, MessageBoxIcon icon)
        {
            MessageBox.Show(message, "Mensaje", MessageBoxButtons.OK, icon);
        }

        private static TextBox NewReadOnly() => new TextBox { Width = 280, ReadOnly = true, TabStop = false };

        private static Label NewTitle(string text)
        {
            return new Label { Text = text, AutoSize = true, Font = new Font("Segoe UI", 14F, FontStyle.Bold), Margin = new Padding(3, 3, 3, 8) };
        }

        private static void AddField(Control panel, string caption, Control field)
        {
            panel.Controls.Add(new Label { Text = caption, AutoSize = true, Margin = new Padding(3, 8, 3, 0) });
            panel.Controls.Add(field);
        }
    }
}
