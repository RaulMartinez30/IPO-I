using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;

namespace BungaloApp
{
    public partial class ActividadesView : UserControl
    {
        private ICollectionView vista;
        private Actividad actual;
        private bool nuevo;
        private bool cargando;
        private bool sucio;
        private int ia, inn, ib;      // inscritos en edición: adultos, niños y bebés

        public ActividadesView(string seleccion = null)
        {
            InitializeComponent();
            Loc.Combo(cmbFiltroTipo);
            Loc.Combo(cmbMonitor);
            Loc.Combo(cmbFiltroMonitor);
            Loaded += (s, e) => { AppSettings.IdiomaChanged -= OnIdioma; AppSettings.IdiomaChanged += OnIdioma; };
            Unloaded += (s, e) => AppSettings.IdiomaChanged -= OnIdioma;

            CargarUbicaciones();
            CargarCupos();
            RecargarMonitores();
            RecargarTipos();

            // Solo se puede escribir lo que tiene sentido en cada campo
            Util.Filtrar(txtNombre, @"^[\p{L}\d ·\-]{0,40}$");
            hpInicio.ValorCambiado += HpInicio_Changed;

            vista = CollectionViewSource.GetDefaultView(DataStore.Actividades);
            vista.SortDescriptions.Clear();
            vista.SortDescriptions.Add(new SortDescription("Fecha", ListSortDirection.Ascending));
            vista.SortDescriptions.Add(new SortDescription("Hora", ListSortDirection.Ascending));
            vista.Filter = Filtrar;
            dgAct.ItemsSource = vista;
            ActualizarTotal();

            // Llegada desde un aviso: se filtran las actividades sin monitor
            Actividad primera;
            if (seleccion == "sinmonitor")
            {
                cmbFiltroMonitor.SelectedItem = "Sin asignar";
                primera = DataStore.Actividades.Where(a => a.SinMonitor && a.Fecha >= DateTime.Today)
                    .OrderBy(a => a.Fecha).ThenBy(a => a.Hora).FirstOrDefault();
            }
            else
            {
                primera = DataStore.Actividades.OrderBy(a => a.Fecha).ThenBy(a => a.Hora).FirstOrDefault();
                // Llegada desde el panel de control: se selecciona la actividad que se ha pulsado
                if (seleccion != null && seleccion.StartsWith("act:"))
                {
                    string clave = seleccion.Substring(4);
                    Actividad pulsada = DataStore.Actividades.FirstOrDefault(a => Actividad.Clave(a) == clave);
                    if (pulsada != null) primera = pulsada;
                }
            }
            if (primera != null) { dgAct.SelectedItem = primera; dgAct.ScrollIntoView(primera); }
            else NuevoFormulario();

            PonerFantasmas();
            Util.VigilarCambios(pnlForm, Sucio);      // marca el formulario como «modificado» cuando el usuario toca algo
            Loc.ApplyVisualTree(this);
        }

        private static readonly string[] ubicaciones = { "Zona Norte - Lago", "Zona Sur", "Piscina", "Pistas deportivas", "Sala Multiusos", "Recepción" };

        private void OnIdioma(object sender, EventArgs e)
        {
            bool previo = cargando;
            cargando = true;        // los cambios de idioma no cuentan como cambios del usuario
            dgAct.Items.Refresh();
            ActualizarHeaders();
            ActualizarTotal();
            MostrarInscritos();
            CargarUbicaciones();
            PonerFantasmas();
            ActualizarEstadoForm();
            Loc.ApplyVisualTree(this);
            cargando = previo;
        }

        // Texto «fantasma» en los campos opcionales (en lugar de un «N/A» escrito)
        private void PonerFantasmas()
        {
            Fantasma.SetTexto(txtConsideraciones, Loc.T("phConsid"));
            Fantasma.SetTexto(txtMaterial, Loc.T("phMaterial"));
            Fantasma.SetTexto(txtDescripcion, Loc.T("phDescr"));
        }

        // ---------- Estado del formulario: nueva / modificando / guardada ----------

        private void Sucio()
        {
            if (cargando || sucio) return;
            sucio = true;
            ActualizarEstadoForm();
        }

        private void ActualizarEstadoForm()
        {
            if (nuevo) estadoForm.Poner(Loc.T("frmNuevaAct"), Paleta.Primario);
            else if (sucio) estadoForm.Poner(Loc.T("frmModificando"), Paleta.Aviso);
            else estadoForm.Poner(Loc.T("frmGuardado"), Paleta.Ok);
        }

        // Lista cerrada (no se puede escribir texto libre): se muestran traducidos y se guarda el valor en español
        private void CargarUbicaciones()
        {
            int idx = cmbUbicacion.SelectedIndex;
            cmbUbicacion.ItemsSource = ubicaciones.Select(u => Loc.Translate(u)).ToList();
            cmbUbicacion.SelectedIndex = idx;
        }

        public void ActualizarHeaders()
        {
            if (dgAct.Columns.Count >= 5)
            {
                dgAct.Columns[0].Header = Loc.T("hdDia") + " / " + Loc.T("hdHora");
                dgAct.Columns[1].Header = Loc.T("hdActividad");
                dgAct.Columns[2].Header = Loc.T("hdMonitor");
                dgAct.Columns[3].Header = Loc.T("hdPlazas");
                dgAct.Columns[4].Header = Loc.T("hdEstado");
            }
        }

        private void RecargarMonitores()
        {
            var l = DataStore.Empleados.Where(x => x.Estado == "Activo").Select(x => x.Nombre).ToList();
            var filtro = new List<string>(l);
            l.Insert(0, "Sin asignar");
            cmbMonitor.ItemsSource = l;

            // filtro por monitor: lista cerrada (Todos, Sin asignar y cada monitor)
            filtro.Insert(0, "Sin asignar");
            filtro.Insert(0, "Todos");
            string sel = cmbFiltroMonitor.SelectedItem as string;
            cmbFiltroMonitor.ItemsSource = filtro;
            cmbFiltroMonitor.SelectedItem = (sel != null && filtro.Contains(sel)) ? sel : "Todos";
        }

        // ---------- Cupos: desplegables, así no se puede escribir un valor inválido ----------

        private void CargarCupos()
        {
            cmbMin.ItemsSource = Enumerable.Range(0, 61).ToList();
            cmbMax.ItemsSource = Enumerable.Range(1, 60).ToList();
        }

        private static void SeleccionarCupo(ComboBox c, int v)
        {
            var l = (List<int>)c.ItemsSource;
            if (!l.Contains(v))
            {
                l.Add(v);
                l.Sort();
                c.ItemsSource = null;
                c.ItemsSource = l;
            }
            c.SelectedItem = v;
        }

        // El mínimo nunca puede superar al máximo: si ocurre, el otro valor se ajusta solo
        private void CupoMin_Changed(object sender, SelectionChangedEventArgs e)
        {
            if (cargando || cmbMin.SelectedItem == null || cmbMax.SelectedItem == null) return;
            int mi = (int)cmbMin.SelectedItem, ma = (int)cmbMax.SelectedItem;
            if (mi > ma) { cargando = true; SeleccionarCupo(cmbMax, mi); cargando = false; }
        }

        private void CupoMax_Changed(object sender, SelectionChangedEventArgs e)
        {
            if (cargando || cmbMin.SelectedItem == null || cmbMax.SelectedItem == null) return;
            int mi = (int)cmbMin.SelectedItem, ma = (int)cmbMax.SelectedItem;
            if (ma < mi) { cargando = true; SeleccionarCupo(cmbMin, ma); cargando = false; }
            MostrarInscritos();
        }

        private void RecargarTipos()
        {
            var l = DataStore.Actividades.Select(a => a.Nombre).Distinct().OrderBy(s => s).ToList();
            l.Insert(0, "Todos");
            string sel = cmbFiltroTipo.SelectedItem as string;
            cmbFiltroTipo.ItemsSource = l;
            cmbFiltroTipo.SelectedItem = (sel != null && l.Contains(sel)) ? sel : "Todos";
        }

        private bool Filtrar(object o)
        {
            var a = o as Actividad;
            if (a == null) return false;
            DateTime? dia = dpFiltroDia.SelectedDate;
            string tipo = cmbFiltroTipo.SelectedItem as string ?? "Todos";
            string mon = cmbFiltroMonitor.SelectedItem as string ?? "Todos";
            return (dia == null || a.Fecha.Date == dia.Value.Date)
                && (tipo == "Todos" || a.Nombre == tipo)
                && (mon == "Todos" || (mon == "Sin asignar" ? a.SinMonitor : a.Monitor == mon));
        }

        private void Filtro_Changed(object sender, EventArgs e)
        {
            if (vista != null) vista.Refresh();
        }

        private void LimpiarFiltros_Click(object sender, RoutedEventArgs e)
        {
            dpFiltroDia.SelectedDate = null;
            cmbFiltroTipo.SelectedItem = "Todos";
            cmbFiltroMonitor.SelectedItem = "Todos";
        }

        private void ActualizarTotal() { lblTotal.Text = Loc.F("totActividades", DataStore.Actividades.Count); }

        private void MostrarInscritos()
        {
            int total = ia + inn + ib;
            lblInscritos.Text = Loc.F("inscritos", total, ia, inn, ib);
            lblIA.Text = ia.ToString(); lblIN.Text = inn.ToString(); lblIB.Text = ib.ToString();
            int cupo = cmbMax.SelectedItem != null ? (int)cmbMax.SelectedItem : 0;
            lblPlazasLibres.Text = Loc.F("plazasLibres", Math.Max(0, cupo - total));
        }

        // ---------- Inscritos: añadir y quitar asistentes ----------

        private void btnInscritos_Click(object sender, RoutedEventArgs e) { popInsc.IsOpen = true; }

        private void Insc_Click(object sender, RoutedEventArgs e)
        {
            string tag = (string)((Button)sender).Tag;       // IA/IN/IB = adultos/niños/bebés, + o -
            int d = tag.EndsWith("+") ? 1 : -1;
            int nia = ia, nin = inn, nib = ib;
            if (tag.StartsWith("IA")) nia = Math.Max(0, ia + d);
            else if (tag.StartsWith("IN")) nin = Math.Max(0, inn + d);
            else nib = Math.Max(0, ib + d);

            if (d > 0)
            {
                bool permitido = (tag.StartsWith("IA") && chkAdultos.IsChecked == true)
                              || (tag.StartsWith("IN") && chkNinos.IsChecked == true)
                              || (tag.StartsWith("IB") && chkBebes.IsChecked == true);
                if (!permitido) { Util.Toast(this, Loc.T("inscDest"), true); return; }

                int cupo = cmbMax.SelectedItem != null ? (int)cmbMax.SelectedItem : 0;
                if (nia + nin + nib > cupo) { Util.Toast(this, Loc.F("inscMax", cupo), true); return; }
            }
            ia = nia; inn = nin; ib = nib;
            MostrarInscritos();
            Sucio();
        }

        private void dgAct_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (cargando) return;
            var a = dgAct.SelectedItem as Actividad;
            if (a != null) Mostrar(a);
        }

        private void Nueva_Click(object sender, RoutedEventArgs e)
        {
            dgAct.SelectedItem = null;
            NuevoFormulario();
        }

        private void NuevoFormulario()
        {
            Mostrar(new Actividad
            {
                Fecha = DateTime.Today, Hora = "10:00", HoraFin = "11:00", Nombre = "", Monitor = "Sin asignar",
                CupoMin = 1, CupoMax = 10, Ubicacion = "", DestAdultos = true, DestNinos = true, DestBebes = false,
                PrecioHora = 0, PrecioMes = 0, Consideraciones = "", Material = "", Descripcion = ""
            });
        }

        private void Mostrar(Actividad a)
        {
            Util.LimpiarErrores(this);
            cargando = true;
            actual = a;
            nuevo = !DataStore.Actividades.Contains(a);

            txtNombre.Text = a.Nombre;
            cmbMonitor.SelectedItem = a.SinMonitor ? "Sin asignar" : a.Monitor;
            dpDia.SelectedDate = a.Fecha;
            hpInicio.Valor = a.Hora;
            hpFin.Valor = a.HoraFin;
            chkAdultos.IsChecked = a.DestAdultos; chkNinos.IsChecked = a.DestNinos; chkBebes.IsChecked = a.DestBebes;
            SeleccionarCupo(cmbMin, a.CupoMin); SeleccionarCupo(cmbMax, a.CupoMax);
            cmbUbicacion.SelectedIndex = Array.IndexOf(ubicaciones, Loc.ToEs(a.Ubicacion ?? ""));
            ia = a.InscAdultos; inn = a.InscNinos; ib = a.InscBebes;
            MostrarInscritos();
            nbPrecioHora.Valor = a.PrecioHora;
            nbPrecioMes.Valor = a.PrecioMes;
            txtConsideraciones.Text = a.Consideraciones;
            txtMaterial.Text = a.Material;
            txtDescripcion.Text = a.Descripcion;
            cargando = false;

            sucio = false;
            ActualizarEstadoForm();
        }

        // Al elegir la hora de inicio, la de fin se ajusta sola (1 h después) si quedaría antes o igual
        private void HpInicio_Changed(object sender, EventArgs e)
        {
            if (cargando) return;
            TimeSpan ini, fin;
            if (hpInicio.Valor == null || !TimeSpan.TryParse(hpInicio.Valor, out ini)) return;
            if (hpFin.Valor == null || !TimeSpan.TryParse(hpFin.Valor, out fin) || fin <= ini)
            {
                TimeSpan nuevoFin = ini + TimeSpan.FromHours(1);
                if (nuevoFin.TotalHours >= 24) nuevoFin = new TimeSpan(23, 55, 0);
                hpFin.Valor = nuevoFin.ToString(@"hh\:mm");
            }
        }

        private bool Validar(out int min, out int max, out decimal ph, out decimal pm)
        {
            bool ok = true, primero = true;
            Action<Control, string> err = (c, m) => { Util.MostrarError(c, m, primero); primero = false; ok = false; };
            Util.LimpiarErrores(this);

            if (txtNombre.Text.Trim() == "") err(txtNombre, Loc.T("vActNombre"));
            if (dpDia.SelectedDate == null) err(dpDia, Loc.T("vActDia"));

            TimeSpan ini = TimeSpan.Zero, fin = TimeSpan.Zero;
            bool iniOk = hpInicio.Valor != null && TimeSpan.TryParse(hpInicio.Valor, out ini);
            bool finOk = hpFin.Valor != null && TimeSpan.TryParse(hpFin.Valor, out fin);
            if (!iniOk) err(hpInicio, Loc.T("vHoraElegir"));
            if (!finOk) err(hpFin, Loc.T("vHoraElegir"));
            else if (iniOk && fin <= ini) err(hpFin, Loc.T("vActFin"));

            if (chkAdultos.IsChecked != true && chkNinos.IsChecked != true && chkBebes.IsChecked != true) err(chkAdultos, Loc.T("vActDest"));

            bool minOk = cmbMin.SelectedItem != null;
            bool maxOk = cmbMax.SelectedItem != null;
            min = minOk ? (int)cmbMin.SelectedItem : 0;
            max = maxOk ? (int)cmbMax.SelectedItem : 0;
            if (!minOk) err(cmbMin, Loc.T("vActCupo"));
            if (!maxOk) err(cmbMax, Loc.T("vActCupo"));
            else if (minOk && min > max) err(cmbMax, Loc.T("vActCupo"));
            if (maxOk && ia + inn + ib > max) err(cmbMax, Loc.F("vInscCupo", ia + inn + ib));

            ph = nbPrecioHora.Valor;
            pm = nbPrecioMes.Valor;
            if (cmbUbicacion.SelectedIndex < 0) err(cmbUbicacion, Loc.T("vActUbi"));

            if (!ok) Util.Toast(this, Loc.T("revisaCampos"), true);
            return ok;
        }

        private void Guardar_Click(object sender, RoutedEventArgs e)
        {
            int min, max; decimal ph, pm;
            if (!Validar(out min, out max, out ph, out pm)) return;

            var a = actual;
            a.Nombre = txtNombre.Text.Trim();
            a.Monitor = (string)cmbMonitor.SelectedItem ?? "Sin asignar";
            a.Fecha = dpDia.SelectedDate.Value;
            a.Hora = hpInicio.Valor; a.HoraFin = hpFin.Valor;
            a.DestAdultos = chkAdultos.IsChecked == true; a.DestNinos = chkNinos.IsChecked == true; a.DestBebes = chkBebes.IsChecked == true;
            a.CupoMin = min; a.CupoMax = max;
            a.Ubicacion = ubicaciones[cmbUbicacion.SelectedIndex];
            a.PrecioHora = ph;
            a.PrecioMes = pm;
            a.Consideraciones = txtConsideraciones.Text;
            a.Material = txtMaterial.Text;
            a.Descripcion = txtDescripcion.Text;
            a.InscAdultos = ia; a.InscNinos = inn; a.InscBebes = ib;
            a.Inscritos = ia + inn + ib;

            if (nuevo) { DataStore.Actividades.Add(a); nuevo = false; }
            vista.Refresh();
            dgAct.Items.Refresh();
            RecargarTipos();
            ActualizarTotal();
            dgAct.SelectedItem = a;
            sucio = false;
            ActualizarEstadoForm();
            Util.Toast(this, Loc.T("actGuardada"));
        }

        private void Eliminar_Click(object sender, RoutedEventArgs e)
        {
            if (nuevo) { NuevoFormulario(); return; }
            // Acción destructiva: aquí sí se pide confirmación con un cuadro de diálogo
            if (MessageBox.Show(Loc.F("actElim", actual.Nombre), Loc.T("rawConfirm"), MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes) return;
            DataStore.Actividades.Remove(actual);
            ActualizarTotal();
            RecargarTipos();
            dgAct.SelectedItem = null;
            NuevoFormulario();
            Util.Toast(this, Loc.T("actEliminada"), true);      // rojo: es un borrado
        }

        private void Cancelar_Click(object sender, RoutedEventArgs e)
        {
            dgAct.SelectedItem = null;
            NuevoFormulario();      // deja todos los campos limpios y sin errores marcados
        }

        private void dgAct_MouseDoubleClick(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            var actividad = dgAct.SelectedItem as Actividad;
            if (actividad != null)
            {
                Mostrar(actividad);
            }
        }
    }
}
