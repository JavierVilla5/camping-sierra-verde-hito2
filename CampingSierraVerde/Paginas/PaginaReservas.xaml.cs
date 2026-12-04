using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using CampingSierraVerde.Modelo;
using CampingSierraVerde.Ventanas;

namespace CampingSierraVerde.Paginas
{
    /// <summary>
    /// Sección Reservas (boceto 05): búsqueda y filtros, calendario con el resumen del día, listado y
    /// acciones sobre la reserva seleccionada. El alta y la edición se hacen en la ventana modal
    /// <see cref="VentanaReserva"/> (boceto 06). Requisitos: RF-14, RF-15, RF-16, RF-18 y RF-20.
    /// </summary>
    public partial class PaginaReservas : Page
    {
        private const string TodosLosEstados = "Todas";
        private const string TodosLosAlojamientos = "Todos";

        private readonly DatosCamping datos;
        private readonly CultureInfo espanol = CultureInfo.GetCultureInfo("es-ES");

        public PaginaReservas(DatosCamping d)
        {
            InitializeComponent();
            datos = d;

            cbEstado.Items.Add(TodosLosEstados);
            foreach (EstadoReserva e in Enum.GetValues(typeof(EstadoReserva))) cbEstado.Items.Add(e.ATexto());
            cbEstado.SelectedIndex = 0;

            RellenarAlojamientos();
            calDia.SelectedDate = datos.Hoy;
            calDia.DisplayDate = datos.Hoy;
            ActualizarLista(null);
        }

        // Si se llega desde el Inicio, la página aún no está colocada en la ventana: se busca la ventana principal
        private MainWindow Principal
        {
            get
            {
                return Window.GetWindow(this) as MainWindow
                       ?? Application.Current.Windows.OfType<MainWindow>().FirstOrDefault();
            }
        }

        private void Avisar(string mensaje)
        {
            if (Principal != null) Principal.MostrarEstado(mensaje);
        }

        // Otras secciones (Inicio, Alojamientos) pueden cambiar reservas y alojamientos
        private void Page_Loaded(object sender, RoutedEventArgs e)
        {
            RellenarAlojamientos();
            ActualizarLista(dgReservas.SelectedItem as Reserva);
        }

        private void RellenarAlojamientos()
        {
            object anterior = cbAlojamiento.SelectedItem;
            cbAlojamiento.Items.Clear();
            cbAlojamiento.Items.Add(TodosLosAlojamientos);
            foreach (Alojamiento a in datos.Alojamientos.OrderBy(x => x.Codigo)) cbAlojamiento.Items.Add(a.Codigo);
            cbAlojamiento.SelectedItem = anterior != null && cbAlojamiento.Items.Contains(anterior) ? anterior : TodosLosAlojamientos;
        }

        private DateTime DiaElegido
        {
            get { return (calDia.SelectedDate ?? datos.Hoy).Date; }
        }

        // =====================================================================
        // Búsqueda y filtros (RF-18)
        // =====================================================================

        private void ActualizarLista(Reserva seleccionar)
        {
            if (datos == null) return;
            string texto = txtBuscar.Text.Trim();
            string estado = cbEstado.SelectedItem as string;
            string alojamiento = cbAlojamiento.SelectedItem as string;
            bool soloDia = chkSoloDia.IsChecked == true;
            DateTime dia = DiaElegido;

            List<Reserva> visibles = datos.Reservas
                .Where(r => CoincideBusqueda(r, texto))
                .Where(r => estado == null || estado == TodosLosEstados || r.EstadoTexto == estado)
                .Where(r => alojamiento == null || alojamiento == TodosLosAlojamientos || r.Alojamiento.Codigo == alojamiento)
                .Where(r => !soloDia || (r.FechaEntrada.Date <= dia && r.FechaSalida.Date >= dia))
                .OrderByDescending(r => r.FechaEntrada).ThenBy(r => r.Codigo)
                .ToList();

            dgReservas.ItemsSource = visibles;
            dgReservas.Items.Refresh();
            if (seleccionar != null && visibles.Contains(seleccionar))
            {
                dgReservas.SelectedItem = seleccionar;
                dgReservas.ScrollIntoView(seleccionar);
            }

            lblRecuento.Text = "Mostrando " + visibles.Count + " de " + datos.Reservas.Count + " reservas";
            ActualizarResumenDia();
            ActualizarBotones();
        }

        // Cliente sin distinguir mayúsculas ni tildes; teléfono sin espacios; código con o sin «R-»
        private bool CoincideBusqueda(Reserva r, string texto)
        {
            if (texto.Length == 0) return true;
            CompareOptions opciones = CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace;
            if (espanol.CompareInfo.IndexOf(r.Titular ?? "", texto, opciones) >= 0) return true;
            if (espanol.CompareInfo.IndexOf(r.Codigo ?? "", texto, opciones) >= 0) return true;
            string cifras = texto.Replace(" ", "");
            return cifras.Length > 0 && (r.Telefonos ?? "").Replace(" ", "").Contains(cifras);
        }

        private void Filtro_Cambiado(object sender, RoutedEventArgs e)
        {
            if (lblBuscarPista != null)
                lblBuscarPista.Visibility = txtBuscar.Text.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
            ActualizarLista(dgReservas == null ? null : dgReservas.SelectedItem as Reserva);
        }

        private void calDia_SelectedDatesChanged(object sender, SelectionChangedEventArgs e)
        {
            ActualizarLista(dgReservas.SelectedItem as Reserva);
            Mouse.Capture(null);   // el Calendar retiene el ratón tras un clic y el siguiente clic se perdería
        }

        // =====================================================================
        // Resumen del día elegido en el calendario (en lugar del planning semanal)
        // =====================================================================

        private void ActualizarResumenDia()
        {
            DateTime dia = DiaElegido;
            List<Reserva> activas = datos.Reservas.Where(r => r.Estado != EstadoReserva.Cancelada).ToList();

            int llegadas = activas.Count(r => r.FechaEntrada.Date == dia);
            int salidas = activas.Count(r => r.FechaSalida.Date == dia);
            List<Alojamiento> ocupados = activas
                .Where(r => r.FechaEntrada.Date <= dia && r.FechaSalida.Date > dia)
                .Select(r => r.Alojamiento).Distinct().ToList();
            List<string> libres = datos.Alojamientos
                .Where(a => !ocupados.Contains(a) && a.Estado != EstadoAlojamiento.EnReparacion)
                .Select(a => a.Codigo).OrderBy(c => c).ToList();

            string fecha = dia.ToString("dddd d 'de' MMMM", espanol);
            lblDiaTitulo.Text = (dia == datos.Hoy.Date ? "Hoy, " : "") + fecha;
            lblDiaResumen.Text =
                "Llegadas: " + llegadas + "   ·   Salidas: " + salidas + "\n" +
                "Alojamientos ocupados esa noche: " + ocupados.Count + " de " + datos.Alojamientos.Count + "\n" +
                "Libres para reservar: " + (libres.Count == 0 ? "ninguno" : string.Join(", ", libres));
        }

        // =====================================================================
        // Acciones sobre la reserva seleccionada (botones desactivados cuando no proceden)
        // =====================================================================

        private Reserva Seleccionada
        {
            get { return dgReservas.SelectedItem as Reserva; }
        }

        private void ActualizarBotones()
        {
            Reserva r = Seleccionada;
            btnVerEditar.IsEnabled = r != null;
            btnCheckIn.IsEnabled = AccionesReserva.PuedeHacerCheckIn(r, datos);
            btnCheckOut.IsEnabled = AccionesReserva.PuedeHacerCheckOut(r);
            btnCancelarReserva.IsEnabled = AccionesReserva.PuedeCancelar(r);
        }

        private void dgReservas_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            ActualizarBotones();
        }

        private void dgReservas_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (Seleccionada != null) AbrirFicha(Seleccionada);
        }

        private void btnVerEditar_Click(object sender, RoutedEventArgs e)
        {
            if (Seleccionada != null) AbrirFicha(Seleccionada);
        }

        private void btnNuevaReserva_Click(object sender, RoutedEventArgs e)
        {
            AbrirFicha(null);
        }

        private void btnCheckIn_Click(object sender, RoutedEventArgs e)
        {
            Reserva r = Seleccionada;
            if (r == null) return;
            if (AccionesReserva.RegistrarLlegada(r))
                Avisar("Llegada de " + r.Titular + " registrada: " + r.AlojamientoNombre + " pasa a Ocupado.");
            else
                Avisar("Llegada no registrada.");
            ActualizarLista(r);
        }

        private void btnCheckOut_Click(object sender, RoutedEventArgs e)
        {
            Reserva r = Seleccionada;
            if (r == null) return;
            if (AccionesReserva.RegistrarSalida(r, datos))
                Avisar("Salida de " + r.Titular + " registrada: " + r.AlojamientoNombre + " pasa a Pendiente de limpieza.");
            else
                Avisar("Salida no registrada.");
            ActualizarLista(r);
        }

        private void btnCancelarReserva_Click(object sender, RoutedEventArgs e)
        {
            Reserva r = Seleccionada;
            if (r == null) return;
            if (AccionesReserva.Cancelar(r))
                Avisar("Reserva " + r.Codigo + " cancelada. Las fechas quedan libres.");
            else
                Avisar("No se ha cancelado la reserva " + r.Codigo + ".");
            ActualizarLista(r);
        }

        // =====================================================================
        // Ventana modal de la reserva (boceto 06)
        // =====================================================================

        // Sección desde la que se llegó (Inicio o Alojamientos): si se cierra el formulario sin guardar, se vuelve allí
        private int origen = -1;

        private void AbrirFicha(Reserva r, Alojamiento preseleccionado = null)
        {
            var ventana = new VentanaReserva(datos, r, preseleccionado);
            ventana.Owner = Principal;
            if (Principal != null) Principal.Oscurecer(true);   // la ventana modal oscurece el fondo (figura/fondo)
            bool guardada = ventana.ShowDialog() == true;
            if (Principal != null) Principal.Oscurecer(false);

            if (guardada)
            {
                Reserva guardadaReserva = ventana.Reserva;
                // Si los filtros la ocultan, se quitan para que se vea lo que se acaba de guardar
                ActualizarLista(guardadaReserva);
                if (dgReservas.SelectedItem != guardadaReserva)
                {
                    txtBuscar.Text = "";
                    cbEstado.SelectedIndex = 0;
                    cbAlojamiento.SelectedIndex = 0;
                    chkSoloDia.IsChecked = false;
                    ActualizarLista(guardadaReserva);
                }
                Avisar(r == null
                    ? "Reserva " + guardadaReserva.Codigo + " creada para " + guardadaReserva.Titular + "."
                    : "Cambios de la reserva " + guardadaReserva.Codigo + " guardados.");
                // Notificación verde no modal (boceto 09); una reserva nueva se puede deshacer
                if (Principal != null)
                    Principal.Notificar("Reserva " + guardadaReserva.Codigo + " guardada correctamente",
                                        r == null ? (Action)(() => DeshacerAlta(guardadaReserva)) : null);
            }
            else
            {
                Avisar(r == null ? "No se ha creado ninguna reserva." : "No se ha modificado la reserva " + r.Codigo + ".");
                if (origen >= 0 && Principal != null) Principal.IrASeccion(origen);
            }
            origen = -1;
        }

        // Deshacer una reserva recién creada: solo si todavía no ha empezado (no hay check-in)
        private void DeshacerAlta(Reserva r)
        {
            if (r.Estado != EstadoReserva.Confirmada && r.Estado != EstadoReserva.PendienteDePago)
            {
                VentanaDialogo.Error("No se puede deshacer la reserva",
                    "La reserva " + r.Codigo + " ya está " + r.EstadoTexto.ToLower() + ".",
                    "Si hace falta anularla, usa «Cancelar reserva».");
                return;
            }
            datos.Reservas.Remove(r);
            ActualizarLista(null);
            Avisar("Reserva " + r.Codigo + " deshecha: las fechas vuelven a estar libres.");
        }

        // =====================================================================
        // Entradas desde el Inicio
        // =====================================================================

        /// <summary>Abre directamente el formulario de nueva reserva (acción rápida del Inicio).</summary>
        public void AbrirNuevaReserva(int desdeSeccion = -1)
        {
            origen = desdeSeccion;
            AbrirFicha(null);
        }

        /// <summary>Abre el formulario de nueva reserva con un alojamiento ya elegido («Reservar» de Alojamientos).</summary>
        public void AbrirNuevaReserva(Alojamiento alojamiento, int desdeSeccion = -1)
        {
            origen = desdeSeccion;
            AbrirFicha(null, alojamiento);
        }

        /// <summary>Selecciona una reserva en el listado y abre su ficha («Ver reserva» del Inicio).</summary>
        public void MostrarReserva(Reserva r, int desdeSeccion = -1)
        {
            origen = desdeSeccion;
            txtBuscar.Text = "";
            cbEstado.SelectedIndex = 0;
            cbAlojamiento.SelectedIndex = 0;
            chkSoloDia.IsChecked = false;
            ActualizarLista(r);
            AbrirFicha(r);
        }
    }
}
