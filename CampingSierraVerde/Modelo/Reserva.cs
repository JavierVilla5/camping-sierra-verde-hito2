using System;

namespace CampingSierraVerde.Modelo
{
    /// <summary>Reserva de un alojamiento (RF-15).</summary>
    public class Reserva
    {
        /// <summary>Código con el formato R-0143.</summary>
        public string Codigo { get; set; }

        public Alojamiento Alojamiento { get; set; }
        public DateTime FechaEntrada { get; set; }
        public DateTime FechaSalida { get; set; }

        /// <summary>Nombre de la persona que hace la reserva.</summary>
        public string Titular { get; set; }

        public string Telefonos { get; set; }

        /// <summary>Opcional: cadena vacía si no hay e-mail.</summary>
        public string Email { get; set; }

        public int Ocupantes { get; set; }
        public string Solicitudes { get; set; }

        /// <summary>Horas estimadas, con el formato HH:mm.</summary>
        public string HoraLlegada { get; set; }
        public string HoraSalida { get; set; }

        public EstadoReserva Estado { get; set; }

        public int Noches
        {
            get { return (FechaSalida.Date - FechaEntrada.Date).Days; }
        }

        public string EstadoTexto
        {
            get { return Estado.ATexto(); }
        }

        public string AlojamientoNombre
        {
            get { return Alojamiento == null ? "" : Alojamiento.Nombre; }
        }
    }
}
