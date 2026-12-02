using System;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace BungaloApp
{
    /// <summary>
    /// Caja numérica con flechas ▲▼ y límites. Solo admite cifras, nunca queda fuera de rango
    /// y nunca queda vacía, así que no puede dar error de validación.
    ///
    /// Tipo = "Dinero":     el valor se guarda en euros, pero se muestra y se escribe en la moneda elegida en Ajustes.
    /// Tipo = "Superficie": el valor se guarda en m², pero se muestra y se escribe en m² o ft² según Ajustes.
    /// </summary>
    public partial class NumeroBox : UserControl
    {
        public event EventHandler ValorCambiado;

        public decimal Minimo { get; set; }
        public decimal Maximo { get; set; }
        public decimal Paso { get; set; }
        public int Decimales { get; set; }
        public string Tipo { get; set; }          // "", "Dinero" o "Superficie"

        private decimal valor;                    // valor real (euros / m²)

        /// <summary>La caja de texto interior (sobre ella se marca el borde rojo cuando hay error).</summary>
        public Control ControlInterno { get { return tb; } }

        public NumeroBox()
        {
            Minimo = 0; Maximo = 100000; Paso = 1; Decimales = 2; Tipo = "";
            InitializeComponent();
            Util.Filtrar(tb, Util.PatDecimal);
            tb.Text = Formato(0);

            // Al cambiar la moneda, las medidas o el separador decimal, el mismo valor se vuelve a escribir en la nueva unidad
            Loaded += (s, e) => { AppSettings.IdiomaChanged -= Refrescar; AppSettings.IdiomaChanged += Refrescar; Refrescar(null, EventArgs.Empty); };
            Unloaded += (s, e) => AppSettings.IdiomaChanged -= Refrescar;
        }

        private void Refrescar(object sender, EventArgs e)
        {
            tb.Text = Formato(valor);
        }

        public decimal Valor
        {
            get
            {
                // Si el usuario no ha tocado el campo se devuelve el valor exacto (así convertir de moneda no va acumulando redondeos)
                if (tb.Text == Formato(valor)) return valor;
                decimal v;
                if (Util.TryDecimal(tb.Text, out v)) v = ABase(v); else v = valor;
                return Ajustar(v);
            }
            set
            {
                valor = Ajustar(value);
                tb.Text = Formato(valor);
                if (ValorCambiado != null) ValorCambiado(this, EventArgs.Empty);
            }
        }

        private decimal ABase(decimal mostrado)
        {
            if (Tipo == "Dinero") return Fmt.AEuros(mostrado);
            if (Tipo == "Superficie") return Fmt.DeSup(mostrado);
            return mostrado;
        }

        private decimal Ajustar(decimal v)
        {
            v = Math.Round(v, Tipo == "Dinero" ? 4 : Decimales);
            if (v < Minimo) v = Minimo;
            if (v > Maximo) v = Maximo;
            return v;
        }

        private string Formato(decimal v)
        {
            if (Tipo == "Dinero") return Fmt.Numero(Fmt.AMoneda(v), 2);
            if (Tipo == "Superficie") return Fmt.Numero(Fmt.ASup(v), 0);
            return Fmt.Numero(v, Decimales);
        }

        private void Tb_LostFocus(object sender, RoutedEventArgs e) { Valor = Valor; }

        private void Tb_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Up) { Valor = Valor + Paso; e.Handled = true; }
            else if (e.Key == Key.Down) { Valor = Valor - Paso; e.Handled = true; }
        }

        // El paso (+5 €, +1 m²...) se aplica sobre lo que se ve, en la unidad elegida
        private void Mas_Click(object sender, RoutedEventArgs e) { Valor = Valor + PasoReal(); }
        private void Menos_Click(object sender, RoutedEventArgs e) { Valor = Valor - PasoReal(); }
        private decimal PasoReal()
        {
            if (Tipo == "Dinero") return Fmt.AEuros(Paso);
            if (Tipo == "Superficie") return Fmt.DeSup(Paso);
            return Paso;
        }
    }
}
