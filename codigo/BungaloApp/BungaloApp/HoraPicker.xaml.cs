using System;
using System.Windows.Controls;

namespace BungaloApp
{
    /// <summary>
    /// Selector de hora: un único desplegable con horas cada 15 minutos (00:00, 00:15 ... 23:45).
    /// El usuario no puede escribir una hora mal formada. Valor devuelve «HH:mm» o null si no hay hora elegida.
    /// </summary>
    public partial class HoraPicker : UserControl
    {
        public event EventHandler ValorCambiado;
        private bool interno;

        /// <summary>El desplegable interior (sobre él se marca el borde rojo cuando hay un error).</summary>
        public Control ControlInterno { get { return cmb; } }

        public HoraPicker()
        {
            InitializeComponent();
            for (int h = 0; h < 24; h++)
                for (int m = 0; m < 60; m += 15)
                    cmb.Items.Add(h.ToString("00") + ":" + m.ToString("00"));
        }

        public string Valor
        {
            get { return cmb.SelectedItem as string; }
            set
            {
                interno = true;
                TimeSpan t;
                if (value != null && TimeSpan.TryParse(value, out t))
                {
                    int min = (int)(Math.Round(t.TotalMinutes / 15.0) * 15);
                    if (min >= 24 * 60) min = 24 * 60 - 15;
                    cmb.SelectedItem = (min / 60).ToString("00") + ":" + (min % 60).ToString("00");
                }
                else
                {
                    cmb.SelectedIndex = -1;
                }
                interno = false;
                if (ValorCambiado != null) ValorCambiado(this, EventArgs.Empty);
            }
        }

        private void Cambio(object sender, SelectionChangedEventArgs e)
        {
            if (!interno && ValorCambiado != null) ValorCambiado(this, EventArgs.Empty);
        }
    }
}
