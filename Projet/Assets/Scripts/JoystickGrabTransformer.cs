using Oculus.Interaction;
using UnityEngine;

/// <summary>A mounted joystick with unrestricted Y twist and a bounded tilt cone.</summary>
[DisallowMultipleComponent]
public sealed class JoystickGrabTransformer : MonoBehaviour, ITransformer
{
    [SerializeField] private Transform _pivot;
    [SerializeField, Range(1f, 45f)] private float _maximumTilt = 10f;
    [SerializeField, Min(1f)] private float _returnSpeed = 60f;

    public Transform Pivot => _pivot;
    public Vector2 DeflectionDegrees => _deflection;
    public float MaximumTilt => Mathf.Clamp(_maximumTilt, 1f, 45f);
    public float YawDegrees => _yaw;
    public bool IsGrabbed => _isGrabbed;

    private IGrabbable _grabbable;
    private Vector3 _restPosition;
    private Quaternion _restRotation;
    private Vector3 _grabStart;
    private Quaternion _previousHandRotation;
    private Vector2 _grabStartDeflection;
    private Vector2 _deflection;
    private float _gripRadius;
    private float _yaw;
    private bool _isGrabbed;

    public void Initialize(IGrabbable grabbable)
    {
        _grabbable = grabbable;
        _restPosition = _pivot.InverseTransformPoint(grabbable.Transform.position);
        _restRotation = Quaternion.Inverse(_pivot.rotation) * grabbable.Transform.rotation;
        _deflection = Vector2.zero;
        _yaw = 0f;
    }

    public void BeginTransform()
    {
        Pose point = _grabbable.GrabPoints[0];
        _grabStart = _pivot.InverseTransformPoint(point.position);
        _previousHandRotation = Quaternion.Inverse(_pivot.rotation) * point.rotation;
        _grabStartDeflection = _deflection;
        // Some grab providers report a point close to the joint instead of the
        // grip. Use the stick's approximate grip height to avoid amplifying jitter.
        _gripRadius = Mathf.Max(0.10f, _grabStart.magnitude);
        _isGrabbed = true;
    }

    public void UpdateTransform()
    {
        Pose point = _grabbable.GrabPoints[0];
        Vector3 movement = _pivot.InverseTransformPoint(point.position) - _grabStart;
        var angleChange = new Vector2(Mathf.Atan2(movement.z, _gripRadius),
            -Mathf.Atan2(movement.x, _gripRadius)) * Mathf.Rad2Deg;
        _deflection = Vector2.ClampMagnitude(_grabStartDeflection + angleChange, MaximumTilt);

        Quaternion handRotation = Quaternion.Inverse(_pivot.rotation) * point.rotation;
        Quaternion delta = handRotation * Quaternion.Inverse(_previousHandRotation);
        // Project the quaternion onto local Y, extracting twist without Euler wrap
        // jumps or imposing rotation stops. Pitch/roll gestures remain tilt input.
        if (delta.y * delta.y + delta.w * delta.w > 0.000001f)
        {
            float twist = Mathf.DeltaAngle(0f, 2f * Mathf.Atan2(delta.y, delta.w) * Mathf.Rad2Deg);
            _yaw = Mathf.Repeat(_yaw + twist, 360f);
        }
        _previousHandRotation = handRotation;
        ApplyPose();
    }

    public void EndTransform() => _isGrabbed = false;

    private void LateUpdate() => ReturnToCenter(Time.unscaledDeltaTime);

    private void ReturnToCenter(float deltaTime)
    {
        if (!_isGrabbed && _deflection.sqrMagnitude > 0f)
        {
            _deflection = Vector2.MoveTowards(_deflection, Vector2.zero, _returnSpeed * deltaTime);
            ApplyPose();
        }
    }

    private void ApplyPose()
    {
        if (_grabbable == null || _grabbable.Transform == null || _pivot == null) return;
        float angle = _deflection.magnitude;
        Quaternion tilt = angle > 0.0001f
            ? Quaternion.AngleAxis(angle, new Vector3(_deflection.x, 0f, _deflection.y) / angle)
            : Quaternion.identity;
        Quaternion rotation = tilt * Quaternion.AngleAxis(_yaw, Vector3.up);
        _grabbable.Transform.SetPositionAndRotation(_pivot.TransformPoint(rotation * _restPosition),
            _pivot.rotation * rotation * _restRotation);
    }

    private void OnDisable()
    {
        _isGrabbed = false;
        _deflection = Vector2.zero;
        ApplyPose();
    }
}
