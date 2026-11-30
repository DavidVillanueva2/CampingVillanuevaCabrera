using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace GestionCamping.Servicios;

/// <summary>Carga de imágenes: recursos del proyecto o ficheros elegidos por el usuario.</summary>
public static class Imagenes
{
    /// <summary>
    /// Carga "Recursos/{carpeta}/{fichero}". Devuelve null si el fichero no existe,
    /// para que la interfaz pueda mostrar una alternativa (iniciales, ilustración...).
    /// </summary>
    public static ImageSource? Cargar(string carpeta, string? fichero)
    {
        if (string.IsNullOrWhiteSpace(fichero)) return null;
        try
        {
            var uri = new Uri($"pack://application:,,,/Recursos/{carpeta}/{fichero}", UriKind.Absolute);
            if (Application.GetResourceStream(uri) is null) return null;

            var imagen = new BitmapImage();
            imagen.BeginInit();
            imagen.UriSource = uri;
            imagen.CacheOption = BitmapCacheOption.OnLoad;
            imagen.EndInit();
            imagen.Freeze();
            return imagen;
        }
        catch (Exception)
        {
            return null;
        }
    }

    /// <summary>
    /// Carga una imagen del disco (foto adjuntada por el usuario). Se lee entera en memoria
    /// para no dejar el fichero bloqueado. Devuelve null si no existe o no es una imagen válida.
    /// </summary>
    public static ImageSource? CargarFichero(string? ruta, int anchoMaximo = 600)
    {
        if (string.IsNullOrWhiteSpace(ruta) || !System.IO.File.Exists(ruta)) return null;
        try
        {
            var imagen = new BitmapImage();
            imagen.BeginInit();
            imagen.UriSource = new Uri(ruta, UriKind.Absolute);
            imagen.CacheOption = BitmapCacheOption.OnLoad;
            imagen.DecodePixelWidth = anchoMaximo;
            imagen.EndInit();
            imagen.Freeze();
            return imagen;
        }
        catch (Exception)
        {
            return null;
        }
    }

    /// <summary>Filtro común para los diálogos de "Adjuntar foto".</summary>
    public const string FiltroImagenes = "Imágenes (*.jpg; *.jpeg; *.png; *.bmp)|*.jpg;*.jpeg;*.png;*.bmp";
}
