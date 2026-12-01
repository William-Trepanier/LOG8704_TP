using System;
using UnityEngine;

/// <summary>
/// Source qui contrôle la taille apparente
/// </summary>
public enum ScaleSource
{
    Distance,
    TripProgress
}

/// <summary>
/// Change la taille apparentre d'un objet pour donner l'illusion de rapprochement ou d'éloignement
/// </summary>
public class FakeDistanceScale : MonoBehaviour
{
    public ScaleSource source = ScaleSource.Distance;

    [Header("Distance")]
    [Tooltip("In light speed")] public double actualRadius = 1;
    public DistanceInfo SpaceShipDistance { get; set; }

    [Header("Trip progress")]
    public float arrivalScaleMultiplier = 100f;
    
    public AnimationCurve visualDistance = new(
        new Keyframe(0f, 1f, 0f, 0f),
        new Keyframe(0.5f, 1f, 0f, -2f),
        new Keyframe(1f, 0f, -2f, 0f));

    private double _initialScale;
    private double _scaleFactor;
    private SpaceShip _spaceShip;

    private void Awake()
    {
        _initialScale = transform.localScale.x;
    }

    private void Start()
    {
        if (source == ScaleSource.TripProgress)
        {
            var ship = GameObject.FindGameObjectWithTag("SpaceShip");
            if (ship) _spaceShip = ship.GetComponent<SpaceShip>();
            return;
        }

        var distanceLs = SpaceShipDistance.Get(DistanceScale.LightSeconds);
        _scaleFactor = _initialScale * Math.Sqrt(distanceLs * distanceLs - actualRadius);
    }

    private void Update()
    {
        var newScale = source == ScaleSource.TripProgress ? GetTripScale() : GetDistanceScale();
        transform.localScale = Vector3.one * (float)newScale;
    }

    /// <summary>
    /// Retourne la taille selon la distance du vaisseau
    /// </summary>
    /// <returns></returns>
    private double GetDistanceScale()
    {
        var distanceLs = SpaceShipDistance.Get(DistanceScale.LightSeconds);
        return _scaleFactor / Math.Sqrt(distanceLs * distanceLs - actualRadius);
    }
    
    /// <summary>
    /// Retourne la taille contrôlé par le directeur
    /// </summary>
    /// <returns></returns>
    private double GetTripScale()
    {
        if (!_spaceShip || _initialScale <= 0) return _initialScale;
        var remaining = Mathf.Clamp01(visualDistance.Evaluate(_spaceShip.trip.Progress));
        var arrivalScale = _initialScale * arrivalScaleMultiplier;
        return 1.0 / (remaining / _initialScale + (1 - remaining) / arrivalScale);
    }
}
