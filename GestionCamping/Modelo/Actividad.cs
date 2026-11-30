namespace GestionCamping.Modelo;

public enum Destinatarios
{
    Todos,
    Adultos,
    Ninos
}

/// <summary>Actividad o evento organizado en el camping (boceto 7).</summary>
public class Actividad
{
    public int Id { get; set; }
    public string Nombre { get; set; } = "";
    public string Descripcion { get; set; } = "";
    public Destinatarios Destinatarios { get; set; } = Destinatarios.Todos;

    /// <summary>Zona del camping donde se desarrolla.</summary>
    public string Area { get; set; } = "";
    public string Materiales { get; set; } = "";

    // Programación
    public DateTime Inicio { get; set; }
    public DateTime Fin { get; set; }
    public List<DayOfWeek> Dias { get; set; } = [];
    public TimeSpan HoraInicio { get; set; }
    public TimeSpan HoraFin { get; set; }

    // Plazas
    public int CupoMinimo { get; set; } = 1;
    public int CupoMaximo { get; set; } = 10;
    public int Inscritos { get; set; }

    // Precio (null = no se ofrece esa modalidad; 0 = gratuita)
    public decimal? PrecioHora { get; set; }
    public decimal? PrecioMes { get; set; }

    public List<int> MonitorIds { get; set; } = [];

    public bool EsGratuita => (PrecioHora ?? 0) == 0 && (PrecioMes ?? 0) == 0;
    public double DuracionHoras => (HoraFin - HoraInicio).TotalHours;

    /// <summary>¿Se celebra algún día entre esas fechas?</summary>
    public bool SeCelebraEntre(DateTime desde, DateTime hasta)
    {
        for (var dia = desde.Date; dia <= hasta.Date; dia = dia.AddDays(1))
            if (dia >= Inicio.Date && dia <= Fin.Date && Dias.Contains(dia.DayOfWeek))
                return true;
        return false;
    }

    public Actividad Copiar()
    {
        var copia = (Actividad)MemberwiseClone();
        copia.Dias = [.. Dias];
        copia.MonitorIds = [.. MonitorIds];
        return copia;
    }

    public void CopiarDe(Actividad otra)
    {
        Nombre = otra.Nombre; Descripcion = otra.Descripcion; Destinatarios = otra.Destinatarios;
        Area = otra.Area; Materiales = otra.Materiales; Inicio = otra.Inicio; Fin = otra.Fin;
        Dias = [.. otra.Dias]; HoraInicio = otra.HoraInicio; HoraFin = otra.HoraFin;
        CupoMinimo = otra.CupoMinimo; CupoMaximo = otra.CupoMaximo; Inscritos = otra.Inscritos;
        PrecioHora = otra.PrecioHora; PrecioMes = otra.PrecioMes; MonitorIds = [.. otra.MonitorIds];
    }
}
