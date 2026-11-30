using System.Globalization;
using System.Text;
using GestionCamping.Modelo;
using GestionCamping.Servicios;

namespace GestionCamping.Vistas.Modelos;

/// <summary>Datos de una actividad preparados para la lista, la ficha y la ventana de eventos.</summary>
public class TarjetaActividad(Actividad actividad)
{
    private static readonly CultureInfo Es = new("es-ES");

    /// <summary>Orden de la semana española (lunes primero) con su abreviatura.</summary>
    public static readonly (DayOfWeek Dia, string Corto, string Largo)[] Semana =
    [
        (DayOfWeek.Monday, "L", "lunes"), (DayOfWeek.Tuesday, "M", "martes"), (DayOfWeek.Wednesday, "X", "miércoles"),
        (DayOfWeek.Thursday, "J", "jueves"), (DayOfWeek.Friday, "V", "viernes"), (DayOfWeek.Saturday, "S", "sábado"),
        (DayOfWeek.Sunday, "D", "domingo")
    ];

    public Actividad Actividad { get; } = actividad;
    public int Id => Actividad.Id;
    public string Nombre => Actividad.Nombre;
    public string Descripcion => Actividad.Descripcion;
    public string Area => Actividad.Area;
    public string Materiales => string.IsNullOrWhiteSpace(Actividad.Materiales) ? "No se necesita material." : Actividad.Materiales;

    // ── Precio ──
    public string PrecioTexto
    {
        get
        {
            if (Actividad.EsGratuita) return "Gratis";
            var partes = new List<string>();
            if (Actividad.PrecioHora > 0) partes.Add($"{Actividad.PrecioHora:#,0.##} €/hora");
            if (Actividad.PrecioMes > 0) partes.Add($"{Actividad.PrecioMes:#,0.##} €/mes");
            return string.Join(" · ", partes);
        }
    }

    public bool EsGratuita => Actividad.EsGratuita;

    // ── Destinatarios ──
    public string DestinatariosTexto => Actividad.Destinatarios switch
    {
        Destinatarios.Adultos => "Adultos",
        Destinatarios.Ninos => "Niños",
        _ => "Todos los públicos"
    };

    public string DestinatariosIcono => Actividad.Destinatarios switch
    {
        Destinatarios.Ninos => "\uE76E",   // cara sonriente
        Destinatarios.Adultos => "\uE77B", // persona
        _ => "\uE774"                      // globo: todos los públicos
    };

    // ── Horario ──
    public string DiasTexto => TextoDias(Actividad.Dias);
    public string HorasTexto => $"{Actividad.HoraInicio:hh\\:mm} – {Actividad.HoraFin:hh\\:mm}";
    public string HorarioTexto => $"{DiasTexto}, {HorasTexto}";
    public string DuracionTexto => Actividad.DuracionHoras switch
    {
        var h when h % 1 == 0 => $"{h:0} h por sesión",
        var h => $"{h:0.#} h por sesión"
    };

    public string PeriodoTexto =>
        Actividad.Inicio.Year == Actividad.Fin.Year
            ? $"Del {Actividad.Inicio.ToString("d 'de' MMMM", Es)} al {Actividad.Fin.ToString("d 'de' MMMM 'de' yyyy", Es)}"
            : $"Del {Actividad.Inicio.ToString("d 'de' MMMM 'de' yyyy", Es)} al {Actividad.Fin.ToString("d 'de' MMMM 'de' yyyy", Es)}";

    public bool EnTemporada => DateTime.Today >= Actividad.Inicio.Date && DateTime.Today <= Actividad.Fin.Date;
    public bool Finalizada => DateTime.Today > Actividad.Fin.Date;

    public string EstadoTexto => Finalizada ? "Finalizada" : EnTemporada ? "En curso" : $"Empieza el {Actividad.Inicio.ToString("d MMM", Es)}";

    /// <summary>Próximo día en que se celebra, a partir de hoy.</summary>
    public DateTime? ProximaSesion
    {
        get
        {
            var desde = DateTime.Today > Actividad.Inicio.Date ? DateTime.Today : Actividad.Inicio.Date;
            for (var dia = desde; dia <= Actividad.Fin.Date && dia <= desde.AddDays(7); dia = dia.AddDays(1))
                if (Actividad.Dias.Contains(dia.DayOfWeek)) return dia;
            return null;
        }
    }

    public string ProximaSesionTexto => ProximaSesion switch
    {
        null => "",
        DateTime d when d == DateTime.Today => $"Próxima sesión: hoy a las {Actividad.HoraInicio:hh\\:mm}",
        DateTime d when d == DateTime.Today.AddDays(1) => $"Próxima sesión: mañana a las {Actividad.HoraInicio:hh\\:mm}",
        DateTime d => $"Próxima sesión: {d.ToString("dddd d 'de' MMMM", Es)} a las {Actividad.HoraInicio:hh\\:mm}"
    };

    // ── Plazas ──
    public string PlazasTexto => $"{Actividad.Inscritos} / {Actividad.CupoMaximo} inscritos";
    public string CupoTexto => $"Mínimo {Actividad.CupoMinimo} · máximo {Actividad.CupoMaximo} participantes";
    public double Ocupacion => Actividad.CupoMaximo == 0 ? 0 : Math.Min(1, (double)Actividad.Inscritos / Actividad.CupoMaximo);
    public int PlazasLibres => Math.Max(0, Actividad.CupoMaximo - Actividad.Inscritos);
    public bool Completa => PlazasLibres == 0;

    /// <summary>Aviso para el gestor: si no se llega al mínimo, la actividad no podrá realizarse.</summary>
    public bool BajoMinimo => !Finalizada && Actividad.Inscritos < Actividad.CupoMinimo;

    public string AvisoPlazas => Completa
        ? "Actividad completa: no quedan plazas."
        : BajoMinimo
            ? $"Faltan {Actividad.CupoMinimo - Actividad.Inscritos} inscritos para llegar al mínimo ({Actividad.CupoMinimo})."
            : $"Quedan {PlazasLibres} plazas libres.";

    // ── Monitores ──
    public List<TarjetaEmpleado> Monitores =>
        ServicioActividades.MonitoresDe(Actividad).Select(m => new TarjetaEmpleado(m)).ToList();

    public string MonitoresTexto
    {
        get
        {
            var nombres = ServicioActividades.MonitoresDe(Actividad).Select(m => m.Nombre).ToList();
            return nombres.Count == 0 ? "Sin monitor asignado" : string.Join(", ", nombres);
        }
    }

    public bool SinMonitor => !ServicioActividades.MonitoresDe(Actividad).Any();

    public bool Coincide(string? busqueda) =>
        ContieneSinTildes($"{Nombre} {Area} {Descripcion} {MonitoresTexto} {DestinatariosTexto}", busqueda);

    public override string ToString() => Nombre;

    // ───────────────────────── Utilidades de texto ─────────────────────────

    /// <summary>"De lunes a viernes", "Sábados y domingos", "Lunes, miércoles y viernes"...</summary>
    public static string TextoDias(IReadOnlyCollection<DayOfWeek> dias)
    {
        var ordenados = Semana.Where(s => dias.Contains(s.Dia)).ToList();
        if (ordenados.Count == 0) return "Sin días asignados";
        if (ordenados.Count == 7) return "Todos los días";

        bool laborables = ordenados.Count == 5 && ordenados.All(s => s.Dia is not DayOfWeek.Saturday and not DayOfWeek.Sunday);
        if (laborables) return "De lunes a viernes";
        if (ordenados.Count == 2 && dias.Contains(DayOfWeek.Saturday) && dias.Contains(DayOfWeek.Sunday)) return "Fines de semana";

        var nombres = ordenados.Select(s => s.Largo + (s.Dia is DayOfWeek.Saturday or DayOfWeek.Sunday ? "s" : "")).ToList();
        string texto = nombres.Count == 1 ? nombres[0] : string.Join(", ", nombres[..^1]) + " y " + nombres[^1];
        return char.ToUpper(texto[0]) + texto[1..];
    }

    public static bool ContieneSinTildes(string texto, string? busqueda)
    {
        if (string.IsNullOrWhiteSpace(busqueda)) return true;
        return Normalizar(texto).Contains(Normalizar(busqueda.Trim()), StringComparison.Ordinal);
    }

    private static string Normalizar(string texto)
    {
        var sb = new StringBuilder();
        foreach (var c in texto.Normalize(NormalizationForm.FormD))
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark) sb.Append(char.ToLowerInvariant(c));
        return sb.ToString();
    }
}
