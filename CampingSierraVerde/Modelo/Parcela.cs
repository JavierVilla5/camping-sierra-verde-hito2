using System.Collections.Generic;

namespace CampingSierraVerde.Modelo
{
    /// <summary>Parcela para tienda, caravana o autocaravana (RF-09).</summary>
    public class Parcela : Alojamiento
    {
        public bool Agua { get; set; }
        public bool Luz { get; set; }
        public bool Desague { get; set; }
        public bool Setos { get; set; }
        public bool Sombra { get; set; }

        public override string Tipo
        {
            get { return "Parcela"; }
        }

        /// <summary>Servicios con los que cuenta, por ejemplo «Agua, Luz, Sombra».</summary>
        public string ServiciosTexto
        {
            get
            {
                var servicios = new List<string>();
                if (Agua) servicios.Add("Agua");
                if (Luz) servicios.Add("Luz");
                if (Desague) servicios.Add("Desagüe");
                if (Setos) servicios.Add("Setos");
                if (Sombra) servicios.Add("Sombra");
                return servicios.Count == 0 ? "Sin servicios" : string.Join(", ", servicios);
            }
        }
    }
}
