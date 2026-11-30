using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace GestionCamping.Controles;

/// <summary>
/// Selector numérico entero con botones − / + y límites mínimo y máximo.
/// El número se puede escribir directamente (útil en rangos grandes, como el cupo de una actividad);
/// los botones se pueden mantener pulsados, y las flechas cambian el valor de uno en uno (Mayús + flecha, de cinco en cinco).
/// La rueda del ratón solo cambia el valor cuando el contador tiene el foco: si no, desplaza el formulario.
/// </summary>
public partial class Contador : UserControl
{
    private const int PasoGrande = 5;

    public static readonly DependencyProperty ValorProperty = DependencyProperty.Register(
        nameof(Valor), typeof(int), typeof(Contador),
        new FrameworkPropertyMetadata(0, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
            (d, _) => ((Contador)d).ValorModificado()));

    public static readonly DependencyProperty MinimoProperty = DependencyProperty.Register(
        nameof(Minimo), typeof(int), typeof(Contador), new PropertyMetadata(0, (d, _) => ((Contador)d).Refrescar()));

    public static readonly DependencyProperty MaximoProperty = DependencyProperty.Register(
        nameof(Maximo), typeof(int), typeof(Contador), new PropertyMetadata(10, (d, _) => ((Contador)d).Refrescar()));

    /// <summary>Texto que acompaña al número en los tooltips (p. ej. "adultos").</summary>
    public string Unidad { get; set; } = "";

    public event EventHandler? ValorCambiado;

    public int Valor { get => (int)GetValue(ValorProperty); set => SetValue(ValorProperty, value); }
    public int Minimo { get => (int)GetValue(MinimoProperty); set => SetValue(MinimoProperty, value); }
    public int Maximo { get => (int)GetValue(MaximoProperty); set => SetValue(MaximoProperty, value); }

    public Contador()
    {
        InitializeComponent();
        Loaded += (_, _) =>
        {
            Refrescar();
            if (!string.IsNullOrEmpty(Unidad)) AutomationProperties.SetName(TxtValor, Unidad);
        };
        PreviewKeyDown += Contador_PreviewKeyDown;
        PreviewMouseWheel += Contador_PreviewMouseWheel;

        // Una etiqueta con tecla de acceso (Label.Target) enfoca el contador: el foco pasa al número
        GotKeyboardFocus += (_, e) =>
        {
            if (ReferenceEquals(e.NewFocus, this)) TxtValor.Focus();
        };
    }

    private void BtnMenos_Click(object sender, RoutedEventArgs e) => Cambiar(-1);
    private void BtnMas_Click(object sender, RoutedEventArgs e) => Cambiar(+1);

    private void Contador_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        int paso = Keyboard.Modifiers.HasFlag(ModifierKeys.Shift) ? PasoGrande : 1;
        switch (e.Key)
        {
            case Key.Up or Key.Add or Key.OemPlus:
                Cambiar(+paso); e.Handled = true; break;
            case Key.Down or Key.Subtract or Key.OemMinus:
                Cambiar(-paso); e.Handled = true; break;
            case Key.PageUp:
                Cambiar(+PasoGrande); e.Handled = true; break;
            case Key.PageDown:
                Cambiar(-PasoGrande); e.Handled = true; break;
            case Key.Enter:
                ConfirmarTexto(); break; // sin marcar como manejado: el formulario puede seguir usando Intro
            case Key.Escape when TxtValor.Text != Valor.ToString():
                Refrescar(); e.Handled = true; break; // deshace lo escrito sin cerrar la ventana
        }
    }

    /// <summary>
    /// Prevención de errores: la rueda solo cambia el número si el contador tiene el foco.
    /// Si no, el evento se pasa al contenedor para que el formulario se desplace con normalidad.
    /// </summary>
    private void Contador_PreviewMouseWheel(object sender, MouseWheelEventArgs e)
    {
        e.Handled = true;
        if (IsKeyboardFocusWithin)
        {
            Cambiar(e.Delta > 0 ? 1 : -1);
            return;
        }

        if (VisualTreeHelper.GetParent(this) is UIElement padre)
        {
            padre.RaiseEvent(new MouseWheelEventArgs(e.MouseDevice, e.Timestamp, e.Delta)
            {
                RoutedEvent = MouseWheelEvent,
                Source = this
            });
        }
    }

    // ───────────────────────── Número escrito a mano ─────────────────────────

    private void TxtValor_PreviewTextInput(object sender, TextCompositionEventArgs e) =>
        e.Handled = !e.Text.All(char.IsDigit);

    private void TxtValor_GotKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e) =>
        Dispatcher.BeginInvoke(TxtValor.SelectAll);

    private void TxtValor_LostKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e) => ConfirmarTexto();

    /// <summary>Aplica el número escrito, ajustándolo a los límites. Si no es válido, se recupera el anterior.</summary>
    private void ConfirmarTexto()
    {
        if (TxtValor.Text == Valor.ToString()) return;
        if (int.TryParse(TxtValor.Text, out int escrito))
            Valor = Math.Clamp(escrito, Minimo, Maximo);
        Refrescar(); // muestra el valor definitivo (p. ej. si se ha ajustado al máximo)
    }

    private void Cambiar(int incremento)
    {
        ConfirmarTexto();
        Valor = Math.Clamp(Valor + incremento, Minimo, Maximo);
        if (TxtValor.IsKeyboardFocused) TxtValor.SelectAll();
    }

    private void ValorModificado()
    {
        Refrescar();
        ValorCambiado?.Invoke(this, EventArgs.Empty);
    }

    private void Refrescar()
    {
        TxtValor.Text = Valor.ToString();
        BtnMenos.IsEnabled = Valor > Minimo;
        BtnMas.IsEnabled = Valor < Maximo;
        BtnMenos.ToolTip = Valor > Minimo ? $"Quitar uno ({Unidad}). Mantén pulsado para restar más rápido" : $"Mínimo: {Minimo}";
        BtnMas.ToolTip = Valor < Maximo ? $"Añadir uno ({Unidad}). Mantén pulsado para sumar más rápido" : $"Máximo: {Maximo}";
        TxtValor.ToolTip = $"Escribe el número o usa las flechas (Mayús + flecha: de {PasoGrande} en {PasoGrande}). Entre {Minimo} y {Maximo}";
        ToolTipService.SetShowOnDisabled(BtnMenos, true);
        ToolTipService.SetShowOnDisabled(BtnMas, true);
    }
}
