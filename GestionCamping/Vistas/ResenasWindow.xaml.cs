using System.Globalization;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using GestionCamping.Modelo;
using GestionCamping.Servicios;

namespace GestionCamping.Vistas;

/// <summary>
/// Boceto 8: reseñas de un alojamiento. Valoración media, distribución de puntuaciones,
/// listado de opiniones y registro/eliminación de reseñas por parte del gestor.
/// </summary>
public partial class ResenasWindow : Window
{
    private static readonly CultureInfo Es = new("es-ES");
    private static readonly string[] Ordenes = ["Más recientes", "Mejor valoradas", "Peor valoradas"];

    private readonly Alojamiento _alojamiento;
    private int? _filtroPuntos;

    public ResenasWindow(Alojamiento alojamiento)
    {
        InitializeComponent();
        AjustePantalla.Ajustar(this);
        _alojamiento = alojamiento;
        Title = $"Reseñas · {alojamiento.Nombre}";
        TxtAlojamiento.Text = $"{alojamiento.Nombre} ({alojamiento.Codigo})";
        CmbOrden.ItemsSource = Ordenes;
        CmbOrden.SelectedIndex = 0;

        InputBindings.Add(new KeyBinding(new RelayCommand(() => BtnNueva_Click(this, new RoutedEventArgs())), Key.N, ModifierKeys.Control));
        InputBindings.Add(new KeyBinding(new RelayCommand(Aviso.Deshacer), Key.Z, ModifierKeys.Control));
        Actualizar();
    }

    /// <summary>"★★★★☆" con los glifos de Segoe MDL2 (estrella llena / vacía).</summary>
    public static string Estrellas(double puntos)
    {
        int llenas = (int)Math.Round(puntos, MidpointRounding.AwayFromZero);
        return new string('\uE735', llenas) + new string('\uE734', 5 - llenas);
    }

    public static string TextoPuntuacion(int puntos) => puntos switch
    {
        1 => "Muy mala",
        2 => "Mala",
        3 => "Normal",
        4 => "Buena",
        _ => "Excelente"
    };

    private void Actualizar()
    {
        var todas = ServicioActividades.ResenasDe(_alojamiento.Codigo).ToList();

        // Resumen
        double media = todas.Count == 0 ? 0 : todas.Average(r => r.Puntuacion);
        TxtMedia.Text = todas.Count == 0 ? "–" : media.ToString("0.0", Es);
        TxtEstrellasMedia.Text = Estrellas(media);
        TxtNumResenas.Text = todas.Count switch { 0 => "Sin reseñas", 1 => "1 reseña", int n => $"{n} reseñas" };

        int maximo = Math.Max(1, todas.GroupBy(r => r.Puntuacion).Select(g => g.Count()).DefaultIfEmpty(0).Max());
        ListaDistribucion.ItemsSource = Enumerable.Range(1, 5).Reverse().Select(p =>
        {
            int n = todas.Count(r => r.Puntuacion == p);
            return new BarraDistribucion(p, n, (double)n / maximo, _filtroPuntos == p ? "Activa" : "",
                $"{p} {(p == 1 ? "estrella" : "estrellas")}: {n} {(n == 1 ? "reseña" : "reseñas")}. Pulsa para filtrar");
        }).ToList();
        BtnVerTodas.Visibility = _filtroPuntos is null ? Visibility.Collapsed : Visibility.Visible;

        // Lista
        var lista = todas.Where(r => _filtroPuntos is null || r.Puntuacion == _filtroPuntos);
        lista = CmbOrden.SelectedIndex switch
        {
            1 => lista.OrderByDescending(r => r.Puntuacion).ThenByDescending(r => r.Fecha),
            2 => lista.OrderBy(r => r.Puntuacion).ThenByDescending(r => r.Fecha),
            _ => lista.OrderByDescending(r => r.Fecha)
        };
        var filas = lista.Select(r => new FilaResena(r)).ToList();
        Lista.ItemsSource = filas;

        TxtFiltro.Text = _filtroPuntos is int f
            ? $"{filas.Count} {(filas.Count == 1 ? "reseña" : "reseñas")} de {f} {(f == 1 ? "estrella" : "estrellas")}"
            : "Opiniones de los clientes";
        PanelVacio.Visibility = filas.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        TxtVacio.Text = todas.Count == 0 ? "Este alojamiento todavía no tiene reseñas" : "No hay reseñas con esta puntuación";
    }

    private void Distribucion_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.DataContext is BarraDistribucion { Puntos: var puntos })
        {
            _filtroPuntos = _filtroPuntos == puntos ? null : puntos; // pulsar de nuevo quita el filtro
            Actualizar();
            Scroll.ScrollToTop();
        }
    }

    private void BtnVerTodas_Click(object sender, RoutedEventArgs e)
    {
        _filtroPuntos = null;
        Actualizar();
    }

    private void CmbOrden_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
    {
        if (IsLoaded) Actualizar();
    }

    private void BtnNueva_Click(object sender, RoutedEventArgs e)
    {
        var ventana = new NuevaResenaWindow(_alojamiento) { Owner = this };
        if (ventana.ShowDialog() != true || ventana.ResenaGuardada is not Resena nueva) return;
        _filtroPuntos = null;
        CmbOrden.SelectedIndex = 0;
        Actualizar();
        Scroll.ScrollToTop();
        Aviso.Mostrar($"Reseña de {nueva.Autor} registrada.", () =>
        {
            ServicioActividades.EliminarResena(nueva);
            Actualizar();
        });
    }

    private void BtnEliminar_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.DataContext is not FilaResena fila) return;
        var r = fila.Resena;
        bool confirmar = ConfirmacionWindow.Preguntar(this, "Eliminar reseña",
            "¿Seguro que quieres eliminar la reseña?",
            "Dejará de contar en la valoración media del alojamiento.",
            $"{r.Autor} · {r.Puntuacion} {(r.Puntuacion == 1 ? "estrella" : "estrellas")} · {fila.FechaTexto}\n«{Recortar(r.Comentario, 90)}»",
            textoConfirmar: "Sí, eliminar", textoAtras: "Atrás");
        if (!confirmar) return;

        ServicioActividades.EliminarResena(r);
        Actualizar();
        Aviso.Mostrar($"Reseña de {r.Autor} eliminada.", () =>
        {
            ServicioActividades.DeshacerEliminarResena(r);
            Actualizar();
        });
    }

    private static string Recortar(string texto, int max) => texto.Length <= max ? texto : texto[..max].TrimEnd() + "…";

    private void BtnCerrar_Click(object sender, RoutedEventArgs e) => Close();

    /// <summary>Una fila de la distribución de puntuaciones (5 a 1 estrellas).</summary>
    public record BarraDistribucion(int Puntos, int Cantidad, double Proporcion, string Estado, string Ayuda);

    /// <summary>Reseña preparada para mostrarla en la lista.</summary>
    public class FilaResena(Resena resena)
    {
        public Resena Resena { get; } = resena;
        public string Autor => Resena.Autor;
        public string Comentario => Resena.Comentario;
        public string Estrellas => ResenasWindow.Estrellas(Resena.Puntuacion);
        public string PuntuacionTexto => $"{Resena.Puntuacion} de 5 · {TextoPuntuacion(Resena.Puntuacion)}";
        public string Iniciales => string.Concat(Resena.Autor.Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Where(p => char.IsLetter(p[0])).Take(2).Select(p => char.ToUpper(p[0])));
        public ImageSource? Foto { get; } = Imagenes.CargarFichero(resena.Foto, 300);
        public bool TieneFoto => Foto is not null;

        public string FechaTexto
        {
            get
            {
                int dias = (DateTime.Today - Resena.Fecha.Date).Days;
                return dias switch
                {
                    0 => "hoy",
                    1 => "ayer",
                    < 30 => $"hace {dias} días",
                    _ => Resena.Fecha.ToString("MMMM 'de' yyyy", Es)
                };
            }
        }

        public override string ToString() => $"{Autor}: {Resena.Puntuacion} estrellas";
    }
}
