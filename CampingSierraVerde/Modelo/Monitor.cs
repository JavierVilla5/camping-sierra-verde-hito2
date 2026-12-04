using System;
using System.Collections.Generic;

// Nota: este archivo no debe importar System.Threading, que también tiene una clase Monitor.
namespace CampingSierraVerde.Modelo
{
    /// <summary>Monitor o guía contratado para la temporada de verano (RF-22).</summary>
    public class Monitor
    {
        /// <summary>Clave corta (M01…) que usan las actividades para referirse al monitor.</summary>
        public string Codigo { get; set; }

        public string Nombre { get; set; }
        public string Apellidos { get; set; }

        /// <summary>Foto como dirección absoluta de recurso (pack://application:,,,/…).</summary>
        public Uri Foto { get; set; }

        public List<string> Telefonos { get; set; } = new List<string>();
        public List<string> Correos { get; set; } = new List<string>();
        public List<string> Idiomas { get; set; } = new List<string>();
        public string Formacion { get; set; }

        /// <summary>Restricción de disponibilidad: días de la semana en que puede trabajar.</summary>
        public List<string> DiasDisponibles { get; set; } = new List<string>();

        public string NombreCompleto
        {
            get { return Nombre + " " + Apellidos; }
        }

        public string IdiomasTexto
        {
            get { return string.Join(", ", Idiomas); }
        }

        public string TelefonosTexto
        {
            get { return string.Join(" · ", Telefonos); }
        }

        public string CorreosTexto
        {
            get { return string.Join(" · ", Correos); }
        }

        public string DiasDisponiblesTexto
        {
            get { return string.Join(", ", DiasDisponibles); }
        }

        /// <summary>Días de la semana en orden, como se guardan en <see cref="DiasDisponibles"/>.</summary>
        public static readonly string[] DiasSemana =
            { "Lunes", "Martes", "Miércoles", "Jueves", "Viernes", "Sábado", "Domingo" };

        private static readonly string[] Iniciales = { "L", "M", "X", "J", "V", "S", "D" };

        /// <summary>Días en forma compacta para la tabla del boceto 07: «Todos», «L–V» o «L M X V».</summary>
        public string DiasAbreviados
        {
            get
            {
                if (DiasDisponibles.Count == 7) return "Todos";
                var letras = new List<string>();
                for (int i = 0; i < DiasSemana.Length; i++)
                    if (DiasDisponibles.Contains(DiasSemana[i])) letras.Add(Iniciales[i]);
                string texto = string.Join(" ", letras);
                return texto == "L M X J V" ? "L–V" : texto;
            }
        }

        /// <summary>Idiomas en forma compacta para la tabla del boceto 07: «ES · EN · FR».</summary>
        public string IdiomasAbreviados
        {
            get
            {
                var codigos = new List<string>();
                foreach (string idioma in Idiomas)
                {
                    switch (idioma)
                    {
                        case "Español": codigos.Add("ES"); break;
                        case "Inglés": codigos.Add("EN"); break;
                        case "Francés": codigos.Add("FR"); break;
                        case "Alemán": codigos.Add("DE"); break;
                        case "Italiano": codigos.Add("IT"); break;
                        case "Portugués": codigos.Add("PT"); break;
                        default:
                            codigos.Add(idioma.Length >= 2 ? idioma.Substring(0, 2).ToUpper() : idioma);
                            break;
                    }
                }
                return string.Join(" · ", codigos);
            }
        }

        public bool DisponibleEl(string dia)
        {
            return DiasDisponibles.Contains(dia);
        }
    }
}
