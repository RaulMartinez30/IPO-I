using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;

namespace BungaloApp
{
    public static class Util
    {
        // ---------------------------------------------------------------- imágenes

        private static readonly Dictionary<string, BitmapImage> cache = new Dictionary<string, BitmapImage>();

        /// <summary>
        /// Carga una imagen incluida como recurso. Busca en las carpetas Images e Imagenes y prueba
        /// las extensiones .png/.jpg/.jpeg. Si no existe devuelve null (no rompe la app).
        /// </summary>
        public static BitmapImage Img(string nombre)
        {
            BitmapImage img;
            if (cache.TryGetValue(nombre, out img)) return img;
            img = null;
            string baseNombre = System.IO.Path.GetFileNameWithoutExtension(nombre);
            string[] nombres = { nombre, baseNombre + ".png", baseNombre + ".jpg", baseNombre + ".jpeg" };
            foreach (string carpeta in new[] { "Images", "Imagenes" })
            {
                foreach (string n in nombres)
                {
                    if (img != null) break;
                    try
                    {
                        var b = new BitmapImage();
                        b.BeginInit();
                        b.CacheOption = BitmapCacheOption.OnLoad;
                        b.UriSource = new Uri("pack://application:,,,/" + carpeta + "/" + n, UriKind.Absolute);
                        b.EndInit();
                        b.Freeze();
                        img = b;
                    }
                    catch { img = null; }
                }
            }
            cache[nombre] = img;
            return img;
        }

        /// <summary>Carga una imagen desde un archivo del disco (no bloquea el archivo). Null si falla.</summary>
        public static BitmapImage ImgArchivo(string ruta)
        {
            try
            {
                var b = new BitmapImage();
                b.BeginInit();
                b.CacheOption = BitmapCacheOption.OnLoad;
                b.UriSource = new Uri(ruta, UriKind.Absolute);
                b.EndInit();
                b.Freeze();
                return b;
            }
            catch { return null; }
        }

        public static BitmapImage ImagenPorTipo(string tipo)
        {
            if (tipo == "Parcela") return Img("parcela.jpg");
            if (tipo == "Cabaña") return Img("cabana.jpg") ?? Img("bungalow.jpg");
            return Img("bungalow.jpg");
        }

        /// <summary>Primera foto de la galería del alojamiento; si no tiene, la imagen genérica de su tipo.</summary>
        public static BitmapImage ImagenAlojamiento(Alojamiento a)
        {
            if (a == null) return null;
            if (a.Fotos != null && a.Fotos.Count > 0)
            {
                var f = ImgArchivo(a.Fotos[0]);
                if (f != null) return f;
            }
            return ImagenPorTipo(a.Tipo);
        }

        /// <summary>Muestra la imagen o, si no hay, el cuadro «Sin imagen».</summary>
        public static void PonerImagen(Image img, UIElement sinImagen, ImageSource src)
        {
            img.Source = src;
            sinImagen.Visibility = src == null ? Visibility.Visible : Visibility.Collapsed;
        }

        public static Brush Rec(string clave)
        {
            return (Brush)Application.Current.Resources[clave];
        }

        // ---------------------------------------------------------------- filtros de entrada

        public const string PatNombre = @"^[\p{L}' .\-]{0,60}$";
        public const string PatDecimal = @"^\d{0,6}([.,]\d{0,2})?$";

        public static string PatEntero(int maxDigitos) { return @"^\d{0," + maxDigitos + "}$"; }

        /// <summary>El usuario solo puede escribir (o pegar) texto que cumpla el patrón. Evita errores en origen.</summary>
        public static void Filtrar(TextBox tb, string patron)
        {
            var re = new Regex(patron);
            Func<string, bool> valido = t =>
            {
                string actual = tb.Text ?? "";
                int ini = Math.Min(tb.SelectionStart, actual.Length);
                int len = Math.Min(tb.SelectionLength, actual.Length - ini);
                return re.IsMatch(actual.Remove(ini, len).Insert(ini, t));
            };
            tb.PreviewTextInput += (s, e) => { if (!valido(e.Text)) e.Handled = true; };
            // la barra espaciadora no genera PreviewTextInput en el TextBox
            tb.PreviewKeyDown += (s, e) => { if (e.Key == Key.Space && !valido(" ")) e.Handled = true; };
            DataObject.AddPastingHandler(tb, (s, e) =>
            {
                string t = e.DataObject.GetData(DataFormats.UnicodeText) as string;
                if (t == null || !valido(t)) e.CancelCommand();
            });
        }

        /// <summary>Convierte «12,5», «12.5» o «12,5 €» a decimal sin depender de la cultura.</summary>
        public static bool TryDecimal(string txt, out decimal valor)
        {
            valor = 0;
            if (string.IsNullOrWhiteSpace(txt)) return false;
            txt = txt.Replace("€", "").Trim().Replace(',', '.');
            return decimal.TryParse(txt, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out valor) && valor >= 0;
        }

        // ---------------------------------------------------------------- errores bajo el campo

        public static void Fade(UIElement e, double desde, double hasta, int ms)
        {
            if (AppSettings.ReducirAnimaciones) { e.Opacity = hasta; return; }
            e.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(desde, hasta, TimeSpan.FromMilliseconds(ms)));
        }

        private static TextBlock EtiquetaError(Control campo)
        {
            var lbl = campo.Resources["errLbl"] as TextBlock;
            if (lbl != null) return lbl;

            // buscamos el StackPanel vertical que contiene al campo (o al grupo que lo contiene)
            FrameworkElement el = campo;
            StackPanel sp = null;
            while (el != null)
            {
                var padre = el.Parent as FrameworkElement;
                if (padre == null) break;
                var spp = padre as StackPanel;
                if (spp != null && spp.Orientation == Orientation.Vertical) { sp = spp; break; }
                el = padre;
            }
            if (sp == null) return null;

            lbl = new TextBlock
            {
                Foreground = new SolidColorBrush(Color.FromRgb(0xD3, 0x2F, 0x2F)),
                FontSize = 11,
                TextWrapping = TextWrapping.Wrap,
                MaxWidth = 300,
                HorizontalAlignment = HorizontalAlignment.Left,
                Margin = new Thickness(0, 2, 0, 0),
                Visibility = Visibility.Collapsed
            };
            sp.Children.Insert(sp.Children.IndexOf(el) + 1, lbl);
            campo.Resources["errLbl"] = lbl;
            return lbl;
        }

        /// <summary>Marca el campo en rojo y escribe el mensaje justo debajo (con un pequeño fundido). No bloquea la ventana.</summary>
        public static void MostrarError(Control campo, string mensaje, bool enfocar = true)
        {
            TextBlock lbl = EtiquetaError(campo);
            if (lbl == null) { Toast(campo, mensaje, true); return; }

            lbl.Text = mensaje;
            if (lbl.Visibility != Visibility.Visible)
            {
                lbl.Visibility = Visibility.Visible;
                Fade(lbl, 0, 1, 250);
            }

            Control pintar = Pintable(campo);
            if (campo.Resources["errPrev"] == null)
                campo.Resources["errPrev"] = pintar.ReadLocalValue(Control.BorderBrushProperty);
            pintar.BorderBrush = Brushes.Red;

            EnganchaQuitar(campo);
            if (enfocar)
            {
                pintar.Focus();
                campo.BringIntoView();
            }
        }

        // En el selector de hora el borde hay que marcarlo en el desplegable interior
        private static Control Pintable(Control campo)
        {
            var hp = campo as HoraPicker;
            return hp != null ? hp.ControlInterno : campo;
        }

        public static void QuitarError(Control campo)
        {
            var lbl = campo.Resources["errLbl"] as TextBlock;
            if (lbl != null) lbl.Visibility = Visibility.Collapsed;

            object prev = campo.Resources["errPrev"];
            if (prev != null)
            {
                Control pintar = Pintable(campo);
                if (prev == DependencyProperty.UnsetValue) pintar.ClearValue(Control.BorderBrushProperty);
                else pintar.SetValue(Control.BorderBrushProperty, prev);
                campo.Resources.Remove("errPrev");
            }
        }

        /// <summary>Quita todos los errores marcados dentro de un contenedor (p. ej. al limpiar el formulario).</summary>
        public static void LimpiarErrores(DependencyObject raiz)
        {
            var c = raiz as Control;
            if (c != null && c.Resources["errLbl"] != null) QuitarError(c);

            var hijos = new List<DependencyObject>();
            foreach (object h in LogicalTreeHelper.GetChildren(raiz))
            {
                var d = h as DependencyObject;
                if (d != null) hijos.Add(d);
            }
            foreach (DependencyObject d in hijos) LimpiarErrores(d);
        }

        // En cuanto el usuario corrige el campo, desaparece el error
        private static void EnganchaQuitar(Control campo)
        {
            if (campo.Resources["errHook"] != null) return;
            campo.Resources["errHook"] = true;

            var tb = campo as TextBox;
            if (tb != null) { tb.TextChanged += (s, e) => QuitarError(campo); return; }
            var cb = campo as ComboBox;
            if (cb != null) { cb.SelectionChanged += (s, e) => QuitarError(campo); return; }
            var dp = campo as DatePicker;
            if (dp != null) { dp.SelectedDateChanged += (s, e) => QuitarError(campo); return; }
            var hp = campo as HoraPicker;
            if (hp != null) { hp.ValorCambiado += (s, e) => QuitarError(campo); return; }
            var tg = campo as ToggleButton;
            if (tg != null)
            {
                tg.Checked += (s, e) => QuitarError(campo);
                tg.Unchecked += (s, e) => QuitarError(campo);
            }
        }

        // ---------------------------------------------------------------- banderas

        /// <summary>Bandera del idioma: España usa la imagen del proyecto; el Reino Unido se dibuja aquí.</summary>
        public static ImageSource Bandera(string idioma)
        {
            if (idioma == "ES") return Img("bandera_es.png") ?? Img("España_bandera-removebg-preview.png");
            return BanderaEN();
        }

        private static ImageSource BanderaEN()
        {
            var azul = new SolidColorBrush(Color.FromRgb(0x01, 0x21, 0x69));
            var rojo = new SolidColorBrush(Color.FromRgb(0xC8, 0x10, 0x2E));
            var g = new DrawingGroup();
            g.Children.Add(new GeometryDrawing(azul, null, new RectangleGeometry(new Rect(0, 0, 60, 30))));
            var diagonales = Geometry.Parse("M0,0 L60,30 M60,0 L0,30");
            g.Children.Add(new GeometryDrawing(null, new Pen(Brushes.White, 6), diagonales));
            g.Children.Add(new GeometryDrawing(null, new Pen(rojo, 2), diagonales));
            g.Children.Add(new GeometryDrawing(Brushes.White, null, new RectangleGeometry(new Rect(0, 10, 60, 10))));
            g.Children.Add(new GeometryDrawing(Brushes.White, null, new RectangleGeometry(new Rect(25, 0, 10, 30))));
            g.Children.Add(new GeometryDrawing(rojo, null, new RectangleGeometry(new Rect(0, 12, 60, 6))));
            g.Children.Add(new GeometryDrawing(rojo, null, new RectangleGeometry(new Rect(27, 0, 6, 30))));
            g.ClipGeometry = new RectangleGeometry(new Rect(0, 0, 60, 30));
            return new DrawingImage(g);
        }

        // ---------------------------------------------------------------- barra de título oscura

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int atributo, ref int valor, int tamano);

        /// <summary>Pone la barra de título de Windows en modo oscuro o claro (Windows 10 1809+ y Windows 11).</summary>
        public static void TituloOscuro(Window w, bool oscuro)
        {
            try
            {
                IntPtr h = new WindowInteropHelper(w).EnsureHandle();
                int v = oscuro ? 1 : 0;
                if (DwmSetWindowAttribute(h, 20, ref v, sizeof(int)) != 0)
                    DwmSetWindowAttribute(h, 19, ref v, sizeof(int));
            }
            catch { }
        }

        // ---------------------------------------------------------------- aviso flotante (no bloquea)

        public static void Toast(DependencyObject origen, string mensaje, bool error = false)
        {
            var w = Window.GetWindow(origen) as MainWindow;
            if (w != null) w.MostrarToast(mensaje, error);
        }
    }
}
