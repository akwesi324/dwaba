namespace Dwaba.Api.Services;

/// <summary>Great-circle distance, used to sort listings by how close they are to a buyer.</summary>
public static class GeoDistance
{
    private const double EarthRadiusKm = 6371.0088;

    public static double Km(double lat1, double lon1, double lat2, double lon2)
    {
        var dLat = ToRad(lat2 - lat1);
        var dLon = ToRad(lon2 - lon1);
        var a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2)
                + Math.Cos(ToRad(lat1)) * Math.Cos(ToRad(lat2)) * Math.Sin(dLon / 2) * Math.Sin(dLon / 2);
        return EarthRadiusKm * 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
    }

    public static bool IsValidLat(double lat) => lat is >= -90 and <= 90;
    public static bool IsValidLon(double lon) => lon is >= -180 and <= 180;

    private static double ToRad(double deg) => deg * Math.PI / 180.0;
}
