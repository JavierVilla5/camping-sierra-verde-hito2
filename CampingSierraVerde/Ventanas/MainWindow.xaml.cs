using System;
using System.ComponentModel;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using CampingSierraVerde.Modelo;
using CampingSierraVerde.Paginas;

namespace CampingSierraVerde.Ventanas
{
    /// <summary>
    /// Ventana principal (boceto 02): cabecera y menú lateral fijos y un Frame donde se cargan
    /// las páginas de cada sección. Requisitos: RF-02, RF-03, RF-04, RNF-01, RNF-02, RNF-04.
    /// </summary>
    public partial class MainWindow : Window
    {
        private readonly Usuario usuario;
        private readonly DatosCamping datos;

        // Una página por sección, guardadas en un array: cada una conserva su estado al volver a ella
        private readonly Page[] paginas;
        private readonly string[] nombresSecciones =
            { "Inicio", "Alojamientos", "Reservas", "Monitores", "Actividades" };
        private readonly RadioButton[] opcionesMenu;

        private int seccionActual = -1;
        private const int SeccionReservas = 2;
        private bool cierreConfirmado = false;

        public MainWindow(Usuario usuario, DatosCamping datos)
        {
            InitializeComponent();
            this.usuario = usuario;
            this.datos = datos;

            paginas = new Page[]
            {
                new PaginaInicio(datos, usuario), new PaginaAlojamientos(datos), new PaginaReservas(datos),
                new PaginaMonitores(datos), new PaginaActividades(datos)
            };
            opcionesMenu = new RadioButton[]
            {
                rbInicio, rbAlojamientos, rbReservas, rbMonitores, rbActividades
            };

            MostrarUsuario();
            IniciarReloj();
            lblEstado.Text = "Sesión iniciada correctamente · Hola, " + usuario.Nombre;
            Navegar(0);
        }

        // ===== Cabecera: datos del usuario (RF-02) =====

        private void MostrarUsuario()
        {
            ellFoto.Fill = new ImageBrush(new BitmapImage(usuario.Foto));
            lblNombreUsuario.Text = usuario.NombreCompleto;
            lblUltimoAcceso.Text = "Último acceso: " +
                usuario.UltimoAcceso.ToString("dd/MM/yyyy · HH:mm", CultureInfo.InvariantCulture);
        }

        // ===== Barra de estado: fecha y hora =====

        private void IniciarReloj()
        {
            ActualizarFechaHora();
            var temporizador = new DispatcherTimer();
            temporizador.Interval = TimeSpan.FromSeconds(20);
            temporizador.Tick += (s, e) => ActualizarFechaHora();
            temporizador.Start();
        }

        private void ActualizarFechaHora()
        {
            string texto = DateTime.Now.ToString("dddd, dd/MM/yyyy · HH:mm", new CultureInfo("es-ES"));
            lblFechaHora.Text = char.ToUpper(texto[0]) + texto.Substring(1);
        }

        // ===== Navegación entre secciones =====

        private void Menu_Checked(object sender, RoutedEventArgs e)
        {
            // Tag guarda el número de la sección (0 = Inicio … 4 = Actividades)
            if (paginas == null) return;
            int indice = int.Parse(((RadioButton)sender).Tag.ToString());
            Navegar(indice);
        }

        private void Navegar(int indice)
        {
            if (indice == seccionActual) return;
            seccionActual = indice;

            pnlContenido.Content = paginas[indice];
            opcionesMenu[indice].IsChecked = true;   // sincroniza el menú cuando se llega por atajo o por migas
            ActualizarMigas(indice);
            lblEstado.Text = "Estás en: " + nombresSecciones[indice];
        }

        // El Frame guarda un historial y vuelve atrás con la tecla Retroceso o el botón «atrás» del ratón.
        // Eso cambiaría la página sin actualizar el menú ni las migas, así que se navega solo con Navegar().
        private void pnlContenido_Navigating(object sender, System.Windows.Navigation.NavigatingCancelEventArgs e)
        {
            if (e.NavigationMode == System.Windows.Navigation.NavigationMode.Back ||
                e.NavigationMode == System.Windows.Navigation.NavigationMode.Forward)
                e.Cancel = true;
        }

        // ===== Servicios para las páginas =====

        /// <summary>Muestra un mensaje en la barra de estado (feedback de las acciones, RNF-02).</summary>
        public void MostrarEstado(string mensaje)
        {
            lblEstado.Text = mensaje;
        }

        /// <summary>Cambia de sección desde una página (0 = Inicio … 4 = Actividades), por ejemplo desde un enlace.</summary>
        public void IrASeccion(int indice)
        {
            Navegar(indice);
        }

        /// <summary>
        /// Oscurece el contenido de la ventana mientras hay un diálogo modal abierto (boceto 06): el diálogo
        /// queda como figura sobre un fondo apagado y se ve que la ventana de atrás no responde.
        /// </summary>
        public void Oscurecer(bool oscurecer)
        {
            ((UIElement)Content).Opacity = oscurecer ? 0.45 : 1.0;
        }

        /// <summary>Página de una sección, para que el Inicio pueda abrir directamente un alta.</summary>
        public Page PaginaDe(int indice)
        {
            return paginas[indice];
        }

        // Migas de pan: «Inicio › Reservas». «Inicio» es un enlace para volver en un clic
        private void ActualizarMigas(int indice)
        {
            tbMigas.Inlines.Clear();

            var enlace = new Hyperlink(new Run("Inicio"));
            enlace.ToolTip = "Volver al panel principal (Ctrl+1)";
            enlace.Click += (s, e) => Navegar(0);
            tbMigas.Inlines.Add(enlace);

            string actual = indice == 0 ? "Panel principal" : nombresSecciones[indice];
            tbMigas.Inlines.Add(new Run("  ›  "));
            tbMigas.Inlines.Add(new Run(actual) { FontWeight = FontWeights.Bold });
        }

        // ===== Teclado: atajos Ctrl+1…Ctrl+5 y F1 (RNF-04) =====

        private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.F1)
            {
                MostrarAyuda();
                e.Handled = true;
                return;
            }

            // Ctrl+N: nueva reserva desde cualquier pantalla (la tarea más frecuente, boceto 10)
            if (Keyboard.Modifiers == ModifierKeys.Control && e.Key == Key.N)
            {
                e.Handled = true;
                Navegar(SeccionReservas);
                var reservas = paginas[SeccionReservas] as PaginaReservas;
                if (reservas != null) reservas.AbrirNuevaReserva();
                return;
            }

            if (Keyboard.Modifiers == ModifierKeys.Control)
            {
                int indice = -1;
                if (e.Key >= Key.D1 && e.Key <= Key.D5) indice = e.Key - Key.D1;
                else if (e.Key >= Key.NumPad1 && e.Key <= Key.NumPad5) indice = e.Key - Key.NumPad1;

                if (indice >= 0)
                {
                    Navegar(indice);
                    e.Handled = true;
                }
            }
        }

        // ===== Ajustes, Ayuda y Salir =====

        private void btnAjustes_Click(object sender, RoutedEventArgs e)
        {
            VentanaDialogo.Informar("Ajustes",
                "Las preferencias (tamaño de letra, tema de colores e idioma) estarán disponibles en la entrega final.",
                "Mientras tanto, la información de autoría está en Ayuda › Acerca de.");
        }

        private void btnAyuda_Click(object sender, RoutedEventArgs e)
        {
            MostrarAyuda();
        }

        // Ayuda sensible al contexto: se abre en la tarea de la sección actual
        private void MostrarAyuda()
        {
            VentanaAyuda.Abrir(VentanaAyuda.TemaDeSeccion(seccionActual));
        }

        private void btnSalir_Click(object sender, RoutedEventArgs e)
        {
            Close(); // la confirmación se pide en Window_Closing, así también vale para la X de la ventana
        }

        // Cierre con confirmación (RF-03, boceto 09). Si alguna ficha se está editando, se ofrecen tres salidas
        // («Volver / Descartar / Guardar»); si no, se pregunta si se quiere cerrar la sesión.
        private void Window_Closing(object sender, CancelEventArgs e)
        {
            if (cierreConfirmado) return;

            for (int i = 0; i < paginas.Length; i++)
            {
                var ficha = paginas[i] as IFichaEditable;
                if (ficha == null || ficha.FichaEnEdicion == null) continue;

                Navegar(i);   // se enseña la ficha de la que se habla
                RespuestaCambios r = VentanaDialogo.CambiosSinGuardar(
                    "Has modificado " + ficha.FichaEnEdicion + " y no has guardado los cambios.");
                if (r == RespuestaCambios.Volver || (r == RespuestaCambios.Guardar && !ficha.GuardarFicha()))
                {
                    e.Cancel = true;
                    MostrarEstado(r == RespuestaCambios.Volver ? "Sigues en la aplicación." :
                        "No se ha podido guardar: corrige los campos marcados en rojo.");
                    return;
                }
                if (r == RespuestaCambios.Descartar) ficha.DescartarFicha();
            }

            bool salir = VentanaDialogo.Preguntar("Salir de la aplicación", TipoDialogo.Salir,
                "¿Quieres cerrar la sesión de " + usuario.NombreCompleto + " y salir?",
                "No hay cambios pendientes de guardar. En este prototipo los datos de la sesión no se conservan al cerrar.",
                "Cancelar", "Salir", VentanaDialogo.IconoSalir, false);

            if (salir)
            {
                cierreConfirmado = true;
                Application.Current.Shutdown();   // cierra también la ayuda si está abierta
            }
            else
            {
                e.Cancel = true;
            }
        }

        // ===== Notificación de éxito no modal (boceto 09) =====

        private DispatcherTimer temporizadorNotificacion;
        private Action accionDeshacer;

        /// <summary>
        /// Muestra una notificación verde que no bloquea el trabajo y se cierra sola a los 5 segundos.
        /// Si se pasa <paramref name="deshacer"/>, ofrece el enlace «Deshacer» (control y libertad del usuario).
        /// </summary>
        public void Notificar(string titulo, Action deshacer = null)
        {
            lblNotificacion.Text = titulo;
            accionDeshacer = deshacer;
            tbDeshacer.Visibility = deshacer != null ? Visibility.Visible : Visibility.Collapsed;
            pnlNotificacion.Visibility = Visibility.Visible;

            if (temporizadorNotificacion == null)
            {
                temporizadorNotificacion = new DispatcherTimer { Interval = TimeSpan.FromSeconds(5) };
                temporizadorNotificacion.Tick += (s, e) => OcultarNotificacion();
            }
            temporizadorNotificacion.Stop();   // si ya había una, se reinicia la cuenta
            temporizadorNotificacion.Start();
        }

        private void OcultarNotificacion()
        {
            if (temporizadorNotificacion != null) temporizadorNotificacion.Stop();
            pnlNotificacion.Visibility = Visibility.Collapsed;
            accionDeshacer = null;
        }

        private void lnkDeshacer_Click(object sender, RoutedEventArgs e)
        {
            Action deshacer = accionDeshacer;
            OcultarNotificacion();
            if (deshacer != null) deshacer();
        }

        private void btnCerrarNotificacion_Click(object sender, RoutedEventArgs e)
        {
            OcultarNotificacion();
        }

        // Con el ratón encima la notificación no se cierra: el usuario tiene el control (y tiempo de pulsar «Deshacer»)
        private void pnlNotificacion_MouseEnter(object sender, MouseEventArgs e)
        {
            if (temporizadorNotificacion != null) temporizadorNotificacion.Stop();
        }

        private void pnlNotificacion_MouseLeave(object sender, MouseEventArgs e)
        {
            if (temporizadorNotificacion != null && pnlNotificacion.Visibility == Visibility.Visible)
                temporizadorNotificacion.Start();   // vuelve a contar 5 segundos
        }
    }
}
