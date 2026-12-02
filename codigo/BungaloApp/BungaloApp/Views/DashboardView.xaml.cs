using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;

namespace BungaloApp
{
    public partial class DashboardView : UserControl
    {
        private readonly MapaControl mapa = new MapaControl();

        public DashboardView()
        {
            InitializeComponent();
            mapa.Abrir += AbrirAlojamiento;
            hostMapa.Child = mapa;
            Cargar();

            // Suscribirse al evento de cambio de idioma
            Loaded += (s, e) => { AppSettings.IdiomaChanged -= OnIdioma; AppSettings.IdiomaChanged += OnIdioma; };
            Unloaded += (s, e) => AppSettings.IdiomaChanged -= OnIdioma;
            Loc.ApplyVisualTree(this);
        }

        private void OnIdioma(object sender, EventArgs e)
        {
            Cargar();
            mapa.Actualizar();
            Loc.ApplyVisualTree(this);
        }

        private void AbrirAlojamiento(string nombre)
        {
            var w = Window.GetWindow(this) as MainWindow;
            if (w != null) w.Navegar("alojamientos", nombre);
        }

        private void Cargar()
        {
            lblResumen.Text = Loc.T("resumen");
            lblMapa.Text = Loc.T("mapa");
            lblMapaTitulo.Text = Loc.T("mapaTitulo");
            // En modo daltónico / alto contraste cada estado lleva además un símbolo, para no depender solo del color
            lblLibre.Text = Sim("free") + Loc.T("libre");
            lblOcupado.Text = Sim("occupied") + Loc.T("ocupado");
            lblReservado.Text = Sim("reserved") + Loc.T("reservado");
            lblPistaMapa.Text = Loc.T("mapaPista");
            lblProxAct.Text = Loc.T("proxAct");
            btnGraficas.Content = Loc.T("graficas");
            lblNoDisp.Text = Sim("unavailable") + Loc.T("mapNoDisp");

            // Actualizar headers de DataGrid de forma segura
            if (dgReservas.Columns.Count >= 4)
            {
                dgReservas.Columns[0].Header = Loc.T("hdFechaEntrada");
                dgReservas.Columns[1].Header = Loc.T("hdIdCliente");
                dgReservas.Columns[2].Header = Loc.T("hdAlojamiento");
                dgReservas.Columns[3].Header = Loc.T("hdEstado");
            }

            if (dgActividades.Columns.Count >= 4)
            {
                dgActividades.Columns[0].Header = Loc.T("hdDia");
                dgActividades.Columns[1].Header = Loc.T("hdHora");
                dgActividades.Columns[2].Header = Loc.T("hdActividad");
                dgActividades.Columns[3].Header = Loc.T("hdMonitor");
            }

            int total = DataStore.Alojamientos.Count;
            int libres = DataStore.Alojamientos.Count(a => a.Estado == "Disponible");
            int ocupados = DataStore.Alojamientos.Count(a => a.Estado == "Ocupado");
            int ocup = total == 0 ? 0 : (int)Math.Round(100.0 * ocupados / total);

            SetKpi(kpiEntradas, Loc.T("entradas"), DataStore.Reservas.Count(r => r.FechaEntrada.Date == DateTime.Today && r.Estado != "Eliminada" && r.Estado != "Cancelada").ToString());
            SetKpi(kpiLibres, Loc.T("parcelas"), libres.ToString());
            SetKpi(kpiOcupacion, Loc.T("ocupacion"), ocup + "%");
            SetKpi(kpiPersonal, Loc.T("activo"), DataStore.Empleados.Count(x => x.Estado == "Activo").ToString());

            dgReservas.ItemsSource = DataStore.Reservas.OrderByDescending(r => r.FechaEntrada).Take(6).ToList();
            dgActividades.ItemsSource = DataStore.Actividades
                .Where(a => a.Fecha >= DateTime.Today).OrderBy(a => a.Fecha).ThenBy(a => a.Hora).Take(6).ToList();
        }

        private static string Sim(string estado)
        {
            return Paleta.Simbolos ? Paleta.Simbolo(estado) + " " : "";
        }

        // Etiqueta arriba y cifra grande debajo: nunca se corta, aunque el texto sea largo
        private static void SetKpi(TextBlock tb, string etiqueta, string valor)
        {
            tb.Inlines.Clear();
            tb.Inlines.Add(new Run(etiqueta) { FontSize = 17, FontWeight = FontWeights.SemiBold });
            tb.Inlines.Add(new LineBreak());
            tb.Inlines.Add(new Run(valor) { FontSize = 28, FontWeight = FontWeights.ExtraBold });
        }

        private void btnGraficas_Click(object sender, RoutedEventArgs e)
        {
            new GraficasWindow { Owner = Window.GetWindow(this) }.ShowDialog();
        }

        private void imgMapa_Click(object sender, MouseButtonEventArgs e)
        {
            var w = Window.GetWindow(this) as MainWindow;
            if (w != null) w.Navegar("alojamientos");
        }

        private void dgReservas_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            var w = Window.GetWindow(this) as MainWindow;
            var r = dgReservas.SelectedItem as Reserva;
            if (w != null) w.Navegar("reservas", r != null ? "id:" + r.Id : null);
        }

        private void dgActividades_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            var w = Window.GetWindow(this) as MainWindow;
            var a = dgActividades.SelectedItem as Actividad;
            if (w != null) w.Navegar("actividades", a != null ? "act:" + Actividad.Clave(a) : null);
        }
    }
}
