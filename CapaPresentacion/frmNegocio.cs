using CapaEntidad;
using CapaNegocio;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace CapaPresentacion
{
    public partial class frmNegocio : Form
    {
        private FormLayout layout;

        public frmNegocio()
        {
            InitializeComponent();
            SetUpLayout();
        }

        private void SetUpLayout()
        {
            Rectangle design = new Rectangle(label1.Left, 0, label1.Width, Math.Max(label1.Bottom, groupBox1.Bottom + 133));
            layout = new FormLayout(this, design, design.Size, 0);
            layout.Set(Fit.CenterX | Fit.CenterY, label9, groupBox1);
            layout.Set(Fit.CenterX | Fit.Tall, label1);
        }

        public Image ByteToImage(byte[] imageBytes) {
            MemoryStream ms = new MemoryStream();
            ms.Write(imageBytes,0,imageBytes.Length);
            Image image = new Bitmap(ms);

            return image;
        }


        private void frmNegocio_Load(object sender, EventArgs e)
        {
            txtnombre.MaxLength = InputRules.BusinessName;
            txtruc.MaxLength = InputRules.BusinessName;
            txtdireccion.MaxLength = InputRules.Address;

            bool obtenido = true;
            byte[] byteimage = new CN_Negocio().ObtenerLogo(out obtenido);

            if (obtenido)
                picLogo.Image = ByteToImage(byteimage);

            Negocio datos = new CN_Negocio().ObtenerDatos();

            txtnombre.Text = datos.Nombre;
            txtruc.Text = datos.RUC;
            txtdireccion.Text = datos.Direccion;

            AddPaymentQrSection();
        }

        private void AddPaymentQrSection()
        {
            GroupBox group = new GroupBox() { Text = "QR de cobro", BackColor = Color.White };
            PictureBox preview = new PictureBox() { Location = new Point(18, 20), Size = new Size(100, 95), SizeMode = PictureBoxSizeMode.Zoom, BorderStyle = BorderStyle.FixedSingle };
            Button upload = new Button() { Text = "Subir mi QR", Location = new Point(242, 50), Size = new Size(180, 30) };

            try
            {
                byte[] saved = new CN_Negocio().GetPaymentQr();
                if (saved != null)
                    preview.Image = ByteToImage(saved);
            }
            catch (Exception ex)
            {
                MessageBox.Show("No se pudo cargar el QR: " + ex.Message, "Mensaje", MessageBoxButtons.OK, MessageBoxIcon.Exclamation);
            }

            upload.Click += (s, args) =>
            {
                using (OpenFileDialog dialog = new OpenFileDialog() { Filter = "Imágenes|*.jpg;*.jpeg;*.png" })
                {
                    if (dialog.ShowDialog() != DialogResult.OK) return;

                    try
                    {
                        byte[] bytes = File.ReadAllBytes(dialog.FileName);
                        Image image = ByteToImage(bytes); // fails before saving if the file is not an image
                        new CN_Negocio().SavePaymentQr(bytes);
                        preview.Image = image;
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show("No se pudo guardar el QR: " + ex.Message, "Mensaje", MessageBoxButtons.OK, MessageBoxIcon.Exclamation);
                    }
                }
            };

            group.Controls.Add(preview);
            group.Controls.Add(upload);
            Controls.Add(group);
            group.BringToFront();

            Rectangle data = layout.DesignOf(groupBox1);
            layout.Add(group, new Rectangle(data.Left, data.Bottom + 8, data.Width, 125), Fit.CenterX | Fit.CenterY);
        }

        private void btnsubir_Click(object sender, EventArgs e)
        {
            string mensaje = string.Empty;

            OpenFileDialog oOpenFileDialog = new OpenFileDialog();
            oOpenFileDialog.FileName = "Files|*.jpg;*.jpeg;*.png";

            if (oOpenFileDialog.ShowDialog() == DialogResult.OK) {

                try
                {
                    byte[] byteimage = File.ReadAllBytes(oOpenFileDialog.FileName);
                    Image image = ByteToImage(byteimage); // fails before saving if the file is not an image
                    bool respuesta = new CN_Negocio().ActualizarLogo(byteimage,out mensaje);

                    if(respuesta)
                        picLogo.Image= image;
                    else
                        MessageBox.Show(mensaje, "Mensaje", MessageBoxButtons.OK, MessageBoxIcon.Exclamation);
                }
                catch (Exception ex)
                {
                    MessageBox.Show("No se pudo guardar el logo: " + ex.Message, "Mensaje", MessageBoxButtons.OK, MessageBoxIcon.Exclamation);
                }

            }

        }

        private void btnguardarcambios_Click(object sender, EventArgs e)
        {
            string mensaje = string.Empty;

            Negocio obj = new Negocio()
            {
                Nombre = txtnombre.Text,
                RUC = txtruc.Text,
                Direccion = txtdireccion.Text
            };

            bool respuesta = new CN_Negocio().GuardarDatos(obj, out mensaje);

            if (respuesta)
            {
                txtnombre.Text = obj.Nombre;
                txtruc.Text = obj.RUC;
                txtdireccion.Text = obj.Direccion;
                MessageBox.Show("Los cambios fueron guardados", "Mensaje", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            else
                MessageBox.Show("No se pudo guardar los cambios\n" + mensaje,"Mensaje", MessageBoxButtons.OK, MessageBoxIcon.Exclamation);

        }
    }
}
