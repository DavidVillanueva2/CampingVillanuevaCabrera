using System.Windows;

namespace GestionCamping.Vistas;

/// <summary>
/// Evita que una ventana sea más grande que la zona útil de la pantalla (sin la barra de tareas).
/// Por ejemplo, un portátil de 1366×768 con el escalado al 125 % solo deja unos 1093×580 píxeles:
/// sin este ajuste, los botones de la parte inferior de los formularios quedarían fuera de la pantalla.
/// Se llama en el constructor de cada ventana, justo después de InitializeComponent.
/// </summary>
public static class AjustePantalla
{
    public static void Ajustar(Window ventana)
    {
        var area = SystemParameters.WorkArea; // en píxeles independientes del dispositivo
        if (ventana.MinWidth > area.Width) ventana.MinWidth = area.Width;
        if (ventana.MinHeight > area.Height) ventana.MinHeight = area.Height;
        if (!double.IsNaN(ventana.Width) && ventana.Width > area.Width) ventana.Width = area.Width;
        if (!double.IsNaN(ventana.Height) && ventana.Height > area.Height) ventana.Height = area.Height;
        // Las ventanas que se ajustan a su contenido no pueden crecer más que la pantalla
        if (ventana.SizeToContent != SizeToContent.Manual) ventana.MaxHeight = area.Height;
    }
}
