using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace CampingSierraVerde.Ventanas
{
    /// <summary>Tipo de mensaje: decide el icono grande y su color.</summary>
    public enum TipoDialogo { Pregunta, Peligro, Aviso, Error, Informacion, Salir }

    /// <summary>Aspecto de un botón del diálogo: normal, principal (verde) o peligroso (rojo).</summary>
    public enum EstiloBoton { Normal, Principal, Peligro }

    /// <summary>Respuesta al diálogo de cambios sin guardar.</summary>
    public enum RespuestaCambios { Volver, Descartar, Guardar }

    /// <summary>Un botón del diálogo: verbo, icono y estilo.</summary>
    public class BotonDialogo
    {
        public string Texto { get; set; }
        public string Icono { get; set; }
        public EstiloBoton Estilo { get; set; }
        /// <summary>Se pulsa con Intro y recibe el foco al abrir (la opción segura).</summary>
        public bool PorDefecto { get; set; }

        public BotonDialogo(string texto, string icono, EstiloBoton estilo = EstiloBoton.Normal, bool porDefecto = false)
        {
            Texto = texto;
            Icono = icono;
            Estilo = estilo;
            PorDefecto = porDefecto;
        }
    }

    /// <summary>
    /// Cuadro de diálogo propio (boceto 09) con botones de verbos concretos. Los métodos estáticos
    /// cubren los casos de la aplicación: confirmar una acción destructiva, cambios sin guardar,
    /// salir, error e información. Cerrar con la X o con Esc equivale al primer botón («Volver»).
    /// </summary>
    public partial class VentanaDialogo : Window
    {
        // Glifos de Segoe MDL2 Assets
        public const string IconoVolver = "";
        public const string IconoPapelera = "";
        public const string IconoGuardar = "";
        public const string IconoCerrar = "";
        public const string IconoAceptar = "";
        public const string IconoSalir = "";

        private int respuesta = 0;   // por defecto, la primera opción (la segura)

        private VentanaDialogo(string titulo, TipoDialogo tipo, string mensaje, string detalle, BotonDialogo[] botones)
        {
            InitializeComponent();
            Title = titulo;
            lblMensaje.Text = mensaje;
            if (!string.IsNullOrEmpty(detalle))
            {
                lblDetalle.Text = detalle;
                lblDetalle.Visibility = Visibility.Visible;
            }
            MostrarIcono(tipo);
            CrearBotones(botones);
        }

        private void MostrarIcono(TipoDialogo tipo)
        {
            string glifo;
            string pincel = "BrushCorporativo";
            switch (tipo)
            {
                case TipoDialogo.Peligro: glifo = ""; pincel = "BrushError"; break;          // círculo con !
                case TipoDialogo.Aviso: glifo = ""; pincel = "BrushReparacion"; break;       // triángulo
                case TipoDialogo.Error: glifo = ""; pincel = "BrushError"; break;            // círculo con ✕
                case TipoDialogo.Informacion: glifo = ""; break;                             // i
                case TipoDialogo.Salir: glifo = ""; break;                                   // apagar
                default: glifo = ""; break;                                                  // ?
            }
            lblIcono.Text = glifo;
            lblIcono.Foreground = (Brush)FindResource(pincel);
        }

        // GUI dinámica (sesión 5): los botones se crean desde código según el caso
        private void CrearBotones(BotonDialogo[] botones)
        {
            for (int i = 0; i < botones.Length; i++)
            {
                BotonDialogo b = botones[i];
                var contenido = new StackPanel { Orientation = Orientation.Horizontal };
                contenido.Children.Add(new TextBlock
                {
                    Text = b.Icono, FontFamily = new FontFamily("Segoe MDL2 Assets"), FontSize = 14,
                    Margin = new Thickness(0, 0, 8, 0), VerticalAlignment = VerticalAlignment.Center
                });
                contenido.Children.Add(new TextBlock { Text = b.Texto, VerticalAlignment = VerticalAlignment.Center });

                var boton = new Button { Content = contenido, MinWidth = 110, Margin = new Thickness(8, 0, 0, 0), Tag = i };
                if (b.Estilo == EstiloBoton.Principal) boton.Style = (Style)FindResource("BotonPrincipal");
                else if (b.Estilo == EstiloBoton.Peligro) boton.Style = (Style)FindResource("BotonPeligro");
                boton.Margin = new Thickness(8, 0, 0, 0);
                boton.IsDefault = b.PorDefecto;
                boton.IsCancel = i == 0;   // Esc = primera opción
                boton.Click += Boton_Click;
                pnlBotones.Children.Add(boton);
                if (b.PorDefecto) Loaded += (s, e) => boton.Focus();
            }
        }

        private void Boton_Click(object sender, RoutedEventArgs e)
        {
            respuesta = (int)((Button)sender).Tag;
            DialogResult = true;
        }

        /// <summary>Ventana sobre la que se abre: la que está activa o, si no, la principal.</summary>
        private static Window Propietaria()
        {
            Window activa = Application.Current.Windows.OfType<Window>().FirstOrDefault(w => w.IsActive);
            return activa ?? Application.Current.Windows.OfType<MainWindow>().FirstOrDefault() ?? Application.Current.MainWindow;
        }

        /// <summary>Muestra el diálogo y devuelve el número del botón pulsado (0 si se cierra con X o Esc).</summary>
        public static int Mostrar(string titulo, TipoDialogo tipo, string mensaje, string detalle, params BotonDialogo[] botones)
        {
            var dialogo = new VentanaDialogo(titulo, tipo, mensaje, detalle, botones);
            Window propietaria = Propietaria();
            if (propietaria != null && propietaria.IsVisible) dialogo.Owner = propietaria;

            // Con la ventana principal detrás, se oscurece el fondo (figura/fondo), como en el boceto 06
            var principal = propietaria as MainWindow;
            if (principal != null) principal.Oscurecer(true);
            dialogo.ShowDialog();
            if (principal != null) principal.Oscurecer(false);
            return dialogo.respuesta;
        }

        // =====================================================================
        // Casos de uso del boceto 09
        // =====================================================================

        /// <summary>
        /// Confirmación de una acción destructiva: «Volver» es la opción por defecto y el botón peligroso va
        /// en rojo con papelera y el mismo verbo que en la pantalla de origen. Devuelve true si se confirma.
        /// </summary>
        public static bool ConfirmarPeligro(string titulo, string mensaje, string verbo)
        {
            return Mostrar(titulo, TipoDialogo.Peligro, mensaje, "Esta acción no se puede deshacer.",
                new BotonDialogo("Volver", IconoVolver, EstiloBoton.Normal, true),
                new BotonDialogo(verbo, IconoPapelera, EstiloBoton.Peligro)) == 1;
        }

        /// <summary>Pregunta con dos verbos concretos; devuelve true si se elige el segundo (la acción).</summary>
        public static bool Preguntar(string titulo, TipoDialogo tipo, string mensaje, string detalle,
                                     string verboNo, string verboSi, string iconoSi, bool siPorDefecto)
        {
            return Mostrar(titulo, tipo, mensaje, detalle,
                new BotonDialogo(verboNo, IconoVolver, EstiloBoton.Normal, !siPorDefecto),
                new BotonDialogo(verboSi, iconoSi, EstiloBoton.Principal, siPorDefecto)) == 1;
        }

        /// <summary>Cambios sin guardar: tres salidas claras en lugar de «Sí / No».</summary>
        public static RespuestaCambios CambiosSinGuardar(string mensaje)
        {
            int r = Mostrar("Cambios sin guardar", TipoDialogo.Aviso, mensaje, "¿Qué quieres hacer?",
                new BotonDialogo("Volver", IconoVolver, EstiloBoton.Normal, true),
                new BotonDialogo("Descartar", IconoPapelera),
                new BotonDialogo("Guardar", IconoGuardar, EstiloBoton.Principal));
            return r == 2 ? RespuestaCambios.Guardar : r == 1 ? RespuestaCambios.Descartar : RespuestaCambios.Volver;
        }

        /// <summary>Error en lenguaje del usuario: qué ha pasado y cómo solucionarlo.</summary>
        public static void Error(string titulo, string mensaje, string comoSolucionarlo)
        {
            Mostrar(titulo, TipoDialogo.Error, mensaje, comoSolucionarlo,
                new BotonDialogo("Aceptar", IconoAceptar, EstiloBoton.Principal, true));
        }

        /// <summary>Mensaje informativo con un único botón «Aceptar».</summary>
        public static void Informar(string titulo, string mensaje, string detalle = null)
        {
            Mostrar(titulo, TipoDialogo.Informacion, mensaje, detalle,
                new BotonDialogo("Aceptar", IconoAceptar, EstiloBoton.Principal, true));
        }
    }
}
