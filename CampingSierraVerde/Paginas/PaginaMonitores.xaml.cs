using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Win32;
using CampingSierraVerde.Modelo;
using CampingSierraVerde.Ventanas;

namespace CampingSierraVerde.Paginas
{
    /// <summary>
    /// Sección Monitores (boceto 07): lista con búsqueda y filtro por idioma y ficha del monitor
    /// (maestro-detalle). Alta, modificación y baja con confirmación sobre la lista en memoria.
    /// Requisitos: RF-22 (alta y baja), RF-23 (consulta y modificación), RF-24 (buscar y filtrar)
    /// y RF-25 (actividades asignadas).
    /// </summary>
    public partial class PaginaMonitores : Page, IFichaEditable
    {
        // Modos de la ficha: consultar el seleccionado, darlo de alta o modificarlo
        private enum Modo { Consulta, Alta, Edicion }

        private const string TodosLosIdiomas = "Todos";
        private const int SeccionActividades = 4;

        // Idiomas que se ofrecen siempre como casillas; se añaden los que vengan en los datos
        private static readonly string[] IdiomasBase = { "Español", "Inglés", "Francés", "Alemán", "Italiano" };

        // Formatos aceptados: 9 cifras (se admiten espacios y el prefijo +34) y un correo sencillo
        private static readonly Regex FormatoTelefono = new Regex(@"^(\+34)?[6789]\d{8}$");
        private static readonly Regex FormatoCorreo = new Regex(@"^[^@\s;]+@[^@\s;]+\.[^@\s;]+$");

        private readonly DatosCamping datos;
        private readonly CheckBox[] casillasDias;
        private readonly List<CheckBox> casillasIdiomas = new List<CheckBox>();

        private Modo modo = Modo.Consulta;
        private Monitor monitorEnFicha;   // el que se muestra o se edita (null en un alta)
        private Uri fotoEnFicha;          // foto elegida en la ficha; solo se guarda al pulsar Guardar
        private bool modificada;          // hay cambios sin guardar en la ficha (Guardar y Cancelar dependen de ello)
        private bool cargandoFicha;       // evita validar mientras se rellenan los campos desde código

        public PaginaMonitores(DatosCamping d)
        {
            InitializeComponent();
            datos = d;
            casillasDias = new CheckBox[]
            {
                chkLunes, chkMartes, chkMiercoles, chkJueves, chkViernes, chkSabado, chkDomingo
            };

            CrearCasillasIdiomas();
            RellenarFiltroIdiomas();
            RellenarFormaciones();
            ActualizarLista(null);
        }

        private MainWindow Principal
        {
            get { return Window.GetWindow(this) as MainWindow; }
        }

        private void Avisar(string mensaje)
        {
            if (Principal != null) Principal.MostrarEstado(mensaje);
        }

        // Al volver a la sección se refresca la ficha: en Actividades se pueden haber cambiado sus asignaciones
        private void Page_Loaded(object sender, RoutedEventArgs e)
        {
            if (modo != Modo.Consulta) return;
            Monitor seleccionado = dgMonitores.SelectedItem as Monitor;
            ActualizarLista(seleccionado);
            MostrarFicha(dgMonitores.SelectedItem as Monitor);
        }

        // =====================================================================
        // Preparación de controles
        // =====================================================================

        private List<string> IdiomasConocidos()
        {
            var idiomas = new List<string>(IdiomasBase);
            foreach (Monitor m in datos.Monitores)
                foreach (string idioma in m.Idiomas)
                    if (!idiomas.Contains(idioma)) idiomas.Add(idioma);
            return idiomas;
        }

        // GUI dinámica (sesión 5): una casilla por idioma, creadas desde código
        private void CrearCasillasIdiomas()
        {
            pnlIdiomas.Children.Clear();
            casillasIdiomas.Clear();
            foreach (string idioma in IdiomasConocidos())
            {
                var casilla = new CheckBox();
                casilla.Content = idioma;
                casilla.Tag = idioma;
                casilla.Margin = new Thickness(3, 4, 18, 4);
                casilla.Click += Campo_Cambiado;
                casillasIdiomas.Add(casilla);
                pnlIdiomas.Children.Add(casilla);
            }
        }

        private void RellenarFiltroIdiomas()
        {
            object anterior = cbIdioma.SelectedItem;
            cbIdioma.Items.Clear();
            cbIdioma.Items.Add(TodosLosIdiomas);
            foreach (string idioma in IdiomasConocidos()) cbIdioma.Items.Add(idioma);
            cbIdioma.SelectedItem = anterior != null && cbIdioma.Items.Contains(anterior) ? anterior : TodosLosIdiomas;
        }

        private void RellenarFormaciones()
        {
            cbFormacion.ItemsSource = datos.Monitores
                .Select(m => m.Formacion)
                .Where(f => !string.IsNullOrWhiteSpace(f))
                .Distinct()
                .OrderBy(f => f)
                .ToList();
        }

        // =====================================================================
        // Lista: búsqueda y filtro (RF-24)
        // =====================================================================

        /// <summary>Aplica la búsqueda y el filtro y deja seleccionado <paramref name="seleccionar"/> si sigue visible.</summary>
        private void ActualizarLista(Monitor seleccionar)
        {
            string texto = txtBuscar.Text.Trim();
            string idioma = cbIdioma.SelectedItem as string;

            List<Monitor> visibles = datos.Monitores
                .Where(m => CoincideBusqueda(m, texto))
                .Where(m => idioma == null || idioma == TodosLosIdiomas || m.Idiomas.Contains(idioma))
                .OrderBy(m => m.Nombre).ThenBy(m => m.Apellidos)
                .ToList();

            dgMonitores.ItemsSource = visibles;
            dgMonitores.Items.Refresh();

            lblRecuento.Text = visibles.Count + " de " + datos.Monitores.Count + " monitores";

            if (seleccionar != null && visibles.Contains(seleccionar)) dgMonitores.SelectedItem = seleccionar;
            else if (visibles.Count > 0) dgMonitores.SelectedIndex = 0;
            else MostrarFicha(null);

            if (dgMonitores.SelectedItem != null) dgMonitores.ScrollIntoView(dgMonitores.SelectedItem);
        }

        // Busca sin distinguir mayúsculas ni tildes («maria» encuentra «María»)
        private static bool CoincideBusqueda(Monitor m, string texto)
        {
            if (texto.Length == 0) return true;
            CompareInfo comparador = CultureInfo.GetCultureInfo("es-ES").CompareInfo;
            return comparador.IndexOf(m.NombreCompleto, texto,
                CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) >= 0;
        }

        private void txtBuscar_TextChanged(object sender, TextChangedEventArgs e)
        {
            lblBuscarPista.Visibility = txtBuscar.Text.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
            if (datos == null) return;
            ActualizarLista(dgMonitores.SelectedItem as Monitor);
        }

        private void cbIdioma_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (datos == null) return;
            ActualizarLista(dgMonitores.SelectedItem as Monitor);
        }

        private void dgMonitores_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (modo != Modo.Consulta) return;   // mientras se edita la lista está bloqueada
            MostrarFicha(dgMonitores.SelectedItem as Monitor);
        }

        // =====================================================================
        // Ficha: mostrar un monitor (RF-23) y sus actividades (RF-25)
        // =====================================================================

        private void MostrarFicha(Monitor m)
        {
            modo = Modo.Consulta;
            monitorEnFicha = m;

            bool hay = m != null;
            svFicha.Visibility = hay ? Visibility.Visible : Visibility.Collapsed;
            lblSinSeleccion.Visibility = hay ? Visibility.Collapsed : Visibility.Visible;

            if (hay) CargarCampos(m);
            svFicha.ScrollToTop();   // cada ficha se empieza a leer desde arriba
            lblTituloFicha.Text = hay ? "Ficha de " + m.NombreCompleto : "Ficha del monitor";
            ActualizarModo();
        }

        private void CargarCampos(Monitor m)
        {
            cargandoFicha = true;

            txtNombre.Text = m == null ? "" : m.Nombre;
            txtApellidos.Text = m == null ? "" : m.Apellidos;
            txtTelefonos.Text = m == null ? "" : string.Join("; ", m.Telefonos);
            txtCorreos.Text = m == null ? "" : string.Join("; ", m.Correos);
            cbFormacion.Text = m == null ? "" : m.Formacion;

            foreach (CheckBox c in casillasIdiomas)
                c.IsChecked = m != null && m.Idiomas.Contains((string)c.Tag);
            foreach (CheckBox c in casillasDias)
                c.IsChecked = m != null && m.DiasDisponibles.Contains((string)c.Tag);

            fotoEnFicha = m == null ? null : m.Foto;
            MostrarFoto(fotoEnFicha);

            // Actividades asignadas: nombre · días · horario
            List<Actividad> actividades = m == null ? new List<Actividad>() : datos.ActividadesDe(m);
            lstActividades.ItemsSource = actividades
                .Select(a => a.Nombre + "  ·  " + a.DiasTexto + "  ·  " + a.HorarioTexto)
                .DefaultIfEmpty(m == null ? "Las actividades se asignan desde la sección Actividades."
                                          : "No tiene actividades asignadas.")
                .ToList();
            lnkVerActividades.IsEnabled = actividades.Count > 0;

            LimpiarErrores();
            cargandoFicha = false;
        }

        private void MostrarFoto(Uri foto)
        {
            try
            {
                imgFoto.Source = foto == null ? null : new BitmapImage(foto);
            }
            catch (Exception)
            {
                imgFoto.Source = null;   // foto que ya no existe: se muestra el recuadro vacío
            }
        }

        /// <summary>Activa o bloquea controles según el modo (feedback: botones desactivados cuando no procede).</summary>
        private void ActualizarModo()
        {
            bool editando = modo != Modo.Consulta;
            bool haySeleccion = monitorEnFicha != null;

            // Mientras se edita, la lista y sus acciones se bloquean para no perder cambios
            pnlLista.IsEnabled = !editando;
            btnEditar.IsEnabled = haySeleccion;
            btnEliminar.IsEnabled = haySeleccion;

            foreach (Control c in new Control[] { txtNombre, txtApellidos, txtTelefonos, txtCorreos, cbFormacion })
                c.IsEnabled = editando;
            foreach (CheckBox c in casillasIdiomas.Concat(casillasDias)) c.IsEnabled = editando;
            btnCambiarFoto.IsEnabled = editando;

            btnCancelar.IsEnabled = editando;
            bool valida = editando && Validar();
            btnGuardar.IsEnabled = valida && modificada;   // Guardar se activa al modificar algo (boceto 04)
            // En un alta recién abierta no se marcan en rojo los campos vacíos: los errores aparecen al escribir
            if (modo == Modo.Alta) LimpiarErrores();

            if (modo == Modo.Alta)
                lblModo.Text = "Nuevo monitor: rellena los campos marcados con * y pulsa Guardar.";
            else if (modo == Modo.Edicion)
                lblModo.Text = "Editando: los cambios no se aplican hasta pulsar Guardar.";
            else
                lblModo.Text = haySeleccion ? "Pulsa «Editar» para modificar estos datos." : "";
        }

        // =====================================================================
        // Acciones: Añadir, Editar, Eliminar (RF-22, RF-23)
        // =====================================================================

        /// <summary>Empieza un alta desde fuera de la página (acciones rápidas del Inicio).</summary>
        public void IniciarAlta()
        {
            if (modo == Modo.Consulta) btnAnadir_Click(this, new RoutedEventArgs());
        }

        private void btnAnadir_Click(object sender, RoutedEventArgs e)
        {
            modo = Modo.Alta;
            modificada = false;
            monitorEnFicha = null;
            svFicha.Visibility = Visibility.Visible;
            lblSinSeleccion.Visibility = Visibility.Collapsed;
            CargarCampos(null);
            lblTituloFicha.Text = "Nuevo monitor";
            ActualizarModo();
            txtNombre.Focus();
            Avisar("Alta de monitor: rellena la ficha y pulsa Guardar.");
        }

        private void btnEditar_Click(object sender, RoutedEventArgs e)
        {
            if (monitorEnFicha == null) return;
            modo = Modo.Edicion;
            modificada = false;
            lblTituloFicha.Text = "Editando a " + monitorEnFicha.NombreCompleto;
            ActualizarModo();
            txtNombre.Focus();
            Avisar("Editando los datos de " + monitorEnFicha.NombreCompleto + ".");
        }

        private void btnEliminar_Click(object sender, RoutedEventArgs e)
        {
            Monitor m = monitorEnFicha;
            if (m == null) return;

            // Si tiene actividades, se avisa de cuáles se quedan sin él antes de confirmar
            List<Actividad> actividades = datos.ActividadesDe(m);
            string mensaje = "¿Seguro que quieres dar de baja a " + m.NombreCompleto + "?";
            if (actividades.Count > 0)
            {
                mensaje += "\n\nTiene " + actividades.Count + (actividades.Count == 1 ? " actividad asignada" : " actividades asignadas") +
                           " y dejará de figurar en ellas:\n• " + string.Join("\n• ", actividades.Select(a => a.Nombre));
            }
            if (!VentanaDialogo.ConfirmarPeligro("Dar de baja al monitor", mensaje, "Dar de baja"))
            {
                Avisar("Baja cancelada: " + m.NombreCompleto + " sigue en la lista.");
                return;
            }

            foreach (Actividad a in actividades) a.Monitores.Remove(m);
            datos.Monitores.Remove(m);

            RellenarFormaciones();
            ActualizarLista(null);
            Avisar(m.NombreCompleto + " se ha dado de baja." +
                   (actividades.Count > 0 ? " Revisa las actividades que se han quedado sin monitor." : ""));
        }

        // =====================================================================
        // Foto (sesión 4: OpenFileDialog)
        // =====================================================================

        private void btnCambiarFoto_Click(object sender, RoutedEventArgs e)
        {
            var abrirDialog = new OpenFileDialog();
            abrirDialog.Title = "Elegir la foto del monitor";
            abrirDialog.Filter = "Imágenes|*.jpg;*.jpeg;*.gif;*.bmp;*.png";
            if (abrirDialog.ShowDialog() != true) return;

            try
            {
                var foto = new Uri(abrirDialog.FileName, UriKind.Absolute);
                imgFoto.Source = new BitmapImage(foto);   // si el archivo no es una imagen válida, salta aquí
                fotoEnFicha = foto;
                MarcarModificada();
                Avisar("Foto cambiada. Pulsa Guardar para conservarla.");
            }
            catch (Exception)
            {
                VentanaDialogo.Error("Cambiar foto",
                    "No se ha podido abrir la imagen «" + System.IO.Path.GetFileName(abrirDialog.FileName) + "».",
                    "Comprueba que es una imagen JPG, PNG, GIF o BMP y que no está dañada. La foto anterior se conserva.");
            }
        }

        private void MarcarModificada()
        {
            modificada = true;
            btnGuardar.IsEnabled = Validar();
        }

        // =====================================================================
        // Validación en línea (sesión 3: feedback junto al campo con color, icono y texto)
        // =====================================================================

        private void Campo_Cambiado(object sender, RoutedEventArgs e)
        {
            if (cargandoFicha || modo == Modo.Consulta) return;
            MarcarModificada();
        }

        /// <summary>Comprueba todos los campos, marca los erróneos y devuelve si el formulario es válido.</summary>
        private bool Validar()
        {
            bool ok = true;

            ok &= Marcar(txtNombre, errNombre,
                txtNombre.Text.Trim().Length == 0 ? "Escribe el nombre." : null);
            ok &= Marcar(txtApellidos, errApellidos,
                txtApellidos.Text.Trim().Length == 0 ? "Escribe los apellidos." : null);

            List<string> telefonos = Separar(txtTelefonos.Text);
            string errorTelefono = null;
            if (telefonos.Count == 0) errorTelefono = "Escribe al menos un teléfono.";
            else
            {
                string malo = telefonos.FirstOrDefault(t => !FormatoTelefono.IsMatch(t.Replace(" ", "")));
                if (malo != null) errorTelefono = "«" + malo + "» no es válido: deben ser 9 cifras (por ejemplo, 612 000 111).";
            }
            ok &= Marcar(txtTelefonos, errTelefonos, errorTelefono);

            string correoMalo = Separar(txtCorreos.Text).FirstOrDefault(c => !FormatoCorreo.IsMatch(c));
            ok &= Marcar(txtCorreos, errCorreos,
                correoMalo == null ? null : "«" + correoMalo + "» no es un correo válido (por ejemplo, ana@correo.es).");

            ok &= MarcarTexto(errIdiomas,
                casillasIdiomas.Any(c => c.IsChecked == true) ? null : "Marca al menos un idioma.");
            ok &= MarcarTexto(errDias,
                casillasDias.Any(c => c.IsChecked == true) ? null : "Marca al menos un día en que pueda trabajar.");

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
            foreach (Control c in new Control[] { txtNombre, txtApellidos, txtTelefonos, txtCorreos })
                c.ClearValue(Control.BorderBrushProperty);
            foreach (TextBlock t in new[] { errNombre, errApellidos, errTelefonos, errCorreos, errIdiomas, errDias })
                MarcarTexto(t, null);
        }

        private static List<string> Separar(string texto)
        {
            return texto.Split(new[] { ';', ',' }, StringSplitOptions.RemoveEmptyEntries)
                        .Select(t => t.Trim())
                        .Where(t => t.Length > 0)
                        .ToList();
        }

        // =====================================================================
        // Guardar y Cancelar
        // =====================================================================

        private void btnGuardar_Click(object sender, RoutedEventArgs e)
        {
            if (!Validar()) return;

            List<string> dias = casillasDias.Where(c => c.IsChecked == true).Select(c => (string)c.Tag).ToList();

            // Si se quitan días en los que tiene actividades, se avisa antes de guardar (RF-28)
            if (modo == Modo.Edicion)
            {
                List<string> afectadas = datos.ActividadesDe(monitorEnFicha)
                    .Where(a => a.Dias.Any(d => !dias.Contains(d)))
                    .Select(a => a.Nombre + " (" + a.DiasTexto + ")")
                    .ToList();
                if (afectadas.Count > 0)
                {
                    if (!VentanaDialogo.Preguntar("Disponibilidad y actividades", TipoDialogo.Aviso,
                            "Con los nuevos días, " + monitorEnFicha.NombreCompleto + " no estará disponible para:\n• " +
                            string.Join("\n• ", afectadas),
                            "Si guardas, después tendrás que revisar esas actividades.",
                            "Volver", "Guardar igualmente", VentanaDialogo.IconoGuardar, false))
                        return;
                }
            }

            bool esAlta = modo == Modo.Alta;
            Monitor m = esAlta ? new Monitor { Codigo = NuevoCodigo() } : monitorEnFicha;

            m.Nombre = txtNombre.Text.Trim();
            m.Apellidos = txtApellidos.Text.Trim();
            m.Telefonos = Separar(txtTelefonos.Text);
            m.Correos = Separar(txtCorreos.Text);
            m.Formacion = cbFormacion.Text.Trim();
            m.Idiomas = casillasIdiomas.Where(c => c.IsChecked == true).Select(c => (string)c.Tag).ToList();
            m.DiasDisponibles = dias;
            m.Foto = fotoEnFicha;

            if (esAlta) datos.Monitores.Add(m);

            modo = Modo.Consulta;
            RellenarFormaciones();
            ActualizarLista(m);
            if (dgMonitores.SelectedItem != m)
            {
                // El filtro actual lo oculta: se quita el filtro para que se vea lo que se acaba de guardar
                txtBuscar.Text = "";
                cbIdioma.SelectedItem = TodosLosIdiomas;
                ActualizarLista(m);
            }
            MostrarFicha(m);
            Avisar(esAlta ? m.NombreCompleto + " se ha dado de alta correctamente."
                          : "Datos de " + m.NombreCompleto + " guardados correctamente.");
            // Notificación verde no modal; en un alta se puede deshacer (boceto 09)
            if (Principal != null)
                Principal.Notificar(esAlta ? m.NombreCompleto + " dado de alta correctamente"
                                           : "Datos de " + m.NombreCompleto + " guardados correctamente",
                                    esAlta ? (Action)(() => DeshacerAlta(m)) : null);
        }

        private void DeshacerAlta(Monitor m)
        {
            if (modo != Modo.Consulta)
            {
                VentanaDialogo.Informar("No se puede deshacer ahora", "Estás editando una ficha de monitor.",
                    "Guarda o cancela la edición y vuelve a intentarlo.");
                return;
            }
            foreach (Actividad a in datos.ActividadesDe(m)) a.Monitores.Remove(m);
            datos.Monitores.Remove(m);
            RellenarFormaciones();
            ActualizarLista(null);
            Avisar("Alta deshecha: " + m.NombreCompleto + " ya no está en la lista.");
        }

        // ===== IFichaEditable: la ventana principal pregunta por los cambios sin guardar al salir =====

        public string FichaEnEdicion
        {
            get
            {
                if (modo == Modo.Consulta) return null;
                return modo == Modo.Alta ? "la ficha del monitor nuevo" : "la ficha de " + monitorEnFicha.NombreCompleto;
            }
        }

        public bool GuardarFicha()
        {
            if (!Validar()) return false;
            btnGuardar_Click(this, new RoutedEventArgs());
            return modo == Modo.Consulta;   // sigue en edición si se ha elegido «Volver» en algún aviso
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
            MostrarFicha(eraAlta ? dgMonitores.SelectedItem as Monitor : monitorEnFicha);
            Avisar(eraAlta ? "Alta cancelada: no se ha añadido ningún monitor." : "Cambios descartados.");
        }

        private string NuevoCodigo()
        {
            int mayor = 0;
            foreach (Monitor m in datos.Monitores)
            {
                int n;
                if (m.Codigo != null && m.Codigo.StartsWith("M") && int.TryParse(m.Codigo.Substring(1), out n) && n > mayor)
                    mayor = n;
            }
            return "M" + (mayor + 1).ToString("00");
        }

        // =====================================================================
        // Enlace a la sección Actividades (RF-25)
        // =====================================================================

        private void lnkVerActividades_Click(object sender, RoutedEventArgs e)
        {
            if (Principal != null) Principal.IrASeccion(SeccionActividades);
        }
    }
}
