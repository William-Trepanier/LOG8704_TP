using TMPro;
using UnityEngine;

/// <summary>
/// Affiche des informations de débogage sur l'expérience
/// </summary>
public class DebugInfo : MonoBehaviour
{
    private SpaceShip _spaceShip;
    private TextMeshPro _textMeshPro;

    private void Start()
    {
        _spaceShip = GameObject.FindGameObjectWithTag("SpaceShip").GetComponent<SpaceShip>();
        _textMeshPro = GetComponent<TextMeshPro>();
    }
    
    private void Update()
    {
        if (!_spaceShip) return;
        var label = $"Accélération : {_spaceShip.AccelerationInfo.label}\n";
        label += $"Vitesse : {_spaceShip.SpeedInfo.label}\n";
        label += $"Distance parcourue : {_spaceShip.DistanceInfo.label}\n";
        label += $"Distance restante : {_spaceShip.DestinationInfo.distance.label}\n";
        label += $"Progression en distance : {FrenchUI.Percent(_spaceShip.DestinationInfo.distanceProgression)}\n";
        label += FrenchUI.Format($"Voyage : {FrenchUI.TripPhaseName(_spaceShip.trip.Phase)} ×{_spaceShip.trip.MissionClockRate:F2}") +
                 $"{(_spaceShip.trip.Autopilot ? " (pilote automatique)" : "")}\n";
        label += $"Arrivée dans : {_spaceShip.DestinationInfo.timeRemaining.label}\n";
        label += $"Heure à bord : {_spaceShip.ShipTimeInfo.label}\n";
        label += $"Heure sur Terre : {_spaceShip.EarthTimeInfo.label}";
        _textMeshPro.text = label;
    }
}
