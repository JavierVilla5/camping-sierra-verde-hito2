using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using CampingSierraVerde.Modelo;
using CampingSierraVerde.Ventanas;

namespace CampingSierraVerde.Paginas
{
    /// <summary>Un aviso del panel de Inicio: icono y color según su tipo, título y detalle.</summary>
    public class AvisoInicio
    {
        public string Icono { get; set; }
        public Brush Fondo { get; set; }
        public Brush ColorIcono { get; set; }
        public string Titulo { get; set; }
        public string Detalle { get; set; }
        public string Ayuda { get; set; }
    }

    /// <summary>
    /// Panel principal (boceto 02): resumen del día, próximas llegadas, avisos y acciones rápidas.
    /// Requisito: RF-07. «Registrar llegada» adelanta el check-in (RF-20) de forma sencilla.
    /// Los datos se recalculan cada vez que se vuelve a la página, porque otras secciones los cambian.
    /// </summary>
    public partial class PaginaInicio : Page
    {
        private const int SeccionAlojamientos = 1;
        private const int SeccionReservas = 2;
        private const int SeccionMonitores = 3;
        private const int SeccionActividades = 4;

        private readonly DatosCamping datos;
        private readonly Usuario usuario;
        private readonly CultureInfo espanol = CultureInfo.GetCultureInfo("es-ES");

        public PaginaInicio(DatosCamping d, Usuario u)
        {
            InitializeComponent();
            datos = d;
            usuario = u;
            Actualizar();
        }

        private MainWindow Principal
        {
            get { return Window.GetWindow(this) as MainWindow; }
        }

        private void Avisar(string mensaje)
        {
            if (Principal != null) Principal.MostrarEstado(mensaje);
        }

        private void Page_Loaded(object sender, RoutedEventArgs e)
        {
            Actualizar();
        }

        /// <summary>Nombre del día de la semana de una fecha, como se guarda en los datos («Lunes»…).</summary>
        private static string DiaSemana(DateTime fecha)
        {
            return Monitor.DiasSemana[((int)fecha.DayOfWeek + 6) % 7];   // DayOfWeek empieza en domingo
        }

        // =====================================================================
        // Resumen del día (RF-07)
        // =====================================================================

        private void Actualizar()
        {
            DateTime hoy = datos.Hoy;

            int hora = DateTime.Now.Hour;
            string saludo = hora < 14 ? "Buenos días" : hora < 21 ? "Buenas tardes" : "Buenas noches";
            lblSaludo.Text = saludo + ", " + usuario.Nombre;
            lblFecha.Text = "Resumen del día · " + hoy.ToString("dddd, d 'de' MMMM 'de' yyyy", espanol) +
                            " · Temporada " + DatosCamping.TemporadaDe(hoy).ATexto().ToLower();

            // Llegadas y salidas
            List<Reserva> llegadas = datos.LlegadasDel(hoy).OrderBy(r => r.HoraLlegada).ToList();
            List<Reserva> salidas = datos.SalidasDel(hoy);
            int pendientesLlegar = llegadas.Count(r => r.Estado != EstadoReserva.EnCurso);
            tarLlegadas.Mostrar(llegadas.Count.ToString(),
                pendientesLlegar == 0 ? "Todas registradas" : pendientesLlegar + " por llegar", null);
            tarSalidas.Mostrar(salidas.Count.ToString(), null, null);

            // Ocupación: alojamientos con una reserva que incluye la noche de hoy
            int ocupados = datos.Reservas
                .Where(r => r.Estado != EstadoReserva.Cancelada && r.FechaEntrada.Date <= hoy && r.FechaSalida.Date > hoy)
                .Select(r => r.Alojamiento)
                .Distinct()
                .Count();
            int total = datos.Alojamientos.Count;
            double porcentaje = total == 0 ? 0 : 100.0 * ocupados / total;
            tarOcupacion.Mostrar(Math.Round(porcentaje) + " %", ocupados + " de " + total + " alojamientos", porcentaje);

            // Actividades de hoy
            string diaHoy = DiaSemana(hoy);
            List<Actividad> actividadesHoy = datos.Actividades.Where(a => a.Dias.Contains(diaHoy)).ToList();
            tarActividades.Mostrar(actividadesHoy.Count.ToString(),
                actividadesHoy.Count == 0 ? "Ninguna hoy" : string.Join(", ", actividadesHoy.Select(a => a.Nombre)), null);

            // Próximas llegadas (se conserva la selección)
            Reserva seleccionada = dgLlegadas.SelectedItem as Reserva;
            dgLlegadas.ItemsSource = llegadas;
            dgLlegadas.Items.Refresh();
            if (seleccionada != null && llegadas.Contains(seleccionada)) dgLlegadas.SelectedItem = seleccionada;
            else
            {
                Reserva primera = llegadas.FirstOrDefault(r => r.Estado != EstadoReserva.EnCurso);
                dgLlegadas.SelectedItem = primera;
            }
            lblTituloLlegadas.Text = "Próximas llegadas (" + llegadas.Count + ")";
            ActualizarBotonesLlegada();

            // Avisos
            List<AvisoInicio> avisos = CalcularAvisos(diaHoy);
            icAvisos.ItemsSource = avisos;
            lblTituloAvisos.Text = "Avisos (" + avisos.Count + ")";
        }

        // =====================================================================
        // Avisos: un icono y un color por tipo (limpieza, reparación, advertencia, información)
        // =====================================================================

        private List<AvisoInicio> CalcularAvisos(string diaHoy)
        {
            var avisos = new List<AvisoInicio>();
            Brush amarillo = (Brush)FindResource("BrushAdvertencia");
            Brush naranja = (Brush)FindResource("BrushReparacion");
            Brush azul = (Brush)FindResource("BrushInformacion");
            Brush corporativo = (Brush)FindResource("BrushCorporativo");
            Brush blanco = (Brush)FindResource("BrushTextoSobreOscuro");

            // Limpieza pendiente: reloj (amarillo)
            foreach (Alojamiento a in datos.Alojamientos.Where(x => x.Estado == EstadoAlojamiento.PendienteLimpieza))
            {
                Reserva llega = datos.LlegadasDel(datos.Hoy).FirstOrDefault(r => r.Alojamiento == a);
                avisos.Add(new AvisoInicio
                {
                    Icono = "", Fondo = amarillo, ColorIcono = Brushes.Black,
                    Titulo = a.Nombre + " pendiente de limpieza",
                    Detalle = llega != null ? "Llegada prevista a las " + llega.HoraLlegada + " (" + llega.Titular + ")"
                                            : (string.IsNullOrWhiteSpace(a.Observaciones) ? "Sin llegadas previstas hoy" : a.Observaciones),
                    Ayuda = "Hay que limpiarlo antes de la próxima llegada"
                });
            }

            // En reparación: herramienta (naranja)
            foreach (Alojamiento a in datos.Alojamientos.Where(x => x.Estado == EstadoAlojamiento.EnReparacion))
            {
                avisos.Add(new AvisoInicio
                {
                    Icono = "", Fondo = naranja, ColorIcono = blanco,
                    Titulo = a.Nombre + " en reparación",
                    Detalle = string.IsNullOrWhiteSpace(a.Observaciones) ? "No se puede reservar hasta que se repare" : a.Observaciones,
                    Ayuda = "Alojamiento fuera de servicio"
                });
            }

            // Actividades que no llegan al cupo mínimo: aviso (amarillo)
            foreach (Actividad act in datos.Actividades.Where(x => !x.CupoMinimoAlcanzado))
            {
                int faltan = act.CupoMinimo - act.Inscritos;
                avisos.Add(new AvisoInicio
                {
                    Icono = "", Fondo = amarillo, ColorIcono = Brushes.Black,
                    Titulo = act.Nombre + ": " + (faltan == 1 ? "falta 1 inscrito" : "faltan " + faltan + " inscritos"),
                    Detalle = "No alcanza el cupo mínimo (" + act.CupoMinimo + ")",
                    Ayuda = "Revisa la actividad en la sección Actividades"
                });
            }

            // Llegadas de hoy con el pago pendiente: aviso (amarillo)
            foreach (Reserva r in datos.LlegadasDel(datos.Hoy).Where(x => x.Estado == EstadoReserva.PendienteDePago))
            {
                avisos.Add(new AvisoInicio
                {
                    Icono = "", Fondo = amarillo, ColorIcono = Brushes.Black,
                    Titulo = r.Titular + ": pago pendiente",
                    Detalle = "Llega hoy a las " + r.HoraLlegada + " a " + r.AlojamientoNombre,
                    Ayuda = "Cobra la reserva al registrar la llegada"
                });
            }

            // Información: monitores con actividades hoy que no trabajan hoy (restricción de disponibilidad)
            foreach (Actividad act in datos.Actividades.Where(x => x.Dias.Contains(diaHoy)))
            {
                foreach (Monitor m in act.Monitores.Where(x => !x.DisponibleEl(diaHoy)))
                {
                    avisos.Add(new AvisoInicio
                    {
                        Icono = "", Fondo = azul, ColorIcono = corporativo,
                        Titulo = m.NombreCompleto + " no está disponible hoy",
                        Detalle = "Tiene asignada «" + act.Nombre + "» (" + act.HorarioTexto + ")",
                        Ayuda = "Restricción de disponibilidad: busca un sustituto en Actividades"
                    });
                }
            }

            if (avisos.Count == 0)
            {
                avisos.Add(new AvisoInicio
                {
                    Icono = "", Fondo = azul, ColorIcono = corporativo,
                    Titulo = "No hay avisos pendientes",
                    Detalle = "Todo está en orden por ahora"
                });
            }
            return avisos;
        }

        // =====================================================================
        // Próximas llegadas: registrar llegada (check-in sencillo) y ver reserva
        // =====================================================================

        private void ActualizarBotonesLlegada()
        {
            var r = dgLlegadas.SelectedItem as Reserva;
            btnRegistrarLlegada.IsEnabled = AccionesReserva.PuedeHacerCheckIn(r, datos);
            btnRegistrarLlegada.ToolTip = r != null && r.Estado == EstadoReserva.EnCurso
                ? "La llegada de " + r.Titular + " ya está registrada"
                : "Registrar que el cliente seleccionado ha llegado (check-in): la reserva pasa a «En curso» y el alojamiento a «Ocupado»";
            btnVerReserva.IsEnabled = r != null;
        }

        private void dgLlegadas_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            ActualizarBotonesLlegada();
        }

        private void btnRegistrarLlegada_Click(object sender, RoutedEventArgs e)
        {
            var r = dgLlegadas.SelectedItem as Reserva;
            if (!AccionesReserva.PuedeHacerCheckIn(r, datos)) return;

            // Misma confirmación que en Reservas: avisa si el alojamiento no está listo o falta el pago
            if (!AccionesReserva.RegistrarLlegada(r))
            {
                Avisar("Llegada no registrada.");
                return;
            }
            dgLlegadas.SelectedItem = null;   // pasa a la siguiente llegada pendiente
            Actualizar();
            Avisar("Llegada de " + r.Titular + " registrada: " + r.AlojamientoNombre + " pasa a Ocupado.");
        }

        private void btnVerReserva_Click(object sender, RoutedEventArgs e)
        {
            var r = dgLlegadas.SelectedItem as Reserva;
            if (r == null || Principal == null) return;
            MainWindow principal = Principal;   // al cambiar de sección esta página deja de estar en la ventana
            principal.IrASeccion(SeccionReservas);
            var pagina = principal.PaginaDe(SeccionReservas) as PaginaReservas;
            if (pagina != null) pagina.MostrarReserva(r, 0);
        }

        private void dgLlegadas_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (dgLlegadas.SelectedItem != null) btnVerReserva_Click(sender, e);
        }

        // =====================================================================
        // Acciones rápidas (RNF-04: minimizar la navegación)
        // =====================================================================

        private void btnNuevaReserva_Click(object sender, RoutedEventArgs e)
        {
            if (Principal == null) return;
            MainWindow principal = Principal;
            principal.IrASeccion(SeccionReservas);
            var pagina = principal.PaginaDe(SeccionReservas) as PaginaReservas;
            if (pagina != null) pagina.AbrirNuevaReserva(0);
        }

        private void btnAlojamientos_Click(object sender, RoutedEventArgs e)
        {
            if (Principal != null) Principal.IrASeccion(SeccionAlojamientos);
        }

        private void btnNuevaActividad_Click(object sender, RoutedEventArgs e)
        {
            if (Principal == null) return;
            Principal.IrASeccion(SeccionActividades);
            var pagina = Principal.PaginaDe(SeccionActividades) as PaginaActividades;
            if (pagina != null) pagina.IniciarAlta();
        }

        private void btnAltaMonitor_Click(object sender, RoutedEventArgs e)
        {
            if (Principal == null) return;
            Principal.IrASeccion(SeccionMonitores);
            var pagina = Principal.PaginaDe(SeccionMonitores) as PaginaMonitores;
            if (pagina != null) pagina.IniciarAlta();
        }
    }
}
