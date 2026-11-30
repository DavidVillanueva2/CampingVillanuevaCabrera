using System.Globalization;
using System.Windows.Media;
using GestionCamping.Modelo;
using GestionCamping.Servicios;

namespace GestionCamping.Vistas.Modelos;

/// <summary>Datos de un monitor preparados para mostrarlos en la lista y en su ficha.</summary>
public class TarjetaEmpleado(Empleado empleado)
{
    private static readonly CultureInfo Es = new("es-ES");

    public Empleado Empleado { get; } = empleado;
    public int Id => Empleado.Id;
    public string NombreCompleto => Empleado.NombreCompleto;
    public string Iniciales => Empleado.Iniciales;
    public string Puesto => Empleado.Puesto;
    public ImageSource? Foto { get; } = Imagenes.CargarFichero(empleado.Foto);
    public bool TieneFoto => Foto is not null;

    public List<string> Idiomas => Empleado.Idiomas;
    public string IdiomasTexto => Empleado.Idiomas.Count == 0 ? "Sin idiomas indicados" : string.Join(" · ", Empleado.Idiomas);

    public string Telefonos => Empleado.Telefono2 is null ? Empleado.Telefono : $"{Empleado.Telefono}  ·  {Empleado.Telefono2}";
    public string Emails => Empleado.Email2 is null ? Empleado.Email : $"{Empleado.Email}\n{Empleado.Email2}";

    public string Formacion => string.IsNullOrWhiteSpace(Empleado.Formacion) ? "No indicada." : Empleado.Formacion;
    /// <summary>Disponibilidad (días y turno), observaciones y, si los hay, conflictos con las actividades que tiene asignadas.</summary>
    public string Restricciones
    {
        get
        {
            var lineas = new List<string> { Empleado.TieneRestricciones ? Empleado.ResumenDisponibilidad + "." : "Sin restricciones: disponible todos los días, mañana y tarde." };
            if (!string.IsNullOrWhiteSpace(Empleado.Restricciones)) lineas.Add(Empleado.Restricciones);
            lineas.AddRange(Conflictos.Select(c => $"⚠ {c}"));
            return string.Join("\n", lineas);
        }
    }

    public bool TieneRestricciones => Empleado.TieneRestricciones || !string.IsNullOrWhiteSpace(Empleado.Restricciones);

    /// <summary>Actividades asignadas que no encajan con su disponibilidad.</summary>
    public List<string> Conflictos =>
        ServicioActividades.ActividadesDe(Empleado)
            .Select(a => (a, motivo: Empleado.ConflictoCon(a)))
            .Where(x => x.motivo is not null)
            .Select(x => $"Tiene asignada «{x.a.Nombre}» ({new TarjetaActividad(x.a).HorarioTexto}), pero {x.motivo}.")
            .ToList();

    public bool TieneConflictos => Conflictos.Count > 0;

    public string AltaTexto => $"De alta desde el {Empleado.FechaAlta.ToString("d 'de' MMMM 'de' yyyy", Es)}";

    public List<TarjetaActividad> Actividades =>
        ServicioActividades.ActividadesDe(Empleado).Select(a => new TarjetaActividad(a)).ToList();

    public bool TieneActividades => ServicioActividades.ActividadesDe(Empleado).Any();

    public string ActividadesResumen => ServicioActividades.ActividadesDe(Empleado).Count() switch
    {
        0 => "Sin actividades asignadas",
        1 => "1 actividad",
        int n => $"{n} actividades"
    };

    public bool Coincide(string? busqueda) => TarjetaActividad.ContieneSinTildes(
        $"{Empleado.NombreCompleto} {Empleado.Puesto} {Empleado.Telefono} {Empleado.Email} {string.Join(' ', Empleado.Idiomas)}", busqueda);

    public override string ToString() => NombreCompleto; // nombre accesible en la lista (lectores de pantalla y pruebas)
}
