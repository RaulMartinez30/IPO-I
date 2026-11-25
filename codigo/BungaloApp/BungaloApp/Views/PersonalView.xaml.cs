using System;
using System.ComponentModel;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media.Imaging;
using Microsoft.Win32;

namespace BungaloApp
{
    public partial class PersonalView : UserControl
    {
        private ICollectionView vista;
        private Empleado actual;
        private bool nuevo;
        private bool cargando;
        private string fotoTmp;

        public PersonalView()
        {
            InitializeComponent();
            Loaded += (s, e) => { AppSettings.IdiomaChanged -= OnIdioma; AppSettings.IdiomaChanged += OnIdioma; };
            Unloaded += (s, e) => AppSettings.IdiomaChanged -= OnIdioma;
            cmbFiltroEstado.ItemsSource = new[] { "Todos", "Activo", "Baja" };
            cmbFiltroEstado.SelectedIndex = 0;
            Loc.Combo(cmbFiltroEstado, true);

            // Solo se puede escribir lo que tiene sentido en cada campo
            Util.Filtrar(txtNombre, Util.PatNombre);
            Util.Filtrar(txtApellidos, Util.PatNombre);
            Util.Filtrar(txtTelefono, @"^\d{0,9}$");
            Util.Filtrar(txtIdiomas, @"^[\p{L}/ ,]{0,40}$");

            vista = CollectionViewSource.GetDefaultView(DataStore.Empleados);
            vista.Filter = Filtrar;
            dgPersonal.ItemsSource = vista;
            ActualizarTotal();

            var primero = DataStore.Empleados.FirstOrDefault();
            if (primero != null) dgPersonal.SelectedItem = primero; else NuevoFormulario();
            Loc.ApplyVisualTree(this);
        }

        private void OnIdioma(object sender, EventArgs e)
        {
            dgPersonal.Items.Refresh();
            ActualizarTotal();
            ActualizarBtnBaja();
            Loc.ApplyVisualTree(this);
        }

        private bool Filtrar(object o)
        {
            var emp = o as Empleado;
            if (emp == null) return false;
            string t = (txtBuscar.Text ?? "").Trim().ToLower();
            string est = cmbFiltroEstado.SelectedItem as string ?? "Todos";
            bool okT = t == "" || emp.NombreCompleto.ToLower().Contains(t) || (emp.Especialidad ?? "").ToLower().Contains(t);
            return okT && (est == "Todos" || emp.Estado == est);
        }

        private void Filtro_Changed(object sender, EventArgs e)
        {
            if (vista != null) vista.Refresh();
        }

        private void ActualizarTotal() { lblTotal.Text = Loc.F("totPersonal", DataStore.Empleados.Count); }

        private void dgPersonal_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (cargando) return;
            var emp = dgPersonal.SelectedItem as Empleado;
            if (emp != null) Mostrar(emp);
        }

        private void Nuevo_Click(object sender, RoutedEventArgs e)
        {
            dgPersonal.SelectedItem = null;
            NuevoFormulario();
        }

        private void NuevoFormulario()
        {
            int id = DataStore.Empleados.Count == 0 ? 1001 : DataStore.Empleados.Max(x => x.Id) + 1;
            Mostrar(new Empleado { Id = id, Nombre = "", Apellidos = "", Telefono = "", Email = "", Idiomas = "ES", Especialidad = "", Estado = "Activo", Formacion = "" });
        }

        // El botón alterna entre «DAR BAJA» y «DAR ALTA» y su ayuda cambia con él
        private void ActualizarBtnBaja()
        {
            if (actual == null) return;
            bool baja = actual.Estado == "Baja";
            btnBaja.Content = baja ? Loc.T("btnAlta") : Loc.T("btnBaja");
            btnBaja.ToolTip = Loc.Translate(baja
                ? "Volver a dar de alta al empleado"
                : "Dar de baja al empleado: sus actividades futuras quedarán sin monitor");
        }

        private void Mostrar(Empleado emp)
        {
            Util.LimpiarErrores(this);
            cargando = true;
            actual = emp;
            nuevo = !DataStore.Empleados.Contains(emp);
            fotoTmp = emp.FotoPath;

            txtNombre.Text = emp.Nombre; txtApellidos.Text = emp.Apellidos;
            txtTelefono.Text = emp.Telefono; txtEmail.Text = emp.Email;
            txtIdiomas.Text = emp.Idiomas; txtEspecialidad.Text = emp.Especialidad;
            txtFormacion.Text = emp.Formacion;
            ActualizarBtnBaja();
            MostrarFoto();
            cargando = false;
        }

        private void MostrarFoto()
        {
            imgFoto.Source = null;
            lblIniciales.Text = actual != null ? actual.Iniciales : "";
            if (string.IsNullOrEmpty(fotoTmp)) return;
            try
            {
                var bmp = new BitmapImage();
                bmp.BeginInit();
                bmp.CacheOption = BitmapCacheOption.OnLoad;
                bmp.UriSource = new Uri(fotoTmp);
                bmp.EndInit();
                imgFoto.Source = bmp;
            }
            catch { fotoTmp = null; }
        }

        private void Foto_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new OpenFileDialog { Filter = Loc.T("fotoFiltro"), Title = Loc.T("fotoTitulo") };
            if (dlg.ShowDialog() == true)
            {
                fotoTmp = dlg.FileName;
                MostrarFoto();
            }
        }

        private void Guardar_Click(object sender, RoutedEventArgs e)
        {
            // Cada fallo se marca junto a su campo, sin ventanas emergentes
            bool ok = true, primero = true;
            Action<Control, string> err = (c, m) => { Util.MostrarError(c, m, primero); primero = false; ok = false; };
            Util.LimpiarErrores(this);

            if (txtNombre.Text.Trim() == "") err(txtNombre, Loc.T("vPersNombre"));
            if (txtApellidos.Text.Trim() == "") err(txtApellidos, Loc.T("vPersNombre"));
            if (!Regex.IsMatch(txtTelefono.Text.Trim(), @"^\d{9}$")) err(txtTelefono, Loc.T("vTel"));
            if (!Regex.IsMatch(txtEmail.Text.Trim(), @"^[^@\s]+@[^@\s]+\.[^@\s]+$")) err(txtEmail, Loc.T("vEmail"));
            if (txtIdiomas.Text.Trim() == "") err(txtIdiomas, Loc.T("vIdiomas"));

            if (!ok)
            {
                Util.Toast(this, Loc.T("revisaCampos"), true);
                return;
            }

            var emp = actual;
            emp.Nombre = txtNombre.Text.Trim(); emp.Apellidos = txtApellidos.Text.Trim();
            emp.Telefono = txtTelefono.Text.Trim(); emp.Email = txtEmail.Text.Trim();
            emp.Idiomas = txtIdiomas.Text.Trim(); emp.Especialidad = txtEspecialidad.Text.Trim();
            emp.Formacion = txtFormacion.Text; emp.FotoPath = fotoTmp;

            if (nuevo) DataStore.Empleados.Add(emp);
            vista.Refresh();
            dgPersonal.Items.Refresh();
            ActualizarTotal();
            dgPersonal.SelectedItem = emp;
            Util.Toast(this, Loc.T("persGuardado"));
        }

        private void Baja_Click(object sender, RoutedEventArgs e)
        {
            if (nuevo) { NuevoFormulario(); return; }
            bool baja = actual.Estado != "Baja";
            string pregunta = Loc.F(baja ? "persBaja" : "persAlta", actual.NombreCompleto);
            if (MessageBox.Show(pregunta, Loc.T("rawConfirm"), MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;

            actual.Estado = baja ? "Baja" : "Activo";
            if (baja)
            {
                // Las actividades futuras de este monitor quedan sin asignar
                foreach (var a in DataStore.Actividades.Where(a => a.Monitor == actual.Nombre && a.Fecha >= DateTime.Today))
                    a.Monitor = "Sin asignar";
            }
            vista.Refresh();
            dgPersonal.Items.Refresh();
            ActualizarBtnBaja();
            Util.Toast(this, Loc.T(baja ? "persBajaOk" : "persAltaOk"));
        }

        private void Cancelar_Click(object sender, RoutedEventArgs e)
        {
            dgPersonal.SelectedItem = null;
            NuevoFormulario();      // deja todos los campos limpios y sin errores marcados
        }
    }
}
