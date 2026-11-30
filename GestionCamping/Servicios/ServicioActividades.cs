using GestionCamping.Modelo;

namespace GestionCamping.Servicios;

/// <summary>
/// Monitores, actividades y reseñas de prueba (sin persistencia; los datos se crean en memoria
/// al arrancar y se pierden al cerrar la aplicación).
/// </summary>
public static class ServicioActividades
{
    public static List<Empleado> Empleados { get; } = CrearEmpleados();
    public static List<Actividad> Actividades { get; } = CrearActividades();
    public static List<Resena> Resenas { get; } = CrearResenas();

    public static readonly string[] Areas =
    [
        "Piscina", "Pista polideportiva", "Zona infantil", "Sala multiusos", "Río", "Bar-restaurante", "Entrada (punto de encuentro)"
    ];

    public static readonly string[] IdiomasDisponibles = ["Español", "Inglés", "Francés", "Alemán", "Portugués", "Italiano"];

    public static readonly string[] Puestos = ["Monitor", "Monitor de tiempo libre", "Guía de montaña", "Socorrista", "Animador"];

    // ───────────────────────── Monitores ─────────────────────────

    public static Empleado? BuscarEmpleado(int id) => Empleados.FirstOrDefault(m => m.Id == id);

    public static IEnumerable<Actividad> ActividadesDe(Empleado monitor) =>
        Actividades.Where(a => a.MonitorIds.Contains(monitor.Id));

    public static void AltaEmpleado(Empleado empleado)
    {
        empleado.Id = Empleados.Count == 0 ? 1 : Empleados.Max(m => m.Id) + 1;
        empleado.FechaAlta = DateTime.Today;
        Empleados.Add(empleado);
    }

    public static void ModificarEmpleado(Empleado original, Empleado cambios) => original.CopiarDe(cambios);

    /// <summary>Baja del monitor: se quita también de las actividades que impartía.</summary>
    /// <returns>Actividades de las que se ha quitado (para poder deshacer).</returns>
    public static List<Actividad> BajaEmpleado(Empleado monitor)
    {
        var afectadas = ActividadesDe(monitor).ToList();
        foreach (var actividad in afectadas) actividad.MonitorIds.Remove(monitor.Id);
        Empleados.Remove(monitor);
        return afectadas;
    }

    public static void DeshacerBajaEmpleado(Empleado monitor, int posicion, List<Actividad> actividades)
    {
        Empleados.Insert(Math.Clamp(posicion, 0, Empleados.Count), monitor);
        foreach (var actividad in actividades) actividad.MonitorIds.Add(monitor.Id);
    }

    // ───────────────────────── Actividades ─────────────────────────

    public static IEnumerable<Empleado> MonitoresDe(Actividad actividad) =>
        actividad.MonitorIds.Select(BuscarEmpleado).OfType<Empleado>();

    public static IEnumerable<Actividad> ActividadesEntre(DateTime desde, DateTime hasta) =>
        Actividades.Where(a => a.SeCelebraEntre(desde, hasta));

    public static void AltaActividad(Actividad actividad)
    {
        actividad.Id = Actividades.Count == 0 ? 1 : Actividades.Max(a => a.Id) + 1;
        Actividades.Add(actividad);
    }

    public static void ModificarActividad(Actividad original, Actividad cambios) => original.CopiarDe(cambios);

    public static void EliminarActividad(Actividad actividad) => Actividades.Remove(actividad);

    public static void DeshacerEliminarActividad(Actividad actividad, int posicion) =>
        Actividades.Insert(Math.Clamp(posicion, 0, Actividades.Count), actividad);

    // ───────────────────────── Reseñas ─────────────────────────

    public static IEnumerable<Resena> ResenasDe(string codigoAlojamiento) =>
        Resenas.Where(r => r.CodigoAlojamiento == codigoAlojamiento).OrderByDescending(r => r.Fecha);

    /// <summary>Reseñas más recientes de todos los alojamientos (para la pantalla de inicio).</summary>
    public static IEnumerable<Resena> ResenasRecientes(int cuantas) =>
        Resenas.OrderByDescending(r => r.Fecha).Take(cuantas);

    public static void PublicarResena(Resena resena)
    {
        resena.Id = Resenas.Count == 0 ? 1 : Resenas.Max(r => r.Id) + 1;
        Resenas.Add(resena);
    }

    public static void EliminarResena(Resena resena) => Resenas.Remove(resena);

    public static void DeshacerEliminarResena(Resena resena) => Resenas.Add(resena);

    // ───────────────────────── Datos de prueba ─────────────────────────

    private static List<Empleado> CrearEmpleados() =>
    [
        new() { Id = 1, Nombre = "Irene", Apellidos = "Castro Molina", Puesto = "Guía de montaña",
                Telefono = "611 234 567", Email = "irene.castro@campinglospinos.es",
                Idiomas = ["Español", "Inglés"], Formacion = "Técnico Deportivo en Media Montaña. Primeros auxilios.",
                DiasNoDisponible = [DayOfWeek.Monday], FechaAlta = new DateTime(2026, 5, 15) },
        new() { Id = 2, Nombre = "Marcos", Apellidos = "Ibáñez Torres", Puesto = "Socorrista",
                Telefono = "622 345 678", Email = "marcos.ibanez@campinglospinos.es", Telefono2 = "925 111 222",
                Idiomas = ["Español", "Francés"], Formacion = "Socorrista acuático (RFESS). Monitor de natación.",
                Turno = Turno.Manana, FechaAlta = new DateTime(2026, 6, 1) },
        new() { Id = 3, Nombre = "Nerea", Apellidos = "Gómez Ruiz", Puesto = "Monitor de tiempo libre",
                Telefono = "633 456 789", Email = "nerea.gomez@campinglospinos.es",
                Idiomas = ["Español", "Inglés", "Alemán"], Formacion = "Grado en Magisterio Infantil. Título de monitora de ocio y tiempo libre.",
                Restricciones = "", FechaAlta = new DateTime(2026, 6, 1) },
        new() { Id = 4, Nombre = "Álvaro", Apellidos = "Peña Díaz", Puesto = "Animador",
                Telefono = "644 567 890", Email = "alvaro.pena@campinglospinos.es",
                Idiomas = ["Español", "Inglés", "Portugués"], Formacion = "Técnico Superior en Animación Sociocultural y Turística.",
                DiasNoDisponible = [DayOfWeek.Sunday], Restricciones = "Prefiere no hacer más de dos actividades seguidas.",
                FechaAlta = new DateTime(2026, 6, 15) },
    ];

    /// <summary>
    /// Actividades de prueba. Las de verano tienen fechas fijas (julio y agosto); el resto se generan respecto
    /// a hoy, como las reservas, para que en cualquier época del año (p. ej. en la defensa de diciembre)
    /// haya actividades esta semana y la programación no salga vacía.
    /// </summary>
    private static List<Actividad> CrearActividades()
    {
        int año = DateTime.Today.Month >= 10 ? DateTime.Today.Year + 1 : DateTime.Today.Year;
        var verano = (Inicio: new DateTime(año, 7, 1), Fin: new DateTime(año, 8, 31));
        var todoElAño = (Inicio: DateTime.Today.AddMonths(-2), Fin: DateTime.Today.AddMonths(10));
        var proximoMes = (Inicio: DateTime.Today.AddDays(-7), Fin: DateTime.Today.AddDays(35));

        return
        [
            new() { Id = 1, Nombre = "Senderismo guiado", Destinatarios = Destinatarios.Todos, Area = "Entrada (punto de encuentro)",
                    Descripcion = "Ruta circular de 8 km por el pinar y la ribera del río, con paradas para observar aves y flora autóctona.",
                    Materiales = "Calzado de montaña, agua y gorra.", Inicio = todoElAño.Inicio, Fin = todoElAño.Fin,
                    Dias = [DayOfWeek.Saturday, DayOfWeek.Sunday], HoraInicio = new(10, 0, 0), HoraFin = new(13, 0, 0),
                    CupoMinimo = 4, CupoMaximo = 15, Inscritos = 9, PrecioHora = 0, MonitorIds = [1] },
            new() { Id = 2, Nombre = "Taller de cocina de campo", Destinatarios = Destinatarios.Adultos, Area = "Bar-restaurante",
                    Descripcion = "Aprende a preparar platos tradicionales en la barbacoa y la cocina de leña. Incluye degustación.",
                    Materiales = "Delantal (lo facilita el camping).", Inicio = todoElAño.Inicio, Fin = todoElAño.Fin,
                    Dias = [DayOfWeek.Friday], HoraInicio = new(18, 0, 0), HoraFin = new(20, 0, 0),
                    CupoMinimo = 4, CupoMaximo = 12, Inscritos = 5, PrecioHora = 8, MonitorIds = [4] },
            new() { Id = 3, Nombre = "Cuentacuentos junto al fuego", Destinatarios = Destinatarios.Ninos, Area = "Sala multiusos",
                    Descripcion = "Historias y leyendas del bosque para los más pequeños, con chocolate caliente al final.",
                    Materiales = "Ninguno.", Inicio = todoElAño.Inicio, Fin = todoElAño.Fin,
                    Dias = [DayOfWeek.Saturday], HoraInicio = new(19, 0, 0), HoraFin = new(20, 0, 0),
                    CupoMinimo = 3, CupoMaximo = 20, Inscritos = 12, PrecioHora = 0, MonitorIds = [3] },
            new() { Id = 4, Nombre = "Cursillo de natación", Destinatarios = Destinatarios.Ninos, Area = "Piscina",
                    Descripcion = "Clases por niveles para niños de 4 a 12 años. Grupos reducidos.",
                    Materiales = "Bañador, gorro y toalla.", Inicio = verano.Inicio, Fin = verano.Fin,
                    Dias = [DayOfWeek.Monday, DayOfWeek.Wednesday, DayOfWeek.Friday], HoraInicio = new(10, 0, 0), HoraFin = new(11, 0, 0),
                    CupoMinimo = 4, CupoMaximo = 8, Inscritos = 0, PrecioHora = 6, PrecioMes = 60, MonitorIds = [2] },
            new() { Id = 5, Nombre = "Aquagym", Destinatarios = Destinatarios.Adultos, Area = "Piscina",
                    Descripcion = "Ejercicio suave en el agua al ritmo de la música. Apto para todas las edades adultas.",
                    Materiales = "Bañador y toalla.", Inicio = verano.Inicio, Fin = verano.Fin,
                    Dias = [DayOfWeek.Tuesday, DayOfWeek.Thursday], HoraInicio = new(11, 30, 0), HoraFin = new(12, 30, 0),
                    CupoMinimo = 5, CupoMaximo = 20, Inscritos = 0, PrecioHora = 4, PrecioMes = 35, MonitorIds = [2] },
            new() { Id = 6, Nombre = "Campamento urbano infantil", Destinatarios = Destinatarios.Ninos, Area = "Zona infantil",
                    Descripcion = "Juegos, manualidades y gymkanas en inglés y español para niños de 5 a 11 años.",
                    Materiales = "Ropa cómoda, crema solar y almuerzo.", Inicio = verano.Inicio, Fin = verano.Fin,
                    Dias = [DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday],
                    HoraInicio = new(9, 30, 0), HoraFin = new(13, 30, 0),
                    CupoMinimo = 6, CupoMaximo = 25, Inscritos = 0, PrecioMes = 150, MonitorIds = [3, 4] },
            new() { Id = 7, Nombre = "Torneo de vóley", Destinatarios = Destinatarios.Todos, Area = "Pista polideportiva",
                    Descripcion = "Torneo semanal por equipos mixtos. Inscripción en recepción.",
                    Materiales = "Ropa deportiva.", Inicio = verano.Inicio, Fin = verano.Fin,
                    Dias = [DayOfWeek.Saturday], HoraInicio = new(18, 0, 0), HoraFin = new(20, 30, 0),
                    CupoMinimo = 8, CupoMaximo = 24, Inscritos = 0, PrecioHora = 0, MonitorIds = [4] },
            new() { Id = 8, Nombre = "Yoga suave", Destinatarios = Destinatarios.Adultos, Area = "Sala multiusos",
                    Descripcion = "Sesión de estiramientos y respiración para empezar el día con calma. Para todos los niveles.",
                    Materiales = "Ropa cómoda (las esterillas las pone el camping).", Inicio = todoElAño.Inicio, Fin = todoElAño.Fin,
                    Dias = [DayOfWeek.Tuesday, DayOfWeek.Thursday], HoraInicio = new(9, 30, 0), HoraFin = new(10, 30, 0),
                    CupoMinimo = 4, CupoMaximo = 12, Inscritos = 6, PrecioHora = 5, MonitorIds = [3] },
            new() { Id = 9, Nombre = "Taller de manualidades", Destinatarios = Destinatarios.Ninos, Area = "Sala multiusos",
                    Descripcion = "Adornos con piñas, hojas y otros materiales del bosque para llevarse a casa.",
                    Materiales = "Ninguno.", Inicio = todoElAño.Inicio, Fin = todoElAño.Fin,
                    Dias = [DayOfWeek.Wednesday], HoraInicio = new(17, 30, 0), HoraFin = new(19, 0, 0),
                    CupoMinimo = 4, CupoMaximo = 15, Inscritos = 2, PrecioHora = 0, MonitorIds = [4] },
            new() { Id = 10, Nombre = "Ruta en bicicleta", Destinatarios = Destinatarios.Todos, Area = "Entrada (punto de encuentro)",
                    Descripcion = "Recorrido de 15 km por caminos rurales hasta el embalse. Bicicletas de alquiler en recepción.",
                    Materiales = "Casco obligatorio, agua y ropa de abrigo.", Inicio = proximoMes.Inicio, Fin = proximoMes.Fin,
                    Dias = [DayOfWeek.Monday], HoraInicio = new(10, 0, 0), HoraFin = new(12, 30, 0),
                    CupoMinimo = 3, CupoMaximo = 10, Inscritos = 4, PrecioHora = 4, MonitorIds = [1] },
            new() { Id = 11, Nombre = "Mercadillo de artesanía", Destinatarios = Destinatarios.Todos, Area = "Bar-restaurante",
                    Descripcion = "Puestos de artesanos y productores de la comarca: miel, quesos, cerámica y juguetes de madera.",
                    Materiales = "Ninguno.", Inicio = proximoMes.Inicio, Fin = proximoMes.Fin,
                    Dias = [DayOfWeek.Sunday], HoraInicio = new(11, 0, 0), HoraFin = new(14, 0, 0),
                    CupoMinimo = 1, CupoMaximo = 60, Inscritos = 0, PrecioHora = 0, MonitorIds = [] },
        ];
    }

    private static List<Resena> CrearResenas()
    {
        var hoy = DateTime.Today;
        int id = 1;
        Resena R(string codigo, string autor, int puntos, string comentario, int haceDias) =>
            new() { Id = id++, CodigoAlojamiento = codigo, Autor = autor, Puntuacion = puntos, Comentario = comentario, Fecha = hoy.AddDays(-haceDias) };

        return
        [
            R("B-02", "Familia García", 5, "Muy cómodo para ir con niños y la piscina está al lado. Repetiremos.", 40),
            R("B-02", "Javier M.", 4, "Bungalow limpio y bien equipado. El sofá cama es algo incómodo.", 75),
            R("B-02", "Laura P.", 5, "El personal encantador y la terraza perfecta para cenar.", 120),
            R("B-02", "Pepe", 2, "Bastante mal situado: hay mucho ruido por la noche junto a la piscina.", 150),
            R("B-01", "Marta y Dani", 5, "Precioso, con vistas al río. Ideal para desconectar.", 30),
            R("B-01", "Sergio", 4, "Pequeño pero muy acogedor. Lo recomiendo.", 90),
            R("P-01", "Andrés", 4, "Parcela con muy buena sombra y tranquila.", 60),
            R("P-02", "Carmen R.", 3, "Bien situada pero da mucho el sol por la tarde.", 50),
            R("P-05", "Jorge N.", 5, "La parcela deluxe merece la pena: el baño privado es un lujo.", 20),
            R("P-05", "Elena", 5, "Amplísima y muy bien cuidada.", 200),
            R("B-04", "Grupo Senderista", 4, "Perfecto para grupos. Mucho espacio.", 100),
        ];
    }
}
