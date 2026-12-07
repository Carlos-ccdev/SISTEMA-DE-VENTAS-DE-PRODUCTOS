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
        public frmDetallePago()
        {
            InitializeComponent();
            SetUpLayout();
            this.Load += frmDetallePago_Load;

            search = new DocumentSearch(txtbusqueda, text => new CN_DocumentSearch().Sales(text),
                LoadPayment, () => dgvdata.Rows.Clear()) { IsActive = SearchesByNumber };
        }

        private readonly DocumentSearch search;

        private bool SearchesByNumber()
        {
            return (cbobusqueda.SelectedItem as OpcionCombo)?.Valor.ToString() == "NumeroDocumento";
        }

        private void SetUpLayout()
        {
            Rectangle design = new Rectangle(0, 0, label1.Right + 13, label1.Bottom + 6);
            FormLayout layout = new FormLayout(this, design, new Size(1120, 528), 0);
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
        }

        private void btnbuscarreporte_Click(object sender, EventArgs e)
        {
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
        }

        private void AddRow(ReportePago rp)
        {
            dgvdata.Rows.Add(new object[] {
                rp.IdPago,
                rp.FechaRegistro,
                rp.MetodoPago,
                rp.NumeroTransaccion,
                rp.TipoDocumento,
                rp.NumeroDocumento,
                rp.DocumentoCliente,
                rp.NombreCliente,
                rp.MontoTotal,
                rp.UsuarioRegistro
            });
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

            string columnaFiltro = ((OpcionCombo)cbobusqueda.SelectedItem).Valor.ToString();

            foreach (DataGridViewRow row in dgvdata.Rows)
            {
                string value = row.Cells[columnaFiltro].Value?.ToString() ?? "";
                row.Visible = value.Trim().ToUpper().Contains(txtbusqueda.Text.Trim().ToUpper());
            }

            if (!dgvdata.Rows.Cast<DataGridViewRow>().Any(r => r.Visible))
                MessageBox.Show("No se encontraron resultados en la lista", "Mensaje", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void btnlimpiarbuscador_Click(object sender, EventArgs e)
        {
            txtbusqueda.Text = "";
            foreach (DataGridViewRow row in dgvdata.Rows)
                row.Visible = true;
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
