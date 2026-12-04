using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using CampingSierraVerde.Modelo;

namespace CampingSierraVerde.Ventanas
{
    /// <summary>Opción del desplegable de alojamientos: el alojamiento y el texto que se muestra.</summary>
    public class OpcionAlojamiento
    {
        public Alojamiento Alojamiento { get; set; }
        public string Texto { get; set; }

        /// <summary>Lo que lee un lector de pantalla cuando el elemento no tiene plantilla propia.</summary>
        public override string ToString() { return Texto; }
    }

    /// <summary>
    /// Ventana modal para crear una reserva o ver y modificar una existente (boceto 06).
    /// Requisitos: RF-14, RF-15, RF-16, RF-17 y RF-21. Trabaja sobre los datos en memoria:
    /// solo cambia la reserva al pulsar «Guardar reserva».
    /// </summary>
    public partial class VentanaReserva : Window
    {
        private const string SolicitudCuna = "Cuna";
        private const string SolicitudMovilidad = "Movilidad reducida";
        private const string SolicitudMenaje = "Menaje adicional";

        private static readonly Regex FormatoTelefono = new Regex(@"^(\+34)?[6789]\d{8}$");
        private static readonly Regex FormatoCorreo = new Regex(@"^[^@\s;]+@[^@\s;]+\.[^@\s;]+$");

        private readonly DatosCamping datos;
        private readonly Reserva original;     // null en una reserva nueva
        private readonly bool soloLectura;     // reservas canceladas o finalizadas
        private readonly CultureInfo espanol = CultureInfo.GetCultureInfo("es-ES");

        private bool cargando = true;
        private bool hayCambios;
        private bool guardada;

        /// <summary>La reserva creada o modificada (cuando la ventana se cierra con «Guardar reserva»).</summary>
        public Reserva Reserva { get; private set; }

        /// <param name="preseleccionado">En una reserva nueva, alojamiento ya elegido (desde Alojamientos).</param>
        public VentanaReserva(DatosCamping datos, Reserva reserva, Alojamiento preseleccionado = null)
        {
            InitializeComponent();
            this.datos = datos;
            original = reserva;
            soloLectura = reserva != null &&
                          (reserva.Estado == EstadoReserva.Cancelada || reserva.Estado == EstadoReserva.Finalizada);

            RellenarDesplegables();
            if (reserva == null) PrepararNueva(preseleccionado);
            else CargarReserva(reserva);

            cargando = false;
            // Calcula si se puede guardar sin marcar en rojo lo que aún está vacío; con un alojamiento ya elegido,
            // un choque de fechas se explica desde el principio (si no, Guardar estaría desactivado sin motivo visible)
            Validar(false, preseleccionado != null);
            ActualizarResumen();
            Loaded += (s, e) => (reserva == null && preseleccionado == null ? (Control)cbAlojamiento : txtTitular).Focus();
        }

        // =====================================================================
        // Preparación
        // =====================================================================

        private void RellenarDesplegables()
        {
            cbAlojamiento.ItemsSource = datos.Alojamientos
                .OrderBy(a => a.Tipo).ThenBy(a => a.Codigo)
                .Select(a => new OpcionAlojamiento
                {
                    Alojamiento = a,
                    Texto = a.Nombre + " · " + a.Categoria + " (máx. " + a.CapacidadMaxima + ")" +
                            (a.Estado == EstadoAlojamiento.EnReparacion ? " · en reparación" : "")
                })
                .ToList();

            for (int minutos = 12 * 60; minutos <= 23 * 60 + 30; minutos += 30) cbHoraLlegada.Items.Add(Hora(minutos));
            for (int minutos = 7 * 60; minutos <= 12 * 60; minutos += 30) cbHoraSalida.Items.Add(Hora(minutos));
        }

        private static string Hora(int minutos)
        {
            return (minutos / 60).ToString("00") + ":" + (minutos % 60).ToString("00");
        }

        private static void SeleccionarHora(ComboBox cb, string hora)
        {
            if (string.IsNullOrEmpty(hora)) { cb.SelectedIndex = -1; return; }
            if (!cb.Items.Contains(hora)) cb.Items.Add(hora);   // horas de los datos fuera de las medias horas
            cb.SelectedItem = hora;
        }

        private void PrepararNueva(Alojamiento preseleccionado)
        {
            Title = "Nueva reserva";
            if (preseleccionado != null)
                cbAlojamiento.SelectedItem = ((List<OpcionAlojamiento>)cbAlojamiento.ItemsSource)
                    .FirstOrDefault(o => o.Alojamiento == preseleccionado);
            dpEntrada.DisplayDateStart = datos.Hoy;
            dpSalida.DisplayDateStart = datos.Hoy.AddDays(1);
            dpEntrada.SelectedDate = datos.Hoy;
            dpSalida.SelectedDate = datos.Hoy.AddDays(1);
            SeleccionarHora(cbHoraLlegada, "16:00");
            SeleccionarHora(cbHoraSalida, "12:00");
            numOcupantes.Valor = 2;
        }

        private void CargarReserva(Reserva r)
        {
            Title = "Reserva " + r.Codigo + " · " + r.EstadoTexto;

            cbAlojamiento.SelectedItem = ((List<OpcionAlojamiento>)cbAlojamiento.ItemsSource)
                .FirstOrDefault(o => o.Alojamiento == r.Alojamiento);
            dpEntrada.SelectedDate = r.FechaEntrada;
            dpSalida.SelectedDate = r.FechaSalida;
            SeleccionarHora(cbHoraLlegada, r.HoraLlegada);
            SeleccionarHora(cbHoraSalida, r.HoraSalida);
            numOcupantes.Maximo = r.Alojamiento.CapacidadMaxima;
            numOcupantes.Valor = r.Ocupantes;

            txtTitular.Text = r.Titular;
            List<string> telefonos = Separar(r.Telefonos);
            txtTelefono.Text = telefonos.Count > 0 ? telefonos[0] : "";
            txtTelefono2.Text = telefonos.Count > 1 ? string.Join("; ", telefonos.Skip(1)) : "";
            txtEmail.Text = r.Email;

            // Las solicitudes se guardan como texto: las conocidas marcan su casilla y el resto va a observaciones
            var otras = new List<string>();
            foreach (string s in Separar(r.Solicitudes))
            {
                if (s == SolicitudCuna) chkCuna.IsChecked = true;
                else if (s == SolicitudMovilidad) chkMovilidad.IsChecked = true;
                else if (s == SolicitudMenaje) chkMenaje.IsChecked = true;
                else otras.Add(s);
            }
            txtObservaciones.Text = string.Join("; ", otras);

            chkPagoPendiente.IsChecked = r.Estado == EstadoReserva.PendienteDePago;
            // El pago solo se decide en reservas que aún no han empezado
            chkPagoPendiente.Visibility = r.Estado == EstadoReserva.Confirmada || r.Estado == EstadoReserva.PendienteDePago
                ? Visibility.Visible : Visibility.Collapsed;

            if (soloLectura)
            {
                pnlFormulario.IsEnabled = false;
                btnGuardar.Visibility = Visibility.Collapsed;
                lblCancelar.Text = "Cerrar";
                btnCancelar.ToolTip = "Cerrar la ficha (Esc)";
                lblLeyenda.Text = "Esta reserva está " + r.EstadoTexto.ToLower() + ": solo se puede consultar.";
                lblConsejo.Text = "Las reservas canceladas o finalizadas no se modifican, para conservar el historial.";
            }
        }

        private static List<string> Separar(string texto)
        {
            if (string.IsNullOrWhiteSpace(texto)) return new List<string>();
            return texto.Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries)
                        .Select(t => t.Trim()).Where(t => t.Length > 0).ToList();
        }

        private Alojamiento AlojamientoElegido
        {
            get
            {
                var opcion = cbAlojamiento.SelectedItem as OpcionAlojamiento;
                return opcion == null ? null : opcion.Alojamiento;
            }
        }

        // =====================================================================
        // Cambios en el formulario: validar en el momento y actualizar el resumen
        // =====================================================================

        private void Campo_Cambiado(object sender, RoutedEventArgs e)
        {
            if (cargando) return;
            hayCambios = true;
            Validar(true);
            ActualizarResumen();
        }

        private void Fecha_Cambiada(object sender, SelectionChangedEventArgs e)
        {
            if (cargando) return;
            // La salida no puede ser anterior a la entrada: el calendario de salida empieza el día siguiente
            if (dpEntrada.SelectedDate.HasValue)
                dpSalida.DisplayDateStart = dpEntrada.SelectedDate.Value.AddDays(1);
            Campo_Cambiado(sender, e);
        }

        private void cbAlojamiento_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            Alojamiento a = AlojamientoElegido;
            if (a != null)
            {
                // El selector de ocupantes no deja pasar de la capacidad del alojamiento (prevención de errores)
                int antes = numOcupantes.Valor;
                numOcupantes.Maximo = a.CapacidadMaxima;
                numOcupantes.Valor = Math.Min(antes, a.CapacidadMaxima);
                lblMaxOcupantes.Text = "de " + a.CapacidadMaxima + " máx.";
                if (!cargando && antes > a.CapacidadMaxima)
                {
                    // Aviso informativo (no es un error): se explica por qué ha cambiado el número
                    errOcupantes.Text = "ℹ Se ha ajustado a " + a.CapacidadMaxima + ", el máximo de " + a.Nombre + ".";
                    errOcupantes.Foreground = (Brush)FindResource("BrushCorporativo");
                    errOcupantes.Visibility = Visibility.Visible;
                }
            }
            Campo_Cambiado(sender, e);
        }

        private void numOcupantes_ValorCambiado(object sender, EventArgs e)
        {
            if (cargando) return;
            errOcupantes.Visibility = Visibility.Collapsed;
            Campo_Cambiado(sender, new RoutedEventArgs());
        }

        // =====================================================================
        // Validación (RF-17): borde, icono y mensaje concreto junto al campo
        // =====================================================================

        /// <summary>Valida todo y activa Guardar. Con <paramref name="marcar"/> false no se pinta nada en rojo.</summary>
        private bool Validar(bool marcar, bool marcarFechas = false)
        {
            bool ok = true;
            Alojamiento a = AlojamientoElegido;

            ok &= Marcar(cbAlojamiento, errAlojamiento, a == null ? "Elige el alojamiento." : null, marcar);

            // Fechas: orden, estancia mínima y solapes con otras reservas
            string errorFechas = null;
            DateTime? entrada = dpEntrada.SelectedDate;
            DateTime? salida = dpSalida.SelectedDate;
            bool entradaCambiada = original == null || (entrada.HasValue && entrada.Value.Date != original.FechaEntrada.Date);
            if (!entrada.HasValue || !salida.HasValue)
                errorFechas = "Elige la fecha de entrada y la de salida.";
            else if (entradaCambiada && entrada.Value.Date < datos.Hoy.Date)
                errorFechas = "La fecha de entrada no puede ser anterior a hoy.";
            else if (salida.Value.Date <= entrada.Value.Date)
                errorFechas = "La salida debe ser posterior a la entrada.";
            else if (a != null)
            {
                int noches = (salida.Value.Date - entrada.Value.Date).Days;
                Reserva choque = datos.Reservas.FirstOrDefault(r =>
                    r != original && r.Alojamiento == a && r.Estado != EstadoReserva.Cancelada &&
                    entrada.Value.Date < r.FechaSalida.Date && r.FechaEntrada.Date < salida.Value.Date);
                if (a.EstanciaMinima > 0 && noches < a.EstanciaMinima)
                    errorFechas = a.Nombre + " exige una estancia mínima de " + a.EstanciaMinima + " noches.";
                else if (choque != null)
                    errorFechas = a.Nombre + " tiene una reserva del " + choque.FechaEntrada.ToString("dd/MM") +
                                  " al " + choque.FechaSalida.ToString("dd/MM") + " (" + choque.Codigo +
                                  "). Elige otras fechas u otro alojamiento.";
            }
            ok &= MarcarTexto(errFechas, errorFechas, marcar || marcarFechas);
            MostrarNoches(errorFechas == null && entrada.HasValue && salida.HasValue && a != null);

            if (cbHoraLlegada.SelectedItem == null || cbHoraSalida.SelectedItem == null) ok = false;

            ok &= Marcar(txtTitular, errTitular,
                txtTitular.Text.Trim().Length == 0 ? "Escribe el nombre y apellidos de quien reserva." : null, marcar);
            ok &= Marcar(txtTelefono, errTelefono, ErrorTelefono(txtTelefono.Text, true), marcar);
            ok &= Marcar(txtTelefono2, errTelefono2, ErrorTelefono(txtTelefono2.Text, false), marcar);
            string email = txtEmail.Text.Trim();
            ok &= Marcar(txtEmail, errEmail,
                email.Length > 0 && !FormatoCorreo.IsMatch(email) ? "El correo no es válido (por ejemplo, marta.garcia@correo.es)." : null,
                marcar);

            btnGuardar.IsEnabled = ok && !soloLectura;
            return ok;
        }

        private static string ErrorTelefono(string texto, bool obligatorio)
        {
            string cifras = texto.Replace(" ", "");
            if (cifras.Length == 0) return obligatorio ? "Escribe un teléfono de contacto." : null;
            return FormatoTelefono.IsMatch(cifras) ? null : "El teléfono debe tener 9 cifras (por ejemplo, 612 345 678).";
        }

        // «2 noches · cumple la estancia mínima», con un icono de check (feedback positivo)
        private void MostrarNoches(bool correcto)
        {
            if (!correcto) { lblNoches.Text = ""; return; }
            int noches = (dpSalida.SelectedDate.Value.Date - dpEntrada.SelectedDate.Value.Date).Days;
            int minima = AlojamientoElegido.EstanciaMinima;
            lblNoches.Foreground = (Brush)FindResource("BrushLibre");
            lblNoches.Text = "✔ " + noches + (noches == 1 ? " noche" : " noches") + "\n" +
                             (minima > 0 ? "cumple la estancia mínima" : "fechas libres");
        }

        private bool Marcar(Control campo, TextBlock lblError, string error, bool marcar)
        {
            if (error == null || !marcar) campo.ClearValue(Control.BorderBrushProperty);
            else campo.BorderBrush = (Brush)FindResource("BrushError");
            return MarcarTexto(lblError, error, marcar);
        }

        private static bool MarcarTexto(TextBlock lblError, string error, bool marcar)
        {
            bool mostrar = error != null && marcar;
            lblError.Text = mostrar ? "✖ " + error : "";
            lblError.Visibility = mostrar ? Visibility.Visible : Visibility.Collapsed;
            return error == null;
        }

        // =====================================================================
        // Resumen que se actualiza solo (RF-21)
        // =====================================================================

        private void ActualizarResumen()
        {
            Alojamiento a = AlojamientoElegido;
            DateTime? entrada = dpEntrada.SelectedDate;
            DateTime? salida = dpSalida.SelectedDate;
            bool fechasOk = entrada.HasValue && salida.HasValue && salida.Value.Date > entrada.Value.Date;

            resAlojamiento.Text = a == null ? "—" : a.Nombre;
            resFechas.Text = fechasOk ? entrada.Value.ToString("dd/MM") + " → " + salida.Value.ToString("dd/MM/yyyy") : "—";
            resOcupantes.Text = a == null ? numOcupantes.Valor.ToString() : numOcupantes.Valor + " de " + a.CapacidadMaxima;

            if (!fechasOk)
            {
                resNoches.Text = resTemporada.Text = resPrecio.Text = "—";
                resTotal.Text = "—";
            }
            else
            {
                int noches = (salida.Value.Date - entrada.Value.Date).Days;
                resNoches.Text = noches.ToString();

                var temporadas = new List<Temporada>();
                for (DateTime n = entrada.Value.Date; n < salida.Value.Date; n = n.AddDays(1))
                {
                    Temporada t = DatosCamping.TemporadaDe(n);
                    if (!temporadas.Contains(t)) temporadas.Add(t);
                }
                resTemporada.Text = string.Join(" y ", temporadas.Select(t => t.ATexto().ToLower()));
                resTemporada.Text = char.ToUpper(resTemporada.Text[0]) + resTemporada.Text.Substring(1);

                if (a == null)
                {
                    resPrecio.Text = "—";
                    resTotal.Text = "—";
                }
                else
                {
                    decimal? precio = temporadas.Count == 1 ? datos.PrecioNoche(a.Categoria, temporadas[0]) : null;
                    resPrecio.Text = temporadas.Count > 1 ? "según la temporada de cada noche"
                                   : precio.HasValue ? precio.Value.ToString("#,##0.##", espanol) + " €" : "sin tarifa";
                    decimal? total = datos.ImporteEstimado(a, entrada.Value, salida.Value);
                    resTotal.Text = total.HasValue ? total.Value.ToString("#,##0.##", espanol) + " €" : "sin tarifa";
                }
            }

            resEstado.Text = original == null
                ? "Se guardará como «" + (chkPagoPendiente.IsChecked == true ? "Pendiente de pago" : "Confirmada") + "»."
                : "Estado actual: " + original.EstadoTexto + ".";
        }

        // =====================================================================
        // Disponibilidad (RF-14)
        // =====================================================================

        private void btnDisponibilidad_Click(object sender, RoutedEventArgs e)
        {
            Alojamiento a = AlojamientoElegido;
            if (a == null)
            {
                VentanaDialogo.Informar("Ver disponibilidad", "Elige primero un alojamiento para ver cuándo está libre.");
                return;
            }

            List<Reserva> ocupado = datos.Reservas
                .Where(r => r != original && r.Alojamiento == a && r.Estado != EstadoReserva.Cancelada &&
                            r.FechaSalida.Date > datos.Hoy.Date)
                .OrderBy(r => r.FechaEntrada)
                .ToList();

            string texto = ocupado.Count == 0
                ? a.Nombre + " está libre a partir de hoy: no tiene reservas pendientes."
                : a.Nombre + " tiene reservas (el día de salida queda libre para otra entrada):\n\n" +
                  string.Join("\n", ocupado.Select(r => "• Del " + r.FechaEntrada.ToString("dd/MM/yyyy") + " al " +
                                                        r.FechaSalida.ToString("dd/MM/yyyy") + "  (" + r.Codigo + ")")) +
                  "\n\nCualquier otra fecha está libre.";
            if (a.EstanciaMinima > 0) texto += "\nEstancia mínima: " + a.EstanciaMinima + " noches.";
            if (a.Estado == EstadoAlojamiento.EnReparacion) texto += "\n\nAhora mismo su estado es En reparación.";

            VentanaDialogo.Informar("Disponibilidad de " + a.Nombre, texto);
        }

        // =====================================================================
        // Guardar, cancelar, ayuda
        // =====================================================================

        private void btnGuardar_Click(object sender, RoutedEventArgs e)
        {
            if (!Validar(true)) return;

            // Prevención de errores: reservar un alojamiento que ahora está en reparación pide confirmación
            Alojamiento elegido = AlojamientoElegido;
            if (elegido.Estado == EstadoAlojamiento.EnReparacion &&
                (original == null || original.Alojamiento != elegido) &&
                !VentanaDialogo.Preguntar("Alojamiento en reparación", TipoDialogo.Aviso,
                    elegido.Nombre + " está ahora en reparación. ¿Quieres reservarlo de todos modos?",
                    "Comprueba que estará disponible en las fechas elegidas.",
                    "Volver", "Reservar", VentanaDialogo.IconoAceptar, false))
                return;

            Reserva r = original ?? new Reserva { Codigo = NuevoCodigo() };
            r.Alojamiento = AlojamientoElegido;
            r.FechaEntrada = dpEntrada.SelectedDate.Value.Date;
            r.FechaSalida = dpSalida.SelectedDate.Value.Date;
            r.HoraLlegada = (string)cbHoraLlegada.SelectedItem;
            r.HoraSalida = (string)cbHoraSalida.SelectedItem;
            r.Ocupantes = numOcupantes.Valor;
            r.Titular = txtTitular.Text.Trim();
            r.Telefonos = string.Join("; ", new[] { txtTelefono.Text.Trim(), txtTelefono2.Text.Trim() }.Where(t => t.Length > 0));
            r.Email = txtEmail.Text.Trim();

            var solicitudes = new List<string>();
            if (chkCuna.IsChecked == true) solicitudes.Add(SolicitudCuna);
            if (chkMovilidad.IsChecked == true) solicitudes.Add(SolicitudMovilidad);
            if (chkMenaje.IsChecked == true) solicitudes.Add(SolicitudMenaje);
            if (txtObservaciones.Text.Trim().Length > 0) solicitudes.Add(txtObservaciones.Text.Trim().Replace(';', ','));
            r.Solicitudes = string.Join("; ", solicitudes);

            if (original == null || r.Estado == EstadoReserva.Confirmada || r.Estado == EstadoReserva.PendienteDePago)
                r.Estado = chkPagoPendiente.IsChecked == true ? EstadoReserva.PendienteDePago : EstadoReserva.Confirmada;

            if (original == null) datos.Reservas.Add(r);

            Reserva = r;
            guardada = true;
            DialogResult = true;   // cierra la ventana modal
        }

        private string NuevoCodigo()
        {
            int mayor = 0;
            foreach (Reserva r in datos.Reservas)
            {
                int n;
                if (r.Codigo != null && r.Codigo.StartsWith("R-") && int.TryParse(r.Codigo.Substring(2), out n) && n > mayor)
                    mayor = n;
            }
            return "R-" + (mayor + 1).ToString("0000");
        }

        // Cancelar con datos introducidos pide confirmación (boceto 06): no se pierde trabajo sin querer
        private void Window_Closing(object sender, CancelEventArgs e)
        {
            if (guardada || soloLectura || !hayCambios) return;

            // Tres salidas claras con verbos concretos (boceto 09) en lugar de «Sí / No»
            string quien = txtTitular.Text.Trim().Length > 0 ? " de " + txtTitular.Text.Trim() : "";
            RespuestaCambios respuesta = VentanaDialogo.CambiosSinGuardar(
                (original == null ? "Has empezado una reserva nueva" + quien : "Has modificado la reserva " + original.Codigo + quien) +
                " y no has guardado los cambios.");

            if (respuesta == RespuestaCambios.Volver)
            {
                e.Cancel = true;
            }
            else if (respuesta == RespuestaCambios.Guardar)
            {
                e.Cancel = true;   // se guarda después: no se puede fijar DialogResult mientras la ventana se cierra
                if (Validar(true))
                    Dispatcher.BeginInvoke(new Action(() => btnGuardar_Click(this, new RoutedEventArgs())));
                else
                    VentanaDialogo.Error("No se puede guardar la reserva",
                        "Hay campos con errores (marcados en rojo con ✖).",
                        "Corrígelos y pulsa «Guardar reserva». Tus datos del formulario se conservan.");
            }
        }

        // F1: ayuda sensible al contexto, abierta directamente en la tarea «Crear una reserva»
        private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key != Key.F1) return;
            e.Handled = true;
            VentanaAyuda.Abrir(original == null ? VentanaAyuda.TemaCrearReserva : VentanaAyuda.TemaModificarReserva);
        }
    }
}
