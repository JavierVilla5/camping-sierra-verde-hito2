namespace CampingSierraVerde.Modelo
{
    /// <summary>
    /// Base común de parcelas y bungalows. Los precios no se guardan aquí: salen de las tarifas
    /// según la categoría y la temporada (<see cref="DatosCamping.PrecioNoche"/>).
    /// </summary>
    public abstract class Alojamiento
    {
        /// <summary>Código corto, por ejemplo P07 o B2.</summary>
        public string Codigo { get; set; }

        public string Categoria { get; set; }
        public EstadoAlojamiento Estado { get; set; }

        /// <summary>Tamaño en metros cuadrados.</summary>
        public int Tamanio { get; set; }

        public string Ubicacion { get; set; }
        public int CapacidadMaxima { get; set; }

        /// <summary>Estancia mínima en noches (0 = sin mínimo).</summary>
        public int EstanciaMinima { get; set; }

        /// <summary>Notas libres (por ejemplo, «Toma de luz averiada desde ayer»).</summary>
        public string Observaciones { get; set; }

        /// <summary>«Parcela» o «Bungalow».</summary>
        public abstract string Tipo { get; }

        /// <summary>Nombre para mostrar, por ejemplo «Bungalow B2» o «Parcela P07».</summary>
        public string Nombre
        {
            get { return Tipo + " " + Codigo; }
        }

        public string EstadoTexto
        {
            get { return Estado.ATexto(); }
        }
    }
}
