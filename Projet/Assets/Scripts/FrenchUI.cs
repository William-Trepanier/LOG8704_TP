using System;
using System.Globalization;

/// <summary>French presentation of UI values, independent of the device's language.</summary>
public static class FrenchUI
{
    public static readonly CultureInfo Culture = CultureInfo.GetCultureInfo("fr-CA");

    public static string Format(FormattableString text) => text.ToString(Culture);

    public static string Percent(double fraction) => Format($"{fraction * 100:F2} %");

    public static string TripPhaseName(TripPhase phase) => phase switch
    {
        TripPhase.Idle => "En attente",
        TripPhase.Accelerating => "Accélération",
        TripPhase.Flip => "Retournement",
        TripPhase.Decelerating => "Décélération",
        TripPhase.Arrived => "Arrivée",
        _ => "Phase inconnue"
    };
}
