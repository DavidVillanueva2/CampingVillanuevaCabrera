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
}
