using UnityEngine;

/// <summary>Anchors the live flight information above the cockpit HUD projector.</summary>
[DisallowMultipleComponent]
public sealed class HolographicFlightInfo : MonoBehaviour
{
    [Header("Cockpit references")]
    [SerializeField] private MeshRenderer _mount;
    [SerializeField] private Transform _viewer;
    [SerializeField] private RectTransform _panel;
    [SerializeField] private CanvasGroup _opacity;
    [SerializeField] private RectTransform _scanline;
    [SerializeField] private LineRenderer _leftProjection;
    [SerializeField] private LineRenderer _rightProjection;
    [SerializeField] private LineRenderer _projectorRing;

    [Header("Projection")]
    [SerializeField, Min(0f)] private float _heightAboveMount = 0.32f;
    [SerializeField, Min(0f)] private float _towardViewer = 0.17f;
    [SerializeField, Min(0.1f)] private float _fadeInDuration = 0.65f;
    [SerializeField, Min(1f)] private float _scanPeriod = 5f;

    private readonly Vector3[] _corners = new Vector3[4];
    private MaterialPropertyBlock _projectionProperties;
    private float _elapsed;
    private static readonly int ColorId = Shader.PropertyToID("_Color");

    private void OnEnable()
    {
        _elapsed = 0f;
        if (_opacity != null) _opacity.alpha = 0f;
    }

    private void Start()
    {
        if (_mount == null || _viewer == null || _panel == null || _opacity == null ||
            _scanline == null || _leftProjection == null || _rightProjection == null || _projectorRing == null)
        {
            Debug.LogError("The flight hologram needs its HUD mount, viewer, panel and projection visuals assigned.", this);
            enabled = false;
            return;
        }
        UpdateVisuals(0f);
    }

    private void LateUpdate() => UpdateVisuals(Time.unscaledDeltaTime);

    private void UpdateVisuals(float deltaTime)
    {
        _elapsed += deltaTime;
        Bounds bounds = _mount.bounds;
        Vector3 origin = new Vector3(bounds.center.x, bounds.max.y + 0.002f, bounds.center.z);
        Vector3 up = _mount.transform.root.up;
        Vector3 toViewer = (_viewer.position - origin).normalized;
        _panel.position = origin + up * _heightAboveMount + toViewer * _towardViewer;
        Vector3 forward = _panel.position - _viewer.position;
        if (forward.sqrMagnitude > 0.0001f)
            _panel.rotation = Quaternion.LookRotation(forward, up);

        float fade = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(_elapsed / _fadeInDuration));
        // Keep text steady and readable; only a very slight shimmer suggests projection.
        float shimmer = 0.97f + 0.03f * Mathf.Sin(_elapsed * 2f);
        _opacity.alpha = fade * shimmer;
        float travel = Mathf.Repeat(_elapsed / _scanPeriod, 1f);
        float scanExtent = Mathf.Max(0f, _panel.rect.height * 0.5f - 14f);
        _scanline.anchoredPosition = new Vector2(0f, Mathf.Lerp(scanExtent, -scanExtent, travel));

        _panel.GetWorldCorners(_corners);
        _leftProjection.SetPosition(0, origin - _mount.transform.right * 0.022f);
        _leftProjection.SetPosition(1, _corners[0]);
        _rightProjection.SetPosition(0, origin + _mount.transform.right * 0.022f);
        _rightProjection.SetPosition(1, _corners[3]);
        for (int i = 0; i < _projectorRing.positionCount; i++)
        {
            float angle = i * Mathf.PI * 2f / _projectorRing.positionCount;
            _projectorRing.SetPosition(i, origin + _mount.transform.right * (Mathf.Cos(angle) * 0.028f) +
                _mount.transform.forward * (Mathf.Sin(angle) * 0.028f));
        }
        _projectionProperties ??= new MaterialPropertyBlock();
        _projectionProperties.SetColor(ColorId, new Color(0.12f, 1.1f, 1.4f, fade * 0.2f * shimmer));
        _leftProjection.SetPropertyBlock(_projectionProperties);
        _rightProjection.SetPropertyBlock(_projectionProperties);
        _projectorRing.SetPropertyBlock(_projectionProperties);
    }

    private void OnDisable()
    {
        if (_opacity != null) _opacity.alpha = 0f;
        _projectionProperties ??= new MaterialPropertyBlock();
        _projectionProperties.SetColor(ColorId, Color.clear);
        if (_leftProjection != null) _leftProjection.SetPropertyBlock(_projectionProperties);
        if (_rightProjection != null) _rightProjection.SetPropertyBlock(_projectionProperties);
        if (_projectorRing != null) _projectorRing.SetPropertyBlock(_projectionProperties);
    }
}
