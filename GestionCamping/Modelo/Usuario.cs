namespace GestionCamping.Modelo;

/// <summary>Persona encargada de la gestión del camping (único rol de la aplicación).</summary>
public class Usuario
{
    public string Login { get; init; } = "";
    public string Contrasena { get; init; } = "";
    public string Nombre { get; init; } = "";
    public string Apellidos { get; init; } = "";
    public string Cargo { get; init; } = "";
    public string Email { get; init; } = "";

    /// <summary>Nombre del fichero de la foto en Recursos/Fotos (puede estar vacío).</summary>
    public string? Foto { get; init; }

    /// <summary>Fecha del último acceso registrado (null si nunca ha accedido).</summary>
    public DateTime? UltimoAcceso { get; set; }

    public string NombreCompleto => $"{Nombre} {Apellidos}".Trim();

    public string Iniciales
    {
        get
        {
            var inicialNombre = Nombre.Length > 0 ? Nombre[0].ToString() : "";
            var inicialApellido = Apellidos.Length > 0 ? Apellidos[0].ToString() : "";
            return (inicialNombre + inicialApellido).ToUpperInvariant();
        }
    }
}
