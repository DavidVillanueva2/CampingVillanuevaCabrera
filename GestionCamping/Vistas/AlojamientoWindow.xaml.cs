using System.Collections.ObjectModel;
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
using Microsoft.Win32;

namespace GestionCamping.Vistas;

/// <summary>
/// Alta y modificación de una parcela o un bungalow (CRUD de alojamientos que pide el enunciado).
/// Sigue el patrón de formulario del resto de la aplicación: pasos numerados, validación en línea,
/// resumen de errores, confirmación al guardar cambios y aviso al cerrar con datos sin guardar.
/// </summary>
public partial class AlojamientoWindow : Window
{
    private static readonly CultureInfo Es = new("es-ES");
    private static readonly string[] Tipos = ["Parcela", "Bungalow"];

    /// <summary>Foto de la galería tal y como se muestra en el formulario.</summary>
    public record FotoGaleria(string Ruta, string Nombre, ImageSource? Imagen, bool EsPortada);

    private readonly Alojamiento? _original; // null = alta nueva
    private readonly List<ToggleButton> _servicios = [];
    private readonly ObservableCollection<FotoGaleria> _fotos = [];
    private readonly HashSet<Control> _visitados = [];
    private string _codigoSugerido = "";

    private bool _cargando = true;
    private bool _modificado;
    private bool _guardado;
    private bool _intentoGuardar;

    /// <summary>Alojamiento creado o modificado (si DialogResult es true).</summary>
    public Alojamiento? AlojamientoGuardado { get; private set; }

    public AlojamientoWindow() : this(null) { }

    public AlojamientoWindow(Alojamiento? original)
    {
        InitializeComponent();
        AjustePantalla.Ajustar(this);
        _original = original;

        CmbTipo.ItemsSource = Tipos;
        var zonas = ServicioAlojamientos.Zonas.ToList();
        if (original is not null && !zonas.Contains(original.Zona)) zonas.Add(original.Zona);
        CmbZona.ItemsSource = zonas;
        ListaFotos.ItemsSource = _fotos;

        if (original is null)
        {
            CmbTipo.SelectedIndex = 0;
            CmbZona.SelectedIndex = 0;
            PrepararTipo();
            _codigoSugerido = ServicioAlojamientos.SiguienteCodigo(TipoAlojamiento.Parcela);
            TxtCodigo.Text = _codigoSugerido;
        }
        else
        {
            CargarAlojamiento(original);
        }

        InputBindings.Add(new KeyBinding(new RelayCommand(() => BtnGuardar_Click(this, new RoutedEventArgs())),
            Key.Enter, ModifierKeys.Control));

        _cargando = false;
        ActualizarAvisos();
        Dispatcher.BeginInvoke(() => (original is null ? TxtNombre : (Control)TxtNombre).Focus());
    }

    private void CargarAlojamiento(Alojamiento a)
    {
        Title = $"Editar alojamiento · {a.Nombre}";
        TxtTitulo.Text = "Editar alojamiento";
        TxtSubtitulo.Text = $"{a.Codigo} · {a.Nombre}. Modifica lo necesario y pulsa «Guardar cambios».";
        TxtBtnGuardar.Text = "Guardar cambios";
        IcoGuardar.Text = "\uE74E";

        // El código identifica al alojamiento en reservas y reseñas: no se cambia
        TxtCodigo.Text = a.Codigo;
        TxtCodigo.IsReadOnly = true;
        TxtCodigo.Background = (Brush)FindResource("BrushFondo");
        TxtCodigo.ToolTip = "El código no se puede cambiar porque lo usan las reservas y las reseñas";

        CmbTipo.SelectedIndex = (int)a.Tipo;
        PrepararTipo();
        TxtNombre.Text = a.Nombre;
        TxtCategoria.Text = a.Categoria;
        CmbZona.SelectedItem = a.Zona;
        TxtSuperficie.Text = a.Superficie.ToString("0.##", Es);
        CntCapacidad.Valor = a.Capacidad;
        if (a.Habitaciones is int h) CntHabitaciones.Valor = h;
        if (a.Banos is int b) CntBanos.Valor = b;
        TxtPrecioBaja.Text = a.PrecioBaja.ToString("0.##", Es);
        TxtPrecioMedia.Text = a.PrecioMedia.ToString("0.##", Es);
        TxtPrecioAlta.Text = a.PrecioAlta.ToString("0.##", Es);
        ChkEstanciaMinima.IsChecked = a.EstanciaMinima is not null;
        CntEstanciaMinima.IsEnabled = a.EstanciaMinima is not null;
        if (a.EstanciaMinima is int minimo) CntEstanciaMinima.Valor = minimo;
        RbOperativo.IsChecked = a.Estado == EstadoAlojamiento.Operativo;
        RbLimpieza.IsChecked = a.Estado == EstadoAlojamiento.PendienteLimpieza;
        RbReparacion.IsChecked = a.Estado == EstadoAlojamiento.EnReparacion;
        foreach (var boton in _servicios) boton.IsChecked = a.Servicios.Contains((string)boton.Content);
        // Servicios que no están en la lista estándar: se añaden para no perderlos al guardar
        foreach (var extra in a.Servicios.Where(s => _servicios.All(b => (string)b.Content != s)))
            AnadirServicio(extra).IsChecked = true;
        TxtDescripcion.Text = a.Descripcion;
        foreach (var foto in a.Fotos) _fotos.Add(new FotoGaleria(foto, NombreFoto(foto), ResultadoAlojamiento.CargarFoto(foto), false));
        RefrescarFotos();
    }

    private TipoAlojamiento Tipo => CmbTipo.SelectedIndex == 1 ? TipoAlojamiento.Bungalow : TipoAlojamiento.Parcela;

    // ───────────────────────── Tipo: servicios, categorías y código ─────────────────────────

    private void CmbTipo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_cargando) return;
        PrepararTipo();
        // Si el código era el sugerido, se sugiere el del nuevo tipo (P-.. o B-..)
        if (_original is null && TxtCodigo.Text == _codigoSugerido)
        {
            _codigoSugerido = ServicioAlojamientos.SiguienteCodigo(Tipo);
            TxtCodigo.Text = _codigoSugerido;
        }
        Dato_Changed(sender, e);
    }

    /// <summary>Servicios, sugerencias de categoría y campos que dependen del tipo.</summary>
    private void PrepararTipo()
    {
        var marcados = _servicios.Where(b => b.IsChecked == true).Select(b => (string)b.Content).ToHashSet();
        _servicios.Clear();
        PanelServicios.Children.Clear();
        foreach (var servicio in ServicioAlojamientos.ServiciosPosibles(Tipo))
            AnadirServicio(servicio).IsChecked = marcados.Contains(servicio);

        PanelSugerenciasCategoria.Children.Clear();
        PanelSugerenciasCategoria.Children.Add(new TextBlock
        {
            Text = "Sugerencias:", FontSize = 12, Foreground = (Brush)FindResource("BrushTextoSecundario"),
            Margin = new Thickness(0, 0, 8, 0), VerticalAlignment = VerticalAlignment.Center
        });
        foreach (var categoria in ServicioAlojamientos.Categorias(Tipo))
        {
            var enlace = new Button
            {
                Content = categoria, Style = (Style)FindResource("BotonEnlace"), FontSize = 12, Margin = new Thickness(0, 0, 10, 0),
                ToolTip = $"Usar la categoría «{categoria}»"
            };
            enlace.Click += (_, _) => { TxtCategoria.Text = categoria; TxtCategoria.Focus(); TxtCategoria.CaretIndex = categoria.Length; };
            PanelSugerenciasCategoria.Children.Add(enlace);
        }

        bool bungalow = Tipo == TipoAlojamiento.Bungalow;
        PanelHabitaciones.Visibility = bungalow ? Visibility.Visible : Visibility.Collapsed;
        PanelBanos.Visibility = bungalow ? Visibility.Visible : Visibility.Collapsed;
        TxtAyudaServicios.Text = bungalow
            ? "Marca el equipamiento del bungalow. Se podrá filtrar por estos servicios en la búsqueda."
            : "Marca las tomas y servicios de la parcela. Se podrá filtrar por estos servicios en la búsqueda.";
    }

    private ToggleButton AnadirServicio(string servicio)
    {
        var boton = new ToggleButton { Content = servicio, Style = (Style)FindResource("CasillaBoton"), ToolTip = $"Incluye: {servicio.ToLower(Es)}" };
        boton.Checked += Dato_Changed;
        boton.Unchecked += Dato_Changed;
        _servicios.Add(boton);
        PanelServicios.Children.Add(boton);
        return boton;
    }

    // ───────────────────────── Fotos ─────────────────────────

    private static string NombreFoto(string ruta) => System.IO.Path.GetFileName(ruta);

    private void BtnAnadirFotos_Click(object sender, RoutedEventArgs e)
    {
        var dialogo = new OpenFileDialog
        {
            Title = "Añadir fotos del alojamiento",
            Filter = Imagenes.FiltroImagenes,
            CheckFileExists = true,
            Multiselect = true
        };
        if (dialogo.ShowDialog(this) != true) return;

        var fallidas = new List<string>();
        foreach (var ruta in dialogo.FileNames)
        {
            if (_fotos.Any(f => string.Equals(f.Ruta, ruta, StringComparison.OrdinalIgnoreCase))) continue;
            var imagen = Imagenes.CargarFichero(ruta, 400);
            if (imagen is null) { fallidas.Add(NombreFoto(ruta)); continue; }
            _fotos.Add(new FotoGaleria(ruta, NombreFoto(ruta), imagen, false));
        }
        ErrFotos.Text = fallidas.Count == 0 ? "" : $"No se han podido abrir: {string.Join(", ", fallidas)}. Elige otros ficheros.";
        RefrescarFotos();
        Dato_Changed(sender, e);
    }

    private void BtnQuitarFoto_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.DataContext is not FotoGaleria foto) return;
        _fotos.Remove(foto);
        RefrescarFotos();
        Dato_Changed(sender, e);
    }

    /// <summary>La primera foto es la portada (miniatura en la lista de resultados).</summary>
    private void RefrescarFotos()
    {
        for (int i = 0; i < _fotos.Count; i++)
            if (_fotos[i].EsPortada != (i == 0)) _fotos[i] = _fotos[i] with { EsPortada = i == 0 };
        TxtSinFotos.Visibility = _fotos.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    // ───────────────────────── Cambios y validación ─────────────────────────

    private void Dato_Changed(object? sender, EventArgs e)
    {
        if (_cargando) return;
        _modificado = true;
        ActualizarAvisos();
        if (_intentoGuardar) Validar(mostrar: true);
    }

    private void EstanciaMinima_Changed(object sender, RoutedEventArgs e)
    {
        CntEstanciaMinima.IsEnabled = ChkEstanciaMinima.IsChecked == true;
        Dato_Changed(sender, e);
    }

    private void Estado_Changed(object sender, RoutedEventArgs e) => Dato_Changed(sender, e);

    private void Campo_LostFocus(object sender, RoutedEventArgs e)
    {
        // Un campo vacío que solo se ha atravesado (p. ej. el primero, que tiene el foco al abrir) no se marca en rojo:
        // se valida cuando el usuario ha escrito algo en él o al intentar guardar.
        if (sender is Control campo && (campo is not TextBox t || t.Text.Length > 0)) _visitados.Add(campo);
        Validar(mostrar: _intentoGuardar, soloVisitados: !_intentoGuardar);
    }

    private EstadoAlojamiento EstadoMarcado =>
        RbReparacion.IsChecked == true ? EstadoAlojamiento.EnReparacion
        : RbLimpieza.IsChecked == true ? EstadoAlojamiento.PendienteLimpieza
        : EstadoAlojamiento.Operativo;

    /// <summary>Avisos que no impiden guardar, pero conviene que el gestor vea (prevención de errores).</summary>
    private void ActualizarAvisos()
    {
        var pendientes = _original is null ? [] : ServicioAlojamientos.ReservasPendientes(_original);

        // Capacidad menor que la de alguna reserva ya hecha
        var excede = pendientes.Where(r => r.Ocupantes > CntCapacidad.Valor).ToList();
        Mostrar(TxtAvisoCapacidad, excede.Count == 0 ? null
            : $"⚠ {(excede.Count == 1 ? "Hay 1 reserva" : $"Hay {excede.Count} reservas")} para más personas: " +
              string.Join(", ", excede.Select(r => $"#{r.Id:000} ({r.Ocupantes} personas, {r.Entrada:dd/MM})")) +
              ". Revísalas en Reservas.");

        // Tarifas fuera de orden (normalmente baja ≤ media ≤ alta)
        bool okB = LeerImporte(TxtPrecioBaja.Text, out var baja), okM = LeerImporte(TxtPrecioMedia.Text, out var media),
             okA = LeerImporte(TxtPrecioAlta.Text, out var alta);
        bool desordenados = okB && okM && okA && baja is not null && media is not null && alta is not null && (baja > media || media > alta);
        Mostrar(TxtAvisoPrecios, desordenados
            ? "⚠ Normalmente la temporada baja es la más barata y la alta la más cara. Comprueba que no estén intercambiadas."
            : null);

        // Fuera de servicio con reservas pendientes
        Mostrar(TxtAvisoEstado, EstadoMarcado == EstadoAlojamiento.EnReparacion && pendientes.Count > 0
            ? $"⚠ Tiene {(pendientes.Count == 1 ? "1 reserva pendiente" : $"{pendientes.Count} reservas pendientes")} " +
              $"(la primera, el {pendientes[0].Entrada:dd/MM}, de {pendientes[0].Cliente}). " +
              "Para reubicar a los clientes, edita la reserva en Reservas y pulsa «Cambiar alojamiento»."
            : null);
    }

    private static void Mostrar(TextBlock bloque, string? texto)
    {
        bloque.Text = texto ?? "";
        bloque.Visibility = texto is null ? Visibility.Collapsed : Visibility.Visible;
    }

    private static bool LeerImporte(string texto, out decimal? valor)
    {
        valor = null;
        if (string.IsNullOrWhiteSpace(texto)) return true;
        var normalizado = texto.Trim().Replace("€", "").Replace("m²", "").Replace('.', ',').Trim();
        if (decimal.TryParse(normalizado, NumberStyles.Number, Es, out var v) && v >= 0 && v <= 9999)
        {
            valor = v;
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
            if (campo is TextBox caja && !caja.IsReadOnly)
                caja.BorderBrush = (Brush)FindResource(ver && mensaje is not null ? "BrushError" : "BrushBorde");
            if (mensaje is not null) errores.Add(campo);
        }

        string codigo = TxtCodigo.Text.Trim();
        Comprobar(TxtCodigo, ErrCodigo, _original is not null ? null
            : codigo.Length == 0 ? "Escribe un código, por ejemplo P-08 o B-06."
            : !System.Text.RegularExpressions.Regex.IsMatch(codigo, "^[A-Z]{1,2}-?[0-9]{1,3}$") ? "Usa letras, guion y números, por ejemplo P-08."
            : ServicioAlojamientos.BuscarAlojamiento(codigo) is Alojamiento otro ? $"El código {codigo} ya es de «{otro.Nombre}»."
            : null);

        string nombre = TxtNombre.Text.Trim();
        Comprobar(TxtNombre, ErrNombre,
            nombre.Length == 0 ? "Escribe el nombre del alojamiento."
            : nombre.Length < 3 ? "El nombre es demasiado corto."
            : ServicioAlojamientos.Alojamientos.FirstOrDefault(a => a != _original && string.Equals(a.Nombre, nombre, StringComparison.OrdinalIgnoreCase)) is Alojamiento repetido
                ? $"Ya hay un alojamiento con este nombre ({repetido.Codigo})." : null);

        Comprobar(TxtCategoria, ErrCategoria,
            string.IsNullOrWhiteSpace(TxtCategoria.Text) ? "Escribe la categoría o elige una de las sugerencias." : null);

        bool okSuperficie = LeerImporte(TxtSuperficie.Text, out var superficie);
        Comprobar(TxtSuperficie, ErrSuperficie,
            string.IsNullOrWhiteSpace(TxtSuperficie.Text) ? "Indica la superficie en metros cuadrados."
            : !okSuperficie || superficie is null or 0 or > 2000 ? "Escribe un número de metros válido, por ejemplo 80." : null);

        void Precio(TextBox campo, TextBlock error)
        {
            bool ok = LeerImporte(campo.Text, out var precio);
            Comprobar(campo, error,
                string.IsNullOrWhiteSpace(campo.Text) ? "Indica el precio por noche."
                : !ok || precio is null or 0 ? "Escribe un importe válido, por ejemplo 22 o 22,50." : null);
        }
        Precio(TxtPrecioBaja, ErrPrecioBaja);
        Precio(TxtPrecioMedia, ErrPrecioMedia);
        Precio(TxtPrecioAlta, ErrPrecioAlta);

        Comprobar(TxtDescripcion, ErrDescripcion,
            string.IsNullOrWhiteSpace(TxtDescripcion.Text) ? "Describe brevemente el alojamiento."
            : TxtDescripcion.Text.Trim().Length < 15 ? "Añade algo más de detalle (al menos 15 caracteres)." : null);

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

    private Alojamiento LeerFormulario()
    {
        var datos = _original?.Copiar() ?? new Alojamiento();
        if (_original is null) datos.Codigo = TxtCodigo.Text.Trim();
        datos.Nombre = TxtNombre.Text.Trim();
        datos.Tipo = Tipo;
        datos.Categoria = TxtCategoria.Text.Trim();
        datos.Zona = CmbZona.SelectedItem as string ?? "";
        LeerImporte(TxtSuperficie.Text, out var superficie);
        datos.Superficie = (double)(superficie ?? 0);
        datos.Capacidad = CntCapacidad.Valor;
        bool bungalow = Tipo == TipoAlojamiento.Bungalow;
        datos.Habitaciones = bungalow ? CntHabitaciones.Valor : null;
        datos.Banos = bungalow ? CntBanos.Valor : null;
        LeerImporte(TxtPrecioBaja.Text, out var baja);
        LeerImporte(TxtPrecioMedia.Text, out var media);
        LeerImporte(TxtPrecioAlta.Text, out var alta);
        datos.PrecioBaja = baja ?? 0;
        datos.PrecioMedia = media ?? 0;
        datos.PrecioAlta = alta ?? 0;
        datos.EstanciaMinima = ChkEstanciaMinima.IsChecked == true ? CntEstanciaMinima.Valor : null;
        datos.Estado = EstadoMarcado;
        datos.Servicios = _servicios.Where(b => b.IsChecked == true).Select(b => (string)b.Content).ToList();
        datos.Descripcion = TxtDescripcion.Text.Trim();
        datos.Fotos = _fotos.Select(f => f.Ruta).ToList();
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

        var datos = LeerFormulario();
        if (_original is null)
        {
            ServicioAlojamientos.CrearAlojamiento(datos);
            AlojamientoGuardado = datos;
        }
        else
        {
            if (!_modificado) { _guardado = true; DialogResult = false; return; }
            bool confirmar = ConfirmacionWindow.Preguntar(this, "Guardar cambios",
                "¿Guardar los cambios del alojamiento?",
                "Se sustituirán los datos registrados hasta ahora. Las reservas ya hechas mantienen su precio.",
                $"{datos.Codigo} · {datos.Nombre}\n{datos.Tipo} · {datos.Categoria} · {datos.Zona}\n" +
                $"Hasta {datos.Capacidad} personas · {datos.PrecioBaja:0.##} / {datos.PrecioMedia:0.##} / {datos.PrecioAlta:0.##} € por noche\n" +
                $"Estado: {Alojamiento.NombreEstado(datos.Estado)}",
                textoConfirmar: "Guardar cambios", textoAtras: "Seguir editando", destructiva: false);
            if (!confirmar) return;
            ServicioAlojamientos.ModificarAlojamiento(_original, datos);
            AlojamientoGuardado = _original;
        }

        _guardado = true;
        DialogResult = true;
    }

    private void Window_Closing(object? sender, CancelEventArgs e)
    {
        if (_guardado || !_modificado) return;
        bool descartar = ConfirmacionWindow.Preguntar(this, "Descartar cambios",
            _original is null ? "¿Descartar el nuevo alojamiento?" : "¿Descartar los cambios?",
            "Los datos que has escrito se perderán.",
            textoConfirmar: "Descartar", textoAtras: "Seguir editando");
        if (!descartar) e.Cancel = true;
    }

    private void Ayuda_Executed(object sender, ExecutedRoutedEventArgs e) =>
        AyudaWindow.Mostrar(this, _original is null ? "Nuevo alojamiento" : "Editar alojamiento", """
            1. Identificación: tipo (parcela o bungalow), código único, nombre, categoría y zona. Al elegir el tipo se propone el siguiente código libre (P-08, B-06...). Al editar, el código no se puede cambiar porque lo usan las reservas.
            2. Características: superficie, capacidad máxima y, en los bungalows, habitaciones y baños.
            3. Tarifas por noche de cada temporada: baja, media (junio, septiembre y Navidad) y alta (julio y agosto). Opcionalmente, una estancia mínima.
            4. Estado: «Operativo», «Pendiente de limpieza» (se puede reservar, con aviso) o «En reparación» (no se puede reservar).
            5. Servicios: cambian según el tipo. Son los que se usan en los filtros de la búsqueda.
            6. Descripción y fotos: la primera foto es la portada.
            • Se avisa, sin impedir guardar, si las tarifas parecen intercambiadas, si la nueva capacidad es menor que la de alguna reserva o si se pone en reparación con reservas pendientes.
            Atajos: Ctrl+Intro guardar · Esc cerrar sin guardar · F1 ayuda
            """);
}
