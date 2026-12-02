using System;
using System.Linq;
using System.Diagnostics;
using System.Media;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

namespace BungaloApp
{
    public partial class ConfiguracionWindow : Window
    {
        // Copia de lo que se puede previsualizar, para restaurar si se pulsa Cancelar
        private readonly string temaOriginal = AppSettings.Tema;
        private readonly double tamanoOriginal = AppSettings.TamanoTexto;
        private readonly bool contrasteOriginal = AppSettings.AltoContraste;
        // Estado de todos los ajustes al abrir la ventana: «Cancelar» los deshace todos (no solo el tema)
        private readonly string daltonicoOriginal = AppSettings.ModoDaltonico, zonaOriginal = AppSettings.ZonaHoraria,
                                calOriginal = AppSettings.FormatoCalendario, horaOriginal = AppSettings.FormatoHora,
                                monedaOriginal = AppSettings.Moneda, medidasOriginal = AppSettings.Medidas,
                                decimalOriginal = AppSettings.SeparadorDecimal;

        public ConfiguracionWindow(int pestana = 0)
        {
            InitializeComponent();
            FontSize = AppSettings.TamanoTexto;
            tabs.SelectedIndex = pestana;
            AppSettings.IdiomaChanged += ConfiguracionWindow_IdiomaChanged;
            Closed += (s, e) => AppSettings.IdiomaChanged -= ConfiguracionWindow_IdiomaChanged;

            ActualizarTextosIdioma();

            Llenar(cmbCierre, new[] { "5 mins", "10 mins", "15 mins", "30 mins", "60 mins" }, AppSettings.CierreSesionMin + " mins");
            Llenar(cmbDaltonico, new[] { "Desactivado", "Protanopia", "Deuteranopia", "Tritanopia" }, AppSettings.ModoDaltonico);
            Llenar(cmbHuso, Fmt.NombresZonas().ToArray(), AppSettings.ZonaHoraria);      // todos los husos horarios del sistema
            Llenar(cmbCal, new[] { "dd/mm/aaaa", "mm/dd/aaaa", "aaaa-mm-dd" }, AppSettings.FormatoCalendario);
            Llenar(cmbHora, new[] { "24 horas", "12 AM/PM" }, AppSettings.FormatoHora);
            Llenar(cmbMoneda, new[] { "Euro (€)", "Dólar ($)", "Libra (£)" }, AppSettings.Moneda);
            Llenar(cmbMedidas, new[] { "Metros/m²", "Pies/ft²" }, AppSettings.Medidas);
            Llenar(cmbDecimal, new[] { "1.000,00 (Europa)", "1,000.00 (EE. UU.)" }, AppSettings.SeparadorDecimal);
            Llenar(cmbSonido, new[] { "ALARMA", "CAMPANA", "BEEP" }, AppSettings.Sonido);

            rbClaro.IsChecked = AppSettings.Tema == "Claro";
            rbOscuro.IsChecked = AppSettings.Tema == "Oscuro";
            rbSistema.IsChecked = AppSettings.Tema == "Sistema";

            sldTexto.Value = AppSettings.TamanoTexto;
            chkContraste.IsChecked = AppSettings.AltoContraste;
            chkAnimaciones.IsChecked = AppSettings.ReducirAnimaciones;

            chkNReservas.IsChecked = AppSettings.NotifReservas;
            chkNCancel.IsChecked = AppSettings.NotifCancelaciones;
            chkNMant.IsChecked = AppSettings.NotifMantenimiento;
            chkNLimp.IsChecked = AppSettings.NotifLimpieza;
            chkNCheck.IsChecked = AppSettings.NotifCheckins;
            chkNAct.IsChecked = AppSettings.NotifActSinMonitor;
            chkNEmerg.IsChecked = AppSettings.NotifEmergentes;
            chkNSonido.IsChecked = AppSettings.SonidoImportantes;
            chkSilencio.IsChecked = AppSettings.ModoSilencio;
            Loc.ApplyVisualTree(this);
        }

        private void ConfiguracionWindow_IdiomaChanged(object sender, EventArgs e)
        {
            Title = Loc.T("rawConfigTitle");
            ActualizarTextosIdioma();
            Loc.ApplyVisualTree(this);
        }

        private void ActualizarTextosIdioma()
        {
            lblUsuario.Text = Loc.T("rawCurrentUser") + " " + AppSettings.Usuario;
            lblEmail.Text = Loc.T("rawEmailLabel") + " " + AppSettings.Email;
            if (txtEjemplo != null) txtEjemplo.Text = Fmt.Ejemplo();
        }

        // Vista previa en vivo: se prueban los formatos que hay elegidos en los desplegables sin aplicarlos todavía
        private void Preview_Changed(object sender, SelectionChangedEventArgs e)
        {
            if (txtEjemplo == null || cmbHuso.SelectedItem == null || cmbCal.SelectedItem == null || cmbHora.SelectedItem == null
                || cmbMoneda.SelectedItem == null || cmbMedidas.SelectedItem == null || cmbDecimal.SelectedItem == null) return;
            string z = AppSettings.ZonaHoraria, c = AppSettings.FormatoCalendario, h = AppSettings.FormatoHora,
                   m = AppSettings.Moneda, u = AppSettings.Medidas, d = AppSettings.SeparadorDecimal;
            try
            {
                AppSettings.ZonaHoraria = (string)cmbHuso.SelectedItem;
                AppSettings.FormatoCalendario = (string)cmbCal.SelectedItem;
                AppSettings.FormatoHora = (string)cmbHora.SelectedItem;
                AppSettings.Moneda = (string)cmbMoneda.SelectedItem;
                AppSettings.Medidas = (string)cmbMedidas.SelectedItem;
                AppSettings.SeparadorDecimal = (string)cmbDecimal.SelectedItem;
                txtEjemplo.Text = Fmt.Ejemplo();
            }
            finally
            {
                AppSettings.ZonaHoraria = z; AppSettings.FormatoCalendario = c; AppSettings.FormatoHora = h;
                AppSettings.Moneda = m; AppSettings.Medidas = u; AppSettings.SeparadorDecimal = d;
            }
        }

        private static void Llenar(ComboBox c, string[] items, string seleccion)
        {
            c.ItemsSource = items;
            Loc.Combo(c);
            c.SelectedItem = Array.IndexOf(items, seleccion) >= 0 ? seleccion : items[0];
        }

        /// <summary>Vuelca los controles a AppSettings y aplica tema/tamaño/contraste.</summary>
        private void Guardar()
        {
            AppSettings.CierreSesionMin = int.Parse(((string)cmbCierre.SelectedItem).Split(' ')[0]);
            AppSettings.Tema = rbOscuro.IsChecked == true ? "Oscuro" : rbSistema.IsChecked == true ? "Sistema" : "Claro";
            AppSettings.TamanoTexto = sldTexto.Value;
            AppSettings.AltoContraste = chkContraste.IsChecked == true;
            AppSettings.ModoDaltonico = (string)cmbDaltonico.SelectedItem;
            AppSettings.ReducirAnimaciones = chkAnimaciones.IsChecked == true;

            AppSettings.ZonaHoraria = (string)cmbHuso.SelectedItem;
            AppSettings.FormatoCalendario = (string)cmbCal.SelectedItem;
            AppSettings.FormatoHora = (string)cmbHora.SelectedItem;
            AppSettings.Moneda = (string)cmbMoneda.SelectedItem;
            AppSettings.Medidas = (string)cmbMedidas.SelectedItem;
            AppSettings.SeparadorDecimal = (string)cmbDecimal.SelectedItem;

            AppSettings.NotifReservas = chkNReservas.IsChecked == true;
            AppSettings.NotifCancelaciones = chkNCancel.IsChecked == true;
            AppSettings.NotifMantenimiento = chkNMant.IsChecked == true;
            AppSettings.NotifLimpieza = chkNLimp.IsChecked == true;
            AppSettings.NotifCheckins = chkNCheck.IsChecked == true;
            AppSettings.NotifActSinMonitor = chkNAct.IsChecked == true;
            AppSettings.NotifEmergentes = chkNEmerg.IsChecked == true;
            AppSettings.SonidoImportantes = chkNSonido.IsChecked == true;
            AppSettings.Sonido = (string)cmbSonido.SelectedItem;
            AppSettings.ModoSilencio = chkSilencio.IsChecked == true;

            AppSettings.Aplicar();
        }

        private readonly DispatcherTimer okTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(3) };

        private void Aplicar_Click(object sender, RoutedEventArgs e)
        {
            Guardar();
            MostrarOk();
        }

        // Confirmación visible dentro de la propia ventana (el aviso de la principal quedaría tapado)
        private void MostrarOk()
        {
            txtOk.Text = "✔ " + Loc.T("cfgAplicada");
            txtOk.Foreground = Paleta.TextoSobre(Paleta.Ok);
            bdOk.Visibility = Visibility.Visible;
            Util.Fade(bdOk, 0, 1, 250);
            okTimer.Stop();
            okTimer.Tick -= OkTimer_Tick;
            okTimer.Tick += OkTimer_Tick;
            okTimer.Start();
        }

        private void OkTimer_Tick(object sender, EventArgs e)
        {
            okTimer.Stop();
            bdOk.Visibility = Visibility.Collapsed;
        }

        private void Aceptar_Click(object sender, RoutedEventArgs e)
        {
            Guardar();
            var main = Owner as MainWindow;
            Close();
            if (main != null) main.MostrarToast(Loc.T("cfgAplicada"));
        }

        private void Cancelar_Click(object sender, RoutedEventArgs e)
        {
            AppSettings.Tema = temaOriginal;
            AppSettings.TamanoTexto = tamanoOriginal;
            AppSettings.AltoContraste = contrasteOriginal;
            AppSettings.ModoDaltonico = daltonicoOriginal;
            AppSettings.ZonaHoraria = zonaOriginal;
            AppSettings.FormatoCalendario = calOriginal;
            AppSettings.FormatoHora = horaOriginal;
            AppSettings.Moneda = monedaOriginal;
            AppSettings.Medidas = medidasOriginal;
            AppSettings.SeparadorDecimal = decimalOriginal;
            AppSettings.Aplicar();
            Close();
        }

        private void CambiarPass_Click(object sender, RoutedEventArgs e)
        {
            MessageBox.Show(Loc.T("msgCambiarPass"), "Bungalo APP",
                MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void Atajos_Click(object sender, RoutedEventArgs e)
        {
            MessageBox.Show(Loc.T("msgAtajos"),
                Loc.T("msgAtajosTitulo"), MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void Probar_Click(object sender, RoutedEventArgs e)
        {
            if (chkSilencio.IsChecked == true)
            {
                MessageBox.Show(Loc.T("msgSilencio"), "Bungalo APP", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            switch ((string)cmbSonido.SelectedItem)
            {
                case "CAMPANA": SystemSounds.Asterisk.Play(); break;
                case "BEEP": SystemSounds.Beep.Play(); break;
                default: SystemSounds.Exclamation.Play(); break;
            }
        }

        private void Abrir(string url)
        {
            try { Process.Start(url); }
            catch { MessageBox.Show(Loc.T("msgNoAbrir") + url); }
        }

        private void Docs_Click(object sender, RoutedEventArgs e) { Abrir("https://github.com/RaulMartinez30/IPO-I"); }

        private void Soporte_Click(object sender, RoutedEventArgs e)
        {
            MessageBox.Show(Loc.T("msgSoporte"), "Bungalo APP",
                MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void Terminos_Click(object sender, RoutedEventArgs e)
        {
            MessageBox.Show(Loc.T("msgTerminos"), "Bungalo APP", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void Privacidad_Click(object sender, RoutedEventArgs e)
        {
            MessageBox.Show(Loc.T("msgPrivacidad"), "Bungalo APP", MessageBoxButton.OK, MessageBoxImage.Information);
        }
    }
}
