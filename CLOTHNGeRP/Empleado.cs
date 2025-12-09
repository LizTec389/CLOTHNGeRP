using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace CLOTHNGeRP
{
    public partial class Empleado : Form
    {
        /// Propiedad pública para que el form llamador lea el id una vez autenticado
        public int AuthenticatedEmpleadoId { get; private set; } = -1;
        public Empleado()
        {
            InitializeComponent();
        }

        private void btnIngresar_Click(object sender, EventArgs e)
        {
                btnIngresar.Enabled = false;

                string email = txtEmail.Text.Trim();
                string password = txtContraseña.Text ?? string.Empty;

                if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(password))
                {
                    MessageBox.Show("Introduce email y contraseña.", "Datos faltantes",
                                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    btnIngresar.Enabled = true;
                    return;
                }

                try
                {
                    // Cadena de conexión: ajusta a tu entorno
                    string connStr = "Data Source=LIZETH;Initial Catalog=CLOTHINGeRP;Integrated Security=True;TrustServerCertificate=True";

                    // Instancia el gestor de autenticación
                    AuthManager auth = new AuthManager(connStr);

                    int empleadoId;
                    bool autenticado = auth.AuthenticateUser(email, password, out empleadoId);

                    if (autenticado)
                    {
                        AuthenticatedEmpleadoId = empleadoId;

                        // Abrir el form SystemERP pasando el empleadoId
                        var mainForm = new SystemERP(empleadoId);
                        this.Hide(); // Oculta login
                        mainForm.FormClosed += (s, evt) => this.Close(); // Cierra login al cerrar ERP
                        mainForm.Show();
                    }
                    else
                    {
                        MessageBox.Show("Email o contraseña incorrecta.", "Acceso denegado",
                                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Error al autenticar empleado:\n{ex.Message}", "Error",
                                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
                finally
                {
                    if (!this.IsDisposed && this.Visible)
                        btnIngresar.Enabled = true;
                }
            }
        

        private void Empleado_Load(object sender, EventArgs e)
        {

        }
    }
    }

