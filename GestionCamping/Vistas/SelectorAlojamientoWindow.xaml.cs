using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using GestionCamping.Modelo;
using GestionCamping.Servicios;
using GestionCamping.Vistas.Modelos;

namespace GestionCamping.Vistas;

/// <summary>
/// Elige otro alojamiento para una reserva (p. ej. mover a un cliente de parcela) sin tener que
/// cancelarla y volver a escribir sus datos. Solo ofrece los que están libres en esas fechas
/// y tienen capacidad para todos los ocupantes.
/// </summary>
public partial class SelectorAlojamientoWindow : Window
{
    private static readonly CultureInfo Es = new("es-ES");

    public Alojamiento? Elegido { get; private set; }

    public SelectorAlojamientoWindow(Alojamiento actual, DateTime entrada, DateTime salida, int ocupantes, int? reservaId)
    {
        InitializeComponent();
        AjustePantalla.Ajustar(this);

        TxtSubtitulo.Text = $"Libres del {entrada.ToString("d MMM", Es)} al {salida.ToString("d MMM yyyy", Es)} " +
                            $"para {(ocupantes == 1 ? "1 persona" : $"{ocupantes} personas")}. " +
                            $"Ahora: {actual.Nombre} ({actual.Codigo}). Los datos del cliente y el número de reserva se mantienen.";

        var libres = ServicioAlojamientos.Alojamientos
            .Where(a => a != actual && a.Capacidad >= ocupantes)
            .Select(a => new ResultadoAlojamiento(a, entrada, salida, ocupantes, reservaId))
            .Where(r => r.SePuedeReservar)
            .OrderBy(r => r.Alojamiento.Tipo == actual.Tipo ? 0 : 1) // primero los del mismo tipo
            .ThenBy(r => r.Alojamiento.Capacidad - ocupantes)
            .ThenBy(r => r.PrecioTotal)
            .ToList();

        Lista.ItemsSource = libres;
        PanelVacio.Visibility = libres.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        Lista.Visibility = libres.Count == 0 ? Visibility.Collapsed : Visibility.Visible;
        if (libres.Count > 0)
        {
            Lista.SelectedIndex = 0;
            Dispatcher.BeginInvoke(() =>
            {
                if (Lista.ItemContainerGenerator.ContainerFromIndex(0) is ListBoxItem primero) primero.Focus();
            }, System.Windows.Threading.DispatcherPriority.Loaded);
        }
    }

    private void Lista_SelectionChanged(object sender, SelectionChangedEventArgs e) =>
        BtnElegir.IsEnabled = Lista.SelectedItem is not null;

    private void Lista_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (e.OriginalSource is DependencyObject origen && ItemsControl.ContainerFromElement(Lista, origen) is ListBoxItem)
            BtnElegir_Click(sender, e);
    }

    private void BtnElegir_Click(object sender, RoutedEventArgs e)
    {
        if (Lista.SelectedItem is not ResultadoAlojamiento r) return;
        Elegido = r.Alojamiento;
        DialogResult = true;
    }
}
