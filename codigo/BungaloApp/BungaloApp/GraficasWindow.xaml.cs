using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace BungaloApp
{
    public partial class GraficasWindow : Window
    {
        // Datos de ejemplo generados a partir de la fecha (son siempre los mismos para el mismo día).
        // Sustituir por datos reales cuando haya histórico.
        private const int MaxDias = 14;
        private bool cargando;
        private string[] dias;
        private double[] entradas, libres, ocupacion, personal;
        private static readonly string[] coloresNormal = { "#1A73E8", "#E53935", "#43A047", "#FB8C00" };
        // Paleta Okabe-Ito: azul, naranja, celeste y púrpura se distinguen con cualquier tipo de daltonismo
        private static readonly string[] coloresDaltonico = { "#0072B2", "#E69F00", "#56B4E9", "#CC79A7" };
        private static string[] colores { get { return AppSettings.ModoDaltonico == "Desactivado" ? coloresNormal : coloresDaltonico; } }

        public GraficasWindow()
        {
            InitializeComponent();
            AppSettings.IdiomaChanged += ActualizarIdioma;
            Closed += (s, e) => AppSettings.IdiomaChanged -= ActualizarIdioma;
            dpDesde.DisplayDateEnd = DateTime.Today;
            dpHasta.DisplayDateEnd = DateTime.Today;
            cargando = true;
            dpHasta.SelectedDate = DateTime.Today;
            dpDesde.SelectedDate = DateTime.Today.AddDays(-2);
            cargando = false;
            CargarDatos();
            ActualizarIdioma(null, EventArgs.Empty);
            cmbMetrica.SelectedIndex = 0;
        }

        private void ActualizarIdioma(object sender, EventArgs e)
        {
            Title = Loc.T("chartTitle");
            int idx = cmbMetrica.SelectedIndex;
            cmbMetrica.ItemsSource = new[] { Loc.T("metricEntries"), Loc.T("metricFree"), Loc.T("metricOccupancy"), Loc.T("metricStaff") };
            cmbMetrica.SelectedIndex = idx;
            rbLineas.Content = Loc.T("chartLines");
            rbBarras.Content = Loc.T("chartBars");
            rbCirculo.Content = Loc.T("chartCircle");
            Loc.ApplyVisualTree(this);
            if (lienzo != null && cmbMetrica.SelectedIndex >= 0) Dibujar();
        }

        private void Cambio(object sender, RoutedEventArgs e)
        {
            if (lienzo == null || cmbMetrica.SelectedIndex < 0 || rbCirculo == null) return;
            Dibujar();
        }

        private static double Pseudo(DateTime d, int serie, int min, int max)
        {
            var r = new Random(d.Year * 10000 + d.Month * 100 + d.Day + serie * 7919);
            return r.Next(min, max + 1);
        }

        private void CargarDatos()
        {
            DateTime d = dpDesde.SelectedDate ?? DateTime.Today.AddDays(-2);
            DateTime h = dpHasta.SelectedDate ?? DateTime.Today;
            int n = Math.Max(1, (h - d).Days + 1);
            dias = new string[n];
            entradas = new double[n]; libres = new double[n]; ocupacion = new double[n]; personal = new double[n];
            for (int i = 0; i < n; i++)
            {
                DateTime f = d.AddDays(i);
                dias[i] = Fmt.DiaMes(f);
                entradas[i] = Pseudo(f, 1, 5, 15);
                libres[i] = Pseudo(f, 2, 15, 30);
                ocupacion[i] = Pseudo(f, 3, 70, 95);
                personal[i] = Pseudo(f, 4, 8, 12);
            }
        }

        private void CambioFechas(object sender, SelectionChangedEventArgs e)
        {
            if (cargando || dpDesde.SelectedDate == null || dpHasta.SelectedDate == null) return;
            DateTime d = dpDesde.SelectedDate.Value, h = dpHasta.SelectedDate.Value;
            string aviso = null;

            cargando = true;
            if (d > h)
            {
                // manda la fecha que acaba de tocar el usuario; la otra se ajusta
                if (sender == dpDesde) { h = d; dpHasta.SelectedDate = h; }
                else { d = h; dpDesde.SelectedDate = d; }
                aviso = "La fecha inicial no puede ser posterior a la final: se ha ajustado el otro extremo.";
            }
            if ((h - d).Days + 1 > MaxDias)
            {
                if (sender == dpDesde) { h = d.AddDays(MaxDias - 1); if (h > DateTime.Today) h = DateTime.Today; dpHasta.SelectedDate = h; }
                else { d = h.AddDays(-(MaxDias - 1)); dpDesde.SelectedDate = d; }
                aviso = "El periodo máximo es de " + MaxDias + " días: se ha ajustado el otro extremo.";
            }
            cargando = false;

            lblAviso.Text = aviso;
            lblAviso.Visibility = aviso == null ? Visibility.Collapsed : Visibility.Visible;

            CargarDatos();
            if (lienzo != null && cmbMetrica.SelectedIndex >= 0) Dibujar();
        }

        private double[] Serie()
        {
            switch (cmbMetrica.SelectedIndex)
            {
                case 1: return libres;
                case 2: return ocupacion;
                case 3: return personal;
                default: return entradas;
            }
        }

        private void Texto(string s, double x, double y, double size = 12, bool negrita = false)
        {
            var t = new TextBlock { Text = s, FontSize = size, Foreground = Brushes.Black };
            if (negrita) t.FontWeight = FontWeights.Bold;
            Canvas.SetLeft(t, x); Canvas.SetTop(t, y);
            lienzo.Children.Add(t);
        }

        private static Brush Color(int i)
        {
            return (Brush)new BrushConverter().ConvertFromString(colores[i % colores.Length]);
        }

        private void Dibujar()
        {
            lienzo.Children.Clear();
            double[] v = Serie();
            if (rbCirculo.IsChecked == true) DibujarCirculo(v);
            else DibujarEjes(v, rbBarras.IsChecked == true);
        }

        private void DibujarEjes(double[] v, bool barras)
        {
            double izq = 50, abajo = 300, arriba = 30, ancho = 620;
            double max = Math.Max(1, v.Max() * 1.2);

            for (int i = 0; i <= 4; i++)
            {
                double y = abajo - (abajo - arriba) * i / 4.0;
                lienzo.Children.Add(new Line { X1 = izq, X2 = izq + ancho, Y1 = y, Y2 = y, Stroke = Brushes.LightGray, StrokeThickness = 1 });
                Texto(Math.Round(max * i / 4.0).ToString(), 15, y - 8, 11);
            }
            lienzo.Children.Add(new Line { X1 = izq, X2 = izq, Y1 = arriba, Y2 = abajo, Stroke = Brushes.Black, StrokeThickness = 2 });
            lienzo.Children.Add(new Line { X1 = izq, X2 = izq + ancho, Y1 = abajo, Y2 = abajo, Stroke = Brushes.Black, StrokeThickness = 2 });

            double paso = ancho / v.Length;
            var linea = new Polyline { Stroke = Color(0), StrokeThickness = 3 };

            for (int i = 0; i < v.Length; i++)
            {
                double cx = izq + paso * (i + 0.5);
                double y = abajo - (abajo - arriba) * v[i] / max;
                Texto(dias[i], cx - 18, abajo + 6);
                Texto(v[i].ToString(), cx - 8, y - 20, 12, true);

                if (barras)
                {
                    var r = new Rectangle { ToolTip = dias[i] + ": " + v[i], Width = paso * 0.5, Height = abajo - y, Fill = Color(i), Stroke = Brushes.Black, StrokeThickness = 1 };
                    Canvas.SetLeft(r, cx - paso * 0.25); Canvas.SetTop(r, y);
                    lienzo.Children.Add(r);
                }
                else
                {
                    linea.Points.Add(new Point(cx, y));
                    var p = new Ellipse { ToolTip = dias[i] + ": " + v[i], Width = 10, Height = 10, Fill = Color(0), Stroke = Brushes.Black };
                    Canvas.SetLeft(p, cx - 5); Canvas.SetTop(p, y - 5);
                    lienzo.Children.Add(p);
                }
            }
            if (!barras) lienzo.Children.Insert(0, linea);
        }

        private void DibujarCirculo(double[] v)
        {
            double total = v.Sum();
            Point c = new Point(220, 170);
            double radio = 130, ang = -Math.PI / 2;
            double pasoLey = Math.Min(32, 300.0 / v.Length);
            double y0 = Math.Max(10, 170 - pasoLey * v.Length / 2);

            if (v.Length == 1)
            {
                var e1 = new Ellipse { Width = radio * 2, Height = radio * 2, Fill = Color(0), Stroke = Brushes.White, StrokeThickness = 2,
                                       ToolTip = dias[0] + ": " + v[0] + " (100%)" };
                Canvas.SetLeft(e1, c.X - radio); Canvas.SetTop(e1, c.Y - radio);
                lienzo.Children.Add(e1);
                Texto(dias[0] + ": " + v[0] + " (100%)", 456, y0, 13);
                return;
            }

            for (int i = 0; i < v.Length; i++)
            {
                double barrido = 2 * Math.PI * v[i] / total;
                Point ini = new Point(c.X + radio * Math.Cos(ang), c.Y + radio * Math.Sin(ang));
                Point fin = new Point(c.X + radio * Math.Cos(ang + barrido), c.Y + radio * Math.Sin(ang + barrido));

                var fig = new PathFigure { StartPoint = c, IsClosed = true };
                fig.Segments.Add(new LineSegment(ini, true));
                fig.Segments.Add(new ArcSegment(fin, new Size(radio, radio), 0, barrido > Math.PI, SweepDirection.Clockwise, true));
                var geo = new PathGeometry(); geo.Figures.Add(fig);
                lienzo.Children.Add(new Path { Data = geo, Fill = Color(i), Stroke = Brushes.White, StrokeThickness = 2,
                    ToolTip = dias[i] + ": " + v[i] + " (" + Math.Round(100 * v[i] / total) + "%)" });

                // Leyenda
                var cuadro = new Rectangle { Width = 16, Height = 16, Fill = Color(i), Stroke = Brushes.Black };
                Canvas.SetLeft(cuadro, 430); Canvas.SetTop(cuadro, y0 + i * pasoLey);
                lienzo.Children.Add(cuadro);
                Texto(dias[i] + ": " + v[i] + " (" + Math.Round(100 * v[i] / total) + "%)", 456, y0 - 1 + i * pasoLey, 13);

                ang += barrido;
            }
        }
    }
}
