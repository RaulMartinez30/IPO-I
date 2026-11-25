using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using System.Xml;

namespace Sesion5Pola
{
    /// <summary>
    /// Lógica de interacción para MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {

        List<Pelicula> listadoPeliculas;

        public MainWindow()
        {
            InitializeComponent();

            // Crear el listado de películas
            listadoPeliculas = new List<Pelicula>();
            // Se cargarán los datos de prueba de un fichero XML
            listadoPeliculas = CargarContenidoXML();
            // Indicar que el origen de datos del ListBox es listadoPeliculas
            lstListaPeliculas.ItemsSource = listadoPeliculas;

            dgPeliculas.ItemsSource = listadoPeliculas;
        }

        private List<Pelicula> CargarContenidoXML()
        {
            List<Pelicula> listado = new List<Pelicula>();
            // Cargar contenido de prueba
            XmlDocument doc = new XmlDocument();
            var fichero = Application.GetResourceStream(new Uri("Datoos/peliculas.xml", UriKind.Relative)); doc.Load(fichero.Stream);
            foreach (XmlNode node in doc.DocumentElement.ChildNodes)
            {
                var nuevaPelicula = new Pelicula("", 0, null, "", 0);
                nuevaPelicula.Titulo = node.Attributes["Titulo"].Value;
                nuevaPelicula.Anio = Convert.ToInt32(node.Attributes["Anio"].Value);
                nuevaPelicula.Duracion = Convert.ToInt32(node.Attributes["Duracion"].Value); nuevaPelicula.Argumento = node.Attributes["Argumento"].Value;
                nuevaPelicula.Caratula = new Uri(node.Attributes["Caratula"].Value, UriKind.Relative); nuevaPelicula.Director = node.Attributes["Director"].Value;
                nuevaPelicula.GeneroPelicula = node.Attributes["Genero"].Value;
                nuevaPelicula.AltaEnVideoteca = Convert.ToDateTime(node.Attributes["AltaEnVideoteca"].Value); nuevaPelicula.Visualizada = Convert.ToBoolean(node.Attributes["Visualizada"].Value); nuevaPelicula.URL_IMDB = new Uri(node.Attributes["URL_IMDB"].Value, UriKind.Absolute); listado.Add(nuevaPelicula);
            }
            return listado;
        }
    }
}
