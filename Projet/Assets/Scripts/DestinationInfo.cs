using Unity.VisualScripting;

public class DestinationInfo
{
    public readonly DistanceInfo distance;
    public readonly TimeInfo timeRemaining;
    public readonly float distanceProgression;

    /// <summary>
    /// Progression du voyage dans le temps (0 à 1). Plus lisible que la distance, qui reste près de 0 %
    /// jusqu'à l'approche de la vitesse maximale.
    /// </summary>
    public readonly float timeProgression;

    public DestinationInfo(DistanceInfo distance, TimeInfo timeRemaining, float distanceProgression,
        float timeProgression)
    {
        this.distance = distance;
        this.timeRemaining = timeRemaining;
        this.distanceProgression = distanceProgression;
        this.timeProgression = timeProgression;
    }
}