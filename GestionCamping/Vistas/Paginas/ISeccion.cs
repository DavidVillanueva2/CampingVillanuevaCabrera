namespace GestionCamping.Vistas.Paginas;

/// <summary>Sección mostrada en la ventana principal. Aporta su propio texto de ayuda (F1).</summary>
public interface ISeccion
{
    string Titulo { get; }
    string Ayuda { get; }
}
