using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using GestionCamping.Modelo;
using GestionCamping.Servicios;
using GestionCamping.Vistas.Modelos;

namespace GestionCamping.Vistas.Paginas;

/// <summary>
/// Bocetos 2, 3 y 4 en una sola pantalla maestro-detalle:
/// filtros de búsqueda (arriba), resultados (izquierda) y ficha del alojamiento (derecha).
/// La lista se actualiza al instante con cada cambio de filtro, sin pulsar "Buscar".
/// Sin fechas muestra el inventario completo; con fechas, la disponibilidad para reservar.
/// Desde aquí el gestor también da de alta, modifica, elimina y cambia el estado de los alojamientos.
/// </summary>
public partial class AlojamientosView : UserControl, ISeccion
{
    private const string TodosTipos = "Todos";
    private const string TodasCategorias = "Todas";
    private const string CualquierZona = "Cualquier zona";
    private const string TextoSinSeleccion = "Selecciona un alojamiento de la lista para ver su ficha.";

    /// <summary>Ancho por debajo del cual los filtros de personas y fechas pasan a una segunda fila.</summary>
    private const double AnchoFiltrosEnUnaFila = 860;

    private static readonly string[] Ordenes = ["Recomendado", "Precio más bajo", "Mayor capacidad", "Código"];

    private bool _inicializado;
    private bool _actualizando;
    private bool _refrescandoLista;
    private int _indiceFoto;

    /// <summary>Código del alojamiento cuya ficha se está viendo (se conserva aunque deje de cumplir los filtros).</summary>
    private string? _codigoFicha;

    public string Titulo => "Alojamientos";

    public string Ayuda =>
        "Alojamientos\n\n" +
        "Sin fechas, la lista muestra todo el inventario con su estado de hoy. Al poner la entrada y la salida se ve la " +
        "disponibilidad y el precio de esa estancia, y se puede reservar.\n" +
        "1. Indica el tipo, la ocupación y, si vas a reservar, las fechas de la estancia. La lista se actualiza al momento.\n" +
        "2. Marca los servicios que necesita el cliente (mascotas, electricidad, sombra...).\n" +
        "3. Selecciona un alojamiento para ver su ficha: fotos, características, tarifas y precio total.\n" +
        "4. Pulsa «Reservar» para registrar la reserva.\n" +
        "• Con fechas, «Solo disponibles» oculta los que no se pueden reservar. Desmárcalo para ver también los ocupados o en reparación y el motivo.\n" +
        "• «Nuevo alojamiento» da de alta una parcela o un bungalow; «Editar» (o Intro / doble clic) modifica sus datos; " +
        "«Eliminar» (o Supr) pide confirmación y se puede deshacer. No se puede eliminar un alojamiento con reservas pendientes.\n" +
        "• «Estado» marca el alojamiento como operativo, pendiente de limpieza o en reparación. Si está pendiente de limpieza o en " +
        "reparación, la ficha muestra un botón para dejarlo operativo con un clic.\n" +
        "• Arrastra la línea entre la lista y la ficha para repartir el ancho.\n" +
        "Las tarifas cambian según la temporada: alta (julio y agosto), media (junio, septiembre y Navidad) y baja.\n\n" +
        "Atajos: Ctrl+N nuevo alojamiento · Intro editar · Supr eliminar · Ctrl+Z deshacer (mientras se ve el aviso) · " +
        "Alt+T tipo · Alt+E entrada · Alt+S salida · Alt+L limpiar filtros";

    public AlojamientosView()
    {
        InitializeComponent();
        InputBindings.Add(new KeyBinding(new RelayCommand(() => BtnNuevo_Click(this, new RoutedEventArgs())), Key.N, ModifierKeys.Control));
        InputBindings.Add(new KeyBinding(new RelayCommand(Aviso.Deshacer), Key.Z, ModifierKeys.Control));
    }

    private void UserControl_Loaded(object sender, RoutedEventArgs e)
    {
        if (_inicializado)
        {
            Actualizar(); // al volver a la sección: puede haber reservas nuevas o canceladas
            return;
        }
        _inicializado = true;

        _actualizando = true;
        CmbTipo.ItemsSource = new[] { TodosTipos, "Parcelas", "Bungalows" };
        RellenarZonas();
        CmbOrden.ItemsSource = Ordenes;
        DpEntrada.DisplayDateStart = DateTime.Today; // no se pueden elegir fechas pasadas (RF-04)
        ValoresIniciales();
        _actualizando = false;

        Actualizar();
    }

    /// <summary>Por defecto, el inventario completo: sin fechas y sin filtros.</summary>
    private void ValoresIniciales()
    {
        CmbTipo.SelectedIndex = 0;
        RellenarCategorias();
        CmbZona.SelectedIndex = 0;
        CmbOrden.SelectedIndex = 0;
        CntAdultos.Valor = 1;
        CntNinos.Valor = 0;
        DpEntrada.SelectedDate = null;
        DpEntrada.Text = "";
        DpSalida.DisplayDateStart = DateTime.Today.AddDays(1);
        DpSalida.SelectedDate = null;
        DpSalida.Text = "";
        foreach (var chk in CasillasServicios) chk.IsChecked = false;
        ChkSoloDisponibles.IsChecked = true; // se aplica en cuanto haya fechas
    }

    private IEnumerable<CheckBox> CasillasServicios => [ChkMascotas, ChkElectricidad, ChkSombra, ChkWifi, ChkAccesible];

    private TipoAlojamiento? TipoSeleccionado => CmbTipo.SelectedIndex switch
    {
        1 => TipoAlojamiento.Parcela,
        2 => TipoAlojamiento.Bungalow,
        _ => null
    };

    // ───────────────────────── Eventos de filtros ─────────────────────────

    private void Filtro_Changed(object? sender, EventArgs e) => Actualizar();

    private void CmbTipo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!_inicializado) return;
        RellenarCategorias();
        Actualizar();
    }

    private void RellenarCategorias()
    {
        var anterior = CmbCategoria.SelectedItem as string;
        var categorias = new[] { TodasCategorias }.Concat(ServicioAlojamientos.Categorias(TipoSeleccionado)).ToList();
        bool estabaActualizando = _actualizando;
        _actualizando = true;
        CmbCategoria.ItemsSource = categorias;
        CmbCategoria.SelectedItem = anterior is not null && categorias.Contains(anterior) ? anterior : TodasCategorias;
        _actualizando = estabaActualizando;
    }

    private void RellenarZonas()
    {
        var anterior = CmbZona.SelectedItem as string;
        var zonas = new[] { CualquierZona }.Concat(ServicioAlojamientos.Zonas).ToList();
        bool estabaActualizando = _actualizando;
        _actualizando = true;
        CmbZona.ItemsSource = zonas;
        CmbZona.SelectedItem = anterior is not null && zonas.Contains(anterior) ? anterior : CualquierZona;
        _actualizando = estabaActualizando;
    }

    private void DpEntrada_SelectedDateChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (DpEntrada.SelectedDate is DateTime entrada)
        {
            // Prevención de errores: la salida siempre queda al menos un día después de la entrada,
            // conservando el número de noches que se había elegido.
            int noches = e.RemovedItems.Count > 0 && e.RemovedItems[0] is DateTime anterior && DpSalida.SelectedDate is DateTime salidaPrevia
                ? Math.Max(1, (salidaPrevia - anterior).Days)
                : 2;

            bool estabaActualizando = _actualizando;
            _actualizando = true;
            DpSalida.DisplayDateStart = entrada.AddDays(1);
            if (DpSalida.SelectedDate is null || DpSalida.SelectedDate <= entrada)
                DpSalida.SelectedDate = entrada.AddDays(noches);
            _actualizando = estabaActualizando;
        }
        Actualizar();
    }

    private void BtnLimpiar_Click(object sender, RoutedEventArgs e)
    {
        _actualizando = true;
        ValoresIniciales();
        _actualizando = false;
        Actualizar();
    }

    private void BtnFechasHoy_Click(object sender, RoutedEventArgs e) => PonerFechas(DateTime.Today, DateTime.Today.AddDays(2));

    private void PonerFechas(DateTime entrada, DateTime salida)
    {
        _actualizando = true;
        DpEntrada.SelectedDate = entrada;
        DpSalida.DisplayDateStart = entrada.AddDays(1);
        DpSalida.SelectedDate = salida;
        _actualizando = false;
        Actualizar();
    }

    /// <summary>Con poco ancho (portátiles), personas y fechas pasan a una segunda fila en lugar de salirse de la tarjeta.</summary>
    private void GridFiltros_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        bool compacto = e.NewSize.Width < AnchoFiltrosEnUnaFila;
        Grid.SetRow(FiltrosEstancia, compacto ? 1 : 0);
        Grid.SetColumn(FiltrosEstancia, compacto ? 0 : 1);
        Grid.SetColumnSpan(FiltrosAlojamiento, compacto ? 2 : 1);
        FiltrosEstancia.Margin = compacto ? new Thickness(0, 10, 0, 0) : new Thickness(0);
    }

    // ───────────────────────── Búsqueda ─────────────────────────

    /// <summary>
    /// Comprueba las fechas. Devuelve el mensaje que se debe mostrar (o null) e indica si es un error.
    /// No poner fechas no es un error: es la forma de ver el inventario completo.
    /// </summary>
    private (string? Mensaje, bool EsError) ValidarFechas(out DateTime? entrada, out DateTime? salida)
    {
        entrada = DpEntrada.SelectedDate?.Date;
        salida = DpSalida.SelectedDate?.Date;

        if (entrada is null && !string.IsNullOrWhiteSpace(DpEntrada.Text))
            return ("La fecha de entrada no es válida. Usa el formato dd/mm/aaaa o elígela en el calendario.", true);
        if (salida is null && !string.IsNullOrWhiteSpace(DpSalida.Text))
            return ("La fecha de salida no es válida. Usa el formato dd/mm/aaaa o elígela en el calendario.", true);
        if (entrada is null && salida is null)
            return ("Sin fechas: se muestran todos los alojamientos con su estado de hoy. Pon la entrada y la salida para ver la disponibilidad y reservar.", false);
        if (entrada is null)
            return ("Indica también la fecha de entrada para ver la disponibilidad.", false);
        if (salida is null)
            return ("Indica también la fecha de salida para ver la disponibilidad.", false);
        if (entrada < DateTime.Today)
            return ("La fecha de entrada no puede ser anterior a hoy.", true);
        if (salida <= entrada)
            return ("La fecha de salida debe ser posterior a la de entrada.", true);
        return (null, false);
    }

    private void Actualizar()
    {
        if (!_inicializado || _actualizando) return;

        // 1) Fechas (RF-04)
        var (mensaje, esError) = ValidarFechas(out var entrada, out var salida);
        bool hayFechas = mensaje is null;
        if (!hayFechas) { entrada = null; salida = null; }
        MostrarMensajeFechas(mensaje, esError);

        // 2) Filtros
        int ocupantes = CntAdultos.Valor + CntNinos.Valor;
        var tipo = TipoSeleccionado;
        var categoria = CmbCategoria.SelectedItem as string;
        var zona = CmbZona.SelectedItem as string;
        var serviciosRequeridos = CasillasServicios.Where(c => c.IsChecked == true).Select(c => (string)c.Tag).ToList();
        ChkSoloDisponibles.IsEnabled = hayFechas;
        ChkSoloDisponibles.ToolTip = hayFechas
            ? "Ocultar los alojamientos que no se pueden reservar en esas fechas (Alt+P)"
            : "Pon unas fechas de entrada y salida para filtrar por disponibilidad";
        bool soloDisponibles = hayFechas && ChkSoloDisponibles.IsChecked == true;

        var resultados = ServicioAlojamientos.Alojamientos
            .Where(a => tipo is null || a.Tipo == tipo)
            .Where(a => categoria is null or TodasCategorias || a.Categoria == categoria)
            .Where(a => zona is null or CualquierZona || a.Zona == zona)
            .Where(a => a.Capacidad >= ocupantes)
            .Where(a => serviciosRequeridos.All(a.Servicios.Contains))
            .Select(a => new ResultadoAlojamiento(a, entrada, salida, ocupantes))
            .Where(r => !soloDisponibles || r.EstaLibre);

        // 3) Orden
        resultados = CmbOrden.SelectedIndex switch
        {
            1 => resultados.OrderBy(r => r.PrecioTotal ?? r.Alojamiento.PrecioBaja),
            2 => resultados.OrderByDescending(r => r.Alojamiento.Capacidad).ThenBy(r => r.Codigo),
            3 => resultados.OrderBy(r => r.Codigo),
            _ => hayFechas
                ? resultados.OrderBy(r => r.EstaLibre ? 0 : 1)
                            .ThenBy(r => r.Alojamiento.Capacidad - ocupantes) // el que mejor se ajusta al grupo
                            .ThenBy(r => r.PrecioTotal ?? r.Alojamiento.PrecioBaja)
                : resultados.OrderBy(r => r.Codigo) // inventario: por código, como en el plano del camping
        };

        var lista = resultados.ToList();

        // 4) Mostrar. Si el alojamiento de la ficha deja de cumplir los filtros, la ficha se vacía con una
        //    explicación en lugar de saltar a otro (el gestor podría creer que sigue viendo el mismo).
        _refrescandoLista = true;
        ListaResultados.ItemsSource = lista;
        var fila = _codigoFicha is null ? lista.FirstOrDefault() : lista.FirstOrDefault(r => r.Codigo == _codigoFicha);
        ListaResultados.SelectedItem = fila;
        _refrescandoLista = false;
        MostrarFicha(fila);
        if (fila is null && _codigoFicha is not null)
        {
            var oculto = ServicioAlojamientos.BuscarAlojamiento(_codigoFicha);
            TxtSinSeleccion.Text = oculto is null
                ? TextoSinSeleccion
                : $"«{oculto.Nombre}» ({oculto.Codigo}) ya no cumple los filtros, por eso no está en la lista.\n" +
                  "Cambia los filtros para volver a verlo o elige otro alojamiento.";
        }

        int total = ServicioAlojamientos.Alojamientos.Count;
        TxtNumResultados.Text = lista.Count switch
        {
            0 => "Ningún alojamiento encontrado",
            1 => $"1 alojamiento (de {total})",
            int n => $"{n} alojamientos (de {total})"
        };
        PanelSinResultados.Visibility = lista.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        ListaResultados.Visibility = lista.Count == 0 ? Visibility.Collapsed : Visibility.Visible;
    }

    private void MostrarMensajeFechas(string? mensaje, bool esError)
    {
        PanelErrorFechas.Visibility = mensaje is null ? Visibility.Collapsed : Visibility.Visible;
        TxtErrorFechas.Text = mensaje ?? "";
        var color = (Brush)FindResource(esError ? "BrushError" : "BrushTextoSecundario");
        TxtErrorFechas.Foreground = color;
        IcoErrorFechas.Foreground = color;
        IcoErrorFechas.Text = esError ? "\uE783" : "\uE946"; // error / información
        BtnFechasHoy.Visibility = mensaje is not null && !esError && DpEntrada.SelectedDate is null
            ? Visibility.Visible : Visibility.Collapsed;
    }

    /// <summary>Selecciona un alojamiento por su código (si cumple los filtros).</summary>
    public void Seleccionar(string codigo)
    {
        _codigoFicha = codigo;
        Actualizar();
        if (ListaResultados.SelectedItem is not null) ListaResultados.ScrollIntoView(ListaResultados.SelectedItem);
    }

    /// <summary>
    /// Viene de «Buscar alojamiento y reservar» (Reservas): pone unas fechas si no las hay y explica
    /// el siguiente paso, en lugar de cambiar de pantalla sin más.
    /// </summary>
    public void IniciarNuevaReserva()
    {
        if (!_inicializado) UserControl_Loaded(this, new RoutedEventArgs());
        if (DpEntrada.SelectedDate is null || DpEntrada.SelectedDate < DateTime.Today)
            PonerFechas(DateTime.Today, DateTime.Today.AddDays(2));
        ChkSoloDisponibles.IsChecked = true;
        Aviso.Mostrar("Para crear la reserva, ajusta las fechas y las personas, elige un alojamiento libre y pulsa «Reservar».");
        Dispatcher.BeginInvoke(() => DpEntrada.Focus());
    }

    // ───────────────────────── Ficha ─────────────────────────

    private ResultadoAlojamiento? Seleccionado => ListaResultados.SelectedItem as ResultadoAlojamiento;

    private void ListaResultados_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_refrescandoLista) return; // Actualizar() decide qué ficha mostrar
        if (Seleccionado is ResultadoAlojamiento r) _codigoFicha = r.Codigo;
        MostrarFicha(Seleccionado);
    }

    private void MostrarFicha(ResultadoAlojamiento? resultado)
    {
        bool mismoAlojamiento = PanelFicha.DataContext is ResultadoAlojamiento anterior && anterior.Codigo == resultado?.Codigo;
        PanelFicha.DataContext = resultado;
        PanelFicha.Visibility = resultado is null ? Visibility.Collapsed : Visibility.Visible;
        TxtSinSeleccion.Visibility = resultado is null ? Visibility.Visible : Visibility.Collapsed;
        TxtSinSeleccion.Text = TextoSinSeleccion;
        if (resultado is null) return;

        if (!mismoAlojamiento)
        {
            ScrollFicha.ScrollToTop(); // solo al cambiar de alojamiento, no al cambiar un filtro
            _indiceFoto = 0;
        }
        _indiceFoto = Math.Min(_indiceFoto, Math.Max(0, resultado.Fotos.Count - 1));
        MostrarFoto();
        ActualizarMotivo(resultado);
        ActualizarEstado(resultado);
        ActualizarBotonResenas(resultado);

        BtnReservar.ToolTip = resultado.SePuedeReservar
            ? $"Crear una reserva de {resultado.Nombre} para estas fechas"
            : !resultado.HayFechas
                ? "Pon unas fechas de entrada y salida válidas para poder reservar"
                : $"No se puede reservar: {resultado.Motivo}";
        BtnEliminar.ToolTip = $"Dar de baja {resultado.Nombre} (Supr). Pide confirmación y se puede deshacer";
    }

    private void ActualizarMotivo(ResultadoAlojamiento r)
    {
        (string fondo, string texto) = r.Disponibilidad switch
        {
            Disponibilidad.Disponible => ("#E8F5E9", "#1B5E20"),
            Disponibilidad.Ocupado => ("#FDECEA", "#B71C1C"),
            Disponibilidad.EnReparacion => ("#ECEFF1", "#37474F"),
            _ => ("#FFF4D6", "#8A5A00")
        };
        PanelMotivo.Background = Pincel(fondo);
        System.Windows.Documents.TextElement.SetForeground(PanelMotivo, Pincel(texto));
    }

    /// <summary>Estado registrado (limpieza o reparación) con la acción directa para dejarlo operativo.</summary>
    private void ActualizarEstado(ResultadoAlojamiento r)
    {
        var estado = r.Alojamiento.Estado;
        PanelEstado.Visibility = estado == EstadoAlojamiento.Operativo ? Visibility.Collapsed : Visibility.Visible;
        bool reparacion = estado == EstadoAlojamiento.EnReparacion;
        PanelEstado.Background = Pincel(reparacion ? "#ECEFF1" : "#FFF4D6");
        var color = Pincel(reparacion ? "#37474F" : "#8A5A00");
        TxtEstado.Foreground = color;
        IcoEstado.Foreground = color;
        IcoEstado.Text = reparacion ? "\uE90F" : "\uE7BA";
        TxtEstado.Text = reparacion
            ? "Estado: en reparación. No se puede reservar hasta que se marque como reparado."
            : "Estado: pendiente de limpieza. Se puede reservar, pero hay que limpiarlo antes de la próxima entrada.";
        BtnMarcarOperativo.Content = reparacion ? "Marcar como reparado" : "Marcar como limpio";
        BtnMarcarOperativo.ToolTip = "Dejar el alojamiento operativo (se puede deshacer)";

        MenuOperativo.IsChecked = estado == EstadoAlojamiento.Operativo;
        MenuLimpieza.IsChecked = estado == EstadoAlojamiento.PendienteLimpieza;
        MenuReparacion.IsChecked = reparacion;
        BtnEstado.ToolTip = $"Estado actual: {Alojamiento.NombreEstado(estado).ToLowerInvariant()}. Pulsa para cambiarlo";
    }

    private static Brush Pincel(string color) => (Brush)new BrushConverter().ConvertFromString(color)!;

    private void MostrarFoto()
    {
        var fotos = Seleccionado?.Fotos ?? [];
        bool hayFotos = fotos.Count > 0;
        bool variasFotos = fotos.Count > 1;

        FotoGaleria.ImageSource = hayFotos ? fotos[_indiceFoto] : null;
        TxtSinFotos.Visibility = hayFotos ? Visibility.Collapsed : Visibility.Visible;
        BtnFotoAnterior.Visibility = variasFotos ? Visibility.Visible : Visibility.Collapsed;
        BtnFotoSiguiente.Visibility = variasFotos ? Visibility.Visible : Visibility.Collapsed;
        ContadorFotos.Visibility = hayFotos ? Visibility.Visible : Visibility.Collapsed;
        TxtContadorFotos.Text = $"{_indiceFoto + 1} / {fotos.Count}";
    }

    private void BtnFotoAnterior_Click(object sender, RoutedEventArgs e) => CambiarFoto(-1);
    private void BtnFotoSiguiente_Click(object sender, RoutedEventArgs e) => CambiarFoto(+1);

    private void CambiarFoto(int paso)
    {
        int n = Seleccionado?.Fotos.Count ?? 0;
        if (n == 0) return;
        _indiceFoto = (_indiceFoto + paso + n) % n; // circular
        MostrarFoto();
    }

    // ───────────────────────── Acciones de consulta ─────────────────────────

    private void BtnReservar_Click(object sender, RoutedEventArgs e)
    {
        if (Seleccionado is not { SePuedeReservar: true } r) return;

        var propietario = Window.GetWindow(this);
        var formulario = new ReservaWindow(r.Alojamiento, r.Entrada, r.Salida, CntAdultos.Valor, CntNinos.Valor)
        {
            Owner = propietario
        };
        if (formulario.ShowDialog() != true || formulario.ReservaGuardada is not Reserva reserva) return;

        Actualizar(); // el alojamiento deja de estar disponible en esas fechas

        // Feedback de la acción realizada (RNF-02) y acceso directo al menú de reservas (RF-12)
        var alojamiento = ServicioAlojamientos.BuscarAlojamiento(reserva.CodigoAlojamiento) ?? r.Alojamiento;
        bool verListado = ConfirmacionWindow.Preguntar(propietario, "Reserva registrada",
            $"Reserva #{reserva.Id:000} registrada",
            "La reserva se ha guardado correctamente.",
            $"{alojamiento.Nombre} ({alojamiento.Codigo})\n{reserva.Cliente} · {reserva.Telefono}\n" +
            $"{reserva.Entrada:dd/MM/yyyy} → {reserva.Salida:dd/MM/yyyy} · {reserva.Noches} noches · {reserva.Importe:#,0.## €}",
            textoConfirmar: "Ver en reservas", textoAtras: "Seguir buscando", destructiva: false, icono: "\uE73E");
        if (verListado) (propietario as MainWindow)?.MostrarReserva(reserva.Id);
    }

    private void BtnEventos_Click(object sender, RoutedEventArgs e)
    {
        if (Seleccionado is not ResultadoAlojamiento r) return;
        var entrada = r.HayFechas ? r.Entrada : null;
        var salida = r.HayFechas ? r.Salida : null;
        new EventosWindow(r.Alojamiento, entrada, salida) { Owner = Window.GetWindow(this) }.ShowDialog();
    }

    private void BtnResenas_Click(object sender, RoutedEventArgs e)
    {
        if (Seleccionado is not ResultadoAlojamiento r) return;
        new ResenasWindow(r.Alojamiento) { Owner = Window.GetWindow(this) }.ShowDialog();
        ActualizarBotonResenas(r); // puede haber reseñas nuevas o eliminadas
    }

    /// <summary>El botón muestra la valoración media para que se vea sin abrir la ventana.</summary>
    private void ActualizarBotonResenas(ResultadoAlojamiento r)
    {
        var resenas = ServicioActividades.ResenasDe(r.Codigo).ToList();
        TxtBtnResenas.Text = resenas.Count == 0
            ? "Reseñas"
            : $"Reseñas · {resenas.Average(x => x.Puntuacion):0.0} ★ ({resenas.Count})";
    }

    // ───────────────────────── Alta, modificación y baja (CRUD) ─────────────────────────

    private void ListaResultados_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (Seleccionado is null) return;
        if (e.Key == Key.Enter) { BtnEditar_Click(sender, e); e.Handled = true; }
        else if (e.Key == Key.Delete) { BtnEliminar_Click(sender, e); e.Handled = true; }
    }

    private void ListaResultados_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        // Solo si el doble clic es sobre un elemento (no sobre la barra de desplazamiento)
        if (e.OriginalSource is DependencyObject origen && ItemsControl.ContainerFromElement(ListaResultados, origen) is ListBoxItem)
            BtnEditar_Click(sender, e);
    }

    private void BtnNuevo_Click(object sender, RoutedEventArgs e)
    {
        var ventana = new AlojamientoWindow { Owner = Window.GetWindow(this) };
        if (ventana.ShowDialog() != true || ventana.AlojamientoGuardado is not Alojamiento nuevo) return;

        // Se quitan los filtros para que el alojamiento nuevo se vea seguro en la lista
        _actualizando = true;
        ValoresIniciales();
        RellenarZonas();
        _actualizando = false;
        Seleccionar(nuevo.Codigo);
        Aviso.Mostrar($"«{nuevo.Nombre}» ({nuevo.Codigo}) dado de alta.", () =>
        {
            // Si mientras tanto se ha reservado, deshacer el alta dejaría reservas sin alojamiento
            if (ServicioAlojamientos.ReservasPendientes(nuevo).Count > 0)
            {
                ConfirmacionWindow.Informar(Window.GetWindow(this), "Deshacer alta",
                    $"No se puede deshacer el alta de «{nuevo.Nombre}»",
                    "Ya tiene reservas. Cancélalas antes si quieres eliminar el alojamiento.");
                return;
            }
            ServicioAlojamientos.EliminarAlojamiento(nuevo);
            RellenarCategorias();
            Actualizar();
            Aviso.Mostrar($"Se ha deshecho el alta de «{nuevo.Nombre}».");
        });
    }

    private void BtnEditar_Click(object sender, RoutedEventArgs e)
    {
        if (Seleccionado is not ResultadoAlojamiento r) return;
        var ventana = new AlojamientoWindow(r.Alojamiento) { Owner = Window.GetWindow(this) };
        if (ventana.ShowDialog() != true) return;

        RellenarCategorias();
        Actualizar();
        Aviso.Mostrar($"Datos de «{r.Alojamiento.Nombre}» actualizados.");
    }

    private void BtnEliminar_Click(object sender, RoutedEventArgs e)
    {
        if (Seleccionado is not ResultadoAlojamiento r) return;
        var a = r.Alojamiento;
        var propietario = Window.GetWindow(this);

        // Con reservas pendientes no se puede eliminar: se ofrece ir a verlas
        var pendientes = ServicioAlojamientos.ReservasPendientes(a);
        if (pendientes.Count > 0)
        {
            string lista = string.Join("\n", pendientes.Take(4).Select(p =>
                $"#{p.Id:000} · {p.Cliente} · {p.Entrada:dd/MM} → {p.Salida:dd/MM}"));
            if (pendientes.Count > 4) lista += $"\n… y {pendientes.Count - 4} más";
            bool ver = ConfirmacionWindow.Preguntar(propietario, "Eliminar alojamiento",
                $"No se puede eliminar «{a.Nombre}»",
                $"Tiene {(pendientes.Count == 1 ? "1 reserva pendiente" : $"{pendientes.Count} reservas pendientes")}. " +
                "Cancélalas o cámbialas de alojamiento (Editar → «Cambiar alojamiento») antes de eliminarlo.",
                lista, textoConfirmar: "Ver sus reservas", textoAtras: "Atrás", destructiva: false, icono: "\uE7BA");
            if (ver) (propietario as MainWindow)?.MostrarReservasDe(a.Codigo);
            return;
        }

        bool confirmar = ConfirmacionWindow.Preguntar(propietario, "Eliminar alojamiento",
            $"¿Seguro que quieres eliminar «{a.Nombre}»?",
            "Dejará de aparecer en la búsqueda y no se podrá reservar. Las reservas pasadas y las reseñas se conservan.",
            $"{a.Codigo} · {a.Tipo} · {a.Categoria}\n{a.Zona} · hasta {a.Capacidad} personas",
            textoConfirmar: "Sí, eliminar alojamiento", textoAtras: "Atrás");
        if (!confirmar) return;

        // La ficha pasa al siguiente de la lista, como en el resto de secciones
        var visibles = ListaResultados.Items.OfType<ResultadoAlojamiento>().ToList();
        int indice = visibles.FindIndex(x => x.Codigo == a.Codigo);
        var siguiente = visibles.Skip(indice + 1).FirstOrDefault() ?? visibles.Take(indice).LastOrDefault();
        _codigoFicha = siguiente?.Codigo;

        int posicion = ServicioAlojamientos.EliminarAlojamiento(a);
        RellenarCategorias();
        RellenarZonas();
        Actualizar();
        Aviso.Mostrar($"«{a.Nombre}» ({a.Codigo}) eliminado.", () =>
        {
            ServicioAlojamientos.DeshacerEliminarAlojamiento(a, posicion);
            RellenarCategorias();
            RellenarZonas();
            Seleccionar(a.Codigo);
            Aviso.Mostrar($"«{a.Nombre}» recuperado.");
        });
    }

    // ───────────────────────── Estado (limpio, en reparación...) ─────────────────────────

    private void BtnEstado_Click(object sender, RoutedEventArgs e)
    {
        MenuEstado.PlacementTarget = BtnEstado;
        MenuEstado.Placement = PlacementMode.Top;
        MenuEstado.IsOpen = true;
    }

    private void MenuEstado_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as MenuItem)?.Tag is string etiqueta && Enum.TryParse<EstadoAlojamiento>(etiqueta, out var estado))
            CambiarEstado(estado);
    }

    private void BtnMarcarOperativo_Click(object sender, RoutedEventArgs e) => CambiarEstado(EstadoAlojamiento.Operativo);

    private void CambiarEstado(EstadoAlojamiento nuevo)
    {
        if (Seleccionado is not ResultadoAlojamiento r || r.Alojamiento.Estado == nuevo) return;
        var a = r.Alojamiento;
        var anterior = a.Estado;

        // Ponerlo en reparación con reservas pendientes tiene consecuencias: se pide confirmación
        var pendientes = ServicioAlojamientos.ReservasPendientes(a);
        if (nuevo == EstadoAlojamiento.EnReparacion && pendientes.Count > 0)
        {
            bool confirmar = ConfirmacionWindow.Preguntar(Window.GetWindow(this), "Poner en reparación",
                $"¿Poner «{a.Nombre}» en reparación?",
                $"Tiene {(pendientes.Count == 1 ? "1 reserva pendiente" : $"{pendientes.Count} reservas pendientes")}: " +
                "tendrás que reubicar a esos clientes en otro alojamiento.",
                string.Join("\n", pendientes.Take(4).Select(p => $"#{p.Id:000} · {p.Cliente} · {p.Entrada:dd/MM} → {p.Salida:dd/MM}")),
                textoConfirmar: "Poner en reparación", textoAtras: "Atrás", destructiva: false, icono: "\uE90F");
            if (!confirmar) return;
        }

        ServicioAlojamientos.CambiarEstado(a, nuevo);
        Actualizar();
        Aviso.Mostrar($"{a.Nombre}: {Alojamiento.NombreEstado(nuevo).ToLowerInvariant()}.", () =>
        {
            ServicioAlojamientos.CambiarEstado(a, anterior);
            Seleccionar(a.Codigo);
            Aviso.Mostrar($"{a.Nombre}: vuelve a estar {Alojamiento.NombreEstado(anterior).ToLowerInvariant()}.");
        });
    }
}
