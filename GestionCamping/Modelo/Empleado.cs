namespace GestionCamping.Modelo;

/// <summary>Franja del día en la que puede trabajar un monitor.</summary>
public enum Turno
{
    TodoElDia,
    Manana,
    Tarde
}

/// <summary>Guía o monitor contratado para la temporada (boceto 9: alta de empleado).</summary>
public class Empleado
{
    /// <summary>Hora que separa el turno de mañana del de tarde.</summary>
    public static readonly TimeSpan FinTurnoManana = new(15, 0, 0);

    private static readonly Dictionary<DayOfWeek, string> NombresDias = new()
    {
        [DayOfWeek.Monday] = "lunes", [DayOfWeek.Tuesday] = "martes", [DayOfWeek.Wednesday] = "miércoles",
        [DayOfWeek.Thursday] = "jueves", [DayOfWeek.Friday] = "viernes", [DayOfWeek.Saturday] = "sábados",
        [DayOfWeek.Sunday] = "domingos"
    };

    private static readonly DayOfWeek[] OrdenSemana =
        [DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday, DayOfWeek.Saturday, DayOfWeek.Sunday];

    public int Id { get; set; }
    public string Nombre { get; set; } = "";
    public string Apellidos { get; set; } = "";
    public string Puesto { get; set; } = "Monitor";

    public string Telefono { get; set; } = "";
    public string? Telefono2 { get; set; }
    public string Email { get; set; } = "";
    public string? Email2 { get; set; }

    public List<string> Idiomas { get; set; } = [];
    public string Formacion { get; set; } = "";

    // ── Disponibilidad (estructurada para poder comprobarla al asignar actividades)

    /// <summary>Días de la semana en los que no puede trabajar.</summary>
    public List<DayOfWeek> DiasNoDisponible { get; set; } = [];

    /// <summary>Turno en el que puede trabajar los días que sí está disponible.</summary>
    public Turno Turno { get; set; } = Turno.TodoElDia;

    /// <summary>Otras observaciones sobre su disponibilidad (texto libre, no se comprueba).</summary>
    public string Restricciones { get; set; } = "";

    /// <summary>Ruta de la foto: fichero del disco elegido por el usuario o recurso de Recursos/Fotos.</summary>
    public string? Foto { get; set; }

    public DateTime FechaAlta { get; set; } = DateTime.Today;

    public string NombreCompleto => $"{Nombre} {Apellidos}".Trim();

    public string Iniciales =>
        ((Nombre.Length > 0 ? Nombre[..1] : "") + (Apellidos.Length > 0 ? Apellidos[..1] : "")).ToUpperInvariant();

    public bool TieneRestricciones => DiasNoDisponible.Count > 0 || Turno != Turno.TodoElDia;

    /// <summary>Resumen legible de la disponibilidad, p. ej. «No disponible los lunes · Solo turno de mañana (hasta las 15:00)».</summary>
    public string ResumenDisponibilidad
    {
        get
        {
            var partes = new List<string>();
            if (DiasNoDisponible.Count > 0) partes.Add($"No disponible los {ListaDias(DiasNoDisponible)}");
            if (Turno == Turno.Manana) partes.Add($"Solo turno de mañana (hasta las {FinTurnoManana:hh\\:mm})");
            if (Turno == Turno.Tarde) partes.Add($"Solo turno de tarde (desde las {FinTurnoManana:hh\\:mm})");
            return partes.Count == 0 ? "Disponible todos los días, mañana y tarde" : string.Join(" · ", partes);
        }
    }

    /// <summary>
    /// Motivo por el que no podría impartir la actividad según su disponibilidad (null si puede).
    /// Se usa para avisar al asignarlo, sin impedirlo.
    /// </summary>
    public string? ConflictoCon(Actividad actividad)
    {
        var motivos = new List<string>();
        var dias = actividad.Dias.Intersect(DiasNoDisponible).ToList();
        if (dias.Count > 0) motivos.Add($"no está disponible los {ListaDias(dias)}");
        if (Turno == Turno.Manana && actividad.HoraFin > FinTurnoManana)
            motivos.Add($"solo trabaja por la mañana (hasta las {FinTurnoManana:hh\\:mm})");
        if (Turno == Turno.Tarde && actividad.HoraInicio < FinTurnoManana)
            motivos.Add($"solo trabaja por la tarde (desde las {FinTurnoManana:hh\\:mm})");
        return motivos.Count == 0 ? null : string.Join(" y ", motivos);
    }

    private static string ListaDias(IEnumerable<DayOfWeek> dias)
    {
        var nombres = OrdenSemana.Where(dias.Contains).Select(d => NombresDias[d]).ToList();
        return nombres.Count <= 1 ? string.Join("", nombres) : $"{string.Join(", ", nombres[..^1])} y {nombres[^1]}";
    }

    public Empleado Copiar()
    {
        var copia = (Empleado)MemberwiseClone();
        copia.Idiomas = [.. Idiomas];
        copia.DiasNoDisponible = [.. DiasNoDisponible];
        return copia;
    }

    public void CopiarDe(Empleado otro)
    {
        Nombre = otro.Nombre; Apellidos = otro.Apellidos; Puesto = otro.Puesto;
        Telefono = otro.Telefono; Telefono2 = otro.Telefono2; Email = otro.Email; Email2 = otro.Email2;
        Idiomas = [.. otro.Idiomas]; Formacion = otro.Formacion;
        DiasNoDisponible = [.. otro.DiasNoDisponible]; Turno = otro.Turno; Restricciones = otro.Restricciones;
        Foto = otro.Foto;
    }
}
