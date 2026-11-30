namespace GestionCamping.Modelo;

public enum TipoAlojamiento
{
    Parcela,
    Bungalow
}

/// <summary>Estado "físico" registrado del alojamiento (la ocupación se calcula a partir de las reservas).</summary>
public enum EstadoAlojamiento
{
    Operativo,
    EnReparacion,
    PendienteLimpieza
}

/// <summary>Parcela o bungalow del camping.</summary>
public class Alojamiento
{
    /// <summary>Código único (p. ej. "P-01"). Las reservas y reseñas lo usan como referencia, por eso no se modifica tras el alta.</summary>
    public string Codigo { get; set; } = "";
    public string Nombre { get; set; } = "";
    public TipoAlojamiento Tipo { get; set; }

    /// <summary>Categoría dentro del tipo (p. ej. "Mediana", "Deluxe", "Familiar").</summary>
    public string Categoria { get; set; } = "";

    public double Superficie { get; set; }
    public int Capacidad { get; set; }
    public int? Habitaciones { get; set; }
    public int? Banos { get; set; }

    public decimal PrecioBaja { get; set; }
    public decimal PrecioMedia { get; set; }
    public decimal PrecioAlta { get; set; }

    /// <summary>Estancia mínima en noches (opcional).</summary>
    public int? EstanciaMinima { get; set; }

    /// <summary>Zona del camping en la que se encuentra.</summary>
    public string Zona { get; set; } = "";

    /// <summary>Servicios y equipamiento (tomas de agua, luz, wi-fi, menaje...).</summary>
    public List<string> Servicios { get; set; } = [];

    public string Descripcion { get; set; } = "";
    public EstadoAlojamiento Estado { get; set; }

    /// <summary>
    /// Galería: ficheros de Recursos/Alojamientos (datos de prueba) o rutas absolutas
    /// de fotos añadidas desde el disco en el formulario.
    /// </summary>
    public List<string> Fotos { get; set; } = [];

    public decimal PrecioPara(Temporada temporada) => temporada switch
    {
        Temporada.Alta => PrecioAlta,
        Temporada.Media => PrecioMedia,
        _ => PrecioBaja
    };

    public static string NombreEstado(EstadoAlojamiento estado) => estado switch
    {
        EstadoAlojamiento.EnReparacion => "En reparación",
        EstadoAlojamiento.PendienteLimpieza => "Pendiente de limpieza",
        _ => "Operativo"
    };

    public Alojamiento Copiar()
    {
        var copia = (Alojamiento)MemberwiseClone();
        copia.Servicios = [.. Servicios];
        copia.Fotos = [.. Fotos];
        return copia;
    }

    /// <summary>Copia todos los datos excepto el código, que identifica al alojamiento.</summary>
    public void CopiarDe(Alojamiento otro)
    {
        Nombre = otro.Nombre; Tipo = otro.Tipo; Categoria = otro.Categoria; Zona = otro.Zona;
        Superficie = otro.Superficie; Capacidad = otro.Capacidad; Habitaciones = otro.Habitaciones; Banos = otro.Banos;
        PrecioBaja = otro.PrecioBaja; PrecioMedia = otro.PrecioMedia; PrecioAlta = otro.PrecioAlta;
        EstanciaMinima = otro.EstanciaMinima; Servicios = [.. otro.Servicios]; Descripcion = otro.Descripcion;
        Estado = otro.Estado; Fotos = [.. otro.Fotos];
    }
}
