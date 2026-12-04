using System.Collections.Generic;
using System.Windows;
using CampingSierraVerde.Modelo;
using CampingSierraVerde.Ventanas;

namespace CampingSierraVerde.Paginas
{
    /// <summary>
    /// Acciones sobre una reserva que se hacen igual desde el Inicio y desde Reservas
    /// (check-in, check-out y cancelar), para que se comporten y pregunten lo mismo en las dos pantallas
    /// (consistencia, RNF-01). Cada una pide confirmación y devuelve si se ha hecho.
    /// </summary>
    public static class AccionesReserva
    {
        public static bool PuedeHacerCheckIn(Reserva r, DatosCamping datos)
        {
            return r != null && (r.Estado == EstadoReserva.Confirmada || r.Estado == EstadoReserva.PendienteDePago)
                   && r.FechaEntrada.Date <= datos.Hoy.Date;
        }

        public static bool PuedeHacerCheckOut(Reserva r)
        {
            return r != null && r.Estado == EstadoReserva.EnCurso;
        }

        public static bool PuedeCancelar(Reserva r)
        {
            return r != null && (r.Estado == EstadoReserva.Confirmada || r.Estado == EstadoReserva.PendienteDePago);
        }

        /// <summary>Check-in (RF-20): avisa si el alojamiento no está listo o falta el pago.</summary>
        public static bool RegistrarLlegada(Reserva r)
        {
            var problemas = new List<string>();
            if (r.Alojamiento.Estado == EstadoAlojamiento.PendienteLimpieza)
                problemas.Add(r.AlojamientoNombre + " está pendiente de limpieza.");
            else if (r.Alojamiento.Estado == EstadoAlojamiento.EnReparacion)
                problemas.Add(r.AlojamientoNombre + " está en reparación.");
            if (r.Estado == EstadoReserva.PendienteDePago)
                problemas.Add("La reserva tiene el pago pendiente.");

            // Si hay algún problema, la opción por defecto es «Volver» (prevención de errores)
            bool hayProblemas = problemas.Count > 0;
            if (!VentanaDialogo.Preguntar("Registrar llegada (check-in)",
                    hayProblemas ? TipoDialogo.Aviso : TipoDialogo.Pregunta,
                    "¿Registrar la llegada de " + r.Titular + " a " + r.AlojamientoNombre + "?",
                    hayProblemas ? string.Join("\n", problemas) : "La reserva pasará a «En curso» y el alojamiento a «Ocupado».",
                    "Volver", "Registrar llegada", VentanaDialogo.IconoAceptar, !hayProblemas))
                return false;

            r.Estado = EstadoReserva.EnCurso;
            r.Alojamiento.Estado = EstadoAlojamiento.Ocupado;
            return true;
        }

        /// <summary>Check-out (RF-20): la reserva termina y el alojamiento queda pendiente de limpieza.</summary>
        public static bool RegistrarSalida(Reserva r, DatosCamping datos)
        {
            string detalle = "El alojamiento quedará pendiente de limpieza.";
            bool antes = r.FechaSalida.Date > datos.Hoy.Date;
            if (antes)
                detalle = "La salida estaba prevista para el " + r.FechaSalida.ToString("dd/MM/yyyy") +
                          ": se marchan antes de tiempo.\n" + detalle;

            if (!VentanaDialogo.Preguntar("Registrar salida (check-out)", antes ? TipoDialogo.Aviso : TipoDialogo.Pregunta,
                    "¿Registrar la salida de " + r.Titular + " de " + r.AlojamientoNombre + "?", detalle,
                    "Volver", "Registrar salida", VentanaDialogo.IconoAceptar, !antes))
                return false;

            r.Estado = EstadoReserva.Finalizada;
            r.Alojamiento.Estado = EstadoAlojamiento.PendienteLimpieza;
            return true;
        }

        /// <summary>Cancelar (RF-16): confirmación del boceto 09, con «Volver» por defecto y el mismo verbo.</summary>
        public static bool Cancelar(Reserva r)
        {
            string mensaje = "¿Seguro que quieres cancelar la reserva " + r.Codigo + " de " + r.Titular + " (" +
                             r.FechaEntrada.ToString("dd/MM") + " – " + r.FechaSalida.ToString("dd/MM/yyyy") + ", " +
                             r.AlojamientoNombre + ")? Las fechas quedarán libres para otros clientes.";
            if (!VentanaDialogo.ConfirmarPeligro("Cancelar reserva", mensaje, "Cancelar reserva")) return false;

            r.Estado = EstadoReserva.Cancelada;
            return true;
        }
    }
}
