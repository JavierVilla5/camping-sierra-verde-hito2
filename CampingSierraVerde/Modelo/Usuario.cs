using System;

namespace CampingSierraVerde.Modelo
{
    /// <summary>
    /// Persona encargada de la gestión del camping (único rol de la aplicación).
    /// </summary>
    public class Usuario
    {
        public string Login { get; set; }
        public string Contrasena { get; set; }
        public string Nombre { get; set; }
        public string Apellidos { get; set; }
        public Uri Foto { get; set; }

        /// <summary>Fecha del último acceso anterior a la sesión actual.</summary>
        public DateTime UltimoAcceso { get; set; }

        public string NombreCompleto
        {
            get { return Nombre + " " + Apellidos; }
        }
    }
}
