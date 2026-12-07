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
    public partial class frmReporteCompras : Form
    {
        private Label totalsLabel;

        private FormLayout layout;

        public frmReporteCompras()
        {
            InitializeComponent();
            SetUpLayout();
        }

        private void SetUpLayout()
        {
            dgvdata.Height -= 24; // room for the totals under the grid
            Rectangle design = new Rectangle(0, 0, label1.Right + 13, label1.Bottom + 6);
            layout = new FormLayout(this, design, new Size(1120, 528), 0);
            layout.Set(Fit.Wide, label10);
            layout.Set(Fit.Wide | Fit.Tall, label1, dgvdata);
            layout.Set(Fit.Right, label11, cbobusqueda, txtbusqueda, btnbuscar, btnlimpiarbuscador);
        }

        private void frmReporteCompras_Load(object sender, EventArgs e)
        {
            List<Proveedor> lista = new CN_Proveedor().Listar();

            cboproveedor.Items.Add(new OpcionCombo() { Valor = 0, Texto = "TODOS" });
            foreach (Proveedor item in lista)
            {
                cboproveedor.Items.Add(new OpcionCombo() { Valor = item.IdProveedor, Texto = item.RazonSocial });
            }
            cboproveedor.DisplayMember = "Texto";
            cboproveedor.ValueMember = "Valor";
            cboproveedor.SelectedIndex = 0;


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
            // The supplier is part of the key because different suppliers can share a document number
            ReportTotals.Show(totalsLabel, dgvdata, "TipoDocumento", "NumeroDocumento", "DocumentoProveedor");
        }

        private void btnbuscarresultado_Click(object sender, EventArgs e)
        {
            int idproveedor = Convert.ToInt32(((OpcionCombo)cboproveedor.SelectedItem).Valor.ToString());

            List<ReporteCompra> lista = new List<ReporteCompra>();

            dgvdata.Rows.Clear();

            try
            {
                lista = new CN_Reporte().Compra(
                    txtfechainicio.Value.ToString(),
                    txtfechafin.Value.ToString(),
                    idproveedor
                    );
            }
            catch (Exception ex)
            {
                MessageBox.Show($"No se pudo consultar el reporte: {ex.Message}", "Mensaje", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }

            foreach (ReporteCompra rc in lista) {
                dgvdata.Rows.Add(new object[] {
                    rc.FechaRegistro,
                    rc.TipoDocumento,
                    rc.NumeroDocumento,
                    rc.MontoTotal,
                    rc.UsuarioRegistro,
                    rc.DocumentoProveedor,
                    rc.RazonSocial,
                    rc.CodigoProducto,
                    rc.NombreProducto,
                    rc.Categoria,
                    rc.PrecioCompra,
                    rc.PrecioVenta,
                    rc.Cantidad,
                    rc.SubTotal
                });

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
                savefile.FileName = string.Format("ReporteCompras_{0}.xlsx", DateTime.Now.ToString("yyyyMMddHHmmss"));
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

        private void txtbusqueda_KeyPress(object sender, KeyPressEventArgs e)
        {
            // Letters, digits, control keys, spaces and the punctuation used in names and dates
            if (!char.IsLetterOrDigit(e.KeyChar) && !char.IsControl(e.KeyChar) && " /-.,'&()".IndexOf(e.KeyChar) < 0)
            {
                e.Handled = true; // Bloquea el carácter no permitido
            }
        }
    }
}
