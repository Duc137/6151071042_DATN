using System.Security.Cryptography;
using System.Text;

namespace ParkingSystem.Helpers
{
    public static class HashHelper
    {
        /// <summary>
        /// Trả về chuỗi hash SHA256 dạng hex cho chuỗi truyền vào.
        /// </summary>
        public static string Hash(string input)
        {
            if (string.IsNullOrEmpty(input)) return "";
            using (var sha256 = SHA256.Create())
            {
                var bytes = Encoding.UTF8.GetBytes(input);
                var hashBytes = sha256.ComputeHash(bytes);
                var sb = new StringBuilder();
                foreach (var b in hashBytes)
                    sb.Append(b.ToString("x2"));
                return sb.ToString();
            }
        }
    }
}
