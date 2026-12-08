using CapaEntidad;
using CapaNegocio;
using CapaPresentacion.Utilidades;
using ClosedXML.Excel;
using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace CapaPresentacion
{
    public partial class frmDetallePago : Form
    {
        private readonly GridSearch gridSearch;

        public frmDetallePago()
        {
            InitializeComponent();
            gridSearch = new GridSearch(txtbusqueda, cbobusqueda, dgvdata, UpdateTotals);
            dgvdata.Columns.Add("Estado", "Estado");
            SetUpLayout();
            this.Load += frmDetallePago_Load;

            search = new DocumentSearch(txtbusqueda, text => new CN_DocumentSearch().Sales(text),
                LoadPayment, ClearRows) { IsActive = SearchesByNumber };
            gridSearch.HandlesEnter = () => !SearchesByNumber();
        }

        private readonly DocumentSearch search;

        private FormLayout layout;
        private Label totalsLabel;

        private void ClearRows()
        {
            dgvdata.Rows.Clear();
            UpdateTotals();
        }

        // Totals of the visible rows only, so they follow the filters. Voided sales are not counted.
        private void UpdateTotals()
        {
            // The column list fires its first change before the label exists
            if (totalsLabel == null)
                return;

            var rows = dgvdata.Rows.Cast<DataGridViewRow>()
                .Where(r => r.Visible && Convert.ToString(r.Cells["Estado"].Value) != "ANULADA").ToList();
            Func<string, decimal> totalOf = method => rows
                .Where(r => method == null || Convert.ToString(r.Cells["MetodoPago"].Value) == method)
                .Sum(r => Convert.ToDecimal(r.Cells["MontoTotal"].Value));

            totalsLabel.Text = $"Efectivo: {totalOf("Efectivo"):0.00}     QR: {totalOf("QR"):0.00}     " +
                $"TOTAL: {totalOf(null):0.00}     Pagos: {rows.Count}";
        }

        private bool SearchesByNumber()
        {
            return (cbobusqueda.SelectedItem as OpcionCombo)?.Valor.ToString() == "NumeroDocumento";
        }

        private void SetUpLayout()
        {
            Rectangle design = new Rectangle(0, 0, label1.Right + 13, label1.Bottom + 6);
            dgvdata.Height -= 24; // room for the totals under the grid
            FormLayout.Row(label4.Left, FormLayout.CenterOf(txtfechainicio),
                label4, txtfechainicio, label3, txtfechafin, lblmetodopago, cbometodopago, btnbuscarreporte);
            int tools = FormLayout.CenterOf(btnexportar);
            FormLayout.Row(btnexportar.Left, tools, btnexportar, btncomprobante);
            cbobusqueda.Width = Math.Max(cbobusqueda.Width, 150);
            FormLayout.RowEndingAt(btnlimpiarbuscador.Right, tools,
                label11, cbobusqueda, txtbusqueda, btnbuscar, btnlimpiarbuscador);
            layout = new FormLayout(this, design, new Size(1120, 528), 0);
            layout.Set(Fit.Wide, label10);
            layout.Set(Fit.Wide | Fit.Tall, label1, dgvdata);
            layout.Set(Fit.Right, label11, cbobusqueda, txtbusqueda, btnbuscar, btnlimpiarbuscador);
        }

        private void frmDetallePago_Load(object sender, EventArgs e)
        {
            foreach (DataGridViewColumn columna in dgvdata.Columns)
            {
                cbobusqueda.Items.Add(new OpcionCombo() { Valor = columna.Name, Texto = columna.HeaderText });
            }
            cbobusqueda.DisplayMember = "Texto";
            cbobusqueda.ValueMember = "Valor";
            // The payment number is internal: people search by the number printed on the receipt
            cbobusqueda.SelectedIndex = dgvdata.Columns["NumeroDocumento"].Index;
            cbometodopago.SelectedIndex = 0;

            totalsLabel = ReportTotals.AddLabel(this, btnexportar);
            Rectangle grid = layout.DesignOf(dgvdata);
            layout.Add(totalsLabel, new Rectangle(grid.Left, grid.Bottom + 4, 0, 0), Fit.Bottom);
            UpdateTotals();
        }

        private void btnbuscarreporte_Click(object sender, EventArgs e)
        {
            if (txtfechainicio.Value.Date > txtfechafin.Value.Date)
            {
                MessageBox.Show("La fecha de inicio no puede ser posterior a la fecha fin.", "Mensaje", MessageBoxButtons.OK, MessageBoxIcon.Exclamation);
                return;
            }

            // The first option means no filter
            string paymentMethod = cbometodopago.SelectedIndex > 0 ? cbometodopago.Text : "";
            List<ReportePago> lista = new List<ReportePago>();

            dgvdata.Rows.Clear();

            try
            {
                lista = new CN_Reporte().Pago(txtfechainicio.Value, txtfechafin.Value, paymentMethod);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"No se pudo consultar el reporte: {ex.Message}", "Mensaje", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }

            foreach (ReportePago rp in lista)
                AddRow(rp);

            gridSearch.Apply();
            UpdateTotals();
        }

        private void AddRow(ReportePago rp)
        {
            int row = dgvdata.Rows.Add(new object[] {
                rp.IdPago,
                rp.FechaRegistro,
                rp.MetodoPago,
                rp.NumeroTransaccion,
                rp.TipoDocumento,
                rp.NumeroDocumento,
                rp.DocumentoCliente,
                rp.NombreCliente,
                rp.MontoTotal,
                rp.UsuarioRegistro,
                rp.Estado
            });
            if (rp.Estado != "")
                dgvdata.Rows[row].DefaultCellStyle.ForeColor = Color.Firebrick;
        }

        // Shows the chosen sale whatever the date range of the report is
        private void LoadPayment(DocumentSuggestion suggestion)
        {
            ReportePago payment;
            try
            {
                payment = new CN_Reporte().PaymentBySale(suggestion.Id);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"No se pudo consultar el pago: {ex.Message}", "Mensaje", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            dgvdata.Rows.Clear();
            if (payment != null)
                AddRow(payment);

            UpdateTotals();
        }

        private void btncomprobante_Click(object sender, EventArgs e)
        {
            DataGridViewRow row = dgvdata.CurrentRow;
            if (row == null || !row.Visible)
            {
                MessageBox.Show("Seleccione un pago de la lista", "Mensaje", MessageBoxButtons.OK, MessageBoxIcon.Exclamation);
                return;
            }

            using (frmDetalleVenta detail = new frmDetalleVenta())
            {
                detail.ExportPdf(row.Cells["NumeroDocumento"].Value.ToString());
            }
        }

        private void btnbuscar_Click(object sender, EventArgs e)
        {
            if (SearchesByNumber())
            {
                search.Submit();
                return;
            }

            gridSearch.Apply(true);

            if (!dgvdata.Rows.Cast<DataGridViewRow>().Any(r => r.Visible))
                MessageBox.Show("No se encontraron resultados en la lista", "Mensaje", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void btnlimpiarbuscador_Click(object sender, EventArgs e)
        {
            txtbusqueda.Text = "";
            foreach (DataGridViewRow row in dgvdata.Rows)
                row.Visible = true;

            UpdateTotals();
        }

        private void btnexportar_Click(object sender, EventArgs e)
        {
            if (dgvdata.Rows.Count < 1)
            {
                MessageBox.Show("No hay registros para exportar", "Mensaje", MessageBoxButtons.OK, MessageBoxIcon.Exclamation);
                return;
            }

            DataTable dt = ReportExport.ToDataTable(dgvdata);

            using (SaveFileDialog savefile = new SaveFileDialog())
            {
                savefile.FileName = string.Format("ReportePagos_{0}.xlsx", DateTime.Now.ToString("yyyyMMddHHmmss"));
                savefile.Filter = "Excel Files | *.xlsx";

                if (savefile.ShowDialog() != DialogResult.OK)
                    return;

                try
                {
                    using (XLWorkbook wb = new XLWorkbook())
                    {
                        var hoja = wb.Worksheets.Add(dt, "Informe");
                        hoja.ColumnsUsed().AdjustToContents();
                        wb.SaveAs(savefile.FileName);
                    }
                    MessageBox.Show("Reporte Generado", "Mensaje", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Error al generar reporte: {ex.Message}", "Mensaje", MessageBoxButtons.OK, MessageBoxIcon.Exclamation);
                }
            }
        }
    }
}
