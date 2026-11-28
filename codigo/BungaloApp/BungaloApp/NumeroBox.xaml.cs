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
    /// </summary>
    public partial class NumeroBox : UserControl
    {
        public event EventHandler ValorCambiado;

        public decimal Minimo { get; set; }
        public decimal Maximo { get; set; }
        public decimal Paso { get; set; }
        public int Decimales { get; set; }

        private decimal valor;

        /// <summary>La caja de texto interior (sobre ella se marca el borde rojo cuando hay error).</summary>
        public Control ControlInterno { get { return tb; } }

        public NumeroBox()
        {
            Minimo = 0; Maximo = 100000; Paso = 1; Decimales = 2;
            InitializeComponent();
            Util.Filtrar(tb, Util.PatDecimal);
            tb.Text = Formato(0);
        }

        public decimal Valor
        {
            get
            {
                decimal v;
                if (!Util.TryDecimal(tb.Text, out v)) v = valor;
                return Ajustar(v);
            }
            set
            {
                valor = Ajustar(value);
                tb.Text = Formato(valor);
                if (ValorCambiado != null) ValorCambiado(this, EventArgs.Empty);
            }
        }

        private decimal Ajustar(decimal v)
        {
            v = Math.Round(v, Decimales);
            if (v < Minimo) v = Minimo;
            if (v > Maximo) v = Maximo;
            return v;
        }

        private string Formato(decimal v)
        {
            return v.ToString(Decimales == 0 ? "0" : "0.##", CultureInfo.CurrentCulture);
        }

        private void Tb_LostFocus(object sender, RoutedEventArgs e) { Valor = Valor; }

        private void Tb_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Up) { Valor = Valor + Paso; e.Handled = true; }
            else if (e.Key == Key.Down) { Valor = Valor - Paso; e.Handled = true; }
        }

        private void Mas_Click(object sender, RoutedEventArgs e) { Valor = Valor + Paso; }
        private void Menos_Click(object sender, RoutedEventArgs e) { Valor = Valor - Paso; }
    }
}
