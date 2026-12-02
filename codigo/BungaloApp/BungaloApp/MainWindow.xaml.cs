using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Runtime.InteropServices;
using System.Windows.Threading;

namespace BungaloApp
{
    public partial class MainWindow : Window
    {
        private string actual = "panel";
        private bool suprimir;
        private DateTime ultimaActividad = DateTime.Now;
        private readonly DateTime inicioSesion = DateTime.Now;
        private readonly DispatcherTimer timer = new DispatcherTimer();
        private readonly DispatcherTimer toastTimer = new DispatcherTimer();

        public MainWindow()
        {
            InitializeComponent();

            imgAvatar.Source = Util.Img("avatar.jpg");
            txtUsuario.Text = AppSettings.Usuario;

            ConstruirTextos();
            ConstruirNav();
            Navegar("panel");

            Loaded += (s, e) => AppSettings.Aplicar();

            // Cierre de sesión automático por inactividad
            // Cualquier ratón o teclado en CUALQUIER ventana de la app (también Configuración) cuenta como actividad
            InputManager.Current.PreProcessInput += ActividadGlobal;
            PreviewKeyDown += MainWindow_PreviewKeyDown;
            timer.Interval = TimeSpan.FromSeconds(20);
            timer.Tick += Timer_Tick;
            toastTimer.Tick += ToastTimer_Tick;
            timer.Start();
            AppSettings.IdiomaChanged += PrefsCambiadas;
            Closed += (s, e) =>
            {
                timer.Stop(); toastTimer.Stop();
                InputManager.Current.PreProcessInput -= ActividadGlobal;
                AppSettings.IdiomaChanged -= PrefsCambiadas;
            };
        }

        // Al aplicar los ajustes (formatos, zona horaria, idioma...) se repinta la cabecera
        private void PrefsCambiadas(object sender, EventArgs e)
        {
            ConstruirTextos();
        }

        // ---------- Textos y navegación ----------

        private void ConstruirTextos()
        {
            // Fecha y hora según el formato y la zona horaria elegidos en Ajustes
            DateTime acceso = Fmt.EnZona(inicioSesion);
            txtUltimoAcceso.Text = Loc.T("ultimo") + ": " + Fmt.Fecha(acceso) + " | " + Fmt.Hora(acceso)
                                   + (Fmt.Hora24 ? "h" : "") + "  (" + Fmt.OffsetTxt() + ")";
            // El botón de idioma muestra la bandera del idioma actual (si no hubiera imagen, el texto ES/EN)
            var bandera = Util.Bandera(AppSettings.Idioma);
            if (bandera != null)
                btnIdioma.Content = new Image { Source = bandera, Height = 22, Stretch = Stretch.Uniform };
            else
                btnIdioma.Content = AppSettings.Idioma;
            btnIdioma.ToolTip = Loc.T("cambiarIdioma");
            btnAyuda.ToolTip = Loc.T("ayuda");
            btnAjustes.ToolTip = Loc.T("ajustes");
            btnSalir.ToolTip = Loc.T("salir");
            btnAvisos.ToolTip = Loc.T("ttAvisos");
            ActualizarAvisos();
        }

        private void ConstruirNav()
        {
            suprimir = true;
            lstNav.Items.Clear();
            AddNav("panel", "📊");
            AddNav("reservas", "📅");
            AddNav("alojamientos", "🏕");
            AddNav("actividades", "🥾");
            AddNav("personal", "👥");
            suprimir = false;
        }

        private void AddNav(string clave, string icono)
        {
            var sp = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center };
            sp.Children.Add(new TextBlock
            {
                Text = icono, FontSize = 28, HorizontalAlignment = HorizontalAlignment.Center,
                FontFamily = new FontFamily("Segoe UI Emoji")
            });
            sp.Children.Add(new TextBlock
            {
                Text = Loc.T(clave), FontWeight = FontWeights.SemiBold, TextAlignment = TextAlignment.Center,
                TextWrapping = TextWrapping.Wrap
            });
            lstNav.Items.Add(new ListBoxItem { Tag = clave, Content = sp, ToolTip = TooltipNav(clave) });
        }

        private static string TooltipNav(string clave)
        {
            switch (clave)
            {
                case "panel": return "Panel principal: resumen del complejo y gráficas (Ctrl+1)";
                case "reservas": return "Reservas: consultar, crear y modificar reservas (Ctrl+2)";
                case "alojamientos": return "Alojamientos: parcelas y bungalows, y su disponibilidad (Ctrl+3)";
                case "actividades": return "Actividades: gestión de las actividades del camping (Ctrl+4)";
                case "personal": return "Personal: guías y monitores contratados (Ctrl+5)";
                default: return null;
            }
        }

        private void MarcarNav(string clave)
        {
            suprimir = true;
            foreach (ListBoxItem it in lstNav.Items)
                if ((string)it.Tag == clave) lstNav.SelectedItem = it;
            suprimir = false;
        }

        /// <summary>Cambia la vista central. Las vistas pueden llamar a este método (p. ej. "Ir al alojamiento").</summary>
        public void Navegar(string clave, string seleccion = null)
        {
            UserControl vista;
            switch (clave)
            {
                case "reservas": vista = new ReservasView(seleccion); break;
                case "alojamientos": vista = new AlojamientosView(seleccion); break;
                case "actividades": vista = new ActividadesView(seleccion); break;
                case "personal": vista = new PersonalView(); break;
                default: clave = "panel"; vista = new DashboardView(); break;
            }
            contenido.Content = vista;
            Fmt.RefrescarDatePickers(vista);      // las fechas se escriben según el formato elegido
            actual = clave;
            MarcarNav(clave);
            ActualizarAvisos();

            // Actualizar headers después de cambiar idioma
            if (vista is ReservasView rv) rv.ActualizarHeaders();
            else if (vista is AlojamientosView av) av.ActualizarHeaders();
            else if (vista is ActividadesView acv) acv.ActualizarHeaders();

            // Aplicar traducción visual a la vista cargada
            Loc.ApplyVisualTree(vista);
        }

        private void lstNav_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (suprimir) return;
            var it = lstNav.SelectedItem as ListBoxItem;
            if (it != null) Navegar((string)it.Tag);
        }

        private void MainWindow_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            ultimaActividad = DateTime.Now;
            // Solo Ctrl+número. En teclados como el español, AltGr se detecta como Ctrl+Alt
            // y escribir @ (AltGr+2), # (AltGr+3)... cambiaba de pestaña sin querer.
            if (Keyboard.Modifiers != ModifierKeys.Control) return;
            switch (e.Key)
            {
                case Key.D1: Navegar("panel"); e.Handled = true; break;
                case Key.D2: Navegar("reservas"); e.Handled = true; break;
                case Key.D3: Navegar("alojamientos"); e.Handled = true; break;
                case Key.D4: Navegar("actividades"); e.Handled = true; break;
                case Key.D5: Navegar("personal"); e.Handled = true; break;
            }
        }

        // ---------- Aviso flotante (no bloquea la ventana, a diferencia de un MessageBox) ----------

        public void MostrarToast(string mensaje, bool error = false)
        {
            txtToast.Text = mensaje;
            string colorAviso = error ? Paleta.Malo : Paleta.Ok;     // cambia con el modo daltónico
            toast.Background = new SolidColorBrush(Paleta.Col(colorAviso));
            txtToast.Foreground = Paleta.TextoSobre(colorAviso);
            toast.Visibility = Visibility.Visible;
            toast.BeginAnimation(OpacityProperty, null);
            toastDesp.BeginAnimation(TranslateTransform.YProperty, null);

            if (AppSettings.ReducirAnimaciones)
            {
                toast.Opacity = 1;
                toastDesp.Y = 0;
            }
            else
            {
                toast.Opacity = 0;
                toastDesp.Y = 20;
                toast.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(220)));
                toastDesp.BeginAnimation(TranslateTransform.YProperty,
                    new DoubleAnimation(20, 0, TimeSpan.FromMilliseconds(260)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } });
            }

            toastTimer.Stop();
            toastTimer.Interval = TimeSpan.FromSeconds(error ? 4.5 : 2.8);
            toastTimer.Start();
        }

        private void ToastTimer_Tick(object sender, EventArgs e)
        {
            toastTimer.Stop();
            if (AppSettings.ReducirAnimaciones) { toast.Visibility = Visibility.Collapsed; return; }
            var a = new DoubleAnimation(1, 0, TimeSpan.FromMilliseconds(350));
            a.Completed += (s, ev) => { if (!toastTimer.IsEnabled) toast.Visibility = Visibility.Collapsed; };
            toast.BeginAnimation(OpacityProperty, a);
        }

        // ---------- Cabecera ----------

        private void ActualizarAvisos()
        {
            btnAvisos.Content = "⚠ " + Loc.T("avisos") + ": " + DataStore.ObtenerAvisos().Count;
        }

        private void btnAvisos_Click(object sender, RoutedEventArgs e)
        {
            var menu = new ContextMenu { PlacementTarget = btnAvisos, Placement = PlacementMode.Bottom };
            var avisos = DataStore.ObtenerAvisosDetallados();
            if (avisos.Count == 0)
                menu.Items.Add(new MenuItem { Header = Loc.T("sinAvisos"), IsEnabled = false });
            foreach (Aviso a in avisos)
            {
                Aviso av = a;
                var mi = new MenuItem { Header = av.Texto, ToolTip = Loc.Translate(av.Ayuda), Cursor = Cursors.Hand };
                // al pulsar, lleva a la pantalla donde se resuelve el aviso
                mi.Click += (o, ev) => Navegar(av.Destino, av.Seleccion);
                menu.Items.Add(mi);
            }
            menu.IsOpen = true;
        }

        private void btnIdioma_Click(object sender, RoutedEventArgs e)
        {
            AppSettings.Idioma = AppSettings.Idioma == "ES" ? "EN" : "ES";
            ConstruirTextos();
            ConstruirNav();
            Navegar(actual);
            Loc.ApplyVisualTree(this);
        }

        private void btnAyuda_Click(object sender, RoutedEventArgs e)
        {
            new ConfiguracionWindow(5) { Owner = this }.ShowDialog();
        }

        private void btnAjustes_Click(object sender, RoutedEventArgs e)
        {
            new ConfiguracionWindow(0) { Owner = this }.ShowDialog();
            ConstruirTextos();
        }

        private void btnSalir_Click(object sender, RoutedEventArgs e)
        {
            if (MessageBox.Show(Loc.T("confSalir"), "Bungalo APP", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
                return;
            VolverALogin();
        }

        private void VolverALogin()
        {
            timer.Stop();
            new LoginWindow().Show();
            Close();
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct PUNTO { public int X, Y; }
        [DllImport("user32.dll")]
        private static extern bool GetCursorPos(out PUNTO p);
        private PUNTO ultimaPosRaton;

        // Solo cuenta como actividad lo que hace una persona: teclas, texto, clics, rueda
        // y movimiento REAL del ratón. WPF genera por su cuenta eventos de ratón "sintéticos"
        // (al cambiar el layout, abrirse un tooltip, una animación...) aunque el ratón esté quieto;
        // contarlos reiniciaba el contador de inactividad y la sesión nunca se cerraba.
        private void ActividadGlobal(object sender, PreProcessInputEventArgs e)
        {
            InputEventArgs i = e.StagingItem.Input;

            if (i is KeyEventArgs || i is TextCompositionEventArgs ||
                i is MouseButtonEventArgs || i is MouseWheelEventArgs)
            {
                ultimaActividad = DateTime.Now;
                return;
            }

            if (i is MouseEventArgs)
            {
                PUNTO p;
                if (GetCursorPos(out p) && (p.X != ultimaPosRaton.X || p.Y != ultimaPosRaton.Y))
                {
                    ultimaPosRaton = p;
                    ultimaActividad = DateTime.Now;
                }
            }
        }

        // Cierra las ventanas hijas (Configuración, mapa...), vuelve al login y lo avisa sin bloquear con un cuadro de diálogo
        private void CerrarPorInactividad()
        {
            foreach (Window w in OwnedWindows.Cast<Window>().ToList()) w.Close();
            var login = new LoginWindow();
            login.Show();
            login.MostrarAviso(Loc.T("msgInactividad"));
            Close();
        }

        private void Timer_Tick(object sender, EventArgs e)
        {
            if ((DateTime.Now - ultimaActividad).TotalMinutes >= AppSettings.CierreSesionMin)
            {
                timer.Stop();
                CerrarPorInactividad();
            }
        }
    }
}
