using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Markup;
using System.Windows.Media;
using Microsoft.Win32;

namespace BungaloApp
{
    /// <summary>Ajustes de la aplicación (en memoria mientras la app está abierta).</summary>
    public static class AppSettings
    {
        // Avisan a las pantallas de que deben volver a pintarse:
        //  - al cambiar de idioma
        //  - al aplicar los ajustes (tema, formatos de fecha/hora, moneda, medidas...)
        // Quien se suscribe a IdiomaChanged recibe los dos avisos, así cada vista refresca sus textos con un único manejador.
        private static EventHandler idiomaHandlers, prefsHandlers;
        public static event EventHandler IdiomaChanged
        {
            add { idiomaHandlers += value; prefsHandlers += value; }
            remove { idiomaHandlers -= value; prefsHandlers -= value; }
        }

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
                    AplicarLenguaje();
                    if (idiomaHandlers != null) idiomaHandlers(null, EventArgs.Empty);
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
        public static string ZonaHoraria = Fmt.ZonaPorDefecto();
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
            var b = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
            b.Freeze();
            return b;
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

        // Todos los colores de un tema de una vez
        private static void Tema_(ResourceDictionary r, string appBg, string panelBg, string text, string line, string muted,
                                  string alt, string header, string grid, string inBg, string inText, string inBorder,
                                  string selBg, string selText, string selSoft, string accBg, string accText, string link, string err,
                                  string btnBlueBg, string btnBlueFg, string btnRedBg, string btnRedFg, string btnGrayBg, string btnGrayFg, string btnBorder)
        {
            r["AppBg"] = B(appBg); r["PanelBg"] = B(panelBg); r["TextBrush"] = B(text);
            r["LineBrush"] = B(line); r["MutedBrush"] = B(muted);
            r["AltRowBg"] = B(alt); r["HeaderBg"] = B(header); r["GridLineBrush"] = B(grid);
            r["InputBg"] = B(inBg); r["InputText"] = B(inText); r["InputBorder"] = B(inBorder);
            r["SelBg"] = B(selBg); r["SelText"] = B(selText); r["SelSoft"] = B(selSoft);
            r["AccentBg"] = B(accBg); r["AccentText"] = B(accText);
            r["LinkBrush"] = B(link); r["ErrBrush"] = B(err);
            r["BtnBlueBg"] = B(btnBlueBg); r["BtnBlueFg"] = B(btnBlueFg);
            r["BtnRedBg"] = B(btnRedBg); r["BtnRedFg"] = B(btnRedFg);
            r["BtnGrayBg"] = B(btnGrayBg); r["BtnGrayFg"] = B(btnGrayFg);
            r["BtnBorder"] = B(btnBorder);
        }

        /// <summary>Aplica tema, contraste, daltonismo, formatos y tamaño de texto a toda la aplicación.</summary>
        public static void Aplicar()
        {
            var r = Application.Current.Resources;
            string t = Tema == "Sistema" ? (SistemaEsClaro() ? "Claro" : "Oscuro") : Tema;
            Oscuro = AltoContraste || t == "Oscuro";

            if (AltoContraste)
            {
                // Estilo "alto contraste negro" de Windows: texto blanco sobre negro; lo seleccionado y los enlaces en amarillo;
                // los botones llevan fondo claro con texto negro (relación de contraste superior a 14:1).
                Tema_(r, "#000000", "#000000", "#FFFFFF", "#FFFFFF", "#E6E6E6",
                      "#161616", "#2B2B2B", "#9A9A9A", "#000000", "#FFFFFF", "#FFFFFF",
                      "#FFFF00", "#000000", "#66FFFF00", "#FFFF00", "#000000", "#FFFF00", "#FF7F7F",
                      "#00FFFF", "#000000", "#FF8F8F", "#000000", "#FFFFFF", "#000000", "#FFFFFF");
            }
            else if (t == "Oscuro")
            {
                Tema_(r, "#1E2128", "#2A2E37", "#EDEDED", "#8A8F9A", "#A9AEB9",
                      "#323743", "#3A3F4B", "#4A4F5A", "#1B1E24", "#EDEDED", "#8A8F9A",
                      "#1A73E8", "#FFFFFF", "#445DADE2", "#5DADE2", "#000000", "#8AB4F8", "#FF7B7B",
                      "#1A73E8", "#FFFFFF", "#D32F2F", "#FFFFFF", "#D0D0D0", "#000000", "#000000");
            }
            else
            {
                Tema_(r, "#F2F4F7", "#FFFFFF", "#1E1E1E", "#000000", "#6B6B6B",
                      "#F0F0F0", "#CFCFCF", "#DDDDDD", "#FFFFFF", "#1E1E1E", "#7A7A7A",
                      "#1A73E8", "#FFFFFF", "#445DADE2", "#5DADE2", "#000000", "#0B57D0", "#D32F2F",
                      "#1A73E8", "#FFFFFF", "#D32F2F", "#FFFFFF", "#D0D0D0", "#000000", "#000000");
            }

            // Colores de estado (libre/ocupado/..., correcto/aviso/error). Cambian con el modo daltónico.
            Paleta.Calcular();
            r["ColLibre"] = B(Paleta.Libre); r["ColOcupado"] = B(Paleta.Ocupado);
            r["ColReservado"] = B(Paleta.Reservado); r["ColNoDisp"] = B(Paleta.NoDisp);
            r["ColOk"] = B(Paleta.Ok); r["ColWarn"] = B(Paleta.Aviso); r["ColBad"] = B(Paleta.Malo);

            // Modo daltónico: además de los colores de estado, cambian los de TODA la interfaz
            // (selección, botones azul y rojo, pestañas, enlaces, errores y acentos).
            if (Paleta.Daltonico && !AltoContraste)
            {
                string pt = Paleta.TextoSobreHex(Paleta.Primario);
                r["SelBg"] = B(Paleta.Primario); r["SelText"] = B(pt);
                r["SelSoft"] = B("#44" + Paleta.Primario.Substring(1));
                r["AccentBg"] = B(Paleta.PrimarioSuave); r["AccentText"] = B(Paleta.TextoSobreHex(Paleta.PrimarioSuave));
                r["BtnBlueBg"] = B(Paleta.Primario); r["BtnBlueFg"] = B(pt);
                r["BtnRedBg"] = B(Paleta.Malo); r["BtnRedFg"] = B(Paleta.TextoSobreHex(Paleta.Malo));
                r["ErrBrush"] = B(Paleta.Malo);
                r["LinkBrush"] = B(Oscuro ? Paleta.PrimarioSuave : Paleta.Primario);
            }

            AplicarLenguaje();
            foreach (Window w in Application.Current.Windows)
            {
                w.FontSize = TamanoTexto;
                if (w.IsLoaded) Util.TituloOscuro(w, Oscuro);
            }

            if (prefsHandlers != null) prefsHandlers(null, EventArgs.Empty);
        }

        // ---- Idioma de los controles (decide el formato de fecha del DatePicker y los nombres de mes del calendario)

        public static XmlLanguage Lenguaje
        {
            get
            {
                bool en = idioma == "EN";
                string f = FormatoCalendario ?? "";
                string tag;
                if (f.StartsWith("mm")) tag = en ? "en-US" : "es-US";      // mes/día/año
                else if (f.StartsWith("aaaa")) tag = "en-CA";              // año-mes-día (ISO)
                else tag = en ? "en-GB" : "es-ES";                         // día/mes/año
                return XmlLanguage.GetLanguage(tag);
            }
        }

        /// <summary>Pone el idioma de formato en todas las ventanas abiertas y repinta las fechas de los DatePicker.</summary>
        public static void AplicarLenguaje()
        {
            if (Application.Current == null) return;
            XmlLanguage l = Lenguaje;
            foreach (Window w in Application.Current.Windows)
            {
                w.Language = l;
                Fmt.RefrescarDatePickers(w);
            }
        }
    }

    // ====================================================================================================
    //  PALETA DE COLORES DE ESTADO (modo daltónico / alto contraste)
    // ====================================================================================================

    public static class Paleta
    {
        public static string Libre = "#4CAF50", Ocupado = "#E53935", Reservado = "#FDD835", NoDisp = "#757575";
        public static string Ok = "#2E9E4F", Aviso = "#F59E0B", Malo = "#D32F2F";
        /// <summary>Si es true, además del color se añade un símbolo (✓ ✕ ◐ –) para no depender solo del color.</summary>
        public static bool Simbolos;
        /// <summary>Color principal de la interfaz (selección, botones azules, pestañas) y su versión clara.</summary>
        public static string Primario = "#1A73E8", PrimarioSuave = "#5DADE2";
        /// <summary>True si hay un modo daltónico activo.</summary>
        public static bool Daltonico;

        public static void Calcular()
        {
            string m = AppSettings.ModoDaltonico;
            bool osc = AppSettings.Oscuro;
            Simbolos = true;
            Daltonico = false;
            Primario = "#1A73E8"; PrimarioSuave = "#5DADE2";

            if (m == "Protanopia" || m == "Deuteranopia")
            {
                Daltonico = true;
                Primario = "#0072B2"; PrimarioSuave = "#56B4E9";
                // Paleta Okabe-Ito: se distingue bien con ceguera al rojo o al verde (azul / naranja / amarillo)
                Libre = "#0072B2"; Ocupado = "#D55E00"; Reservado = "#F0E442"; NoDisp = "#7F7F7F";
                Ok = osc ? "#56B4E9" : "#0072B2"; Aviso = osc ? "#F0E442" : "#B07A00"; Malo = osc ? "#FF9A52" : "#C24E00";
            }
            else if (m == "Tritanopia")
            {
                Daltonico = true;
                Primario = "#00695C"; PrimarioSuave = "#4DB6AC";
                // Con tritanopia se confunden azul/verde y amarillo/violeta: se juega con rojo, verde oscuro y claridad
                Libre = "#00695C"; Ocupado = "#E53935"; Reservado = "#FFEE58"; NoDisp = "#9E9E9E";
                Ok = osc ? "#4DB6AC" : "#00695C"; Aviso = osc ? "#FFE082" : "#8D6E00"; Malo = osc ? "#FF7B7B" : "#C62828";
            }
            else if (AppSettings.AltoContraste)
            {
                Libre = "#00E676"; Ocupado = "#FF5252"; Reservado = "#FFFF00"; NoDisp = "#FFFFFF";
                Ok = "#00E676"; Aviso = "#FFFF00"; Malo = "#FF7B7B";
            }
            else
            {
                Simbolos = false;
                Libre = "#4CAF50"; Ocupado = "#E53935"; Reservado = "#FDD835"; NoDisp = "#757575";
                Ok = osc ? "#4CC36A" : "#2E9E4F"; Aviso = osc ? "#FFB74D" : "#F59E0B"; Malo = osc ? "#FF7B7B" : "#D32F2F";
            }
        }

        public static Color Col(string hex) { return (Color)ColorConverter.ConvertFromString(hex); }

        /// <summary>Texto negro o blanco, según cuál se lea mejor sobre ese color de fondo.</summary>
        public static Brush TextoSobre(string hex)
        {
            Color c = Col(hex);
            double lum = (0.299 * c.R + 0.587 * c.G + 0.114 * c.B) / 255.0;
            return lum > 0.6 ? Brushes.Black : Brushes.White;
        }

        public static string TextoSobreHex(string hex)
        {
            return ReferenceEquals(TextoSobre(hex), Brushes.Black) ? "#000000" : "#FFFFFF";
        }

        /// <summary>Símbolo del estado de un alojamiento en el mapa: free / occupied / reserved / unavailable.</summary>
        public static string Simbolo(string estado)
        {
            switch (estado)
            {
                case "free": return "✓";
                case "occupied": return "✕";
                case "reserved": return "◐";
                default: return "–";
            }
        }
    }

    // ====================================================================================================
    //  FORMATOS: fecha, hora, zona horaria, moneda (con conversión) y medidas
    // ====================================================================================================

    public static class Fmt
    {
        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        // ---------------------------------------------------------------- fecha

        public static string PatronFecha(bool corta)
        {
            string f = AppSettings.FormatoCalendario ?? "";
            if (f.StartsWith("mm")) return corta ? "MM/dd/yy" : "MM/dd/yyyy";
            if (f.StartsWith("aaaa")) return corta ? "yy-MM-dd" : "yyyy-MM-dd";
            return corta ? "dd/MM/yy" : "dd/MM/yyyy";
        }

        public static string Fecha(DateTime d, bool corta = false)
        {
            return d.ToString(PatronFecha(corta), Inv);
        }

        /// <summary>Día y mes (etiquetas de las gráficas).</summary>
        public static string DiaMes(DateTime d)
        {
            string f = AppSettings.FormatoCalendario ?? "";
            if (f.StartsWith("mm")) return d.ToString("MM/dd", Inv);
            if (f.StartsWith("aaaa")) return d.ToString("MM-dd", Inv);
            return d.ToString("dd/MM", Inv);
        }

        // ---------------------------------------------------------------- hora

        public static bool Hora24 { get { return AppSettings.FormatoHora != "12 AM/PM"; } }

        public static string Hora(DateTime d)
        {
            return Hora24 ? d.ToString("HH:mm", Inv) : d.ToString("hh:mm tt", Inv);
        }

        /// <summary>Convierte una hora interna «HH:mm» al formato elegido (24 h o 12 h AM/PM).</summary>
        public static string Hora(string hhmm)
        {
            TimeSpan t;
            if (string.IsNullOrEmpty(hhmm) || !TimeSpan.TryParse(hhmm, Inv, out t)) return hhmm ?? "";
            return Hora(DateTime.Today.Add(t));
        }

        // ---------------------------------------------------------------- zona horaria

        public static string ZonaPorDefecto()
        {
            try { return TimeZoneInfo.FindSystemTimeZoneById("Romance Standard Time").DisplayName; }
            catch { return TimeZoneInfo.Local.DisplayName; }
        }

        public static List<string> NombresZonas()
        {
            return TimeZoneInfo.GetSystemTimeZones().Select(z => z.DisplayName).ToList();
        }

        public static TimeZoneInfo Zona
        {
            get
            {
                foreach (TimeZoneInfo z in TimeZoneInfo.GetSystemTimeZones())
                    if (z.DisplayName == AppSettings.ZonaHoraria) return z;
                return TimeZoneInfo.Local;
            }
        }

        /// <summary>Convierte una hora del ordenador a la zona horaria elegida en Ajustes.</summary>
        public static DateTime EnZona(DateTime local)
        {
            try { return TimeZoneInfo.ConvertTime(local, Zona); }
            catch { return local; }
        }

        public static string OffsetTxt()
        {
            TimeSpan off;
            try { off = Zona.GetUtcOffset(DateTime.UtcNow); } catch { off = TimeSpan.Zero; }
            return "UTC" + (off < TimeSpan.Zero ? "-" : "+") + off.ToString("hh\\:mm");
        }

        // ---------------------------------------------------------------- moneda

        // Cuántas unidades de cada moneda equivalen a 1 euro. Valores orientativos de partida;
        // al arrancar se intentan actualizar con los de internet (Banco Central Europeo, vía frankfurter.app).
        private static readonly Dictionary<string, decimal> tasas = new Dictionary<string, decimal>
        {
            { "EUR", 1m }, { "USD", 1.08m }, { "GBP", 0.85m }
        };
        public static string FechaTasas = "";    // fecha de las tasas descargadas ("" = valores orientativos)

        public static string Codigo
        {
            get
            {
                string m = AppSettings.Moneda ?? "";
                if (m.Contains("$")) return "USD";
                if (m.Contains("£")) return "GBP";
                return "EUR";
            }
        }

        public static string Simbolo
        {
            get { switch (Codigo) { case "USD": return "$"; case "GBP": return "£"; default: return "€"; } }
        }

        public static decimal Tasa { get { return tasas[Codigo]; } }

        private static bool Europeo
        {
            get { return !(AppSettings.SeparadorDecimal ?? "").StartsWith("1,000"); }
        }

        public static NumberFormatInfo Nfi
        {
            get
            {
                return Europeo
                    ? new NumberFormatInfo { NumberDecimalSeparator = ",", NumberGroupSeparator = "." }
                    : new NumberFormatInfo { NumberDecimalSeparator = ".", NumberGroupSeparator = "," };
            }
        }

        /// <summary>Todos los importes se guardan en euros. Esto los pasa a la moneda elegida.</summary>
        public static decimal AMoneda(decimal euros) { return euros * Tasa; }
        public static decimal AEuros(decimal enMoneda) { return Tasa == 0 ? enMoneda : enMoneda / Tasa; }

        /// <summary>Importe (guardado en euros) ya convertido y con símbolo: «97,20 $», «£76.50»...</summary>
        public static string Dinero(decimal euros)
        {
            decimal v = Math.Round(AMoneda(euros), 2);
            string n = v.ToString("#,##0.00", Nfi);
            return Codigo == "EUR" ? n + " €" : Simbolo + n;
        }

        /// <summary>Número para escribir en un campo (sin separador de miles), con el separador decimal elegido.</summary>
        public static string Numero(decimal v, int decimales)
        {
            string f = decimales <= 0 ? "0" : "0." + new string('0', decimales);
            return v.ToString(f, Nfi);
        }

        // ---------------------------------------------------------------- medidas

        public static bool Pies { get { return (AppSettings.Medidas ?? "").StartsWith("Pies"); } }
        public static string UnidadSup { get { return Pies ? "ft²" : "m²"; } }
        private const decimal M2AFt2 = 10.7639m;
        public static decimal ASup(decimal m2) { return Pies ? m2 * M2AFt2 : m2; }
        public static decimal DeSup(decimal v) { return Pies ? v / M2AFt2 : v; }

        // ---------------------------------------------------------------- descarga de tasas

        public static async void ActualizarTasas()
        {
            try
            {
                ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072;   // TLS 1.2
                string json;
                using (var c = new HttpClient { Timeout = TimeSpan.FromSeconds(6) })
                    json = await c.GetStringAsync("https://api.frankfurter.app/latest?from=EUR&to=USD,GBP");

                decimal usd, gbp;
                Match mu = Regex.Match(json, "\"USD\"\\s*:\\s*([0-9.]+)");
                Match mg = Regex.Match(json, "\"GBP\"\\s*:\\s*([0-9.]+)");
                Match md = Regex.Match(json, "\"date\"\\s*:\\s*\"([0-9\\-]+)\"");
                if (!mu.Success || !mg.Success) return;
                if (!decimal.TryParse(mu.Groups[1].Value, NumberStyles.Float, Inv, out usd) || usd <= 0) return;
                if (!decimal.TryParse(mg.Groups[1].Value, NumberStyles.Float, Inv, out gbp) || gbp <= 0) return;

                tasas["USD"] = usd; tasas["GBP"] = gbp;
                FechaTasas = md.Success ? md.Groups[1].Value : "";
                if (Application.Current != null && Codigo != "EUR") Application.Current.Dispatcher.Invoke(new Action(AppSettings.Aplicar));
            }
            catch { /* sin conexión: se siguen usando las tasas orientativas */ }
        }

        // ---------------------------------------------------------------- DatePicker

        /// <summary>Repinta el texto de las fechas de todos los DatePicker de un árbol (tras cambiar el formato o el idioma).</summary>
        public static void RefrescarDatePickers(DependencyObject raiz)
        {
            if (raiz == null) return;
            var dp = raiz as DatePicker;
            if (dp != null)
            {
                DatePickerFormat f = dp.SelectedDateFormat;
                dp.SelectedDateFormat = f == DatePickerFormat.Long ? DatePickerFormat.Short : DatePickerFormat.Long;
                dp.SelectedDateFormat = f;
            }
            int n = 0;
            try { n = (raiz is Visual || raiz is System.Windows.Media.Media3D.Visual3D) ? VisualTreeHelper.GetChildrenCount(raiz) : 0; }
            catch { n = 0; }
            for (int i = 0; i < n; i++) RefrescarDatePickers(VisualTreeHelper.GetChild(raiz, i));
        }

        /// <summary>Frase de ejemplo para la pestaña Preferencias: así se ve el resultado de los formatos elegidos.</summary>
        public static string Ejemplo()
        {
            DateTime ahora = EnZona(DateTime.Now);
            string txt = Fecha(ahora) + "  ·  " + Hora(ahora) + "  (" + OffsetTxt() + ")\n" + Dinero(100m);
            if (Codigo != "EUR")
                txt += "   ·   1 € = " + Tasa.ToString("0.0000", Nfi) + " " + Simbolo
                       + (string.IsNullOrEmpty(FechaTasas) ? "  (≈)" : "  (" + FechaTasas + ")");
            txt += "\n" + ASup(100m).ToString("0", Nfi) + " " + UnidadSup;
            return txt;
        }
    }

    /// <summary>Convierte «HH:mm» al formato de hora elegido (para los desplegables de hora).</summary>
    public sealed class HoraConv : IValueConverter
    {
        public static readonly HoraConv Instancia = new HoraConv();
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture) { return Fmt.Hora(value as string); }
        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) { throw new NotSupportedException(); }
    }
}
