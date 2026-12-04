using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using CampingSierraVerde.Modelo;

namespace CampingSierraVerde.Ventanas
{
    /// <summary>
    /// Ventana de acceso (boceto 01). Requisitos: RF-01, RF-02 y RNF-08.
    /// </summary>
    public partial class VentanaLogin : Window
    {
        // Intentos que permite el boceto ("te quedan 2 intentos" tras el primer fallo)
        private const int IntentosMaximos = 3;

        private int intentosRestantes = IntentosMaximos;
        private readonly DatosCamping datos;
        private readonly List<Usuario> usuarios;

        public VentanaLogin()
        {
            InitializeComponent();
            // Se cargan todos los datos de prueba una sola vez, al arrancar
            datos = DatosCamping.Cargar();
            usuarios = datos.Usuarios;
            txtUsuario.Focus();
        }

        // ===== Contraseña: el campo visible depende de "Mostrar contraseña" =====

        private bool ContrasenaVisible
        {
            get { return chkMostrar.IsChecked == true; }
        }

        private Control CampoContrasena
        {
            get { return ContrasenaVisible ? (Control)txtContrasenaVisible : passContrasena; }
        }

        private string TextoContrasena
        {
            get { return ContrasenaVisible ? txtContrasenaVisible.Text : passContrasena.Password; }
        }

        private void chkMostrar_Cambiado(object sender, RoutedEventArgs e)
        {
            if (ContrasenaVisible)
            {
                txtContrasenaVisible.Text = passContrasena.Password;
                passContrasena.Visibility = Visibility.Collapsed;
                txtContrasenaVisible.Visibility = Visibility.Visible;
            }
            else
            {
                passContrasena.Password = txtContrasenaVisible.Text;
                txtContrasenaVisible.Visibility = Visibility.Collapsed;
                passContrasena.Visibility = Visibility.Visible;
            }
            // El foco vuelve al campo de contraseña para seguir escribiendo
            CampoContrasena.Focus();
            var caja = CampoContrasena as TextBox;
            if (caja != null) caja.CaretIndex = caja.Text.Length;
        }

        // ===== Teclado =====

        // Intro en el usuario: pasa el foco a la contraseña (sesión 3)
        private void txtUsuario_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Return)
            {
                CampoContrasena.Focus();
                e.Handled = true; // evita que Intro active también el botón Entrar
            }
        }

        // F1: ayuda de la pantalla
        private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.F1)
            {
                MostrarAyuda();
                e.Handled = true;
            }
        }

        // ===== Aviso de Bloq Mayús =====

        private void ActualizarAvisoMayusculas()
        {
            bool activado = Keyboard.IsKeyToggled(Key.CapsLock);
            pnlMayus.Visibility = activado ? Visibility.Visible : Visibility.Collapsed;
        }

        private void Contrasena_GotFocus(object sender, KeyboardFocusChangedEventArgs e)
        {
            ActualizarAvisoMayusculas();
        }

        private void Contrasena_LostFocus(object sender, KeyboardFocusChangedEventArgs e)
        {
            pnlMayus.Visibility = Visibility.Collapsed;
        }

        private void Contrasena_KeyUp(object sender, KeyEventArgs e)
        {
            ActualizarAvisoMayusculas();
        }

        // ===== Feedback de error junto a los campos =====

        private void MarcarCampo(Control campo)
        {
            campo.BorderBrush = (System.Windows.Media.Brush)FindResource("BrushError");
            campo.BorderThickness = new Thickness(2);
        }

        private void MostrarError(string titulo, string detalle, params Control[] camposErroneos)
        {
            lblErrorTitulo.Text = titulo;
            lblErrorDetalle.Text = detalle;
            pnlError.Visibility = Visibility.Visible;
            foreach (var campo in camposErroneos) MarcarCampo(campo);
        }

        private void LimpiarError()
        {
            pnlError.Visibility = Visibility.Collapsed;
            foreach (Control campo in new Control[] { txtUsuario, passContrasena, txtContrasenaVisible })
            {
                campo.ClearValue(Control.BorderBrushProperty);
                campo.ClearValue(Control.BorderThicknessProperty);
            }
        }

        // Al escribir en un campo desaparece el error anterior
        private void Campo_Cambiado(object sender, TextChangedEventArgs e)
        {
            LimpiarError();
        }

        private void passContrasena_PasswordChanged(object sender, RoutedEventArgs e)
        {
            LimpiarError();
        }

        // ===== Entrar =====

        private void btnEntrar_Click(object sender, RoutedEventArgs e)
        {
            LimpiarError();
            string login = txtUsuario.Text.Trim();
            string clave = TextoContrasena;

            // Campos vacíos: se avisa de cuál falta y no se gasta ningún intento
            if (login.Length == 0)
            {
                MostrarError("Escribe tu usuario.",
                    "Es la inicial de tu nombre más tu primer apellido, por ejemplo lmartin.", txtUsuario);
                txtUsuario.Focus();
                return;
            }
            if (clave.Length == 0)
            {
                MostrarError("Escribe tu contraseña.",
                    "Sin contraseña no se puede acceder a la aplicación.", CampoContrasena);
                CampoContrasena.Focus();
                return;
            }

            Usuario usuario = usuarios.FirstOrDefault(u =>
                u.Login.Equals(login, StringComparison.OrdinalIgnoreCase) && u.Contrasena == clave);

            if (usuario == null)
            {
                intentosRestantes--;
                // Se vacía la contraseña antes de mostrar el error (vaciarla borra el error visible)
                passContrasena.Clear();
                txtContrasenaVisible.Clear();

                if (intentosRestantes > 0)
                {
                    MostrarError("Usuario o contraseña incorrectos.",
                        "Comprueba los datos (te quedan " + intentosRestantes +
                        (intentosRestantes == 1 ? " intento)." : " intentos)."),
                        txtUsuario, CampoContrasena);
                    CampoContrasena.Focus();
                }
                else
                {
                    Bloquear();
                }
                return;
            }

            AbrirPrincipal(usuario);
        }

        private void Bloquear()
        {
            MostrarError("Has agotado los intentos.",
                "Cierra la aplicación y vuelve a abrirla para intentarlo de nuevo.",
                txtUsuario, CampoContrasena);
            txtUsuario.IsEnabled = false;
            passContrasena.IsEnabled = false;
            txtContrasenaVisible.IsEnabled = false;
            chkMostrar.IsEnabled = false;
            btnEntrar.IsEnabled = false;
        }

        private void AbrirPrincipal(Usuario usuario)
        {
            // El usuario se pasa a la ventana principal por el constructor (sesión 4)
            var principal = new MainWindow(usuario, datos);
            Application.Current.MainWindow = principal;
            principal.Show();
            // La ventana principal ya ha leído el último acceso anterior; se registra el de ahora
            usuario.UltimoAcceso = DateTime.Now;
            Close();
        }

        // ===== Ayuda =====

        private void lnkOlvido_Click(object sender, RoutedEventArgs e)
        {
            VentanaDialogo.Informar("¿Has olvidado la contraseña?",
                "Si no recuerdas tu contraseña, pide a la persona responsable del camping que te la restablezca.",
                "Mientras tanto, puedes seguir intentándolo: los intentos que te quedan se muestran junto al campo.");
        }

        private void btnAyuda_Click(object sender, RoutedEventArgs e)
        {
            MostrarAyuda();
        }

        private void MostrarAyuda()
        {
            // Misma ayuda por tareas que en el resto de la aplicación, abierta en «Primeros pasos»
            VentanaAyuda.Abrir(VentanaAyuda.TemaPrimerosPasos);
        }
    }
}
