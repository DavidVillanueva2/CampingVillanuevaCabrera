using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using GestionCamping.Modelo;
using GestionCamping.Servicios;

namespace GestionCamping.Vistas;

public partial class LoginWindow : Window
{
    private enum EstadoCampo { Neutro, Correcto, Error }

    private const int MaxIntentos = 3;
    private const int SegundosBloqueo = 30;

    private Usuario? _usuarioReconocido;
    private int _intentosFallidos;
    private int _segundosRestantes;
    private readonly DispatcherTimer _temporizadorBloqueo = new() { Interval = TimeSpan.FromSeconds(1) };

    public LoginWindow()
    {
        InitializeComponent();
        AjustePantalla.Ajustar(this);
        _temporizadorBloqueo.Tick += TemporizadorBloqueo_Tick;
    }

    /// <summary>Contraseña escrita, esté visible u oculta.</summary>
    private string Contrasena =>
        BtnVerContrasena.IsChecked == true ? TxtContrasenaVisible.Text : TxtContrasena.Password;

    // ───────────────────────── Usuario ─────────────────────────

    private void TxtUsuario_TextChanged(object sender, TextChangedEventArgs e)
    {
        OcultarMensaje();
        _usuarioReconocido = ServicioAutenticacion.BuscarUsuario(TxtUsuario.Text);
        AvatarUsuario.Usuario = _usuarioReconocido;

        if (_usuarioReconocido is not null)
        {
            EstablecerEstado(IndUsuario, IcoUsuario, EstadoCampo.Correcto, "Usuario reconocido.");
            TxtSaludo.Text = $"Hola, {_usuarioReconocido.Nombre}";
            TxtSubtitulo.Text = "Introduce tu contraseña para continuar";
        }
        else
        {
            EstablecerEstado(IndUsuario, IcoUsuario, EstadoCampo.Neutro, "Aquí verás si el usuario es reconocido.");
            TxtSaludo.Text = "Iniciar sesión";
            TxtSubtitulo.Text = "Introduce tus credenciales de gestor";
        }
    }

    private void TxtUsuario_LostFocus(object sender, RoutedEventArgs e)
    {
        // Solo se marca el error al abandonar el campo, no mientras se escribe
        if (!string.IsNullOrWhiteSpace(TxtUsuario.Text) && _usuarioReconocido is null)
            EstablecerEstado(IndUsuario, IcoUsuario, EstadoCampo.Error,
                "Este usuario no está registrado. Recuerda que distingue mayúsculas y minúsculas.");
    }

    // ───────────────────────── Contraseña ─────────────────────────

    private void TxtContrasena_PasswordChanged(object sender, RoutedEventArgs e) => ContrasenaModificada();

    private void TxtContrasenaVisible_TextChanged(object sender, TextChangedEventArgs e) => ContrasenaModificada();

    private void ContrasenaModificada()
    {
        OcultarMensaje();
        EstablecerEstado(IndContrasena, IcoContrasena, EstadoCampo.Neutro, "Aquí verás si la contraseña es incorrecta.");
    }

    private void BtnVerContrasena_Changed(object sender, RoutedEventArgs e)
    {
        bool mostrar = BtnVerContrasena.IsChecked == true;
        if (mostrar)
        {
            TxtContrasenaVisible.Text = TxtContrasena.Password;
            TxtContrasena.Visibility = Visibility.Collapsed;
            TxtContrasenaVisible.Visibility = Visibility.Visible;
            TxtContrasenaVisible.Focus();
            TxtContrasenaVisible.CaretIndex = TxtContrasenaVisible.Text.Length;
        }
        else
        {
            TxtContrasena.Password = TxtContrasenaVisible.Text;
            TxtContrasenaVisible.Visibility = Visibility.Collapsed;
            TxtContrasena.Visibility = Visibility.Visible;
            TxtContrasena.Focus();
        }
        BtnVerContrasena.Content = mostrar ? "\uED1A" : "\uE890"; // ojo tachado / ojo
        BtnVerContrasena.ToolTip = mostrar ? "Ocultar la contraseña" : "Mostrar la contraseña";
    }

    private void Contrasena_KeyEvent(object sender, RoutedEventArgs e) => ActualizarAvisoMayusculas();

    private void Window_Activated(object? sender, EventArgs e) => ActualizarAvisoMayusculas();

    private void ActualizarAvisoMayusculas()
    {
        // El usuario también distingue mayúsculas, así que el aviso sale en los dos campos
        bool enCampo = TxtUsuario.IsKeyboardFocused || TxtContrasena.IsKeyboardFocused || TxtContrasenaVisible.IsKeyboardFocused;
        AvisoMayusculas.Visibility = enCampo && Keyboard.IsKeyToggled(Key.CapsLock)
            ? Visibility.Visible
            : Visibility.Collapsed;
    }

    // ───────────────────────── Acciones ─────────────────────────

    private void BtnEntrar_Click(object sender, RoutedEventArgs e)
    {
        if (_temporizadorBloqueo.IsEnabled) return;

        // 1) Validación de campos obligatorios
        if (string.IsNullOrWhiteSpace(TxtUsuario.Text))
        {
            EstablecerEstado(IndUsuario, IcoUsuario, EstadoCampo.Error, "Campo obligatorio.");
            MostrarMensaje("Introduce tu nombre de usuario.");
            TxtUsuario.Focus();
            return;
        }
        if (string.IsNullOrEmpty(Contrasena))
        {
            EstablecerEstado(IndContrasena, IcoContrasena, EstadoCampo.Error, "Campo obligatorio.");
            MostrarMensaje("Introduce tu contraseña.");
            EnfocarContrasena(seleccionar: false);
            return;
        }

        // 2) Autenticación
        switch (ServicioAutenticacion.Autenticar(TxtUsuario.Text, Contrasena))
        {
            case ResultadoLogin.Correcto:
                _temporizadorBloqueo.Stop();
                new MainWindow().Show();
                Close();
                return;

            case ResultadoLogin.UsuarioNoExiste:
                EstablecerEstado(IndUsuario, IcoUsuario, EstadoCampo.Error, "Este usuario no está registrado.");
                RegistrarFallo($"El usuario «{TxtUsuario.Text.Trim()}» no está registrado. Comprueba que esté bien escrito: " +
                               "distingue mayúsculas y minúsculas.");
                TxtUsuario.Focus();
                TxtUsuario.SelectAll();
                break;

            case ResultadoLogin.ContrasenaIncorrecta:
                EstablecerEstado(IndContrasena, IcoContrasena, EstadoCampo.Error, "Contraseña incorrecta.");
                RegistrarFallo("La contraseña no es correcta. Recuerda que distingue mayúsculas y minúsculas.");
                EnfocarContrasena(seleccionar: true);
                break;
        }
    }

    private void RegistrarFallo(string motivo)
    {
        _intentosFallidos++;
        int restantes = MaxIntentos - _intentosFallidos;

        if (restantes <= 0)
        {
            IniciarBloqueo();
            return;
        }

        string aviso = restantes == 1 ? "Te queda 1 intento." : $"Te quedan {restantes} intentos.";
        MostrarMensaje($"{motivo}\n{aviso}");
    }

    private void IniciarBloqueo()
    {
        _segundosRestantes = SegundosBloqueo;
        HabilitarFormulario(false);
        MostrarMensajeBloqueo();
        _temporizadorBloqueo.Start();
    }

    private void TemporizadorBloqueo_Tick(object? sender, EventArgs e)
    {
        _segundosRestantes--;
        if (_segundosRestantes > 0)
        {
            MostrarMensajeBloqueo();
            return;
        }

        _temporizadorBloqueo.Stop();
        _intentosFallidos = 0;
        HabilitarFormulario(true);
        OcultarMensaje();
        EnfocarContrasena(seleccionar: true);
    }

    private void MostrarMensajeBloqueo() =>
        MostrarMensaje($"Demasiados intentos fallidos. Por seguridad, espera {_segundosRestantes} segundos antes de volver a intentarlo.",
            esAviso: true);

    private void HabilitarFormulario(bool habilitar)
    {
        TxtUsuario.IsEnabled = habilitar;
        TxtContrasena.IsEnabled = habilitar;
        TxtContrasenaVisible.IsEnabled = habilitar;
        BtnVerContrasena.IsEnabled = habilitar;
        BtnEntrar.IsEnabled = habilitar;
    }

    private void BtnOlvido_Click(object sender, RoutedEventArgs e)
    {
        var dialogo = new RecuperarContrasenaWindow(TxtUsuario.Text) { Owner = this };
        dialogo.ShowDialog();
    }

    private void BtnSalir_Click(object sender, RoutedEventArgs e) => Application.Current.Shutdown();

    private void Ayuda_Executed(object sender, ExecutedRoutedEventArgs e) =>
        AyudaWindow.Mostrar(this, "Iniciar sesión", $"""
            Para acceder a la aplicación:
            1. Escribe tu nombre de usuario. Si está registrado verás tu foto y una marca verde.
            2. Escribe tu contraseña. Pulsa el icono del ojo para comprobar lo que has escrito.
            3. Pulsa «Iniciar sesión» o la tecla Intro.
            • El usuario y la contraseña distinguen mayúsculas y minúsculas: «pcabrera» no es lo mismo que «PCabrera». Si Bloq Mayús está activado verás un aviso.
            • Tras {MaxIntentos} intentos fallidos el acceso se bloquea durante {SegundosBloqueo} segundos.
            • Si no recuerdas tu contraseña, usa el enlace «¿Has olvidado tu contraseña?».
            Atajos: Alt+U usuario · Alt+C contraseña · Intro iniciar sesión · F1 ayuda
            """);

    // ───────────────────────── Utilidades de interfaz ─────────────────────────

    private void EnfocarContrasena(bool seleccionar)
    {
        if (BtnVerContrasena.IsChecked == true)
        {
            TxtContrasenaVisible.Focus();
            if (seleccionar) TxtContrasenaVisible.SelectAll();
        }
        else
        {
            TxtContrasena.Focus();
            if (seleccionar) TxtContrasena.SelectAll();
        }
    }

    private void MostrarMensaje(string texto, bool esAviso = false)
    {
        var color = (Brush)FindResource(esAviso ? "BrushAviso" : "BrushError");
        PanelMensaje.Background = (Brush)FindResource(esAviso ? "BrushAvisoClaro" : "BrushErrorClaro");
        PanelMensaje.BorderBrush = color;
        TxtMensaje.Foreground = color;
        IcoMensaje.Foreground = color;
        IcoMensaje.Text = esAviso ? "\uE72E" : "\uE783"; // candado / error
        TxtMensaje.Text = texto;
        PanelMensaje.Visibility = Visibility.Visible;
    }

    private void OcultarMensaje()
    {
        if (!_temporizadorBloqueo.IsEnabled)
            PanelMensaje.Visibility = Visibility.Collapsed;
    }

    private void EstablecerEstado(Border indicador, TextBlock icono, EstadoCampo estado, string ayuda)
    {
        switch (estado)
        {
            case EstadoCampo.Correcto:
                indicador.Background = (Brush)FindResource("BrushPrimario");
                indicador.BorderBrush = (Brush)FindResource("BrushPrimario");
                icono.Text = "\uE73E"; // ✓
                break;
            case EstadoCampo.Error:
                indicador.Background = (Brush)FindResource("BrushError");
                indicador.BorderBrush = (Brush)FindResource("BrushError");
                icono.Text = "\uE711"; // ✕
                break;
            default:
                indicador.Background = Brushes.Transparent;
                indicador.BorderBrush = (Brush)FindResource("BrushBorde");
                icono.Text = "";
                break;
        }
        indicador.ToolTip = ayuda;
    }
}
