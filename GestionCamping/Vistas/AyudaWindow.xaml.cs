using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;

namespace GestionCamping.Vistas;

/// <summary>Una página de la ayuda: título y texto con un formato muy sencillo (ver <see cref="AyudaWindow"/>).</summary>
public record SeccionAyuda(string Titulo, string Texto);

/// <summary>
/// Ayuda de la aplicación (F1). No es modal: se puede consultar mientras se trabaja.
/// El texto de cada sección admite un formato mínimo, una idea por línea:
/// «1. …» paso numerado · «• …» viñeta · «Atajos: Ctrl+F buscar · Ctrl+N nuevo» tabla de atajos ·
/// cualquier otra línea es un párrafo. Lo escrito entre «comillas» se resalta en negrita.
/// </summary>
public partial class AyudaWindow : Window
{
    private static readonly Regex Paso = new(@"^(\d+)\.\s+(.*)$");

    private IReadOnlyList<SeccionAyuda> _secciones = [];

    private AyudaWindow()
    {
        InitializeComponent();
        AjustePantalla.Ajustar(this);
    }

    /// <summary>
    /// Abre la ayuda (o la trae al frente si ya está abierta para esa ventana) y muestra la sección indicada.
    /// Con una sola sección no se muestra el índice lateral.
    /// </summary>
    public static AyudaWindow Mostrar(Window propietario, IReadOnlyList<SeccionAyuda> secciones, int indice = 0)
    {
        var ventana = propietario.OwnedWindows.OfType<AyudaWindow>().FirstOrDefault();
        if (ventana is null)
        {
            ventana = new AyudaWindow { Owner = propietario, WindowStartupLocation = WindowStartupLocation.CenterOwner };
            ventana.Show();
        }
        ventana.Cargar(secciones, indice);
        if (ventana.WindowState == WindowState.Minimized) ventana.WindowState = WindowState.Normal;
        ventana.Activate();
        return ventana;
    }

    /// <summary>Ayuda de un formulario: una única sección.</summary>
    public static AyudaWindow Mostrar(Window propietario, string titulo, string texto) =>
        Mostrar(propietario, [new SeccionAyuda(titulo, texto)]);

    /// <summary>Si la ayuda está abierta, cambia a la sección indicada (p. ej. al cambiar de pantalla).</summary>
    public static void Sincronizar(Window propietario, IReadOnlyList<SeccionAyuda> secciones, int indice)
    {
        propietario.OwnedWindows.OfType<AyudaWindow>().FirstOrDefault()?.Cargar(secciones, indice);
    }

    private void Cargar(IReadOnlyList<SeccionAyuda> secciones, int indice)
    {
        _secciones = secciones;
        PanelIndice.Visibility = secciones.Count > 1 ? Visibility.Visible : Visibility.Collapsed;
        ListaSecciones.ItemsSource = secciones;
        indice = Math.Clamp(indice, 0, Math.Max(0, secciones.Count - 1));
        if (ListaSecciones.SelectedIndex == indice) MostrarSeccion(indice);
        else ListaSecciones.SelectedIndex = indice;
    }

    private void ListaSecciones_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (ListaSecciones.SelectedIndex >= 0) MostrarSeccion(ListaSecciones.SelectedIndex);
    }

    private void MostrarSeccion(int indice)
    {
        if (indice < 0 || indice >= _secciones.Count) return;
        var seccion = _secciones[indice];
        Title = $"Ayuda · {seccion.Titulo}";
        PanelContenido.Children.Clear();
        PanelContenido.Children.Add(new TextBlock
        {
            Text = seccion.Titulo, Style = (Style)FindResource("Titulo"), Margin = new Thickness(0, 0, 0, 12)
        });

        var lineas = seccion.Texto.Replace("\r", "").Split('\n').Select(l => l.Trim()).ToList();
        if (lineas.Count > 0 && string.Equals(lineas[0], seccion.Titulo, StringComparison.OrdinalIgnoreCase))
            lineas.RemoveAt(0); // el título ya se muestra arriba

        foreach (var linea in lineas)
        {
            if (linea.Length == 0) continue;
            PanelContenido.Children.Add(CrearBloque(linea));
        }
        ScrollContenido.ScrollToTop();
    }

    // ───────────────────────── Formato ─────────────────────────

    private UIElement CrearBloque(string linea)
    {
        if (linea.StartsWith("Atajos", StringComparison.OrdinalIgnoreCase) && linea.Contains(':'))
            return CrearTablaAtajos(linea);

        if (Paso.Match(linea) is { Success: true } m)
            return CrearFila(CrearNumero(m.Groups[1].Value), m.Groups[2].Value);

        if (linea.StartsWith('•'))
            return CrearFila(new TextBlock
            {
                Text = "•", FontSize = 16, Foreground = (Brush)FindResource("BrushPrimario"),
                Width = 26, Margin = new Thickness(6, -2, 0, 0)
            }, linea[1..].Trim());

        var parrafo = Texto(linea);
        parrafo.Margin = new Thickness(0, 4, 0, 10);
        return parrafo;
    }

    private Border CrearNumero(string numero) => new()
    {
        Width = 24, Height = 24, CornerRadius = new CornerRadius(12), Margin = new Thickness(0, 0, 10, 0),
        VerticalAlignment = VerticalAlignment.Top, Background = (Brush)FindResource("BrushPrimario"),
        Child = new TextBlock
        {
            Text = numero, Foreground = Brushes.White, FontWeight = FontWeights.SemiBold, FontSize = 12,
            HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center
        }
    };

    private DockPanel CrearFila(FrameworkElement marcador, string texto)
    {
        var fila = new DockPanel { Margin = new Thickness(0, 0, 0, 10) };
        DockPanel.SetDock(marcador, Dock.Left);
        fila.Children.Add(marcador);
        fila.Children.Add(Texto(texto));
        return fila;
    }

    /// <summary>«Atajos: Ctrl+F buscar · Ctrl+N nuevo» → tabla de dos columnas (tecla | acción).</summary>
    private UIElement CrearTablaAtajos(string linea)
    {
        var panel = new StackPanel { Margin = new Thickness(0, 8, 0, 12) };
        panel.Children.Add(new TextBlock { Text = "Atajos de teclado", Style = (Style)FindResource("TituloSeccion"), Margin = new Thickness(0, 0, 0, 8) });

        var tabla = new Grid();
        tabla.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        tabla.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

        var elementos = linea[(linea.IndexOf(':') + 1)..].TrimEnd('.', ' ')
            .Split('·', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        foreach (var elemento in elementos)
        {
            int espacio = elemento.IndexOf(' ');
            string tecla = espacio < 0 ? elemento : elemento[..espacio];
            string accion = espacio < 0 ? "" : elemento[(espacio + 1)..].Trim();
            if (accion.StartsWith('(') && accion.EndsWith(')')) accion = accion[1..^1]; // «Alt+U (usuario)»
            if (accion.Length > 0) accion = char.ToUpper(accion[0]) + accion[1..];

            int fila = tabla.RowDefinitions.Count;
            tabla.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            var caja = new Border
            {
                Background = (Brush)FindResource("BrushPrimarioClaro"), CornerRadius = new CornerRadius(4),
                Padding = new Thickness(8, 2, 8, 2), Margin = new Thickness(0, 0, 14, 6), HorizontalAlignment = HorizontalAlignment.Left,
                Child = new TextBlock { Text = tecla, FontFamily = new FontFamily("Consolas"), FontWeight = FontWeights.SemiBold,
                                        Foreground = (Brush)FindResource("BrushPrimarioOscuro") }
            };
            Grid.SetRow(caja, fila);
            tabla.Children.Add(caja);

            var texto = new TextBlock { Text = accion, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 0, 6), TextWrapping = TextWrapping.Wrap };
            Grid.SetRow(texto, fila);
            Grid.SetColumn(texto, 1);
            tabla.Children.Add(texto);
        }
        panel.Children.Add(tabla);
        return panel;
    }

    /// <summary>Texto con lo que va entre «comillas» (nombres de botones y opciones) en negrita.</summary>
    private static TextBlock Texto(string texto)
    {
        var bloque = new TextBlock { TextWrapping = TextWrapping.Wrap, LineHeight = 21 };
        int i = 0;
        while (i < texto.Length)
        {
            int abre = texto.IndexOf('«', i);
            int cierra = abre < 0 ? -1 : texto.IndexOf('»', abre);
            if (abre < 0 || cierra < 0)
            {
                bloque.Inlines.Add(new Run(texto[i..]));
                break;
            }
            if (abre > i) bloque.Inlines.Add(new Run(texto[i..abre]));
            bloque.Inlines.Add(new Run(texto[(abre + 1)..cierra]) { FontWeight = FontWeights.SemiBold });
            i = cierra + 1;
        }
        return bloque;
    }

    private void BtnCerrar_Click(object sender, RoutedEventArgs e) => Close();
}
