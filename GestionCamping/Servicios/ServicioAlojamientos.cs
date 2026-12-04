using System.Globalization;
using System.Windows;
using System.Xml.Linq;
using GestionCamping.Modelo;

namespace GestionCamping.Servicios;

/// <summary>
/// Acceso a los alojamientos y reservas de prueba (sin persistencia).
/// Los alojamientos se leen de Datos/alojamientos.xml. Las reservas de prueba se generan
/// a partir de la fecha actual para que la demostración siempre muestre ocupación realista.
/// </summary>
public static class ServicioAlojamientos
{
    public static List<Alojamiento> Alojamientos { get; } = CargarAlojamientos();
    public static List<Reserva> Reservas { get; } = GenerarReservasDePrueba();

    public static IEnumerable<string> Zonas =>
        Alojamientos.Select(a => a.Zona).Distinct().Order();

    public static IEnumerable<string> Categorias(TipoAlojamiento? tipo) =>
        Alojamientos.Where(a => tipo is null || a.Tipo == tipo)
                    .Select(a => a.Categoria).Distinct();

    public static Alojamiento? BuscarAlojamiento(string codigo) =>
        Alojamientos.FirstOrDefault(a => a.Codigo == codigo);

    /// <summary>Servicios que se ofrecen en el formulario según el tipo (más los que ya usen los datos).</summary>
    public static IEnumerable<string> ServiciosPosibles(TipoAlojamiento tipo)
    {
        string[] basicos = tipo == TipoAlojamiento.Parcela
            ? ["Electricidad", "Toma de agua", "Desagüe", "Vaciado de aguas grises", "Zona de sombra",
               "Delimitada por setos", "Baño privado", "Admite mascotas", "Wi-Fi", "Accesible"]
            : ["Aire acondicionado", "Calefacción", "Menaje completo", "Microondas", "Lavavajillas",
               "Ropa de cama y toallas", "Terraza", "Barbacoa", "Cuna disponible", "Baño adaptado",
               "Zona de sombra", "Admite mascotas", "Wi-Fi", "Accesible"];
        var usados = Alojamientos.Where(a => a.Tipo == tipo).SelectMany(a => a.Servicios);
        return basicos.Concat(usados).Distinct();
    }

    /// <summary>Siguiente código libre para un tipo: P-08, B-06...</summary>
    public static string SiguienteCodigo(TipoAlojamiento tipo)
    {
        string prefijo = tipo == TipoAlojamiento.Parcela ? "P-" : "B-";
        int mayor = Alojamientos.Where(a => a.Codigo.StartsWith(prefijo))
            .Select(a => int.TryParse(a.Codigo[prefijo.Length..], out int n) ? n : 0)
            .DefaultIfEmpty(0).Max();
        return $"{prefijo}{mayor + 1:00}";
    }

    /// <summary>Reservas confirmadas que aún no han terminado (impiden eliminar el alojamiento).</summary>
    public static List<Reserva> ReservasPendientes(Alojamiento alojamiento) =>
        ReservasActivasDe(alojamiento, null)
            .Where(r => r.Salida.Date >= DateTime.Today)
            .OrderBy(r => r.Entrada)
            .ToList();

    private static IEnumerable<Reserva> ReservasActivasDe(Alojamiento alojamiento, int? excluirId) =>
        Reservas.Where(r => r.CodigoAlojamiento == alojamiento.Codigo
                            && r.Estado == EstadoReserva.Confirmada
                            && r.Id != excluirId);

    /// <summary>
    /// Reserva que impide ocupar el alojamiento en esas fechas (null si no hay).
    /// <paramref name="excluirId"/> permite ignorar la propia reserva al editarla.
    /// </summary>
    public static Reserva? ReservaQueBloquea(Alojamiento alojamiento, DateTime entrada, DateTime salida, int? excluirId = null) =>
        ReservasActivasDe(alojamiento, excluirId)
            .Where(r => r.SeSolapaCon(entrada, salida))
            .OrderBy(r => r.Entrada)
            .FirstOrDefault();

    /// <summary>Primera reserva que empieza en una fecha o después (para informar al gestor).</summary>
    public static Reserva? ProximaReserva(Alojamiento alojamiento, DateTime desde, int? excluirId = null) =>
        ReservasActivasDe(alojamiento, excluirId)
            .Where(r => r.Entrada.Date >= desde.Date)
            .OrderBy(r => r.Entrada)
            .FirstOrDefault();

    // ───────────────────────── Altas, modificaciones y bajas ─────────────────────────

    public static void CrearReserva(Reserva reserva)
    {
        reserva.Id = Reservas.Count == 0 ? 1 : Reservas.Max(r => r.Id) + 1;
        reserva.FechaCreacion = DateTime.Now;
        Reservas.Add(reserva);
    }

    public static void ModificarReserva(Reserva original, Reserva cambios) => original.CopiarDe(cambios);

    public static void CancelarReserva(Reserva reserva) => reserva.Estado = EstadoReserva.Cancelada;

    public static void RecuperarReserva(Reserva reserva) => reserva.Estado = EstadoReserva.Confirmada;

    public static void CrearAlojamiento(Alojamiento alojamiento) => Alojamientos.Add(alojamiento);

    public static void ModificarAlojamiento(Alojamiento original, Alojamiento cambios) => original.CopiarDe(cambios);

    public static void CambiarEstado(Alojamiento alojamiento, EstadoAlojamiento estado) => alojamiento.Estado = estado;

    /// <summary>Elimina el alojamiento. Devuelve su posición para poder deshacerlo.</summary>
    public static int EliminarAlojamiento(Alojamiento alojamiento)
    {
        int posicion = Alojamientos.IndexOf(alojamiento);
        Alojamientos.Remove(alojamiento);
        return posicion;
    }

    public static void DeshacerEliminarAlojamiento(Alojamiento alojamiento, int posicion) =>
        Alojamientos.Insert(Math.Clamp(posicion, 0, Alojamientos.Count), alojamiento);

    // ───────────────────────── Carga de datos ─────────────────────────

    private static List<Alojamiento> CargarAlojamientos()
    {
        var recurso = Application.GetResourceStream(
            new Uri("pack://application:,,,/Datos/alojamientos.xml", UriKind.Absolute));
        if (recurso is null) return [];

        using var flujo = recurso.Stream;
        var documento = XDocument.Load(flujo);

        return documento.Root!.Elements("alojamiento").Select(e => new Alojamiento
        {
            Codigo = (string?)e.Attribute("codigo") ?? "",
            Nombre = (string?)e.Attribute("nombre") ?? "",
            Tipo = Enum.Parse<TipoAlojamiento>((string?)e.Attribute("tipo") ?? "Parcela"),
            Categoria = (string?)e.Attribute("categoria") ?? "",
            Superficie = Numero(e, "superficie") ?? 0,
            Capacidad = (int)(Numero(e, "capacidad") ?? 1),
            Habitaciones = (int?)Numero(e, "habitaciones"),
            Banos = (int?)Numero(e, "banos"),
            PrecioBaja = (decimal)(Numero(e, "precioBaja") ?? 0),
            PrecioMedia = (decimal)(Numero(e, "precioMedia") ?? 0),
            PrecioAlta = (decimal)(Numero(e, "precioAlta") ?? 0),
            EstanciaMinima = (int?)Numero(e, "estanciaMinima"),
            Zona = (string?)e.Attribute("zona") ?? "",
            Estado = Enum.TryParse<EstadoAlojamiento>((string?)e.Attribute("estado"), out var estado)
                ? estado : EstadoAlojamiento.Operativo,
            Servicios = e.Elements("servicio").Select(s => s.Value.Trim()).ToList(),
            Descripcion = ((string?)e.Element("descripcion") ?? "").Trim(),
            Fotos = e.Elements("foto").Select(f => f.Value.Trim()).ToList()
        }).ToList();
    }

    private static double? Numero(XElement e, string atributo) =>
        double.TryParse((string?)e.Attribute(atributo), NumberStyles.Number, CultureInfo.InvariantCulture, out var valor)
            ? valor : null;

    private static List<Reserva> GenerarReservasDePrueba()
    {
        var hoy = DateTime.Today;
        int id = 1;
        Reserva R(string codigo, string cliente, string telefono, string? email, int desde, int hasta,
                  int adultos, int ninos, string metodo, bool senal, params string[] solicitudes)
        {
            var reserva = new Reserva
            {
                Id = id++, CodigoAlojamiento = codigo, Cliente = cliente, Telefono = telefono, Email = email,
                Entrada = hoy.AddDays(desde), Salida = hoy.AddDays(hasta), Adultos = adultos, Ninos = ninos,
                HoraLlegada = "17:00", MetodoPago = metodo, SenalPagada = senal,
                Solicitudes = [.. solicitudes], FechaCreacion = hoy.AddDays(desde - 20)
            };
            var alojamiento = Alojamientos.First(a => a.Codigo == codigo);
            reserva.Importe = Tarifas.PrecioEstancia(alojamiento, reserva.Entrada, reserva.Salida);
            return reserva;
        }

        return
        [
            R("B-02", "Familia García López", "612 345 678", "mgarcia@correo.es", -1, 3, 2, 2, "Tarjeta (TPV)", true, "Cuna"),
            R("P-03", "Marta Sánchez Gil", "655 112 233", null, 0, 5, 2, 1, "Pago en recepción", false, "Mascota"),
            R("P-05", "Jorge Navarro Ruiz", "699 876 543", "jnavarro@correo.es", 2, 9, 3, 2, "Transferencia bancaria", true),
            R("B-01", "Lucía Fernández Mora", "622 998 877", "lucia.fm@correo.es", 1, 4, 2, 0, "Tarjeta (TPV)", true),
            R("B-04", "Grupo Senderista Ávila", "920 123 456", "info@senderistasavila.es", 10, 14, 6, 0, "Transferencia bancaria", true),
            R("P-01", "Carlos Romero Díaz", "633 445 566", null, 20, 27, 2, 0, "Pago en recepción", false),
            R("B-05", "Ana y Luis Ortega", "644 778 899", "ortega.al@correo.es", 6, 8, 2, 0, "Tarjeta (TPV)", false, "Movilidad reducida"),
            R("P-02", "Sofía Martín Vega", "611 223 344", null, -6, -2, 2, 1, "Pago en recepción", true),
        ];
    }
}
