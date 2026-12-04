namespace CampingSierraVerde.Modelo
{
    /// <summary>Precio por noche de una categoría de alojamiento en una temporada (RF-11).</summary>
    public class Tarifa
    {
        public string Categoria { get; set; }
        public Temporada Temporada { get; set; }
        public decimal PrecioNoche { get; set; }
    }
}
