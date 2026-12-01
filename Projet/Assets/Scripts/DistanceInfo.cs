using Unity.Burst.CompilerServices;
using Unity.VisualScripting;

/// <summary>
/// Différentes échelles de distance
/// </summary>
public enum DistanceScale
{
    Meters,
    Kilometers,
    LightSeconds,
    AstronomicalUnits,
    LightYears,
    Parsec
}

/// <summary>
/// Distance que la navette spatiale a parcouru dans une échelle spécifique
/// </summary>
public struct DistanceInfo
{
    public readonly string label;
    
    private readonly double _distance;
    private readonly DistanceScale _scale;

    public DistanceInfo(double distanceInMeters)
    {
        (_scale, _distance) = distanceInMeters switch
        {
            <= Constants.MaxDistanceM => (DistanceScale.Meters, distanceInMeters),
            <= Constants.MaxDistanceKm => (DistanceScale.Kilometers, distanceInMeters / Constants.KilometersToMeters),
            <= Constants.MaxDistanceLightSeconds => (DistanceScale.LightSeconds, distanceInMeters / Constants.LightSecondsToMeters),
            <= Constants.MaxDistanceAstronomicalUnits => (DistanceScale.AstronomicalUnits, distanceInMeters / Constants.AstronomicalUnitsToMeters),
            <= Constants.MaxDistanceLightYears => (DistanceScale.LightYears, distanceInMeters / Constants.LightYearsToMeters),
            _ => (DistanceScale.Parsec, distanceInMeters / Constants.ParsecToMeters)
        };
        
        label = GetLabel(_distance, _scale);
    }
    
    public DistanceInfo(double distance, DistanceScale scale) 
        : this(Convert(distance, scale, DistanceScale.Meters))
    {
    }

    /// <summary>
    /// Retourne la valeur selon l'unité d'échelle demandé
    /// </summary>
    /// <param name="scale"></param>
    /// <returns></returns>
    public double Get(DistanceScale scale)
    {
        return scale == _scale ? _distance : Convert(_distance, _scale, scale);
    }
    
    /// <summary>
    /// Convertie une distance d'une échelle à une autre
    /// </summary>
    /// <param name="distance"></param>
    /// <param name="fromScale"></param>
    /// <param name="toScale"></param>
    /// <returns></returns>
    public static double Convert(double distance, DistanceScale fromScale, DistanceScale toScale)
    {
        return distance * GetMetersPerUnit(fromScale) / GetMetersPerUnit(toScale);
    }

    /// <summary>
    /// Transforme chaque unité en nombre de mètres
    /// </summary>
    /// <param name="unitScale"></param>
    /// <returns></returns>
    private static double GetMetersPerUnit(DistanceScale unitScale)
    {
        return unitScale switch
        {
            DistanceScale.Meters => 1.0,
            DistanceScale.Kilometers => Constants.KilometersToMeters,
            DistanceScale.LightSeconds => Constants.LightSecondsToMeters,
            DistanceScale.AstronomicalUnits => Constants.AstronomicalUnitsToMeters,
            DistanceScale.LightYears => Constants.LightYearsToMeters,
            _ => Constants.ParsecToMeters
        };
    }

    /// <summary>
    /// Retourne un label pour afficher la distance avec le bon unité
    /// </summary>
    /// <param name="value"></param>
    /// <param name="scale"></param>
    /// <returns></returns>
    private static string GetLabel(double value, DistanceScale scale)
    {
        return scale switch
        {
            DistanceScale.Meters => FrenchUI.Format($"{value:F4} m"),
            DistanceScale.Kilometers => FrenchUI.Format($"{value:F4} km"),
            DistanceScale.LightSeconds => FrenchUI.Format($"{value:F4} s.l."),
            DistanceScale.AstronomicalUnits => FrenchUI.Format($"{value:F4} ua"),
            DistanceScale.LightYears => FrenchUI.Format($"{value:F4} a.l."),
            _ => FrenchUI.Format($"{value:F4} pc")
        };
    }
}
