using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;

namespace CLOTHNGeRP
{
    internal class Password
    {

        public static string HashPassword(string password)
        {
            using (SHA256 sha256Hash = SHA256.Create())
            {
                // Convertir la cadena de entrada a bytes
                byte[] bytes = sha256Hash.ComputeHash(Encoding.UTF8.GetBytes(password));

                // Convertir el array de bytes a una cadena hexadecimal
                StringBuilder builder = new StringBuilder();
                for (int i = 0; i < bytes.Length; i++)
                {
                    builder.Append(bytes[i].ToString("x2"));
                }
                return builder.ToString();
            }
        }


        public static bool VerifyPassword(string password, string storedHash)
        {
            // Genera el hash de la contraseña que acaba de ingresar el usuario.
            string newHash = HashPassword(password);

            // Compara el nuevo hash con el hash que se extrajo de la base de datos.
            return newHash.Equals(storedHash, StringComparison.OrdinalIgnoreCase);
        }

    }
}
