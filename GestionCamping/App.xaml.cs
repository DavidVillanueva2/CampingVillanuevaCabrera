using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Markup;

namespace GestionCamping;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        // Fechas y textos de controles en español, independientemente del idioma del equipo
        var cultura = new CultureInfo("es-ES");
        CultureInfo.DefaultThreadCurrentCulture = cultura;
        CultureInfo.DefaultThreadCurrentUICulture = cultura;
        Thread.CurrentThread.CurrentCulture = cultura;
        Thread.CurrentThread.CurrentUICulture = cultura;
        FrameworkElement.LanguageProperty.OverrideMetadata(typeof(FrameworkElement),
            new FrameworkPropertyMetadata(XmlLanguage.GetLanguage(cultura.IetfLanguageTag)));

        // Evita que la aplicación "se cierre sin más" ante un error inesperado
        DispatcherUnhandledException += (_, args) =>
        {
            // Registro técnico para poder diagnosticar el fallo (en la carpeta temporal del usuario)
            try
            {
                File.AppendAllText(Path.Combine(Path.GetTempPath(), "GestionCamping-errores.log"),
                    $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {args.Exception}{Environment.NewLine}{Environment.NewLine}");
            }
            catch (IOException) { /* el registro nunca debe provocar otro error */ }

            MessageBox.Show($"Se ha producido un error inesperado:\n\n{args.Exception.Message}",
                "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            args.Handled = true;
        };

        base.OnStartup(e);
    }
}
