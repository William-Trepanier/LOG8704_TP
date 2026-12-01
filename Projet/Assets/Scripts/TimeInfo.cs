using System;

/// <summary>
/// Information sur le temps qui peut être le temps écoulé ou l'heure réelle
/// </summary>
public class TimeInfo
{
    public readonly double seconds;
    public readonly string label;
        
    public TimeInfo(double seconds)
    {
        this.seconds = seconds;
        var dateTimeOffset = DateTimeOffset.FromUnixTimeSeconds(Convert.ToInt64(seconds));
        label = dateTimeOffset.ToLocalTime().ToString("dd/MM/yyyy HH:mm:ss", FrenchUI.Culture);
    }

    public TimeInfo(double startTime, double duration)
    {
        var start = DateTimeOffset.FromUnixTimeSeconds(Convert.ToInt64(startTime));
        var end = start.AddSeconds(duration);
        
        var totalMonths = (end.Year - start.Year) * 12 + (end.Month - start.Month);
        if (start.AddMonths(totalMonths) > end) totalMonths--;
        
        var years = totalMonths / 12;
        var months = totalMonths % 12;
        var remaining = end - start.AddMonths(totalMonths);

        seconds = end.ToUnixTimeSeconds() - start.ToUnixTimeSeconds();
        string clock = FrenchUI.Format($"{remaining.Hours:00}:{remaining.Minutes:00}:{remaining.Seconds:00}");
        label = years > 0
            ? FrenchUI.Format($"{years} {(years == 1 ? "an" : "ans")} {months} mois {remaining.Days} j {clock}")
            : months > 0
                ? FrenchUI.Format($"{months} mois {remaining.Days} j {clock}")
                : FrenchUI.Format($"{remaining.Days} j {clock}");
    }

    public TimeInfo()
    {
        seconds = double.PositiveInfinity;
        label = "∞";
    }
}
