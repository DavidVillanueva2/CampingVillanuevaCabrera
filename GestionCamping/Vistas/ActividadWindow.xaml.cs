using System.ComponentModel;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using GestionCamping.Modelo;
using GestionCamping.Servicios;
using GestionCamping.Vistas.Modelos;

namespace GestionCamping.Vistas;

/// <summary>Alta y modificación de una actividad (boceto 7).</summary>
public partial class ActividadWindow : Window
{
    private static readonly CultureInfo Es = new("es-ES");
    private static readonly string[] TextosDestinatarios = ["Todos los públicos", "Adultos", "Niños"];

    private readonly Actividad? _original;
    private readonly List<(DayOfWeek Dia, ToggleButton Boton)> _dias = [];
    private readonly List<(Empleado Empleado, CheckBox Casilla, TextBlock Aviso)> _monitores = [];
    private readonly HashSet<Control> _visitados = [];

    private bool _cargando = true;
    private bool _modificado;
    private bool _guardado;
    private bool _intentoGuardar;

    public Actividad? ActividadGuardada { get; private set; }

    public ActividadWindow() : this(null) { }

    public ActividadWindow(Actividad? original)
    {
        InitializeComponent();
        AjustePantalla.Ajustar(this);
        _original = original;

        CmbDestinatarios.ItemsSource = TextosDestinatarios;
        CmbArea.ItemsSource = ServicioActividades.Areas;
        var horas = Horas(7, 23).ToList();
        CmbHoraInicio.ItemsSource = horas;
        CmbHoraFin.ItemsSource = horas;

        foreach (var (dia, corto, largo) in TarjetaActividad.Semana)
        {
            var boton = new ToggleButton
            {
                Content = corto, Style = (Style)FindResource("CasillaBoton"), Width = 44, Padding = new Thickness(0),
                ToolTip = char.ToUpper(largo[0]) + largo[1..]
            };
            System.Windows.Automation.AutomationProperties.SetName(boton, largo);
            boton.Checked += Dia_Changed;
            boton.Unchecked += Dia_Changed;
            _dias.Add((dia, boton));
            PanelDias.Children.Add(boton);
        }

        foreach (var empleado in ServicioActividades.Empleados.OrderBy(m => m.Nombre))
        {
            var aviso = new TextBlock { FontSize = 12, Foreground = Pincel("#8A5A00"), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(28, 0, 0, 0) };
            var restricciones = empleado.TieneRestricciones ? $"  ·  {empleado.ResumenDisponibilidad}" : "";
            var casilla = new CheckBox
            {
                Margin = new Thickness(0, 6, 0, 2),
                Content = new TextBlock
                {
                    Inlines =
                    {
                        new System.Windows.Documents.Run(empleado.NombreCompleto) { FontWeight = FontWeights.SemiBold },
                        new System.Windows.Documents.Run($"  ·  {empleado.Puesto}{restricciones}") { Foreground = Pincel("#5F6368") }
                    }
                },
                ToolTip = $"Idiomas: {string.Join(", ", empleado.Idiomas)}"
            };
            System.Windows.Automation.AutomationProperties.SetName(casilla, empleado.NombreCompleto);
            casilla.Checked += Monitor_Changed;
            casilla.Unchecked += Monitor_Changed;
            _monitores.Add((empleado, casilla, aviso));
            PanelMonitores.Children.Add(casilla);
            PanelMonitores.Children.Add(aviso);
        }
        if (_monitores.Count == 0)
            PanelMonitores.Children.Add(new TextBlock
            {
                Text = "No hay monitores dados de alta. Puedes guardar la actividad y asignarle un monitor más adelante.",
                Foreground = Pincel("#8A5A00"), TextWrapping = TextWrapping.Wrap
            });

        if (original is null) CargarValoresIniciales();
        else CargarActividad(original);

        InputBindings.Add(new KeyBinding(new RelayCommand(() => BtnGuardar_Click(this, new RoutedEventArgs())),
            Key.Enter, ModifierKeys.Control));

        _cargando = false;
        AjustarCupos();
        ActualizarAyudas();
        Dispatcher.BeginInvoke(() => TxtNombre.Focus());
    }

    private void CargarValoresIniciales()
    {
        CmbDestinatarios.SelectedIndex = 0;
        CmbArea.SelectedIndex = 0;
        DpInicio.SelectedDate = DateTime.Today;
        DpFin.SelectedDate = DateTime.Today.AddMonths(1);
        CmbHoraInicio.SelectedItem = "10:00";
        CmbHoraFin.SelectedItem = "11:00";
        TxtPrecioHora.Text = "";
    }

    private void CargarActividad(Actividad a)
    {
        Title = $"Editar actividad · {a.Nombre}";
        TxtTitulo.Text = "Editar actividad";
        TxtSubtitulo.Text = $"{a.Nombre}. Modifica los datos necesarios y pulsa «Guardar cambios».";
        TxtBtnGuardar.Text = "Guardar cambios";

        TxtNombre.Text = a.Nombre;
        CmbDestinatarios.SelectedIndex = (int)a.Destinatarios;
        CmbArea.SelectedItem = a.Area;
        TxtDescripcion.Text = a.Descripcion;
        TxtMateriales.Text = a.Materiales;
        DpInicio.SelectedDate = a.Inicio;
        DpFin.SelectedDate = a.Fin;
        CmbHoraInicio.SelectedItem = a.HoraInicio.ToString(@"hh\:mm");
        CmbHoraFin.SelectedItem = a.HoraFin.ToString(@"hh\:mm");
        foreach (var (dia, boton) in _dias) boton.IsChecked = a.Dias.Contains(dia);
        CntMaximo.Valor = a.CupoMaximo;
        CntMinimo.Valor = a.CupoMinimo;
        CntInscritos.Maximo = a.CupoMaximo;
        CntInscritos.Valor = a.Inscritos;
        ChkGratuita.IsChecked = a.EsGratuita;
        TxtPrecioHora.Text = a.PrecioHora > 0 ? a.PrecioHora.Value.ToString("0.##", Es) : "";
        TxtPrecioMes.Text = a.PrecioMes > 0 ? a.PrecioMes.Value.ToString("0.##", Es) : "";
        foreach (var (empleado, casilla, _) in _monitores) casilla.IsChecked = a.MonitorIds.Contains(empleado.Id);
        PanelPrecios.IsEnabled = !a.EsGratuita;
    }

    private static IEnumerable<string> Horas(int desde, int hasta)
    {
        for (int h = desde; h <= hasta; h++)
        {
            yield return $"{h:00}:00";
            if (h < hasta) yield return $"{h:00}:30";
        }
    }

    private static Brush Pincel(string color) => (Brush)new BrushConverter().ConvertFromString(color)!;

    // ───────────────────────── Cambios en el formulario ─────────────────────────

    private void Dato_Changed(object? sender, EventArgs e)
    {
        if (_cargando) return;
        _modificado = true;
        ActualizarAyudas();
        if (_intentoGuardar) Validar(mostrar: true);
    }

    private void DpInicio_Changed(object? sender, SelectionChangedEventArgs e)
    {
        // Prevención de errores: la fecha de fin nunca queda antes de la de inicio
        if (!_cargando && DpInicio.SelectedDate is DateTime inicio && (DpFin.SelectedDate is null || DpFin.SelectedDate < inicio))
            DpFin.SelectedDate = inicio;
        if (DpInicio.SelectedDate is DateTime i) DpFin.DisplayDateStart = i;
        Dato_Changed(sender, e);
    }

    private void HoraInicio_Changed(object? sender, SelectionChangedEventArgs e)
    {
        // Mantener la hora de fin después de la de inicio (por defecto, 1 hora más tarde)
        if (!_cargando && CmbHoraInicio.SelectedItem is string hi && CmbHoraFin.SelectedItem is string hf
            && TimeSpan.Parse(hf) <= TimeSpan.Parse(hi))
        {
            var nueva = TimeSpan.Parse(hi).Add(TimeSpan.FromHours(1)).ToString(@"hh\:mm");
            CmbHoraFin.SelectedItem = CmbHoraFin.Items.Contains(nueva) ? nueva : CmbHoraFin.Items[^1];
        }
        Dato_Changed(sender, e);
    }

    private void Dia_Changed(object sender, RoutedEventArgs e)
    {
        if (!_cargando && _dias.Any(d => d.Boton.IsChecked == true)) ErrDias.Text = "";
        Dato_Changed(sender, e);
    }

    private void MarcarDias(params DayOfWeek[] dias)
    {
        foreach (var (dia, boton) in _dias) boton.IsChecked = dias.Contains(dia);
    }

    private void BtnLaborables_Click(object sender, RoutedEventArgs e) =>
        MarcarDias(DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday);

    private void BtnFinSemana_Click(object sender, RoutedEventArgs e) => MarcarDias(DayOfWeek.Saturday, DayOfWeek.Sunday);

    private void BtnTodos_Click(object sender, RoutedEventArgs e) => MarcarDias(Enum.GetValues<DayOfWeek>());

    private void Cupo_Changed(object? sender, EventArgs e)
    {
        if (_cargando) return;
        AjustarCupos();
        Dato_Changed(sender, e);
    }

    /// <summary>Los contadores no permiten combinaciones imposibles (mínimo &gt; máximo, inscritos &gt; máximo).</summary>
    private void AjustarCupos()
    {
        CntMinimo.Maximo = CntMaximo.Valor;
        CntMaximo.Minimo = Math.Max(CntMinimo.Valor, Math.Max(1, CntInscritos.Valor));
        CntInscritos.Maximo = CntMaximo.Valor;
        int faltan = CntMinimo.Valor - CntInscritos.Valor;
        TxtResumenCupo.Text = faltan > 0
            ? $"Faltan {faltan} inscritos para alcanzar el mínimo. Quedan {CntMaximo.Valor - CntInscritos.Valor} plazas libres."
            : $"Se alcanza el mínimo. Quedan {CntMaximo.Valor - CntInscritos.Valor} plazas libres.";
    }

    private void Gratuita_Changed(object sender, RoutedEventArgs e)
    {
        bool gratis = ChkGratuita.IsChecked == true;
        PanelPrecios.IsEnabled = !gratis;
        PanelPrecios.Opacity = gratis ? 0.5 : 1;
        if (gratis) { ErrPrecio.Text = ""; ErrPrecioHora.Text = ""; ErrPrecioMes.Text = ""; }
        Dato_Changed(sender, e);
    }

    private void Monitor_Changed(object sender, RoutedEventArgs e)
    {
        if (!_cargando && _monitores.Any(m => m.Casilla.IsChecked == true)) ErrMonitores.Text = "";
        Dato_Changed(sender, e);
    }

    private void Campo_LostFocus(object sender, RoutedEventArgs e)
    {
        // Un campo vacío que solo se ha atravesado (p. ej. el primero, que tiene el foco al abrir) no se marca en rojo:
        // se valida cuando el usuario ha escrito algo en él o al intentar guardar.
        if (sender is Control campo && (campo is not TextBox t || t.Text.Length > 0)) _visitados.Add(campo);
        Validar(mostrar: _intentoGuardar, soloVisitados: !_intentoGuardar);
    }

    /// <summary>
    /// Resumen del horario y avisos por monitor (no bloquean el guardado): solapamiento con otra actividad
    /// suya y conflicto con su disponibilidad (días que no trabaja o turno).
    /// </summary>
    private void ActualizarAyudas()
    {
        var dias = DiasMarcados();
        TxtResumenHorario.Text = dias.Count == 0 ? "" : $"{TarjetaActividad.TextoDias(dias)}, de {CmbHoraInicio.SelectedItem} a {CmbHoraFin.SelectedItem}.";

        var borrador = LeerFormulario(validado: false);
        foreach (var (empleado, casilla, aviso) in _monitores)
        {
            var avisos = new List<string>();
            if (casilla.IsChecked == true && borrador is not null)
            {
                var choque = ServicioActividades.ActividadesDe(empleado)
                    .Where(a => a != _original)
                    .FirstOrDefault(a => SeSolapan(a, borrador));
                if (choque is not null) avisos.Add($"⚠ Ya imparte «{choque.Nombre}» ({new TarjetaActividad(choque).HorarioTexto}).");
                if (empleado.ConflictoCon(borrador) is string motivo) avisos.Add($"⚠ Según su ficha, {motivo}.");
            }
            aviso.Text = string.Join("\n", avisos);
            aviso.Visibility = avisos.Count == 0 ? Visibility.Collapsed : Visibility.Visible;
        }
    }

    private static bool SeSolapan(Actividad a, Actividad b) =>
        a.Inicio.Date <= b.Fin.Date && b.Inicio.Date <= a.Fin.Date &&
        a.Dias.Intersect(b.Dias).Any() &&
        a.HoraInicio < b.HoraFin && b.HoraInicio < a.HoraFin;

    private List<DayOfWeek> DiasMarcados() => _dias.Where(d => d.Boton.IsChecked == true).Select(d => d.Dia).ToList();

    // ───────────────────────── Validación ─────────────────────────

    private static bool LeerPrecio(string texto, out decimal? precio)
    {
        precio = null;
        if (string.IsNullOrWhiteSpace(texto)) return true;
        var normalizado = texto.Trim().Replace("€", "").Replace('.', ',').Trim();
        if (decimal.TryParse(normalizado, NumberStyles.Number, Es, out var valor) && valor >= 0 && valor <= 9999)
        {
            precio = valor;
            return true;
        }
        return false;
    }

    private Control? Validar(bool mostrar, bool soloVisitados = false)
    {
        var errores = new List<Control>();

        void Comprobar(Control campo, TextBlock error, string? mensaje)
        {
            bool ver = mostrar || (soloVisitados && _visitados.Contains(campo));
            error.Text = ver ? mensaje ?? "" : (mensaje is null ? "" : error.Text);
            if (campo is TextBox caja)
                caja.BorderBrush = (Brush)FindResource(ver && mensaje is not null ? "BrushError" : "BrushBorde");
            if (mensaje is not null) errores.Add(campo);
        }

        Comprobar(TxtNombre, ErrNombre,
            string.IsNullOrWhiteSpace(TxtNombre.Text) ? "Escribe el nombre de la actividad."
            : TxtNombre.Text.Trim().Length < 3 ? "El nombre es demasiado corto."
            : ServicioActividades.Actividades.Any(a => a != _original && string.Equals(a.Nombre, TxtNombre.Text.Trim(), StringComparison.OrdinalIgnoreCase))
                ? "Ya existe una actividad con este nombre." : null);

        Comprobar(TxtDescripcion, ErrDescripcion,
            string.IsNullOrWhiteSpace(TxtDescripcion.Text) ? "Describe brevemente en qué consiste la actividad."
            : TxtDescripcion.Text.Trim().Length < 15 ? "Añade algo más de detalle (al menos 15 caracteres)." : null);

        string? errorFechas =
            DpInicio.SelectedDate is null ? "Indica la fecha de inicio."
            : DpFin.SelectedDate is null ? "Indica la fecha de fin."
            : DpFin.SelectedDate < DpInicio.SelectedDate ? "La fecha de fin no puede ser anterior a la de inicio."
            : CmbHoraInicio.SelectedItem is not string hi || CmbHoraFin.SelectedItem is not string hf ? "Indica la hora de inicio y de fin."
            : TimeSpan.Parse(hf) <= TimeSpan.Parse(hi) ? "La hora de fin debe ser posterior a la de inicio." : null;
        Comprobar(DpInicio, ErrFechas, errorFechas);

        bool hayDias = DiasMarcados().Count > 0;
        if (mostrar) ErrDias.Text = hayDias ? "" : "Marca al menos un día de la semana.";
        if (!hayDias) errores.Add(_dias[0].Boton);

        if (ChkGratuita.IsChecked != true)
        {
            bool okHora = LeerPrecio(TxtPrecioHora.Text, out var hora);
            bool okMes = LeerPrecio(TxtPrecioMes.Text, out var mes);
            Comprobar(TxtPrecioHora, ErrPrecioHora, okHora ? null : "Escribe un importe válido, por ejemplo 6 o 7,50.");
            Comprobar(TxtPrecioMes, ErrPrecioMes, okMes ? null : "Escribe un importe válido, por ejemplo 60.");
            bool sinPrecio = okHora && okMes && (hora ?? 0) == 0 && (mes ?? 0) == 0;
            if (mostrar) ErrPrecio.Text = sinPrecio ? "Indica el precio por hora, por mes o ambos, o marca «Actividad gratuita»." : "";
            if (sinPrecio) errores.Add(TxtPrecioHora);
        }

        bool hayMonitor = _monitores.Count == 0 || _monitores.Any(m => m.Casilla.IsChecked == true);
        if (mostrar) ErrMonitores.Text = hayMonitor ? "" : "Marca al menos un monitor que imparta la actividad.";
        if (!hayMonitor) errores.Add(_monitores[0].Casilla);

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

    // ───────────────────────── Guardar / cerrar ─────────────────────────

    /// <summary>Datos del formulario. Si no se ha validado, devuelve null cuando el horario aún es incompleto.</summary>
    private Actividad? LeerFormulario(bool validado)
    {
        if (DpInicio.SelectedDate is not DateTime inicio || DpFin.SelectedDate is not DateTime fin
            || CmbHoraInicio.SelectedItem is not string hi || CmbHoraFin.SelectedItem is not string hf)
            return validado ? throw new InvalidOperationException("Formulario sin validar") : null;

        var datos = _original?.Copiar() ?? new Actividad();
        datos.Nombre = TxtNombre.Text.Trim();
        datos.Destinatarios = (Destinatarios)Math.Max(0, CmbDestinatarios.SelectedIndex);
        datos.Area = CmbArea.SelectedItem as string ?? ServicioActividades.Areas[0];
        datos.Descripcion = TxtDescripcion.Text.Trim();
        datos.Materiales = TxtMateriales.Text.Trim();
        datos.Inicio = inicio.Date;
        datos.Fin = fin.Date;
        datos.HoraInicio = TimeSpan.Parse(hi);
        datos.HoraFin = TimeSpan.Parse(hf);
        datos.Dias = DiasMarcados();
        datos.CupoMinimo = CntMinimo.Valor;
        datos.CupoMaximo = CntMaximo.Valor;
        datos.Inscritos = CntInscritos.Valor;
        if (ChkGratuita.IsChecked == true)
        {
            datos.PrecioHora = 0;
            datos.PrecioMes = null;
        }
        else
        {
            LeerPrecio(TxtPrecioHora.Text, out var hora);
            LeerPrecio(TxtPrecioMes.Text, out var mes);
            datos.PrecioHora = hora > 0 ? hora : null;
            datos.PrecioMes = mes > 0 ? mes : null;
        }
        datos.MonitorIds = _monitores.Where(m => m.Casilla.IsChecked == true).Select(m => m.Empleado.Id).ToList();
        return datos;
    }

    private void BtnGuardar_Click(object sender, RoutedEventArgs e)
    {
        _intentoGuardar = true;
        if (Validar(mostrar: true) is Control error)
        {
            error.BringIntoView();
            error.Focus();
            return;
        }

        var datos = LeerFormulario(validado: true)!;
        var t = new TarjetaActividad(datos);
        if (_original is null)
        {
            ServicioActividades.AltaActividad(datos);
            ActividadGuardada = datos;
        }
        else
        {
            if (!_modificado) { _guardado = true; DialogResult = false; return; }
            bool confirmar = ConfirmacionWindow.Preguntar(this, "Guardar cambios",
                "¿Guardar los cambios de la actividad?",
                "Se modificará la programación publicada.",
                $"{datos.Nombre} · {t.PrecioTexto}\n{t.HorarioTexto}\n{datos.Area} · {t.MonitoresTexto}",
                textoConfirmar: "Guardar cambios", textoAtras: "Seguir editando", destructiva: false);
            if (!confirmar) return;
            ServicioActividades.ModificarActividad(_original, datos);
            ActividadGuardada = _original;
        }

        _guardado = true;
        DialogResult = true;
    }

    private void Window_Closing(object? sender, CancelEventArgs e)
    {
        if (_guardado || !_modificado) return;
        bool descartar = ConfirmacionWindow.Preguntar(this, "Descartar cambios",
            _original is null ? "¿Descartar la nueva actividad?" : "¿Descartar los cambios?",
            "Los datos que has escrito se perderán.",
            textoConfirmar: "Descartar", textoAtras: "Seguir editando");
        if (!descartar) e.Cancel = true;
    }

    private void Ayuda_Executed(object sender, ExecutedRoutedEventArgs e) =>
        AyudaWindow.Mostrar(this, "Actividad", """
            1. Datos: nombre, destinatarios (adultos, niños o todos), área del camping, descripción y materiales.
            2. Horario: periodo en que se celebra, días de la semana y horas de cada sesión.
            3. Plazas y precio: cupo mínimo y máximo, inscritos, y precio por hora y/o por mes (o gratuita). Los números de los cupos se pueden escribir directamente.
            4. Monitores: quién la imparte. Se avisa si un monitor ya tiene otra actividad a la misma hora o si, según su ficha, no trabaja ese día o en ese turno.
            Atajos: Ctrl+Intro guardar · Esc cerrar sin guardar · Alt+N nombre · Alt+S fecha de inicio · Alt+C cupo mínimo · Alt+G gratuita · F1 ayuda
            """);
}
