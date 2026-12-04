using System;
using System.Collections.Generic;
using System.Linq;

namespace CampingSierraVerde.Modelo
{
    /// <summary>
    /// Todos los datos de la aplicación en memoria (no hay persistencia). Se cargan una vez de los XML
    /// de prueba al arrancar y se pasan a la ventana principal y a las páginas por el constructor
    /// (técnica de la sesión 4). Las altas, bajas y modificaciones actúan sobre estas listas.
    /// </summary>
    public class DatosCamping
    {
        public List<Usuario> Usuarios { get; } = new List<Usuario>();
        public List<Alojamiento> Alojamientos { get; } = new List<Alojamiento>();
        public List<Tarifa> Tarifas { get; } = new List<Tarifa>();
        public List<Reserva> Reservas { get; } = new List<Reserva>();
        public List<Monitor> Monitores { get; } = new List<Monitor>();
        public List<Actividad> Actividades { get; } = new List<Actividad>();

        /// <summary>
        /// Día de referencia de los datos de prueba (las fechas del XML son relativas a este día).
        /// </summary>
        public DateTime Hoy { get; set; } = DateTime.Today;

        /// <summary>Carga los datos de prueba de los XML incluidos como recurso.</summary>
        public static DatosCamping Cargar()
        {
            return CargadorDatos.CargarTodo();
        }

        // ===== Consultas =====

        public Alojamiento BuscarAlojamiento(string codigo)
        {
            return Alojamientos.FirstOrDefault(a => a.Codigo == codigo);
        }

        public Monitor BuscarMonitor(string codigo)
        {
            return Monitores.FirstOrDefault(m => m.Codigo == codigo);
        }

        public List<Reserva> LlegadasDel(DateTime dia)
        {
            return Reservas.Where(r => r.FechaEntrada.Date == dia.Date && r.Estado != EstadoReserva.Cancelada).ToList();
        }

        public List<Reserva> SalidasDel(DateTime dia)
        {
            return Reservas.Where(r => r.FechaSalida.Date == dia.Date && r.Estado != EstadoReserva.Cancelada).ToList();
        }

        public List<Actividad> ActividadesDe(Monitor monitor)
        {
            return Actividades.Where(a => a.Monitores.Contains(monitor)).ToList();
        }

        // ===== Reglas de negocio =====

        /// <summary>
        /// Temporada de una fecha: alta en julio y agosto, media de abril a junio y en septiembre,
        /// baja de octubre a marzo.
        /// </summary>
        public static Temporada TemporadaDe(DateTime fecha)
        {
            int mes = fecha.Month;
            if (mes == 7 || mes == 8) return Temporada.Alta;
            if (mes >= 4 && mes <= 6) return Temporada.Media;
            if (mes == 9) return Temporada.Media;
            return Temporada.Baja;
        }

        /// <summary>Precio por noche de una categoría en una temporada (null si no hay tarifa).</summary>
        public decimal? PrecioNoche(string categoria, Temporada temporada)
        {
            Tarifa tarifa = Tarifas.FirstOrDefault(t => t.Categoria == categoria && t.Temporada == temporada);
            if (tarifa == null) return null;
            return tarifa.PrecioNoche;
        }

        /// <summary>
        /// RF-21: importe estimado de una estancia. Cada noche se cobra con la tarifa de la temporada
        /// en que cae (null si falta alguna tarifa).
        /// </summary>
        public decimal? ImporteEstimado(Alojamiento alojamiento, DateTime entrada, DateTime salida)
        {
            if (alojamiento == null) return null;
            decimal total = 0;
            for (DateTime noche = entrada.Date; noche < salida.Date; noche = noche.AddDays(1))
            {
                decimal? precio = PrecioNoche(alojamiento.Categoria, TemporadaDe(noche));
                if (precio == null) return null;
                total += precio.Value;
            }
            return total;
        }

        public decimal? ImporteEstimado(Reserva reserva)
        {
            return ImporteEstimado(reserva.Alojamiento, reserva.FechaEntrada, reserva.FechaSalida);
        }

        /// <summary>
        /// RF-14 y RF-17: indica si ya hay una reserva no cancelada del alojamiento que se solape con
        /// las fechas pedidas. El día de salida de una reserva puede ser el de entrada de la siguiente.
        /// Se puede ignorar una reserva (la que se está modificando).
        /// </summary>
        public bool HaySolape(Alojamiento alojamiento, DateTime entrada, DateTime salida, Reserva ignorar)
        {
            return Reservas.Any(r =>
                r != ignorar &&
                r.Alojamiento == alojamiento &&
                r.Estado != EstadoReserva.Cancelada &&
                entrada.Date < r.FechaSalida.Date &&
                r.FechaEntrada.Date < salida.Date);
        }
    }
}
