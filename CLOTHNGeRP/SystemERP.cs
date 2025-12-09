using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.IO;

namespace CLOTHNGeRP
{
    public partial class SystemERP : Form
    {
        private string connectionString = "Data Source=LIZETH;Initial Catalog=CLOTHINGeRP;Integrated Security=True;TrustServerCertificate=True";

        public int EmpleadoId { get; private set; } = -1;
        public SystemERP()
        {
            InitializeComponent();
        }
        public SystemERP(int empleadoId) : this()
        {
            EmpleadoId = empleadoId;
        }


        private void SystemERP_Load(object sender, EventArgs e)
        {

            CargarAlmacenesEnCombo();
            CargarZonasEnGrid(null);
            CargarMotivos();
            CargarComboVentas();

            cmbVentas.SelectedIndex = 0;
            CargarVistaEnDGV();
        }

        private void CargarComboVentas()
        {
            cmbVentas.Items.Clear();
            cmbVentas.Items.Add("Ventas más recientes");
            cmbVentas.Items.Add("Ventas más antiguas");
        }

        private void CargarVistaEnDGV()
        {
            if (cmbVentas.SelectedItem == null)
                return;

            string consulta = "";

            if (cmbVentas.SelectedItem.ToString() == "Ventas más recientes")
                consulta = "SELECT * FROM Vista_VentasRecientes ORDER BY Fecha DESC";
            else
                consulta = "SELECT * FROM Vista_VentasAntiguas ORDER BY Fecha ASC";

            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                SqlDataAdapter da = new SqlDataAdapter(consulta, conn);
                DataTable dt = new DataTable();
                da.Fill(dt);
                dgvVistas.DataSource = dt;
            }
        }




        private void ActualizarDGVSegunMotivo(int idMotivo)
        {
            string nombreVista = $"Vista_Devoluciones_Motivo{idMotivo}";
            string conexionString = "Data Source=LIZETH;Initial Catalog=CLOTHINGeRP;Integrated Security=True;TrustServerCertificate=True";
            using (var cn = new SqlConnection(conexionString))
            {
                cn.Open();
                string consulta = $"SELECT * FROM {nombreVista} ORDER BY Fecha DESC";
                using (var da = new SqlDataAdapter(consulta, cn))
                {
                    DataTable dt = new DataTable();
                    da.Fill(dt);
                    dgvVistas.DataSource = dt;
                }
            }
        }
        private void label1_Click(object sender, EventArgs e)
        {

        }

        private void panel1_Paint(object sender, PaintEventArgs e)
        {

        }

        private void cmbVentas_SelectedIndexChanged(object sender, EventArgs e)
        {
            CargarVistaEnDGV();
        }

        private void dgvVistas_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {
        }

        private void comboBox1_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (cmbDevolucion.SelectedValue == null) return;

            if (int.TryParse(cmbDevolucion.SelectedValue.ToString(), out int idMotivo))
                CargarVistaSegunMotivo(idMotivo);
        }
        

        private void CargarMotivos()
        {
            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    SqlDataAdapter da = new SqlDataAdapter(
                        "SELECT ID_Motivo, Descripcion FROM MOTIVO", conn);

                    DataTable dt = new DataTable();
                    da.Fill(dt);

                    cmbDevolucion.DisplayMember = "Descripcion";
                    cmbDevolucion.ValueMember = "ID_Motivo";
                    cmbDevolucion.DataSource = dt;

                    cmbDevolucion.SelectedIndex = -1;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error al cargar motivos: " + ex.Message);
            }
        }



        // Método para cargar la vista correspondiente en el dgvVistas según el motivo
        private void CargarVistaSegunMotivo(int idMotivo)
        {
            if (idMotivo <= 0) return;

            string vista = $"Vista_Devoluciones_Motivo{idMotivo}";
            string consulta = $"SELECT * FROM {vista} ORDER BY Fecha DESC";

            using (SqlConnection cn = new SqlConnection(connectionString))
            {
                SqlDataAdapter da = new SqlDataAdapter(consulta, cn);
                DataTable dt = new DataTable();
                da.Fill(dt);
                dgvVistas.DataSource = dt;
            }
        }


        private void btnClear_Click(object sender, EventArgs e)
        {
            dgvVistas.DataSource = null;
            dgvVistas.Rows.Clear();
        }

        private void btnActualizar_Click(object sender, EventArgs e)
        {// Validar que se haya seleccionado un motivo
            if (cmbDevolucion.SelectedValue == null)
            {
                MessageBox.Show("Selecciona un motivo antes de cargar la vista.", "Atención", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;

            }

            if (cmbDevolucion.SelectedValue == null)
            {
                MessageBox.Show("Selecciona un motivo para actualizar las vistas.");
                return;
            }
            // Obtener ID del motivo seleccionado
            int idMotivo = Convert.ToInt32(cmbDevolucion.SelectedValue);

            // Llamar al método que actualiza el DataGridView según el motivo
            ActualizarDGVSegunMotivo(idMotivo);

        }

        private void comboBox1_SelectedIndexChanged_1(object sender, EventArgs e)
        {

            // Si el DataSource del combo es DataTable y ValueMember puede devolver DBNull
            if (cmbAlmacen.SelectedValue == null || cmbAlmacen.SelectedValue == DBNull.Value)
            {
                CargarZonasEnGrid(null); // mostrar todos
            }
            else
            {
                if (int.TryParse(cmbAlmacen.SelectedValue.ToString(), out int idAlmacen))
                    CargarZonasEnGrid(idAlmacen);
                else
                    CargarZonasEnGrid(null);
            }
        
        }

        private void CargarAlmacenesEnCombo()
        {
            try
            {
                string conexionString = "Data Source=LIZETH;Initial Catalog=CLOTHINGeRP;Integrated Security=True;TrustServerCertificate=True";

                using (var cn = new SqlConnection(conexionString))
                using (var da = new SqlDataAdapter("SELECT ID_Almacen, Nombre FROM ALMACEN ORDER BY Nombre", cn))
                {
                    var dt = new DataTable();
                    da.Fill(dt);

                    // Insertar opción 'Todos' al inicio
                    var todas = dt.NewRow();
                    todas["ID_Almacen"] = DBNull.Value;
                    todas["Nombre"] = "-- Todos los almacenes --";
                    dt.Rows.InsertAt(todas, 0);

                    cmbAlmacen.DisplayMember = "Nombre";
                    cmbAlmacen.ValueMember = "ID_Almacen";
                    cmbAlmacen.DataSource = dt;
                    cmbAlmacen.SelectedIndex = 0;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error cargando almacenes: " + ex.Message);
            }
        }

        // 2) Carga el DataGridView con el resumen por zona.
        //    Si idAlmacen == null => muestra todos los almacenes (consulta sin WHERE)
        private void CargarZonasEnGrid(int? idAlmacen)
        {
            try

            {
                string conexionString = "Data Source=LIZETH;Initial Catalog=CLOTHINGeRP;Integrated Security=True;TrustServerCertificate=True";

                using (var cn = new SqlConnection(conexionString))
                {
                    cn.Open();
                    string sql;
                    SqlDataAdapter da;

                    if (idAlmacen.HasValue)
                    {
                        sql = "SELECT ID_Almacen, NombreAlmacen, Zona, CantidadZona FROM dbo.Vista_StockPorZona WHERE ID_Almacen = @idAlmacen ORDER BY CantidadZona DESC";
                        var cmd = new SqlCommand(sql, cn);
                        cmd.Parameters.AddWithValue("@idAlmacen", idAlmacen.Value);
                        da = new SqlDataAdapter(cmd);
                    }
                    else
                    {
                        sql = "SELECT ID_Almacen, NombreAlmacen, Zona, CantidadZona FROM dbo.Vista_StockPorZona ORDER BY NombreAlmacen, CantidadZona DESC";
                        da = new SqlDataAdapter(sql, cn);
                    }

                    DataTable dt = new DataTable();
                    da.Fill(dt);
                    dgvVistas.DataSource = dt;

                    // Opcional: ajustar anchos / formato
                    if (dgvVistas.Columns.Contains("CantidadZona"))
                    {
                        dgvVistas.Columns["CantidadZona"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error cargando zonas: " + ex.Message);
            }
        }



        private string conexionString = "Data Source=LIZETH;Initial Catalog=CLOTHINGeRP;Integrated Security=True;TrustServerCertificate=True";
        private void btnCargarMovimientos_Click(object sender, EventArgs e)
        {
            try
            {
                // Obtener el id del cmb (puede ser DBNull.Value si seleccionó "Todos")
                object val = cmbAlmacen.SelectedValue;
                DataTable dt = new DataTable();

                using (var cn = new SqlConnection(conexionString))
                using (var cmd = new SqlCommand())
                using (var da = new SqlDataAdapter(cmd))
                {
                    cmd.Connection = cn;

                    // Si el ComboBox tiene la fila "-- Todos los almacenes --" (ID = NULL)
                    if (val == null || val == DBNull.Value)
                    {
                        cmd.CommandText = @"
                    SELECT *
                    FROM vw_MovimientosConPrendaAlmacenes
                    ORDER BY FechaHora DESC;";
                    }
                    else
                    {
                        cmd.CommandText = @"
                    SELECT *
                    FROM vw_MovimientosConPrendaAlmacenes
                    WHERE ID_AlmacenOrigen = @idAlmacen
                       OR ID_AlmacenDestino = @idAlmacen
                    ORDER BY FechaHora DESC;";
                        cmd.Parameters.AddWithValue("@idAlmacen", Convert.ToInt32(val));
                    }

                    da.Fill(dt);
                }
                dgvVistas.DataSource = dt;
                dgvVistas.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.AllCells;

                // Cabeceras más amigables (opcional)
                if (dgvVistas.Columns.Contains("NombrePrenda"))
                    dgvVistas.Columns["NombrePrenda"].HeaderText = "Prenda";

                if (dgvVistas.Columns.Contains("FechaHora"))
                    dgvVistas.Columns["FechaHora"].HeaderText = "Fecha";

                if (dgvVistas.Columns.Contains("Tipo"))
                    dgvVistas.Columns["Tipo"].HeaderText = "Tipo";
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error cargando movimientos: " + ex.Message);
            }
        }

        private void btnCargar_Click(object sender, EventArgs e)
        {
            try
            {
                // Obtener el id del cmb (puede ser DBNull.Value si seleccionó "Todos")
                object val = cmbAlmacen.SelectedValue;
                DataTable dt = new DataTable();

                using (var cn = new SqlConnection(conexionString))
                using (var cmd = new SqlCommand())
                using (var da = new SqlDataAdapter(cmd))
                {
                    cmd.Connection = cn;

                    if (val == null || val == DBNull.Value)
                    {
                        cmd.CommandText = @"
                    SELECT *
                    FROM vw_MovimientosConPrendaAlmacenes
                    ORDER BY FechaHora DESC;";
                    }
                    else
                    {
                        cmd.CommandText = @"
                    SELECT *
                    FROM vw_MovimientosConPrendaAlmacenes
                    WHERE ID_AlmacenOrigen = @idAlmacen
                       OR ID_AlmacenDestino = @idAlmacen
                    ORDER BY FechaHora DESC;";
                        cmd.Parameters.AddWithValue("@idAlmacen", Convert.ToInt32(val));
                    }

                    da.Fill(dt);
                }

                // Mostrar en dgvVistas
                dgvVistas.DataSource = dt;
                dgvVistas.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.AllCells;

                if (dgvVistas.Columns.Contains("NombrePrenda"))
                    dgvVistas.Columns["NombrePrenda"].HeaderText = "Prenda";
                if (dgvVistas.Columns.Contains("FechaHora"))
                    dgvVistas.Columns["FechaHora"].HeaderText = "Fecha";
                if (dgvVistas.Columns.Contains("Tipo"))
                    dgvVistas.Columns["Tipo"].HeaderText = "Tipo";

                // --- Exportar automáticamente a CSV (pregunta ubicación al usuario) ---
                if (dt.Rows.Count == 0)
                {
                    MessageBox.Show("No hay datos para exportar.");
                    return;
                }

                using (SaveFileDialog sfd = new SaveFileDialog())
                {
                    sfd.Filter = "CSV files (*.csv)|*.csv";
                    // Nombre sugerido: Movimientos_Almacen_<id o Todos>_fecha.csv
                    string idPart = (val == null || val == DBNull.Value) ? "Todos" : Convert.ToString(val);
                    sfd.FileName = $"Movimientos_Almacen_{idPart}_{DateTime.Now:yyyyMMdd_HHmmss}.csv";

                    if (sfd.ShowDialog() != DialogResult.OK) return;

                    var sb = new StringBuilder();

                    // Header: usar los headers visibles actuales del dgvVistas
                    var headerNames = new List<string>();
                    foreach (DataGridViewColumn col in dgvVistas.Columns)
                    {
                        if (!col.Visible) continue;
                        headerNames.Add(EscapeCsv(col.HeaderText));
                    }
                    sb.AppendLine(string.Join(",", headerNames));

                    // Filas: iterar el DataTable (más confiable que iterar filas del DGV)
                    foreach (DataRow row in dt.Rows)
                    {
                        var fields = new List<string>();
                        foreach (DataGridViewColumn col in dgvVistas.Columns)
                        {
                            if (!col.Visible) continue;

                            // Tomar por ColumnName (si existe en dt) o por índice
                            string colName = col.DataPropertyName;
                            string value = "";
                            if (!string.IsNullOrEmpty(colName) && dt.Columns.Contains(colName))
                            {
                                value = row[colName]?.ToString() ?? "";
                            }
                            else
                            {
                                // fallback por índice si DataPropertyName no está definido
                                var idx = col.Index;
                                if (idx >= 0 && idx < dt.Columns.Count)
                                    value = row[idx]?.ToString() ?? "";
                            }

                            fields.Add(EscapeCsv(value));
                        }
                        sb.AppendLine(string.Join(",", fields));
                    }

                    File.WriteAllText(sfd.FileName, sb.ToString(), Encoding.UTF8);
                    MessageBox.Show("Movimientos cargados y exportados correctamente:\n" + sfd.FileName);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error cargando/exportando movimientos: " + ex.Message);
            }
        }

        private string EscapeCsv(string s)
        {
            if (s == null) return "";
            if (s.Contains(",") || s.Contains("\"") || s.Contains("\n") || s.Contains("\r"))
            {
                s = s.Replace("\"", "\"\"");
                return $"\"{s}\"";
            }
            return s;
        }


        private void AplicarPermisosSegunEmpleado(int idEmpleado)
        {
            // Obtener permisos desde la BD (HashSet<string>)
            var permisos = ObtenerPermisosDesdeBD(idEmpleado);

            try
            {
                // 1) Deshabilitar por defecto los controles que mencionaste
                // Usamos Controls.Find por si tus controles están dentro de contenedores (panels, groupbox, etc.)
                SetControlEnabled("cmdVentas", false);
                SetControlEnabled("cmbDevolucion", false);
                SetControlEnabled("btnActualizar", false);
                SetControlEnabled("cmbAlmacen", false);
                SetControlEnabled("btnCargar", false);

                // 2) Activar según permisos (ajusta los nombres de permiso a los de tu tabla PERMISO)
                // --- Ventas ---
                // Permisos posibles: "Ventas.Ver", "Acceso Ventas"
                if (permisos.Contains("Ventas.Ver") || permisos.Contains("Acceso Ventas"))
                {
                    SetControlEnabled("cmdVentas", true);
                }

                // --- Devoluciones ---
                // Permisos posibles: "Devoluciones.Ver", "Devoluciones.Procesar"
                if (permisos.Contains("Devoluciones.Ver") || permisos.Contains("Devoluciones.Procesar"))
                {
                    SetControlEnabled("cmbDevolucion", true);
                }

                // --- Inventario / Movimientos ---
                // Permisos posibles: "Inventario.Ver", "Gestión Inventario"
                if (permisos.Contains("Inventario.Ver") || permisos.Contains("Gestión Inventario"))
                {
                    SetControlEnabled("btnCargar", true);      // botón que carga movimientos
                    SetControlEnabled("cmbAlmacen", true);     // elegir almacén para filtrar
                }

                // --- Actualizaciones / Reportes ---
                // Permisos posibles: "Reportes.Ver", "Admin Sistema"
                if (permisos.Contains("Reportes.Ver") || permisos.Contains("Admin Sistema"))
                {
                    SetControlEnabled("btnActualizar", true);
                }

                // Opcional: mostrar permisos en una etiqueta si existe (para debug)
                if (this.Controls.Find("lblPermisos", true).Length > 0)
                {
                    var lbl = this.Controls.Find("lblPermisos", true)[0] as Label;
                    if (lbl != null) lbl.Text = "Permisos: " + (permisos.Any() ? string.Join(", ", permisos) : "Ninguno");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error aplicando permisos: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // Helper: busca el control por nombre (incluye searching en contenedores) y asigna Enabled
        private void SetControlEnabled(string controlName, bool enabled)
        {
            var matches = this.Controls.Find(controlName, true);
            if (matches.Length == 0) return; // control no encontrado — no hacemos nada
            foreach (var c in matches)
            {
                if (c is Control ctrl)
                    ctrl.Enabled = enabled;
            }
        }




        string connStr = "Data Source=LIZETH;Initial Catalog=CLOTHINGeRP;Integrated Security=True;TrustServerCertificate=True";

        private HashSet<string> ObtenerPermisosDesdeBD(int idEmpleado)
        {
            var permisos = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            try
            {
                using (var cn = new SqlConnection(connStr))
                using (var cmd = new SqlCommand("sp_GetPermisosPorEmpleado", cn))
                {
                    cmd.CommandType = CommandType.StoredProcedure;
                    cmd.Parameters.AddWithValue("@ID_Empleado", idEmpleado);
                    cn.Open();
                    using (var rdr = cmd.ExecuteReader())
                    {
                        while (rdr.Read())
                        {
                            // sp devuelve: ID_Permiso, NombrePermiso, Descripcion (según SP que creamos)
                            // NombrePermiso está en la columna índice 1 (si tu SP devuelve diferente, ajusta)
                            string nombrePermiso = rdr.IsDBNull(1) ? "" : rdr.GetString(1);
                            if (!string.IsNullOrWhiteSpace(nombrePermiso))
                                permisos.Add(nombrePermiso.Trim());
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error al obtener permisos: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }

            return permisos;
        }


    }
}

    



