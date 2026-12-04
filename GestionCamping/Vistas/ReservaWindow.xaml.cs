using System.ComponentModel;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using GestionCamping.Modelo;
using GestionCamping.Servicios;
using GestionCamping.Vistas.Modelos;

namespace GestionCamping.Vistas;

/// <summary>
/// Boceto 5: formulario de reserva. Sirve tanto para crear una reserva nueva
/// como para editar una existente (botón "Editar" del listado, boceto 6).
/// </summary>
public partial class ReservaWindow : Window
{
    private static readonly CultureInfo Es = new("es-ES");
    private const string SinIndicar = "Sin indicar";
    private const decimal PorcentajeSenal = 0.30m;

    private static readonly string[] MetodosPago = ["Pago en recepción", "Tarjeta (TPV)", "Transferencia bancaria"];
    private static readonly string[] SolicitudesComunes = ["Movilidad reducida", "Llegada tardía (después de las 22:00)"];
    private static readonly string[] SolicitudesBungalow = ["Cuna", "Trona", "Menaje adicional", "Ropa de cama extra"];
    private static readonly string[] SolicitudesParcela = ["Mascota", "Vehículo adicional", "Toma eléctrica adicional"];

    private Alojamiento _alojamiento;            // puede cambiar con «Cambiar alojamiento»
    private readonly Alojamiento _alojamientoInicial;
    private readonly Reserva? _original; // null = reserva nueva
    private readonly List<CheckBox> _casillasSolicitudes = [];

    private bool _cargando = true;
    private bool _modificado;
    private bool _guardado;
    private bool _intentoGuardar; // a partir del primer intento se valida todo en vivo
    private readonly HashSet<Control> _camposVisitados = [];

    /// <summary>Reserva creada o modificada (disponible si DialogResult es true).</summary>
    public Reserva? ReservaGuardada { get; private set; }

    /// <summary>Nueva reserva con los datos elegidos en la búsqueda de alojamientos.</summary>
    public ReservaWindow(Alojamiento alojamiento, DateTime? entrada, DateTime? salida, int adultos, int ninos)
        : this(alojamiento, null)
    {
        DpEntrada.SelectedDate = entrada;
        DpSalida.SelectedDate = salida;
        CntAdultos.Valor = Math.Clamp(adultos, 1, alojamiento.Capacidad);
        CntNinos.Valor = Math.Clamp(ninos, 0, alojamiento.Capacidad - CntAdultos.Valor);
        CmbHoraLlegada.SelectedIndex = 0;
        CmbHoraSalida.SelectedIndex = 0;
        CmbMetodoPago.SelectedIndex = 0;
        FinCarga();
    }

    /// <summary>Edición de una reserva existente.</summary>
    public ReservaWindow(Reserva reserva)
        : this(ServicioAlojamientos.BuscarAlojamiento(reserva.CodigoAlojamiento)!, reserva)
    {
        Title = $"Editar reserva #{reserva.Id:000}";
        TxtTitulo.Text = $"Editar reserva #{reserva.Id:000}";
        TxtSubtitulo.Text = $"Creada el {reserva.FechaCreacion.ToString("d 'de' MMMM 'de' yyyy", Es)}. " +
                            "Modifica los datos necesarios y pulsa «Guardar cambios».";
        TxtBtnConfirmar.Text = "Guardar cambios";

        DpEntrada.SelectedDate = reserva.Entrada;
        DpSalida.SelectedDate = reserva.Salida;
        CntAdultos.Valor = reserva.Adultos;
        CntNinos.Valor = reserva.Ninos;
        CmbHoraLlegada.SelectedItem = reserva.HoraLlegada ?? SinIndicar;
        CmbHoraSalida.SelectedItem = reserva.HoraSalida ?? SinIndicar;
        TxtCliente.Text = reserva.Cliente;
        TxtTelefono.Text = reserva.Telefono;
        TxtTelefono2.Text = reserva.Telefono2 ?? "";
        TxtEmail.Text = reserva.Email ?? "";
        TxtObservaciones.Text = reserva.Observaciones ?? "";
        foreach (var chk in _casillasSolicitudes)
            chk.IsChecked = reserva.Solicitudes.Contains((string)chk.Content);
        CmbMetodoPago.SelectedItem = reserva.MetodoPago;
        ChkSenal.IsChecked = reserva.SenalPagada;
        ChkCondiciones.IsChecked = true; // ya se aceptaron al crearla
        FinCarga();
    }

    private ReservaWindow(Alojamiento alojamiento, Reserva? original)
    {
        InitializeComponent();
        AjustePantalla.Ajustar(this);
        _alojamiento = alojamiento;
        _alojamientoInicial = alojamiento;
        _original = original;

        // Desplegables
        CmbHoraLlegada.ItemsSource = new[] { SinIndicar }.Concat(Horas(12, 23)).ToList();
        CmbHoraSalida.ItemsSource = new[] { SinIndicar }.Concat(Horas(7, 12).Where(h => h != "12:30")).ToList();
        CmbMetodoPago.ItemsSource = MetodosPago;

        RellenarSolicitudes([]);

        // Las fechas no pueden ser pasadas (salvo al editar una estancia que ya ha empezado)
        var minimo = original is not null && original.Entrada.Date < DateTime.Today ? original.Entrada.Date : DateTime.Today;
        DpEntrada.DisplayDateStart = minimo;

        CntAdultos.Maximo = alojamiento.Capacidad;
        CntNinos.Maximo = alojamiento.Capacidad - 1;
        MostrarAlojamiento();

        // Ctrl+Intro guarda desde cualquier campo (también desde Observaciones, que admite Intro)
        InputBindings.Add(new KeyBinding(new RelayCommand(() => BtnConfirmar_Click(this, new RoutedEventArgs())),
            Key.Enter, ModifierKeys.Control));
    }

    /// <summary>Solicitudes especiales según el tipo de alojamiento, conservando las que ya estaban marcadas.</summary>
    private void RellenarSolicitudes(IReadOnlyCollection<string> marcadas)
    {
        _casillasSolicitudes.Clear();
        PanelSolicitudes.Children.Clear();
        var solicitudes = (_alojamiento.Tipo == TipoAlojamiento.Bungalow ? SolicitudesBungalow : SolicitudesParcela)
            .Concat(SolicitudesComunes);
        foreach (var solicitud in solicitudes)
        {
            var chk = new CheckBox { Content = solicitud, Margin = new Thickness(0, 0, 20, 8), IsChecked = marcadas.Contains(solicitud) };
            chk.Checked += Dato_Changed;
            chk.Unchecked += Dato_Changed;
            _casillasSolicitudes.Add(chk);
            PanelSolicitudes.Children.Add(chk);
        }
    }

    // ───────────────────────── Cambiar de alojamiento ─────────────────────────

    private void BtnCambiarAlojamiento_Click(object sender, RoutedEventArgs e)
    {
        if (DpEntrada.SelectedDate is not DateTime entrada || DpSalida.SelectedDate is not DateTime salida || salida <= entrada)
        {
            ConfirmacionWindow.Informar(this, "Cambiar alojamiento", "Primero elige las fechas",
                "Indica unas fechas de entrada y salida válidas para ver qué alojamientos están libres.");
            DpEntrada.Focus();
            return;
        }

        var selector = new SelectorAlojamientoWindow(_alojamiento, entrada, salida, CntAdultos.Valor + CntNinos.Valor, _original?.Id)
        {
            Owner = this
        };
        if (selector.ShowDialog() != true || selector.Elegido is not Alojamiento nuevo) return;

        var marcadas = _casillasSolicitudes.Where(c => c.IsChecked == true).Select(c => (string)c.Content).ToList();
        _alojamiento = nuevo;
        RellenarSolicitudes(marcadas);
        var perdidas = marcadas.Where(m => _casillasSolicitudes.All(c => (string)c.Content != m)).ToList();
        CntAdultos.Maximo = nuevo.Capacidad;
        CntNinos.Maximo = nuevo.Capacidad - 1;
        MostrarAlojamiento();
        AjustarCapacidad();

        bool vuelve = nuevo == _alojamientoInicial;
        TxtCambioAlojamiento.Text = vuelve ? "" :
            $"Antes: {_alojamientoInicial.Nombre} ({_alojamientoInicial.Codigo}). El precio se ha recalculado con las tarifas del nuevo alojamiento." +
            (perdidas.Count > 0 ? $" Se han quitado las solicitudes que no aplican: {string.Join(", ", perdidas).ToLower(Es)}." : "");
        TxtCambioAlojamiento.Visibility = vuelve ? Visibility.Collapsed : Visibility.Visible;
        Dato_Changed(sender, e);
    }

    private void FinCarga()
    {
        _cargando = false;
        AjustarCapacidad();
        ActualizarResumen();
        Dispatcher.BeginInvoke(() => (_original is null ? (Control)TxtCliente : DpEntrada).Focus());
    }

    private static IEnumerable<string> Horas(int desde, int hasta)
    {
        for (int h = desde; h <= hasta; h++)
        {
            yield return $"{h:00}:00";
            yield return $"{h:00}:30";
        }
    }

    // ───────────────────────── Cambios en el formulario ─────────────────────────

    private void Dato_Changed(object? sender, EventArgs e)
    {
        if (_cargando) return;
        _modificado = true;
        ActualizarResumen();
        if (_intentoGuardar) Validar(mostrar: true);
        else ValidarFechasEnVivo(); // la disponibilidad se comprueba siempre al momento
    }

    private void DpEntrada_SelectedDateChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (!_cargando && DpEntrada.SelectedDate is DateTime entrada)
        {
            // Prevención de errores: mantener la salida después de la entrada conservando las noches
            int noches = e.RemovedItems.Count > 0 && e.RemovedItems[0] is DateTime anterior && DpSalida.SelectedDate is DateTime salida
                ? Math.Max(1, (salida - anterior).Days)
                : 1;
            if (DpSalida.SelectedDate is null || DpSalida.SelectedDate <= entrada)
                DpSalida.SelectedDate = entrada.AddDays(noches);
        }
        if (DpEntrada.SelectedDate is DateTime e2) DpSalida.DisplayDateStart = e2.AddDays(1);
        Dato_Changed(sender, e);
    }

    private void Ocupantes_Changed(object? sender, EventArgs e)
    {
        if (_cargando) return; // el XAML asigna los valores iniciales antes de que exista el alojamiento
        AjustarCapacidad();
        Dato_Changed(sender, e);
    }

    /// <summary>Los contadores nunca permiten superar la capacidad del alojamiento.</summary>
    private void AjustarCapacidad()
    {
        int capacidad = _alojamiento.Capacidad;
        CntAdultos.Maximo = Math.Max(1, capacidad - CntNinos.Valor);
        CntNinos.Maximo = Math.Max(0, capacidad - CntAdultos.Valor);
        int personas = CntAdultos.Valor + CntNinos.Valor;
        TxtCapacidad.Text = personas >= capacidad
            ? $"Capacidad máxima alcanzada ({capacidad} personas)."
            : $"Capacidad máxima del alojamiento: {capacidad} personas.";
    }

    private void Condiciones_Changed(object sender, RoutedEventArgs e)
    {
        if (ChkCondiciones.IsChecked == true) ErrCondiciones.Text = "";
        Dato_Changed(sender, e);
    }

    private void Campo_LostFocus(object sender, RoutedEventArgs e)
    {
        // Se valida al salir de cada campo (no mientras se escribe, para no "regañar" antes de tiempo)
        // Un campo vacío que solo se ha atravesado (p. ej. el primero, que tiene el foco al abrir) no se marca en rojo:
        // se valida cuando el usuario ha escrito algo en él o al intentar guardar.
        if (sender is Control campo && (campo is not TextBox t || t.Text.Length > 0)) _camposVisitados.Add(campo);
        ValidarCampos(soloVisitados: !_intentoGuardar);
    }

    private void ValidarFechasEnVivo()
    {
        if (!_cargando) ErrFechas.Text = ErrorFechas() ?? "";
    }

    // ───────────────────────── Validación ─────────────────────────

    private string? ErrorFechas()
    {
        var entrada = DpEntrada.SelectedDate;
        var salida = DpSalida.SelectedDate;
        if (entrada is null) return "Indica la fecha de entrada.";
        if (salida is null) return "Indica la fecha de salida.";
        if (salida <= entrada) return "La fecha de salida debe ser posterior a la de entrada.";
        if (entrada < DpEntrada.DisplayDateStart) return "La fecha de entrada no puede ser anterior a hoy.";

        var resultado = Consultar();
        if (resultado is { SePuedeReservar: false }) return resultado.Motivo;
        return null;
    }

    /// <summary>Valida los datos del titular. Devuelve los campos con error en orden de aparición.</summary>
    private List<Control> ValidarCampos(bool soloVisitados)
    {
        var errores = new List<Control>();

        void Comprobar(TextBox campo, TextBlock error, string? mensaje)
        {
            bool mostrar = !soloVisitados || _camposVisitados.Contains(campo);
            error.Text = mostrar ? mensaje ?? "" : "";
            campo.BorderBrush = (Brush)FindResource(mostrar && mensaje is not null ? "BrushError" : "BrushBorde");
            if (mensaje is not null) errores.Add(campo);
        }

        Comprobar(TxtCliente, ErrCliente,
            string.IsNullOrWhiteSpace(TxtCliente.Text) ? "Escribe el nombre y apellidos del titular."
            : !Validacion.EsNombre(TxtCliente.Text) ? "El nombre debe contener al menos dos letras." : null);

        Comprobar(TxtTelefono, ErrTelefono,
            string.IsNullOrWhiteSpace(TxtTelefono.Text) ? "El teléfono es obligatorio para contactar con el cliente."
            : !Validacion.EsTelefono(TxtTelefono.Text) ? "Formato no válido. Escribe 9 cifras, por ejemplo 612 345 678." : null);

        Comprobar(TxtTelefono2, ErrTelefono2,
            !string.IsNullOrWhiteSpace(TxtTelefono2.Text) && !Validacion.EsTelefono(TxtTelefono2.Text)
                ? "Formato no válido. Déjalo vacío si no hay un segundo teléfono." : null);

        Comprobar(TxtEmail, ErrEmail,
            !string.IsNullOrWhiteSpace(TxtEmail.Text) && !Validacion.EsEmail(TxtEmail.Text)
                ? "Formato no válido, por ejemplo nombre@correo.es. Déjalo vacío si no lo tienes." : null);

        return errores;
    }

    /// <summary>Validación completa. Devuelve el primer control con error (o null si todo es correcto).</summary>
    private Control? Validar(bool mostrar)
    {
        var errores = new List<Control>();

        var errorFechas = ErrorFechas();
        if (mostrar) ErrFechas.Text = errorFechas ?? "";
        if (errorFechas is not null) errores.Add(DpEntrada);

        errores.AddRange(ValidarCampos(soloVisitados: !mostrar));

        bool condiciones = ChkCondiciones.IsChecked == true;
        if (mostrar) ErrCondiciones.Text = condiciones ? "" : "Debes confirmar que el cliente acepta las condiciones.";
        if (!condiciones) errores.Add(ChkCondiciones);

        if (mostrar)
        {
            bool hay = errores.Count > 0;
            TxtResumenErrores.Text = !hay ? "" : errores.Count == 1
                ? "Revisa el campo marcado en rojo."
                : $"Revisa los {errores.Count} campos marcados en rojo.";
            IcoResumenErrores.Visibility = hay ? Visibility.Visible : Visibility.Collapsed;
            TxtObligatorios.Visibility = hay ? Visibility.Collapsed : Visibility.Visible;
        }
        return errores.FirstOrDefault();
    }

    // ───────────────────────── Resumen y precio ─────────────────────────

    private ResultadoAlojamiento? Consultar()
    {
        var entrada = DpEntrada.SelectedDate;
        var salida = DpSalida.SelectedDate;
        if (entrada is null || salida is null || salida <= entrada) return null;
        return new ResultadoAlojamiento(_alojamiento, entrada, salida, CntAdultos.Valor + CntNinos.Valor, _original?.Id);
    }

    private void MostrarAlojamiento()
    {
        var resultado = new ResultadoAlojamiento(_alojamiento, null, null, 1);
        TxtAlojamiento.Text = _alojamiento.Nombre;
        TxtAlojamientoDetalle.Text = $"{_alojamiento.Codigo} · {resultado.TipoCategoria} · {_alojamiento.Zona}";
        IcoAlojamiento.Text = resultado.Icono;
        IlustracionAlojamiento.Background = new LinearGradientBrush(
            (Color)ColorConverter.ConvertFromString(resultado.EsBungalow ? "#FFCC80" : "#A5D6A7"),
            (Color)ColorConverter.ConvertFromString(resultado.EsBungalow ? "#8D6E63" : "#2E7D32"), 45);
        if (resultado.Miniatura is ImageSource foto)
        {
            FotoAlojamiento.Background = new ImageBrush(foto) { Stretch = Stretch.UniformToFill };
            FotoAlojamiento.Visibility = Visibility.Visible;
        }
        else
        {
            FotoAlojamiento.Visibility = Visibility.Collapsed;
        }
    }

    private void ActualizarResumen()
    {
        if (_cargando) return;
        var entrada = DpEntrada.SelectedDate;
        var salida = DpSalida.SelectedDate;
        int personas = CntAdultos.Valor + CntNinos.Valor;

        TxtResumenEntrada.Text = entrada?.ToString("ddd d MMM yyyy", Es) ?? "—";
        TxtResumenSalida.Text = salida?.ToString("ddd d MMM yyyy", Es) ?? "—";
        TxtResumenHoraLlegada.Text = CmbHoraLlegada.SelectedItem is string hl && hl != SinIndicar ? $"hacia las {hl}" : "";
        TxtResumenHoraSalida.Text = CmbHoraSalida.SelectedItem is string hs && hs != SinIndicar ? $"hacia las {hs}" : "";

        var resultado = Consultar();
        string textoPersonas = $"{CntAdultos.Valor} {(CntAdultos.Valor == 1 ? "adulto" : "adultos")}" +
                               (CntNinos.Valor > 0 ? $" y {CntNinos.Valor} {(CntNinos.Valor == 1 ? "niño" : "niños")}" : "");
        TxtResumenNochesPersonas.Text = resultado is null ? textoPersonas : $"{resultado.PrecioSecundario} · {textoPersonas}";

        // Disponibilidad (feedback inmediato)
        (string fondo, string color, string icono, string texto) = resultado switch
        {
            null => ("#F6F8F4", "#5F6368", "\uE946", "Elige unas fechas válidas para comprobar la disponibilidad."),
            { SePuedeReservar: true, Disponibilidad: Disponibilidad.PendienteLimpieza } => ("#FFF4D6", "#8A5A00", "\uE7BA", resultado.Motivo),
            { SePuedeReservar: true } => ("#E8F5E9", "#1B5E20", "\uE73E", "Disponible en estas fechas."),
            _ => ("#FDECEA", "#B71C1C", "\uE711", resultado.Motivo)
        };
        PanelDisponibilidad.Background = (Brush)new BrushConverter().ConvertFromString(fondo)!;
        var pincel = (Brush)new BrushConverter().ConvertFromString(color)!;
        IcoDisponibilidad.Foreground = pincel;
        IcoDisponibilidad.Text = icono;
        TxtDisponibilidad.Foreground = pincel;
        TxtDisponibilidad.Text = texto;

        // Desglose por temporadas
        if (resultado is null)
        {
            ListaDesglose.ItemsSource = null;
            TxtTotal.Text = "—";
            TxtSenal.Text = "";
            TxtSenalCheck.Text = "Señal del 30 % abonada";
            return;
        }

        var desglose = Enumerable.Range(0, resultado.Noches)
            .Select(i => entrada!.Value.Date.AddDays(i))
            .GroupBy(Tarifas.TemporadaDe)
            .Select(g => new
            {
                Concepto = $"{g.Count()} {(g.Count() == 1 ? "noche" : "noches")} × {_alojamiento.PrecioPara(g.Key).ToString("#,0.##", Es)} € ({Tarifas.Nombre(g.Key).ToLower(Es)})",
                // Mismo formato que el total para que la suma cuadre con decimales (22,50 €)
                Importe = (g.Count() * _alojamiento.PrecioPara(g.Key)).ToString("#,0.## €", Es)
            }).ToList();
        ListaDesglose.ItemsSource = desglose;

        decimal total = resultado.PrecioTotal ?? 0;
        decimal senal = Math.Round(total * PorcentajeSenal, 2);
        TxtTotal.Text = total.ToString("#,0.## €", Es);
        TxtSenal.Text = ChkSenal.IsChecked == true
            ? $"Señal abonada: {senal:#,0.##} € · Pendiente: {total - senal:#,0.##} €"
            : $"Señal (30 %): {senal:#,0.##} € · pendiente de pago";
        TxtSenalCheck.Text = $"Señal del 30 % abonada ({senal:#,0.##} €)";
    }

    // ───────────────────────── Guardar / cerrar ─────────────────────────

    private void BtnConfirmar_Click(object sender, RoutedEventArgs e)
    {
        _intentoGuardar = true;
        var primerError = Validar(mostrar: true);
        if (primerError is not null)
        {
            primerError.BringIntoView();
            primerError.Focus();
            return;
        }

        var datos = LeerFormulario();

        if (_original is not null)
        {
            if (!_modificado) { _guardado = true; DialogResult = false; return; }
            bool confirmar = ConfirmacionWindow.Preguntar(this, "Guardar cambios",
                "¿Guardar los cambios de la reserva?",
                "Se modificarán los datos de la reserva existente.",
                Detalle(datos), textoConfirmar: "Guardar cambios", textoAtras: "Seguir editando", destructiva: false);
            if (!confirmar) return;

            ServicioAlojamientos.ModificarReserva(_original, datos);
            ReservaGuardada = _original;
        }
        else
        {
            ServicioAlojamientos.CrearReserva(datos);
            ReservaGuardada = datos;
        }

        _guardado = true;
        DialogResult = true;
    }

    private Reserva LeerFormulario()
    {
        var datos = _original?.Copiar() ?? new Reserva();
        datos.CodigoAlojamiento = _alojamiento.Codigo;
        datos.Entrada = DpEntrada.SelectedDate!.Value.Date;
        datos.Salida = DpSalida.SelectedDate!.Value.Date;
        datos.Adultos = CntAdultos.Valor;
        datos.Ninos = CntNinos.Valor;
        datos.HoraLlegada = CmbHoraLlegada.SelectedItem is string hl && hl != SinIndicar ? hl : null;
        datos.HoraSalida = CmbHoraSalida.SelectedItem is string hs && hs != SinIndicar ? hs : null;
        datos.Cliente = TxtCliente.Text.Trim();
        datos.Telefono = TxtTelefono.Text.Trim();
        datos.Telefono2 = string.IsNullOrWhiteSpace(TxtTelefono2.Text) ? null : TxtTelefono2.Text.Trim();
        datos.Email = string.IsNullOrWhiteSpace(TxtEmail.Text) ? null : TxtEmail.Text.Trim();
        datos.Solicitudes = _casillasSolicitudes.Where(c => c.IsChecked == true).Select(c => (string)c.Content).ToList();
        datos.Observaciones = string.IsNullOrWhiteSpace(TxtObservaciones.Text) ? null : TxtObservaciones.Text.Trim();
        datos.MetodoPago = CmbMetodoPago.SelectedItem as string ?? MetodosPago[0];
        datos.SenalPagada = ChkSenal.IsChecked == true;
        datos.Importe = Tarifas.PrecioEstancia(_alojamiento, datos.Entrada, datos.Salida);
        return datos;
    }

    private string Detalle(Reserva r) =>
        $"{_alojamiento.Nombre} ({_alojamiento.Codigo})" +
        (_alojamiento != _alojamientoInicial ? $" · antes {_alojamientoInicial.Codigo}\n" : "\n") +
        $"{r.Entrada.ToString("d MMM", Es)} → {r.Salida.ToString("d MMM yyyy", Es)} · {r.Noches} noches · {r.Ocupantes} personas\n" +
        $"{r.Cliente} · {r.Telefono}\nTotal: {r.Importe:#,0.## €}";

    private void Window_Closing(object? sender, CancelEventArgs e)
    {
        if (_guardado || !_modificado) return;

        // Prevención de pérdida de datos
        bool descartar = ConfirmacionWindow.Preguntar(this, "Descartar cambios",
            _original is null ? "¿Descartar la reserva?" : "¿Descartar los cambios?",
            "Has introducido datos que todavía no se han guardado. Si sales ahora se perderán.",
            textoConfirmar: "Descartar", textoAtras: "Seguir editando");
        if (!descartar) e.Cancel = true;
    }

    private void Ayuda_Executed(object sender, ExecutedRoutedEventArgs e) =>
        AyudaWindow.Mostrar(this, "Formulario de reserva", """
            1. Estancia: fechas, número de personas (no puede superar la capacidad) y horas estimadas. El número de personas se puede escribir o cambiar con las flechas.
            2. Titular: nombre y teléfono son obligatorios; el email y el segundo teléfono, opcionales.
            3. Solicitudes especiales: marca lo que necesite el cliente y añade observaciones.
            4. Pago: método de pago y si ya ha abonado la señal. Es obligatorio confirmar que el cliente acepta las condiciones.
            A la derecha verás la disponibilidad y el precio, que se actualizan al momento.
            • «Cambiar alojamiento» mueve la reserva a otro alojamiento libre en esas fechas (por ejemplo, otra parcela), sin perder los datos del cliente ni el número de reserva.
            Atajos: Ctrl+Intro guardar · Esc cancelar · Alt+D entrada · Alt+H salida · Alt+U adultos · Alt+N nombre · Alt+B cambiar alojamiento · F1 ayuda
            """);
}

/// <summary>Comando sencillo para asociar atajos de teclado a una acción.</summary>
public class RelayCommand(Action accion) : ICommand
{
    public event EventHandler? CanExecuteChanged { add { } remove { } }
    public bool CanExecute(object? parameter) => true;
    public void Execute(object? parameter) => accion();
}
