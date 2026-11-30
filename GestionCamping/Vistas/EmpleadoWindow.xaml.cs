using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using GestionCamping.Modelo;
using GestionCamping.Servicios;
using Microsoft.Win32;

namespace GestionCamping.Vistas;

/// <summary>
/// Boceto 9: alta de empleado (guía o monitor de temporada). También sirve para modificar sus datos.
/// </summary>
public partial class EmpleadoWindow : Window
{
    private readonly Empleado? _original; // null = alta nueva
    private readonly List<ToggleButton> _idiomas = [];
    private readonly List<(DayOfWeek Dia, ToggleButton Boton)> _diasLibres = [];
    private readonly HashSet<Control> _visitados = [];
    private string? _rutaFoto;

    private bool _cargando = true;
    private bool _modificado;
    private bool _guardado;
    private bool _intentoGuardar;

    /// <summary>Empleado dado de alta o modificado (si DialogResult es true).</summary>
    public Empleado? EmpleadoGuardado { get; private set; }

    public EmpleadoWindow() : this(null) { }

    public EmpleadoWindow(Empleado? original)
    {
        InitializeComponent();
        AjustePantalla.Ajustar(this);
        _original = original;

        CmbPuesto.ItemsSource = ServicioActividades.Puestos;
        foreach (var idioma in ServicioActividades.IdiomasDisponibles)
        {
            var boton = new ToggleButton { Content = idioma, Style = (Style)FindResource("CasillaBoton"), ToolTip = $"Habla {idioma.ToLowerInvariant()}" };
            boton.Checked += Idioma_Changed;
            boton.Unchecked += Idioma_Changed;
            _idiomas.Add(boton);
            PanelIdiomas.Children.Add(boton);
        }

        foreach (var (dia, corto, largo) in Modelos.TarjetaActividad.Semana)
        {
            var boton = new ToggleButton
            {
                Content = corto, Style = (Style)FindResource("CasillaBoton"), Width = 44, Padding = new Thickness(0),
                ToolTip = $"No puede trabajar los {largo}{(dia is DayOfWeek.Saturday or DayOfWeek.Sunday ? "s" : "")}"
            };
            System.Windows.Automation.AutomationProperties.SetName(boton, $"No disponible: {largo}");
            boton.Checked += Dato_Changed;
            boton.Unchecked += Dato_Changed;
            _diasLibres.Add((dia, boton));
            PanelDiasLibres.Children.Add(boton);
        }

        if (original is null)
        {
            CmbPuesto.SelectedIndex = 0;
            _idiomas[0].IsChecked = true; // español por defecto
        }
        else
        {
            Title = $"Editar datos · {original.NombreCompleto}";
            TxtTitulo.Text = "Editar datos del empleado";
            TxtSubtitulo.Text = $"{original.NombreCompleto} · de alta desde el {original.FechaAlta:dd/MM/yyyy}. " +
                                "Modifica lo necesario y pulsa «Guardar cambios».";
            TxtBtnGuardar.Text = "Guardar cambios";
            IcoGuardar.Text = "\uE74E";

            TxtNombre.Text = original.Nombre;
            TxtApellidos.Text = original.Apellidos;
            CmbPuesto.SelectedItem = original.Puesto;
            TxtTelefono.Text = original.Telefono;
            TxtTelefono2.Text = original.Telefono2 ?? "";
            TxtEmail.Text = original.Email;
            TxtEmail2.Text = original.Email2 ?? "";
            foreach (var b in _idiomas) b.IsChecked = original.Idiomas.Contains((string)b.Content);
            TxtFormacion.Text = original.Formacion;
            TxtRestricciones.Text = original.Restricciones;
            foreach (var (dia, boton) in _diasLibres) boton.IsChecked = original.DiasNoDisponible.Contains(dia);
            RbManana.IsChecked = original.Turno == Turno.Manana;
            RbTarde.IsChecked = original.Turno == Turno.Tarde;
            RbTodoElDia.IsChecked = original.Turno == Turno.TodoElDia;
            MostrarFoto(original.Foto);
        }

        InputBindings.Add(new KeyBinding(new RelayCommand(() => BtnGuardar_Click(this, new RoutedEventArgs())),
            Key.Enter, ModifierKeys.Control));

        _cargando = false;
        ActualizarResumenDisponibilidad();
        Dispatcher.BeginInvoke(() => TxtNombre.Focus());
    }

    // ───────────────────────── Foto ─────────────────────────

    private void BtnFoto_Click(object sender, RoutedEventArgs e)
    {
        var dialogo = new OpenFileDialog
        {
            Title = "Adjuntar foto del empleado",
            Filter = Imagenes.FiltroImagenes,
            CheckFileExists = true
        };
        if (dialogo.ShowDialog(this) != true) return;

        if (Imagenes.CargarFichero(dialogo.FileName) is null)
        {
            ErrFoto.Text = "No se ha podido abrir la imagen. Elige otro fichero.";
            return;
        }
        MostrarFoto(dialogo.FileName);
        Dato_Changed(sender, e);
    }

    private void BtnQuitarFoto_Click(object sender, RoutedEventArgs e)
    {
        MostrarFoto(null);
        Dato_Changed(sender, e);
    }

    private void MostrarFoto(string? ruta)
    {
        var imagen = Imagenes.CargarFichero(ruta);
        _rutaFoto = imagen is null ? null : ruta;
        ErrFoto.Text = "";
        ImgFoto.ImageSource = imagen;
        MarcoFoto.Visibility = imagen is null ? Visibility.Collapsed : Visibility.Visible;
        PanelSinFoto.Visibility = imagen is null ? Visibility.Visible : Visibility.Collapsed;
        PanelAccionesFoto.Visibility = imagen is null ? Visibility.Collapsed : Visibility.Visible;
        BtnFoto.ToolTip = imagen is null ? "Elegir una foto reciente del empleado (JPG o PNG)" : "Cambiar la foto";
    }

    // ───────────────────────── Cambios y validación ─────────────────────────

    private Turno TurnoMarcado => RbManana.IsChecked == true ? Turno.Manana : RbTarde.IsChecked == true ? Turno.Tarde : Turno.TodoElDia;

    /// <summary>Resumen de la disponibilidad y, al editar, las actividades asignadas que dejarían de encajar.</summary>
    private void ActualizarResumenDisponibilidad()
    {
        var borrador = new Empleado
        {
            DiasNoDisponible = _diasLibres.Where(d => d.Boton.IsChecked == true).Select(d => d.Dia).ToList(),
            Turno = TurnoMarcado
        };
        var choques = _original is null ? [] : ServicioActividades.ActividadesDe(_original)
            .Where(a => borrador.ConflictoCon(a) is not null).Select(a => a.Nombre).ToList();
        TxtResumenDisponibilidad.Text = borrador.ResumenDisponibilidad + "." +
            (choques.Count == 0 ? "" : $"  ⚠ No encaja con actividades que ya tiene asignadas: {string.Join(", ", choques)}.");
        TxtResumenDisponibilidad.Foreground = (Brush)FindResource(choques.Count == 0 ? "BrushTextoSecundario" : "BrushAviso");
    }

    private void Dato_Changed(object? sender, EventArgs e)
    {
        if (_cargando) return;
        ActualizarResumenDisponibilidad();
        _modificado = true;
        if (_intentoGuardar) Validar(mostrar: true);
    }

    private void Idioma_Changed(object sender, RoutedEventArgs e)
    {
        if (_cargando) return;
        if (_idiomas.Any(b => b.IsChecked == true)) ErrIdiomas.Text = "";
        Dato_Changed(sender, e);
    }

    private void Campo_LostFocus(object sender, RoutedEventArgs e)
    {
        // Un campo vacío que solo se ha atravesado (p. ej. el primero, que tiene el foco al abrir) no se marca en rojo:
        // se valida cuando el usuario ha escrito algo en él o al intentar guardar.
        if (sender is Control campo && (campo is not TextBox t || t.Text.Length > 0)) _visitados.Add(campo);
        ValidarCampos(soloVisitados: !_intentoGuardar);
    }

    private List<Control> ValidarCampos(bool soloVisitados)
    {
        var errores = new List<Control>();
        var otros = ServicioActividades.Empleados.Where(m => m != _original).ToList();

        void Comprobar(TextBox campo, TextBlock error, string? mensaje)
        {
            bool mostrar = !soloVisitados || _visitados.Contains(campo);
            error.Text = mostrar ? mensaje ?? "" : "";
            campo.BorderBrush = (Brush)FindResource(mostrar && mensaje is not null ? "BrushError" : "BrushBorde");
            if (mensaje is not null) errores.Add(campo);
        }

        static string Cifras(string t) => new(t.Where(char.IsDigit).ToArray());

        Comprobar(TxtNombre, ErrNombre,
            string.IsNullOrWhiteSpace(TxtNombre.Text) ? "Escribe el nombre."
            : !Validacion.EsNombre(TxtNombre.Text) ? "El nombre debe contener al menos dos letras." : null);

        Comprobar(TxtApellidos, ErrApellidos,
            string.IsNullOrWhiteSpace(TxtApellidos.Text) ? "Escribe al menos un apellido."
            : !Validacion.EsNombre(TxtApellidos.Text) ? "Los apellidos deben contener al menos dos letras." : null);

        var duplicadoTel = otros.FirstOrDefault(m => Cifras(m.Telefono) == Cifras(TxtTelefono.Text));
        Comprobar(TxtTelefono, ErrTelefono,
            string.IsNullOrWhiteSpace(TxtTelefono.Text) ? "El teléfono es obligatorio."
            : !Validacion.EsTelefono(TxtTelefono.Text) ? "Formato no válido. Escribe 9 cifras, por ejemplo 612 345 678."
            : duplicadoTel is not null ? $"Este teléfono ya es de {duplicadoTel.NombreCompleto}." : null);

        var duplicadoEmail = otros.FirstOrDefault(m => string.Equals(m.Email, TxtEmail.Text.Trim(), StringComparison.OrdinalIgnoreCase));
        Comprobar(TxtEmail, ErrEmail,
            string.IsNullOrWhiteSpace(TxtEmail.Text) ? "El correo es obligatorio."
            : !Validacion.EsEmail(TxtEmail.Text) ? "Formato no válido, por ejemplo nombre@correo.es."
            : duplicadoEmail is not null ? $"Este correo ya es de {duplicadoEmail.NombreCompleto}." : null);

        Comprobar(TxtTelefono2, ErrTelefono2,
            !string.IsNullOrWhiteSpace(TxtTelefono2.Text) && !Validacion.EsTelefono(TxtTelefono2.Text)
                ? "Formato no válido. Déjalo vacío si no tiene otro teléfono." : null);

        Comprobar(TxtEmail2, ErrEmail2,
            !string.IsNullOrWhiteSpace(TxtEmail2.Text) && !Validacion.EsEmail(TxtEmail2.Text)
                ? "Formato no válido. Déjalo vacío si no tiene otro correo." : null);

        return errores;
    }

    private Control? Validar(bool mostrar)
    {
        var errores = ValidarCampos(soloVisitados: !mostrar);

        bool hayIdioma = _idiomas.Any(b => b.IsChecked == true);
        if (mostrar) ErrIdiomas.Text = hayIdioma ? "" : "Marca al menos un idioma.";
        if (!hayIdioma) errores.Add(_idiomas[0]);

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

    private void BtnGuardar_Click(object sender, RoutedEventArgs e)
    {
        _intentoGuardar = true;
        if (Validar(mostrar: true) is Control error)
        {
            error.BringIntoView();
            error.Focus();
            return;
        }

        var datos = LeerFormulario();
        if (_original is null)
        {
            ServicioActividades.AltaEmpleado(datos);
            EmpleadoGuardado = datos;
        }
        else
        {
            if (!_modificado) { _guardado = true; DialogResult = false; return; }
            bool confirmar = ConfirmacionWindow.Preguntar(this, "Guardar cambios",
                "¿Guardar los cambios del empleado?",
                "Se sustituirán los datos registrados hasta ahora.",
                $"{datos.NombreCompleto} · {datos.Puesto}\n{datos.Telefono} · {datos.Email}",
                textoConfirmar: "Guardar cambios", textoAtras: "Seguir editando", destructiva: false);
            if (!confirmar) return;
            ServicioActividades.ModificarEmpleado(_original, datos);
            EmpleadoGuardado = _original;
        }

        _guardado = true;
        DialogResult = true;
    }

    private Empleado LeerFormulario()
    {
        var datos = _original?.Copiar() ?? new Empleado();
        datos.Nombre = TxtNombre.Text.Trim();
        datos.Apellidos = TxtApellidos.Text.Trim();
        datos.Puesto = CmbPuesto.SelectedItem as string ?? ServicioActividades.Puestos[0];
        datos.Telefono = TxtTelefono.Text.Trim();
        datos.Telefono2 = string.IsNullOrWhiteSpace(TxtTelefono2.Text) ? null : TxtTelefono2.Text.Trim();
        datos.Email = TxtEmail.Text.Trim();
        datos.Email2 = string.IsNullOrWhiteSpace(TxtEmail2.Text) ? null : TxtEmail2.Text.Trim();
        datos.Idiomas = _idiomas.Where(b => b.IsChecked == true).Select(b => (string)b.Content).ToList();
        datos.Formacion = TxtFormacion.Text.Trim();
        datos.Restricciones = TxtRestricciones.Text.Trim();
        datos.DiasNoDisponible = _diasLibres.Where(d => d.Boton.IsChecked == true).Select(d => d.Dia).ToList();
        datos.Turno = TurnoMarcado;
        datos.Foto = _rutaFoto;
        return datos;
    }

    private void Window_Closing(object? sender, CancelEventArgs e)
    {
        if (_guardado || !_modificado) return;
        bool descartar = ConfirmacionWindow.Preguntar(this, "Descartar cambios",
            _original is null ? "¿Descartar el alta del empleado?" : "¿Descartar los cambios?",
            "Los datos que has escrito se perderán.",
            textoConfirmar: "Descartar", textoAtras: "Seguir editando");
        if (!descartar) e.Cancel = true;
    }

    private void Ayuda_Executed(object sender, ExecutedRoutedEventArgs e) =>
        AyudaWindow.Mostrar(this, _original is null ? "Alta de empleado" : "Editar empleado", """
            • Pulsa el recuadro de la foto para adjuntar una foto reciente (opcional).
            • Nombre, apellidos, puesto, teléfono, correo y al menos un idioma son obligatorios.
            • Los errores se marcan en rojo debajo de cada campo al salir de él.
            • En «Disponibilidad» marca los días que no puede trabajar y su turno (mañana, tarde o todo el día). Al asignarle una actividad que no encaje se mostrará un aviso.
            • En «Otras observaciones» puedes anotar cualquier otra condición; ese texto no se comprueba.
            Atajos: Ctrl+Intro guardar · Esc cerrar sin guardar · Alt+N nombre · Alt+P puesto · F1 ayuda
            """);
}
