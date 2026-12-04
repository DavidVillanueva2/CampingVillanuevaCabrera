using System.Windows;
using System.Windows.Media;

namespace GestionCamping.Vistas;

/// <summary>
/// Confirmación de acciones que pueden ocasionar pérdida o modificación de datos.
/// El botón por defecto es el seguro ("Atrás"), para que pulsar Intro sin leer no borre nada.
/// </summary>
public partial class ConfirmacionWindow : Window
{
    private ConfirmacionWindow()
    {
        InitializeComponent();
        AjustePantalla.Ajustar(this);
    }

    /// <param name="destructiva">Si es true, el botón de confirmar se muestra en rojo.</param>
    public static bool Preguntar(Window? propietario, string titulo, string pregunta, string mensaje,
        string? detalle = null, string textoConfirmar = "Confirmar", string textoAtras = "Atrás",
        bool destructiva = true, string? icono = null)
    {
        var dialogo = new ConfirmacionWindow { Owner = propietario, Title = titulo };
        dialogo.TxtPregunta.Text = pregunta;
        dialogo.TxtMensaje.Text = mensaje;
        dialogo.TxtDetalle.Text = detalle ?? "";
        dialogo.PanelDetalle.Visibility = string.IsNullOrWhiteSpace(detalle) ? Visibility.Collapsed : Visibility.Visible;
        dialogo.BtnAtras.Content = textoAtras;
        dialogo.BtnConfirmar.Content = textoConfirmar;

        if (destructiva)
        {
            dialogo.BtnConfirmar.Style = (Style)dialogo.FindResource("BotonPeligro");
        }
        else
        {
            dialogo.BtnConfirmar.Style = (Style)dialogo.FindResource("BotonPrimario");
            dialogo.CirculoIcono.Background = (Brush)dialogo.FindResource("BrushPrimarioClaro");
            dialogo.TxtIcono.Foreground = (Brush)dialogo.FindResource("BrushPrimario");
            dialogo.TxtIcono.Text = "\uE897"; // interrogación
        }

        if (icono is not null) dialogo.TxtIcono.Text = icono;
        if (propietario is null) dialogo.WindowStartupLocation = WindowStartupLocation.CenterScreen;
        return dialogo.ShowDialog() == true;
    }

    /// <summary>
    /// Aviso informativo con un solo botón, con el mismo aspecto que las confirmaciones
    /// (sustituye al MessageBox de Windows para que todos los diálogos sean coherentes).
    /// </summary>
    /// <param name="esAviso">Si es true se muestra en ámbar (algo no se ha podido hacer); si no, en verde.</param>
    public static void Informar(Window? propietario, string titulo, string pregunta, string mensaje,
        string? detalle = null, string textoBoton = "Entendido", bool esAviso = true)
    {
        var dialogo = new ConfirmacionWindow { Owner = propietario, Title = titulo };
        dialogo.TxtPregunta.Text = pregunta;
        dialogo.TxtMensaje.Text = mensaje;
        dialogo.TxtDetalle.Text = detalle ?? "";
        dialogo.PanelDetalle.Visibility = string.IsNullOrWhiteSpace(detalle) ? Visibility.Collapsed : Visibility.Visible;

        dialogo.BtnAtras.Visibility = Visibility.Collapsed;
        dialogo.BtnConfirmar.Content = textoBoton;
        dialogo.BtnConfirmar.Style = (Style)dialogo.FindResource("BotonPrimario");
        dialogo.BtnConfirmar.IsDefault = true;
        dialogo.BtnConfirmar.IsCancel = true;

        dialogo.CirculoIcono.Background = (Brush)dialogo.FindResource(esAviso ? "BrushAvisoClaro" : "BrushPrimarioClaro");
        dialogo.TxtIcono.Foreground = (Brush)dialogo.FindResource(esAviso ? "BrushAviso" : "BrushPrimario");
        dialogo.TxtIcono.Text = esAviso ? "\uE7BA" : "\uE946"; // advertencia / información

        if (propietario is null) dialogo.WindowStartupLocation = WindowStartupLocation.CenterScreen;
        dialogo.ShowDialog();
    }

    private void BtnConfirmar_Click(object sender, RoutedEventArgs e) => DialogResult = true;
}
