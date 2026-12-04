using System.Windows;

namespace CampingSierraVerde.Ventanas
{
    /// <summary>Información de autoría (RF-05): autores, versión y fecha.</summary>
    public partial class VentanaAcercaDe : Window
    {
        /// <summary>Versión y fecha del prototipo; se cambian aquí en cada entrega.</summary>
        public const string Version = "Versión 0.2 (prototipo del Hito 2) · diciembre de 2026";

        private VentanaAcercaDe()
        {
            InitializeComponent();
            lblVersion.Text = Version;
        }

        public static void Mostrar(Window propietaria)
        {
            var ventana = new VentanaAcercaDe();
            if (propietaria != null && propietaria.IsVisible) ventana.Owner = propietaria;
            ventana.ShowDialog();
        }

        private void btnCerrar_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}
