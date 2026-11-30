using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using GestionCamping.Modelo;
using GestionCamping.Servicios;
using Microsoft.Win32;

namespace GestionCamping.Vistas;

/// <summary>
/// Boceto 8 («Generar reseña»): el gestor registra la opinión que un cliente ha dado sobre el alojamiento
/// (por ejemplo, en la encuesta de salida): puntuación, comentario y foto opcional.
/// </summary>
public partial class NuevaResenaWindow : Window
{
    private static readonly Brush Llena = new SolidColorBrush(Color.FromRgb(0xF9, 0xA8, 0x25));
    private static readonly Brush Vacia = new SolidColorBrush(Color.FromRgb(0xC8, 0xCC, 0xC4));

    private readonly Alojamiento _alojamiento;
    private readonly List<Button> _estrellas = [];
    private int _puntuacion;
    private string? _rutaFoto;
    private bool _intento;
    private bool _modificado;
    private bool _guardado;

    public Resena? ResenaGuardada { get; private set; }

    public NuevaResenaWindow(Alojamiento alojamiento)
    {
        InitializeComponent();
        AjustePantalla.Ajustar(this);
        _alojamiento = alojamiento;
        TxtSubtitulo.Text = $"Opinión de un cliente sobre {alojamiento.Nombre} ({alojamiento.Codigo}).";

        for (int i = 1; i <= 5; i++)
        {
            int puntos = i;
            var boton = new Button
            {
                Style = (Style)FindResource("BotonEstrella"),
                Content = "\uE735",
                ToolTip = $"{puntos} {(puntos == 1 ? "estrella" : "estrellas")} · {ResenasWindow.TextoPuntuacion(puntos)}"
            };
            System.Windows.Automation.AutomationProperties.SetName(boton, $"{puntos} estrellas");
            boton.Click += (_, _) => Puntuar(puntos);
            boton.MouseEnter += (_, _) => PintarEstrellas(puntos);
            boton.GotKeyboardFocus += (_, _) => PintarEstrellas(Math.Max(_puntuacion, puntos));
            _estrellas.Add(boton);
            PanelEstrellas.Children.Add(boton);
        }
        PintarEstrellas(0);

        // Sugerencias: clientes de las estancias finalizadas recientemente en este alojamiento
        var recientes = ServicioAlojamientos.Reservas
            .Where(r => r.CodigoAlojamiento == alojamiento.Codigo && r.Estado == EstadoReserva.Confirmada && r.Entrada <= DateTime.Today)
            .OrderByDescending(r => r.Salida)
            .Select(r => r.Cliente).Distinct().Take(3).ToList();
        foreach (var cliente in recientes)
        {
            var enlace = new Button { Style = (Style)FindResource("BotonEnlace"), Content = cliente, Margin = new Thickness(0, 0, 14, 6), ToolTip = "Usar este nombre" };
            enlace.Click += (_, _) => { TxtAutor.Text = cliente; TxtComentario.Focus(); };
            PanelSugerencias.Children.Add(enlace);
        }
        if (recientes.Count == 0) PanelSugerencias.Visibility = Visibility.Collapsed;

        InputBindings.Add(new KeyBinding(new RelayCommand(() => BtnPublicar_Click(this, new RoutedEventArgs())), Key.Enter, ModifierKeys.Control));
        // Teclas 1-5 para puntuar rápido (si no se está escribiendo en un campo de texto)
        PreviewKeyDown += (_, e) =>
        {
            if (Keyboard.FocusedElement is TextBox) return;
            if (e.Key is >= Key.D1 and <= Key.D5) { Puntuar(e.Key - Key.D0); e.Handled = true; }
            else if (e.Key is >= Key.NumPad1 and <= Key.NumPad5) { Puntuar(e.Key - Key.NumPad0); e.Handled = true; }
        };
        Loaded += (_, _) => _estrellas[0].Focus();
    }

    private void Puntuar(int puntos)
    {
        _puntuacion = puntos;
        _modificado = true;
        PintarEstrellas(puntos);
        _estrellas[puntos - 1].Focus();
        if (_intento) Validar();
    }

    private void PintarEstrellas(int puntos)
    {
        for (int i = 0; i < _estrellas.Count; i++)
            _estrellas[i].Foreground = i < puntos ? Llena : Vacia;
        TxtPuntuacion.Text = puntos == 0 ? "Pulsa una estrella (o las teclas 1 a 5)" : $"{puntos} de 5 · {ResenasWindow.TextoPuntuacion(puntos)}";
    }

    private void PanelEstrellas_MouseLeave(object sender, MouseEventArgs e) => PintarEstrellas(_puntuacion);

    private void Dato_Changed(object sender, TextChangedEventArgs e)
    {
        _modificado = true;
        TxtCaracteres.Text = $"{TxtComentario.Text.Length} / {TxtComentario.MaxLength}";
        if (_intento) Validar();
    }

    private void BtnFoto_Click(object sender, RoutedEventArgs e)
    {
        var dialogo = new OpenFileDialog { Title = "Añadir foto a la reseña", Filter = Imagenes.FiltroImagenes, CheckFileExists = true };
        if (dialogo.ShowDialog(this) != true) return;
        var imagen = Imagenes.CargarFichero(dialogo.FileName, 300);
        ErrFoto.Text = imagen is null ? "No se ha podido abrir la imagen. Elige otro fichero." : "";
        if (imagen is null) return;
        _rutaFoto = dialogo.FileName;
        _modificado = true;
        ImgFoto.ImageSource = imagen;
        MarcoFoto.Visibility = Visibility.Visible;
        BtnQuitarFoto.Visibility = Visibility.Visible;
        TxtBtnFoto.Text = "Cambiar foto";
    }

    private void BtnQuitarFoto_Click(object sender, RoutedEventArgs e)
    {
        _rutaFoto = null;
        ImgFoto.ImageSource = null;
        MarcoFoto.Visibility = Visibility.Collapsed;
        BtnQuitarFoto.Visibility = Visibility.Collapsed;
        TxtBtnFoto.Text = "Añadir foto";
    }

    private Control? Validar()
    {
        var errores = new List<Control>();
        ErrPuntuacion.Text = _puntuacion == 0 ? "Elige una puntuación de 1 a 5 estrellas." : "";
        if (_puntuacion == 0) errores.Add(_estrellas[0]);

        string? errAutor = !Validacion.EsNombre(TxtAutor.Text) ? "Escribe el nombre del cliente." : null;
        ErrAutor.Text = errAutor ?? "";
        TxtAutor.BorderBrush = (Brush)FindResource(errAutor is null ? "BrushBorde" : "BrushError");
        if (errAutor is not null) errores.Add(TxtAutor);

        int largo = TxtComentario.Text.Trim().Length;
        string? errComentario = largo == 0 ? "Escribe el comentario del cliente."
            : largo < 10 ? "El comentario es demasiado corto (mínimo 10 caracteres)." : null;
        ErrComentario.Text = errComentario ?? "";
        TxtComentario.BorderBrush = (Brush)FindResource(errComentario is null ? "BrushBorde" : "BrushError");
        if (errComentario is not null) errores.Add(TxtComentario);

        TxtResumenErrores.Text = errores.Count switch { 0 => "", 1 => "Revisa el campo marcado en rojo.", int n => $"Revisa los {n} campos marcados en rojo." };
        return errores.FirstOrDefault();
    }

    private void BtnPublicar_Click(object sender, RoutedEventArgs e)
    {
        _intento = true;
        if (Validar() is Control error) { error.Focus(); return; }

        var resena = new Resena
        {
            CodigoAlojamiento = _alojamiento.Codigo,
            Autor = TxtAutor.Text.Trim(),
            Puntuacion = _puntuacion,
            Comentario = TxtComentario.Text.Trim(),
            Fecha = DateTime.Today,
            Foto = _rutaFoto
        };
        ServicioActividades.PublicarResena(resena);
        ResenaGuardada = resena;
        _guardado = true;
        DialogResult = true;
    }

    private void Window_Closing(object? sender, CancelEventArgs e)
    {
        if (_guardado || !_modificado) return;
        bool descartar = ConfirmacionWindow.Preguntar(this, "Descartar reseña", "¿Descartar la reseña?",
            "La puntuación y el comentario que has escrito se perderán.",
            textoConfirmar: "Descartar", textoAtras: "Seguir editando");
        if (!descartar) e.Cancel = true;
    }
}
