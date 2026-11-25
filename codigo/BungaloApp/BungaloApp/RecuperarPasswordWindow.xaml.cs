using System.Windows;
using System.Windows.Input;
using System.Windows.Media;

namespace BungaloApp
{
    public partial class RecuperarPasswordWindow : Window
    {
        public RecuperarPasswordWindow(string usuarioPrevio = "")
        {
            InitializeComponent();
            txtIdentificador.Text = usuarioPrevio ?? "";
            Loaded += (s, e) => { txtIdentificador.Focus(); txtIdentificador.SelectAll(); };
        }

        private void txtIdentificador_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Return) { Enviar_Click(null, null); e.Handled = true; }
        }

        private void Enviar_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtIdentificador.Text))
            {
                lblError.Visibility = Visibility.Visible;
                txtIdentificador.BorderBrush = Brushes.Red;
                txtIdentificador.Focus();
                return;
            }

            // Prototipo: no se envía nada realmente. El mensaje no revela si el usuario existe.
            MessageBox.Show("Si los datos corresponden a una cuenta, recibirás un correo con las instrucciones para restablecer la contraseña.",
                "Bungalo APP", MessageBoxButton.OK, MessageBoxImage.Information);
            Close();
        }

        private void Cancelar_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}
