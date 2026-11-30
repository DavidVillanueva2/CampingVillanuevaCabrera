using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using GestionCamping.Servicios;

namespace GestionCamping.Vistas;

/// <summary>
/// RF-02: recuperación de contraseña. En el prototipo el envío del correo es simulado.
/// </summary>
public partial class RecuperarContrasenaWindow : Window
{
    private bool _enviado;

    public RecuperarContrasenaWindow(string usuarioInicial)
    {
        InitializeComponent();
        TxtIdentificador.Text = usuarioInicial.Trim();
        TxtIdentificador.SelectAll();
    }

    private void TxtIdentificador_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (!_enviado) PanelResultado.Visibility = Visibility.Collapsed;
    }

    private void BtnEnviar_Click(object sender, RoutedEventArgs e)
    {
        if (_enviado)
        {
            DialogResult = true;
            return;
        }

        var texto = TxtIdentificador.Text.Trim();
        if (texto.Length == 0)
        {
            MostrarResultado("Escribe tu usuario o tu correo electrónico.", error: true);
            TxtIdentificador.Focus();
            return;
        }

        var usuario = ServicioAutenticacion.BuscarPorUsuarioOEmail(texto);
        if (usuario is null)
        {
            MostrarResultado("No encontramos ninguna cuenta con ese usuario o correo. " +
                             "Si el problema continúa, contacta con la dirección del camping.", error: true);
            TxtIdentificador.Focus();
            TxtIdentificador.SelectAll();
            return;
        }

        MostrarResultado($"Listo. Hemos enviado las instrucciones a {OcultarEmail(usuario.Email)}. " +
                         "Revisa tu bandeja de entrada.", error: false);
        _enviado = true;
        TxtIdentificador.IsEnabled = false;
        BtnCancelar.Visibility = Visibility.Collapsed;
        BtnEnviar.Content = "Volver al inicio de sesión";
        BtnEnviar.ToolTip = null;
        BtnEnviar.Focus();
    }

    private void MostrarResultado(string texto, bool error)
    {
        var color = (Brush)FindResource(error ? "BrushError" : "BrushPrimarioOscuro");
        PanelResultado.Background = (Brush)FindResource(error ? "BrushErrorClaro" : "BrushPrimarioClaro");
        PanelResultado.BorderBrush = color;
        TxtResultado.Foreground = color;
        IcoResultado.Foreground = color;
        IcoResultado.Text = error ? "\uE783" : "\uE73E";
        TxtResultado.Text = texto;
        PanelResultado.Visibility = Visibility.Visible;
    }

    /// <summary>pcabrera@dominio.es → pc******@dominio.es</summary>
    private static string OcultarEmail(string email)
    {
        int arroba = email.IndexOf('@');
        if (arroba <= 2) return email;
        return email[..2] + new string('*', arroba - 2) + email[arroba..];
    }
}
