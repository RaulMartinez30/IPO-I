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

        /// <summary>Foto propia del alojamiento (la primera de su lista). Null si no tiene: se mostrará «Sin imagen».</summary>
        public static BitmapImage ImagenAlojamiento(Alojamiento a)
        {
            if (a == null || a.Fotos == null || a.Fotos.Count == 0) return null;
            return ImgArchivo(a.Fotos[0]);
        }

        /// <summary>Muestra la imagen o, si no hay, el cuadro «Sin imagen».</summary>
        /// <summary>Pone la foto. Si no hay foto, el cuadro de la imagen simplemente NO aparece (no se muestra ningún texto).</summary>
        public static void PonerImagen(Image img, UIElement marco, ImageSource src)
        {
            img.Source = src;
            marco.Visibility = src == null ? Visibility.Collapsed : Visibility.Visible;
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
            pintar.BorderBrush = (Brush)Application.Current.Resources["ErrBrush"];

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
            if (hp != null) return hp.ControlInterno;
            var nb = campo as NumeroBox;
            if (nb != null) return nb.ControlInterno;
            return campo;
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
            var nb = campo as NumeroBox;
            if (nb != null) { nb.ValorCambiado += (s, e) => QuitarError(campo); return; }
            var tg = campo as ToggleButton;
            if (tg != null)
            {
                tg.Checked += (s, e) => QuitarError(campo);
                tg.Unchecked += (s, e) => QuitarError(campo);
            }
        }

        // ---------------------------------------------------------------- banderas

        /// <summary>
        /// Bandera circular del idioma. España usa la imagen del proyecto si está incluida; si no, se dibuja.
        /// El Reino Unido se dibuja siempre (no hay imagen).
        /// </summary>
        public static ImageSource Bandera(string idioma)
        {
            if (idioma == "ES")
            {
                var img = Img("bandera_es.png") ?? Img("España_bandera-removebg-preview.png");
                if (img != null) return img;
                return Circular(g =>
                {
                    var rojo = new SolidColorBrush(Color.FromRgb(0xC6, 0x0B, 0x1E));
                    var amarillo = new SolidColorBrush(Color.FromRgb(0xFF, 0xC4, 0x00));
                    g.Children.Add(new GeometryDrawing(rojo, null, new RectangleGeometry(new Rect(0, 0, 30, 30))));
                    g.Children.Add(new GeometryDrawing(amarillo, null, new RectangleGeometry(new Rect(0, 7.5, 30, 15))));
                });
            }
            return Circular(g =>
            {
                var azul = new SolidColorBrush(Color.FromRgb(0x01, 0x21, 0x69));
                var rojo = new SolidColorBrush(Color.FromRgb(0xC8, 0x10, 0x2E));
                var flag = new DrawingGroup();
                flag.Transform = new TranslateTransform(-15, 0);       // recorte central de la bandera 2:1
                flag.Children.Add(new GeometryDrawing(azul, null, new RectangleGeometry(new Rect(0, 0, 60, 30))));
                var diagonales = Geometry.Parse("M0,0 L60,30 M60,0 L0,30");
                flag.Children.Add(new GeometryDrawing(null, new Pen(Brushes.White, 6), diagonales));
                flag.Children.Add(new GeometryDrawing(null, new Pen(rojo, 2), diagonales));
                flag.Children.Add(new GeometryDrawing(Brushes.White, null, new RectangleGeometry(new Rect(0, 10, 60, 10))));
                flag.Children.Add(new GeometryDrawing(Brushes.White, null, new RectangleGeometry(new Rect(25, 0, 10, 30))));
                flag.Children.Add(new GeometryDrawing(rojo, null, new RectangleGeometry(new Rect(0, 12, 60, 6))));
                flag.Children.Add(new GeometryDrawing(rojo, null, new RectangleGeometry(new Rect(27, 0, 6, 30))));
                g.Children.Add(flag);
            });
        }

        // Dibuja algo dentro de un círculo de 30x30 con un fino borde
        private static ImageSource Circular(Action<DrawingGroup> pintar)
        {
            var interior = new DrawingGroup();
            pintar(interior);
            interior.ClipGeometry = new EllipseGeometry(new Rect(0, 0, 30, 30));
            var g = new DrawingGroup();
            g.Children.Add(interior);
            g.Children.Add(new GeometryDrawing(null, new Pen(new SolidColorBrush(Color.FromArgb(130, 0, 0, 0)), 0.8),
                                               new EllipseGeometry(new Rect(0.4, 0.4, 29.2, 29.2))));
            return new DrawingImage(g);
        }

        // ---------------------------------------------------------------- icono de la aplicación

        private static ImageSource iconoCache;

        /// <summary>
        /// Icono de la aplicación: mono_idle.png recortado a su contenido y centrado en un cuadrado de 256 px,
        /// para que ocupe todo el icono y no se vea pequeño en la barra de tareas.
        /// </summary>
        public static ImageSource IconoApp()
        {
            if (iconoCache != null) return iconoCache;
            var src = Img("mono_idle.png");
            if (src == null) return null;
            try
            {
                var fmt = new FormatConvertedBitmap(src, PixelFormats.Bgra32, null, 0);
                int w = fmt.PixelWidth, h = fmt.PixelHeight, stride = w * 4;
                var px = new byte[stride * h];
                fmt.CopyPixels(px, stride, 0);

                int minX = w, minY = h, maxX = -1, maxY = -1;
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                        if (px[y * stride + x * 4 + 3] > 16)
                        {
                            if (x < minX) minX = x;
                            if (x > maxX) maxX = x;
                            if (y < minY) minY = y;
                            if (y > maxY) maxY = y;
                        }
                if (maxX < 0) { iconoCache = src; return iconoCache; }

                int bw = maxX - minX + 1, bh = maxY - minY + 1;
                var recorte = new CroppedBitmap(fmt, new Int32Rect(minX, minY, bw, bh));
                var dv = new DrawingVisual();
                using (DrawingContext dc = dv.RenderOpen())
                {
                    double lado = 256, area = lado * 0.94;
                    double esc = Math.Min(area / bw, area / bh);
                    double dw = bw * esc, dh = bh * esc;
                    dc.DrawImage(recorte, new Rect((lado - dw) / 2, (lado - dh) / 2, dw, dh));
                }
                var rtb = new RenderTargetBitmap(256, 256, 96, 96, PixelFormats.Pbgra32);
                rtb.Render(dv);
                rtb.Freeze();
                iconoCache = rtb;
            }
            catch { iconoCache = src; }
            return iconoCache;
        }

        // ---------------------------------------------------------------- estado del formulario (cambios sin guardar)

        /// <summary>Avisa cada vez que el usuario cambia algún control de un formulario.</summary>
        public static void VigilarCambios(DependencyObject raiz, Action alCambiar)
        {
            var tb = raiz as TextBox;
            if (tb != null) tb.TextChanged += (s, e) => alCambiar();
            var cb = raiz as ComboBox;
            if (cb != null) cb.SelectionChanged += (s, e) => alCambiar();
            var dp = raiz as DatePicker;
            if (dp != null) dp.SelectedDateChanged += (s, e) => alCambiar();
            var tg = raiz as ToggleButton;
            if (tg != null) { tg.Checked += (s, e) => alCambiar(); tg.Unchecked += (s, e) => alCambiar(); }
            var hp = raiz as HoraPicker;
            if (hp != null) hp.ValorCambiado += (s, e) => alCambiar();
            var nb = raiz as NumeroBox;
            if (nb != null) nb.ValorCambiado += (s, e) => alCambiar();

            var hijos = new List<DependencyObject>();
            foreach (object h in LogicalTreeHelper.GetChildren(raiz))
            {
                var d = h as DependencyObject;
                if (d != null) hijos.Add(d);
            }
            foreach (DependencyObject d in hijos) VigilarCambios(d, alCambiar);
        }

        // ---------------------------------------------------------------- precios por temporada

        /// <summary>Temporada de una fecha: alta (jul-ago), media (abr-jun y sep-oct) y baja (nov-mar).</summary>
        public static string TemporadaDe(DateTime d)
        {
            int m = d.Month;
            if (m == 7 || m == 8) return "Alta";
            if ((m >= 4 && m <= 6) || m == 9 || m == 10) return "Media";
            return "Baja";
        }

        /// <summary>Suma el precio de cada noche según la temporada en la que cae. Devuelve las temporadas implicadas («Alta/Media»).</summary>
        public static decimal PrecioEstancia(Alojamiento a, DateTime entrada, DateTime salida, out int noches, out string temporadas)
        {
            decimal total = 0;
            noches = 0;
            var vistas = new List<string>();
            for (DateTime d = entrada.Date; d < salida.Date; d = d.AddDays(1))
            {
                string t = TemporadaDe(d);
                total += a.PrecioPara(t);
                noches++;
                if (!vistas.Contains(t)) vistas.Add(t);
            }
            temporadas = string.Join("/", vistas);
            return total;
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
