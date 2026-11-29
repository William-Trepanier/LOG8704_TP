using System;
using System.Collections.Generic;
using AI;
using UnityEngine;
using UnityEngine.Events;

public enum TripPhase
{
    Idle,
    Accelerating,
    Flip,
    Decelerating,
    Arrived
}

/// <summary>
/// Contrôle le voyage du début à la fin pour donner une expérience de 5 minutes peu importe les actions
/// du joueur. Le joueur a quand même le contrôle sur la vitesse, mais le directeur adapte la vitesse réelle selon
/// la situation. Ça donne l'illusion au joueur qu'il contrôle l'expérience. Ça permet aussi de passer un temps
/// plus significatif sur différentes étapes de la mission
/// </summary>
[Serializable]
public class TripDirector
{
    private const int SampleCount = 4096;

    [Header("Mission")]
    [Tooltip("Durée de la mission en secondes")]
    public float duration = 300f;
    public float maxRapidity = 18f;

    [Header("Throttle")]
    public AnimationCurve accelerationCurve = DefaultCurve();
    [Range(0f, 1f)] public float minRate = 0.3f;
    public float maxRate = 1.5f;
    public float catchUpWindow = 60f;
    [Range(0f, 1f)] public float throttleThreshold = 0.15f;
    public float nudgeStrength = 0.15f;
    public float nudgeFadeTime = 1.5f;

    [Header("Autopilot")]
    public float driftWarningDelay = 10f;
    public float flipAutopilotTimeout = 20f;
    public float deadline = 330f;
    [Tooltip("Pendant qu'une de ces voix joue, les minuteries de la manoeuvre et de la dérive sont en pause, " +
             "pour laisser au joueur le temps d'écouter la consigne")]
    public List<AISoundChain> voices = new();

    [Header("Events")]
    public UnityEvent onTripStarted = new();
    public UnityEvent onDrifting = new();
    public UnityEvent onFlipReached = new();
    public UnityEvent onFlipNeutral = new();
    public UnityEvent onDecelerationStarted = new();
    public UnityEvent onAutopilotEngaged = new();
    public UnityEvent onArrived = new();

    [Header("Visual steps")]
    public List<SpeedMilestone> speedMilestones = DefaultMilestones();

    public TripPhase Phase { get; private set; } = TripPhase.Idle;
    
    public bool Autopilot { get; private set; }
    
    public float MissionTime { get; private set; }
    
    public float TimeElapsed { get; private set; }

    public float MissionClockRate { get; private set; }

    public float Progress => duration > 0 ? MissionTime / duration : 0;

    public float RemainingTime => duration - MissionTime;

    public float ExpectedThrottle => Phase switch
    {
        TripPhase.Accelerating => 1f,
        TripPhase.Decelerating => -1f,
        _ => 0f
    };
    
    private double[] _sinhIntegral;
    private double[] _coshIntegral;
    private float _smoothedThrottle;
    private float _driftTimer;
    private bool _driftWarned;
    private float _flipTimer;
    private bool _flipNeutral;
    
    /// <summary>
    /// Précalcul pour les intégrales des courbes de la distance parcourue et du temps écoulé
    /// </summary>
    public void Init()
    {
        _sinhIntegral = new double[SampleCount + 1];
        _coshIntegral = new double[SampleCount + 1];
        var step = duration / SampleCount;
        var previous = PlannedRapidity(0);
        for (var i = 1; i <= SampleCount; i++)
        {
            var current = PlannedRapidity(i * step);
            _sinhIntegral[i] = _sinhIntegral[i - 1] + 0.5 * (Math.Sinh(previous) + Math.Sinh(current)) * step;
            _coshIntegral[i] = _coshIntegral[i - 1] + 0.5 * (Math.Cosh(previous) + Math.Cosh(current)) * step;
            previous = current;
        }
    }
    
    public void Tick(float deltaTime, float throttle)
    {
        _smoothedThrottle += (throttle - _smoothedThrottle) * (1f - Mathf.Exp(-deltaTime / nudgeFadeTime));

        switch (Phase)
        {
            case TripPhase.Idle:
                if (throttle > throttleThreshold) StartTrip();
                return;
            case TripPhase.Arrived:
                return;
        }

        TimeElapsed += deltaTime;
        
        // Le pilote automatique force la vitesse maximale si nécessaire pour atteindre la deadline
        if (!Autopilot && TimeElapsed + RemainingTime / maxRate >= deadline) EngageAutopilot();

        if (Phase == TripPhase.Flip)
        {
            TickFlip(deltaTime, throttle);
            return;
        }

        var engagement = Autopilot ? 1f : Mathf.Clamp01(throttle * ExpectedThrottle);
        TrackDrift(deltaTime, engagement);

        // Plus le joueur est en retard dans ses actions, plus l'horloge de mission accélère
        var behind = Mathf.Max(0f, TimeElapsed - MissionTime);
        var boost = Autopilot ? 1f : Mathf.Clamp01(behind / catchUpWindow);
        MissionClockRate = Mathf.Lerp(minRate, 1f, engagement) * Mathf.Lerp(1f, maxRate, boost);

        var phaseBefore = Phase;
        var betaBefore = PlannedBetaPercent(MissionTime);

        MissionTime += MissionClockRate * deltaTime;

        var half = duration / 2f;
        if (Phase == TripPhase.Accelerating && MissionTime >= half)
        {
            MissionTime = half;
            MissionClockRate = 0;
            Phase = TripPhase.Flip;
            _flipTimer = 0;
            _flipNeutral = false;
            onFlipReached.Invoke();
            if (Autopilot) BeginDeceleration();
        }
        else if (Phase == TripPhase.Decelerating && MissionTime >= duration)
        {
            MissionTime = duration;
            MissionClockRate = 0;
            Phase = TripPhase.Arrived;
        }

        CheckMilestones(phaseBefore, betaBefore, PlannedBetaPercent(MissionTime));
        if (Phase == TripPhase.Arrived) onArrived.Invoke();
    }

    /// <summary>
    /// Déclenche les événements des étapes visuelles
    /// </summary>
    private void CheckMilestones(TripPhase phase, double betaBefore, double betaAfter)
    {
        foreach (var milestone in speedMilestones)
        {
            var threshold = milestone.betaPercent;
            if (phase == TripPhase.Accelerating && betaBefore < threshold && threshold <= betaAfter)
                milestone.onReachedAccelerating.Invoke();
            else if (phase == TripPhase.Decelerating && betaAfter < threshold && threshold <= betaBefore)
                milestone.onReachedDecelerating.Invoke();
        }
    }

    /// <summary>
    /// Vitesse planifiée en % de la vitesse de la lumière
    /// </summary>
    private double PlannedBetaPercent(float missionTime) => Math.Tanh(PlannedRapidity(missionTime)) * 100;

    /// <summary>
    /// Milestones des différentes étapes
    /// </summary>
    private static List<SpeedMilestone> DefaultMilestones() => new()
    {
        new SpeedMilestone("Sun drifts away", 1f),
        new SpeedMilestone("Aberration pushes the stars forward", 10f),
        new SpeedMilestone("Aberration grows, colors shift to blue", 30f),
        new SpeedMilestone("Stars condense into a disc", 85f),
        new SpeedMilestone("Stars leave the visible spectrum", 99f)
    };

    /// <summary>
    /// Rapidité affichée au joueur
    /// </summary>
    public float GetPlayerRapidity(float throttle)
    {
        var planned = PlannedRapidity(MissionTime);
        var nudge = (throttle - _smoothedThrottle) * nudgeStrength;
        return Mathf.Clamp(planned * (1f + nudge), 0f, maxRapidity);
    }

    /// <summary>
    /// Accélération calculé par le directeur
    /// </summary>
    public double GetAcceleration()
    {
        const float h = 0.01f;
        var slope = (PlannedRapidity(MissionTime + h) - PlannedRapidity(MissionTime - h)) / (2 * h);
        return Constants.LightSpeed * slope * MissionClockRate;
    }

    /// <summary>
    /// Fraction de la distance totale parcourue
    /// </summary>
    public double DistanceFraction()
    {
        var total = _sinhIntegral[SampleCount];
        return total > 0 ? Sample(_sinhIntegral, MissionTime) / total : Progress;
    }

    /// <summary>
    /// Temps écoulé sur Terre mis à l'échelle pour que la distance couverte corresponde à distanceToCover
    /// </summary>
    public double EarthTimeElapsed(double distanceToCover)
    {
        var total = _sinhIntegral[SampleCount];
        if (total <= 0) return MissionTime;
        var scale = distanceToCover / (Constants.LightSpeed * total);
        return scale * Sample(_coshIntegral, MissionTime);
    }

    /// <summary>
    /// Rapidité planifiée à un instant de l'horloge de mission
    /// </summary>
    public float PlannedRapidity(float tau)
    {
        var half = duration / 2f;
        if (half <= 0) return 0;
        tau = Mathf.Clamp(tau, 0, duration);
        var phaseProgress = tau < half ? tau / half : (duration - tau) / half;
        return Mathf.Clamp(accelerationCurve.Evaluate(phaseProgress), 0f, maxRapidity);
    }

    /// <summary>
    /// Vrai si une des voix de l'IA est en train de parler
    /// </summary>
    private bool IsVoicePlaying => voices.Exists(voice => voice && voice.IsPlaying);

    private void StartTrip()
    {
        Phase = TripPhase.Accelerating;
        TimeElapsed = 0;
        MissionTime = 0;
        onTripStarted.Invoke();
    }

    private void EngageAutopilot()
    {
        Autopilot = true;
        onAutopilotEngaged.Invoke();
        if (Phase == TripPhase.Flip) BeginDeceleration();
    }

    private void BeginDeceleration()
    {
        Phase = TripPhase.Decelerating;
        _driftTimer = 0;
        _driftWarned = false;
        onDecelerationStarted.Invoke();
    }

    /// <summary>
    /// Manoeuvre de mi-parcours : manette au neutre, puis tirée vers l'arrière pour freiner
    /// </summary>
    private void TickFlip(float deltaTime, float throttle)
    {
        // Le délai ne commence qu'une fois la consigne vocale terminée
        if (!IsVoicePlaying) _flipTimer += deltaTime;
        if (_flipTimer > flipAutopilotTimeout)
        {
            EngageAutopilot();
            return;
        }

        if (!_flipNeutral)
        {
            if (Mathf.Abs(throttle) >= throttleThreshold) return;
            _flipNeutral = true;
            onFlipNeutral.Invoke();
            return;
        }

        if (throttle < -throttleThreshold) BeginDeceleration();
    }

    private void TrackDrift(float deltaTime, float engagement)
    {
        if (engagement >= throttleThreshold)
        {
            _driftTimer = 0;
            _driftWarned = false;
            return;
        }

        // Ne pas avertir le joueur pendant qu'il écoute une autre consigne
        if (!IsVoicePlaying) _driftTimer += deltaTime;
        if (_driftWarned || _driftTimer < driftWarningDelay) return;
        _driftWarned = true;
        onDrifting.Invoke();
    }

    private double Sample(double[] table, float tau)
    {
        var position = Mathf.Clamp01(tau / duration) * SampleCount;
        var index = Mathf.Min((int)position, SampleCount - 1);
        var fraction = position - index;
        return table[index] + (table[index + 1] - table[index]) * fraction;
    }

    /// <summary>
    /// Courbe par défaut : Environ 25 s par étape visuelle (10 %, 30 %, 85 %, 99 % de c, flash),
    /// </summary>
    private static AnimationCurve DefaultCurve()
    {
        (float time, float value)[] points =
        {
            (0f, 0f), (0.15f, 0.1f), (0.32f, 0.31f), (0.5f, 1.26f), (0.67f, 2.65f), (0.83f, 5.5f), (1f, 18f)
        };

        var keys = new Keyframe[points.Length];
        for (var i = 0; i < points.Length; i++)
        {
            float tangent;
            if (i == 0) tangent = 0;
            else if (i == points.Length - 1)
                tangent = (points[i].value - points[i - 1].value) / (points[i].time - points[i - 1].time);
            else
            {
                var before = (points[i].value - points[i - 1].value) / (points[i].time - points[i - 1].time);
                var after = (points[i + 1].value - points[i].value) / (points[i + 1].time - points[i].time);
                tangent = (before + after) / 2;
            }
            keys[i] = new Keyframe(points[i].time, points[i].value, tangent, tangent);
        }
        return new AnimationCurve(keys);
    }
}
