using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Win32;
using CampingSierraVerde.Modelo;
using CampingSierraVerde.Ventanas;

namespace CampingSierraVerde.Paginas
{
    /// <summary>Fila del listado: los datos del alojamiento y su precio de hoy, que sale de las tarifas.</summary>
    public class FilaAlojamiento
    {
        public Alojamiento Alojamiento { get; set; }
        public string Codigo { get { return Alojamiento.Codigo; } }
        public string Categoria { get { return Alojamiento.Categoria; } }
        public int Capacidad { get { return Alojamiento.CapacidadMaxima; } }
        public int Tamanio { get { return Alojamiento.Tamanio; } }
        public EstadoAlojamiento Estado { get { return Alojamiento.Estado; } }
        public string EstadoTexto { get { return Alojamiento.EstadoTexto; } }
        public decimal Precio { get; set; }
        public string PrecioTexto { get; set; }
    }

    /// <summary>Fila de la tabla de tarifas de la ficha.</summary>
    public class FilaTarifa
    {
        public string Temporada { get; set; }
        public string Fechas { get; set; }
        public string Precio { get; set; }
    }

    /// <summary>
    /// Sección Alojamientos (boceto 04, sin plano): listado de parcelas o bungalows con búsqueda y filtros y
    /// ficha maestro-detalle. Requisitos: RF-08, RF-09, RF-10, RF-12 y la consulta de tarifas de RF-11.
    /// </summary>
    public partial class PaginaAlojamientos : Page, IFichaEditable
    {
        private enum Modo { Consulta, Alta, Edicion }

        private const int SeccionReservas = 2;
        private const string CualquierEstado = "Todos";
        private static readonly string[] EquipamientoBase =
        {
            "Menaje completo", "Microondas", "Lavavajillas", "Ropa de cama y toallas",
            "Wifi", "Aire acondicionado", "Cuna bajo petición"
        };
        private static readonly Regex CodigoParcela = new Regex(@"^P\d{2}$");
        private static readonly Regex CodigoBungalow = new Regex(@"^B\d{1,2}$");

        private readonly DatosCamping datos;
        private readonly CultureInfo espanol = CultureInfo.GetCultureInfo("es-ES");
        private readonly List<CheckBox> casillasEquipamiento = new List<CheckBox>();

        private Modo modo = Modo.Consulta;
        private Alojamiento enFicha;                        // el que se muestra o se edita (null en un alta)
        private List<Uri> fotosEnFicha = new List<Uri>();   // copia: solo se guarda al pulsar Guardar
        private int fotoActual;
        private bool modificada;          // hay cambios sin guardar en la ficha (Guardar y Cancelar dependen de ello)
        private bool cargando;

        public PaginaAlojamientos(DatosCamping d)
        {
            InitializeComponent();
            datos = d;

            cbCapacidad.Items.Add("Todas");
            foreach (int n in new[] { 2, 3, 4, 6 }) cbCapacidad.Items.Add(n + " o más");
            cbCapacidad.SelectedIndex = 0;

            cbEstado.Items.Add(CualquierEstado);
            cbEstado.Items.Add("Solo libres");
            foreach (EstadoAlojamiento e in Enum.GetValues(typeof(EstadoAlojamiento)))
                if (e != EstadoAlojamiento.Libre) cbEstado.Items.Add(e.ATexto());
            cbEstado.SelectedIndex = 0;

            foreach (EstadoAlojamiento e in Enum.GetValues(typeof(EstadoAlojamiento))) cbEstadoFicha.Items.Add(e.ATexto());

            CrearCasillasEquipamiento();
            ActualizarLista(null);
        }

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

        // El estado de los alojamientos cambia desde Inicio y Reservas (check-in y check-out)
        private void Page_Loaded(object sender, RoutedEventArgs e)
        {
            if (modo == Modo.Consulta) ActualizarLista(enFicha);
        }

        private bool VerBungalows
        {
            get { return rbBungalows.IsChecked == true; }
        }

        // =====================================================================
        // Preparación
        // =====================================================================

        // GUI dinámica (sesión 5): una casilla por elemento de equipamiento
        private void CrearCasillasEquipamiento()
        {
            var elementos = new List<string>(EquipamientoBase);
            foreach (Bungalow b in datos.Alojamientos.OfType<Bungalow>())
                foreach (string e in b.Equipamiento)
                    if (!elementos.Contains(e)) elementos.Add(e);

            pnlEquipamiento.Children.Clear();
            casillasEquipamiento.Clear();
            foreach (string e in elementos)
            {
                var c = new CheckBox { Content = e, Tag = e, Margin = new Thickness(3, 3, 10, 3) };
                c.Click += Campo_Cambiado;
                casillasEquipamiento.Add(c);
                pnlEquipamiento.Children.Add(c);
            }
        }

        // Las categorías salen de las tarifas: así toda categoría elegida tiene precio
        private List<string> CategoriasDe(bool bungalows)
        {
            return datos.Tarifas.Select(t => t.Categoria).Distinct()
                .Where(c => c.StartsWith("Bungalow") == bungalows)
                .OrderBy(c => c).ToList();
        }

        private void RellenarUbicaciones()
        {
            cbUbicacion.ItemsSource = datos.Alojamientos.Select(a => a.Ubicacion)
                .Where(u => !string.IsNullOrWhiteSpace(u)).Distinct().OrderBy(u => u).ToList();
        }

        private decimal? PrecioHoy(Alojamiento a)
        {
            return datos.PrecioNoche(a.Categoria, DatosCamping.TemporadaDe(datos.Hoy));
        }

        // =====================================================================
        // Listado: tipo, búsqueda y filtros (RF-08)
        // =====================================================================

        private void ActualizarLista(Alojamiento seleccionar)
        {
            if (datos == null) return;
            string texto = txtBuscar.Text.Trim();
            int capacidad = cbCapacidad.SelectedIndex <= 0 ? 0 : new[] { 0, 2, 3, 4, 6 }[cbCapacidad.SelectedIndex];
            string estado = cbEstado.SelectedItem as string;
            bool bungalows = VerBungalows;

            List<Alojamiento> delTipo = datos.Alojamientos.Where(a => (a is Bungalow) == bungalows).ToList();
            List<FilaAlojamiento> filas = delTipo
                .Where(a => CoincideBusqueda(a, texto))
                .Where(a => a.CapacidadMaxima >= capacidad)
                .Where(a => estado == null || estado == CualquierEstado ||
                            (estado == "Solo libres" ? a.Estado == EstadoAlojamiento.Libre : a.EstadoTexto == estado))
                .OrderBy(a => a.Codigo.Length).ThenBy(a => a.Codigo)
                .Select(a =>
                {
                    decimal? precio = PrecioHoy(a);
                    return new FilaAlojamiento
                    {
                        Alojamiento = a,
                        Precio = precio ?? 0,
                        PrecioTexto = precio.HasValue ? precio.Value.ToString("0.##", espanol) + " €" : "—"
                    };
                })
                .ToList();

            dgAlojamientos.ItemsSource = filas;
            dgAlojamientos.Items.Refresh();

            int libres = delTipo.Count(a => a.Estado == EstadoAlojamiento.Libre);
            string nombreTipo = bungalows ? "bungalows" : "parcelas";
            lblRecuento.Text = filas.Count + " de " + delTipo.Count + " " + nombreTipo + " · " + libres +
                               (libres == 1 ? " libre" : " libres") + " · precios de temporada " +
                               DatosCamping.TemporadaDe(datos.Hoy).ATexto().ToLower() + " · doble clic para editar";
            lblAnadir.Text = bungalows ? "Añadir bungalow" : "Añadir parcela";
            btnAnadir.ToolTip = bungalows ? "Dar de alta un bungalow nuevo" : "Dar de alta una parcela nueva";

            FilaAlojamiento fila = filas.FirstOrDefault(f => f.Alojamiento == seleccionar) ?? filas.FirstOrDefault();
            dgAlojamientos.SelectedItem = fila;
            if (fila != null) dgAlojamientos.ScrollIntoView(fila);
            MostrarFicha(fila == null ? null : fila.Alojamiento);
        }

        private bool CoincideBusqueda(Alojamiento a, string texto)
        {
            if (texto.Length == 0) return true;
            CompareOptions opciones = CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace;
            foreach (string campo in new[] { a.Codigo, a.Categoria, a.Ubicacion, a.Nombre })
                if (campo != null && espanol.CompareInfo.IndexOf(campo, texto, opciones) >= 0) return true;
            return false;
        }

        private void Tipo_Checked(object sender, RoutedEventArgs e)
        {
            if (datos == null) return;
            ActualizarLista(null);
        }

        private void Filtro_Cambiado(object sender, RoutedEventArgs e)
        {
            if (lblBuscarPista != null)
                lblBuscarPista.Visibility = txtBuscar.Text.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
            if (datos == null) return;
            ActualizarLista(enFicha);
        }

        private void dgAlojamientos_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (modo != Modo.Consulta) return;
            var fila = dgAlojamientos.SelectedItem as FilaAlojamiento;
            MostrarFicha(fila == null ? null : fila.Alojamiento);
            if (fila != null && IsLoaded) Avisar(fila.Alojamiento.Nombre + " seleccionado.");
        }

        private void dgAlojamientos_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (enFicha != null && modo == Modo.Consulta) btnEditar_Click(sender, e);
        }

        // =====================================================================
        // Ficha
        // =====================================================================

        private void MostrarFicha(Alojamiento a)
        {
            modo = Modo.Consulta;
            enFicha = a;
            bool hay = a != null;
            svFicha.Visibility = hay ? Visibility.Visible : Visibility.Collapsed;
            lblSinSeleccion.Visibility = hay ? Visibility.Collapsed : Visibility.Visible;
            if (hay)
            {
                CargarCampos(a, a is Bungalow);
                svFicha.ScrollToTop();
            }
            lblTituloFicha.Text = hay ? a.Nombre + " · " + a.Categoria : "Ficha del alojamiento";
            ActualizarModo();
        }

        private void CargarCampos(Alojamiento a, bool esBungalow)
        {
            cargando = true;

            pnlParcela.Visibility = esBungalow ? Visibility.Collapsed : Visibility.Visible;
            pnlBungalow.Visibility = esBungalow ? Visibility.Visible : Visibility.Collapsed;

            cbCategoria.ItemsSource = CategoriasDe(esBungalow);
            RellenarUbicaciones();

            txtCodigo.Text = a == null ? "" : a.Codigo;
            cbCategoria.SelectedItem = a == null ? null : a.Categoria;
            cbEstadoFicha.SelectedIndex = (int)(a == null ? EstadoAlojamiento.Libre : a.Estado);
            numTamanio.Valor = a == null ? (esBungalow ? 30 : 60) : a.Tamanio;
            numCapacidad.Valor = a == null ? 4 : a.CapacidadMaxima;
            numEstancia.Valor = a == null ? (esBungalow ? 2 : 0) : a.EstanciaMinima;
            cbUbicacion.Text = a == null ? "" : a.Ubicacion;
            txtObservaciones.Text = a == null ? "" : a.Observaciones;

            var p = a as Parcela;
            chkAgua.IsChecked = p != null && p.Agua;
            chkLuz.IsChecked = p != null && p.Luz;
            chkDesague.IsChecked = p != null && p.Desague;
            chkSetos.IsChecked = p != null && p.Setos;
            chkSombra.IsChecked = p != null && p.Sombra;

            var b = a as Bungalow;
            foreach (CheckBox c in casillasEquipamiento) c.IsChecked = b != null && b.Equipamiento.Contains((string)c.Tag);
            txtDescripcion.Text = b == null ? "" : b.Descripcion;
            fotosEnFicha = b == null ? new List<Uri>() : new List<Uri>(b.Fotos);
            fotoActual = 0;
            MostrarFotos();

            LimpiarErrores();
            cargando = false;
            ActualizarTarifas();
        }

        private void ActualizarTarifas()
        {
            string categoria = cbCategoria.SelectedItem as string;
            Temporada actual = DatosCamping.TemporadaDe(datos.Hoy);
            var fechas = new Dictionary<Temporada, string>
            {
                { Temporada.Baja, "oct – mar" }, { Temporada.Media, "abr – jun · sep" }, { Temporada.Alta, "jul – ago" }
            };
            dgTarifas.ItemsSource = Enum.GetValues(typeof(Temporada)).Cast<Temporada>().Select(t =>
            {
                decimal? precio = categoria == null ? null : datos.PrecioNoche(categoria, t);
                return new FilaTarifa
                {
                    Temporada = t.ATexto() + (t == actual ? " (ahora)" : ""),
                    Fechas = fechas[t],
                    Precio = precio.HasValue ? precio.Value.ToString("0.##", espanol) + " €" : "—"
                };
            }).ToList();
        }

        private void ActualizarModo()
        {
            bool editando = modo != Modo.Consulta;
            bool hay = enFicha != null;

            pnlLista.IsEnabled = !editando;
            btnEditar.IsEnabled = hay;
            btnEliminar.IsEnabled = hay;

            foreach (Control c in new Control[]
                     { txtCodigo, cbCategoria, numTamanio, numCapacidad, numEstancia, cbUbicacion, txtObservaciones,
                       chkAgua, chkLuz, chkDesague, chkSetos, chkSombra, txtDescripcion })
                c.IsEnabled = editando;
            foreach (CheckBox c in casillasEquipamiento) c.IsEnabled = editando;
            pnlBotonesFotos.Visibility = editando ? Visibility.Visible : Visibility.Collapsed;

            btnCancelar.IsEnabled = editando;
            bool valida = editando && Validar();
            btnGuardar.IsEnabled = valida && modificada;   // Guardar se activa al modificar algo (boceto 04)
            if (modo == Modo.Alta) LimpiarErrores();

            // «Reservar» solo tiene sentido al consultar un alojamiento que ya existe
            btnReservar.Visibility = !editando && hay ? Visibility.Visible : Visibility.Collapsed;
            if (hay)
            {
                lblReservar.Text = "Reservar";   // texto corto: los cuatro botones caben en la ficha
                btnReservar.ToolTip = "Abrir el formulario de nueva reserva con " + enFicha.Nombre + " ya elegido";
            }

            if (modo == Modo.Alta)
                lblModo.Text = "Rellena los campos marcados con * y pulsa Guardar.";
            else if (modo == Modo.Edicion)
                lblModo.Text = "Editando: los cambios no se aplican hasta pulsar Guardar.";
            else
                lblModo.Text = "";
        }

        // =====================================================================
        // Estado (RF-12): se cambia al momento, sin pasar a edición
        // =====================================================================

        private void cbEstadoFicha_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (cargando || cbEstadoFicha.SelectedIndex < 0) return;
            var nuevo = (EstadoAlojamiento)cbEstadoFicha.SelectedIndex;
            if (modo != Modo.Consulta || enFicha == null || enFicha.Estado == nuevo) return;

            // Prevención de errores: marcar libre un alojamiento con clientes dentro
            Reserva enCurso = datos.Reservas.FirstOrDefault(r => r.Alojamiento == enFicha && r.Estado == EstadoReserva.EnCurso);
            if (enCurso != null && nuevo == EstadoAlojamiento.Libre)
            {
                if (!VentanaDialogo.Preguntar("Cambiar estado", TipoDialogo.Aviso,
                        enFicha.Nombre + " tiene una estancia en curso (" + enCurso.Codigo + ", " + enCurso.Titular +
                        ", hasta el " + enCurso.FechaSalida.ToString("dd/MM") + "). ¿Quieres marcar su estado como Libre de todos modos?",
                        "Si los clientes ya se han ido, es mejor registrar su salida en Reservas (check-out).",
                        "Volver", "Marcar como libre", VentanaDialogo.IconoAceptar, false))
                {
                    cargando = true;
                    cbEstadoFicha.SelectedIndex = (int)enFicha.Estado;
                    cargando = false;
                    return;
                }
            }

            enFicha.Estado = nuevo;
            Alojamiento a = enFicha;
            ActualizarLista(a);
            Avisar("Estado de " + a.Nombre + " cambiado a «" + a.EstadoTexto + "».");
        }

        // =====================================================================
        // Fotos de los bungalows (sesión 4: OpenFileDialog)
        // =====================================================================

        private void MostrarFotos()
        {
            if (fotosEnFicha.Count == 0) fotoActual = 0;
            else fotoActual = Math.Max(0, Math.Min(fotoActual, fotosEnFicha.Count - 1));

            try
            {
                imgFoto.Source = fotosEnFicha.Count == 0 ? null : new BitmapImage(fotosEnFicha[fotoActual]);
            }
            catch (Exception)
            {
                imgFoto.Source = null;
            }

            lstMiniaturas.ItemsSource = null;
            lstMiniaturas.ItemsSource = fotosEnFicha;
            lstMiniaturas.SelectedIndex = fotosEnFicha.Count == 0 ? -1 : fotoActual;
            lblFotos.Text = fotosEnFicha.Count == 0 ? "Sin fotos" : "Foto " + (fotoActual + 1) + " de " + fotosEnFicha.Count;
            btnFotoAnterior.IsEnabled = fotoActual > 0;
            btnFotoSiguiente.IsEnabled = fotoActual < fotosEnFicha.Count - 1;
            btnQuitarFoto.IsEnabled = fotosEnFicha.Count > 0;
        }

        private void btnFotoAnterior_Click(object sender, RoutedEventArgs e)
        {
            fotoActual--;
            MostrarFotos();
        }

        private void btnFotoSiguiente_Click(object sender, RoutedEventArgs e)
        {
            fotoActual++;
            MostrarFotos();
        }

        private void lstMiniaturas_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (lstMiniaturas.SelectedIndex >= 0 && lstMiniaturas.SelectedIndex != fotoActual)
            {
                fotoActual = lstMiniaturas.SelectedIndex;
                MostrarFotos();
            }
        }

        private void btnAnadirFoto_Click(object sender, RoutedEventArgs e)
        {
            var abrirDialog = new OpenFileDialog();
            abrirDialog.Title = "Añadir una foto del bungalow";
            abrirDialog.Filter = "Imágenes|*.jpg;*.jpeg;*.gif;*.bmp;*.png";
            if (abrirDialog.ShowDialog() != true) return;
            try
            {
                var foto = new Uri(abrirDialog.FileName, UriKind.Absolute);
                new BitmapImage(foto);   // comprueba que es una imagen válida antes de añadirla
                fotosEnFicha.Add(foto);
                MarcarModificada();
                fotoActual = fotosEnFicha.Count - 1;
                MostrarFotos();
                Avisar("Foto añadida. Pulsa Guardar para conservarla.");
            }
            catch (Exception)
            {
                VentanaDialogo.Error("Añadir foto",
                    "No se ha podido abrir la imagen «" + System.IO.Path.GetFileName(abrirDialog.FileName) + "».",
                    "Comprueba que es una imagen JPG, PNG, GIF o BMP y que no está dañada. Las demás fotos se conservan.");
            }
        }

        private void btnQuitarFoto_Click(object sender, RoutedEventArgs e)
        {
            if (fotosEnFicha.Count == 0) return;
            fotosEnFicha.RemoveAt(fotoActual);
            MarcarModificada();
            MostrarFotos();
            Avisar("Foto quitada de la galería. Pulsa Guardar para conservar el cambio.");
        }

        // =====================================================================
        // Acciones: Añadir, Editar, Eliminar
        // =====================================================================

        private void btnAnadir_Click(object sender, RoutedEventArgs e)
        {
            bool bungalow = VerBungalows;
            modo = Modo.Alta;
            modificada = false;
            enFicha = null;
            svFicha.Visibility = Visibility.Visible;
            lblSinSeleccion.Visibility = Visibility.Collapsed;
            CargarCampos(null, bungalow);
            txtCodigo.Text = NuevoCodigo(bungalow);   // propuesta: el siguiente código libre
            lblTituloFicha.Text = bungalow ? "Nuevo bungalow" : "Nueva parcela";
            ActualizarModo();
            txtCodigo.Focus();
            Avisar("Alta de " + (bungalow ? "bungalow" : "parcela") + ": rellena la ficha y pulsa Guardar.");
        }

        private void btnEditar_Click(object sender, RoutedEventArgs e)
        {
            if (enFicha == null) return;
            modo = Modo.Edicion;
            modificada = false;
            lblTituloFicha.Text = "Editando " + enFicha.Nombre;
            ActualizarModo();
            txtCodigo.Focus();
            Avisar("Editando " + enFicha.Nombre + ".");
        }

        private void btnEliminar_Click(object sender, RoutedEventArgs e)
        {
            Alojamiento a = enFicha;
            if (a == null) return;

            // No se puede eliminar un alojamiento con reservas pendientes: se dice cuáles y qué hacer
            List<Reserva> pendientes = datos.Reservas
                .Where(r => r.Alojamiento == a && (r.Estado == EstadoReserva.Confirmada ||
                            r.Estado == EstadoReserva.PendienteDePago || r.Estado == EstadoReserva.EnCurso))
                .OrderBy(r => r.FechaEntrada).ToList();
            if (pendientes.Count > 0)
            {
                VentanaDialogo.Error("No se puede eliminar el alojamiento",
                    "No se puede eliminar " + a.Nombre + " porque tiene " + pendientes.Count +
                    (pendientes.Count == 1 ? " reserva pendiente" : " reservas pendientes") + ":\n• " +
                    string.Join("\n• ", pendientes.Select(r => r.Codigo + " · " + r.Titular + " · del " +
                        r.FechaEntrada.ToString("dd/MM") + " al " + r.FechaSalida.ToString("dd/MM"))),
                    "Cancélalas o cámbialas de alojamiento en Reservas y vuelve a intentarlo. No se ha borrado nada.");
                Avisar(a.Nombre + " no se ha eliminado: tiene reservas pendientes.");
                return;
            }

            if (!VentanaDialogo.ConfirmarPeligro("Eliminar alojamiento",
                    "¿Seguro que quieres eliminar " + a.Nombre + " (" + a.Categoria + ")? " +
                    "Dejará de aparecer en el listado y no se podrá reservar.",
                    "Eliminar"))
            {
                Avisar("Eliminación cancelada: " + a.Nombre + " sigue en la lista.");
                return;
            }

            datos.Alojamientos.Remove(a);
            ActualizarLista(null);
            Avisar(a.Nombre + " se ha eliminado.");
        }

        private string NuevoCodigo(bool bungalow)
        {
            string prefijo = bungalow ? "B" : "P";
            int mayor = 0;
            foreach (Alojamiento a in datos.Alojamientos)
            {
                int n;
                if (a.Codigo.StartsWith(prefijo) && int.TryParse(a.Codigo.Substring(1), out n) && n > mayor) mayor = n;
            }
            return prefijo + (bungalow ? (mayor + 1).ToString() : (mayor + 1).ToString("00"));
        }

        private void MarcarModificada()
        {
            modificada = true;
            btnGuardar.IsEnabled = Validar();
        }

        // =====================================================================
        // Validación en línea
        // =====================================================================

        private void Campo_Cambiado(object sender, RoutedEventArgs e)
        {
            if (cargando || modo == Modo.Consulta) return;
            if (sender == cbCategoria) ActualizarTarifas();
            MarcarModificada();
        }

        private void Numero_Cambiado(object sender, EventArgs e)
        {
            Campo_Cambiado(sender, new RoutedEventArgs());
        }

        private bool EsBungalowEnFicha
        {
            get { return pnlBungalow.Visibility == Visibility.Visible; }
        }

        private bool Validar()
        {
            bool ok = true;
            bool bungalow = EsBungalowEnFicha;
            string codigo = txtCodigo.Text.Trim().ToUpper();

            string errorCodigo = null;
            if (codigo.Length == 0) errorCodigo = "Escribe el código.";
            else if (!(bungalow ? CodigoBungalow : CodigoParcela).IsMatch(codigo))
                errorCodigo = bungalow ? "El código de un bungalow es B y un número, por ejemplo B6."
                                       : "El código de una parcela es P y dos cifras, por ejemplo P16.";
            else if (datos.Alojamientos.Any(a => a != enFicha && a.Codigo == codigo))
                errorCodigo = "Ya existe un alojamiento con el código " + codigo + ".";
            ok &= Marcar(txtCodigo, errCodigo, errorCodigo);

            string categoria = cbCategoria.SelectedItem as string;
            ok &= Marcar(cbCategoria, errCategoria, categoria == null ? "Elige la categoría." : null);

            // En los bungalows la categoría dice las plazas: la capacidad no puede superarlas
            string errorCapacidad = null;
            Match plazas = categoria == null ? Match.Empty : Regex.Match(categoria, @"(\d+) plazas");
            if (plazas.Success && numCapacidad.Valor > int.Parse(plazas.Groups[1].Value))
                errorCapacidad = "Un «" + categoria + "» admite como máximo " + plazas.Groups[1].Value + " personas.";
            ok &= MarcarTexto(errCapacidad, errorCapacidad);

            return ok;
        }

        private bool Marcar(Control campo, TextBlock lblError, string error)
        {
            if (error == null) campo.ClearValue(Control.BorderBrushProperty);
            else campo.BorderBrush = (Brush)FindResource("BrushError");
            return MarcarTexto(lblError, error);
        }

        private static bool MarcarTexto(TextBlock lblError, string error)
        {
            lblError.Text = error == null ? "" : "✖ " + error;   // ✖ + texto, no solo color (RNF-05)
            lblError.Visibility = error == null ? Visibility.Collapsed : Visibility.Visible;
            return error == null;
        }

        private void LimpiarErrores()
        {
            foreach (Control c in new Control[] { txtCodigo, cbCategoria }) c.ClearValue(Control.BorderBrushProperty);
            foreach (TextBlock t in new[] { errCodigo, errCategoria, errCapacidad }) MarcarTexto(t, null);
        }

        // =====================================================================
        // Guardar, cancelar y reservar
        // =====================================================================

        private void btnGuardar_Click(object sender, RoutedEventArgs e)
        {
            if (!Validar()) return;

            bool esAlta = modo == Modo.Alta;
            bool bungalow = EsBungalowEnFicha;
            Alojamiento a = esAlta ? (bungalow ? (Alojamiento)new Bungalow() : new Parcela()) : enFicha;

            a.Codigo = txtCodigo.Text.Trim().ToUpper();
            a.Categoria = (string)cbCategoria.SelectedItem;
            a.Estado = (EstadoAlojamiento)Math.Max(0, cbEstadoFicha.SelectedIndex);
            a.Tamanio = numTamanio.Valor;
            a.CapacidadMaxima = numCapacidad.Valor;
            a.EstanciaMinima = numEstancia.Valor;
            a.Ubicacion = cbUbicacion.Text.Trim();
            a.Observaciones = txtObservaciones.Text.Trim();

            var p = a as Parcela;
            if (p != null)
            {
                p.Agua = chkAgua.IsChecked == true;
                p.Luz = chkLuz.IsChecked == true;
                p.Desague = chkDesague.IsChecked == true;
                p.Setos = chkSetos.IsChecked == true;
                p.Sombra = chkSombra.IsChecked == true;
            }
            var b = a as Bungalow;
            if (b != null)
            {
                b.Equipamiento = casillasEquipamiento.Where(c => c.IsChecked == true).Select(c => (string)c.Tag).ToList();
                b.Descripcion = txtDescripcion.Text.Trim();
                b.Fotos = new List<Uri>(fotosEnFicha);
            }

            if (esAlta) datos.Alojamientos.Add(a);

            modo = Modo.Consulta;
            txtBuscar.Text = "";   // que se vea lo que se acaba de guardar
            cbCapacidad.SelectedIndex = 0;
            cbEstado.SelectedIndex = 0;
            ActualizarLista(a);
            Avisar(esAlta ? "Alta de " + a.Nombre + " completada." : "Cambios de " + a.Nombre + " guardados.");
            // Notificación verde no modal; en un alta se puede deshacer (boceto 09)
            if (Principal != null)
                Principal.Notificar(esAlta ? "Alta de " + a.Nombre + " completada" : "Cambios de " + a.Nombre + " guardados correctamente",
                                    esAlta ? (Action)(() => DeshacerAlta(a)) : null);
        }

        private void DeshacerAlta(Alojamiento a)
        {
            if (modo != Modo.Consulta)
            {
                VentanaDialogo.Informar("No se puede deshacer ahora", "Estás editando una ficha de alojamiento.",
                    "Guarda o cancela la edición y vuelve a intentarlo.");
                return;
            }
            if (datos.Reservas.Any(r => r.Alojamiento == a))
            {
                VentanaDialogo.Error("No se puede deshacer el alta", a.Nombre + " ya tiene reservas.",
                    "Si quieres quitarlo, cancela antes sus reservas y elimínalo desde la ficha.");
                return;
            }
            datos.Alojamientos.Remove(a);
            ActualizarLista(null);
            Avisar("Alta deshecha: " + a.Nombre + " ya no está en la lista.");
        }

        // ===== IFichaEditable: la ventana principal pregunta por los cambios sin guardar al salir =====

        public string FichaEnEdicion
        {
            get
            {
                if (modo == Modo.Consulta) return null;
                return modo == Modo.Alta ? "la ficha del alojamiento nuevo" : "la ficha de " + enFicha.Nombre;
            }
        }

        public bool GuardarFicha()
        {
            if (!Validar()) return false;
            btnGuardar_Click(this, new RoutedEventArgs());
            return modo == Modo.Consulta;
        }

        public void DescartarFicha()
        {
            Descartar();
        }

        private void btnCancelar_Click(object sender, RoutedEventArgs e)
        {
            // Prevención de errores: si hay cambios sin guardar, se pide confirmación antes de perderlos
            if (modificada && !VentanaDialogo.Preguntar("Descartar cambios", TipoDialogo.Aviso,
                    "Has hecho cambios en la ficha que todavía no se han guardado. ¿Quieres descartarlos?", null,
                    "Seguir editando", "Descartar", VentanaDialogo.IconoPapelera, false))
                return;
            Descartar();
        }

        private void Descartar()
        {
            modificada = false;
            bool eraAlta = modo == Modo.Alta;
            modo = Modo.Consulta;
            var fila = dgAlojamientos.SelectedItem as FilaAlojamiento;
            MostrarFicha(eraAlta ? (fila == null ? null : fila.Alojamiento) : enFicha);
            Avisar(eraAlta ? "Alta cancelada: no se ha añadido ningún alojamiento." : "Cambios descartados.");
        }

        private void btnReservar_Click(object sender, RoutedEventArgs e)
        {
            Alojamiento a = enFicha;
            MainWindow principal = Principal;
            if (a == null || principal == null) return;
            principal.IrASeccion(SeccionReservas);
            var pagina = principal.PaginaDe(SeccionReservas) as PaginaReservas;
            if (pagina != null) pagina.AbrirNuevaReserva(a, 1);
        }
    }
}
