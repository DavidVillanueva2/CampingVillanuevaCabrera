namespace GestionCamping.Modelo;

public enum EstadoReserva
{
    Confirmada,
    Cancelada
}

/// <summary>Reserva de una parcela o bungalow.</summary>
public class Reserva
{
    public int Id { get; set; }
    public string CodigoAlojamiento { get; set; } = "";

    // Titular
    public string Cliente { get; set; } = "";
    public string Telefono { get; set; } = "";
    public string? Telefono2 { get; set; }
    public string? Email { get; set; }

    // Estancia
    public DateTime Entrada { get; set; }
    public DateTime Salida { get; set; }
    public int Adultos { get; set; } = 1;
    public int Ninos { get; set; }
    public string? HoraLlegada { get; set; }
    public string? HoraSalida { get; set; }

    // Solicitudes especiales (cuna, movilidad reducida, mascota...) y observaciones libres
    public List<string> Solicitudes { get; set; } = [];
    public string? Observaciones { get; set; }

    // Pago
    public string MetodoPago { get; set; } = "Pago en recepción";
    public bool SenalPagada { get; set; }
    public decimal Importe { get; set; }

    public EstadoReserva Estado { get; set; } = EstadoReserva.Confirmada;
    public DateTime FechaCreacion { get; set; } = DateTime.Now;

    public int Ocupantes => Adultos + Ninos;
    public int Noches => (Salida.Date - Entrada.Date).Days;

    /// <summary>¿Se solapa con el intervalo [entrada, salida)? El día de salida queda libre para otra entrada.</summary>
    public bool SeSolapaCon(DateTime entrada, DateTime salida) =>
        Entrada.Date < salida.Date && entrada.Date < Salida.Date;

    public Reserva Copiar()
    {
        var copia = (Reserva)MemberwiseClone();
        copia.Solicitudes = [.. Solicitudes];
        return copia;
    }

    /// <summary>Copia todos los datos de otra reserva (para guardar una edición).</summary>
    public void CopiarDe(Reserva otra)
    {
        CodigoAlojamiento = otra.CodigoAlojamiento;
        Cliente = otra.Cliente; Telefono = otra.Telefono; Telefono2 = otra.Telefono2; Email = otra.Email;
        Entrada = otra.Entrada; Salida = otra.Salida; Adultos = otra.Adultos; Ninos = otra.Ninos;
        HoraLlegada = otra.HoraLlegada; HoraSalida = otra.HoraSalida;
        Solicitudes = [.. otra.Solicitudes]; Observaciones = otra.Observaciones;
        MetodoPago = otra.MetodoPago; SenalPagada = otra.SenalPagada; Importe = otra.Importe;
        Estado = otra.Estado;
    }
}
