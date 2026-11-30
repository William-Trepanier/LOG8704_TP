using UnityEngine;

/// <summary>Tilts only exterior visuals; the cockpit, tracked cameras and hands stay fixed.</summary>
[DisallowMultipleComponent]
public sealed class JoystickExteriorTilt : MonoBehaviour
{
    [SerializeField] private JoystickGrabTransformer _joystick;
    [SerializeField] private Transform _cockpitFrame;
    [SerializeField] private Transform _exteriorVisuals;
    [SerializeField] private RelativisticSky _sky;
    [SerializeField, Range(0f, 10f)] private float _maximumViewTilt = 10f;
    [SerializeField, Range(0f, 5f)] private float _deadZone = 1f;
    [SerializeField, Min(0.01f)] private float _responseTime = 0.2f;

    public Quaternion ViewRotation => _viewRotation;

    private Quaternion _neutralExteriorRotation;
    private Quaternion _viewRotation = Quaternion.identity;
    private bool _initialized;

    private void Start()
    {
        if (_joystick == null || _cockpitFrame == null || _exteriorVisuals == null || _sky == null)
        {
            Debug.LogError("Joystick exterior tilt needs its joystick, cockpit frame, exterior visuals and sky assigned.", this);
            enabled = false;
            return;
        }
        _neutralExteriorRotation = _exteriorVisuals.rotation;
        _initialized = true;
    }

    private void LateUpdate() => UpdateView(Time.unscaledDeltaTime);

    private void UpdateView(float deltaTime)
    {
        if (!_initialized) return;
        Vector2 deflection = _joystick.DeflectionDegrees;
        float magnitude = deflection.magnitude;
        float maximum = Mathf.Clamp(_maximumViewTilt, 0f, 10f);
        float deadZone = Mathf.Min(_deadZone, _joystick.MaximumTilt - 0.01f);
        float strength = Mathf.Clamp01((magnitude - deadZone) / (_joystick.MaximumTilt - deadZone));
        Quaternion localTilt = magnitude > 0.0001f
            ? Quaternion.AngleAxis(maximum * strength, new Vector3(deflection.x, 0f, deflection.y) / magnitude)
            : Quaternion.identity;
        Quaternion desired = _cockpitFrame.rotation * localTilt * Quaternion.Inverse(_cockpitFrame.rotation);
        float blend = 1f - Mathf.Exp(-deltaTime / Mathf.Max(0.01f, _responseTime));
        _viewRotation = Quaternion.Slerp(_viewRotation, desired, blend);
        // This caps the combined pitch-and-bank angle, including diagonal inputs.
        _viewRotation = Quaternion.RotateTowards(Quaternion.identity, _viewRotation, maximum);
        _exteriorVisuals.rotation = Quaternion.Inverse(_viewRotation) * _neutralExteriorRotation;
        _sky.SetExteriorViewRotation(_viewRotation);
    }

    private void OnDisable()
    {
        if (!_initialized) return;
        if (_exteriorVisuals != null) _exteriorVisuals.rotation = _neutralExteriorRotation;
        if (_sky != null) _sky.SetExteriorViewRotation(Quaternion.identity);
        _viewRotation = Quaternion.identity;
    }
}
