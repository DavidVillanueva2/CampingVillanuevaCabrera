using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using GestionCamping.Modelo;
using GestionCamping.Servicios;
using GestionCamping.Vistas.Modelos;

namespace GestionCamping.Vistas.Paginas;

/// <summary>
/// Pantalla de inicio: accesos directos a los módulos con un resumen del día, lo que requiere atención
/// (actividades sin monitor o sin cupo, alojamientos por limpiar, llegadas sin señal...) y las últimas reseñas.
/// </summary>
public partial class InicioView : UserControl, ISeccion
{
    private static readonly CultureInfo Es = new("es-ES");
    private const int MaxResenas = 4;

    public string Titulo => "Inicio";

    public string Ayuda =>
        "Pantalla de inicio\n\n" +
        "• Pulsa una tarjeta o usa el menú de la izquierda para ir a cada módulo.\n" +
        "• «Requiere tu atención» reúne lo pendiente: actividades sin monitor, por debajo del cupo mínimo o con un monitor " +
        "que no está disponible, alojamientos pendientes de limpieza o en reparación y llegadas de hoy sin la señal pagada. " +
        "Pulsa un aviso para ir a la pantalla donde se resuelve.\n" +
        "• «Últimas reseñas» muestra las opiniones más recientes; las de 1 o 2 estrellas se marcan en rojo. " +
        "Pulsa una para abrir las reseñas de ese alojamiento (por ejemplo, para eliminar una ofensiva).\n" +
        "• En la cabecera ves tus datos y la fecha de tu acceso anterior.\n" +
        "• Pasa el ratón sobre cualquier elemento para ver una descripción.";

    public InicioView()
    {
        InitializeComponent();

        var usuario = ServicioAutenticacion.UsuarioActual;
        string saludo = DateTime.Now.Hour switch { < 14 => "Buenos días", < 21 => "Buenas tardes", _ => "Buenas noches" };
        TxtBienvenida.Text = usuario is null ? saludo : $"{saludo}, {usuario.Nombre}";
        Loaded += (_, _) => ActualizarResumen(); // datos al día cada vez que se vuelve al inicio
    }

    private void ActualizarResumen()
    {

        var hoy = ServicioAlojamientos.Alojamientos
            .Select(a => new ResultadoAlojamiento(a, null, null, 1)).ToList();
        int libres = hoy.Count(r => r.EstaLibre);
        TxtResumenAlojamientos.Text = $"{libres} de {hoy.Count} libres hoy";

        int entradasHoy = ServicioAlojamientos.Reservas.Count(r => r.Estado == EstadoReserva.Confirmada && r.Entrada.Date == DateTime.Today);
        int salidasHoy = ServicioAlojamientos.Reservas.Count(r => r.Estado == EstadoReserva.Confirmada && r.Salida.Date == DateTime.Today);
        TxtResumenReservas.Text = $"Hoy: {entradasHoy} entradas y {salidasHoy} salidas";

        int monitores = ServicioActividades.Empleados.Count;
        TxtResumenMonitores.Text = monitores == 1 ? "1 empleado de temporada" : $"{monitores} empleados de temporada";

        int estaSemana = ServicioActividades.ActividadesEntre(DateTime.Today, DateTime.Today.AddDays(6)).Count();
        TxtResumenActividades.Text = estaSemana == 1 ? "1 actividad esta semana" : $"{estaSemana} actividades esta semana";

        ActualizarAvisos();
        ActualizarResenas();
    }

    private MainWindow? Principal => Window.GetWindow(this) as MainWindow;

    // ───────────────────────── Requiere tu atención ─────────────────────────

    private void ActualizarAvisos()
    {
        PanelAvisos.Children.Clear();
        var hoy = DateTime.Today;
        var semana = ServicioActividades.ActividadesEntre(hoy, hoy.AddDays(6)).ToList();

        // Llegadas de hoy sin la señal pagada
        foreach (var r in ServicioAlojamientos.Reservas
                     .Where(r => r.Estado == EstadoReserva.Confirmada && r.Entrada.Date == hoy && !r.SenalPagada))
            AnadirAviso("\uE8C7", "#8A5A00", $"Llega hoy sin la señal pagada: {r.Cliente}",
                $"Reserva #{r.Id:000} · {r.CodigoAlojamiento} · {r.MetodoPago}", () => Principal?.MostrarReserva(r.Id));

        // Actividades de esta semana sin monitor
        foreach (var a in semana.Where(a => !ServicioActividades.MonitoresDe(a).Any()))
            AnadirAviso("\uE716", "#B71C1C", $"«{a.Nombre}» no tiene monitor",
                $"{new TarjetaActividad(a).HorarioTexto}. Asígnale uno antes de la próxima sesión.", () => Principal?.MostrarActividad(a.Id));

        // Monitores asignados que, según su ficha, no pueden ese día o en ese turno
        foreach (var a in semana)
            foreach (var m in ServicioActividades.MonitoresDe(a))
                if (m.ConflictoCon(a) is string motivo)
                    AnadirAviso("\uE7BA", "#B71C1C", $"{m.Nombre} no puede impartir «{a.Nombre}»",
                        $"Según su ficha, {motivo}.", () => Principal?.MostrarActividad(a.Id));

        // Actividades de esta semana por debajo del cupo mínimo
        foreach (var a in semana.Where(a => a.Inscritos < a.CupoMinimo))
            AnadirAviso("\uE716", "#8A5A00", $"«{a.Nombre}» no llega al cupo mínimo",
                $"{a.Inscritos} de {a.CupoMinimo} inscritos necesarios · {new TarjetaActividad(a).DiasTexto}", () => Principal?.MostrarActividad(a.Id));

        // Alojamientos por limpiar o en reparación
        foreach (var a in ServicioAlojamientos.Alojamientos.Where(a => a.Estado != EstadoAlojamiento.Operativo))
        {
            bool reparacion = a.Estado == EstadoAlojamiento.EnReparacion;
            var proxima = ServicioAlojamientos.ProximaReserva(a, hoy);
            AnadirAviso(reparacion ? "\uE90F" : "\uE7BA", reparacion ? "#37474F" : "#8A5A00",
                $"{a.Nombre} ({a.Codigo}): {Alojamiento.NombreEstado(a.Estado).ToLowerInvariant()}",
                proxima is null ? "Sin reservas próximas." : $"Próxima entrada: {proxima.Entrada.ToString("ddd d MMM", Es)} · {proxima.Cliente}",
                () => Principal?.MostrarAlojamiento(a.Codigo));
        }

        int n = PanelAvisos.Children.Count;
        TxtTituloAvisos.Text = n == 0 ? "Requiere tu atención" : $"Requiere tu atención ({n})";
        if (n == 0)
            PanelAvisos.Children.Add(new TextBlock
            {
                Text = "✓ Todo en orden: no hay nada pendiente para hoy ni para esta semana.",
                Foreground = Pincel("#1B5E20"), Margin = new Thickness(10, 0, 10, 4), TextWrapping = TextWrapping.Wrap
            });
    }

    private void AnadirAviso(string icono, string color, string titulo, string detalle, Action accion)
    {
        var contenido = new DockPanel();
        var ico = new TextBlock
        {
            Text = icono, Style = (Style)FindResource("Icono"), Foreground = Pincel(color),
            VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, 3, 10, 0)
        };
        DockPanel.SetDock(ico, Dock.Left);
        contenido.Children.Add(ico);
        contenido.Children.Add(new TextBlock
        {
            TextWrapping = TextWrapping.Wrap,
            Inlines =
            {
                new Run(titulo) { FontWeight = FontWeights.SemiBold },
                new LineBreak(),
                new Run(detalle) { FontSize = 12, Foreground = (Brush)FindResource("BrushTextoSecundario") }
            }
        });

        var boton = new Button { Style = (Style)FindResource("FilaAviso"), Content = contenido, ToolTip = "Ir a la pantalla donde se resuelve" };
        System.Windows.Automation.AutomationProperties.SetName(boton, titulo);
        boton.Click += (_, _) => accion();
        PanelAvisos.Children.Add(boton);
    }

    // ───────────────────────── Últimas reseñas ─────────────────────────

    private void ActualizarResenas()
    {
        PanelResenas.Children.Clear();
        foreach (var resena in ServicioActividades.ResenasRecientes(MaxResenas))
        {
            var alojamiento = ServicioAlojamientos.BuscarAlojamiento(resena.CodigoAlojamiento);
            bool baja = resena.Puntuacion <= 2;
            string comentario = resena.Comentario.Length > 90 ? resena.Comentario[..87].TrimEnd() + "…" : resena.Comentario;
            var texto = new TextBlock
            {
                TextWrapping = TextWrapping.Wrap,
                Inlines =
                {
                    new Run($"{new string('★', resena.Puntuacion)}{new string('☆', 5 - resena.Puntuacion)} ")
                        { Foreground = Pincel(baja ? "#C62828" : "#F9A825") },
                    new Run(resena.Autor) { FontWeight = FontWeights.SemiBold },
                    new Run($" · {alojamiento?.Nombre ?? resena.CodigoAlojamiento} · {Hace(resena.Fecha)}")
                        { FontSize = 12, Foreground = (Brush)FindResource("BrushTextoSecundario") },
                    new LineBreak(),
                    new Run($"«{comentario}»") { FontSize = 12 }
                }
            };
            var boton = new Button
            {
                Style = (Style)FindResource("FilaAviso"), Content = texto, IsEnabled = alojamiento is not null,
                ToolTip = baja ? "Puntuación baja: revisa la reseña (puedes eliminarla si es ofensiva)" : "Ver todas las reseñas de este alojamiento"
            };
            System.Windows.Automation.AutomationProperties.SetName(boton, $"Reseña de {resena.Autor}, {resena.Puntuacion} estrellas");
            boton.Click += (_, _) =>
            {
                if (alojamiento is null) return;
                new ResenasWindow(alojamiento) { Owner = Window.GetWindow(this) }.ShowDialog();
                ActualizarResenas(); // puede haber reseñas nuevas o eliminadas
            };
            PanelResenas.Children.Add(boton);
        }
        if (PanelResenas.Children.Count == 0)
            PanelResenas.Children.Add(new TextBlock { Text = "Todavía no hay reseñas.", Margin = new Thickness(10, 0, 10, 4),
                                                      Foreground = (Brush)FindResource("BrushTextoSecundario") });
    }

    private static string Hace(DateTime fecha) => (DateTime.Today - fecha.Date).Days switch
    {
        0 => "hoy",
        1 => "ayer",
        < 30 and var d => $"hace {d} días",
        < 60 => "hace un mes",
        var d => $"hace {d / 30} meses"
    };

    private static Brush Pincel(string color) => (Brush)new BrushConverter().ConvertFromString(color)!;

    private void Modulo_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as Button)?.Tag is string seccion)
            (Window.GetWindow(this) as MainWindow)?.Navegar(seccion);
    }
}
