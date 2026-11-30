using System.Globalization;
using System.Windows;
using System.Xml.Linq;
using GestionCamping.Modelo;

namespace GestionCamping.Servicios;

public enum ResultadoLogin
{
    Correcto,
    UsuarioNoExiste,
    ContrasenaIncorrecta
}

/// <summary>
/// Autenticación contra los datos de prueba (Datos/usuarios.xml).
/// No hay persistencia: los cambios (p. ej. el último acceso) se pierden al cerrar la aplicación.
/// </summary>
public static class ServicioAutenticacion
{
    private static readonly List<Usuario> Usuarios = CargarUsuarios();

    /// <summary>Usuario con la sesión abierta.</summary>
    public static Usuario? UsuarioActual { get; private set; }

    /// <summary>Último acceso del usuario actual ANTES de iniciar esta sesión.</summary>
    public static DateTime? AccesoAnterior { get; private set; }

    /// <summary>
    /// Busca un usuario por su nombre de usuario. Distingue mayúsculas y minúsculas, igual que la contraseña,
    /// para que los dos campos del formulario sigan la misma regla.
    /// </summary>
    public static Usuario? BuscarUsuario(string? login)
    {
        if (string.IsNullOrWhiteSpace(login)) return null;
        return Usuarios.FirstOrDefault(u => string.Equals(u.Login, login.Trim(), StringComparison.Ordinal));
    }

    /// <summary>
    /// Busca por nombre de usuario (distingue mayúsculas) o por correo electrónico
    /// (no las distingue, porque las direcciones de correo tampoco lo hacen).
    /// </summary>
    public static Usuario? BuscarPorUsuarioOEmail(string? texto)
    {
        if (string.IsNullOrWhiteSpace(texto)) return null;
        return BuscarUsuario(texto) ?? Usuarios.FirstOrDefault(u =>
            string.Equals(u.Email, texto.Trim(), StringComparison.OrdinalIgnoreCase));
    }

    public static ResultadoLogin Autenticar(string login, string contrasena)
    {
        var usuario = BuscarUsuario(login);
        if (usuario is null) return ResultadoLogin.UsuarioNoExiste;
        if (usuario.Contrasena != contrasena) return ResultadoLogin.ContrasenaIncorrecta;

        AccesoAnterior = usuario.UltimoAcceso;
        usuario.UltimoAcceso = DateTime.Now;
        UsuarioActual = usuario;
        return ResultadoLogin.Correcto;
    }

    public static void CerrarSesion()
    {
        UsuarioActual = null;
        AccesoAnterior = null;
    }

    private static List<Usuario> CargarUsuarios()
    {
        var recurso = Application.GetResourceStream(
            new Uri("pack://application:,,,/Datos/usuarios.xml", UriKind.Absolute));
        if (recurso is null) return [];

        using var flujo = recurso.Stream;
        var documento = XDocument.Load(flujo);

        return documento.Root!.Elements("usuario").Select(e => new Usuario
        {
            Login = (string?)e.Attribute("login") ?? "",
            Contrasena = (string?)e.Attribute("contrasena") ?? "",
            Nombre = (string?)e.Attribute("nombre") ?? "",
            Apellidos = (string?)e.Attribute("apellidos") ?? "",
            Cargo = (string?)e.Attribute("cargo") ?? "",
            Email = (string?)e.Attribute("email") ?? "",
            Foto = (string?)e.Attribute("foto"),
            UltimoAcceso = DateTime.TryParse((string?)e.Attribute("ultimoAcceso"),
                CultureInfo.InvariantCulture, DateTimeStyles.None, out var fecha) ? fecha : null
        }).ToList();
    }
}
