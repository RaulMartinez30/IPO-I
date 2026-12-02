using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;

namespace BungaloApp
{
    /// <summary>
    /// Selector de hora: un único desplegable con horas cada 15 minutos (00:00, 00:15 ... 23:45).
    /// El usuario no puede escribir una hora mal formada. Valor devuelve «HH:mm» (siempre en 24 h, es el valor interno)
    /// o null si no hay hora elegida. Lo que se VE sigue el formato de Ajustes (24 h o 12 h AM/PM).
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
            cmb.ItemTemplate = Plantilla();

            Loaded += (s, e) => { AppSettings.IdiomaChanged -= Refrescar; AppSettings.IdiomaChanged += Refrescar; };
            Unloaded += (s, e) => AppSettings.IdiomaChanged -= Refrescar;
        }

        // Cada elemento se muestra en el formato de hora elegido, pero sigue valiendo «HH:mm»
        private static DataTemplate Plantilla()
        {
            var f = new FrameworkElementFactory(typeof(TextBlock));
            f.SetBinding(TextBlock.TextProperty, new Binding(".") { Converter = HoraConv.Instancia });
            return new DataTemplate { VisualTree = f };
        }

        private void Refrescar(object sender, EventArgs e)
        {
            interno = true;
            object sel = cmb.SelectedItem;
            cmb.ItemTemplate = null;
            cmb.ItemTemplate = Plantilla();
            cmb.SelectedItem = sel;
            interno = false;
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
