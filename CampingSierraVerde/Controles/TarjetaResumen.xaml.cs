using System.Windows;
using System.Windows.Controls;

namespace CampingSierraVerde.Controles
{
    /// <summary>
    /// Tarjeta de resumen reutilizable (control de usuario, sesión 5) para el panel de Inicio.
    /// </summary>
    public partial class TarjetaResumen : UserControl
    {
        public TarjetaResumen()
        {
            InitializeComponent();
        }

        /// <summary>Glifo de la fuente Segoe MDL2 Assets, por ejemplo "".</summary>
        public string Icono
        {
            get { return lblIcono.Text; }
            set { lblIcono.Text = value; }
        }

        public string Titulo
        {
            get { return lblTitulo.Text; }
            set { lblTitulo.Text = value; }
        }

        /// <summary>Rellena la tarjeta. Si <paramref name="porcentaje"/> no es null se muestra la barra.</summary>
        public void Mostrar(string valor, string detalle, double? porcentaje)
        {
            lblValor.Text = valor;
            lblDetalle.Text = detalle ?? "";
            lblDetalle.ToolTip = string.IsNullOrEmpty(detalle) ? null : detalle;   // texto completo si no cabe
            lblDetalle.Visibility = string.IsNullOrEmpty(detalle) ? Visibility.Collapsed : Visibility.Visible;
            pbBarra.Visibility = porcentaje.HasValue ? Visibility.Visible : Visibility.Collapsed;
            if (porcentaje.HasValue) pbBarra.Value = porcentaje.Value;
        }
    }
}
