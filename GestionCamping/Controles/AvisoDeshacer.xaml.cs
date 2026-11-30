using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

namespace GestionCamping.Controles;

/// <summary>
/// Aviso que aparece abajo tras una acción (alta, baja, cambio) y desaparece solo a los 8 s.
/// Si la acción se puede revertir, ofrece el enlace «Deshacer».
/// Deshacer (y Ctrl+Z) solo funciona mientras el aviso está a la vista: al ocultarse, la acción
/// se descarta para que nada se revierta «a escondidas» minutos después.
/// </summary>
public partial class AvisoDeshacer : UserControl
{
    private readonly DispatcherTimer _temporizador = new() { Interval = TimeSpan.FromSeconds(8) };
    private Action? _deshacer;

    public AvisoDeshacer()
    {
        InitializeComponent();
        _temporizador.Tick += (_, _) => Ocultar();
        // Mientras el puntero está encima, el aviso no desaparece (da tiempo a pulsar «Deshacer»)
        MouseEnter += (_, _) => _temporizador.Stop();
        MouseLeave += (_, _) => { if (IsVisible) _temporizador.Start(); };
    }

    /// <summary>¿Hay una acción pendiente que se pueda deshacer?</summary>
    public bool PuedeDeshacer => _deshacer is not null;

    public void Mostrar(string texto, Action? deshacer = null)
    {
        TxtAviso.Text = texto;
        _deshacer = deshacer;
        BtnDeshacer.Visibility = deshacer is null ? Visibility.Collapsed : Visibility.Visible;
        Visibility = Visibility.Visible;
        _temporizador.Stop();
        _temporizador.Start();
    }

    public void Ocultar()
    {
        _temporizador.Stop();
        _deshacer = null;
        Visibility = Visibility.Collapsed;
    }

    /// <summary>Ejecuta la acción de deshacer (también desde Ctrl+Z en la sección).</summary>
    public void Deshacer()
    {
        var accion = _deshacer;
        _deshacer = null;
        Ocultar();
        accion?.Invoke();
    }

    private void BtnDeshacer_Click(object sender, RoutedEventArgs e) => Deshacer();

    private void BtnCerrar_Click(object sender, RoutedEventArgs e) => Ocultar();
}
