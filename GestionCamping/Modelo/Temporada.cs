namespace GestionCamping.Modelo;

public enum Temporada
{
    Baja,
    Media,
    Alta
}

/// <summary>Calendario de temporadas y cálculo de precios de una estancia.</summary>
public static class Tarifas
{
    /// <summary>
    /// Alta: julio y agosto. Media: junio, septiembre y Navidad (20 dic - 6 ene). Baja: resto del año.
    /// </summary>
    public static Temporada TemporadaDe(DateTime fecha)
    {
        if (fecha.Month is 7 or 8) return Temporada.Alta;
        if (fecha.Month is 6 or 9) return Temporada.Media;
        if ((fecha.Month == 12 && fecha.Day >= 20) || (fecha.Month == 1 && fecha.Day <= 6)) return Temporada.Media;
        return Temporada.Baja;
    }

    public static string Nombre(Temporada temporada) => temporada switch
    {
        Temporada.Alta => "Temporada alta",
        Temporada.Media => "Temporada media",
        _ => "Temporada baja"
    };

    /// <summary>Precio total sumando cada noche con la tarifa de su temporada.</summary>
    public static decimal PrecioEstancia(Alojamiento alojamiento, DateTime entrada, DateTime salida)
    {
        decimal total = 0;
        for (var noche = entrada.Date; noche < salida.Date; noche = noche.AddDays(1))
            total += alojamiento.PrecioPara(TemporadaDe(noche));
        return total;
    }
}
