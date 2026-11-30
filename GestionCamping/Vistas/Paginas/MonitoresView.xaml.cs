using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using GestionCamping.Modelo;
using GestionCamping.Servicios;
using GestionCamping.Vistas.Modelos;

namespace GestionCamping.Vistas.Paginas;

/// <summary>
/// Gestión de los guías y monitores de temporada: consulta, alta (boceto 9), modificación y baja.
/// </summary>
public partial class MonitoresView : UserControl, ISeccion
{
    public string Titulo => "Monitores";

    public string Ayuda =>
        "Monitores y guías\n\n" +
        "• Selecciona un monitor de la lista para ver su ficha: contacto, idiomas, formación, disponibilidad y actividades.\n" +
        "• «Dar de alta» abre el formulario para registrar a un nuevo empleado de temporada.\n" +
        "• «Editar datos» (o doble clic / Intro sobre la lista) permite modificar su información.\n" +
        "• «Dar de baja» (o Supr) pide confirmación; el monitor se quita también de sus actividades. " +
        "Puedes deshacerlo desde el aviso inferior o con Ctrl+Z.\n\n" +
        "Atajos: Ctrl+F buscar · Ctrl+N dar de alta · Ctrl+Z deshacer.";

    public MonitoresView()
    {
        InitializeComponent();
        InputBindings.Add(new KeyBinding(new RelayCommand(() => { TxtBuscar.Focus(); TxtBuscar.SelectAll(); }), Key.F, ModifierKeys.Control));
        InputBindings.Add(new KeyBinding(new RelayCommand(() => BtnAlta_Click(this, new RoutedEventArgs())), Key.N, ModifierKeys.Control));
        InputBindings.Add(new KeyBinding(new RelayCommand(Aviso.Deshacer), Key.Z, ModifierKeys.Control));
    }

    private void UserControl_Loaded(object sender, RoutedEventArgs e) => Actualizar();

    // ───────────────────────── Lista ─────────────────────────

    private TarjetaEmpleado? Seleccionado => Lista.SelectedItem as TarjetaEmpleado;

    private void TxtBuscar_TextChanged(object sender, TextChangedEventArgs e)
    {
        MarcaAgua.Visibility = string.IsNullOrEmpty(TxtBuscar.Text) ? Visibility.Visible : Visibility.Collapsed;
        Actualizar();
    }

    private void Actualizar(int? seleccionarId = null)
    {
        var id = seleccionarId ?? Seleccionado?.Id;
        var tarjetas = ServicioActividades.Empleados
            .OrderBy(m => m.Nombre).ThenBy(m => m.Apellidos)
            .Select(m => new TarjetaEmpleado(m))
            .Where(t => t.Coincide(TxtBuscar.Text))
            .ToList();

        Lista.ItemsSource = tarjetas;
        Lista.SelectedItem = tarjetas.FirstOrDefault(t => t.Id == id) ?? tarjetas.FirstOrDefault();
        if (Lista.SelectedItem is not null) Lista.ScrollIntoView(Lista.SelectedItem);

        int total = ServicioActividades.Empleados.Count;
        TxtResumen.Text = total switch
        {
            0 => "No hay ningún empleado de temporada dado de alta.",
            1 => "1 empleado de temporada dado de alta.",
            _ => $"{total} empleados de temporada dados de alta."
        };
        TxtNumResultados.Text = tarjetas.Count == total
            ? (total == 1 ? "1 monitor" : $"{total} monitores")
            : $"{tarjetas.Count} de {total} monitores";
        PanelVacio.Visibility = tarjetas.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        TxtVacio.Text = string.IsNullOrWhiteSpace(TxtBuscar.Text)
            ? "Todavía no hay monitores"
            : $"Ningún monitor coincide con «{TxtBuscar.Text.Trim()}»";
        MostrarFicha();
    }

    private void Lista_SelectionChanged(object sender, SelectionChangedEventArgs e) => MostrarFicha();

    private void MostrarFicha()
    {
        var t = Seleccionado;
        PanelFicha.DataContext = t;
        PanelFicha.Visibility = t is null ? Visibility.Collapsed : Visibility.Visible;
        TxtSinSeleccion.Visibility = t is null ? Visibility.Visible : Visibility.Collapsed;
        if (t is null) return;

        ScrollFicha.ScrollToTop();

        // Restricciones: aviso ámbar si las hay, verde si está disponible siempre (color + icono + texto)
        bool hay = t.TieneRestricciones;
        bool conflicto = t.TieneConflictos; // en rojo si alguna actividad asignada choca con su disponibilidad
        PanelRestricciones.Background = Pincel(conflicto ? "#FDECEA" : hay ? "#FFF4D6" : "#E8F5E9");
        var texto = Pincel(conflicto ? "#B71C1C" : hay ? "#8A5A00" : "#1B5E20");
        IcoRestricciones.Foreground = texto;
        TxtRestricciones.Foreground = texto;
        IcoRestricciones.Text = hay ? "\uE7BA" : "\uE73E";

        TxtSinActividades.Visibility = t.TieneActividades ? Visibility.Collapsed : Visibility.Visible;
    }

    private static Brush Pincel(string color) => (Brush)new BrushConverter().ConvertFromString(color)!;

    /// <summary>Muestra la ficha de un monitor concreto (desde la ficha de una actividad).</summary>
    public void Seleccionar(int id)
    {
        TxtBuscar.Text = "";
        Actualizar(id);
    }

    private void Lista_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (Seleccionado is null) return;
        if (e.Key == Key.Enter) { Editar(); e.Handled = true; }
        else if (e.Key == Key.Delete) { DarDeBaja(); e.Handled = true; }
    }

    private void Lista_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (e.OriginalSource is DependencyObject origen && ItemsControl.ContainerFromElement(Lista, origen) is ListBoxItem)
            Editar();
    }

    // ───────────────────────── Acciones ─────────────────────────

    private void BtnAlta_Click(object sender, RoutedEventArgs e)
    {
        var ventana = new EmpleadoWindow { Owner = Window.GetWindow(this) };
        if (ventana.ShowDialog() != true || ventana.EmpleadoGuardado is not Empleado nuevo) return;

        TxtBuscar.Text = "";
        Actualizar(nuevo.Id);
        Aviso.Mostrar($"{nuevo.NombreCompleto} se ha dado de alta como {nuevo.Puesto.ToLowerInvariant()}.",
            () =>
            {
                ServicioActividades.BajaEmpleado(nuevo);
                Actualizar();
            });
    }

    private void BtnEditar_Click(object sender, RoutedEventArgs e) => Editar();

    private void Editar()
    {
        if (Seleccionado is not TarjetaEmpleado t) return;
        var ventana = new EmpleadoWindow(t.Empleado) { Owner = Window.GetWindow(this) };
        if (ventana.ShowDialog() != true) return;
        Actualizar(t.Id);
        Aviso.Mostrar($"Datos de {t.Empleado.NombreCompleto} actualizados.");
    }

    private void BtnBaja_Click(object sender, RoutedEventArgs e) => DarDeBaja();

    private void DarDeBaja()
    {
        if (Seleccionado is not TarjetaEmpleado t) return;
        var empleado = t.Empleado;
        var actividades = ServicioActividades.ActividadesDe(empleado).ToList();

        string consecuencia = actividades.Count == 0
            ? "Sus datos dejarán de estar disponibles en la aplicación."
            : $"También se le quitará de {(actividades.Count == 1 ? "la actividad que imparte" : $"las {actividades.Count} actividades que imparte")}.";
        string detalle = $"{empleado.NombreCompleto} · {empleado.Puesto}\n{empleado.Telefono} · {empleado.Email}" +
                         (actividades.Count == 0 ? "" : "\n\nActividades: " + string.Join(", ", actividades.Select(a => a.Nombre)));

        bool confirmar = ConfirmacionWindow.Preguntar(Window.GetWindow(this), "Dar de baja",
            $"¿Seguro que quieres dar de baja a {empleado.Nombre}?", consecuencia, detalle,
            textoConfirmar: "Sí, dar de baja", textoAtras: "Atrás");
        if (!confirmar) return;

        int posicion = ServicioActividades.Empleados.IndexOf(empleado);
        var afectadas = ServicioActividades.BajaEmpleado(empleado);
        Actualizar();

        var sinMonitor = afectadas.Where(a => a.MonitorIds.Count == 0).ToList();
        string aviso = $"{empleado.NombreCompleto} se ha dado de baja." +
                       (sinMonitor.Count == 0 ? "" : $" {sinMonitor.Count} {(sinMonitor.Count == 1 ? "actividad queda" : "actividades quedan")} sin monitor.");
        Aviso.Mostrar(aviso, () =>
        {
            ServicioActividades.DeshacerBajaEmpleado(empleado, posicion, afectadas);
            Actualizar(empleado.Id);
        });
    }

    private void Actividad_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.DataContext is TarjetaActividad a)
            (Window.GetWindow(this) as MainWindow)?.MostrarActividad(a.Id);
    }
}
