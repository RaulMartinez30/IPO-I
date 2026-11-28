using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace BungaloApp
{
    /// <summary>
    /// Permite encuadrar una foto antes de usarla: se arrastra para mover y se amplía con el deslizador o la rueda.
    /// Genera un PNG con la parte visible (proporción fija) y devuelve su ruta.
    /// </summary>
    public partial class RecortarFotoWindow : Window
    {
        private readonly double vw, vh;      // tamaño del marco
        private readonly double w, h;        // tamaño de la imagen (unidades independientes del dispositivo)
        private readonly double baseEscala;  // escala mínima: la imagen cubre todo el marco
        private double zoom = 1, tx, ty;
        private bool arrastrando, ajustandoSlider;
        private Point origen;
        private double tx0, ty0;

        public string RutaResultado { get; private set; }

        private RecortarFotoWindow(BitmapImage src, double aspecto)
        {
            InitializeComponent();

            double maxW = 480, maxH = 340;
            vh = Math.Min(maxH, maxW / aspecto);
            vw = vh * aspecto;
            lienzo.Width = vw;
            lienzo.Height = vh;

            w = src.Width;
            h = src.Height;
            img.Source = src;
            img.Width = w;
            img.Height = h;
            baseEscala = Math.Max(vw / w, vh / h);

            Centrar();
            Aplicar();
        }

        /// <summary>Abre el encuadre. Devuelve la ruta de la foto recortada o null si se cancela o no se puede abrir.</summary>
        public static string Recortar(Window owner, string ruta, double aspecto)
        {
            BitmapImage src = Util.ImgArchivo(ruta);
            if (src == null)
            {
                if (owner != null) { var mw = owner as MainWindow; if (mw != null) mw.MostrarToast(Loc.T("fotoNoCarga"), true); }
                return null;
            }
            var ventana = new RecortarFotoWindow(src, aspecto);
            if (owner != null) ventana.Owner = owner;
            ventana.ShowDialog();
            return ventana.RutaResultado;
        }

        private double Escala { get { return baseEscala * zoom; } }

        private void Limitar()
        {
            double s = Escala;
            tx = Math.Min(0, Math.Max(vw - w * s, tx));
            ty = Math.Min(0, Math.Max(vh - h * s, ty));
        }

        private void Centrar()
        {
            double s = Escala;
            tx = (vw - w * s) / 2;
            ty = (vh - h * s) / 2;
            Limitar();
        }

        private void Aplicar()
        {
            double s = Escala;
            img.RenderTransform = new MatrixTransform(s, 0, 0, s, tx, ty);
        }

        private void CambiarZoom(double nuevo)
        {
            nuevo = Math.Max(1, Math.Min(4, nuevo));
            double s0 = Escala;
            double cx = (vw / 2 - tx) / s0, cy = (vh / 2 - ty) / s0;   // punto de la imagen que está en el centro
            zoom = nuevo;
            double s1 = Escala;
            tx = vw / 2 - cx * s1;
            ty = vh / 2 - cy * s1;
            Limitar();
            Aplicar();
            if (Math.Abs(sldZoom.Value - zoom) > 0.0001)
            {
                ajustandoSlider = true;
                sldZoom.Value = zoom;
                ajustandoSlider = false;
            }
        }

        private void Zoom_Changed(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (ajustandoSlider || vw == 0) return;
            CambiarZoom(e.NewValue);
        }

        private void Lienzo_Wheel(object sender, MouseWheelEventArgs e)
        {
            CambiarZoom(zoom + e.Delta / 1200.0);
            e.Handled = true;
        }

        private void Lienzo_Down(object sender, MouseButtonEventArgs e)
        {
            arrastrando = true;
            origen = e.GetPosition(lienzo);
            tx0 = tx; ty0 = ty;
            lienzo.CaptureMouse();
        }

        private void Lienzo_Move(object sender, MouseEventArgs e)
        {
            if (!arrastrando) return;
            Point p = e.GetPosition(lienzo);
            tx = tx0 + (p.X - origen.X);
            ty = ty0 + (p.Y - origen.Y);
            Limitar();
            Aplicar();
        }

        private void Lienzo_Up(object sender, MouseButtonEventArgs e)
        {
            arrastrando = false;
            lienzo.ReleaseMouseCapture();
        }

        private void Aceptar_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                // se renderiza al doble de resolución para que la foto no pierda calidad
                var rtb = new RenderTargetBitmap((int)Math.Round(vw * 2), (int)Math.Round(vh * 2), 192, 192, PixelFormats.Pbgra32);
                rtb.Render(lienzo);
                var enc = new PngBitmapEncoder();
                enc.Frames.Add(BitmapFrame.Create(rtb));
                string ruta = Path.Combine(Path.GetTempPath(), "BungaloApp_" + Guid.NewGuid().ToString("N") + ".png");
                using (var fs = new FileStream(ruta, FileMode.Create)) enc.Save(fs);
                RutaResultado = ruta;
            }
            catch
            {
                RutaResultado = null;
            }
            Close();
        }

        private void Cancelar_Click(object sender, RoutedEventArgs e)
        {
            RutaResultado = null;
            Close();
        }
    }
}
