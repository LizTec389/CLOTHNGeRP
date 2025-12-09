using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Data.SqlClient;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using Newtonsoft.Json;
using Xceed.Words.NET;       
namespace CLOTHNGeRP
{
    public partial class Tienda : Form
    {
        private int empleadoId;

        public Tienda(int empleadoId)
        {
            InitializeComponent();
            this.empleadoId = empleadoId;
        }
        private string connectionString = "Data Source=LIZETH;Initial Catalog=CLOTHINGeRP;Integrated Security=True;TrustServerCertificate=True";
        private DataTable dtPrendas = new DataTable();
        private DataTable dtCart = new DataTable();
        private int currentClientId = -1;
        private int clientBasePoints = 0;
        private void LoadFilters()
        {
            // Helper local para crear DataTable con "(Todos)"
            DataTable MakeWithAll(DataTable src)
            {
                var dst = src.Clone();
                // Asegura que la primera columna acepte DBNull
                if (dst.Columns.Count > 0) dst.Columns[0].AllowDBNull = true;
                // fila "(Todos)" => primer campo DBNull para que se interprete como NULL al pasar parámetro
                var r = dst.NewRow();
                r[0] = DBNull.Value;
                if (dst.Columns.Count > 1) r[1] = "(Todos)";
                dst.Rows.Add(r);
                foreach (DataRow rr in src.Rows) dst.ImportRow(rr);
                return dst;
            }

            using (var cn = new SqlConnection(connectionString))
            {
                cn.Open();

                // TIPOPRENDA
                using (var cmd = new SqlCommand("SELECT ID_TipoPrenda, Nombre FROM TIPOPRENDA ORDER BY Nombre", cn))
                using (var da = new SqlDataAdapter(cmd))
                {
                    var dt = new DataTable();
                    da.Fill(dt);
                    cmbTipo.DisplayMember = "Nombre";
                    cmbTipo.ValueMember = "ID_TipoPrenda";
                    cmbTipo.DataSource = MakeWithAll(dt);
                    cmbTipo.SelectedIndex = 0;
                }

                // MARCA
                using (var cmd = new SqlCommand("SELECT ID_Marca, Nombre FROM MARCA ORDER BY Nombre", cn))
                using (var da = new SqlDataAdapter(cmd))
                {
                    var dt = new DataTable();
                    da.Fill(dt);
                    cmbMarca.DisplayMember = "Nombre";
                    cmbMarca.ValueMember = "ID_Marca";
                    cmbMarca.DataSource = MakeWithAll(dt);
                    cmbMarca.SelectedIndex = 0;
                }

                // MATERIAL
                using (var cmd = new SqlCommand("SELECT ID_Material, Nombre FROM MATERIAL ORDER BY Nombre", cn))
                using (var da = new SqlDataAdapter(cmd))
                {
                    var dt = new DataTable();
                    da.Fill(dt);
                    cmbMaterial.DisplayMember = "Nombre";
                    cmbMaterial.ValueMember = "ID_Material";
                    cmbMaterial.DataSource = MakeWithAll(dt);
                    cmbMaterial.SelectedIndex = 0;
                }

                // SECCION
                using (var cmd = new SqlCommand("SELECT ID_Seccion, Nombre FROM SECCION ORDER BY Nombre", cn))
                using (var da = new SqlDataAdapter(cmd))
                {
                    var dt = new DataTable();
                    da.Fill(dt);
                    cmbSeccion.DisplayMember = "Nombre";
                    cmbSeccion.ValueMember = "ID_Seccion";
                    cmbSeccion.DataSource = MakeWithAll(dt);
                    cmbSeccion.SelectedIndex = 0;
                }

                // GENERO
                using (var cmd = new SqlCommand("SELECT ID_Genero, Nombre FROM GENERO ORDER BY ID_Genero", cn))
                using (var da = new SqlDataAdapter(cmd))
                {
                    var dt = new DataTable();
                    da.Fill(dt);
                    cmbGenero.DisplayMember = "Nombre";
                    cmbGenero.ValueMember = "ID_Genero";
                    cmbGenero.DataSource = MakeWithAll(dt);
                    cmbGenero.SelectedIndex = 0;
                }

                // TALLA
                using (var cmd = new SqlCommand("SELECT ID_Talla, Nombre FROM TALLA ORDER BY ID_Talla", cn))
                using (var da = new SqlDataAdapter(cmd))
                {
                    var dt = new DataTable();
                    da.Fill(dt);
                    cmbTalla.DisplayMember = "Nombre";
                    cmbTalla.ValueMember = "ID_Talla";
                    cmbTalla.DataSource = MakeWithAll(dt);
                    cmbTalla.SelectedIndex = 0;
                }
            }
        }

        private void RefreshPrendas()
        {

            string filtro = txtSearch.Text.Trim();

            int? tipo = (cmbTipo.SelectedValue == null || cmbTipo.SelectedValue == DBNull.Value) ? (int?)null : Convert.ToInt32(cmbTipo.SelectedValue);
            int? marca = (cmbMarca.SelectedValue == null || cmbMarca.SelectedValue == DBNull.Value) ? (int?)null : Convert.ToInt32(cmbMarca.SelectedValue);
            int? material = (cmbMaterial.SelectedValue == null || cmbMaterial.SelectedValue == DBNull.Value) ? (int?)null : Convert.ToInt32(cmbMaterial.SelectedValue);
            int? seccion = (cmbSeccion.SelectedValue == null || cmbSeccion.SelectedValue == DBNull.Value) ? (int?)null : Convert.ToInt32(cmbSeccion.SelectedValue);
            int? genero = (cmbGenero.SelectedValue == null || cmbGenero.SelectedValue == DBNull.Value) ? (int?)null : Convert.ToInt32(cmbGenero.SelectedValue);
            int? talla = (cmbTalla.SelectedValue == null || cmbTalla.SelectedValue == DBNull.Value) ? (int?)null : Convert.ToInt32(cmbTalla.SelectedValue);

            // Reutiliza la versión larga de LoadPrendas que acepta parámetros
            LoadPrendas(filtro, tipo, marca, material, seccion, genero, talla);
        }


        private void SetupCartTable()
        {
            dtCart.Columns.Add("ID_Prenda", typeof(int));
            dtCart.Columns.Add("Nombre", typeof(string));
            dtCart.Columns.Add("Cantidad", typeof(int));
            dtCart.Columns.Add("PrecioUnitario", typeof(decimal));
            dtCart.Columns.Add("Subtotal", typeof(decimal), "Cantidad * PrecioUnitario");

            dgvCarrito.DataSource = dtCart;
            dgvCarrito.Columns["ID_Prenda"].Visible = false;
        }



        private void LoadPrendas(string filtroNombre = "", int? idTipoPrenda = null, int? idMarca = null, int? idMaterial = null, int? idSeccion = null, int? idGenero = null, int? idTalla = null)
        {
            var dt = new DataTable();
            DataTable dtPrendas = new DataTable();

            string sql = @"
        SELECT p.ID_Prenda, p.Nombre, p.PrecioVenta, p.Costo,
               p.ID_TipoPrenda, tp.Nombre AS TipoPrenda,
               p.ID_Marca, m.Nombre AS Marca,
               p.ID_Material, mat.Nombre AS Material,
               p.ID_Seccion, s.Nombre AS Seccion,
               p.ID_Genero, g.Nombre AS Genero,
               p.ID_Talla, t.Nombre AS Talla
        FROM PRENDA p
        LEFT JOIN TIPOPRENDA tp ON tp.ID_TipoPrenda = p.ID_TipoPrenda
        LEFT JOIN MARCA m ON m.ID_Marca = p.ID_Marca
        LEFT JOIN MATERIAL mat ON mat.ID_Material = p.ID_Material
        LEFT JOIN SECCION s ON s.ID_Seccion = p.ID_Seccion
        LEFT JOIN GENERO g ON g.ID_Genero = p.ID_Genero
        LEFT JOIN TALLA t ON t.ID_Talla = p.ID_Talla
        WHERE
            (@filtro = '' OR p.Nombre LIKE '%' + @filtro + '%')
            AND (@idTipo IS NULL OR p.ID_TipoPrenda = @idTipo)
            AND (@idMarca IS NULL OR p.ID_Marca = @idMarca)
            AND (@idMaterial IS NULL OR p.ID_Material = @idMaterial)
            AND (@idSeccion IS NULL OR p.ID_Seccion = @idSeccion)
            AND (@idGenero IS NULL OR p.ID_Genero = @idGenero)
            AND (@idTalla IS NULL OR p.ID_Talla = @idTalla)
        ORDER BY p.Nombre;
    ";

            using (var cn = new SqlConnection(connectionString))
            using (var cmd = new SqlCommand(sql, cn))
            {
                cmd.Parameters.AddWithValue("@filtro", (object)(filtroNombre ?? string.Empty));
                cmd.Parameters.AddWithValue("@idTipo", idTipoPrenda.HasValue ? (object)idTipoPrenda.Value : DBNull.Value);
                cmd.Parameters.AddWithValue("@idMarca", idMarca.HasValue ? (object)idMarca.Value : DBNull.Value);
                cmd.Parameters.AddWithValue("@idMaterial", idMaterial.HasValue ? (object)idMaterial.Value : DBNull.Value);
                cmd.Parameters.AddWithValue("@idSeccion", idSeccion.HasValue ? (object)idSeccion.Value : DBNull.Value);
                cmd.Parameters.AddWithValue("@idGenero", idGenero.HasValue ? (object)idGenero.Value : DBNull.Value);
                cmd.Parameters.AddWithValue("@idTalla", idTalla.HasValue ? (object)idTalla.Value : DBNull.Value);

                var da = new SqlDataAdapter(cmd);
                da.Fill(dt);
            }

            dgvPrendas.DataSource = dt;

            // Opcionales estéticos
            if (dgvPrendas.Columns.Contains("ID_Prenda")) dgvPrendas.Columns["ID_Prenda"].Visible = false;
            if (dgvPrendas.Columns.Contains("PrecioVenta")) dgvPrendas.Columns["PrecioVenta"].DefaultCellStyle.Format = "C2";
        }


        private void btnOrdenar_Click(object sender, EventArgs e)
        {

            using (var empleadoForm = new Empleado())
            {
                var dr = empleadoForm.ShowDialog(this);
                if (dr == DialogResult.OK)
                {
                    int empleadoId = empleadoForm.AuthenticatedEmpleadoId;

                    // 3) Simulación de acción autorizada por empleado:
                    //    No se guarda nada en BD según tu petición; solo se muestra confirmación.
                    MessageBox.Show($"Orden simulada autorizada por empleado ID: {empleadoId}.\n" +
                                    "Aquí podrías guardar la orden si lo deseas.", "Orden autorizada",
                                    MessageBoxButtons.OK, MessageBoxIcon.Information);


                }
                else
                {
                    MessageBox.Show("Se requiere autenticación de empleado para completar la orden (simulación).",
                                    "Autenticación requerida", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }

        }

        private void dgvPrendas_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {

        }

        private void btnAddToCart_Click(object sender, EventArgs e)
        {
            // -----------------------------------
            // 1. Validar que haya una fila seleccionada
            // -----------------------------------
            if (dgvPrendas.CurrentRow == null)
            {
                MessageBox.Show("Selecciona una prenda del listado.", "Aviso", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (nudQty.Value <= 0)
            {
                MessageBox.Show("La cantidad debe ser mayor a 0.", "Aviso", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // -----------------------------------
            // 2. Obtener los datos de la fila
            // -----------------------------------
            DataGridViewRow row = dgvPrendas.CurrentRow;

            int id = Convert.ToInt32(row.Cells["ID_Prenda"].Value);
            string nombre = row.Cells["Nombre"].Value.ToString();   // CAMBIA si tu campo tiene otro nombre
            decimal precio = Convert.ToDecimal(row.Cells["PrecioVenta"].Value); // CAMBIA si tu campo tiene otro nombre
            int cantidad = (int)nudQty.Value;

            // -----------------------------------
            // 3. Ver si ya estaba en el carrito
            // -----------------------------------
            DataRow existing = dtCart.Rows
                .Cast<DataRow>()
                .FirstOrDefault(r => r.Field<int>("ID_Prenda") == id);

            if (existing != null)
            {
                // Solo sumamos cantidades
                existing["Cantidad"] = existing.Field<int>("Cantidad") + cantidad;
                UpdateCartUI();
                return;
            }

            // -----------------------------------
            // 4. Agregar nueva fila al carrito
            // -----------------------------------
            dtCart.Rows.Add(id, nombre, cantidad, precio);

            // Subtotal se calcula solo debido a la expresión "Cantidad * PrecioUnitario"

            // -----------------------------------
            // 5. Actualizar totales
            // -----------------------------------
            UpdateCartUI();
        }



        private void PerformCheckout()
        {
            if (dtCart == null || dtCart.Rows.Count == 0)
            {
                MessageBox.Show("El carrito está vacío.", "Carrito vacío", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            // Calculamos total y construimos lista para el ticket
            decimal total = 0m;
            var items = new List<(int Id, string Nombre, int Cantidad, decimal PU, decimal Sub)>();
            foreach (DataRow r in dtCart.Rows)
            {
                int idPrenda = Convert.ToInt32(r["ID_Prenda"]);
                string nombre = r["Nombre"]?.ToString() ?? "(sin nombre)";
                int cantidad = Convert.ToInt32(r["Cantidad"]);
                decimal pu = Convert.ToDecimal(r["PrecioUnitario"]);
                decimal sub = cantidad * pu;
                total += sub;
                items.Add((idPrenda, nombre, cantidad, pu, sub));
            }

            // Ajusta esto según cómo obtengas tienda/tipopago/canal desde la UI
            int idTiendaSeleccionada = 1;   // <-- cambiar si lo tomas del formulario
            int tipoPagoSeleccionado = 2;
            int canalVentaSeleccionado = 2;

            // Obtener datos de tienda
            string tiendaNombre = "(Tienda desconocida)";
            string tiendaDireccion = string.Empty;
            try
            {
                using (var cn = new SqlConnection(connectionString))
                using (var cmd = new SqlCommand("SELECT Nombre, Direccion, Ciudad FROM TIENDA WHERE ID_Tienda = @id", cn))
                {
                    cmd.Parameters.AddWithValue("@id", idTiendaSeleccionada);
                    cn.Open();
                    using (var rdr = cmd.ExecuteReader())
                    {
                        if (rdr.Read())
                        {
                            tiendaNombre = rdr["Nombre"]?.ToString() ?? tiendaNombre;
                            tiendaDireccion = (rdr["Direccion"]?.ToString() ?? "") + (rdr["Ciudad"] != DBNull.Value ? " - " + rdr["Ciudad"].ToString() : "");
                        }
                    }
                }
            }
            catch
            {
            }
            string clienteNombre = "(Invitado)";
            string clienteEmail = "";
            if (currentClientId > 0)
            {
                try
                {
                    string connectionString = "Data Source=LIZETH;Initial Catalog=CLOTHINGeRP;Integrated Security=True;TrustServerCertificate=True";

                    using (var cn = new SqlConnection(connectionString))
                    using (var cmd = new SqlCommand("SELECT Nombre, Email FROM CLIENTE WHERE ID_Cliente = @id", cn))
                    {
                        cmd.Parameters.AddWithValue("@id", currentClientId);
                        cn.Open();
                        using (var rdr = cmd.ExecuteReader())
                        {
                            if (rdr.Read())
                            {
                                clienteNombre = rdr["Nombre"]?.ToString() ?? clienteNombre;
                                clienteEmail = rdr["Email"]?.ToString() ?? "";
                            }
                        }
                    }
                }
                catch
                {
                    // ignorar fallo de lectura de cliente
                }
            }

            // Construir ticket (formato monoespaciado simple)
            // Generar folio único
            string folio = DateTime.Now.ToString("yyyyMMddHHmmss");

            // Construir ticket (formato monoespaciado simple)
            var sb = new StringBuilder();
            sb.AppendLine("======== TICKET DE COMPRA ========");
            sb.AppendLine($"Folio: {folio}");
            sb.AppendLine($"Fecha: {DateTime.Now:yyyy-MM-dd HH:mm}");
            sb.AppendLine($"Tienda: {tiendaNombre}");
            if (!string.IsNullOrWhiteSpace(tiendaDireccion))
                sb.AppendLine($"Dirección: {tiendaDireccion}");
            sb.AppendLine($"Cliente: {clienteNombre}" +
                         (string.IsNullOrWhiteSpace(clienteEmail) ? "" : $" ({clienteEmail})"));
            sb.AppendLine("----------------------------------");
            sb.AppendLine($"{"Producto",-30} {"Cant",4} {"P.U.",8} {"Sub",10}");
            sb.AppendLine("----------------------------------");

            foreach (var it in items)
            {
                string nom = it.Nombre.Length > 30 ? it.Nombre.Substring(0, 27) + "..." : it.Nombre;
                sb.AppendLine($"{nom,-30} {it.Cantidad,4} {it.PU,8:C2} {it.Sub,10:C2}");
            }

            sb.AppendLine("----------------------------------");
            sb.AppendLine($"TOTAL: {total:C2}");
            sb.AppendLine("----------------------------------");
            sb.AppendLine("Gracias por tu compra :)");

            // Mostrar confirmación
            var resp = MessageBox.Show(sb.ToString(), "Confirmar compra",
                                       MessageBoxButtons.YesNo, MessageBoxIcon.Question);

            if (resp != DialogResult.Yes)
            {
                MessageBox.Show("Compra cancelada.", "Cancelado",
                                 MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            // Crear carpeta de tickets
            string folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "TicketsERP");
            Directory.CreateDirectory(folder);

            // Guardar ticket TXT
            string txtPath = Path.Combine(folder, $"Ticket_{folio}.txt");
            File.WriteAllText(txtPath, sb.ToString(), Encoding.UTF8);

            // Guardar ticket CSV (formato bonito tipo tabla)
            string csvPath = Path.Combine(folder, $"Ticket_{folio}.csv");
            var csvSb = new StringBuilder();
            csvSb.AppendLine($"Folio:,{folio}");
            csvSb.AppendLine($"Fecha:,{DateTime.Now:yyyy-MM-dd HH:mm}");
            csvSb.AppendLine($"Tienda:,{tiendaNombre}");
            csvSb.AppendLine($"Dirección:,{tiendaDireccion}");
            csvSb.AppendLine($"Cliente:,{clienteNombre} ({clienteEmail})");
            csvSb.AppendLine();
            csvSb.AppendLine("Producto,Cantidad,Precio Unitario,Subtotal");

            foreach (var it in items)
            {
                csvSb.AppendLine($"\"{it.Nombre}\",{it.Cantidad},{it.PU},{it.Sub}");
            }
            csvSb.AppendLine($",,,{total}");
            File.WriteAllText(csvPath, csvSb.ToString(), Encoding.UTF8);

            // Guardar ticket JSON
            string jsonPath = Path.Combine(folder, $"Ticket_{folio}.json");
            var ticketJson = new
            {
                Folio = folio,
                Fecha = DateTime.Now,
                Tienda = tiendaNombre,
                Direccion = tiendaDireccion,
                Cliente = clienteNombre,
                Email = clienteEmail,
                Items = items.Select(it => new { it.Nombre, it.Cantidad, it.PU, it.Sub }).ToList(),
                Total = total
            };
            File.WriteAllText(jsonPath, JsonConvert.SerializeObject(ticketJson, Formatting.Indented));
            if (!Directory.Exists(folder))
                Directory.CreateDirectory(folder);
         // Abrir ticket TXT
            Process.Start(new ProcessStartInfo() { FileName = txtPath, UseShellExecute = true });

            MessageBox.Show("Compra registrada y ticket generado en TXT, CSV, Word y JSON.",
                            "Éxito", MessageBoxButtons.OK, MessageBoxIcon.Information);
            // Si confirma: proceder con transacción y CRUD en BD

            string connStr = "Data Source=LIZETH;Initial Catalog=CLOTHINGeRP;Integrated Security=True;TrustServerCertificate=True";
            using (var cn = new SqlConnection(connStr))
            {
                cn.Open();
                using (var tr = cn.BeginTransaction())
                {
                    try
                    {
                        int newVentaId;
                        using (var cmdNewVentaId = new SqlCommand("SELECT ISNULL(MAX(ID_Venta),0)+1 FROM VENTA;", cn, tr))
                        {
                            newVentaId = Convert.ToInt32(cmdNewVentaId.ExecuteScalar());
                        }

                        // Insertar VENTA con ID explícito
                        using (var cmdInsertVenta = new SqlCommand(
                            @"INSERT INTO VENTA (ID_Venta, Fecha, MontoTotal, ID_TipoPago, ID_CanalVenta, ID_Tienda)
                      VALUES (@idVenta, @fecha, @monto, @tipoPago, @canalVenta, @tienda);", cn, tr))
                        {
                            cmdInsertVenta.Parameters.AddWithValue("@idVenta", newVentaId);
                            cmdInsertVenta.Parameters.AddWithValue("@fecha", DateTime.Now);
                            cmdInsertVenta.Parameters.AddWithValue("@monto", total);
                            cmdInsertVenta.Parameters.AddWithValue("@tipoPago", tipoPagoSeleccionado);
                            cmdInsertVenta.Parameters.AddWithValue("@canalVenta", canalVentaSeleccionado);
                            cmdInsertVenta.Parameters.AddWithValue("@tienda", idTiendaSeleccionada);
                            cmdInsertVenta.ExecuteNonQuery();
                        }

                        foreach (var it in items)
                        {
                            int newDetalleId;
                            using (var cmdNewDet = new SqlCommand("SELECT ISNULL(MAX(ID_DetalleVenta),0)+1 FROM DETALLE_VENTA;", cn, tr))
                            {
                                newDetalleId = Convert.ToInt32(cmdNewDet.ExecuteScalar());
                            }

                            using (var cmdDet = new SqlCommand(
                                @"INSERT INTO DETALLE_VENTA (ID_DetalleVenta, ID_Venta, ID_Prenda, ID_Promocion, Cantidad, PrecioUnitarioVenta)
                          VALUES (@idDet, @venta, @prenda, NULL, @cant, @pu);", cn, tr))
                            {
                                cmdDet.Parameters.AddWithValue("@idDet", newDetalleId);
                                cmdDet.Parameters.AddWithValue("@venta", newVentaId);
                                cmdDet.Parameters.AddWithValue("@prenda", it.Id);
                                cmdDet.Parameters.AddWithValue("@cant", it.Cantidad);
                                cmdDet.Parameters.AddWithValue("@pu", it.PU);
                                cmdDet.ExecuteNonQuery();
                            }

                            int remaining = it.Cantidad;
                            while (remaining > 0)
                            {
                                using (var cmdFindInv = new SqlCommand(
                                    @"SELECT TOP 1 ID_Inventario, Cantidad, ID_Almacen
                              FROM INVENTARIO
                              WHERE ID_Prenda = @pr AND Cantidad > 0
                              ORDER BY ID_Inventario;", cn, tr))
                                {
                                    cmdFindInv.Parameters.AddWithValue("@pr", it.Id);
                                    using (var rdr = cmdFindInv.ExecuteReader())
                                    {
                                        if (!rdr.Read())
                                        {
                                            rdr.Close();
                                            throw new Exception($"Inventario insuficiente para la prenda ID {it.Id} (faltan {remaining} unidades).");
                                        }

                                        int idInv = rdr.GetInt32(rdr.GetOrdinal("ID_Inventario"));
                                        int qtyAvailable = rdr.GetInt32(rdr.GetOrdinal("Cantidad"));
                                        int almacenOrigen = rdr.GetInt32(rdr.GetOrdinal("ID_Almacen"));
                                        rdr.Close();

                                        int take = Math.Min(remaining, qtyAvailable);

                                        using (var cmdUpdateInv = new SqlCommand(
                                            @"UPDATE INVENTARIO SET Cantidad = Cantidad - @take WHERE ID_Inventario = @idInv;", cn, tr))
                                        {
                                            cmdUpdateInv.Parameters.AddWithValue("@take", take);
                                            cmdUpdateInv.Parameters.AddWithValue("@idInv", idInv);
                                            cmdUpdateInv.ExecuteNonQuery();
                                        }

                                        // Registrar movimiento en MOVIMIENTO_INVENTARIO (salida)
                                        using (var cmdInsertMov = new SqlCommand(
                                            @"INSERT INTO MOVIMIENTO_INVENTARIO (ID_MovimientoInventario, ID_Prenda, ID_AlmacenOrigen, ID_AlmacenDestino, FechaHora, Tipo)
                                      VALUES ((SELECT ISNULL(MAX(ID_MovimientoInventario),0)+1 FROM MOVIMIENTO_INVENTARIO), @pr, @origen, NULL, @fh, 'SalidaVenta');", cn, tr))
                                        {
                                            cmdInsertMov.Parameters.AddWithValue("@pr", it.Id);
                                            cmdInsertMov.Parameters.AddWithValue("@origen", almacenOrigen);
                                            cmdInsertMov.Parameters.AddWithValue("@fh", DateTime.Now);
                                            cmdInsertMov.ExecuteNonQuery();
                                        }

                                        remaining -= take;
                                    }
                                }
                            } 
                        } 

               
                        int earned = (int)Math.Floor(total / 10m);
                        if (currentClientId > 0)
                        {
                            using (var cmdUpdatePts = new SqlCommand(
                                @"UPDATE CLIENTE SET Puntos = ISNULL(Puntos,0) + @pts WHERE ID_Cliente = @id;", cn, tr))
                            {
                                cmdUpdatePts.Parameters.AddWithValue("@pts", earned);
                                cmdUpdatePts.Parameters.AddWithValue("@id", currentClientId);
                                cmdUpdatePts.ExecuteNonQuery();
                            }
                        }

                        // Commit
                        tr.Commit();

                        // Post-proceso UI
                        dtCart.Clear();
                        UpdateCartUI();
                    }
                    catch (Exception ex)
                    {
                        try { tr.Rollback(); } catch { }
                        MessageBox.Show("Error al procesar la venta: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
            }
        }



        private void btnCheckout_Click(object sender, EventArgs e)
        {
            PerformCheckout();
        }


        private void FiltroChanged_Handler(object sender, EventArgs e)
        {
            RefreshPrendas();


        }
        private void CargarCombo(string query, ComboBox combo, string display, string value)
        {
            using (SqlConnection con = new SqlConnection(connectionString))
            {
                SqlDataAdapter da = new SqlDataAdapter(query, con);
                DataTable dt = new DataTable();
                da.Fill(dt);

                combo.DataSource = dt;
                combo.DisplayMember = display;
                combo.ValueMember = value;

                combo.SelectedIndex = -1; // Que inicie vacío
            }
        }

        private void CargarCombos()
        {
            CargarCombo("SELECT ID_TipoPrenda, Nombre FROM TipoPrenda", cmbTipo, "Nombre", "ID_TipoPrenda");
            CargarCombo("SELECT ID_Marca, Nombre FROM Marca", cmbMarca, "Nombre", "ID_Marca");
            CargarCombo("SELECT ID_Material, Nombre FROM Material", cmbMaterial, "Nombre", "ID_Material");
            CargarCombo("SELECT ID_Seccion, Nombre FROM Seccion", cmbSeccion, "Nombre", "ID_Seccion");
            CargarCombo("SELECT ID_Genero, Nombre FROM Genero", cmbGenero, "Nombre", "ID_Genero");
            CargarCombo("SELECT ID_Talla, Nombre FROM Talla", cmbTalla, "Nombre", "ID_Talla");
        }
        private void Tienda_Load_1(object sender, EventArgs e)
        {
            dgvPrendas.DataSource = null;
            SetupCartTable();
            SetupCart();
            LoadPrendas("");    // carga todas al inicio
            LoadFilters();     // si tienes filtros
            RefreshPrendas();
            CargarMotivosDevolucionSinClase();



            string connectionString = "Data Source=LIZETH;Initial Catalog=CLOTHINGeRP;Integrated Security=True;TrustServerCertificate=True";

            CargarCombos();
            txtSearch.TextChanged += FiltroChanged_Handler;
            cmbTipo.SelectedIndexChanged += FiltroChanged_Handler;
            cmbMarca.SelectedIndexChanged += FiltroChanged_Handler;
            cmbMaterial.SelectedIndexChanged += FiltroChanged_Handler;
            cmbSeccion.SelectedIndexChanged += FiltroChanged_Handler;
            cmbGenero.SelectedIndexChanged += FiltroChanged_Handler;
            cmbTalla.SelectedIndexChanged += FiltroChanged_Handler;

            dtCart = new DataTable();
            dtCart.Columns.Add("ID_Prenda", typeof(int));
            dtCart.Columns.Add("Nombre", typeof(string));
            dtCart.Columns.Add("Cantidad", typeof(int));
            dtCart.Columns.Add("PrecioUnitario", typeof(decimal));
            dtCart.Columns.Add("Subtotal", typeof(decimal), "Cantidad * PrecioUnitario");

            dgvCarrito.DataSource = dtCart;
        }



        private void SetupCart()
        {
            if (dtCart != null) return;

            dtCart = new DataTable("Carrito");
            dtCart.Columns.Add("ID_Prenda", typeof(int));
            dtCart.Columns.Add("Nombre", typeof(string));
            dtCart.Columns.Add("Cantidad", typeof(int));
            dtCart.Columns.Add("PrecioUnitario", typeof(decimal));
            dtCart.Columns.Add("Subtotal", typeof(decimal), "Cantidad * PrecioUnitario");

            dgvCarrito.AutoGenerateColumns = true;
            dgvCarrito.DataSource = dtCart;

            // opcional: ocultar ID
            if (dgvCarrito.Columns.Contains("ID_Prenda"))
                dgvCarrito.Columns["ID_Prenda"].Visible = false;

            // permitir editar cantidad directamente (si quieres)
            if (dgvCarrito.Columns.Contains("Cantidad"))
                dgvCarrito.Columns["Cantidad"].ReadOnly = false;

            // eventos para mantener UI actualizada
            dtCart.RowChanged += (s, e) => UpdateCartUI();
            dtCart.RowDeleted += (s, e) => UpdateCartUI();
            UpdateCartUI();
        }

        private void UpdateCartUI()
        {
            if (dtCart == null)
            {
                lblCartTotal.Text = "$0.00";
                lblItemsCount.Text = "0";
                btnCheckout.Enabled = false;
                return;
            }

            decimal total = 0m;
            int itemsCount = 0;

            foreach (DataRow r in dtCart.Rows)
            {
                if (r.RowState == DataRowState.Deleted) continue;
                total += r.Field<decimal>("Subtotal");
                itemsCount += r.Field<int>("Cantidad");
            }

            lblCartTotal.Text = total.ToString("C2");
            lblItemsCount.Text = dtCart.Rows.Count.ToString();
            btnCheckout.Enabled = dtCart.Rows.Count > 0;

            // refrescar el grid visualmente
            dgvCarrito.Refresh();
        }




        private void btnSearch_Click(object sender, EventArgs e)
        {
            string connStr = "Data Source=LIZETH;Initial Catalog=CLOTHINGeRP;Integrated Security=True;TrustServerCertificate=True";
            using (SqlConnection con = new SqlConnection(connStr))
            {
                string query = @"
            SELECT 
                P.ID_Prenda,
                P.Nombre AS Producto,
                P.PrecioVenta,
                T.Nombre AS Tipo,
                M.Nombre AS Marca,
                Mat.Nombre AS Material,
                S.Nombre AS Seccion,
                G.Nombre AS Genero,
                Ta.Nombre AS Talla
            FROM Prenda P
            LEFT JOIN TipoPrenda T  ON P.ID_TipoPrenda = T.ID_TipoPrenda
            LEFT JOIN Marca M      ON P.ID_Marca = M.ID_Marca
            LEFT JOIN Material Mat ON P.ID_Material = Mat.ID_Material
            LEFT JOIN Seccion S    ON P.ID_Seccion = S.ID_Seccion
            LEFT JOIN Genero G     ON P.ID_Genero = G.ID_Genero
            LEFT JOIN Talla Ta     ON P.ID_Talla = Ta.ID_Talla
            WHERE 1=1
        ";
                // permite agregar filtros dinámicos


                // Filtros dinámicos
                if (cmbTipo.SelectedIndex != -1)
                    query += " AND P.ID_TipoPrenda = @tipo";

                if (cmbMarca.SelectedIndex != -1)
                    query += " AND P.ID_Marca = @marca";

                if (cmbMaterial.SelectedIndex != -1)
                    query += " AND P.ID_Material = @material";

                if (cmbSeccion.SelectedIndex != -1)
                    query += " AND P.ID_Seccion = @seccion";

                if (cmbGenero.SelectedIndex != -1)
                    query += " AND P.ID_Genero = @genero";

                if (cmbTalla.SelectedIndex != -1)
                    query += " AND P.ID_Talla = @talla";

                SqlCommand cmd = new SqlCommand(query, con);

                // Parámetros
                if (cmbTipo.SelectedIndex != -1)
                    cmd.Parameters.AddWithValue("@tipo", cmbTipo.SelectedValue);

                if (cmbMarca.SelectedIndex != -1)
                    cmd.Parameters.AddWithValue("@marca", cmbMarca.SelectedValue);

                if (cmbMaterial.SelectedIndex != -1)
                    cmd.Parameters.AddWithValue("@material", cmbMaterial.SelectedValue);

                if (cmbSeccion.SelectedIndex != -1)
                    cmd.Parameters.AddWithValue("@seccion", cmbSeccion.SelectedValue);

                if (cmbGenero.SelectedIndex != -1)
                    cmd.Parameters.AddWithValue("@genero", cmbGenero.SelectedValue);

                if (cmbTalla.SelectedIndex != -1)
                    cmd.Parameters.AddWithValue("@talla", cmbTalla.SelectedValue);

                SqlDataAdapter da = new SqlDataAdapter(cmd);
                DataTable dt = new DataTable();
                da.Fill(dt);
                dgvPrendas.DataSource = dt;
            }
        }

        private void txtSearch_TextChanged(object sender, EventArgs e)
        {
            string filtro = txtSearch.Text.Replace("'", "''"); // evita errores por comillas

            if (string.IsNullOrWhiteSpace(filtro))
            {
                dtPrendas.DefaultView.RowFilter = ""; // muestra todo
                return;
            }

        }




        private void lblPuntos_Click(object sender, EventArgs e)
        {

        }

        private void btnRemoveFromCart_Click(object sender, EventArgs e)
        {
            if (dgvCarrito.SelectedRows.Count > 0)
            {
                // Obtener la fila seleccionada
                int index = dgvCarrito.SelectedRows[0].Index;

                // Removerla del DataGridView
                dgvCarrito.Rows.RemoveAt(index);
            }
        }



        private void button1_Click(object sender, EventArgs e)
        {
            // Validaciones mínimas
            // 1. Validar que se haya seleccionado un ítem en el ComboBox
            if (cmbDetalleDevolucion.SelectedItem == null)
            {
                MessageBox.Show("Selecciona un motivo antes de devolver.", "Atención", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // 2. Obtener el par KeyValuePair<int, string>
            var motivoSeleccionado = (KeyValuePair<int, string>)cmbDetalleDevolucion.SelectedItem;
            int idMotivo = motivoSeleccionado.Key;

            // 3. Validar que el ID del motivo no sea el placeholder (ID = 0)
            if (idMotivo == 0)
            {
                MessageBox.Show("Elige un motivo de la lista.", "Atención", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // El resto de tus validaciones
            if (dgvCarrito == null || dgvCarrito.SelectedRows.Count == 0)
            {
                MessageBox.Show("Selecciona al menos un artículo en el carrito.", "Atención", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // EL CÓDIGO RESTANTE NO CAMBIA, PERO USAMOS EL 'idMotivo' QUE ACABAMOS DE OBTENER.
            // Esta línea se elimina porque ya obtuvimos el ID:
            // int idMotivo = Convert.ToInt32(cmbDetalleDevolucion.SelectedValue); 
            // ^^^^^^ ESTA LÍNEA DEBE ELIMINARSE O COMENTARSE ^^^^^^

            var items = new List<(int IdPrenda, int Cantidad, decimal Precio)>();

            foreach (DataGridViewRow row in dgvCarrito.SelectedRows)
            {
                // ... (Tu lógica de recorrido del DataGridView) ...
                if (row.IsNewRow) continue;
                object vId = row.Cells["ID_Prenda"]?.Value;
                object vCant = row.Cells["Cantidad"]?.Value;
                object vPU = row.Cells["PrecioUnitario"]?.Value;
                if (vId == null || vCant == null || vPU == null) continue;
                if (!int.TryParse(vId.ToString(), out int idPr) ||
                    !int.TryParse(vCant.ToString(), out int cant) ||
                    !decimal.TryParse(vPU.ToString(), System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out decimal pu))
                    continue;
                if (cant <= 0) continue;
                items.Add((idPr, cant, pu));
            }

            if (items.Count == 0)
            {
                MessageBox.Show("No se encontraron artículos válidos seleccionados.", "Atención", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            decimal totalReembolso = items.Sum(i => i.Cantidad * i.Precio);

            var resp = MessageBox.Show($"Confirmar devolución por {totalReembolso:C2}?", "Confirmar devolución", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (resp != DialogResult.Yes) return;

            // --- COMIENZO DE LA TRANSACCIÓN (Aquí usamos el idMotivo) ---
            try
            {
                using (var cn = new SqlConnection(connectionString))
                {
                    cn.Open();
                    using (var tr = cn.BeginTransaction())
                    {
                        try
                        {
                            // ... (Tu código para obtener ID_Cliente, NombreCliente, etc.) ...
                            int idCliente = currentClientId;
                            string nombreCliente;
                            using (var cmd = new SqlCommand("SELECT Nombre FROM CLIENTE WHERE ID_Cliente = @id", cn, tr))
                            {
                                cmd.Parameters.AddWithValue("@id", idCliente);
                                nombreCliente = cmd.ExecuteScalar()?.ToString() ?? "Ana Garcia Ruiz";
                            }

                            int newDevolId;
                            using (var cmd = new SqlCommand("SELECT ISNULL(MAX(ID_Devolucion),0)+1 FROM DEVOLUCION", cn, tr))
                                newDevolId = Convert.ToInt32(cmd.ExecuteScalar());

                            // Insertar en DEVOLUCION
                            using (var cmd = new SqlCommand(
                                "INSERT INTO DEVOLUCION (ID_Devolucion, ID_VentaOriginal, FechaDevolucion, MontoReembolsado) VALUES (@id, @venta, @fecha, @monto)", cn, tr))
                            {
                                cmd.Parameters.AddWithValue("@id", newDevolId);
                                cmd.Parameters.AddWithValue("@venta", DBNull.Value);
                                cmd.Parameters.AddWithValue("@fecha", DateTime.Now);
                                cmd.Parameters.AddWithValue("@monto", totalReembolso);
                                cmd.ExecuteNonQuery();
                            }

                            // Insertar detalles de devolución e inventario
                            foreach (var it in items)
                            {
                                int newDetId;
                                using (var cmd = new SqlCommand("SELECT ISNULL(MAX(ID_DetalleDevolucion),0)+1 FROM DETALLE_DEVOLUCION", cn, tr))
                                    newDetId = Convert.ToInt32(cmd.ExecuteScalar());

                                // DETALLE_DEVOLUCION
                                using (var cmd = new SqlCommand(
                                    "INSERT INTO DETALLE_DEVOLUCION (ID_DetalleDevolucion, ID_Devolucion, ID_Prenda, ID_Motivo, CantidadDevuelta) " +
                                    "VALUES (@iddet, @iddev, @pr, @mot, @cant)", cn, tr))
                                {
                                    cmd.Parameters.AddWithValue("@iddet", newDetId);
                                    cmd.Parameters.AddWithValue("@iddev", newDevolId);
                                    cmd.Parameters.AddWithValue("@pr", it.IdPrenda);
                                   cmd.Parameters.AddWithValue("@mot", idMotivo); // <--- Aquí usamos el ID del ComboBox
                                    cmd.Parameters.AddWithValue("@cant", it.Cantidad);
                                    cmd.ExecuteNonQuery();
                                }

                                // ... (El resto de tu código para Nombre de prenda) ...
                                string nombrePrenda;
                                using (var cmd = new SqlCommand("SELECT Nombre FROM PRENDA WHERE ID_Prenda = @id", cn, tr))
                                {
                                    cmd.Parameters.AddWithValue("@id", it.IdPrenda);
                                    nombrePrenda = cmd.ExecuteScalar()?.ToString() ?? "";
                                }

                                // Obtener la Descripción del Motivo DE LA MEMORIA (es más rápido)
                                string descripcionMotivo = motivoSeleccionado.Value;

                                // ELIMINAMOS ESTAS LÍNEAS YA QUE TENEMOS LA DESCRIPCIÓN EN MEMORIA:
                                // string descripcionMotivo;
                                // using (var cmd = new SqlCommand("SELECT Descripcion FROM MOTIVO WHERE ID_Motivo = @id", cn, tr))
                                // {
                                //     cmd.Parameters.AddWithValue("@id", idMotivo);
                                //     descripcionMotivo = cmd.ExecuteScalar()?.ToString() ?? "";
                                // }

                                // Insertar en DEVOLUCIONES (Tabla histórica/log)
                                using (var cmd = new SqlCommand(
                                    "INSERT INTO DEVOLUCIONES (FechaDevolucion, ID_Cliente, NombreCliente, ID_Prenda, NombrePrenda, CantidadDevuelta, MontoReembolsado, ID_Motivo, DescripcionMotivo) " +
                                    "VALUES (@fecha, @idcli, @nomcli, @idpr, @nompr, @cant, @monto, @idmot, @desc)", cn, tr))
                                {
                                    cmd.Parameters.AddWithValue("@fecha", DateTime.Now);
                                    cmd.Parameters.AddWithValue("@idcli", idCliente);
                                    cmd.Parameters.AddWithValue("@nomcli", nombreCliente);
                                    cmd.Parameters.AddWithValue("@idpr", it.IdPrenda);
                                    cmd.Parameters.AddWithValue("@nompr", nombrePrenda);
                                    cmd.Parameters.AddWithValue("@cant", it.Cantidad);
                                    cmd.Parameters.AddWithValue("@monto", it.Cantidad * it.Precio);
                                    cmd.Parameters.AddWithValue("@idmot", idMotivo);
                                    cmd.Parameters.AddWithValue("@desc", descripcionMotivo); // <--- Usamos la descripción de memoria
                                    cmd.ExecuteNonQuery();
                                }

                                // ... (Tu código para Inventario) ...
                                int idInv = Convert.ToInt32(new SqlCommand(
                                    "SELECT TOP 1 ID_Inventario FROM INVENTARIO WHERE ID_Prenda = @id ORDER BY ID_Inventario", cn, tr)
                                { Parameters = { new SqlParameter("@id", it.IdPrenda) } }.ExecuteScalar() ?? 0);

                                if (idInv > 0)
                                {
                                    new SqlCommand("UPDATE INVENTARIO SET Cantidad = Cantidad + @add WHERE ID_Inventario = @idInv", cn, tr)
                                    { Parameters = { new SqlParameter("@add", it.Cantidad), new SqlParameter("@idInv", idInv) } }.ExecuteNonQuery();

                                    new SqlCommand(
                                        "INSERT INTO MOVIMIENTO_INVENTARIO (ID_MovimientoInventario, ID_Prenda, ID_AlmacenOrigen, ID_AlmacenDestino, FechaHora, Tipo) " +
                                        "VALUES ((SELECT ISNULL(MAX(ID_MovimientoInventario),0)+1 FROM MOVIMIENTO_INVENTARIO), @pr, NULL, (SELECT ID_Almacen FROM INVENTARIO WHERE ID_Inventario = @idInv), @fh, 'Devolucion')",
                                        cn, tr)
                                    { Parameters = { new SqlParameter("@pr", it.IdPrenda), new SqlParameter("@idInv", idInv), new SqlParameter("@fh", DateTime.Now) } }.ExecuteNonQuery();
                                }
                            }

                            tr.Commit();

                            // ... (Tu código para limpiar el carrito y mostrar mensaje final) ...
                            if (dgvCarrito.DataSource is DataTable dt)
                            {
                                foreach (DataGridViewRow row in dgvCarrito.SelectedRows)
                                {
                                    if (row.IsNewRow) continue;
                                    int idPr = Convert.ToInt32(row.Cells["ID_Prenda"].Value);
                                    DataRow[] found = dt.Select($"ID_Prenda = {idPr}");
                                    foreach (var dr in found) dr.Delete();
                                }
                            }
                            else
                            {
                                var sel = dgvCarrito.SelectedRows.Cast<DataGridViewRow>().ToList();
                                foreach (var r in sel) dgvCarrito.Rows.Remove(r);
                            }

                            UpdateCartUI();
                            MessageBox.Show($"Devolución procesada. Total reembolsado: {totalReembolso:C2}", "Devolución", MessageBoxButtons.OK, MessageBoxIcon.Information);
                        }
                        catch
                        {
                            try { tr.Rollback(); } catch { }
                            throw;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error al procesar la devolución: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
        private void CargarMotivosDevolucionSinClase()
        {
            cmbDetalleDevolucion.Items.Clear();

            cmbDetalleDevolucion.DisplayMember = "Value";
            cmbDetalleDevolucion.ValueMember = "Key";

            var motivoInicial = new KeyValuePair<int, string>(0, "--- Seleccione un motivo ---");
            cmbDetalleDevolucion.Items.Add(motivoInicial);

            string connectionString = "Data Source=LIZETH;Initial Catalog=CLOTHINGeRP;Integrated Security=True;TrustServerCertificate=True"; 
            string query = "SELECT ID_Motivo, Descripcion FROM MOTIVO ORDER BY ID_Motivo";

            try
            {
                using (SqlConnection connection = new SqlConnection(connectionString))
                {
                    connection.Open();
                    using (SqlCommand command = new SqlCommand(query, connection))
                    {
                        using (SqlDataReader reader = command.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                int id = reader.GetInt32(reader.GetOrdinal("ID_Motivo"));
                                string descripcion = reader.GetString(reader.GetOrdinal("Descripcion"));

                                // Creamos y añadimos el KeyValuePair
                                var motivo = new KeyValuePair<int, string>(id, descripcion);
                                cmbDetalleDevolucion.Items.Add(motivo);
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error al cargar motivos: {ex.Message}", "Error de Base de Datos", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }

            // 3. Seleccionar el placeholder por defecto
            cmbDetalleDevolucion.SelectedItem = motivoInicial;
        }

        private void dgvCarrito_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {

        }

        private void cmbDetalleDevolucion_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (cmbDetalleDevolucion.SelectedItem != null)
            {
                // 2. Haz un 'cast' para obtener el KeyValuePair completo
                var motivoSeleccionado = (KeyValuePair<int, string>)cmbDetalleDevolucion.SelectedItem;

                int idMotivo = motivoSeleccionado.Key;         // El ID numérico
                string descripcionMotivo = motivoSeleccionado.Value; // La descripción visible

                // 3. Verifica que no sea el placeholder inicial (Key = 0)
                if (idMotivo > 0)
                {
                    // Ahora puedes usar estas variables. Por ejemplo, para guardar el ID.
                    MessageBox.Show($"Motivo Seleccionado: ID = {idMotivo}, Descripción = {descripcionMotivo}");



                }
            }
        }

        private void dgvPrendas_CellContentClick_1(object sender, DataGridViewCellEventArgs e)
        {

        }

        private void cmbGenero_SelectedIndexChanged(object sender, EventArgs e)
        {

        }

    }

}



    


    



