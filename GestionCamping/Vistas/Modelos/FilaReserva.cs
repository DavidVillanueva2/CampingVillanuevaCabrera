using System.Globalization;
using GestionCamping.Modelo;
using GestionCamping.Servicios;

namespace GestionCamping.Vistas.Modelos;

public enum SituacionReserva
{
    LlegaHoy,
    EnCurso,
    SaleHoy,
    Proxima,
    Finalizada,
    Cancelada
}

/// <summary>Una reserva preparada para mostrarse en el listado (boceto 6).</summary>
public class FilaReserva(Reserva reserva)
{
    private static readonly CultureInfo Es = new("es-ES");

    public Reserva Reserva { get; } = reserva;
    public Alojamiento? Alojamiento { get; } = ServicioAlojamientos.BuscarAlojamiento(reserva.CodigoAlojamiento);

    public SituacionReserva Situacion
    {
        get
        {
            var hoy = DateTime.Today;
            if (Reserva.Estado == EstadoReserva.Cancelada) return SituacionReserva.Cancelada;
            if (Reserva.Salida.Date < hoy) return SituacionReserva.Finalizada;
            if (Reserva.Entrada.Date == hoy) return SituacionReserva.LlegaHoy;
            if (Reserva.Salida.Date == hoy) return SituacionReserva.SaleHoy;
            if (Reserva.Entrada.Date < hoy) return SituacionReserva.EnCurso;
            return SituacionReserva.Proxima;
        }
    }

    public string SituacionTexto => Situacion switch
    {
        SituacionReserva.LlegaHoy => "Llega hoy",
        SituacionReserva.EnCurso => "En curso",
        SituacionReserva.SaleHoy => "Sale hoy",
        SituacionReserva.Proxima => DiasHastaEntrada == 1 ? "Mañana" : $"En {DiasHastaEntrada} días",
        SituacionReserva.Finalizada => "Finalizada",
        _ => "Cancelada"
    };

    private int DiasHastaEntrada => (Reserva.Entrada.Date - DateTime.Today).Days;

    /// <summary>Activa = no cancelada ni finalizada.</summary>
    public bool EsActiva => Situacion is not (SituacionReserva.Finalizada or SituacionReserva.Cancelada);

    public bool PuedeEditar => EsActiva;
    public bool PuedeCancelar => EsActiva;
    public bool PuedeRecuperar => Situacion == SituacionReserva.Cancelada && Reserva.Salida.Date > DateTime.Today;

    // Columnas
    public int Id => Reserva.Id;
    public string Numero => $"#{Reserva.Id:000}";
    public string Cliente => Reserva.Cliente;
    public string Telefono => Reserva.Telefono;
    public string NombreAlojamiento => Alojamiento?.Nombre ?? Reserva.CodigoAlojamiento;
    public string CodigoAlojamiento => Reserva.CodigoAlojamiento;
    public string TipoAlojamiento => Alojamiento is null ? "" : $"{Alojamiento.Tipo} · {Alojamiento.Categoria}";
    public DateTime Entrada => Reserva.Entrada;
    public DateTime Salida => Reserva.Salida;
    public string EntradaTexto => Reserva.Entrada.ToString("ddd d MMM", Es);
    public string SalidaTexto => Reserva.Salida.ToString("ddd d MMM", Es);
    public string HoraLlegadaTexto => Reserva.HoraLlegada is null ? "" : $"hacia las {Reserva.HoraLlegada}";
    public int Noches => Reserva.Noches;

    public string EstanciaDetalle =>
        (Reserva.Noches == 1 ? "1 noche" : $"{Reserva.Noches} noches") +
        (Reserva.HoraLlegada is null ? "" : $" · llega {Reserva.HoraLlegada}");
    public int Ocupantes => Reserva.Ocupantes;

    public string OcupantesTexto =>
        Reserva.Ninos == 0 ? $"{Reserva.Adultos}" : $"{Reserva.Adultos} + {Reserva.Ninos}";

    public string OcupantesTooltip =>
        $"{Reserva.Adultos} {(Reserva.Adultos == 1 ? "adulto" : "adultos")}" +
        (Reserva.Ninos > 0 ? $" y {Reserva.Ninos} {(Reserva.Ninos == 1 ? "niño" : "niños")}" : "");

    public decimal Importe => Reserva.Importe;
    public string ImporteTexto => Reserva.Importe.ToString("#,0.## €", Es);
    public string PagoTexto => Reserva.SenalPagada ? "Señal pagada" : "Señal pendiente";
    public bool SenalPagada => Reserva.SenalPagada;

    public bool TieneSolicitudes => Reserva.Solicitudes.Count > 0 || !string.IsNullOrWhiteSpace(Reserva.Observaciones);

    public string SolicitudesTexto
    {
        get
        {
            var partes = new List<string>(Reserva.Solicitudes);
            if (!string.IsNullOrWhiteSpace(Reserva.Observaciones)) partes.Add(Reserva.Observaciones!);
            return string.Join(" · ", partes);
        }
    }

    /// <summary>Texto para la búsqueda libre (sin distinguir mayúsculas ni tildes).</summary>
    public bool Coincide(string busqueda)
    {
        if (string.IsNullOrWhiteSpace(busqueda)) return true;
        var comparador = CultureInfo.InvariantCulture.CompareInfo;
        var opciones = CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace;
        string telefonoSinEspacios = Reserva.Telefono.Replace(" ", "");
        string[] campos = [Cliente, Reserva.Telefono, telefonoSinEspacios, NombreAlojamiento, CodigoAlojamiento,
                           Numero, Reserva.Id.ToString(), Reserva.Email ?? ""];
        return busqueda.Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .All(palabra => campos.Any(c => comparador.IndexOf(c, palabra, opciones) >= 0));
    }

    public override string ToString() => $"Reserva {Numero}, {Cliente}, {NombreAlojamiento}, {SituacionTexto}";
}
