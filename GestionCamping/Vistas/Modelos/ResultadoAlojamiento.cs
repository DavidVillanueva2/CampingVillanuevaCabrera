using System.Globalization;
using System.Windows.Media;
using GestionCamping.Modelo;
using GestionCamping.Servicios;

namespace GestionCamping.Vistas.Modelos;

public enum Disponibilidad
{
    Disponible,
    PendienteLimpieza, // reservable, pero con aviso
    Ocupado,
    EnReparacion,
    EstanciaMinima
}

/// <summary>
/// Un alojamiento "visto" con los criterios de búsqueda actuales (fechas y ocupantes):
/// disponibilidad, precio de la estancia y textos preparados para la interfaz.
/// </summary>
public class ResultadoAlojamiento
{
    private static readonly CultureInfo Es = new("es-ES");
    private List<ImageSource>? _fotos;

    public Alojamiento Alojamiento { get; }
    public DateTime? Entrada { get; }
    public DateTime? Salida { get; }
    public int Ocupantes { get; }
    public Disponibilidad Disponibilidad { get; }

    /// <summary>Explicación completa del estado (para la ficha y los tooltips).</summary>
    public string Motivo { get; }

    /// <summary>Reserva que se está editando (se ignora al comprobar la disponibilidad).</summary>
    public int? ExcluirReservaId { get; }

    public ResultadoAlojamiento(Alojamiento alojamiento, DateTime? entrada, DateTime? salida, int ocupantes,
                                int? excluirReservaId = null)
    {
        Alojamiento = alojamiento;
        ExcluirReservaId = excluirReservaId;
        Ocupantes = ocupantes;
        bool fechasValidas = entrada is not null && salida is not null && salida > entrada;
        Entrada = fechasValidas ? entrada!.Value.Date : null;
        Salida = fechasValidas ? salida!.Value.Date : null;

        (Disponibilidad, Motivo) = CalcularDisponibilidad();
    }

    private (Disponibilidad, string) CalcularDisponibilidad()
    {
        var a = Alojamiento;
        var desde = Entrada ?? DateTime.Today;
        var hasta = Salida ?? DateTime.Today.AddDays(1);
        string periodo = HayFechas ? "en esas fechas" : "hoy";

        if (a.Estado == EstadoAlojamiento.EnReparacion)
            return (Disponibilidad.EnReparacion, "Fuera de servicio por reparación. No se puede reservar hasta que se marque como operativo.");

        var reserva = ServicioAlojamientos.ReservaQueBloquea(a, desde, hasta, ExcluirReservaId);
        if (reserva is not null)
            return (Disponibilidad.Ocupado,
                $"Reservado {periodo}: del {reserva.Entrada.ToString("d MMM", Es)} al {reserva.Salida.ToString("d MMM", Es)} ({reserva.Cliente}).");

        if (HayFechas && a.EstanciaMinima is int minimo && Noches < minimo)
            return (Disponibilidad.EstanciaMinima,
                $"Este alojamiento exige una estancia mínima de {minimo} noches (has elegido {Noches}).");

        if (a.Estado == EstadoAlojamiento.PendienteLimpieza && desde == DateTime.Today)
            return (Disponibilidad.PendienteLimpieza,
                "Libre, pero pendiente de limpieza. Avisa al equipo de limpieza antes de la entrada.");

        return (Disponibilidad.Disponible, HayFechas ? "Disponible en las fechas seleccionadas." : "Libre hoy.");
    }

    // ───────────────────────── Estado ─────────────────────────

    public bool HayFechas => Entrada is not null;
    public int Noches => HayFechas ? (Salida!.Value - Entrada!.Value).Days : 0;

    /// <summary>Libre para el periodo consultado (o para hoy si no hay fechas válidas).</summary>
    public bool EstaLibre => Disponibilidad is Disponibilidad.Disponible or Disponibilidad.PendienteLimpieza;

    /// <summary>Para reservar hacen falta además unas fechas válidas.</summary>
    public bool SePuedeReservar => EstaLibre && HayFechas;

    public string EstadoRegistrado => Alojamiento.NombreEstado(Alojamiento.Estado);

    public string EstadoTexto => Disponibilidad switch
    {
        Disponibilidad.Disponible => HayFechas ? "Disponible" : "Libre hoy",
        Disponibilidad.PendienteLimpieza => "Pendiente de limpieza",
        Disponibilidad.Ocupado => HayFechas ? "Reservado" : "Ocupado hoy",
        Disponibilidad.EnReparacion => "En reparación",
        Disponibilidad.EstanciaMinima => $"Mínimo {Alojamiento.EstanciaMinima} noches",
        _ => ""
    };

    // ───────────────────────── Textos generales ─────────────────────────

    public string Codigo => Alojamiento.Codigo;
    public string Nombre => Alojamiento.Nombre;
    public string Descripcion => Alojamiento.Descripcion;
    public string Zona => Alojamiento.Zona;
    public List<string> Servicios => Alojamiento.Servicios;
    public bool EsBungalow => Alojamiento.Tipo == TipoAlojamiento.Bungalow;

    /// <summary>Glifo Segoe MDL2: casa para bungalows, chincheta de mapa para parcelas.</summary>
    public string Icono => EsBungalow ? "\uE80F" : "\uE707";

    public string TipoCategoria => $"{Alojamiento.Tipo} · {Alojamiento.Categoria}";

    public string ResumenCorto =>
        $"{Alojamiento.Superficie:0} m² · hasta {Alojamiento.Capacidad} personas · {Alojamiento.Zona}";

    // ───────────────────────── Precio ─────────────────────────

    public decimal? PrecioTotal => HayFechas ? Tarifas.PrecioEstancia(Alojamiento, Entrada!.Value, Salida!.Value) : null;

    /// <summary>Precio destacado en la lista: total de la estancia o precio mínimo por noche.</summary>
    public string PrecioPrincipal => PrecioTotal is decimal total
        ? total.ToString("#,0 €", Es)
        : Alojamiento.PrecioBaja.ToString("#,0 €", Es);

    public string PrecioSecundario => HayFechas
        ? (Noches == 1 ? "1 noche" : $"{Noches} noches")
        : "desde, por noche";

    public string PrecioBajaTexto => Alojamiento.PrecioBaja.ToString("#,0 €", Es);
    public string PrecioMediaTexto => Alojamiento.PrecioMedia.ToString("#,0 €", Es);
    public string PrecioAltaTexto => Alojamiento.PrecioAlta.ToString("#,0 €", Es);

    /// <summary>Temporada de la fecha de entrada (o de hoy), para resaltarla en la tabla de tarifas.</summary>
    public Temporada TemporadaActual => Tarifas.TemporadaDe(Entrada ?? DateTime.Today);
    public bool EsBaja => TemporadaActual == Temporada.Baja;
    public bool EsMedia => TemporadaActual == Temporada.Media;
    public bool EsAlta => TemporadaActual == Temporada.Alta;

    // ───────────────────────── Ficha ─────────────────────────

    public string SuperficieTexto => $"{Alojamiento.Superficie:0} m²";
    public string CapacidadTexto => Alojamiento.Capacidad == 1 ? "1 persona" : $"{Alojamiento.Capacidad} personas";

    public string? HabitacionesTexto => Alojamiento.Habitaciones switch
    {
        null => null,
        1 => "1 habitación",
        int n => $"{n} habitaciones"
    };

    public string? BanosTexto => Alojamiento.Banos switch
    {
        null => null,
        1 => "1 baño",
        int n => $"{n} baños"
    };

    public bool TieneHabitaciones => Alojamiento.Habitaciones is not null;

    public string EstanciaMinimaTexto => Alojamiento.EstanciaMinima is int n
        ? $"Estancia mínima: {n} noches"
        : "Sin estancia mínima";

    public string ResumenEstancia
    {
        get
        {
            if (!HayFechas) return "Elige las fechas de entrada y salida para calcular el precio de la estancia.";
            string personas = Ocupantes == 1 ? "1 persona" : $"{Ocupantes} personas";
            return $"{Entrada!.Value.ToString("ddd d MMM", Es)} → {Salida!.Value.ToString("ddd d MMM yyyy", Es)} · " +
                   $"{PrecioSecundario} · {personas}";
        }
    }

    public string? ProximaReservaTexto
    {
        get
        {
            // Si está ocupado, el motivo ya indica la reserva que lo bloquea
            if (Disponibilidad == Disponibilidad.Ocupado) return null;
            var reserva = ServicioAlojamientos.ProximaReserva(Alojamiento, Salida ?? DateTime.Today, ExcluirReservaId);
            return reserva is null
                ? null
                : $"Siguiente reserva: {reserva.Entrada.ToString("d MMM", Es)} – {reserva.Salida.ToString("d MMM", Es)} · {reserva.Cliente}";
        }
    }

    // ───────────────────────── Fotos ─────────────────────────

    /// <summary>Fotos existentes de la galería (las que falten se ignoran).</summary>
    public List<ImageSource> Fotos => _fotos ??= Alojamiento.Fotos
        .Select(CargarFoto)
        .OfType<ImageSource>()
        .ToList();

    /// <summary>Una foto puede ser un recurso del proyecto (datos de prueba) o un fichero añadido desde el disco.</summary>
    public static ImageSource? CargarFoto(string foto) =>
        System.IO.Path.IsPathRooted(foto) ? Imagenes.CargarFichero(foto, 1200) : Imagenes.Cargar("Alojamientos", foto);

    public ImageSource? Miniatura => Fotos.FirstOrDefault();
    public bool TieneFotos => Fotos.Count > 0;

    /// <summary>Texto que leen los lectores de pantalla al recorrer la lista.</summary>
    public override string ToString() => $"{Codigo} {Nombre}, {EstadoTexto}, {PrecioPrincipal}";
}
