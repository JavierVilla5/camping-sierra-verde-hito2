using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace CampingSierraVerde.Ventanas
{
    /// <summary>Un tema de la ayuda: una tarea con sus pasos numerados y un consejo.</summary>
    public class TemaAyuda
    {
        public string Id { get; set; }
        public string Titulo { get; set; }
        public string[] Pasos { get; set; }
        public string Consejo { get; set; }
    }

    /// <summary>Un paso numerado, para enlazarlo desde la plantilla.</summary>
    public class PasoAyuda
    {
        public int Numero { get; set; }
        public string Texto { get; set; }
    }

    /// <summary>
    /// Ayuda por tareas (boceto 10, RF-04). Ventana no modal y única: si ya está abierta, F1 solo cambia de tema
    /// y la trae al frente. Los textos están aquí, en el código, como el resto de datos de prueba.
    /// </summary>
    public partial class VentanaAyuda : Window
    {
        public const string TemaPrimerosPasos = "primeros";
        public const string TemaInicio = "inicio";
        public const string TemaAlojamientos = "alojamientos";
        public const string TemaCrearReserva = "crear-reserva";
        public const string TemaModificarReserva = "modificar-reserva";
        public const string TemaCheckIn = "check-in";
        public const string TemaMonitores = "monitores";
        public const string TemaActividades = "actividades";
        public const string TemaAtajos = "atajos";

        private static VentanaAyuda abierta;   // una sola ventana de ayuda

        private static readonly List<TemaAyuda> Temas = new List<TemaAyuda>
        {
            new TemaAyuda
            {
                Id = TemaPrimerosPasos, Titulo = "Primeros pasos",
                Pasos = new[]
                {
                    "Entra con tu usuario (la inicial de tu nombre y tu primer apellido, por ejemplo lmartin) y tu contraseña. Pulsa Intro para pasar de un campo a otro.",
                    "Arriba ves tu foto, tu nombre y la fecha de tu último acceso.",
                    "El menú de la izquierda lleva a cada sección; la que tienes abierta se ve en azul.",
                    "Las migas de pan (encima del contenido) dicen dónde estás; «Inicio» te devuelve al panel principal.",
                    "Ajustes, Ayuda y Salir están siempre arriba a la derecha, en cualquier pantalla."
                },
                Consejo = "Deja el ratón quieto sobre cualquier botón o campo para ver para qué sirve."
            },
            new TemaAyuda
            {
                Id = TemaInicio, Titulo = "El panel de Inicio",
                Pasos = new[]
                {
                    "Las cuatro tarjetas resumen el día: llegadas, salidas, ocupación de esta noche y actividades.",
                    "En «Próximas llegadas» selecciona un cliente y pulsa «Registrar llegada» cuando llegue a recepción.",
                    "«Ver reserva» (o doble clic en la fila) abre la ficha completa de la reserva.",
                    "«Avisos» recoge lo que requiere atención: limpiezas, reparaciones, cupos mínimos, pagos pendientes…",
                    "Las acciones rápidas abren directamente una reserva, un alta de actividad o de monitor."
                },
                Consejo = "Desde cualquier pantalla vuelves al Inicio con Ctrl+1."
            },
            new TemaAyuda
            {
                Id = TemaAlojamientos, Titulo = "Alojamientos y su estado",
                Pasos = new[]
                {
                    "Elige «Parcelas» o «Bungalows» arriba a la izquierda.",
                    "Busca por código, categoría o ubicación, o filtra por capacidad y estado («Solo libres»).",
                    "Selecciona un alojamiento para ver su ficha a la derecha.",
                    "Para cambiar su estado (libre, ocupado, en reparación o pendiente de limpieza), usa el desplegable «Estado» de la ficha: el cambio es inmediato.",
                    "Para modificar sus datos pulsa «Editar», cambia lo que necesites y pulsa «Guardar».",
                    "«Reservar» abre una reserva nueva con ese alojamiento ya elegido."
                },
                Consejo = "No se puede eliminar un alojamiento que tiene reservas pendientes: primero hay que cancelarlas o moverlas."
            },
            new TemaAyuda
            {
                Id = TemaCrearReserva, Titulo = "Crear una reserva",
                Pasos = new[]
                {
                    "Pulsa «Nueva reserva» en Inicio o en Reservas (Ctrl+N desde cualquier pantalla).",
                    "Elige el alojamiento y las fechas. Si no está libre, el sistema te avisa junto a las fechas; «Ver disponibilidad» muestra cuándo está ocupado.",
                    "Rellena los datos del cliente. Los campos con * son obligatorios.",
                    "Revisa el resumen de la derecha: noches, temporada y precio total.",
                    "Pulsa «Guardar reserva»; se activa cuando todo es correcto."
                },
                Consejo = "Puedes cambiar de alojamiento o de fechas sin perder los datos del cliente."
            },
            new TemaAyuda
            {
                Id = TemaModificarReserva, Titulo = "Modificar o cancelar una reserva",
                Pasos = new[]
                {
                    "En Reservas, busca la reserva por cliente, teléfono o código, o filtra por estado y alojamiento.",
                    "Selecciónala y pulsa «Ver / editar» (o haz doble clic en la fila).",
                    "Cambia lo que necesites y pulsa «Guardar reserva».",
                    "Para anularla, selecciónala y pulsa «Cancelar reserva»; se pide confirmación porque no se puede deshacer."
                },
                Consejo = "Las reservas canceladas o finalizadas se abren solo para consultar, para conservar el historial."
            },
            new TemaAyuda
            {
                Id = TemaCheckIn, Titulo = "Check-in y check-out",
                Pasos = new[]
                {
                    "Cuando el cliente llega, selecciona su reserva (en Inicio o en Reservas) y pulsa «Registrar llegada» o «Check-in».",
                    "Si el alojamiento no está listo o falta el pago, se te avisa antes de confirmar.",
                    "La reserva pasa a «En curso» y el alojamiento a «Ocupado».",
                    "Cuando se marcha, en Reservas pulsa «Check-out»: la reserva queda «Finalizada» y el alojamiento pendiente de limpieza."
                },
                Consejo = "Los botones solo se activan cuando la acción tiene sentido para la reserva seleccionada."
            },
            new TemaAyuda
            {
                Id = TemaMonitores, Titulo = "Monitores",
                Pasos = new[]
                {
                    "Busca por nombre o filtra por idioma.",
                    "Selecciona un monitor para ver su ficha, su foto y las actividades que tiene asignadas.",
                    "«Añadir» abre una ficha vacía; «Editar» permite cambiar la seleccionada. Marca idiomas y días con las casillas.",
                    "Pulsa «Guardar»: se activa cuando todos los campos son correctos.",
                    "«Eliminar» da de baja al monitor, con confirmación, y lo quita de sus actividades."
                },
                Consejo = "Si quitas días en los que el monitor tiene actividades, se te avisa antes de guardar."
            },
            new TemaAyuda
            {
                Id = TemaActividades, Titulo = "Actividades",
                Pasos = new[]
                {
                    "Busca por nombre, zona o monitor, o filtra por público.",
                    "Las actividades que no llegan al cupo mínimo llevan una etiqueta amarilla «mín.».",
                    "Para crear o modificar una, pulsa «Añadir» o «Editar»; marca los días y elige las horas en los desplegables.",
                    "Asigna monitores con el desplegable: solo aparecen los que trabajan todos los días marcados.",
                    "Pulsa «Guardar» cuando no quede ningún error."
                },
                Consejo = "La barra de inscritos se vuelve amarilla, con un aviso, cuando faltan personas para el cupo mínimo."
            },
            new TemaAyuda
            {
                Id = TemaAtajos, Titulo = "Atajos de teclado",
                Pasos = new[]
                {
                    "Ctrl+1 … Ctrl+5: Inicio, Alojamientos, Reservas, Monitores y Actividades.",
                    "Ctrl+N: nueva reserva desde cualquier pantalla.",
                    "F1: esta ayuda, abierta en la tarea de la pantalla en la que estás.",
                    "Intro: botón principal de la ventana (Entrar, Aceptar…). Esc: cerrar la ventana o el diálogo.",
                    "Flechas arriba y abajo: cambian el número en los selectores numéricos (cupos, ocupantes…)."
                },
                Consejo = "En el login, Intro en el usuario pasa a la contraseña."
            }
        };

        private VentanaAyuda()
        {
            InitializeComponent();
            lstTemas.ItemsSource = Temas;
        }

        /// <summary>Abre la ayuda (o la trae al frente si ya está abierta) en el tema indicado.</summary>
        public static void Abrir(string tema)
        {
            if (abierta == null)
            {
                abierta = new VentanaAyuda();
                abierta.Closed += (s, e) => abierta = null;
                abierta.Show();
            }
            if (abierta.WindowState == WindowState.Minimized) abierta.WindowState = WindowState.Normal;
            abierta.txtBuscar.Text = "";
            abierta.lstTemas.SelectedItem = Temas.FirstOrDefault(t => t.Id == tema) ?? Temas[0];
            abierta.Activate();
        }

        /// <summary>Tema de cada sección de la ventana principal (0 = Inicio … 4 = Actividades).</summary>
        public static string TemaDeSeccion(int seccion)
        {
            switch (seccion)
            {
                case 1: return TemaAlojamientos;
                case 2: return TemaCrearReserva;
                case 3: return TemaMonitores;
                case 4: return TemaActividades;
                default: return TemaInicio;
            }
        }

        private void lstTemas_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            var tema = lstTemas.SelectedItem as TemaAyuda;
            if (tema == null) return;
            lblTitulo.Text = tema.Titulo;
            icPasos.ItemsSource = tema.Pasos.Select((p, i) => new PasoAyuda { Numero = i + 1, Texto = p }).ToList();
            lblConsejo.Text = tema.Consejo;
        }

        // Buscador: deja en la lista los temas cuyo título o pasos contienen el texto (sin distinguir tildes)
        private void txtBuscar_TextChanged(object sender, TextChangedEventArgs e)
        {
            string texto = txtBuscar.Text.Trim();
            lblBuscarPista.Visibility = texto.Length == 0 ? Visibility.Visible : Visibility.Collapsed;

            CompareInfo comparador = CultureInfo.GetCultureInfo("es-ES").CompareInfo;
            CompareOptions opciones = CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace;
            List<TemaAyuda> encontrados = Temas.Where(t => texto.Length == 0 ||
                comparador.IndexOf(t.Titulo + " " + string.Join(" ", t.Pasos) + " " + t.Consejo, texto, opciones) >= 0).ToList();

            object anterior = lstTemas.SelectedItem;
            lstTemas.ItemsSource = encontrados;
            lstTemas.SelectedItem = encontrados.Contains(anterior) ? anterior : encontrados.FirstOrDefault();
            if (encontrados.Count == 0)
            {
                lblTitulo.Text = "No hay resultados";
                icPasos.ItemsSource = null;
                lblConsejo.Text = "Prueba con otra palabra, por ejemplo «reserva», «estado» o «foto».";
            }
        }

        private void btnAcercaDe_Click(object sender, RoutedEventArgs e)
        {
            VentanaAcercaDe.Mostrar(this);
        }

        private void btnCerrar_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.F1) e.Handled = true;   // F1 dentro de la ayuda no hace nada más
        }
    }
}
