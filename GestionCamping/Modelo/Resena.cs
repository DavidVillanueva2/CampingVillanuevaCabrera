namespace GestionCamping.Modelo;

/// <summary>Opinión de un cliente sobre un alojamiento (boceto 8).</summary>
public class Resena
{
    public int Id { get; set; }
    public string CodigoAlojamiento { get; set; } = "";
    public string Autor { get; set; } = "";
    public int Puntuacion { get; set; }
    public string Comentario { get; set; } = "";
    public DateTime Fecha { get; set; } = DateTime.Today;

    /// <summary>Foto opcional adjunta a la reseña (ruta de un fichero del disco).</summary>
    public string? Foto { get; set; }
}
