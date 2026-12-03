using System;
using System.Linq;

namespace BungaloApp
{
    public class Reserva
    {
        public int Id { get; set; }
        public string Cliente { get; set; }
        public string Dni { get; set; }
        public string Telefono { get; set; }
        public string Email { get; set; }
        public bool Vehiculo { get; set; }
        public string Matricula { get; set; }
        public bool Mascota { get; set; }
        public string Alojamiento { get; set; }
        public int Adultos { get; set; }
        public int Ninos { get; set; }
        public int Bebes { get; set; }
        public DateTime FechaEntrada { get; set; }
        public DateTime FechaSalida { get; set; }
        public string HoraEntrada { get; set; }
        public string HoraSalida { get; set; }
        public decimal Precio { get; set; }
        public string Estado { get; set; }          // Confirmada, Pendiente, Eliminada, Cancelada
        public string Solicitudes { get; set; }

        public string IdCliente { get { return Id + " - " + Cliente; } }
        public int Noches { get { return Math.Max(1, (FechaSalida.Date - FechaEntrada.Date).Days); } }
        public string PrecioTotalTxt { get { return Fmt.Dinero(Precio); } }
        public string PrecioNocheTxt { get { return Fmt.Dinero(Precio / Noches); } }
        public string FechaEntradaTxt { get { return Fmt.Fecha(FechaEntrada, true); } }
        public string Aviso { get { return Estado == "Eliminada" ? Loc.Translate("(Desaparece en 2 días)") : ""; } }
        public string EstadoLoc { get { return Loc.Translate(Estado); } }
    }

    public class Alojamiento
    {
        public string Nombre { get; set; }
        public string Tipo { get; set; }            // Bungalow, Cabaña, Parcela
        public string Estado { get; set; }          // Disponible, Ocupado, En Mantenimiento, Esp. Limpieza
        public bool Limpio { get; set; }
        public int CapacidadMax { get; set; }
        /// <summary>Solo informativo: personas de las reservas confirmadas de este alojamiento que están en vigor hoy.</summary>
        public int PersonasAlojadas
        {
            get
            {
                DateTime hoy = DateTime.Today;
                return DataStore.Reservas
                    .Where(r => r.Alojamiento == Nombre && r.Estado == "Confirmada" && r.FechaEntrada.Date <= hoy && hoy < r.FechaSalida.Date)
                    .Sum(r => r.Adultos + r.Ninos + r.Bebes);
            }
        }
        // Tarifa por noche según la temporada (el enunciado pide tarifas distintas en temporada baja, media y alta)
        public decimal PrecioBaja { get; set; }
        public decimal PrecioMedia { get; set; }
        public decimal PrecioAlta { get; set; }
        public decimal PrecioNoche { get { return PrecioBaja; } set { PrecioBaja = value; } }   // compatibilidad: tarifa base

        public decimal PrecioPara(string temporada)
        {
            switch (temporada)
            {
                case "Alta": return PrecioAlta;
                case "Media": return PrecioMedia;
                default: return PrecioBaja;
            }
        }
        public int Tamano { get; set; }
        public string Temporada { get; set; }       // Alta, Media, Baja
        public string Ubicacion { get; set; }
        public string Descripcion { get; set; }
        public string Notas { get; set; }
        public bool Wifi { get; set; }
        public bool Aire { get; set; }
        public bool Lavadora { get; set; }
        public bool Tv { get; set; }
        public bool Mascotas { get; set; }
        public double Lat { get; set; }             // latitud  (0 = sin ubicar)
        public double Lng { get; set; }             // longitud (0 = sin ubicar)
        public System.Collections.Generic.List<string> Fotos { get; set; } = new System.Collections.Generic.List<string>();   // galería (rutas de archivo)

        public string TipoLoc { get { return Loc.Translate(Tipo); } }
        public string EstadoLoc { get { return Loc.Translate(Estado); } }

        public string EquipamientoTxt
        {
            get
            {
                var l = new System.Collections.Generic.List<string>();
                if (Wifi) l.Add(Loc.Translate("Wi-Fi"));
                if (Aire) l.Add(Loc.Translate("A/C"));
                if (Lavadora) l.Add(Loc.Translate("Lavadora"));
                if (Tv) l.Add(Loc.Translate("TV"));
                if (Mascotas) l.Add(Loc.Translate("Admite mascotas"));
                return l.Count == 0 ? Loc.Translate("Sin equipamiento") : string.Join(" · ", l);
            }
        }
    }

    public class Actividad
    {
        public DateTime Fecha { get; set; }
        public string Hora { get; set; }            // "10:00"
        public string HoraFin { get; set; }
        public string Nombre { get; set; }
        public string Monitor { get; set; }
        public int Inscritos { get; set; }
        public int InscAdultos { get; set; }
        public int InscNinos { get; set; }
        public int InscBebes { get; set; }
        public int CupoMin { get; set; }
        public int CupoMax { get; set; }
        public string Ubicacion { get; set; }
        public bool DestAdultos { get; set; }
        public bool DestNinos { get; set; }
        public bool DestBebes { get; set; }
        public decimal PrecioHora { get; set; }
        public decimal PrecioMes { get; set; }
        public string Consideraciones { get; set; }
        public string Material { get; set; }
        public string Descripcion { get; set; }

        public bool SinMonitor { get { return string.IsNullOrWhiteSpace(Monitor) || Monitor == "Sin asignar"; } }
        public string FechaTxt { get { return Fmt.Fecha(Fecha, true); } }
        public string HoraTxt { get { return Fmt.Hora(Hora); } }
        public string DiaHora { get { return Fmt.Fecha(Fecha) + " " + Fmt.Hora(Hora); } }

        /// <summary>Identifica una actividad (no tiene Id): se usa para llegar a ella desde el panel de control.</summary>
        public static string Clave(Actividad a) { return a.Fecha.ToString("yyyyMMdd") + "|" + a.Hora + "|" + a.Nombre; }
        public string MonitorTxt { get { return SinMonitor ? "(" + Loc.Translate("Sin asignar") + ")" : "(" + Monitor + ")"; } }
        public string MonitorLoc { get { return SinMonitor ? Loc.Translate("Sin asignar") : Monitor; } }
        public string NombreLoc { get { return Loc.Translate(Nombre); } }
        public string Plazas { get { return Inscritos + "/" + CupoMax + (Inscritos >= CupoMax ? " " + Loc.Translate("(Lleno)") : ""); } }

        public string EstadoAyuda
        {
            get
            {
                if (SinMonitor) return Loc.Translate("Sin monitor asignado");
                if (Inscritos < CupoMin) return Loc.Translate("Faltan inscritos para alcanzar el cupo mínimo");
                if (Inscritos >= CupoMax) return Loc.Translate("Actividad completa: no quedan plazas");
                return Loc.Translate("Actividad lista: monitor asignado y cupo cubierto");
            }
        }

        public string EstadoIcono
        {
            get
            {
                if (SinMonitor || Inscritos < CupoMin) return "!";
                if (Inscritos >= CupoMax) return "✖";
                return "✔";
            }
        }
        public string EstadoColor
        {
            get
            {
                if (SinMonitor || Inscritos < CupoMin) return Paleta.Aviso;
                if (Inscritos >= CupoMax) return Paleta.Malo;
                return Paleta.Ok;
            }
        }
    }

    public class Empleado
    {
        public int Id { get; set; }
        public string Nombre { get; set; }
        public string Apellidos { get; set; }
        public string Telefono { get; set; }
        public string Email { get; set; }
        public string Idiomas { get; set; }         // "ES / EN"
        public string Especialidad { get; set; }
        public string Estado { get; set; }          // Activo / Baja
        public string Formacion { get; set; }
        public string FotoPath { get; set; }        // ruta de archivo opcional
        public string Disponibilidad { get; set; } = "LMXJVSD";   // días disponibles: L M X J V S D

        public string NombreCompleto { get { return Nombre + " " + Apellidos; } }
        public string Contacto { get { return Telefono + "\n" + Email; } }
        public string EstadoTxt
        {
            get
            {
                // con modo daltónico se usa ✔ / ✖ en lugar del mismo círculo en dos colores
                string simbolo = Paleta.Simbolos ? (Estado == "Activo" ? "✔ " : "✖ ") : "● ";
                return simbolo + Loc.TranslateEmp(Estado);
            }
        }
        public string EspecialidadLoc { get { return Loc.Translate(Especialidad); } }
        public string EstadoColor { get { return Estado == "Activo" ? Paleta.Ok : Paleta.Malo; } }
        public string Iniciales
        {
            get
            {
                string a = string.IsNullOrEmpty(Nombre) ? "" : Nombre.Substring(0, 1);
                string b = string.IsNullOrEmpty(Apellidos) ? "" : Apellidos.Substring(0, 1);
                return (a + b).ToUpper();
            }
        }
    }
}
