using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Sesion5Pola
{
    public class Pelicula
    {
        public string Titulo { set; get; }
        public int Anio { set; get; }
        public int Duracion { set; get; }
        public string Argumento { set; get; }
        public Uri Caratula { set; get; }
        public string Director { set; get; }
        public string GeneroPelicula { set; get; }
        public DateTime AltaEnVideoteca { get; set; }
        public bool Visualizada { set; get; }
        public Uri URL_IMDB { set; get; }
        public Pelicula(string titulo, int anio, Uri caratula, string argumento, int duracion)
        {
            Titulo = titulo;
            Anio = anio;
            Caratula = caratula;
            Argumento = argumento;
            Duracion = duracion;
        }
    }
}