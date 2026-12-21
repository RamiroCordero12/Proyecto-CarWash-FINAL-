using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using CarWash.BE;
using BLL;

namespace GUI
{
    public partial class FormClientes : FormBase
    {

        private ClienteBLL bll = new ClienteBLL();
        // Cliente elegido con un clic en la grilla. CurrentRow no sirve para esto:
        // al recargar la grilla WinForms deja la primera fila como "actual" aunque no haya selección.
        private Cliente clienteSeleccionado = null;

        public FormClientes()
        {
            InitializeComponent();
            CargarClientes();
            dgvClientes.ClearSelection(); // para que no quede nada seleccionado al iniciar
        }

        public void CargarClientes()
        {
            dgvClientes.DataSource = null;
            dgvClientes.DataSource = bll.Listar();
            clienteSeleccionado = null;
        }

        private void dgvClientes_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (dgvClientes.CurrentRow == null) return;

            Cliente cliente = (Cliente)dgvClientes.CurrentRow.DataBoundItem;
            clienteSeleccionado = cliente;

            txtDni.Text = cliente.DNI;
            txtNombre.Text = cliente.Nombre;
            txtApellido.Text = cliente.Apellido;
            txtTelefono.Text = cliente.Telefono;
        }

        private bool ValidarCampos()
        {
            bool valido = txtDni.ValidarEntrada() & txtNombre.ValidarEntrada() & txtApellido.ValidarEntrada() & txtTelefono.ValidarEntrada();
            if (!valido)
                MessageBox.Show("Revisá los campos marcados en rosado.", "Validación", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return valido;
        }

        private void btnAgregar_Click(object sender, EventArgs e)
        {
            if (!ValidarCampos()) return;
            Cliente nuevo = new Cliente()
            {
                DNI = txtDni.Text.Trim(),
                Nombre = txtNombre.Text.Trim(),
                Apellido = txtApellido.Text.Trim(),
                Telefono = txtTelefono.Text.Trim()
            };

            try
            {
                bll.Agregar(nuevo);
                CargarClientes();
                LimpiarCampos();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void btnEliminar_Click(object sender, EventArgs e)
        {
            if (clienteSeleccionado == null)
            {
                MessageBox.Show("Debes seleccionar un cliente", "Aviso", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            Cliente cliente = clienteSeleccionado;

            var confirmar = MessageBox.Show(
                $"¿Seguro que querés eliminar al cliente {cliente.Nombre} {cliente.Apellido} (DNI {cliente.DNI})?",
                "Confirmar eliminación",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);
            if (confirmar != DialogResult.Yes)
                return;

            try
            {
                bll.Eliminar(cliente.DNI);
                CargarClientes();
                LimpiarCampos();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void btnModificar_Click(object sender, EventArgs e)
        {
            if (!ValidarCampos()) return;
            if (clienteSeleccionado == null)
            {
                MessageBox.Show("Debes seleccionar un cliente para modificar", "Aviso", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            try
            {
                Cliente cliente = clienteSeleccionado;
                cliente.Nombre = txtNombre.Text.Trim();
                cliente.Apellido = txtApellido.Text.Trim();
                cliente.Telefono = txtTelefono.Text.Trim();

                bll.Modificar(cliente);
                CargarClientes();
                LimpiarCampos();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void LimpiarCampos()
        {
            txtDni.Clear();
            txtNombre.Clear();
            txtApellido.Clear();
            txtTelefono.Clear();
            clienteSeleccionado = null;
            dgvClientes.ClearSelection();
        }

        private void btnLimpiar_Click(object sender, EventArgs e)
        {
            LimpiarCampos();
        }

        private void btnExportarXml_Click(object sender, EventArgs e)
        {
            using (SaveFileDialog dlg = new SaveFileDialog())
            {
                dlg.Filter = "Archivo XML (*.xml)|*.xml";
                dlg.FileName = "clientes.xml";
                if (dlg.ShowDialog() != DialogResult.OK) return;

                try
                {
                    int cant = new ClienteXmlBLL().Exportar(dlg.FileName);
                    MessageBox.Show($"Se exportaron {cant} clientes a:\n{dlg.FileName}", "Exportación XML",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show(ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
        }

        private void btnImportarXml_Click(object sender, EventArgs e)
        {
            using (OpenFileDialog dlg = new OpenFileDialog())
            {
                dlg.Filter = "Archivo XML (*.xml)|*.xml";
                if (dlg.ShowDialog() != DialogResult.OK) return;

                try
                {
                    var res = new ClienteXmlBLL().Importar(dlg.FileName);
                    CargarClientes();

                    string msg = $"Importados: {res.Importados}\nOmitidos: {res.Omitidos}";
                    if (res.Errores.Count > 0)
                        msg += "\n\nDetalle:\n" + string.Join("\n", res.Errores.Take(10))
                             + (res.Errores.Count > 10 ? $"\n... y {res.Errores.Count - 10} más" : "");
                    MessageBox.Show(msg, "Importación XML", MessageBoxButtons.OK,
                        res.Omitidos > 0 ? MessageBoxIcon.Warning : MessageBoxIcon.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show(ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
        }

        private void FormClientes_Load_1(object sender, EventArgs e)
        {
            CargarClientes();
        }

        /// <summary>
        /// Builds the header cell style for the DataGridView.
        /// </summary>
        private static DataGridViewCellStyle BuildHeaderStyle()
        {
            DataGridViewCellStyle style = new DataGridViewCellStyle();
            style.BackColor = Color.FromArgb(0, 131, 143);
            style.ForeColor = Color.White;
            style.Font = new Font("Segoe UI Semibold", 10F, FontStyle.Bold);
            style.Alignment = DataGridViewContentAlignment.MiddleLeft;
            style.Padding = new Padding(5, 0, 0, 0);
            return style;
        }

        /// <summary>
        /// Builds the default cell style for the DataGridView.
        /// </summary>
        private static DataGridViewCellStyle BuildCellStyle()
        {
            DataGridViewCellStyle style = new DataGridViewCellStyle();
            style.BackColor = Color.White;
            style.ForeColor = Color.FromArgb(55, 71, 79);
            style.Font = new Font("Segoe UI", 9.5F);
            style.SelectionBackColor = Color.FromArgb(178, 235, 242);
            style.SelectionForeColor = Color.FromArgb(38, 50, 56);
            style.Padding = new Padding(5, 0, 0, 0);
            return style;
        }

        /// <summary>
        /// Draws a subtle rounded border and shadow around the form panel.
        /// </summary>
        private void panelFormulario_Paint(object sender, PaintEventArgs e)
        {
            Panel panel = (Panel)sender;
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;

            using (Pen pen = new Pen(Color.FromArgb(210, 215, 220), 1))
            {
                Rectangle rect = new Rectangle(0, 0, panel.Width - 1, panel.Height - 1);
                int radius = 8;
                using (GraphicsPath path = RoundedRect(rect, radius))
                {
                    e.Graphics.DrawPath(pen, path);
                }
            }
        }

        /// <summary>
        /// Helper to build a rounded rectangle path.
        /// </summary>
        private GraphicsPath RoundedRect(Rectangle bounds, int radius)
        {
            int diameter = radius * 2;
            GraphicsPath path = new GraphicsPath();
            path.AddArc(bounds.X, bounds.Y, diameter, diameter, 180, 90);
            path.AddArc(bounds.Right - diameter, bounds.Y, diameter, diameter, 270, 90);
            path.AddArc(bounds.Right - diameter, bounds.Bottom - diameter, diameter, diameter, 0, 90);
            path.AddArc(bounds.X, bounds.Bottom - diameter, diameter, diameter, 90, 90);
            path.CloseFigure();
            return path;
        }
    }
}
