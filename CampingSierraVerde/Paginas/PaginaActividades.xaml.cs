using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using CampingSierraVerde.Modelo;
using CampingSierraVerde.Ventanas;

namespace CampingSierraVerde.Paginas
{
    /// <summary>
    /// Sección Actividades (boceto 08): lista con búsqueda y filtro por público y ficha de la actividad
    /// (maestro-detalle, misma estructura que Monitores). Requisitos: RF-26 (alta, baja y modificación),
    /// RF-27 (consulta de los datos), RF-28 (asignar monitores respetando su disponibilidad, versión simple)
    /// y RF-29 (inscritos respecto al cupo, con aviso si no se llega al mínimo).
    /// </summary>
    public partial class PaginaActividades : Page, IFichaEditable
    {
        private enum Modo { Consulta, Alta, Edicion }

        private const string CualquierPublico = "Cualquiera";

        private readonly DatosCamping datos;
        private readonly CheckBox[] casillasDias;
        private readonly CultureInfo espanol = CultureInfo.GetCultureInfo("es-ES");

        private Modo modo = Modo.Consulta;
        private Actividad actividadEnFicha;                         // la que se muestra o se edita (null en un alta)
        private List<Monitor> monitoresEnFicha = new List<Monitor>(); // copia: solo se guarda al pulsar Guardar
        private bool modificada;          // hay cambios sin guardar en la ficha (Guardar y Cancelar dependen de ello)
        private bool cargandoFicha;

        public PaginaActividades(DatosCamping d)
        {
            InitializeComponent();
            datos = d;
            casillasDias = new CheckBox[]
            {
                chkLunes, chkMartes, chkMiercoles, chkJueves, chkViernes, chkSabado, chkDomingo
            };

            cbPublico.Items.Add(CualquierPublico);
            foreach (Destinatarios dest in Enum.GetValues(typeof(Destinatarios))) cbPublico.Items.Add(dest.ATexto());
            cbPublico.SelectedIndex = 0;

            RellenarHoras();
            RellenarZonas();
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

        // Al volver a la sección se refresca la lista: en Monitores se pueden haber dado de baja monitores
        private void Page_Loaded(object sender, RoutedEventArgs e)
        {
            if (modo == Modo.Consulta) ActualizarLista(dgActividades.SelectedItem as Actividad);
        }

        // =====================================================================
        // Preparación de controles
        // =====================================================================

        // Horas cada media hora: un desplegable impide escribir horas mal formadas
        private void RellenarHoras()
        {
            for (int minutos = 7 * 60; minutos <= 23 * 60; minutos += 30)
            {
                string hora = (minutos / 60).ToString("00") + ":" + (minutos % 60).ToString("00");
                cbHoraInicio.Items.Add(hora);
                cbHoraFin.Items.Add(hora);
            }
        }

        private void RellenarZonas()
        {
            cbZona.ItemsSource = datos.Actividades
                .Select(a => a.Zona)
                .Where(z => !string.IsNullOrWhiteSpace(z))
                .Distinct()
                .OrderBy(z => z)
                .ToList();
        }

        // =====================================================================
        // Lista: búsqueda y filtro
        // =====================================================================

        private void ActualizarLista(Actividad seleccionar)
        {
            string texto = txtBuscar.Text.Trim();
            string publico = cbPublico.SelectedItem as string;

            List<Actividad> visibles = datos.Actividades
                .Where(a => CoincideBusqueda(a, texto))
                .Where(a => publico == null || publico == CualquierPublico || a.DestinatariosTexto == publico)
                .OrderBy(a => a.Nombre)
                .ToList();

            dgActividades.ItemsSource = visibles;
            dgActividades.Items.Refresh();

            int sinMinimo = datos.Actividades.Count(a => !a.CupoMinimoAlcanzado);
            lblRecuento.Text = visibles.Count + " de " + datos.Actividades.Count + " actividades" +
                (sinMinimo > 0 ? " · " + sinMinimo + " sin alcanzar el cupo mínimo" : "");

            if (seleccionar != null && visibles.Contains(seleccionar)) dgActividades.SelectedItem = seleccionar;
            else if (visibles.Count > 0) dgActividades.SelectedIndex = 0;
            else MostrarFicha(null);

            if (dgActividades.SelectedItem != null)
            {
                dgActividades.ScrollIntoView(dgActividades.SelectedItem);
                MostrarFicha((Actividad)dgActividades.SelectedItem);   // refresca la ficha aunque no cambie la selección
            }
        }

        // Busca en el nombre, la zona y los monitores, sin distinguir mayúsculas ni tildes
        private bool CoincideBusqueda(Actividad a, string texto)
        {
            if (texto.Length == 0) return true;
            CompareOptions opciones = CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace;
            foreach (string campo in new[] { a.Nombre, a.Zona, a.MonitoresTexto })
                if (campo != null && espanol.CompareInfo.IndexOf(campo, texto, opciones) >= 0) return true;
            return false;
        }

        private void txtBuscar_TextChanged(object sender, TextChangedEventArgs e)
        {
            lblBuscarPista.Visibility = txtBuscar.Text.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
            if (datos == null) return;
            ActualizarLista(dgActividades.SelectedItem as Actividad);
        }

        private void cbPublico_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (datos == null) return;
            ActualizarLista(dgActividades.SelectedItem as Actividad);
        }

        private void dgActividades_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (modo != Modo.Consulta) return;
            MostrarFicha(dgActividades.SelectedItem as Actividad);
        }

        // =====================================================================
        // Ficha (RF-27)
        // =====================================================================

        private void MostrarFicha(Actividad a)
        {
            modo = Modo.Consulta;
            actividadEnFicha = a;

            bool hay = a != null;
            svFicha.Visibility = hay ? Visibility.Visible : Visibility.Collapsed;
            lblSinSeleccion.Visibility = hay ? Visibility.Collapsed : Visibility.Visible;

            if (hay) CargarCampos(a);
            svFicha.ScrollToTop();   // cada ficha se empieza a leer desde arriba
            lblTituloFicha.Text = hay ? "Ficha de «" + a.Nombre + "»" : "Ficha de la actividad";
            ActualizarModo();
        }

        private void CargarCampos(Actividad a)
        {
            cargandoFicha = true;

            txtNombre.Text = a == null ? "" : a.Nombre;
            cbZona.Text = a == null ? "" : a.Zona;
            monitoresEnFicha = a == null ? new List<Monitor>() : new List<Monitor>(a.Monitores);
            lstMonitores.ItemsSource = monitoresEnFicha;
            lstMonitores.Items.Refresh();

            rbAdultos.IsChecked = a != null && a.Destinatarios == Destinatarios.Adultos;
            rbNinos.IsChecked = a != null && a.Destinatarios == Destinatarios.Ninos;
            rbTodos.IsChecked = a != null && a.Destinatarios == Destinatarios.Todos;

            foreach (CheckBox c in casillasDias) c.IsChecked = a != null && a.Dias.Contains((string)c.Tag);
            SeleccionarHora(cbHoraInicio, a == null ? null : a.HoraInicio);
            SeleccionarHora(cbHoraFin, a == null ? null : a.HoraFin);

            // El mínimo se fija antes que el máximo para que el selector no corrija valores válidos
            numCupoMaximo.Valor = a == null ? 10 : a.CupoMaximo;
            numCupoMinimo.Valor = a == null ? 1 : a.CupoMinimo;

            txtPrecioHora.Text = a == null ? "" : a.PrecioHora.ToString("0.##", espanol);
            txtPrecioMes.Text = a == null ? "" : a.PrecioMes.ToString("0.##", espanol);
            txtDescripcion.Text = a == null ? "" : a.Descripcion;
            txtMaterial.Text = a == null ? "" : a.Material;

            LimpiarErrores();
            cargandoFicha = false;

            ActualizarMonitoresDisponibles();
            ActualizarInscritos();
        }

        private static void SeleccionarHora(ComboBox cb, string hora)
        {
            if (hora != null && !cb.Items.Contains(hora)) cb.Items.Add(hora);   // hora fuera de las medias horas
            cb.SelectedItem = hora;
        }

        private int InscritosEnFicha
        {
            get { return actividadEnFicha == null ? 0 : actividadEnFicha.Inscritos; }
        }

        /// <summary>Barra de inscritos y advertencias amarillas (RF-29): color + icono + texto.</summary>
        private void ActualizarInscritos()
        {
            int inscritos = InscritosEnFicha;
            int minimo = numCupoMinimo.Valor;
            int maximo = numCupoMaximo.Valor;
            bool faltan = inscritos < minimo && modo != Modo.Alta;

            pbInscritos.Maximum = Math.Max(maximo, 1);
            pbInscritos.Value = Math.Min(inscritos, maximo);
            pbInscritos.Foreground = (Brush)FindResource(faltan ? "BrushAdvertencia" : "BrushPrincipal");

            lblInscritos.Text = "Inscritos: " + inscritos + " de " + maximo +
                (inscritos > maximo ? " (supera el cupo)" : inscritos == maximo ? " (completo)" : "");

            var avisos = new List<string>();
            if (faltan)
                avisos.Add("Faltan " + (minimo - inscritos) + (minimo - inscritos == 1 ? " inscrito" : " inscritos") +
                           " para llegar al cupo mínimo (" + minimo + "). Si no se alcanza, valora aplazar la actividad o unir grupos.");
            if (modo == Modo.Alta)
                avisos.Add("La actividad empieza sin inscritos; las inscripciones se registran después.");
            else if (modo == Modo.Edicion)
                avisos.Add("Si el cupo máximo es menor que los inscritos (" + inscritos + "), no se podrá guardar.");

            lblAviso.Text = string.Join("\n", avisos);
            pnlAviso.Visibility = avisos.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
        }

        private void ActualizarModo()
        {
            bool editando = modo != Modo.Consulta;
            bool haySeleccion = actividadEnFicha != null;

            pnlLista.IsEnabled = !editando;
            btnEditar.IsEnabled = haySeleccion;
            btnEliminar.IsEnabled = haySeleccion;

            foreach (Control c in new Control[]
                     { txtNombre, cbZona, rbAdultos, rbNinos, rbTodos, cbHoraInicio, cbHoraFin,
                       numCupoMinimo, numCupoMaximo, txtPrecioHora, txtPrecioMes, txtDescripcion, txtMaterial })
                c.IsEnabled = editando;
            foreach (CheckBox c in casillasDias) c.IsEnabled = editando;
            pnlAsignar.Visibility = editando ? Visibility.Visible : Visibility.Collapsed;
            ActualizarMonitoresDisponibles();

            btnCancelar.IsEnabled = editando;
            bool valida = editando && Validar();
            btnGuardar.IsEnabled = valida && modificada;   // Guardar se activa al modificar algo (boceto 04)
            if (modo == Modo.Alta) LimpiarErrores();   // en un alta recién abierta no se marca nada en rojo

            if (modo == Modo.Alta)
                lblModo.Text = "Nueva actividad: rellena los campos marcados con * y pulsa Guardar.";
            else if (modo == Modo.Edicion)
                lblModo.Text = "Editando: los cambios no se aplican hasta pulsar Guardar.";
            else
                lblModo.Text = haySeleccion ? "Pulsa «Editar» para modificar esta actividad." : "";

            ActualizarInscritos();
        }

        // =====================================================================
        // Asignación de monitores (RF-28, versión simple)
        // =====================================================================

        private List<string> DiasMarcados()
        {
            return casillasDias.Where(c => c.IsChecked == true).Select(c => (string)c.Tag).ToList();
        }

        /// <summary>Ofrece solo los monitores no asignados que están disponibles todos los días marcados.</summary>
        private void ActualizarMonitoresDisponibles()
        {
            List<string> dias = DiasMarcados();
            List<Monitor> disponibles = datos.Monitores
                .Where(m => !monitoresEnFicha.Contains(m))
                .Where(m => dias.All(d => m.DisponibleEl(d)))
                .OrderBy(m => m.Nombre)
                .ToList();
            cbMonitorDisponible.ItemsSource = disponibles;
            cbMonitorDisponible.SelectedIndex = disponibles.Count > 0 ? 0 : -1;

            bool editando = modo != Modo.Consulta;
            lblSinDisponibles.Visibility = editando && disponibles.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
            lblSinDisponibles.Text = dias.Count == 0
                ? "Todos los monitores ya están asignados."
                : "No queda ningún monitor disponible todos los días marcados. Cambia los días o revisa la disponibilidad en Monitores.";

            btnAsignarMonitor.IsEnabled = editando && cbMonitorDisponible.SelectedItem != null;
            btnQuitarMonitor.IsEnabled = editando && lstMonitores.SelectedItem != null;
        }

        private void cbMonitorDisponible_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            btnAsignarMonitor.IsEnabled = modo != Modo.Consulta && cbMonitorDisponible.SelectedItem != null;
        }

        private void lstMonitores_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            btnQuitarMonitor.IsEnabled = modo != Modo.Consulta && lstMonitores.SelectedItem != null;
        }

        private void btnAsignarMonitor_Click(object sender, RoutedEventArgs e)
        {
            var m = cbMonitorDisponible.SelectedItem as Monitor;
            if (m == null) return;
            monitoresEnFicha.Add(m);
            lstMonitores.Items.Refresh();
            ActualizarMonitoresDisponibles();
            MarcarModificada();
            Avisar(m.NombreCompleto + " añadido a la actividad. Pulsa Guardar para conservar el cambio.");
        }

        private void btnQuitarMonitor_Click(object sender, RoutedEventArgs e)
        {
            var m = lstMonitores.SelectedItem as Monitor;
            if (m == null) return;
            monitoresEnFicha.Remove(m);
            lstMonitores.Items.Refresh();
            ActualizarMonitoresDisponibles();
            MarcarModificada();
            Avisar(m.NombreCompleto + " quitado de la actividad. Pulsa Guardar para conservar el cambio.");
        }

        // =====================================================================
        // Acciones: Añadir, Editar, Eliminar (RF-26)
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
            actividadEnFicha = null;
            svFicha.Visibility = Visibility.Visible;
            lblSinSeleccion.Visibility = Visibility.Collapsed;
            CargarCampos(null);
            lblTituloFicha.Text = "Nueva actividad";
            ActualizarModo();
            txtNombre.Focus();
            Avisar("Alta de actividad: rellena la ficha y pulsa Guardar.");
        }

        private void btnEditar_Click(object sender, RoutedEventArgs e)
        {
            if (actividadEnFicha == null) return;
            modo = Modo.Edicion;
            modificada = false;
            lblTituloFicha.Text = "Editando «" + actividadEnFicha.Nombre + "»";
            ActualizarModo();
            txtNombre.Focus();
            Avisar("Editando la actividad «" + actividadEnFicha.Nombre + "».");
        }

        private void btnEliminar_Click(object sender, RoutedEventArgs e)
        {
            Actividad a = actividadEnFicha;
            if (a == null) return;

            string mensaje = "¿Seguro que quieres eliminar la actividad «" + a.Nombre + "»?";
            if (a.Inscritos > 0)
                mensaje += "\n\nTiene " + a.Inscritos + (a.Inscritos == 1 ? " persona inscrita" : " personas inscritas") +
                           ": recuerda avisarles de que se cancela.";
            if (a.Monitores.Count > 0)
                mensaje += "\n\nDejará de figurar entre las actividades de: " + a.MonitoresTexto + ".";
            if (!VentanaDialogo.ConfirmarPeligro("Eliminar actividad", mensaje, "Eliminar actividad"))
            {
                Avisar("Eliminación cancelada: «" + a.Nombre + "» sigue en la lista.");
                return;
            }

            datos.Actividades.Remove(a);
            RellenarZonas();
            ActualizarLista(null);
            Avisar("La actividad «" + a.Nombre + "» se ha eliminado.");
        }

        private void MarcarModificada()
        {
            modificada = true;
            btnGuardar.IsEnabled = Validar();
        }

        // =====================================================================
        // Validación en línea (feedback junto al campo con color, icono y texto)
        // =====================================================================

        private void Campo_Cambiado(object sender, RoutedEventArgs e)
        {
            if (cargandoFicha || modo == Modo.Consulta) return;
            MarcarModificada();
        }

        private void Dia_Cambiado(object sender, RoutedEventArgs e)
        {
            if (cargandoFicha || modo == Modo.Consulta) return;
            ActualizarMonitoresDisponibles();
            MarcarModificada();
        }

        private void Hora_Cambiada(object sender, SelectionChangedEventArgs e)
        {
            if (cargandoFicha || modo == Modo.Consulta) return;
            MarcarModificada();
        }

        private void Cupo_Cambiado(object sender, EventArgs e)
        {
            if (cargandoFicha || datos == null) return;
            ActualizarInscritos();
            if (modo != Modo.Consulta) MarcarModificada();
        }

        private bool Validar()
        {
            bool ok = true;
            string nombre = txtNombre.Text.Trim();

            string errorNombre = null;
            if (nombre.Length == 0) errorNombre = "Escribe el nombre de la actividad.";
            else if (datos.Actividades.Any(a => a != actividadEnFicha &&
                     string.Compare(a.Nombre, nombre, espanol, CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) == 0))
                errorNombre = "Ya hay una actividad llamada «" + nombre + "». Elige otro nombre.";
            ok &= Marcar(txtNombre, errNombre, errorNombre);

            // Monitores: al menos uno y disponibles todos los días marcados (RF-28)
            List<string> dias = DiasMarcados();
            string errorMonitores = null;
            if (monitoresEnFicha.Count == 0) errorMonitores = "Asigna al menos un monitor.";
            else
            {
                foreach (Monitor m in monitoresEnFicha)
                {
                    List<string> noPuede = dias.Where(d => !m.DisponibleEl(d)).ToList();
                    if (noPuede.Count > 0)
                    {
                        errorMonitores = m.NombreCompleto + " no está disponible el " +
                                         string.Join(" ni el ", noPuede.Select(d => d.ToLower())) +
                                         ". Quítale de la actividad o cambia los días.";
                        break;
                    }
                }
            }
            ok &= MarcarTexto(errMonitores, errorMonitores);

            ok &= MarcarTexto(errDestinatarios,
                rbAdultos.IsChecked == true || rbNinos.IsChecked == true || rbTodos.IsChecked == true
                    ? null : "Elige a quién va dirigida la actividad.");

            string errorHorario = null;
            if (dias.Count == 0) errorHorario = "Marca al menos un día.";
            else if (cbHoraInicio.SelectedItem == null || cbHoraFin.SelectedItem == null)
                errorHorario = "Elige la hora de inicio y la de fin.";
            else if (string.CompareOrdinal((string)cbHoraFin.SelectedItem, (string)cbHoraInicio.SelectedItem) <= 0)
                errorHorario = "La hora de fin debe ser posterior a la de inicio.";
            ok &= MarcarTexto(errHorario, errorHorario);

            string errorCupos = null;
            if (numCupoMaximo.Valor < numCupoMinimo.Valor)
                errorCupos = "El cupo máximo no puede ser menor que el mínimo.";
            else if (numCupoMaximo.Valor < InscritosEnFicha)
                errorCupos = "El cupo máximo no puede ser menor que los inscritos (" + InscritosEnFicha + ").";
            ok &= MarcarTexto(errCupos, errorCupos);

            ok &= Marcar(txtPrecioHora, errPrecioHora, ErrorPrecio(txtPrecioHora.Text));
            ok &= Marcar(txtPrecioMes, errPrecioMes, ErrorPrecio(txtPrecioMes.Text));

            return ok;
        }

        private string ErrorPrecio(string texto)
        {
            decimal precio;
            if (texto.Trim().Length == 0) return null;   // vacío = 0 €
            if (!LeerPrecio(texto, out precio)) return "Escribe un importe en euros, por ejemplo 12,50.";
            if (precio < 0) return "El precio no puede ser negativo.";
            return null;
        }

        // Acepta coma o punto decimal y el símbolo € al final
        private bool LeerPrecio(string texto, out decimal precio)
        {
            string limpio = texto.Replace("€", "").Trim().Replace('.', ',');
            if (limpio.Length == 0) { precio = 0; return true; }
            return decimal.TryParse(limpio, NumberStyles.Number, espanol, out precio);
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
            foreach (Control c in new Control[] { txtNombre, txtPrecioHora, txtPrecioMes })
                c.ClearValue(Control.BorderBrushProperty);
            foreach (TextBlock t in new[] { errNombre, errMonitores, errDestinatarios, errHorario, errCupos, errPrecioHora, errPrecioMes })
                MarcarTexto(t, null);
        }

        // =====================================================================
        // Guardar y Cancelar
        // =====================================================================

        private void btnGuardar_Click(object sender, RoutedEventArgs e)
        {
            if (!Validar()) return;

            bool esAlta = modo == Modo.Alta;
            Actividad a = esAlta ? new Actividad { Inscritos = 0 } : actividadEnFicha;

            decimal precioHora, precioMes;
            LeerPrecio(txtPrecioHora.Text, out precioHora);
            LeerPrecio(txtPrecioMes.Text, out precioMes);

            a.Nombre = txtNombre.Text.Trim();
            a.Zona = cbZona.Text.Trim();
            a.Monitores = new List<Monitor>(monitoresEnFicha);
            a.Destinatarios = rbAdultos.IsChecked == true ? Destinatarios.Adultos
                            : rbNinos.IsChecked == true ? Destinatarios.Ninos : Destinatarios.Todos;
            a.Dias = DiasMarcados();
            a.HoraInicio = (string)cbHoraInicio.SelectedItem;
            a.HoraFin = (string)cbHoraFin.SelectedItem;
            a.CupoMinimo = numCupoMinimo.Valor;
            a.CupoMaximo = numCupoMaximo.Valor;
            a.PrecioHora = precioHora;
            a.PrecioMes = precioMes;
            a.Descripcion = txtDescripcion.Text.Trim();
            a.Material = txtMaterial.Text.Trim();

            if (esAlta) datos.Actividades.Add(a);

            modo = Modo.Consulta;
            RellenarZonas();
            ActualizarLista(a);
            if (dgActividades.SelectedItem != a)
            {
                // El filtro actual la oculta: se quita para que se vea lo que se acaba de guardar
                txtBuscar.Text = "";
                cbPublico.SelectedIndex = 0;
                ActualizarLista(a);
            }
            Avisar(esAlta ? "La actividad «" + a.Nombre + "» se ha creado correctamente."
                          : "Cambios de «" + a.Nombre + "» guardados correctamente.");
            // Notificación verde no modal; en un alta se puede deshacer (boceto 09)
            if (Principal != null)
                Principal.Notificar(esAlta ? "Actividad «" + a.Nombre + "» creada correctamente"
                                           : "Cambios de «" + a.Nombre + "» guardados correctamente",
                                    esAlta ? (Action)(() => DeshacerAlta(a)) : null);
        }

        private void DeshacerAlta(Actividad a)
        {
            if (modo != Modo.Consulta)
            {
                VentanaDialogo.Informar("No se puede deshacer ahora", "Estás editando una ficha de actividad.",
                    "Guarda o cancela la edición y vuelve a intentarlo.");
                return;
            }
            datos.Actividades.Remove(a);
            RellenarZonas();
            ActualizarLista(null);
            Avisar("Alta deshecha: la actividad «" + a.Nombre + "» ya no está en la lista.");
        }

        // ===== IFichaEditable: la ventana principal pregunta por los cambios sin guardar al salir =====

        public string FichaEnEdicion
        {
            get
            {
                if (modo == Modo.Consulta) return null;
                return modo == Modo.Alta ? "la ficha de la actividad nueva" : "la ficha de «" + actividadEnFicha.Nombre + "»";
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
            MostrarFicha(eraAlta ? dgActividades.SelectedItem as Actividad : actividadEnFicha);
            Avisar(eraAlta ? "Alta cancelada: no se ha creado ninguna actividad." : "Cambios descartados.");
        }
    }
}
