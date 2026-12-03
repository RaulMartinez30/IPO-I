using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Win32;

namespace BungaloApp
{
    public partial class PersonalView : UserControl
    {
        private static readonly string[][] idiomasBase =
        {
            new[] { "ES", "Español" }, new[] { "EN", "Inglés" }, new[] { "FR", "Francés" }, new[] { "DE", "Alemán" },
            new[] { "IT", "Italiano" }, new[] { "PT", "Portugués" }, new[] { "CA", "Catalán" }, new[] { "NL", "Neerlandés" }
        };
        private static readonly string[] especBase =
            { "Senderismo", "BTT", "Escalada", "Yoga", "Meditación", "Cine infantil", "Juegos", "Aventura", "Natación", "Primeros auxilios" };
        private static readonly string[] diasLetras = { "L", "M", "X", "J", "V", "S", "D" };
        private static readonly string[] diasNombres = { "Lunes", "Martes", "Miércoles", "Jueves", "Viernes", "Sábado", "Domingo" };

        private ICollectionView vista;
        private Empleado actual;
        private bool nuevo;
        private bool cargando;
        private bool sucio;
        private string fotoTmp;

        private string idiomaPrincipal;                                          // código, p. ej. «ES»
        private readonly List<string> idiomasSec = new List<string>();           // hasta 3
        private readonly List<string> especialidades = new List<string>();       // hasta 2
        private readonly List<ToggleButton> tgDias = new List<ToggleButton>();   // L M X J V S D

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

            // Botones de los días de la semana (disponibilidad)
            for (int i = 0; i < 7; i++)
            {
                var tg = new ToggleButton { Style = (Style)FindResource("DiaToggle"), Tag = diasLetras[i] };
                tg.Checked += (s, e) => Util.QuitarError(tgDias[0]);
                tg.Unchecked += (s, e) => Util.QuitarError(tgDias[0]);
                pnlDias.Children.Add(tg);
                tgDias.Add(tg);
            }
            ActualizarTextosDias();
            CargarListaPrincipal();

            vista = CollectionViewSource.GetDefaultView(DataStore.Empleados);
            vista.Filter = Filtrar;
            dgPersonal.ItemsSource = vista;
            ActualizarTotal();

            var primero = DataStore.Empleados.FirstOrDefault();
            if (primero != null) dgPersonal.SelectedItem = primero; else NuevoFormulario();

            Util.VigilarCambios(pnlForm, Sucio);      // marca el formulario como «modificado» cuando el usuario toca algo
            Fantasma.SetTexto(txtBuscar, Loc.T("phBuscarPersonal"));
            Loc.ApplyVisualTree(this);
        }

        private void LimpiarFiltros_Click(object sender, RoutedEventArgs e)
        {
            txtBuscar.Text = "";
            cmbFiltroEstado.SelectedIndex = 0;
        }

        private void OnIdioma(object sender, EventArgs e)
        {
            Fantasma.SetTexto(txtBuscar, Loc.T("phBuscarPersonal"));
            bool previo = cargando;
            cargando = true;        // los cambios de idioma no cuentan como cambios del usuario
            dgPersonal.Items.Refresh();
            ActualizarTotal();
            ActualizarBtnBaja();
            ActualizarTextosDias();
            CargarListaPrincipal();
            ConstruirChipsIdiomas();
            ConstruirChipsEspecialidades();
            ActualizarEstadoForm();
            Loc.ApplyVisualTree(this);
            cargando = previo;
        }

        private void ActualizarTextosDias()
        {
            for (int i = 0; i < 7; i++)
            {
                tgDias[i].Content = Loc.T("dia" + (i + 1));
                tgDias[i].ToolTip = Loc.Translate(diasNombres[i]);
            }
        }

        // ---------- Lista y filtros ----------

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
            Mostrar(new Empleado
            {
                Id = id, Nombre = "", Apellidos = "", Telefono = "", Email = "", Idiomas = "ES", Especialidad = "",
                Estado = "Activo", Formacion = "", Disponibilidad = "LMXJV"
            });
        }

        // ---------- Formulario ----------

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
            txtFormacion.Text = emp.Formacion;

            // idiomas: el primero es el principal y el resto, secundarios (máx. 3)
            idiomaPrincipal = null;
            idiomasSec.Clear();
            var ids = (emp.Idiomas ?? "").Split('/').Select(x => x.Trim().ToUpper()).Where(x => x != "").Distinct().ToList();
            if (ids.Count > 0)
            {
                idiomaPrincipal = ids[0];
                idiomasSec.AddRange(ids.Skip(1).Take(3));
            }
            cmbIdiomaPrincipal.SelectedValue = idiomaPrincipal;
            ConstruirChipsIdiomas();

            // especialidades (máx. 2)
            especialidades.Clear();
            foreach (string t in (emp.Especialidad ?? "").Split('/').Select(x => x.Trim()).Where(x => x != "").Take(2))
                especialidades.Add(especBase.FirstOrDefault(b => b.Equals(t, StringComparison.OrdinalIgnoreCase)) ?? t);
            ConstruirChipsEspecialidades();

            string dis = emp.Disponibilidad ?? "";
            foreach (var tg in tgDias) tg.IsChecked = dis.Contains((string)tg.Tag);

            ActualizarBtnBaja();
            MostrarFoto();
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
            if (nuevo) estadoForm.Poner(Loc.T("frmNuevoEmp"), Paleta.Primario);
            else if (sucio) estadoForm.Poner(Loc.T("frmModificando"), Paleta.Aviso);
            else estadoForm.Poner(Loc.T("frmGuardado"), Paleta.Ok);
        }

        // ---------- Idiomas y especialidades: un principal + secundarios con «chips» ----------

        private string TextoIdioma(string codigo)
        {
            var b = idiomasBase.FirstOrDefault(x => x[0] == codigo);
            return b == null ? codigo : codigo + " · " + Loc.Translate(b[1]);
        }

        private void CargarListaPrincipal()
        {
            var l = idiomasBase.Select(x => new KeyValuePair<string, string>(x[0], x[0] + " · " + Loc.Translate(x[1]))).ToList();
            bool previo = cargando;
            cargando = true;
            cmbIdiomaPrincipal.ItemsSource = l;
            cmbIdiomaPrincipal.SelectedValue = idiomaPrincipal;
            cargando = previo;
        }

        private void IdiomaPrincipal_Changed(object sender, SelectionChangedEventArgs e)
        {
            if (cargando) return;
            idiomaPrincipal = cmbIdiomaPrincipal.SelectedValue as string;
            // el principal no puede repetirse entre los secundarios
            if (idiomaPrincipal != null && idiomasSec.Remove(idiomaPrincipal)) ConstruirChipsIdiomas();
        }

        private Border CrearChip(string texto, Action alQuitar)
        {
            var sp = new StackPanel { Orientation = Orientation.Horizontal };
            sp.Children.Add(new TextBlock { Text = texto, Foreground = Brushes.White, FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center });
            var x = new TextBlock
            {
                Text = "✕", Foreground = Brushes.White, FontWeight = FontWeights.Bold, Margin = new Thickness(8, 0, 0, 0),
                VerticalAlignment = VerticalAlignment.Center, Cursor = Cursors.Hand, Background = Brushes.Transparent,
                ToolTip = Loc.Translate("Quitar")
            };
            x.MouseLeftButtonUp += (s, e) => alQuitar();
            sp.Children.Add(x);
            return new Border
            {
                Child = sp, Background = new SolidColorBrush(Color.FromRgb(0x1A, 0x73, 0xE8)), CornerRadius = new CornerRadius(12),
                Padding = new Thickness(10, 3, 8, 3), Margin = new Thickness(0, 2, 6, 2)
            };
        }

        private void ConstruirChipsIdiomas()
        {
            pnlIdiomasSec.Children.Clear();
            foreach (string c in idiomasSec.ToList())
            {
                string codigo = c;
                pnlIdiomasSec.Children.Add(CrearChip(TextoIdioma(codigo), () => { idiomasSec.Remove(codigo); ConstruirChipsIdiomas(); Sucio(); }));
            }
        }

        private void ConstruirChipsEspecialidades()
        {
            pnlEspecialidades.Children.Clear();
            foreach (string t in especialidades.ToList())
            {
                string esp = t;
                pnlEspecialidades.Children.Add(CrearChip(Loc.Translate(esp), () => { especialidades.Remove(esp); ConstruirChipsEspecialidades(); Sucio(); }));
            }
        }

        private void AddIdioma_Click(object sender, RoutedEventArgs e)
        {
            if (idiomaPrincipal == null) { Util.Toast(this, Loc.T("idiomaPrimero"), true); return; }
            if (idiomasSec.Count >= 3) { Util.Toast(this, Loc.T("maxIdiomasSec"), true); return; }
            var libres = idiomasBase.Where(x => x[0] != idiomaPrincipal && !idiomasSec.Contains(x[0])).ToList();
            if (libres.Count == 0) { Util.Toast(this, Loc.T("sinOpciones"), true); return; }

            var menu = new ContextMenu { PlacementTarget = btnAddIdioma, Placement = PlacementMode.Bottom };
            foreach (var l in libres)
            {
                string codigo = l[0];
                var mi = new MenuItem { Header = TextoIdioma(codigo) };
                mi.Click += (o, ev) => { idiomasSec.Add(codigo); ConstruirChipsIdiomas(); Sucio(); };
                menu.Items.Add(mi);
            }
            menu.IsOpen = true;
        }

        private void AddEsp_Click(object sender, RoutedEventArgs e)
        {
            if (especialidades.Count >= 2) { Util.Toast(this, Loc.T("maxEsp"), true); return; }
            var libres = especBase.Where(x => !especialidades.Contains(x, StringComparer.OrdinalIgnoreCase)).ToList();
            if (libres.Count == 0) { Util.Toast(this, Loc.T("sinOpciones"), true); return; }

            var menu = new ContextMenu { PlacementTarget = btnAddEsp, Placement = PlacementMode.Bottom };
            foreach (string l in libres)
            {
                string esp = l;
                var mi = new MenuItem { Header = Loc.Translate(esp) };
                mi.Click += (o, ev) =>
                {
                    especialidades.Add(esp);
                    ConstruirChipsEspecialidades();
                    Util.QuitarError(btnAddEsp);
                    Sucio();
                };
                menu.Items.Add(mi);
            }
            menu.IsOpen = true;
        }

        // ---------- Foto (con encuadre) ----------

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
            if (dlg.ShowDialog() != true) return;
            // la foto se encuadra en un cuadrado antes de usarla
            string ruta = RecortarFotoWindow.Recortar(Window.GetWindow(this), dlg.FileName, 1.0);
            if (ruta == null) return;
            fotoTmp = ruta;
            MostrarFoto();
            Sucio();
        }

        // ---------- Guardar / baja / cancelar ----------

        private bool Validar()
        {
            bool ok = true, primero = true;
            Action<Control, string> err = (c, m) => { Util.MostrarError(c, m, primero); primero = false; ok = false; };
            Util.LimpiarErrores(this);

            if (txtNombre.Text.Trim() == "") err(txtNombre, Loc.T("vPersNombre"));
            if (txtApellidos.Text.Trim() == "") err(txtApellidos, Loc.T("vPersNombre"));
            if (!Regex.IsMatch(txtTelefono.Text.Trim(), @"^\d{9}$")) err(txtTelefono, Loc.T("vTel"));
            if (!Regex.IsMatch(txtEmail.Text.Trim(), @"^[^@\s]+@[^@\s]+\.[^@\s]+$")) err(txtEmail, Loc.T("vEmail"));
            if (idiomaPrincipal == null) err(cmbIdiomaPrincipal, Loc.T("vIdiomaPrinc"));
            if (especialidades.Count == 0) err(btnAddEsp, Loc.T("vEspecialidad"));
            if (!tgDias.Any(t => t.IsChecked == true)) err(tgDias[0], Loc.T("vDispo"));

            if (!ok) Util.Toast(this, Loc.T("revisaCampos"), true);
            return ok;
        }

        private void Guardar_Click(object sender, RoutedEventArgs e)
        {
            if (!Validar()) return;

            var emp = actual;
            emp.Nombre = txtNombre.Text.Trim(); emp.Apellidos = txtApellidos.Text.Trim();
            emp.Telefono = txtTelefono.Text.Trim(); emp.Email = txtEmail.Text.Trim();
            emp.Idiomas = string.Join(" / ", new[] { idiomaPrincipal }.Concat(idiomasSec));
            emp.Especialidad = string.Join(" / ", especialidades);
            emp.Disponibilidad = string.Concat(tgDias.Where(t => t.IsChecked == true).Select(t => (string)t.Tag));
            emp.Formacion = txtFormacion.Text; emp.FotoPath = fotoTmp;

            if (nuevo) { DataStore.Empleados.Add(emp); nuevo = false; }
            vista.Refresh();
            dgPersonal.Items.Refresh();
            ActualizarTotal();
            dgPersonal.SelectedItem = emp;
            sucio = false;
            ActualizarEstadoForm();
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
            Util.Toast(this, Loc.T(baja ? "persBajaOk" : "persAltaOk"), baja);     // rojo al dar de baja
        }

        private void Cancelar_Click(object sender, RoutedEventArgs e)
        {
            dgPersonal.SelectedItem = null;
            NuevoFormulario();      // deja todos los campos limpios y sin errores marcados
        }
    }
}
