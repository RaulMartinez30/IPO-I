using System.Windows.Controls;
using System.Windows.Media;

namespace BungaloApp
{
    /// <summary>Etiqueta que indica el estado del formulario: nuevo, modificando o guardado.</summary>
    public partial class EstadoForm : UserControl
    {
        private string ultimo;

        public EstadoForm()
        {
            InitializeComponent();
        }

        public void Poner(string texto, string colorHex)
        {
            txt.Text = texto;
            bd.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString(colorHex));
            if (ultimo != texto) Util.Fade(bd, 0.35, 1, 220);
            ultimo = texto;
        }
    }
}
