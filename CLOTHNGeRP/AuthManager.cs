using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;

namespace CLOTHNGeRP
{
    internal class AuthManager
    {
        // El campo para guardar la cadena.
        private readonly string connectionString;

        // Constructor que REQUIERE el argumento 'connectionString'.
        public AuthManager(string connectionString)
        {
            // La corrección: Usamos 'this.' para asignar el valor al campo de la clase.
            this.connectionString = connectionString ?? throw new ArgumentNullException(nameof(connectionString));
        }

        public bool AuthenticateUser(string email, string password, out int empleadoId)
        {
            empleadoId = -1;

            // Validar parámetros
            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrEmpty(password))
                return false;

            string storedHashHex = null;

            // Conexión a SQL Server
            using (var conn = new SqlConnection(connectionString))
            using (var cmd = conn.CreateCommand())
            {
                // Consulta para obtener ID_Empleado y ContraseñaHash
                cmd.CommandText = "SELECT ID_Empleado, ContraseñaHash FROM EMPLEADO WHERE Email = @email";
                cmd.Parameters.Add(new SqlParameter("@email", SqlDbType.NVarChar, 200) { Value = email.Trim() });

                conn.Open();

                using (var reader = cmd.ExecuteReader())
                {
                    if (!reader.Read())
                    {
                        // Email no encontrado
                        return false;
                    }

                    // Leer ID_Empleado
                    empleadoId = reader.GetInt32(reader.GetOrdinal("ID_Empleado"));

                    // Leer ContraseñaHash
                    int ord = reader.GetOrdinal("ContraseñaHash");
                    if (!reader.IsDBNull(ord))
                        storedHashHex = reader.GetString(ord);
                }
            }

            // No hay hash almacenado
            if (string.IsNullOrEmpty(storedHashHex))
                return false;

            // Calcular hash SHA-256 del password ingresado
            string computedHex = ComputeSHA256Hex(password);

            // Comparación en tiempo constante para evitar ataques de timing
            return AreEqualConstantTime(computedHex, storedHashHex);
        }

        public bool AuthenticateClient(string email, string password, out int clienteId)
        {
            clienteId = -1;
            if (string.IsNullOrWhiteSpace(email) || password == null) return false;

            string storedHashHex = null;

            using (var conn = new SqlConnection(connectionString))
            using (var cmd = conn.CreateCommand())
            {
                // <-- columna corregida a PasswordHash
                cmd.CommandText = "SELECT ID_Cliente, PasswordHash FROM CLIENTE WHERE Email = @email";
                cmd.Parameters.Add(new SqlParameter("@email", SqlDbType.NVarChar, 200) { Value = email.Trim() });

                conn.Open();

                // Ejecutamos en modo SingleRow para eficiencia
                using (var reader = cmd.ExecuteReader(CommandBehavior.SingleRow))
                {
                    if (!reader.Read()) return false;

                    clienteId = reader.GetInt32(reader.GetOrdinal("ID_Cliente"));

                    int ord = reader.GetOrdinal("PasswordHash");
                    if (!reader.IsDBNull(ord))
                        storedHashHex = reader.GetString(ord);
                }
            }

            if (string.IsNullOrEmpty(storedHashHex)) return false;

            string computedHex = ComputeSHA256Hex(password);

            // Asumo que tienes AreEqualConstantTime definido en la clase (para comparación en tiempo constante)
            return AreEqualConstantTime(computedHex, storedHashHex);
        }

        private static string ComputeSHA256Hex(string input)
        {
            if (input == null) input = string.Empty;
            using (var sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(input));
                var sb = new StringBuilder(hash.Length * 2);
                foreach (byte b in hash) sb.AppendFormat("{0:x2}", b); // hex lowercase
                return sb.ToString();
            }
        }


        private static bool AreEqualConstantTime(string a, string b)
        {
            if (a == null || b == null) return false;
            if (a.Length != b.Length) return false;
            int diff = 0;
            for (int i = 0; i < a.Length; i++) diff |= a[i] ^ b[i];
            return diff == 0;
        }
    }
}