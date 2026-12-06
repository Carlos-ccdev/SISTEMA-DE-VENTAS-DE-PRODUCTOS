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

        public frmReporteVentas()
        {
            InitializeComponent();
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
            UpdateTotals();
        }

        private void UpdateTotals()
        {
            ReportTotals.Show(totalsLabel, dgvdata, "TipoDocumento", "NumeroDocumento");
        }

        private void btnbuscarreporte_Click(object sender, EventArgs e)
        {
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
                dgvdata.Rows.Add(new object[] {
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
                    rv.SubTotal
                });
            }

            UpdateTotals();
        }

        private void btnbuscar_Click(object sender, EventArgs e)
        {
            string columnaFiltro = ((OpcionCombo)cbobusqueda.SelectedItem).Valor.ToString();

            if (dgvdata.Rows.Count > 0)
            {
                foreach (DataGridViewRow row in dgvdata.Rows)
                {

                    if (row.Cells[columnaFiltro].Value.ToString().Trim().ToUpper().Contains(txtbusqueda.Text.Trim().ToUpper()))
                        row.Visible = true;
                    else
                        row.Visible = false;
                }
            }

            UpdateTotals();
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

                DataTable dt = new DataTable();

                foreach (DataGridViewColumn columna in dgvdata.Columns)
                {
                    dt.Columns.Add(columna.HeaderText, typeof(string));
                }

                foreach (DataGridViewRow row in dgvdata.Rows)
                {
                    if (row.Visible)
                        dt.Rows.Add(new object[] {
                            row.Cells[0].Value.ToString(),
                            row.Cells[1].Value.ToString(),
                            row.Cells[2].Value.ToString(),
                            row.Cells[3].Value.ToString(),
                            row.Cells[4].Value.ToString(),
                            row.Cells[5].Value.ToString(),
                            row.Cells[6].Value.ToString(),
                            row.Cells[7].Value.ToString(),
                            row.Cells[8].Value.ToString(),
                            row.Cells[9].Value.ToString(),
                            row.Cells[10].Value.ToString(),
                            row.Cells[11].Value.ToString(),
                            row.Cells[12].Value.ToString()
                        });
                }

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

        private void txtbusqueda_KeyPress(object sender, KeyPressEventArgs e)
        {
            // Letters, digits, control keys, spaces and the punctuation used in names and dates
            if (!char.IsLetterOrDigit(e.KeyChar) && !char.IsControl(e.KeyChar) && " /-.,'&()".IndexOf(e.KeyChar) < 0)
            {
                e.Handled = true; // Bloquea el carácter no permitido
            }
        }
    }

    // Totals of the visible detail rows, shared by the sales and purchase reports.
    // MontoTotal is never summed because it repeats on every product line of a document.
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
            List<DataGridViewRow> rows = grid.Rows.Cast<DataGridViewRow>().Where(r => r.Visible).ToList();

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
