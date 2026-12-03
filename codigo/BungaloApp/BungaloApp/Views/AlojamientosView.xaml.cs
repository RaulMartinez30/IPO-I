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
        private bool sucio;
        private string estadoTmp = "Disponible";
        private bool limpioTmp = true;
        private double latTmp, lngTmp;      // coordenadas en edición (0,0 = sin ubicar)
        private string fotoTmp;             // foto del alojamiento en edición (una sola por alojamiento)

        public AlojamientosView(string seleccion = null)
        {
            InitializeComponent();

            cmbFiltroTipo.ItemsSource = new[] { "Todos", "Bungalow", "Cabaña", "Parcela" };
            cmbFiltroTipo.SelectedIndex = 0;
            var estadosFiltro = new List<string> { "Todos" };
            estadosFiltro.AddRange(Estados);
            cmbFiltroEstado.ItemsSource = estadosFiltro;
            cmbFiltroEstado.SelectedIndex = 0;
            cmbTipo.ItemsSource = new[] { "Bungalow", "Cabaña", "Parcela" };
            Loc.Combo(cmbFiltroTipo);
            Loc.Combo(cmbFiltroEstado);
            Loc.Combo(cmbTipo);

            Util.Filtrar(txtNombre, @"^[\p{L}\d \-]{0,20}$");

            // «Personas alojadas» es solo informativo: se muestra junto a la capacidad que se esté editando
            nbCap.ValorCambiado += (s, e) => ActualizarPersonas();

            vista = CollectionViewSource.GetDefaultView(DataStore.Alojamientos);
            vista.Filter = Filtrar;
            dgAloj.ItemsSource = vista;
            ActualizarTotales();

            // Llegada desde un aviso: se filtra por estado y se selecciona el primero
            Alojamiento sel;
            if (seleccion != null && seleccion.StartsWith("estado:"))
            {
                string estado = seleccion.Substring(7);
                cmbFiltroEstado.SelectedItem = estado;
                sel = DataStore.Alojamientos.FirstOrDefault(a => a.Estado == estado);
            }
            else
            {
                sel = DataStore.Alojamientos.FirstOrDefault(a => a.Nombre == seleccion) ?? DataStore.Alojamientos.FirstOrDefault();
            }
            if (sel != null) { dgAloj.SelectedItem = sel; dgAloj.ScrollIntoView(sel); }
            else NuevoFormulario();

            Util.VigilarCambios(pnlForm, Sucio);      // marca el formulario como «modificado» cuando el usuario toca algo

            Loaded += (s, e) => { AppSettings.IdiomaChanged -= OnIdioma; AppSettings.IdiomaChanged += OnIdioma; };
            Unloaded += (s, e) => AppSettings.IdiomaChanged -= OnIdioma;
            Loc.ApplyVisualTree(this);
        }

        private void OnIdioma(object sender, EventArgs e) { ActualizarIdioma(); }

        private void ActualizarIdioma()
        {
            bool previo = cargando;
            cargando = true;        // los cambios de idioma no cuentan como cambios del usuario
            dgAloj.Items.Refresh();
            ActualizarHeaders();
            ActualizarTotales();
            ActualizarEstadoUI();
            ActualizarCoords();
            ActualizarEstadoForm();
            Loc.ApplyVisualTree(this);
            cargando = previo;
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
            if (a == null) return false;
            string t = cmbFiltroTipo.SelectedItem as string ?? "Todos";
            string est = cmbFiltroEstado.SelectedItem as string ?? "Todos";
            return (t == "Todos" || a.Tipo == t) && (est == "Todos" || a.Estado == est);
        }

        private void LimpiarFiltros_Click(object sender, RoutedEventArgs e)
        {
            cmbFiltroTipo.SelectedIndex = 0;
            cmbFiltroEstado.SelectedIndex = 0;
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
                Nombre = "", Tipo = "Bungalow", Estado = "Disponible", Limpio = true, CapacidadMax = 4,
                PrecioBaja = 50, PrecioMedia = 65, PrecioAlta = 80, Tamano = 20, Temporada = "Baja", Ubicacion = "", Descripcion = "", Notas = "", Wifi = true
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
            fotoTmp = (a.Fotos != null && a.Fotos.Count > 0) ? a.Fotos[0] : null;

            txtNombre.Text = a.Nombre;
            cmbTipo.SelectedItem = a.Tipo;
            nbCap.Valor = a.CapacidadMax;
            personasActuales = nuevo ? 0 : a.PersonasAlojadas;
            ActualizarPersonas();
            nbPrecioBaja.Valor = a.PrecioBaja;
            nbPrecioMedia.Valor = a.PrecioMedia;
            nbPrecioAlta.Valor = a.PrecioAlta;
            nbM2.Valor = a.Tamano;
            chkWifi.IsChecked = a.Wifi; chkAire.IsChecked = a.Aire; chkLav.IsChecked = a.Lavadora;
            chkTv.IsChecked = a.Tv; chkMasc.IsChecked = a.Mascotas;
            txtUbicacion.Text = a.Ubicacion;
            txtDesc.Text = a.Descripcion;
            ActualizarEstadoUI();
            ActualizarImagen();
            ActualizarCoords();
            cargando = false;

            sucio = false;
            ActualizarEstadoForm();
        }

        // ---------- Estado del formulario: nuevo / modificando / guardado ----------

        private void Sucio()
        {
            if (cargando || sucio) return;
            sucio = true;
            ActualizarEstadoForm();
        }

        private void ActualizarEstadoForm()
        {
            if (nuevo) estadoForm.Poner(Loc.T("frmNuevoAloj"), Paleta.Primario);
            else if (sucio) estadoForm.Poner(Loc.T("frmModificando"), Paleta.Aviso);
            else estadoForm.Poner(Loc.T("frmGuardado"), Paleta.Ok);
        }

        private int personasActuales;

        // Dato informativo calculado a partir de las reservas (no se edita)
        private void ActualizarPersonas()
        {
            lblPersonas.Text = personasActuales + " / " + (int)nbCap.Valor;
        }

        private void ActualizarEstadoUI()
        {
            lblEstado.Text = Loc.T("estado") + ": " + Loc.Translate(estadoTmp);
            lblLimpio.Text = Loc.T("limpio") + ": " + Loc.T(limpioTmp ? "rawYes" : "rawNo");
        }

        // ---------- Ubicación en el mapa ----------

        private void ActualizarCoords()
        {
            bool sin = latTmp == 0 && lngTmp == 0;
            if (sin)
            {
                lblCoords.Text = Loc.T("mapSinUbicar");
                lblCoords.Foreground = new System.Windows.Media.SolidColorBrush(Paleta.Col(Paleta.Aviso));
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
                Sucio();
            }
        }

        // ---------- Foto del alojamiento (una por alojamiento) ----------
        // Con foto: se puede CAMBIAR o QUITAR. Sin foto: solo se puede AÑADIR.

        private void ActualizarImagen()
        {
            System.Windows.Media.ImageSource src = fotoTmp != null ? Util.ImgArchivo(fotoTmp) : null;
            Util.PonerImagen(imgAloj, bdImgAloj, src);       // sin foto: el marco desaparece

            bool hay = fotoTmp != null;
            btnFotoAnadir.IsEnabled = !hay;
            btnFotoCambiar.IsEnabled = hay;
            btnFotoQuitar.IsEnabled = hay;
        }

        // El tipo ya no cambia la imagen: cada alojamiento tiene la suya.
        private void cmbTipo_SelectionChanged(object sender, SelectionChangedEventArgs e) { }

        // Elige un archivo y deja encuadrarlo (proporción 16:10). Devuelve la ruta de la foto recortada o null.
        private string ElegirYEncuadrar()
        {
            var dlg = new OpenFileDialog { Filter = Loc.T("fotoFiltro"), Title = Loc.T("fotoTitulo") };
            if (dlg.ShowDialog() != true) return null;
            return RecortarFotoWindow.Recortar(Window.GetWindow(this), dlg.FileName, 1.6);
        }

        private void FotoAnadir_Click(object sender, RoutedEventArgs e)
        {
            if (fotoTmp != null) return;
            string ruta = ElegirYEncuadrar();
            if (ruta == null) return;
            fotoTmp = ruta;
            ActualizarImagen();
            Sucio();
            Util.Toast(this, Loc.T("fotoAnadida"));
        }

        private void FotoCambiar_Click(object sender, RoutedEventArgs e)
        {
            if (fotoTmp == null) return;
            string ruta = ElegirYEncuadrar();
            if (ruta == null) return;
            fotoTmp = ruta;
            ActualizarImagen();
            Sucio();
            Util.Toast(this, Loc.T("fotoCambiada"));
        }

        private void FotoQuitar_Click(object sender, RoutedEventArgs e)
        {
            if (fotoTmp == null) return;
            fotoTmp = null;
            ActualizarImagen();
            Sucio();
            Util.Toast(this, Loc.T("fotoQuitada"), true);
        }

        // ---------- Estado y limpieza ----------

        private void CambiarEstado_Click(object sender, RoutedEventArgs e)
        {
            var menu = new ContextMenu { PlacementTarget = btnEstado, Placement = PlacementMode.Bottom };
            foreach (string s in Estados)
            {
                string estado = s;
                var mi = new MenuItem { Header = Loc.Translate(estado), IsChecked = estado == estadoTmp };
                mi.Click += (o, a) => { estadoTmp = estado; ActualizarEstadoUI(); Sucio(); };
                menu.Items.Add(mi);
            }
            menu.IsOpen = true;
        }

        private void Limpieza_Click(object sender, RoutedEventArgs e)
        {
            estadoTmp = "Esp. Limpieza";
            limpioTmp = false;
            ActualizarEstadoUI();
            Sucio();
            Util.Toast(this, Loc.T("alojLimpiezaMsg"));
        }

        // ---------- Guardar / eliminar / cancelar ----------

        private bool Validar()
        {
            bool ok = true, primero = true;
            Action<Control, string> err = (c, m) => { Util.MostrarError(c, m, primero); primero = false; ok = false; };
            Util.LimpiarErrores(this);

            string nombre = txtNombre.Text.Trim();
            if (nombre == "") err(txtNombre, Loc.T("vNombre"));
            else if (DataStore.Alojamientos.Any(x => x != actual && x.Nombre.Equals(nombre, StringComparison.OrdinalIgnoreCase))) err(txtNombre, Loc.T("vAlojDup"));

            if (cmbTipo.SelectedItem == null) err(cmbTipo, Loc.T("vAlojTipo"));

            // las cajas numéricas ya limitan los valores; esto es solo una red de seguridad

            // coherencia de tarifas por temporada: baja ≤ media ≤ alta
            if (nbPrecioMedia.Valor < nbPrecioBaja.Valor) err(nbPrecioMedia, Loc.T("vTarifaOrden"));
            if (nbPrecioAlta.Valor < nbPrecioMedia.Valor) err(nbPrecioAlta, Loc.T("vTarifaOrden"));

            if (!ok) Util.Toast(this, Loc.T("revisaCampos"), true);
            return ok;
        }

        private void Guardar_Click(object sender, RoutedEventArgs e)
        {
            if (!Validar()) return;
            string nombre = txtNombre.Text.Trim();

            // Si cambia el nombre, actualizar también las reservas que lo usan
            if (!nuevo && actual.Nombre != nombre)
                foreach (var r in DataStore.Reservas.Where(r => r.Alojamiento == actual.Nombre)) r.Alojamiento = nombre;

            var a = actual;
            a.Nombre = nombre;
            a.Tipo = (string)cmbTipo.SelectedItem;
            a.Estado = estadoTmp; a.Limpio = limpioTmp;
            a.CapacidadMax = (int)nbCap.Valor;
            a.PrecioBaja = nbPrecioBaja.Valor;
            a.PrecioMedia = nbPrecioMedia.Valor;
            a.PrecioAlta = nbPrecioAlta.Valor;
            a.Tamano = (int)nbM2.Valor;
            a.Wifi = chkWifi.IsChecked == true; a.Aire = chkAire.IsChecked == true; a.Lavadora = chkLav.IsChecked == true;
            a.Tv = chkTv.IsChecked == true; a.Mascotas = chkMasc.IsChecked == true;
            a.Ubicacion = txtUbicacion.Text; a.Descripcion = txtDesc.Text;
            a.Lat = latTmp; a.Lng = lngTmp;
            a.Fotos = new List<string>();
            if (fotoTmp != null) a.Fotos.Add(fotoTmp);

            if (nuevo) { DataStore.Alojamientos.Add(a); nuevo = false; }
            vista.Refresh();
            dgAloj.Items.Refresh();
            ActualizarTotales();
            dgAloj.SelectedItem = a;
            sucio = false;
            ActualizarEstadoForm();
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
            Util.Toast(this, Loc.T("alojEliminado"), true);      // rojo: es un borrado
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
