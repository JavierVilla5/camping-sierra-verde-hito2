namespace CampingSierraVerde.Modelo
{
    /// <summary>Estado de un alojamiento (código de color del Hito 1: verde, gris, naranja, amarillo).</summary>
    public enum EstadoAlojamiento { Libre, Ocupado, EnReparacion, PendienteLimpieza }

    /// <summary>Estado de una reserva.</summary>
    public enum EstadoReserva { Confirmada, PendienteDePago, EnCurso, Finalizada, Cancelada }

    /// <summary>Temporada de las tarifas.</summary>
    public enum Temporada { Baja, Media, Alta }

    /// <summary>Destinatarios de una actividad.</summary>
    public enum Destinatarios { Adultos, Ninos, Todos }

    /// <summary>
    /// Textos en español de las enumeraciones, para mostrarlos en la interfaz
    /// (por ejemplo «En reparación» en lugar de «EnReparacion»).
    /// </summary>
    public static class TextosEnumeraciones
    {
        public static string ATexto(this EstadoAlojamiento estado)
        {
            switch (estado)
            {
                case EstadoAlojamiento.Libre: return "Libre";
                case EstadoAlojamiento.Ocupado: return "Ocupado";
                case EstadoAlojamiento.EnReparacion: return "En reparación";
                case EstadoAlojamiento.PendienteLimpieza: return "Pendiente de limpieza";
                default: return estado.ToString();
            }
        }

        public static string ATexto(this EstadoReserva estado)
        {
            switch (estado)
            {
                case EstadoReserva.Confirmada: return "Confirmada";
                case EstadoReserva.PendienteDePago: return "Pendiente de pago";
                case EstadoReserva.EnCurso: return "En curso";
                case EstadoReserva.Finalizada: return "Finalizada";
                case EstadoReserva.Cancelada: return "Cancelada";
                default: return estado.ToString();
            }
        }

        public static string ATexto(this Temporada temporada)
        {
            switch (temporada)
            {
                case Temporada.Baja: return "Baja";
                case Temporada.Media: return "Media";
                case Temporada.Alta: return "Alta";
                default: return temporada.ToString();
            }
        }

        public static string ATexto(this Destinatarios destinatarios)
        {
            switch (destinatarios)
            {
                case Destinatarios.Adultos: return "Adultos";
                case Destinatarios.Ninos: return "Niños";
                case Destinatarios.Todos: return "Todos";
                default: return destinatarios.ToString();
            }
        }
    }
}
