using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using GestionCamping.Modelo;
using GestionCamping.Servicios;
using GestionCamping.Vistas.Modelos;

namespace GestionCamping.Vistas.Paginas;

/// <summary>
/// Boceto 7: actividades y eventos del camping. Consulta de su información (monitores, horario, cupos,
/// destinatarios, precio, área, descripción, materiales) y altas, bajas y modificaciones.
/// </summary>
public partial class ActividadesView : UserControl, ISeccion
{
    private static readonly CultureInfo Es = new("es-ES");
    private static readonly string[] OpcionesDestinatarios = ["Todos los destinatarios", "Para adultos", "Para niños", "Para todos los públicos"];
    private static readonly string[] OpcionesPeriodo = ["Cualquier fecha", "Esta semana", "Próximos 30 días", "Este verano"];

    private bool _inicializado;

    public string Titulo => "Actividades";

    public string Ayuda =>
        "Actividades\n\n" +
        "• La lista muestra cada actividad con su precio, horario, destinatarios y ocupación de plazas.\n" +
        "• Filtra por destinatarios (adultos o niños) o por fechas de celebración, o busca por nombre, área o monitor.\n" +
        "• La barra de plazas se muestra en ámbar si no se llega al cupo mínimo y en rojo si está completa.\n" +
        "• «Nueva actividad» y «Editar» abren el formulario; «Eliminar» (o Supr) pide confirmación y se puede deshacer.\n" +
        "• Pulsa un monitor en la ficha para ver sus datos.\n\n" +
        "Atajos: Ctrl+F buscar · Ctrl+N nueva actividad · Ctrl+Z deshacer.";

    public ActividadesView()
    {
        InitializeComponent();
        InputBindings.Add(new KeyBinding(new RelayCommand(() => { TxtBuscar.Focus(); TxtBuscar.SelectAll(); }), Key.F, ModifierKeys.Control));
        InputBindings.Add(new KeyBinding(new RelayCommand(() => BtnNueva_Click(this, new RoutedEventArgs())), Key.N, ModifierKeys.Control));
        InputBindings.Add(new KeyBinding(new RelayCommand(Aviso.Deshacer), Key.Z, ModifierKeys.Control));
    }

    private void UserControl_Loaded(object sender, RoutedEventArgs e)
    {
        Inicializar();
        Actualizar();
    }

    private void Inicializar()
    {
        if (_inicializado) return;
        _inicializado = true;
        CmbDestinatarios.ItemsSource = OpcionesDestinatarios;
        CmbDestinatarios.SelectedIndex = 0;
        CmbPeriodo.ItemsSource = OpcionesPeriodo;
        CmbPeriodo.SelectedIndex = 0;
    }

    // ───────────────────────── Lista ─────────────────────────

    private TarjetaActividad? Seleccionada => Lista.SelectedItem as TarjetaActividad;

    private void Filtro_Changed(object sender, EventArgs e)
    {
        MarcaAgua.Visibility = string.IsNullOrEmpty(TxtBuscar.Text) ? Visibility.Visible : Visibility.Collapsed;
        Actualizar();
    }

    private void Actualizar(int? seleccionarId = null)
    {
        if (!_inicializado) return;
        var id = seleccionarId ?? Seleccionada?.Id;
        var hoy = DateTime.Today;
        int año = hoy.Month >= 10 ? hoy.Year + 1 : hoy.Year;

        var tarjetas = ServicioActividades.Actividades
            .Where(a => CmbDestinatarios.SelectedIndex switch
            {
                1 => a.Destinatarios is Destinatarios.Adultos or Destinatarios.Todos,
                2 => a.Destinatarios is Destinatarios.Ninos or Destinatarios.Todos,
                3 => a.Destinatarios == Destinatarios.Todos,
                _ => true
            })
            .Where(a => CmbPeriodo.SelectedIndex switch
            {
                1 => a.SeCelebraEntre(hoy, hoy.AddDays(6)),
                2 => a.SeCelebraEntre(hoy, hoy.AddDays(29)),
                3 => a.SeCelebraEntre(new DateTime(año, 6, 21), new DateTime(año, 9, 22)),
                _ => true
            })
            .Select(a => new TarjetaActividad(a))
            .Where(t => t.Coincide(TxtBuscar.Text))
            .OrderBy(t => t.Finalizada)
            .ThenBy(t => t.ProximaSesion ?? t.Actividad.Inicio)
            .ThenBy(t => t.Actividad.HoraInicio)
            .ToList();

        Lista.ItemsSource = tarjetas;
        Lista.SelectedItem = tarjetas.FirstOrDefault(t => t.Id == id) ?? tarjetas.FirstOrDefault();
        if (Lista.SelectedItem is not null) Lista.ScrollIntoView(Lista.SelectedItem);

        int total = ServicioActividades.Actividades.Count;
        int estaSemana = ServicioActividades.ActividadesEntre(hoy, hoy.AddDays(6)).Count();
        int sinMonitor = ServicioActividades.Actividades.Count(a => a.MonitorIds.Count == 0);
        TxtResumen.Text = $"{total} actividades programadas · {estaSemana} se celebran esta semana" +
                          (sinMonitor > 0 ? $" · {sinMonitor} sin monitor" : "") + ".";
        TxtNumResultados.Text = tarjetas.Count == total
            ? $"{total} actividades"
            : $"{tarjetas.Count} de {total} actividades";
        PanelVacio.Visibility = tarjetas.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        TxtVacio.Text = string.IsNullOrWhiteSpace(TxtBuscar.Text)
            ? "No hay actividades con estos filtros"
            : $"Ninguna actividad coincide con «{TxtBuscar.Text.Trim()}»";
        MostrarFicha();
    }

    private void Lista_SelectionChanged(object sender, SelectionChangedEventArgs e) => MostrarFicha();

    private void MostrarFicha()
    {
        var t = Seleccionada;
        PanelFicha.DataContext = t;
        PanelFicha.Visibility = t is null ? Visibility.Collapsed : Visibility.Visible;
        TxtSinSeleccion.Visibility = t is null ? Visibility.Visible : Visibility.Collapsed;
        if (t is null) return;

        ScrollFicha.ScrollToTop();
        TxtPorParticipante.Visibility = t.EsGratuita ? Visibility.Collapsed : Visibility.Visible;

        (string fondo, string color, string icono) = t switch
        {
            { Completa: true } => ("#FDECEA", "#B71C1C", "\uE711"),
            { BajoMinimo: true } => ("#FFF4D6", "#8A5A00", "\uE7BA"),
            _ => ("#E8F5E9", "#1B5E20", "\uE73E")
        };
        PanelAvisoPlazas.Background = Pincel(fondo);
        IcoAvisoPlazas.Text = icono;
        IcoAvisoPlazas.Foreground = Pincel(color);
        TxtAvisoPlazas.Foreground = Pincel(color);
    }

    private static Brush Pincel(string color) => (Brush)new BrushConverter().ConvertFromString(color)!;

    /// <summary>Muestra la ficha de una actividad concreta (desde la ficha de un monitor).</summary>
    public void Seleccionar(int id)
    {
        Inicializar();
        TxtBuscar.Text = "";
        CmbDestinatarios.SelectedIndex = 0;
        CmbPeriodo.SelectedIndex = 0;
        Actualizar(id);
    }

    private void Lista_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (Seleccionada is null) return;
        if (e.Key == Key.Enter) { Editar(); e.Handled = true; }
        else if (e.Key == Key.Delete) { Eliminar(); e.Handled = true; }
    }

    private void Lista_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (e.OriginalSource is DependencyObject origen && ItemsControl.ContainerFromElement(Lista, origen) is ListBoxItem)
            Editar();
    }

    // ───────────────────────── Acciones ─────────────────────────

    private void BtnNueva_Click(object sender, RoutedEventArgs e)
    {
        var ventana = new ActividadWindow { Owner = Window.GetWindow(this) };
        if (ventana.ShowDialog() != true || ventana.ActividadGuardada is not Actividad nueva) return;

        TxtBuscar.Text = "";
        CmbDestinatarios.SelectedIndex = 0;
        CmbPeriodo.SelectedIndex = 0;
        Actualizar(nueva.Id);
        Aviso.Mostrar($"Actividad «{nueva.Nombre}» creada.", () =>
        {
            ServicioActividades.EliminarActividad(nueva);
            Actualizar();
        });
    }

    private void BtnEditar_Click(object sender, RoutedEventArgs e) => Editar();

    private void Editar()
    {
        if (Seleccionada is not TarjetaActividad t) return;
        var ventana = new ActividadWindow(t.Actividad) { Owner = Window.GetWindow(this) };
        if (ventana.ShowDialog() != true) return;
        Actualizar(t.Id);
        Aviso.Mostrar($"Actividad «{t.Actividad.Nombre}» actualizada.");
    }

    private void BtnEliminar_Click(object sender, RoutedEventArgs e) => Eliminar();

    private void Eliminar()
    {
        if (Seleccionada is not TarjetaActividad t) return;
        var a = t.Actividad;
        string consecuencia = a.Inscritos > 0
            ? $"Hay {a.Inscritos} {(a.Inscritos == 1 ? "persona inscrita" : "personas inscritas")}: recuerda avisarles de que se cancela."
            : "La actividad dejará de aparecer en la programación.";

        bool confirmar = ConfirmacionWindow.Preguntar(Window.GetWindow(this), "Eliminar actividad",
            "¿Seguro que quieres eliminar la actividad?", consecuencia,
            $"{a.Nombre} · {t.PrecioTexto}\n{t.HorarioTexto}\n{a.Area} · {t.MonitoresTexto}",
            textoConfirmar: "Sí, eliminar", textoAtras: "Atrás");
        if (!confirmar) return;

        int posicion = ServicioActividades.Actividades.IndexOf(a);
        ServicioActividades.EliminarActividad(a);
        Actualizar();
        Aviso.Mostrar($"Actividad «{a.Nombre}» eliminada.", () =>
        {
            ServicioActividades.DeshacerEliminarActividad(a, posicion);
            Actualizar(a.Id);
        });
    }

    private void Monitor_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.DataContext is TarjetaEmpleado m)
            (Window.GetWindow(this) as MainWindow)?.MostrarMonitor(m.Id);
    }
}
