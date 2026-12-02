using System;
using System.Windows;
using System.Windows.Controls;

namespace BungaloApp
{
    /// <summary>
    /// Lógica de interacción para App.xaml
    /// </summary>
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            // Tooltips globales: aparecen a los 300 ms y se quedan 10 s
            ToolTipService.InitialShowDelayProperty.OverrideMetadata(typeof(DependencyObject), new FrameworkPropertyMetadata(300));
            ToolTipService.ShowDurationProperty.OverrideMetadata(typeof(DependencyObject), new FrameworkPropertyMetadata(10000));

            // Todas las ventanas: icono de la aplicación (barra de tareas y título) y barra de título según el tema
            EventManager.RegisterClassHandler(typeof(Window), FrameworkElement.LoadedEvent, new RoutedEventHandler((s, ev) =>
            {
                var w = s as Window;
                if (w == null) return;
                if (w.Icon == null) w.Icon = Util.IconoApp();
                Util.TituloOscuro(w, AppSettings.Oscuro);
                w.Language = AppSettings.Lenguaje;          // formato de fecha de los DatePicker y nombres de mes
                Fmt.RefrescarDatePickers(w);
            }));

            // Tasas de cambio actuales para la conversión de moneda (si no hay internet se usan valores orientativos)
            Fmt.ActualizarTasas();

            base.OnStartup(e);
        }
    }
}
