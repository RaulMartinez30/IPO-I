using System;
using System.Windows;
using System.Windows.Media;
using Microsoft.Win32;

namespace BungaloApp
{
    /// <summary>Ajustes de la aplicación (en memoria mientras la app está abierta).</summary>
    public static class AppSettings
    {
        // Evento para escuchar cambios de idioma
        public static event EventHandler IdiomaChanged;

        private static string idioma = "ES";

        // General
        public static string Usuario = "Pascual Duarte";
        public static string Email = "pascualDuarte@esi.com";
        public static int CierreSesionMin = 15;

        public static string Idioma
        {
            get { return idioma; }
            set
            {
                if (idioma != value)
                {
                    idioma = value;
                    IdiomaChanged?.Invoke(null, EventArgs.Empty);
                }
            }
        }

        // Aspecto y accesibilidad
        public static string Tema = "Claro";           // Claro / Oscuro / Sistema
        public static double TamanoTexto = 13;
        public static bool AltoContraste = false;
        public static string ModoDaltonico = "Desactivado";
        public static bool ReducirAnimaciones = false;
        public static bool Oscuro = false;             // lo calcula Aplicar() (tema oscuro o alto contraste)

        // Preferencias
        public static string ZonaHoraria = "UTC+1 (Europa/Madrid)";
        public static string FormatoCalendario = "dd/mm/aaaa";
        public static string FormatoHora = "24 horas";
        public static string Moneda = "Euro (€)";
        public static string Medidas = "Metros/m²";
        public static string SeparadorDecimal = "1.000,00 (Europa)";

        // Notificaciones
        public static bool NotifReservas = true, NotifCancelaciones = true, NotifMantenimiento = true,
                           NotifLimpieza = true, NotifCheckins = true, NotifActSinMonitor = true,
                           NotifEmergentes = true, SonidoImportantes = true, ModoSilencio = false;
        public static string Sonido = "ALARMA";

        private static Brush B(string hex)
        {
            return new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
        }

        private static bool SistemaEsClaro()
        {
            try
            {
                object v = Registry.GetValue(@"HKEY_CURRENT_USER\SOFTWARE\Microsoft\Windows\CurrentVersion\Themes\Personalize", "AppsUseLightTheme", 1);
                return v == null || (int)v != 0;
            }
            catch { return true; }
        }

        /// <summary>Aplica tema, contraste y tamaño de texto a toda la aplicación.</summary>
        public static void Aplicar()
        {
            var r = Application.Current.Resources;
            string t = Tema == "Sistema" ? (SistemaEsClaro() ? "Claro" : "Oscuro") : Tema;
            Oscuro = AltoContraste || t == "Oscuro";

            if (AltoContraste)
            {
                r["AppBg"] = B("#000000"); r["PanelBg"] = B("#000000"); r["TextBrush"] = B("#FFFF00");
                r["LineBrush"] = B("#FFFFFF"); r["MutedBrush"] = B("#FFFFFF");
                r["AltRowBg"] = B("#141414"); r["HeaderBg"] = B("#2B2B2B"); r["GridLineBrush"] = B("#FFFFFF");
                r["InputBg"] = B("#000000"); r["InputText"] = B("#FFFF00"); r["InputBorder"] = B("#FFFFFF");
            }
            else if (t == "Oscuro")
            {
                r["AppBg"] = B("#1E2128"); r["PanelBg"] = B("#2A2E37"); r["TextBrush"] = B("#EDEDED");
                r["LineBrush"] = B("#8A8F9A"); r["MutedBrush"] = B("#A0A5B0");
                r["AltRowBg"] = B("#323743"); r["HeaderBg"] = B("#3A3F4B"); r["GridLineBrush"] = B("#4A4F5A");
                r["InputBg"] = B("#1B1E24"); r["InputText"] = B("#EDEDED"); r["InputBorder"] = B("#8A8F9A");
            }
            else
            {
                r["AppBg"] = B("#F2F4F7"); r["PanelBg"] = B("#FFFFFF"); r["TextBrush"] = B("#1E1E1E");
                r["LineBrush"] = B("#000000"); r["MutedBrush"] = B("#6B6B6B");
                r["AltRowBg"] = B("#F0F0F0"); r["HeaderBg"] = B("#CFCFCF"); r["GridLineBrush"] = B("#DDDDDD");
                r["InputBg"] = B("#FFFFFF"); r["InputText"] = B("#1E1E1E"); r["InputBorder"] = B("#7A7A7A");
            }

            foreach (Window w in Application.Current.Windows)
            {
                w.FontSize = TamanoTexto;
                if (w.IsLoaded) Util.TituloOscuro(w, Oscuro);
            }
        }
    }
}
