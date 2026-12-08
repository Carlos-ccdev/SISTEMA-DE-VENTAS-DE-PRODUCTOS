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

        private readonly GridSearch gridSearch;

        public frmReporteCompras()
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
                label4, txtfechainicio, label3, txtfechafin, label5, cboproveedor, btnbuscarresultado);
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
            // The column list fires its first change before the label exists
            if (totalsLabel == null)
                return;

            // The supplier is part of the key because different suppliers can share a document number
            ReportTotals.Show(totalsLabel, dgvdata, "TipoDocumento", "NumeroDocumento", "DocumentoProveedor");
        }

        private void btnbuscarresultado_Click(object sender, EventArgs e)
        {
            if (txtfechainicio.Value.Date > txtfechafin.Value.Date)
            {
                MessageBox.Show("La fecha de inicio no puede ser posterior a la fecha fin.", "Mensaje", MessageBoxButtons.OK, MessageBoxIcon.Exclamation);
                return;
            }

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
                int row = dgvdata.Rows.Add(new object[] {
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
                    rc.SubTotal,
                    rc.Estado
                });
                if (rc.Estado != "")
                    dgvdata.Rows[row].DefaultCellStyle.ForeColor = Color.Firebrick;

            }

            gridSearch.Apply();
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
    }
}
