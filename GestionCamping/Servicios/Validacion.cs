using System.Text.RegularExpressions;

namespace GestionCamping.Servicios;

/// <summary>Validaciones de formato de los datos introducidos por el usuario.</summary>
public static partial class Validacion
{
    // 9 cifras (fijo o móvil español), con espacios opcionales y prefijo internacional opcional
    [GeneratedRegex(@"^(\+\d{2,3}\s?)?[6-9](\s?\d){8}$")]
    private static partial Regex PatronTelefono();

    [GeneratedRegex(@"^[^@\s]+@[^@\s]+\.[^@\s]{2,}$")]
    private static partial Regex PatronEmail();

    public static bool EsTelefono(string? texto) =>
        !string.IsNullOrWhiteSpace(texto) && PatronTelefono().IsMatch(texto.Trim());

    public static bool EsEmail(string? texto) =>
        !string.IsNullOrWhiteSpace(texto) && PatronEmail().IsMatch(texto.Trim());

    /// <summary>Nombre con al menos dos letras.</summary>
    public static bool EsNombre(string? texto) =>
        !string.IsNullOrWhiteSpace(texto) && texto.Trim().Count(char.IsLetter) >= 2;

    /// <summary>
    /// Deja un número escrito por el usuario en formato español (coma decimal) antes de leerlo.
    /// El punto se toma como separador de miles si lleva 3 cifras detrás ("1.000"),
    /// y como coma decimal en otro caso ("22.50" → "22,50").
    /// </summary>
    public static string NormalizarNumero(string texto)
    {
        var limpio = texto.Trim();
        if (limpio.Contains(',') || !limpio.Contains('.')) return limpio;
        int cifrasTrasPunto = limpio.Length - limpio.LastIndexOf('.') - 1;
        return cifrasTrasPunto == 3 ? limpio : limpio.Replace('.', ',');
    }
}
