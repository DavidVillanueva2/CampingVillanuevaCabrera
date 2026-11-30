using System.Reflection;
using System.Windows;

namespace GestionCamping.Vistas;

public partial class AcercaDeWindow : Window
{
    public AcercaDeWindow()
    {
        InitializeComponent();
        var version = Assembly.GetExecutingAssembly().GetName().Version;
        TxtVersion.Text = $"Versión {version?.ToString(3)} · Prototipo";
    }
}
