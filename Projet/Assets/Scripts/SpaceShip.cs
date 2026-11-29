using System;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Controller de la navette spatiale
/// </summary>
public class SpaceShip : MonoBehaviour
{
    [Header("Thrust")] 
    [Range(-1f, 1f)] public float throttle;
    public float growthFactor = 0.5f;
    public float minStep = 1e-6f;
    public float maxStep = 0.1f;

    [Header("Trip")]
    public TripDirector trip = new();

    [Header("Destination")]  
    [Tooltip("Distance in light seconds")] public float destinationDistance = 134009348.4f;

    [Tooltip("Distance in light seconds")] public float distanceFromSun = 5.9f;

    [Header("Events")] 
    public UnityEvent<DistanceInfo> updateDistanceFromSun;
    public UnityEvent<DistanceInfo> updateDistanceFromDestination;

    public float Throttle
    {
        get => throttle;
        set
        {
            // Une fois arrivé, la manette reste à 0 peu importe ce que fait le joueur
            if (IsArrived)
            {
                throttle = 0;
                return;
            }
            
            throttle = value switch
            {
                < -1 => -1,
                > 1 => 1,
                _ => value
            };
        }
    }
    
    private double Rapidity
    {
        get => _relativisticSky.rapidity;

        set
        {
            _relativisticSky.rapidity = value switch
            {
                < 0 => 0,
                _ => (float)value
            };
        }
    }
    
    public float EngineThrottle => trip.Autopilot ? trip.ExpectedThrottle : throttle;

    private double DestinationDistanceMeters =>
        DistanceInfo.Convert(destinationDistance, DistanceScale.LightSeconds, DistanceScale.Meters);

    private double _startDistance;
    private double _tripStartEarthTime;

    private double _acceleration;
    public AccelerationInfo AccelerationInfo => new(_acceleration);
    
    public SpeedInfo SpeedInfo => new(Rapidity);

    private double _distance;
    public DistanceInfo DistanceInfo => new(_distance);

    private double _shipTime;
    public TimeInfo ShipTimeInfo => new(_shipTime);

    private double _earthTime;
    public TimeInfo EarthTimeInfo => new(_earthTime);
    
    public DestinationInfo DestinationInfo {
        get
        {
            var destinationDistanceM = DestinationDistanceMeters;

            var deltaX = destinationDistanceM - _distance;
            var remainingDistance = new DistanceInfo(deltaX);
            var progression = _distance / destinationDistanceM;

            var remainingShipTime = new TimeInfo(_shipTime, trip.RemainingTime);
            return new DestinationInfo(remainingDistance, remainingShipTime, (float)progression, trip.Progress);
        }
    }
    
    private RelativisticSky _relativisticSky;
    private RotationEffector _throttleLever;

    private bool IsArrived => trip.Phase == TripPhase.Arrived;

    private void Awake()
    {
        _relativisticSky = GetComponent<RelativisticSky>();
        _shipTime = _earthTime = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        _distance = _startDistance =
            DistanceInfo.Convert(distanceFromSun, DistanceScale.LightSeconds, DistanceScale.Meters);
        trip.Init();
    }

    private void Start()
    {
        var lever = GameObject.FindGameObjectWithTag("Throttle");
        if (lever) _throttleLever = lever.GetComponent<RotationEffector>();
        trip.onArrived.AddListener(OnArrived);
        
        updateDistanceFromSun.Invoke(DistanceInfo);
        updateDistanceFromDestination.Invoke(DestinationInfo.distance);
    }

    private void Update()
    {
        UpdateTrip();
        updateDistanceFromSun.Invoke(DistanceInfo);
        updateDistanceFromDestination.Invoke(DestinationInfo.distance);
    }

    /// <summary>
    /// Le voyage jusqu'à proxima est planifié d'avance. La manette contrôle seulement le rythme et l'autopilot prend le
    /// dessus si on est en retard.
    /// </summary>
    private void UpdateTrip()
    {
        trip.Tick(Time.deltaTime, throttle);
        Rapidity = trip.GetPlayerRapidity(throttle);
        _acceleration = trip.GetAcceleration();
        _shipTime += Time.deltaTime;

        if (trip.Phase == TripPhase.Idle)
        {
            _earthTime += Time.deltaTime;
            _tripStartEarthTime = _earthTime;
            return;
        }

        var distanceToCover = DestinationDistanceMeters - _startDistance;
        _distance = _startDistance + distanceToCover * trip.DistanceFraction();

        // Le temps terrestre ne doit jamais avancer moins vite que le temps de la navette
        var plannedEarthTime = _tripStartEarthTime + trip.EarthTimeElapsed(distanceToCover);
        _earthTime = Math.Max(_earthTime + Time.deltaTime, plannedEarthTime);
    }
    
    /// <summary>
    /// À l'arrivée, la manette est forcée à 0 et le levier retourne au neutre
    /// </summary>
    private void OnArrived()
    {
        throttle = 0;
        if (_throttleLever) _throttleLever.ForceValue(0);
    }
    
    private double GetRapidityStep(double rapidity) => Math.Clamp(growthFactor * rapidity, minStep, maxStep);
    
    /// <summary>
    /// Augmente la rapidité de la navette spatiale
    /// </summary>
    /// <param name="inUpdate">Vraie si la fonction est appelé à l'intérieur de Update()</param>
    public void IncrementRapidity(bool inUpdate)
    {
        Rapidity += GetRapidityStep(Rapidity) * (inUpdate ? Time.deltaTime : 1);
    }
    
    /// <summary>
    /// Diminue la rapidité de la navette spatiale
    /// </summary>
    /// <param name="inUpdate">Vraie si la fonction est appelé à l'intérieur de Update()</param>
    public void DecrementRapidity(bool inUpdate)
    {
        Rapidity = Math.Max(0f, Rapidity - GetRapidityStep(Rapidity) * (inUpdate ? Time.deltaTime : 1));
    }
}
