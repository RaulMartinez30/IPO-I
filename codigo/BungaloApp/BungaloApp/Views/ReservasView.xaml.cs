using System;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;

namespace BungaloApp
{
    public partial class ReservasView : UserControl
    {
        private ICollectionView vista;
        private Reserva actual;
        private bool nuevo;
        private bool cargando;
        private int ad = 2, ni = 0, be = 0;
        private bool sucio;
        private decimal precioRec;

        public ReservasView(string seleccion = null)
        {
            InitializeComponent();
            Loaded += (s, e) => { AppSettings.IdiomaChanged -= OnIdioma; AppSettings.IdiomaChanged += OnIdioma; };
            Unloaded += (s, e) => AppSettings.IdiomaChanged -= OnIdioma;

            cmbFiltroEstado.ItemsSource = new[] { "Todos", "Confirmada", "Pendiente", "Eliminada", "Cancelada" };
            cmbFiltroEstado.SelectedIndex = 0;
            Loc.Combo(cmbFiltroEstado);
            cmbAloj.ItemsSource = DataStore.Alojamientos.Select(a => a.Nombre).ToList();

            vista = CollectionViewSource.GetDefaultView(DataStore.Reservas);
            vista.Filter = Filtrar;
            dgReservas.ItemsSource = vista;
            ActualizarTotal();

            // El usuario solo puede escribir lo que tiene sentido en cada campo
            Util.Filtrar(txtNombre, Util.PatNombre);
            Util.Filtrar(txtDni, @"^\d{0,8}[A-Za-z]?$");
            Util.Filtrar(txtTelefono, @"^\d{0,9}$");
            Util.Filtrar(txtMatricula, @"^[A-Za-z0-9 \-]{0,10}$");

            NuevoFormulario();
            Util.VigilarCambios(pnlForm, Sucio);      // marca el formulario como «modificado» cuando el usuario toca algo

            // Llegada desde un aviso: se aplica el filtro y se selecciona la primera reserva
            if (seleccion != null && seleccion.StartsWith("filtro:"))
            {
                string estado = seleccion.Substring(7);
                cmbFiltroEstado.SelectedItem = estado;
                var primera = DataStore.Reservas.FirstOrDefault(r => r.Estado == estado);
                if (primera != null)
                {
                    dgReservas.SelectedItem = primera;
                    dgReservas.ScrollIntoView(primera);
                }
            }
            // Llegada desde el panel de control: se selecciona la reserva que se ha pulsado
            if (seleccion != null && seleccion.StartsWith("id:"))
            {
                int idSel;
                Reserva elegida = int.TryParse(seleccion.Substring(3), out idSel)
                    ? DataStore.Reservas.FirstOrDefault(r => r.Id == idSel) : null;
                if (elegida != null)
                {
                    dgReservas.SelectedItem = elegida;
                    dgReservas.ScrollIntoView(elegida);
                }
            }
            Fantasma.SetTexto(txtBuscar, Loc.T("phBuscarReserva"));
            Loc.ApplyVisualTree(this);
        }

        private void LimpiarFiltros_Click(object sender, RoutedEventArgs e)
        {
            txtBuscar.Text = "";
            cmbFiltroEstado.SelectedIndex = 0;
        }

        private void OnIdioma(object sender, EventArgs e)
        {
            bool previo = cargando;
            cargando = true;        // los cambios de idioma no cuentan como cambios del usuario
            Fantasma.SetTexto(txtBuscar, Loc.T("phBuscarReserva"));
            dgReservas.Items.Refresh();
            ActualizarHeaders();
            ActualizarTotal();
            ActualizarOcupantes();
            var a = AlojSeleccionado();
            CargarEquipamiento(a);
            if (a != null)
            {
                lblEstadoAloj.Text = Loc.T("estado") + ": " + Loc.Translate(a.Estado);
                lblLimpioAloj.Text = Loc.T("limpio") + ": " + Loc.T(a.Limpio ? "rawYes" : "rawNo");
            }
            ActualizarRecordatorio();
            ActualizarPrecioRec();
            ActualizarEstadoForm();
            Loc.ApplyVisualTree(this);
            cargando = previo;
        }

        public void ActualizarHeaders()
        {
            if (dgReservas.Columns.Count >= 6)
            {
                dgReservas.Columns[0].Header = "ID";
                dgReservas.Columns[1].Header = Loc.Translate("CLIENTE");
                dgReservas.Columns[2].Header = Loc.T("hdAlojamiento");
                dgReservas.Columns[3].Header = Loc.T("hdPrecioNoche");
                dgReservas.Columns[4].Header = Loc.T("hdPrecioTotal");
                dgReservas.Columns[5].Header = Loc.T("hdEstado");
            }
        }

        // ---------- Lista y filtros ----------

        private bool Filtrar(object o)
        {
            var r = o as Reserva;
            if (r == null) return false;
            string t = (txtBuscar.Text ?? "").Trim().ToLower();
            string est = cmbFiltroEstado.SelectedItem as string ?? "Todos";
            bool okTexto = t == ""
                || (r.Cliente ?? "").ToLower().Contains(t)
                || r.Id.ToString().Contains(t)
                || (r.Alojamiento ?? "").ToLower().Contains(t);
            bool okEstado = est == "Todos" || r.Estado == est;
            return okTexto && okEstado;
        }

        private void Filtro_Changed(object sender, EventArgs e)
        {
            if (vista == null) return;
            vista.Refresh();
        }

        private void ActualizarTotal()
        {
            lblTotal.Text = Loc.F("totReservas", DataStore.Reservas.Count);
        }

        private void dgReservas_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (cargando) return;
            var r = dgReservas.SelectedItem as Reserva;
            if (r != null) Mostrar(r);
        }

        private void Nuevo_Click(object sender, RoutedEventArgs e)
        {
            dgReservas.SelectedItem = null;
            NuevoFormulario();
        }

        // ---------- Formulario ----------

        private void NuevoFormulario()
        {
            int id = DataStore.Reservas.Count == 0 ? 1001 : DataStore.Reservas.Max(x => x.Id) + 1;
            Mostrar(new Reserva
            {
                Id = id, Cliente = "", Dni = "", Telefono = "", Email = "", Matricula = "", Solicitudes = "",
                Estado = "Pendiente", FechaEntrada = DateTime.Today, FechaSalida = DateTime.Today.AddDays(1),
                HoraEntrada = "14:00", HoraSalida = "12:00", Adultos = 2
            });
        }

        private void Mostrar(Reserva r)
        {
            Util.LimpiarErrores(this);
            cargando = true;
            actual = r;
            nuevo = !DataStore.Reservas.Contains(r);

            txtNombre.Text = r.Cliente;
            txtDni.Text = r.Dni;
            txtTelefono.Text = r.Telefono;
            txtEmail.Text = r.Email;
            chkVehiculo.IsChecked = r.Vehiculo;
            txtMatricula.Text = r.Matricula;
            txtMatricula.IsEnabled = r.Vehiculo;
            pnlMatricula.Visibility = r.Vehiculo ? Visibility.Visible : Visibility.Collapsed;
            chkMascota.IsChecked = r.Mascota;
            cmbAloj.SelectedItem = r.Alojamiento;
            ad = r.Adultos; ni = r.Ninos; be = r.Bebes;
            ActualizarOcupantes();

            dpSalida.DisplayDateStart = null;       // se vuelve a limitar al terminar de cargar
            dpEntrada.SelectedDate = r.FechaEntrada;
            dpSalida.SelectedDate = r.FechaSalida;
            hpEntrada.Valor = r.HoraEntrada;
            hpSalida.Valor = r.HoraSalida;
            nbPrecio.Valor = r.Precio;
            rbConfirmada.IsChecked = r.Estado == "Confirmada";
            rbPendiente.IsChecked = r.Estado == "Pendiente";
            rbEliminada.IsChecked = r.Estado == "Eliminada";
            rbCancelada.IsChecked = r.Estado == "Cancelada";
            txtSolicitudes.Text = r.Solicitudes;
            cargando = false;

            if (r.FechaSalida >= r.FechaEntrada) dpSalida.DisplayDateStart = r.FechaEntrada;
            ActualizarInfoAloj();
            ActualizarRecordatorio();
            ActualizarPrecioRec();
            sucio = false;
            ActualizarEstadoForm();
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
            if (nuevo) estadoForm.Poner(Loc.T("frmNuevaReserva"), Paleta.Primario);
            else if (sucio) estadoForm.Poner(Loc.T("frmModificando"), Paleta.Aviso);
            else estadoForm.Poner(Loc.T("frmGuardado"), Paleta.Ok);
        }

        // ---------- Precio recomendado según alojamiento, fechas y temporada ----------

        private void ActualizarPrecioRec()
        {
            var a = AlojSeleccionado();
            if (a == null || dpEntrada.SelectedDate == null || dpSalida.SelectedDate == null
                || dpSalida.SelectedDate.Value <= dpEntrada.SelectedDate.Value)
            {
                precioRec = 0;
                lblPrecioRec.Text = Loc.T("precioSinAloj");
                lnkUsarPrecio.Visibility = Visibility.Collapsed;
                return;
            }
            int noches; string temps;
            precioRec = Util.PrecioEstancia(a, dpEntrada.SelectedDate.Value, dpSalida.SelectedDate.Value, out noches, out temps);
            string temporadas = string.Join("/", temps.Split('/').Select(t => Loc.Translate(t)));
            lblPrecioRec.Text = Loc.F("precioRec", Fmt.Dinero(precioRec), Loc.F("precioDet", noches, temporadas));
            lnkUsarPrecio.Visibility = Visibility.Visible;
        }

        private void UsarPrecio_Click(object sender, MouseButtonEventArgs e)
        {
            nbPrecio.Valor = precioRec;
        }

        private void dpSalida_Changed(object sender, SelectionChangedEventArgs e)
        {
            if (cargando) return;
            ActualizarPrecioRec();
        }

        // La fecha de salida nunca puede ser anterior a la de entrada: el calendario no deja elegirla
        private void dpEntrada_Changed(object sender, SelectionChangedEventArgs e)
        {
            if (cargando || dpEntrada.SelectedDate == null) return;
            DateTime ent = dpEntrada.SelectedDate.Value;
            cargando = true;
            dpSalida.DisplayDateStart = null;
            if (dpSalida.SelectedDate == null || dpSalida.SelectedDate.Value < ent) dpSalida.SelectedDate = ent.AddDays(1);
            dpSalida.DisplayDateStart = ent;
            cargando = false;
            ActualizarPrecioRec();
        }

        private void ActualizarOcupantes()
        {
            lblAd.Text = ad.ToString(); lblNi.Text = ni.ToString(); lblBe.Text = be.ToString();
            btnOcupantes.Content = Loc.F("ocupantes", ad, ni, be);
            var a = AlojSeleccionado();
            lblCapOcup.Text = a != null ? Loc.F("capMaxAloj", a.CapacidadMax) : Loc.T("capSinAloj");
        }

        // Máximo de personas: el del alojamiento elegido (sin alojamiento, un tope general)
        private int CapacidadMax()
        {
            var a = AlojSeleccionado();
            return a != null ? a.CapacidadMax : 20;
        }

        // Si se cambia a un alojamiento más pequeño, se reducen los ocupantes hasta que quepan
        private void AjustarOcupantes()
        {
            int cap = CapacidadMax();
            bool cambio = false;
            while (ad + ni + be > cap)
            {
                if (be > 0) be--;
                else if (ni > 0) ni--;
                else if (ad > 1) ad--;
                else break;
                cambio = true;
            }
            if (cambio) Util.Toast(this, Loc.F("ocupAjustados", cap), true);
        }

        private void btnOcupantes_Click(object sender, RoutedEventArgs e) { popOcup.IsOpen = true; }

        private void Ocup_Click(object sender, RoutedEventArgs e)
        {
            string tag = (string)((Button)sender).Tag;
            int d = tag.EndsWith("+") ? 1 : -1;
            int nad = ad, nni = ni, nbe = be;
            if (tag.StartsWith("A")) nad = Math.Max(1, Math.Min(20, ad + d));
            else if (tag.StartsWith("N")) nni = Math.Max(0, Math.Min(20, ni + d));
            else nbe = Math.Max(0, Math.Min(10, be + d));

            if (d > 0 && nad + nni + nbe > CapacidadMax())
            {
                Util.Toast(this, Loc.F("vOcupMax", CapacidadMax()), true);
                return;
            }
            ad = nad; ni = nni; be = nbe;
            ActualizarOcupantes();
            Sucio();
        }

        private void chkVehiculo_Changed(object sender, RoutedEventArgs e)
        {
            if (txtMatricula == null || pnlMatricula == null) return;
            txtMatricula.IsEnabled = chkVehiculo.IsChecked == true;
            pnlMatricula.Visibility = chkVehiculo.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;   // la matrícula solo se pide si hay vehículo
            if (chkVehiculo.IsChecked != true) txtMatricula.Text = "";
        }

        private Alojamiento AlojSeleccionado()
        {
            string n = cmbAloj.SelectedItem as string;
            return DataStore.Alojamientos.FirstOrDefault(a => a.Nombre == n);
        }

        private void cmbAloj_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (cargando) return;
            AjustarOcupantes();
            ActualizarOcupantes();
            ActualizarInfoAloj();
            ActualizarPrecioRec();
        }

        private void ActualizarInfoAloj()
        {
            var a = AlojSeleccionado();
            CargarEquipamiento(a);

            // Si el alojamiento no admite mascotas, la casilla se desactiva
            bool admite = a == null || a.Mascotas;
            chkMascota.IsEnabled = admite;
            if (!admite) chkMascota.IsChecked = false;
            chkMascota.ToolTip = Loc.Translate(admite ? "El cliente viaja con mascota" : "Este alojamiento no admite mascotas");

            if (a == null)
            {
                lblEstadoAloj.Text = ""; lblLimpioAloj.Text = ""; txtNotasAloj.Text = "";
                Util.PonerImagen(imgAloj, bdImgAloj, null);
                return;
            }
            lblEstadoAloj.Text = Loc.T("estado") + ": " + Loc.Translate(a.Estado);
            lblLimpioAloj.Text = Loc.T("limpio") + ": " + Loc.T(a.Limpio ? "rawYes" : "rawNo");
            // foto propia del alojamiento; si no tiene, la imagen de su tipo; si tampoco, «Sin imagen»
            Util.PonerImagen(imgAloj, bdImgAloj, Util.ImagenAlojamiento(a));
            txtNotasAloj.Text = a.Notas;
        }

        // ---------- Equipamiento con iconos ----------

        private void CargarEquipamiento(Alojamiento a)
        {
            pnlEquip.Children.Clear();
            if (a == null) return;
            AddEquip(a.Wifi, "wifi", "📶", "Wi-Fi");
            AddEquip(a.Aire, "ac", "❄️", "Aire acondicionado");
            AddEquip(a.Lavadora, "lavadora", "🧺", "Lavadora");
            AddEquip(a.Tv, "tv", "📺", "Televisión");
            AddEquip(a.Mascotas, "mascotas", "🐾", "Admite mascotas");
            if (pnlEquip.Children.Count == 0)
                pnlEquip.Children.Add(new TextBlock { Text = Loc.Translate("Sin equipamiento") });
        }

        /// <summary>
        /// Si existe la imagen Images/eq_{archivo}.png se usa; si no, se usa el emoji.
        /// Así se pueden sustituir los iconos más adelante sin tocar código.
        /// </summary>
        private void AddEquip(bool tiene, string archivo, string emoji, string texto)
        {
            if (!tiene) return;
            UIElement icono;
            var img = Util.Img("eq_" + archivo + ".png");
            if (img != null)
                icono = new Image { Source = img, Width = 22, Height = 22, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
            else
                icono = new TextBlock
                {
                    Text = emoji, FontSize = 20, FontFamily = new FontFamily("Segoe UI Emoji"), Foreground = Brushes.Black,
                    HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center
                };

            pnlEquip.Children.Add(new Border
            {
                Width = 36, Height = 36, Margin = new Thickness(0, 0, 6, 6),
                CornerRadius = new CornerRadius(6), BorderBrush = Brushes.Black, BorderThickness = new Thickness(1.5),
                Background = Brushes.White, Child = icono, Cursor = Cursors.Help,
                ToolTip = Loc.Translate(texto)
            });
        }

        private void rbEstado_Checked(object sender, RoutedEventArgs e)
        {
            if (cargando || lblRecordatorio == null) return;
            ActualizarRecordatorio();
        }

        private void ActualizarRecordatorio()
        {
            lblRecordatorio.Text = rbEliminada.IsChecked == true
                ? Loc.F("recordatorio", txtNombre.Text.ToUpper())
                : "";
        }

        // ---------- Acciones ----------

        private string Estado()
        {
            if (rbConfirmada.IsChecked == true) return "Confirmada";
            if (rbEliminada.IsChecked == true) return "Eliminada";
            if (rbCancelada.IsChecked == true) return "Cancelada";
            return "Pendiente";
        }

        /// <summary>Valida todo el formulario marcando cada fallo junto a su campo (sin ventanas emergentes).</summary>
        private bool Validar()
        {
            bool ok = true, primero = true;
            Action<Control, string> err = (c, m) => { Util.MostrarError(c, m, primero); primero = false; ok = false; };
            Util.LimpiarErrores(this);

            if (txtNombre.Text.Trim() == "") err(txtNombre, Loc.T("vNombre"));
            if (!Regex.IsMatch(txtDni.Text.Trim(), @"^\d{8}[A-Za-z]$")) err(txtDni, Loc.T("vDni"));
            if (!Regex.IsMatch(txtTelefono.Text.Trim(), @"^\d{9}$")) err(txtTelefono, Loc.T("vTel"));
            if (!Regex.IsMatch(txtEmail.Text.Trim(), @"^[^@\s]+@[^@\s]+\.[^@\s]+$")) err(txtEmail, Loc.T("vEmail"));
            if (chkVehiculo.IsChecked == true && txtMatricula.Text.Trim() == "") err(txtMatricula, Loc.T("vMatricula"));
            var aloj = AlojSeleccionado();
            if (aloj == null) err(cmbAloj, Loc.T("vAloj"));
            else
            {
                if (ad + ni + be > aloj.CapacidadMax) err(btnOcupantes, Loc.F("vOcupMax", aloj.CapacidadMax));
                if (chkMascota.IsChecked == true && !aloj.Mascotas) err(chkMascota, Loc.T("vMascotaNo"));
            }
            if (dpEntrada.SelectedDate == null) err(dpEntrada, Loc.T("vFechas"));
            if (dpSalida.SelectedDate == null) err(dpSalida, Loc.T("vFechas"));
            else if (dpEntrada.SelectedDate != null && dpSalida.SelectedDate.Value < dpEntrada.SelectedDate.Value) err(dpSalida, Loc.T("vFechaOrden"));
            if (hpEntrada.Valor == null) err(hpEntrada, Loc.T("vHoraElegir"));
            if (hpSalida.Valor == null) err(hpSalida, Loc.T("vHoraElegir"));

            if (!ok) Util.Toast(this, Loc.T("revisaCampos"), true);
            return ok;
        }

        private void Guardar_Click(object sender, RoutedEventArgs e)
        {
            if (!Validar()) return;

            decimal precio = nbPrecio.Valor;

            var r = actual;
            r.Cliente = txtNombre.Text.Trim();
            r.Dni = txtDni.Text.Trim().ToUpper();
            r.Telefono = txtTelefono.Text.Trim();
            r.Email = txtEmail.Text.Trim();
            r.Vehiculo = chkVehiculo.IsChecked == true;
            r.Matricula = txtMatricula.Text.Trim();
            r.Mascota = chkMascota.IsChecked == true;
            r.Alojamiento = (string)cmbAloj.SelectedItem;
            r.Adultos = ad; r.Ninos = ni; r.Bebes = be;
            r.FechaEntrada = dpEntrada.SelectedDate.Value;
            r.FechaSalida = dpSalida.SelectedDate.Value;
            r.HoraEntrada = hpEntrada.Valor;
            r.HoraSalida = hpSalida.Valor;
            r.Precio = precio;
            r.Estado = Estado();
            r.Solicitudes = txtSolicitudes.Text;

            var a = AlojSeleccionado();
            if (a != null) a.Notas = txtNotasAloj.Text;

            if (nuevo) { DataStore.Reservas.Add(r); nuevo = false; }
            vista.Refresh();
            dgReservas.Items.Refresh();
            ActualizarTotal();
            dgReservas.SelectedItem = r;
            sucio = false;
            ActualizarEstadoForm();
            Util.Toast(this, Loc.T("resGuardada"));
        }

        private void Eliminar_Click(object sender, RoutedEventArgs e)
        {
            if (nuevo) { NuevoFormulario(); return; }
            // Acción destructiva: aquí sí se pide confirmación con un cuadro de diálogo
            if (MessageBox.Show(Loc.F("resElim", actual.Cliente), Loc.T("rawConfirm"),
                MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes) return;
            DataStore.Reservas.Remove(actual);
            ActualizarTotal();
            dgReservas.SelectedItem = null;
            NuevoFormulario();
            Util.Toast(this, Loc.T("resEliminada"), true);      // rojo: es un borrado
        }

        private void Cancelar_Click(object sender, RoutedEventArgs e)
        {
            dgReservas.SelectedItem = null;
            NuevoFormulario();      // deja todos los campos limpios y sin errores marcados
        }

        private void IrAloj_Click(object sender, RoutedEventArgs e)
        {
            var w = Window.GetWindow(this) as MainWindow;
            if (w != null) w.Navegar("alojamientos", cmbAloj.SelectedItem as string);
        }
    }
}
