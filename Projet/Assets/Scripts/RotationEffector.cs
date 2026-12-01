using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Lance des évènements lorsqu'un objet est tournée selon un axe spécifique entre deux axes spécifique.
/// La valeur lancé par l'évèenement est entre minValue et maxValue qui représente le mouvement entre minAngle et maxAngle
/// </summary>
public class RotationEffector : MonoBehaviour
{
    [Range(0, 360)] public float minAngle = 275f;
    [Range(0, 360)] public float maxAngle = 25f;
    public float minValue = -1f;
    public float maxValue = 1f;
    public UnityEvent<float> onRotationChanged = new();
    [SerializeField] private int observedAngle;

    [Header("Forced value")]
    [Tooltip("Durée (s) du retour automatique du levier")]
    public float forcedMoveDuration = 1f;
    [Tooltip("Composants désactivés quand la valeur est forcée, pour que le joueur ne puisse plus saisir le levier. " +
             "Si vide, les composants Oculus.Interaction de cet objet sont utilisés.")]
    public List<Behaviour> grabComponents = new();

    private float _lastAngle;
    private float _effectiveMaxAngle;

    private void Start()
    {
        _lastAngle = GetAngle();
        _effectiveMaxAngle = GetAngleOffset(maxAngle);
    }

    private void Update()
    {
        if (Mathf.Approximately(_lastAngle, GetAngle()))
            return;

        _lastAngle = GetAngle();
        onRotationChanged.Invoke(GetValueFromAngle(_lastAngle));
    }

    /// <summary>
    /// Déplace le levier jusqu'à la position correspondant à la valeur et empêche le joueur de le saisir
    /// </summary>
    public void ForceValue(float value)
    {
        LockGrab();
        StopAllCoroutines();
        StartCoroutine(MoveTo(GetAngleFromValue(value)));
    }

    private void LockGrab()
    {
        if (grabComponents.Count == 0)
        {
            foreach (var component in GetComponents<Behaviour>())
            {
                var ns = component.GetType().Namespace;
                if (ns != null && ns.StartsWith("Oculus.Interaction")) grabComponents.Add(component);
            }
        }

        foreach (var component in grabComponents)
            if (component) component.enabled = false;
    }

    private IEnumerator MoveTo(float targetAngle)
    {
        var start = transform.rotation;
        var euler = transform.eulerAngles;
        euler[observedAngle] = targetAngle;
        var target = Quaternion.Euler(euler);

        for (var t = 0f; t < forcedMoveDuration; t += Time.deltaTime)
        {
            transform.rotation = Quaternion.Slerp(start, target, Mathf.SmoothStep(0f, 1f, t / forcedMoveDuration));
            yield return null;
        }
        transform.rotation = target;
    }

    private float GetAngleFromValue(float value)
    {
        var offset = (value - minValue) / (maxValue - minValue) * _effectiveMaxAngle;
        return (offset + minAngle) % 360;
    }

    private float GetAngle()
    {
        var angle = observedAngle switch
        {
            0 => transform.eulerAngles.x,
            1 => transform.eulerAngles.y,
            2 => transform.eulerAngles.z,
            _ => throw new ArgumentOutOfRangeException()
        };

        return GetAngleOffset(angle);
    }
    
    private float GetValueFromAngle(float angle)
    {
        return angle / _effectiveMaxAngle * (maxValue - minValue) + minValue;
    }

    private float GetAngleOffset(float angle)
    {
        return (angle - minAngle + 360) % 360;
    }
}
