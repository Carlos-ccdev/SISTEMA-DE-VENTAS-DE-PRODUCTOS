using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

using CapaEntidad;
using CapaNegocio;

namespace CapaPresentacion
{
    // Default content of the main window
    internal class Dashboard : UserControl
    {
        private readonly Label title = NewLabel(16F, FontStyle.Bold);
        private readonly Label error = NewLabel(10F, FontStyle.Regular);
        private readonly List<Panel> stripes = new List<Panel>();

        private readonly Label[] values = new Label[8];
        private readonly Label[] details = new Label[8];

        private readonly DataGridView lowStock = NewGrid();
        private readonly DataGridView recentSales = NewGrid();

        public Dashboard()
        {
            Dock = DockStyle.Fill;
            Font = new Font("Segoe UI", 9F);
            Padding = new Padding(16);
            AutoScroll = true;
            AutoScrollMinSize = new Size(700, 500);

            title.Text = "Resumen del negocio";
            error.ForeColor = Color.Firebrick;
            error.Visible = false;

            TableLayoutPanel cards = NewTable(4, 2);
            string[] captions =
            {
                "Ventas de hoy", "Ventas del mes", "Efectivo (mes)", "QR (mes)",
                "Compras del mes", "Productos activos", "Unidades en stock", "Clientes activos"
            };
            for (int i = 0; i < captions.Length; i++)
                cards.Controls.Add(NewCard(captions[i], i), i % 4, i / 4);

            lowStock.Columns.Add("code", "Código");
            lowStock.Columns.Add("name", "Producto");
            lowStock.Columns.Add("stock", "Stock");
            lowStock.Columns["name"].FillWeight = 220;

            recentSales.Columns.Add("date", "Fecha");
            recentSales.Columns.Add("number", "Número");
            recentSales.Columns.Add("client", "Cliente");
            recentSales.Columns.Add("method", "Pago");
            recentSales.Columns.Add("total", "Total");
            recentSales.Columns["date"].FillWeight = 150;
            recentSales.Columns["client"].FillWeight = 160;

            TableLayoutPanel lists = NewTable(2, 1);
            lists.ColumnStyles[0].Width = 40;
            lists.ColumnStyles[1].Width = 60;
            lists.Controls.Add(NewSection("Stock bajo (" + CN_Dashboard.LowStockLimit + " o menos)", lowStock), 0, 0);
            lists.Controls.Add(NewSection("Últimas ventas", recentSales), 1, 0);

            TableLayoutPanel layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4 };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 220));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            layout.Controls.Add(title, 0, 0);
            layout.Controls.Add(error, 0, 1);
            layout.Controls.Add(cards, 0, 2);
            layout.Controls.Add(lists, 0, 3);
            Controls.Add(layout);
        }

        // showMoney is false for users without the reports permission
        public void RefreshData(bool showMoney)
        {
            BackColor = Theme.Background;
            title.ForeColor = Theme.Text;
            foreach (Panel stripe in stripes)
                stripe.BackColor = Theme.Accent;
            foreach (DataGridView grid in new[] { lowStock, recentSales })
            {
                grid.ColumnHeadersDefaultCellStyle.BackColor = Theme.Accent;
                grid.ColumnHeadersDefaultCellStyle.SelectionBackColor = Theme.Accent;
                grid.DefaultCellStyle.SelectionBackColor = Theme.AccentSoft;
                grid.Rows.Clear();
            }

            recentSales.Columns["total"].Visible = showMoney;

            DashboardSummary data;
            try
            {
                data = new CN_Dashboard().GetSummary();
            }
            catch (Exception ex)
            {
                for (int i = 0; i < values.Length; i++)
                {
                    values[i].Text = "-";
                    details[i].Text = "";
                }
                error.Text = "No se pudo cargar el resumen: " + ex.Message;
                error.Visible = true;
                return;
            }

            error.Visible = false;

            SetSales(0, data.SalesTodayAmount, data.SalesTodayCount, "ventas", showMoney);
            SetSales(1, data.SalesMonthAmount, data.SalesMonthCount, "ventas", showMoney);
            SetSales(2, data.CashAmount, data.CashCount, "ventas", showMoney);
            SetSales(3, data.QrAmount, data.QrCount, "ventas", showMoney);
            SetSales(4, data.PurchasesMonthAmount, data.PurchasesMonthCount, "compras", showMoney);
            values[5].Text = data.ActiveProducts.ToString("N0");
            values[6].Text = data.UnitsInStock.ToString("N0");
            values[7].Text = data.ActiveClients.ToString("N0");

            foreach (LowStockItem item in data.LowStock)
            {
                int row = lowStock.Rows.Add(item.Code, item.Name, item.Stock);
                if (item.Stock <= 0)
                    lowStock.Rows[row].DefaultCellStyle.ForeColor = Color.Firebrick;
            }

            foreach (RecentSale sale in data.RecentSales)
            {
                int row = recentSales.Rows.Add(sale.Date.ToString("dd/MM/yyyy HH:mm"), sale.Number, sale.Client,
                                               sale.IsVoided ? "ANULADA" : sale.PaymentMethod,
                                               showMoney ? sale.Total.ToString("N2") : "");
                if (sale.IsVoided)
                    recentSales.Rows[row].DefaultCellStyle.ForeColor = Color.Firebrick;
            }

            lowStock.ClearSelection();
            recentSales.ClearSelection();
        }

        private void SetSales(int card, decimal amount, int count, string noun, bool showMoney)
        {
            values[card].Text = showMoney ? amount.ToString("N2") : count.ToString("N0");
            details[card].Text = showMoney ? count.ToString("N0") + " " + noun : noun;
        }

        private Control NewCard(string caption, int index)
        {
            Panel card = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Surface, Margin = new Padding(0, 0, 10, 10) };

            Panel stripe = new Panel { Dock = DockStyle.Left, Width = 5 };
            stripes.Add(stripe);

            Label header = NewLabel(9F, FontStyle.Regular);
            header.Text = caption;
            header.ForeColor = Theme.MutedText;
            values[index] = NewLabel(18F, FontStyle.Bold);
            details[index] = NewLabel(9F, FontStyle.Regular);
            details[index].ForeColor = Theme.MutedText;

            FlowLayoutPanel stack = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                Padding = new Padding(8)
            };
            stack.Controls.Add(header);
            stack.Controls.Add(values[index]);
            stack.Controls.Add(details[index]);

            card.Controls.Add(stack);
            card.Controls.Add(stripe);
            return card;
        }

        private static Control NewSection(string caption, DataGridView grid)
        {
            Panel panel = new Panel { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 10, 0) };
            Label header = NewLabel(11F, FontStyle.Bold);
            header.Text = caption;
            header.AutoSize = false;
            header.Dock = DockStyle.Top;
            header.Height = 28;
            panel.Controls.Add(grid);
            panel.Controls.Add(header);
            return panel;
        }

        private static TableLayoutPanel NewTable(int columns, int rows)
        {
            TableLayoutPanel table = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = columns,
                RowCount = rows,
                Margin = new Padding(0, 8, 0, 0)
            };
            for (int i = 0; i < columns; i++)
                table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F / columns));
            for (int i = 0; i < rows; i++)
                table.RowStyles.Add(new RowStyle(SizeType.Percent, 100F / rows));
            return table;
        }

        private static Label NewLabel(float size, FontStyle style)
        {
            return new Label
            {
                AutoSize = true,
                Font = new Font("Segoe UI", size, style),
                ForeColor = Theme.Text,
                UseMnemonic = false
            };
        }

        private static DataGridView NewGrid()
        {
            DataGridView grid = new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AllowUserToResizeRows = false,
                RowHeadersVisible = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                BackgroundColor = Theme.Surface,
                BorderStyle = BorderStyle.None,
                EnableHeadersVisualStyles = false
            };
            grid.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
            grid.DefaultCellStyle.SelectionForeColor = Theme.Text;
            return grid;
        }
    }
}
