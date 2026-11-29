using System;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Étape visuelle du voyage. En accélérant et en déccélérant
/// </summary>
[Serializable]
public class SpeedMilestone
{
    public string name;
    [Range(0f, 100f)] public float betaPercent;
    
    public UnityEvent onReachedAccelerating = new();
    public UnityEvent onReachedDecelerating = new();

    public SpeedMilestone(string name, float betaPercent)
    {
        this.name = name;
        this.betaPercent = betaPercent;
    }
}
