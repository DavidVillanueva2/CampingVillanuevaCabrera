using System.Globalization;
using System.Text;
using System.Windows;
using System.Windows.Threading;
using GestionCamping.Modelo;
using GestionCamping.Servicios;
using GestionCamping.Vistas.Modelos;

namespace GestionCamping.Vistas;

/// <summary>
/// Boceto 7 desde la ficha del alojamiento: actividades del camping que se celebran durante la estancia,
/// para informar al cliente al hacer la reserva.
/// </summary>
public partial class EventosWindow : Window
{
    private static readonly CultureInfo Es = new("es-ES");
    private readonly List<EventoEstancia> _eventos;
    private readonly string _periodo;

    /// <summary>Actividad + días concretos en que se celebra dentro del periodo.</summary>
    public sealed class EventoEstancia(Actividad actividad, List<DateTime> dias) : TarjetaActividad(actividad)
    {
        public List<DateTime> Dias { get; } = dias;
        public string Sesiones => string.Join(", ", Dias.Select(d => d.ToString("ddd d MMM", Es)));
    }

    public EventosWindow(Alojamiento alojamiento, DateTime? entrada, DateTime? salida)
    {
        InitializeComponent();
        AjustePantalla.Ajustar(this);

        bool hayFechas = entrada is not null && salida is not null && salida > entrada;
        var desde = hayFechas ? entrada!.Value.Date : DateTime.Today;
        var hasta = hayFechas ? salida!.Value.Date : DateTime.Today.AddDays(6); // el día de salida también está en el camping

        _periodo = desde.Month == hasta.Month
            ? $"del {desde.Day} al {hasta.ToString("d 'de' MMMM", Es)}"
            : $"del {desde.ToString("d 'de' MMMM", Es)} al {hasta.ToString("d 'de' MMMM", Es)}";

        _eventos = ServicioActividades.Actividades
            .Select(a => new EventoEstancia(a, Dias(a, desde, hasta)))
            .Where(e => e.Dias.Count > 0)
            .OrderBy(e => e.Dias[0]).ThenBy(e => e.Actividad.HoraInicio)
            .ToList();

        Lista.ItemsSource = _eventos;
        string cuantas = _eventos.Count switch { 0 => "ninguna actividad", 1 => "1 actividad", int n => $"{n} actividades" };
        TxtSubtitulo.Text = hayFechas
            ? $"{alojamiento.Nombre} ({alojamiento.Codigo}) · estancia {_periodo}: {cuantas}."
            : $"Sin fechas de estancia: se muestran los próximos 7 días ({_periodo}): {cuantas}.";
        PanelVacio.Visibility = _eventos.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        if (_eventos.Count == 0) TxtVacioDetalle.Text = TextoProximaActividad(hasta);
        BtnCopiar.IsEnabled = _eventos.Count > 0;
    }

    /// <summary>«La próxima actividad es … el sábado 12 de diciembre», calculado con la programación real.</summary>
    private static string TextoProximaActividad(DateTime despuesDe)
    {
        var proxima = ServicioActividades.Actividades
            .Select(a => (Actividad: a, Dia: Dias(a, despuesDe.AddDays(1), despuesDe.AddDays(366)).FirstOrDefault()))
            .Where(x => x.Dia != default)
            .OrderBy(x => x.Dia).ThenBy(x => x.Actividad.HoraInicio)
            .FirstOrDefault();
        return proxima.Actividad is null
            ? "No hay más actividades programadas. Puedes crearlas en la sección Actividades."
            : $"La próxima actividad es «{proxima.Actividad.Nombre}», el {proxima.Dia.ToString("dddd d 'de' MMMM", Es)} " +
              $"a las {proxima.Actividad.HoraInicio:hh\\:mm}.";
    }

    private static List<DateTime> Dias(Actividad a, DateTime desde, DateTime hasta)
    {
        var dias = new List<DateTime>();
        for (var d = desde; d <= hasta; d = d.AddDays(1))
            if (d >= a.Inicio.Date && d <= a.Fin.Date && a.Dias.Contains(d.DayOfWeek)) dias.Add(d);
        return dias;
    }

    private void BtnCopiar_Click(object sender, RoutedEventArgs e)
    {
        var texto = new StringBuilder($"Actividades en Camping Los Pinos {_periodo}:\n\n");
        foreach (var ev in _eventos)
            texto.AppendLine($"• {ev.Nombre} ({ev.PrecioTexto}) · {ev.HorasTexto} · {ev.Area}\n  {ev.Sesiones}");
        try
        {
            Clipboard.SetText(texto.ToString());
            TxtCopiar.Text = "Copiado ✓";
            var t = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2) };
            t.Tick += (_, _) => { TxtCopiar.Text = "Copiar programación"; t.Stop(); };
            t.Start();
        }
        catch (System.Runtime.InteropServices.COMException)
        {
            ConfirmacionWindow.Informar(this, "Copiar programación", "No se ha podido copiar",
                "Otra aplicación está usando el portapapeles. Inténtalo de nuevo en unos segundos.");
        }
    }

    private void BtnCerrar_Click(object sender, RoutedEventArgs e) => Close();
}
