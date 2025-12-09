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
    public partial class Form1 : Form

        private class ClienteInfo
    {
        public int ID_Cliente { get; set; }
        public string Nombre { get; set; }
}

   
        public Form1()
        {
            InitializeComponent();
        }

        private void btnIngresar_Click(object sender, EventArgs e)
        {
            btnIngresar.Enabled = false;

            try
            {
                string email = txtUsuario.Text?.Trim() ?? string.Empty;
                string passwordIngresado = txtContraseña.Text ?? string.Empty;

                if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(passwordIngresado))
                {
                    MessageBox.Show("Introduce email y contraseña.", "Datos faltantes",
                                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                // Generar hash local (hex minúscula)
                string hashAComparar = GenerarSHA256(passwordIngresado);

                // Verifica credenciales en la base de datos
                ClienteInfo cliente = VerificarCredenciales(email, hashAComparar);

                if (cliente != null)
                {
                    // Autenticación exitosa -> abrir Tienda (ajusta el constructor de Tienda si difiere)
                    Tienda tiendaForm = new Tienda(cliente.ID_Cliente, cliente.Nombre);

                    this.Hide();
                    tiendaForm.FormClosed += (s, evt) => this.Close();
                    tiendaForm.Show();
                }
                else
                {
                    MessageBox.Show("Email o contraseña incorrectos.", "Acceso denegado",
                                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error al autenticar cliente: " + ex.Message, "Error",
                                MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                // Asegurarse de reactivar el botón al final
                if (!this.IsDisposed && this.Visible)
                    btnIngresar.Enabled = true;
            }
        }

        // Helper: genera SHA256 hex en minúsculas (compatible con LOWER(CONVERT(... HASHBYTES ...)))
        private static string GenerarSHA256(string texto)
        {
            if (texto == null) texto = string.Empty;
            using (var sha = SHA256.Create())
            {
                byte[] bytes = Encoding.UTF8.GetBytes(texto);
                byte[] hash = sha.ComputeHash(bytes);
                var sb = new StringBuilder(hash.Length * 2);
                foreach (byte b in hash)
                    sb.Append(b.ToString("x2")); // 'x2' -> hex lowercase
                return sb.ToString();
            }
        }

        // Verifica credenciales en BD: busca cliente por email y contraseñaHash
        private ClienteInfo VerificarCredenciales(string email, string hashHex)
        {
            string connStr = "Data Source=LIZETH;Initial Catalog=CLOTHINGeRP;Integrated Security=True;TrustServerCertificate=True";

            string sql = @"SELECT ID_Cliente, Nombre
                   FROM Cliente
                   WHERE Email = @email AND PasswordHash = @hash";

            try
            {
                using (var cn = new SqlConnection(connStr))
                using (var cmd = new SqlCommand(sql, cn))
                {
                    cmd.Parameters.Add(new SqlParameter("@email", SqlDbType.NVarChar, 200) { Value = email });
                    cmd.Parameters.Add(new SqlParameter("@hash", SqlDbType.NVarChar, 64) { Value = hashHex });

                    cn.Open();

                    using (var reader = cmd.ExecuteReader(CommandBehavior.SingleRow))
                    {
                        if (reader.Read())
                        {
                            return new ClienteInfo
                            {
                                ID_Cliente = reader.GetInt32(reader.GetOrdinal("ID_Cliente")),
                                Nombre = reader.GetString(reader.GetOrdinal("Nombre"))
                            };
                        }
                        return null;
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error al verificar credenciales:\n" + ex.Message,
                    "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return null;
            }
        }

    }
}
    }
}
