using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace CampingSierraVerde.Controles
{
    /// <summary>
    /// Selector numérico reutilizable (control de usuario, sesión 5): cifras con botones para subir y bajar.
    /// El valor siempre queda entre <see cref="Minimo"/> y <see cref="Maximo"/>.
    /// </summary>
    public partial class SelectorNumerico : UserControl
    {
        private int valor;
        private bool actualizando;

        public int Minimo { get; set; } = 0;
        public int Maximo { get; set; } = 999;

        /// <summary>Se lanza cada vez que el valor cambia (con los botones, las flechas o al escribir).</summary>
        public event EventHandler ValorCambiado;

        public SelectorNumerico()
        {
            InitializeComponent();
            MostrarValor();
        }

        public int Valor
        {
            get { return valor; }
            set
            {
                int nuevo = Math.Max(Minimo, Math.Min(Maximo, value));
                bool cambia = nuevo != valor;
                valor = nuevo;
                MostrarValor();
                if (cambia && ValorCambiado != null) ValorCambiado(this, EventArgs.Empty);
            }
        }

        /// <summary>Texto de ayuda del campo y de sus botones.</summary>
        public string Ayuda
        {
            get { return txtValor.ToolTip as string; }
            set { txtValor.ToolTip = value; }
        }

        private void MostrarValor()
        {
            actualizando = true;
            txtValor.Text = valor.ToString();
            actualizando = false;
        }

        // Solo se aceptan cifras
        private void txtValor_PreviewTextInput(object sender, TextCompositionEventArgs e)
        {
            foreach (char c in e.Text)
                if (!char.IsDigit(c)) e.Handled = true;
        }

        private void txtValor_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (actualizando) return;
            int escrito;
            if (int.TryParse(txtValor.Text, out escrito) && escrito >= Minimo && escrito <= Maximo && escrito != valor)
            {
                valor = escrito;
                if (ValorCambiado != null) ValorCambiado(this, EventArgs.Empty);
            }
        }

        // Al salir del campo se corrige lo escrito (vacío o fuera de rango) al valor válido más cercano
        private void txtValor_LostFocus(object sender, RoutedEventArgs e)
        {
            int escrito;
            Valor = int.TryParse(txtValor.Text, out escrito) ? escrito : valor;
            MostrarValor();
        }

        private void txtValor_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Up) { Valor = valor + 1; e.Handled = true; }
            else if (e.Key == Key.Down) { Valor = valor - 1; e.Handled = true; }
        }

        private void btnSubir_Click(object sender, RoutedEventArgs e)
        {
            Valor = valor + 1;
        }

        private void btnBajar_Click(object sender, RoutedEventArgs e)
        {
            Valor = valor - 1;
        }
    }
}
