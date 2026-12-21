using System.Text.RegularExpressions;

namespace BLL
{
    /// <summary>
    /// Validaciones centralizadas con expresiones regulares.
    /// Las usan ClienteBLL, VehiculoBLL, UsuarioBLL y la importación XML,
    /// así todas las capas aplican exactamente las mismas reglas.
    /// </summary>
    public static class Validador
    {
        // DNI: solo dígitos, 7 u 8 (ej. 30111222).
        private static readonly Regex DniRegex =
            new Regex(@"^\d{7,8}$", RegexOptions.Compiled);

        // Nombre / apellido: letras (con tildes y ñ), espacios, apóstrofe, guion y punto. 2 a 50 caracteres.
        private static readonly Regex NombreRegex =
            new Regex(@"^\p{L}[\p{L}\s'\-\.]{1,49}$", RegexOptions.Compiled);

        // Teléfono: opcional "+" inicial, dígitos que pueden ir separados por espacios o guiones. 8 a 15 dígitos.
        private static readonly Regex TelefonoRegex =
            new Regex(@"^\+?\d(?:[\s\-]?\d){7,14}$", RegexOptions.Compiled);

        // Patente argentina: formato viejo (ABC123) o Mercosur (AB123CD).
        private static readonly Regex PatenteRegex =
            new Regex(@"^([A-Za-z]{3}\d{3}|[A-Za-z]{2}\d{3}[A-Za-z]{2})$", RegexOptions.Compiled);

        // Email simple: algo@dominio.ext
        private static readonly Regex EmailRegex =
            new Regex(@"^[^@\s]+@[^@\s]+\.[^@\s]+$", RegexOptions.Compiled);

        // CUIT: once dígitos ASCII, con guiones completos opcionales.
        private static readonly Regex CuitRegex =
            new Regex(@"\A(?:[0-9]{11}|[0-9]{2}-[0-9]{8}-[0-9])\z", RegexOptions.Compiled);

        public static bool EsCuit(string s)
        {
            if (s == null || !CuitRegex.IsMatch(s.Trim())) return false;
            string digitos = s.Trim().Replace("-", "");
            // La estructura se valida por Regex y el dígito verificador por módulo 11.
            int[] pesos = { 5, 4, 3, 2, 7, 6, 5, 4, 3, 2 };
            int suma = 0;
            for (int i = 0; i < pesos.Length; i++) suma += (digitos[i] - '0') * pesos[i];
            int verificador = 11 - suma % 11;
            if (verificador == 11) verificador = 0;
            if (verificador == 10) return false;
            return verificador == digitos[10] - '0' && digitos != "00000000000";
        }

        public static bool EsDni(string s) { return s != null && DniRegex.IsMatch(s.Trim()); }
        public static bool EsNombre(string s) { return s != null && NombreRegex.IsMatch(s.Trim()); }
        public static bool EsTelefono(string s) { return s != null && TelefonoRegex.IsMatch(s.Trim()); }
        public static bool EsPatente(string s) { return s != null && PatenteRegex.IsMatch(s.Trim()); }
        public static bool EsEmail(string s) { return s != null && EmailRegex.IsMatch(s.Trim()); }

        /// <summary>
        /// Valida los datos de un cliente. Devuelve null si está todo bien,
        /// o el mensaje del primer problema encontrado. El teléfono es opcional.
        /// </summary>
        public static string ValidarCliente(CarWash.BE.Cliente c)
        {
            if (c == null) return "Cliente vacío.";
            if (!EsDni(c.DNI)) return "El DNI debe tener 7 u 8 dígitos (solo números).";
            if (!EsNombre(c.Nombre)) return "El nombre solo puede tener letras, espacios, apóstrofe o guion (2 a 50 caracteres).";
            if (!EsNombre(c.Apellido)) return "El apellido solo puede tener letras, espacios, apóstrofe o guion (2 a 50 caracteres).";
            if (!string.IsNullOrWhiteSpace(c.Telefono) && !EsTelefono(c.Telefono))
                return "El teléfono no es válido (8 a 15 dígitos, puede llevar + inicial, espacios o guiones).";
            return null;
        }
    }
}
