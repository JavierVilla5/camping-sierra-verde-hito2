using System;
using System.Collections.Generic;

namespace CampingSierraVerde.Modelo
{
    /// <summary>Cabaña de madera con equipamiento y galería de fotos (RF-10).</summary>
    public class Bungalow : Alojamiento
    {
        public List<string> Equipamiento { get; set; } = new List<string>();
        public string Descripcion { get; set; }

        /// <summary>Fotos como direcciones absolutas de recurso (pack://application:,,,/…).</summary>
        public List<Uri> Fotos { get; set; } = new List<Uri>();

        public override string Tipo
        {
            get { return "Bungalow"; }
        }

        public string EquipamientoTexto
        {
            get { return string.Join(", ", Equipamiento); }
        }
    }
}
