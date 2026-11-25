using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using Microsoft.Win32;

namespace BungaloApp
{
    public partial class AlojamientosView : UserControl
    {
        private static readonly string[] Estados = { "Disponible", "Ocupado", "En Mantenimiento", "Esp. Limpieza", "En limpieza" };

        private ICollectionView vista;
        private Alojamiento actual;
        private bool nuevo;
        private bool cargando;
        private string estadoTmp = "Disponible";
        private bool limpioTmp = true;
        private double latTmp, lngTmp;      // coordenadas en edición (0,0 = sin ubicar)
        private List<string> fotosTmp = new List<string>();   // galería en edición (se confirma al guardar)
        private int fotoIdx;

        public AlojamientosView(string seleccion = null)
        {
            InitializeComponent();

            cmbFiltroTipo.ItemsSource = new[] { "Todos", "Bungalow", "Cabaña", "Parcela" };
            cmbFiltroTipo.SelectedIndex = 0;
            cmbTipo.ItemsSource = new[] { "Bungalow", "Cabaña", "Parcela" };
            cmbTemporada.ItemsSource = new[] { "Alta", "Media", "Baja" };
            Loc.Combo(cmbFiltroTipo);
            Loc.Combo(cmbTipo);
            Loc.Combo(cmbTemporada);

            // Campos numéricos: solo dejan escribir cifras
            Util.Filtrar(txtNombre, @"^[\p{L}\d \-]{0,20}$");
            Util.Filtrar(txtCap, Util.PatEntero(3));
            Util.Filtrar(txtPers, Util.PatEntero(3));
            Util.Filtrar(txtM2, Util.PatEntero(4));

            vista = CollectionViewSource.GetDefaultView(DataStore.Alojamientos);
            vista.Filter = Filtrar;
            dgAloj.ItemsSource = vista;
            ActualizarTotales();

            var sel = DataStore.Alojamientos.FirstOrDefault(a => a.Nombre == seleccion) ?? DataStore.Alojamientos.FirstOrDefault();
            if (sel != null) dgAloj.SelectedItem = sel;
            else NuevoFormulario();

            Loaded += (s, e) => { AppSettings.IdiomaChanged -= OnIdioma; AppSettings.IdiomaChanged += OnIdioma; };
            Unloaded += (s, e) => AppSettings.IdiomaChanged -= OnIdioma;
            Loc.ApplyVisualTree(this);
        }

        private void OnIdioma(object sender, EventArgs e) { ActualizarIdioma(); }

        private void ActualizarIdioma()
        {
            dgAloj.Items.Refresh();
            ActualizarHeaders();
            ActualizarTotales();
            ActualizarEstadoUI();
            ActualizarCoords();
            Loc.ApplyVisualTree(this);
        }

        public void ActualizarHeaders()
        {
            if (dgAloj.Columns.Count >= 3)
            {
                dgAloj.Columns[0].Header = Loc.T("hdNombre");
                dgAloj.Columns[1].Header = Loc.T("hdTipo");
                dgAloj.Columns[2].Header = Loc.T("hdEstado");
            }
        }

        private bool Filtrar(object o)
        {
            var a = o as Alojamiento;
            string t = cmbFiltroTipo.SelectedItem as string ?? "Todos";
            return a != null && (t == "Todos" || a.Tipo == t);
        }

        private void Filtro_Changed(object sender, SelectionChangedEventArgs e)
        {
            if (vista != null) vista.Refresh();
        }

        private void ActualizarTotales()
        {
            lblTotales.Text = Loc.F("totalAlojamientos", DataStore.Alojamientos.Count,
                DataStore.Alojamientos.Count(a => a.Estado == "Disponible"));
        }

        private void dgAloj_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (cargando) return;
            var a = dgAloj.SelectedItem as Alojamiento;
            if (a != null) Mostrar(a);
        }

        private void Nuevo_Click(object sender, RoutedEventArgs e)
        {
            dgAloj.SelectedItem = null;
            NuevoFormulario();
        }

        private void NuevoFormulario()
        {
            Mostrar(new Alojamiento
            {
                Nombre = "", Tipo = "Bungalow", Estado = "Disponible", Limpio = true, CapacidadMax = 4, PersonasAlojadas = 0,
                PrecioNoche = 50, Tamano = 20, Temporada = "Baja", Ubicacion = "", Descripcion = "", Notas = "", Wifi = true
            });
        }

        private void Mostrar(Alojamiento a)
        {
            Util.LimpiarErrores(this);
            cargando = true;
            actual = a;
            nuevo = !DataStore.Alojamientos.Contains(a);
            estadoTmp = a.Estado;
            limpioTmp = a.Limpio;
            latTmp = a.Lat;
            lngTmp = a.Lng;
            fotosTmp = new List<string>(a.Fotos ?? new List<string>());
            fotoIdx = 0;

            txtNombre.Text = a.Nombre;
            cmbTipo.SelectedItem = a.Tipo;
            txtCap.Text = a.CapacidadMax.ToString();
            txtPers.Text = a.PersonasAlojadas.ToString();
            nbPrecio.Valor = a.PrecioNoche;
            txtM2.Text = a.Tamano.ToString();
            cmbTemporada.SelectedItem = a.Temporada;
            chkWifi.IsChecked = a.Wifi; chkAire.IsChecked = a.Aire; chkLav.IsChecked = a.Lavadora;
            chkTv.IsChecked = a.Tv; chkMasc.IsChecked = a.Mascotas;
            txtUbicacion.Text = a.Ubicacion;
            txtDesc.Text = a.Descripcion;
            ActualizarEstadoUI();
            ActualizarImagen();
            ActualizarCoords();
            cargando = false;
        }

        private void ActualizarEstadoUI()
        {
            lblEstado.Text = Loc.T("estado") + ": " + Loc.Translate(estadoTmp);
            lblLimpio.Text = Loc.T("limpio") + ": " + Loc.T(limpioTmp ? "rawClean" : "rawDirty");
        }

        private void ActualizarCoords()
        {
            bool sin = latTmp == 0 && lngTmp == 0;
            if (sin)
            {
                lblCoords.Text = Loc.T("mapSinUbicar");
                lblCoords.Foreground = System.Windows.Media.Brushes.DarkOrange;
                lblCoords.ToolTip = null;
                btnUbicarMapa.Content = Loc.Translate("📍 Ubicar en el mapa");
            }
            else
            {
                lblCoords.Text = Loc.Translate("✔ Ubicado en el mapa");
                lblCoords.Foreground = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(0x2E, 0x9E, 0x4F));
                lblCoords.ToolTip = latTmp.ToString("0.00000", CultureInfo.InvariantCulture) + ", " + lngTmp.ToString("0.00000", CultureInfo.InvariantCulture);
                btnUbicarMapa.Content = Loc.Translate("📍 Cambiar ubicación");
            }
        }

        private void UbicarMapa_Click(object sender, RoutedEventArgs e)
        {
            bool tiene = !(latTmp == 0 && lngTmp == 0);
            double lat, lng;
            if (UbicacionWindow.Elegir(Window.GetWindow(this), tiene ? (double?)latTmp : null, tiene ? (double?)lngTmp : null,
                                       nuevo ? null : actual.Nombre, out lat, out lng))
            {
                latTmp = lat;
                lngTmp = lng;
                ActualizarCoords();
            }
        }

        // ---------- Imagen / galería de fotos ----------

        private void ActualizarImagen()
        {
            System.Windows.Media.ImageSource src = null;

            if (fotosTmp.Count > 0)
            {
                if (fotoIdx >= fotosTmp.Count) fotoIdx = fotosTmp.Count - 1;
                if (fotoIdx < 0) fotoIdx = 0;
                src = Util.ImgArchivo(fotosTmp[fotoIdx]);       // si el archivo ya no existe se verá «Sin imagen»
            }
            else if (!nuevo)
            {
                src = Util.ImagenPorTipo(cmbTipo.SelectedItem as string);
            }
            // alojamiento nuevo sin fotos: «Sin imagen»

            Util.PonerImagen(imgAloj, pnlSinImg, src);

            bool hayFotos = fotosTmp.Count > 0;
            bool varias = fotosTmp.Count > 1;
            btnFotoAnt.Visibility = varias ? Visibility.Visible : Visibility.Collapsed;
            btnFotoSig.Visibility = varias ? Visibility.Visible : Visibility.Collapsed;
            bdFotoPos.Visibility = hayFotos ? Visibility.Visible : Visibility.Collapsed;
            lblFotoPos.Text = (fotoIdx + 1) + " / " + fotosTmp.Count;
            btnFotoCambiar.IsEnabled = true;        // también sirve para cambiar la imagen genérica
            btnFotoQuitar.IsEnabled = hayFotos;
        }

        private void cmbTipo_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!cargando) ActualizarImagen();
        }

        private OpenFileDialog DialogoFoto(bool varias)
        {
            return new OpenFileDialog { Filter = Loc.T("fotoFiltro"), Title = Loc.T("fotoTitulo"), Multiselect = varias };
        }

        private void FotoAnadir_Click(object sender, RoutedEventArgs e)
        {
            var dlg = DialogoFoto(true);
            if (dlg.ShowDialog() != true) return;
            foreach (string f in dlg.FileNames) fotosTmp.Add(f);
            fotoIdx = fotosTmp.Count - 1;
            ActualizarImagen();
            Util.Toast(this, Loc.T("fotoAnadida"));
        }

        private void FotoCambiar_Click(object sender, RoutedEventArgs e)
        {
            var dlg = DialogoFoto(false);
            if (dlg.ShowDialog() != true) return;
            if (fotosTmp.Count == 0) { fotosTmp.Add(dlg.FileName); fotoIdx = 0; }   // sustituye a la imagen genérica
            else fotosTmp[fotoIdx] = dlg.FileName;
            ActualizarImagen();
            Util.Toast(this, Loc.T("fotoCambiada"));
        }

        private void FotoQuitar_Click(object sender, RoutedEventArgs e)
        {
            if (fotosTmp.Count == 0) return;
            fotosTmp.RemoveAt(fotoIdx);
            ActualizarImagen();
            Util.Toast(this, Loc.T("fotoQuitada"));
        }

        private void FotoAnt_Click(object sender, RoutedEventArgs e)
        {
            if (fotosTmp.Count < 2) return;
            fotoIdx = (fotoIdx - 1 + fotosTmp.Count) % fotosTmp.Count;
            ActualizarImagen();
        }

        private void FotoSig_Click(object sender, RoutedEventArgs e)
        {
            if (fotosTmp.Count < 2) return;
            fotoIdx = (fotoIdx + 1) % fotosTmp.Count;
            ActualizarImagen();
        }

        // ---------- Estado y limpieza ----------

        private void CambiarEstado_Click(object sender, RoutedEventArgs e)
        {
            var menu = new ContextMenu { PlacementTarget = btnEstado, Placement = PlacementMode.Bottom };
            foreach (string s in Estados)
            {
                string estado = s;
                var mi = new MenuItem { Header = Loc.Translate(estado), IsChecked = estado == estadoTmp };
                mi.Click += (o, a) => { estadoTmp = estado; ActualizarEstadoUI(); };
                menu.Items.Add(mi);
            }
            menu.IsOpen = true;
        }

        private void Limpieza_Click(object sender, RoutedEventArgs e)
        {
            estadoTmp = "Esp. Limpieza";
            limpioTmp = false;
            ActualizarEstadoUI();
            Util.Toast(this, Loc.T("alojLimpiezaMsg"));
        }

        // ---------- Guardar / eliminar / cancelar ----------

        private bool Validar(out int cap, out int pers, out int m2, out decimal precio)
        {
            bool ok = true, primero = true;
            Action<Control, string> err = (c, m) => { Util.MostrarError(c, m, primero); primero = false; ok = false; };
            Util.LimpiarErrores(this);

            string nombre = txtNombre.Text.Trim();
            if (nombre == "") err(txtNombre, Loc.T("vNombre"));
            else if (DataStore.Alojamientos.Any(x => x != actual && x.Nombre.Equals(nombre, StringComparison.OrdinalIgnoreCase))) err(txtNombre, Loc.T("vAlojDup"));

            if (cmbTipo.SelectedItem == null) err(cmbTipo, Loc.T("vAlojTipo"));

            bool capOk = int.TryParse(txtCap.Text, out cap) && cap > 0;
            if (!capOk) err(txtCap, Loc.T("vAlojCap"));

            if (!int.TryParse(txtPers.Text, out pers) || pers < 0 || (capOk && pers > cap)) err(txtPers, Loc.T("vAlojPers"));
            precio = nbPrecio.Valor;
            if (!int.TryParse(txtM2.Text, out m2) || m2 <= 0) err(txtM2, Loc.T("vAlojTam"));
            if (cmbTemporada.SelectedItem == null) err(cmbTemporada, Loc.T("vAlojTemp"));

            if (!ok) Util.Toast(this, Loc.T("revisaCampos"), true);
            return ok;
        }

        private void Guardar_Click(object sender, RoutedEventArgs e)
        {
            int cap, pers, m2; decimal precio;
            if (!Validar(out cap, out pers, out m2, out precio)) return;
            string nombre = txtNombre.Text.Trim();

            // Si cambia el nombre, actualizar también las reservas que lo usan
            if (!nuevo && actual.Nombre != nombre)
                foreach (var r in DataStore.Reservas.Where(r => r.Alojamiento == actual.Nombre)) r.Alojamiento = nombre;

            var a = actual;
            a.Nombre = nombre;
            a.Tipo = (string)cmbTipo.SelectedItem;
            a.Estado = estadoTmp; a.Limpio = limpioTmp;
            a.CapacidadMax = cap;
            a.PersonasAlojadas = pers;
            a.PrecioNoche = precio;
            a.Tamano = m2;
            a.Temporada = (string)cmbTemporada.SelectedItem;
            a.Wifi = chkWifi.IsChecked == true; a.Aire = chkAire.IsChecked == true; a.Lavadora = chkLav.IsChecked == true;
            a.Tv = chkTv.IsChecked == true; a.Mascotas = chkMasc.IsChecked == true;
            a.Ubicacion = txtUbicacion.Text; a.Descripcion = txtDesc.Text;
            a.Lat = latTmp; a.Lng = lngTmp;
            a.Fotos = new List<string>(fotosTmp);

            if (nuevo) DataStore.Alojamientos.Add(a);
            vista.Refresh();
            dgAloj.Items.Refresh();
            ActualizarTotales();
            dgAloj.SelectedItem = a;
            Util.Toast(this, Loc.T("alojGuardado"));
        }

        private void Eliminar_Click(object sender, RoutedEventArgs e)
        {
            if (nuevo) { NuevoFormulario(); return; }
            if (DataStore.Reservas.Any(r => r.Alojamiento == actual.Nombre && r.Estado != "Eliminada" && r.Estado != "Cancelada"))
            {
                Util.Toast(this, Loc.T("alojNoElim"), true);
                return;
            }
            // Acción destructiva: aquí sí se pide confirmación con un cuadro de diálogo
            if (MessageBox.Show(Loc.F("alojElim", actual.Nombre), Loc.T("rawConfirm"), MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes) return;
            DataStore.Alojamientos.Remove(actual);
            ActualizarTotales();
            dgAloj.SelectedItem = null;
            NuevoFormulario();
            Util.Toast(this, Loc.T("alojEliminado"));
        }

        private void Cancelar_Click(object sender, RoutedEventArgs e)
        {
            dgAloj.SelectedItem = null;
            NuevoFormulario();      // deja todos los campos limpios y sin errores marcados
        }

        private void dgAloj_MouseDoubleClick(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            var alojamiento = dgAloj.SelectedItem as Alojamiento;
            if (alojamiento != null)
            {
                Mostrar(alojamiento);
            }
        }
    }
}
