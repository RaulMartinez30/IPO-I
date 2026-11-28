using System.Windows;

namespace BungaloApp
{
    /// <summary>Texto «fantasma» (placeholder) de un TextBox: se ve apagado mientras el campo está vacío.</summary>
    public static class Fantasma
    {
        public static readonly DependencyProperty TextoProperty =
            DependencyProperty.RegisterAttached("Texto", typeof(string), typeof(Fantasma), new PropertyMetadata(null));

        public static string GetTexto(DependencyObject o) { return (string)o.GetValue(TextoProperty); }
        public static void SetTexto(DependencyObject o, string valor) { o.SetValue(TextoProperty, valor); }
    }
}
