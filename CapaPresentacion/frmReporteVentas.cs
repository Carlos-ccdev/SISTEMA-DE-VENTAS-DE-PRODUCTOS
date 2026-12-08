using CapaEntidad;
using CapaNegocio;
using CapaPresentacion.Utilidades;
using ClosedXML.Excel;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace CapaPresentacion
{
    public partial class frmReporteVentas : Form
    {
        private Label totalsLabel;

        private FormLayout layout;

        private readonly GridSearch gridSearch;

        public frmReporteVentas()
        {
            InitializeComponent();
            gridSearch = new GridSearch(txtbusqueda, cbobusqueda, dgvdata, UpdateTotals);
            dgvdata.Columns.Add("Estado", "Estado");
            SetUpLayout();
        }

        private void SetUpLayout()
        {
            dgvdata.Height -= 24; // room for the totals under the grid
            Rectangle design = new Rectangle(0, 0, label1.Right + 13, label1.Bottom + 6);
            FormLayout.Row(label4.Left, FormLayout.CenterOf(txtfechainicio),
                label4, txtfechainicio, label3, txtfechafin, btnbuscarreporte);
            int tools = FormLayout.CenterOf(btnexportar);
            FormLayout.Row(btnexportar.Left, tools, btnexportar);
            cbobusqueda.Width = Math.Max(cbobusqueda.Width, 150);
            FormLayout.RowEndingAt(btnlimpiarbuscador.Right, tools,
                label11, cbobusqueda, txtbusqueda, btnbuscar, btnlimpiarbuscador);
            layout = new FormLayout(this, design, new Size(1120, 528), 0);
            layout.Set(Fit.Wide, label10);
            layout.Set(Fit.Wide | Fit.Tall, label1, dgvdata);
            layout.Set(Fit.Right, label11, cbobusqueda, txtbusqueda, btnbuscar, btnlimpiarbuscador);
        }

        private void frmReporteVentas_Load(object sender, EventArgs e)
        {
            foreach (DataGridViewColumn columna in dgvdata.Columns)
            {
                cbobusqueda.Items.Add(new OpcionCombo() { Valor = columna.Name, Texto = columna.HeaderText });
            }
            cbobusqueda.DisplayMember = "Texto";
            cbobusqueda.ValueMember = "Valor";
            cbobusqueda.SelectedIndex = 0;

            totalsLabel = ReportTotals.AddLabel(this, btnexportar);
            Rectangle grid = layout.DesignOf(dgvdata);
            layout.Add(totalsLabel, new Rectangle(grid.Left, grid.Bottom + 4, 0, 0), Fit.Bottom);
            UpdateTotals();
        }

        private void UpdateTotals()
        {
            // The column list fires its first change before the label exists
            if (totalsLabel == null)
                return;

            ReportTotals.Show(totalsLabel, dgvdata, "TipoDocumento", "NumeroDocumento");
        }

        private void btnbuscarreporte_Click(object sender, EventArgs e)
        {
            if (txtfechainicio.Value.Date > txtfechafin.Value.Date)
            {
                MessageBox.Show("La fecha de inicio no puede ser posterior a la fecha fin.", "Mensaje", MessageBoxButtons.OK, MessageBoxIcon.Exclamation);
                return;
            }

            List<ReporteVenta> lista = new List<ReporteVenta>();

            dgvdata.Rows.Clear();

            try
            {
                lista = new CN_Reporte().Venta(txtfechainicio.Value.ToString(), txtfechafin.Value.ToString());
            }
            catch (Exception ex)
            {
                MessageBox.Show($"No se pudo consultar el reporte: {ex.Message}", "Mensaje", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }

            foreach (ReporteVenta rv in lista)
            {
                int row = dgvdata.Rows.Add(new object[] {
                    rv.FechaRegistro,
                    rv.TipoDocumento,
                    rv.NumeroDocumento,
                    rv.MontoTotal,
                    rv.UsuarioRegistro,
                    rv.DocumentoCliente,
                    rv.NombreCliente,
                    rv.CodigoProducto,
                    rv.NombreProducto,
                    rv.Categoria,
                    rv.PrecioVenta,
                    rv.Cantidad,
                    rv.SubTotal,
                    rv.Estado
                });
                if (rv.Estado != "")
                    dgvdata.Rows[row].DefaultCellStyle.ForeColor = Color.Firebrick;
            }

            gridSearch.Apply();
            UpdateTotals();
        }

        private void btnbuscar_Click(object sender, EventArgs e)
        {
            gridSearch.Apply(true);
        }

        private void btnlimpiarbuscador_Click(object sender, EventArgs e)
        {
            txtbusqueda.Text = "";
            foreach (DataGridViewRow row in dgvdata.Rows)
            {
                row.Visible = true;
            }

            UpdateTotals();
        }

        private void btnexportar_Click(object sender, EventArgs e)
        {
            if (dgvdata.Rows.Count < 1)
            {

                MessageBox.Show("No hay registros para exportar", "Mensaje", MessageBoxButtons.OK, MessageBoxIcon.Exclamation);

            }
            else
            {

                DataTable dt = ReportExport.ToDataTable(dgvdata);

                SaveFileDialog savefile = new SaveFileDialog();
                savefile.FileName = string.Format("ReporteVentas_{0}.xlsx", DateTime.Now.ToString("yyyyMMddHHmmss"));
                savefile.Filter = "Excel Files | *.xlsx";

                if (savefile.ShowDialog() == DialogResult.OK)
                {

                    try
                    {
                        XLWorkbook wb = new XLWorkbook();
                        var hoja = wb.Worksheets.Add(dt, "Informe");
                        hoja.ColumnsUsed().AdjustToContents();
                        wb.SaveAs(savefile.FileName);
                        MessageBox.Show("Reporte Generado", "Mensaje", MessageBoxButtons.OK, MessageBoxIcon.Information);

                    }
                    catch
                    {
                        MessageBox.Show("Error al generar reporte", "Mensaje", MessageBoxButtons.OK, MessageBoxIcon.Exclamation);
                    }

                }

            }
        }
    }

    // Excel data of the visible report rows. Amounts and quantities are typed as numbers;
    // every other column, including codes and document numbers, stays text.
    internal static class ReportExport
    {
        public static DataTable ToDataTable(DataGridView grid)
        {
            DataTable dt = new DataTable();
            List<DataGridViewColumn> columns = grid.Columns.Cast<DataGridViewColumn>().ToList();

            foreach (DataGridViewColumn column in columns)
                dt.Columns.Add(column.HeaderText, ColumnType(column.Name));

            foreach (DataGridViewRow row in grid.Rows)
            {
                if (!row.Visible)
                    continue;

                dt.Rows.Add(columns.Select(c => CellValue(row.Cells[c.Index].Value, ColumnType(c.Name))).ToArray());
            }

            return dt;
        }

        private static Type ColumnType(string columnName)
        {
            switch (columnName)
            {
                case "MontoTotal":
                case "PrecioCompra":
                case "PrecioVenta":
                case "SubTotal":
                    return typeof(decimal);
                case "Cantidad":
                    return typeof(int);
                default:
                    return typeof(string);
            }
        }

        private static object CellValue(object value, Type type)
        {
            string text = Convert.ToString(value);

            if (type == typeof(string))
                return text;

            // The grid holds the amounts formatted with the current culture
            return text == "" ? (object)DBNull.Value : Convert.ChangeType(text, type);
        }
    }

    // Totals of the visible detail rows, shared by the sales and purchase reports.
    // MontoTotal is never summed because it repeats on every product line of a document.
    // Voided documents stay listed but are not counted.
    internal static class ReportTotals
    {
        public static Label AddLabel(Form form, Control leftNeighbor)
        {
            Label label = new Label()
            {
                AutoSize = true,
                BackColor = Color.White,
                Location = new Point(leftNeighbor.Right + 20, leftNeighbor.Top + (leftNeighbor.Height - 16) / 2)
            };

            form.Controls.Add(label);
            label.BringToFront();
            return label;
        }

        public static void Show(Label label, DataGridView grid, params string[] documentKeyColumns)
        {
            List<DataGridViewRow> rows = grid.Rows.Cast<DataGridViewRow>()
                .Where(r => r.Visible && !(grid.Columns.Contains("Estado") && Convert.ToString(r.Cells["Estado"].Value) == "ANULADA"))
                .ToList();

            int documents = rows
                .Select(r => string.Join("|", documentKeyColumns.Select(c => Convert.ToString(r.Cells[c].Value))))
                .Distinct()
                .Count();
            int units = rows.Sum(r => Convert.ToInt32(r.Cells["Cantidad"].Value));
            decimal subtotal = rows.Sum(r => Convert.ToDecimal(r.Cells["SubTotal"].Value));

            label.Text = $"Documentos: {documents}     Unidades: {units}     Total SubTotal: {subtotal:0.00}";
        }
    }
}
