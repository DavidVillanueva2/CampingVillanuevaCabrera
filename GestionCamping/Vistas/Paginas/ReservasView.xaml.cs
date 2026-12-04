using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using GestionCamping.Modelo;
using GestionCamping.Servicios;
using GestionCamping.Vistas.Modelos;

namespace GestionCamping.Vistas.Paginas;

/// <summary>
/// Boceto 6: menú de reservas. Listado con búsqueda y filtro, y las acciones Editar (abre el
/// formulario del boceto 5) y Cancelar (pide confirmación y permite deshacer).
/// </summary>
public partial class ReservasView : UserControl, ISeccion
{
    private static readonly CultureInfo Es = new("es-ES");

    private static readonly string[] Vistas =
        ["Activas (en curso y próximas)", "Llegadas y salidas de hoy", "En curso", "Próximas", "Finalizadas", "Canceladas", "Todas"];

    private bool _inicializado;

    public string Titulo => "Reservas";

    public string Ayuda =>
        "Reservas\n\n" +
        "• Escribe en el buscador parte del nombre, el teléfono, el número de reserva o el alojamiento.\n" +
        "• Usa el desplegable para ver las reservas activas, las de hoy, las finalizadas o las canceladas.\n" +
        "• Pulsa en el título de una columna para ordenar.\n" +
        "• «Editar» (o doble clic / Intro) abre el formulario para modificar la reserva.\n" +
        "• «Cancelar» (o Supr) pide confirmación. Después puedes deshacerlo desde el aviso inferior o con «Recuperar».\n" +
        "• Para crear una reserva pulsa «Buscar alojamiento y reservar»: irás a Alojamientos con las fechas de hoy; " +
        "elige uno libre y pulsa «Reservar».\n" +
        "• Al editar una reserva puedes cambiarla de alojamiento con «Cambiar alojamiento», sin perder los datos del cliente.\n\n" +
        "Atajos: Ctrl+F buscar · Ctrl+N buscar alojamiento y reservar · Ctrl+Z deshacer la cancelación (mientras se ve el aviso)";

    public ReservasView()
    {
        InitializeComponent();

        InputBindings.Add(new KeyBinding(new RelayCommand(() => { TxtBuscar.Focus(); TxtBuscar.SelectAll(); }), Key.F, ModifierKeys.Control));
        InputBindings.Add(new KeyBinding(new RelayCommand(() => BtnNueva_Click(this, new RoutedEventArgs())), Key.N, ModifierKeys.Control));
        InputBindings.Add(new KeyBinding(new RelayCommand(Aviso.Deshacer), Key.Z, ModifierKeys.Control));
    }

    private void UserControl_Loaded(object sender, RoutedEventArgs e)
    {
        if (!_inicializado)
        {
            _inicializado = true;
            CmbVista.ItemsSource = Vistas;
            CmbVista.SelectedIndex = 0;
        }
        Actualizar(); // al volver a la sección, reflejar reservas creadas desde Alojamientos
    }

    // ───────────────────────── Listado ─────────────────────────

    private void Filtro_Changed(object? sender, EventArgs e)
    {
        MarcaAgua.Visibility = string.IsNullOrEmpty(TxtBuscar.Text) ? Visibility.Visible : Visibility.Collapsed;
        Actualizar();
    }

    private void Actualizar(int? seleccionarId = null)
    {
        if (!_inicializado) return;

        var todas = ServicioAlojamientos.Reservas.Select(r => new FilaReserva(r)).ToList();
        var filas = todas
            .Where(f => CmbVista.SelectedIndex switch
            {
                0 => f.EsActiva,
                1 => f.Situacion is SituacionReserva.LlegaHoy or SituacionReserva.SaleHoy,
                2 => f.Situacion is SituacionReserva.EnCurso or SituacionReserva.LlegaHoy or SituacionReserva.SaleHoy,
                3 => f.Situacion == SituacionReserva.Proxima,
                4 => f.Situacion == SituacionReserva.Finalizada,
                5 => f.Situacion == SituacionReserva.Cancelada,
                _ => true
            })
            .Where(f => f.Coincide(TxtBuscar.Text))
            .OrderBy(f => f.Situacion is SituacionReserva.Finalizada or SituacionReserva.Cancelada ? 1 : 0)
            .ThenBy(f => f.Entrada)
            .ToList();

        var idSeleccionado = seleccionarId ?? (Tabla.SelectedItem as FilaReserva)?.Id;
        Tabla.ItemsSource = filas;
        var fila = filas.FirstOrDefault(f => f.Id == idSeleccionado);
        if (fila is not null)
        {
            Tabla.SelectedItem = fila;
            Tabla.ScrollIntoView(fila);
        }

        TxtNumResultados.Text = filas.Count switch
        {
            0 => "",
            1 => "1 reserva",
            int n => $"{n} reservas"
        };
        PanelVacio.Visibility = filas.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        Tabla.Visibility = filas.Count == 0 ? Visibility.Collapsed : Visibility.Visible;
        TxtVacio.Text = string.IsNullOrWhiteSpace(TxtBuscar.Text)
            ? "No hay reservas en esta vista"
            : $"Ninguna reserva coincide con «{TxtBuscar.Text.Trim()}»";

        int llegan = todas.Count(f => f.Situacion == SituacionReserva.LlegaHoy);
        int salen = todas.Count(f => f.Situacion == SituacionReserva.SaleHoy);
        int enCurso = todas.Count(f => f.Situacion is SituacionReserva.EnCurso or SituacionReserva.LlegaHoy or SituacionReserva.SaleHoy);
        TxtResumenDia.Text = $"Hoy, {DateTime.Today.ToString("d 'de' MMMM", Es)}: {Plural(llegan, "llegada", "llegadas")}, " +
                             $"{Plural(salen, "salida", "salidas")} y {Plural(enCurso, "estancia en curso", "estancias en curso")}.";
    }

    private static string Plural(int n, string singular, string plural) => $"{n} {(n == 1 ? singular : plural)}";

    /// <summary>Muestra y selecciona una reserva concreta (p. ej. justo después de crearla).</summary>
    public void Seleccionar(int id)
    {
        if (!_inicializado) { _inicializado = true; CmbVista.ItemsSource = Vistas; }
        TxtBuscar.Text = "";
        var reserva = ServicioAlojamientos.Reservas.FirstOrDefault(r => r.Id == id);
        CmbVista.SelectedIndex = reserva is not null && new FilaReserva(reserva).EsActiva ? 0 : Vistas.Length - 1;
        Actualizar(id);
    }

    /// <summary>Reservas activas de un alojamiento (p. ej. al intentar eliminarlo).</summary>
    public void MostrarActivasDe(string codigoAlojamiento)
    {
        if (!_inicializado) { _inicializado = true; CmbVista.ItemsSource = Vistas; }
        CmbVista.SelectedIndex = 0;
        TxtBuscar.Text = codigoAlojamiento;
        Actualizar();
    }

    // ───────────────────────── Acciones ─────────────────────────

    private static FilaReserva? FilaDe(object sender) => (sender as FrameworkElement)?.DataContext as FilaReserva;

    private void BtnEditar_Click(object sender, RoutedEventArgs e)
    {
        if (FilaDe(sender) is FilaReserva fila) Editar(fila);
    }

    private void BtnCancelar_Click(object sender, RoutedEventArgs e)
    {
        if (FilaDe(sender) is FilaReserva fila) Cancelar(fila);
    }

    private void BtnRecuperar_Click(object sender, RoutedEventArgs e)
    {
        if (FilaDe(sender) is FilaReserva fila) Recuperar(fila.Reserva);
    }

    private void Tabla_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        // Solo si el doble clic es sobre una fila (no sobre la cabecera ni los botones)
        if (e.OriginalSource is DependencyObject origen && ItemsControl.ContainerFromElement(Tabla, origen) is DataGridRow fila
            && fila.Item is FilaReserva { PuedeEditar: true } reserva)
            Editar(reserva);
    }

    private void Tabla_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (Tabla.SelectedItem is not FilaReserva fila) return;
        if (e.Key == Key.Enter && fila.PuedeEditar) { Editar(fila); e.Handled = true; }
        else if (e.Key == Key.Delete && fila.PuedeCancelar) { Cancelar(fila); e.Handled = true; }
    }

    private void Editar(FilaReserva fila)
    {
        if (ServicioAlojamientos.BuscarAlojamiento(fila.Reserva.CodigoAlojamiento) is null)
        {
            // El alojamiento se eliminó después de hacer la reserva
            ConfirmacionWindow.Informar(Window.GetWindow(this), "Editar reserva",
                "No se puede editar la reserva",
                $"El alojamiento {fila.Reserva.CodigoAlojamiento} ya no existe: se eliminó después de hacer la reserva.",
                "Cancela la reserva y crea una nueva desde «Buscar alojamiento y reservar».");
            return;
        }
        var ventana = new ReservaWindow(fila.Reserva) { Owner = Window.GetWindow(this) };
        if (ventana.ShowDialog() == true)
        {
            Actualizar(fila.Id);
            Aviso.Mostrar($"Reserva {fila.Numero} actualizada.");
        }
    }

    /// <summary>RF-14: confirmación antes de cancelar ("¿Seguro que...?" con Atrás / Confirmar).</summary>
    private void Cancelar(FilaReserva fila)
    {
        var r = fila.Reserva;
        bool confirmar = ConfirmacionWindow.Preguntar(Window.GetWindow(this), "Cancelar reserva",
            "¿Seguro que quieres cancelar la reserva?",
            "El alojamiento quedará libre para esas fechas.",
            $"Reserva {fila.Numero} · {r.Cliente}\n{fila.NombreAlojamiento} ({r.CodigoAlojamiento})\n" +
            $"{r.Entrada.ToString("d MMM", Es)} → {r.Salida.ToString("d MMM yyyy", Es)} · {fila.ImporteTexto}",
            textoConfirmar: "Sí, cancelar reserva", textoAtras: "Atrás");
        if (!confirmar) return;

        ServicioAlojamientos.CancelarReserva(r);
        Actualizar();
        Aviso.Mostrar($"Reserva {fila.Numero} de {r.Cliente} cancelada.", () => Recuperar(r));
    }

    private void Recuperar(Reserva reserva)
    {
        var alojamiento = ServicioAlojamientos.BuscarAlojamiento(reserva.CodigoAlojamiento);
        if (alojamiento is null)
        {
            // El alojamiento se eliminó después de cancelar la reserva
            ConfirmacionWindow.Informar(Window.GetWindow(this), "Recuperar reserva",
                "No se puede recuperar la reserva",
                $"El alojamiento {reserva.CodigoAlojamiento} ya no existe: se eliminó después de cancelar la reserva.",
                "Crea una reserva nueva para el cliente en otro alojamiento desde «Buscar alojamiento y reservar».");
            return;
        }
        var bloquea = ServicioAlojamientos.ReservaQueBloquea(alojamiento, reserva.Entrada, reserva.Salida, reserva.Id);
        if (bloquea is not null)
        {
            ConfirmacionWindow.Informar(Window.GetWindow(this), "Recuperar reserva",
                "No se puede recuperar la reserva",
                "El alojamiento ya está reservado en esas fechas para otro cliente.",
                $"{alojamiento.Nombre} ({alojamiento.Codigo})\n" +
                $"Ocupado del {bloquea.Entrada.ToString("d MMM", Es)} al {bloquea.Salida.ToString("d MMM", Es)} · {bloquea.Cliente}");
            return;
        }

        ServicioAlojamientos.RecuperarReserva(reserva);
        Seleccionar(reserva.Id);
        Aviso.Mostrar($"Reserva #{reserva.Id:000} confirmada de nuevo.");
    }

    /// <summary>
    /// Ir a Alojamientos con unas fechas ya puestas y un aviso que explica el siguiente paso
    /// (antes el botón cambiaba de pantalla sin decir qué hacer).
    /// </summary>
    private void BtnNueva_Click(object sender, RoutedEventArgs e) =>
        (Window.GetWindow(this) as MainWindow)?.IniciarNuevaReserva();
}
