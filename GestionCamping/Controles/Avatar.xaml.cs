using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using GestionCamping.Modelo;
using GestionCamping.Servicios;

namespace GestionCamping.Controles;

/// <summary>
/// Círculo de perfil: muestra la foto del usuario, sus iniciales si no tiene foto,
/// o un icono genérico si no hay usuario.
/// </summary>
public partial class Avatar : UserControl
{
    public static readonly DependencyProperty UsuarioProperty = DependencyProperty.Register(
        nameof(Usuario), typeof(Usuario), typeof(Avatar),
        new PropertyMetadata(null, (d, _) => ((Avatar)d).Actualizar()));

    public Usuario? Usuario
    {
        get => (Usuario?)GetValue(UsuarioProperty);
        set => SetValue(UsuarioProperty, value);
    }

    // Alternativa a Usuario para otras personas (monitores, autores de reseñas): foto + iniciales
    public static readonly DependencyProperty ImagenProperty = DependencyProperty.Register(
        nameof(Imagen), typeof(ImageSource), typeof(Avatar),
        new PropertyMetadata(null, (d, _) => ((Avatar)d).Actualizar()));

    public static readonly DependencyProperty TextoInicialesProperty = DependencyProperty.Register(
        nameof(TextoIniciales), typeof(string), typeof(Avatar),
        new PropertyMetadata(null, (d, _) => ((Avatar)d).Actualizar()));

    public ImageSource? Imagen
    {
        get => (ImageSource?)GetValue(ImagenProperty);
        set => SetValue(ImagenProperty, value);
    }

    public string? TextoIniciales
    {
        get => (string?)GetValue(TextoInicialesProperty);
        set => SetValue(TextoInicialesProperty, value);
    }

    /// <summary>Grosor del aro exterior (más fino en los avatares pequeños de las listas).</summary>
    public double GrosorAro
    {
        get => Aro.StrokeThickness;
        set => Aro.StrokeThickness = value;
    }

    public Avatar()
    {
        InitializeComponent();
        // Iniciales e icono proporcionales al tamaño del círculo
        SizeChanged += (_, _) =>
        {
            var margen = new Thickness(ActualWidth * 0.24);
            Iniciales.Margin = margen;
            IconoGenerico.Margin = margen;
        };
    }

    private void Actualizar()
    {
        var usuario = Usuario;
        var foto = Imagen ?? Imagenes.Cargar("Fotos", usuario?.Foto);
        var iniciales = string.IsNullOrEmpty(TextoIniciales) ? usuario?.Iniciales : TextoIniciales;
        bool hayPersona = !string.IsNullOrEmpty(iniciales) || foto is not null;

        IconoGenerico.Visibility = hayPersona ? Visibility.Collapsed : Visibility.Visible;
        Iniciales.Visibility = hayPersona && foto is null ? Visibility.Visible : Visibility.Collapsed;
        Foto.Visibility = foto is not null ? Visibility.Visible : Visibility.Collapsed;

        Fondo.Fill = hayPersona && foto is null
            ? (Brush)FindResource("BrushPrimario")
            : (Brush)FindResource("BrushPrimarioClaro");

        TxtIniciales.Text = iniciales ?? "";
        if (foto is not null)
            Foto.Fill = new ImageBrush(foto) { Stretch = Stretch.UniformToFill };
    }
}
