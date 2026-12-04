using System.Collections.Generic;
using System.Linq;

namespace CampingSierraVerde.Modelo
{
    /// <summary>Actividad organizada en el camping durante el verano (RF-26).</summary>
    public class Actividad
    {
        public string Nombre { get; set; }
        public List<Monitor> Monitores { get; set; } = new List<Monitor>();
        public List<string> Dias { get; set; } = new List<string>();

        /// <summary>Horas con el formato HH:mm.</summary>
        public string HoraInicio { get; set; }
        public string HoraFin { get; set; }

        public int CupoMinimo { get; set; }
        public int CupoMaximo { get; set; }
        public int Inscritos { get; set; }
        public Destinatarios Destinatarios { get; set; }

        /// <summary>Precios en euros.</summary>
        public decimal PrecioHora { get; set; }
        public decimal PrecioMes { get; set; }

        public string Zona { get; set; }
        public string Descripcion { get; set; }
        public string Material { get; set; }

        public string MonitoresTexto
        {
            get { return string.Join(", ", Monitores.Select(m => m.NombreCompleto)); }
        }

        public string DiasTexto
        {
            get { return string.Join(", ", Dias); }
        }

        public string HorarioTexto
        {
            get { return HoraInicio + " – " + HoraFin; }
        }

        public string DestinatariosTexto
        {
            get { return Destinatarios.ATexto(); }
        }

        /// <summary>Texto para la barra de progreso, por ejemplo «2 / 12».</summary>
        public string InscritosTexto
        {
            get { return Inscritos + " / " + CupoMaximo; }
        }

        /// <summary>RF-29: false cuando los inscritos no llegan al cupo mínimo (aviso amarillo).</summary>
        public bool CupoMinimoAlcanzado
        {
            get { return Inscritos >= CupoMinimo; }
        }

        public int PlazasLibres
        {
            get { return CupoMaximo - Inscritos; }
        }
    }
}
