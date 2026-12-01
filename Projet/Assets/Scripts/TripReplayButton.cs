using System.Collections;
using System.Collections.Generic;
using Oculus.Interaction;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Offers a hand-press replay button only after reaching Proxima.</summary>
[DisallowMultipleComponent]
public sealed class TripReplayButton : MonoBehaviour
{
    [Header("Trip and interaction")]
    [SerializeField] private SpaceShip _ship;
    [SerializeField] private PokeInteractable _button;
    [SerializeField] private GameObject _interactionRoot;
    [SerializeField] private MeshRenderer _buttonMesh;
    [SerializeField] private Transform _pressSurface;
    [SerializeField] private Transform _viewer;

    [Header("Arrival onboarding")]
    [SerializeField] private GameObject _guidance;
    [SerializeField] private MeshRenderer _outline;
    [SerializeField] private RectTransform _prompt;
    [SerializeField] private CanvasGroup _promptOpacity;
    [SerializeField] private LineRenderer _leader;
    [SerializeField] private LineRenderer _pressArrow;
    [SerializeField] private Color _accent = new Color(0.12f, 0.85f, 1f);
    [SerializeField] private Vector3 _labelOffset = new Vector3(0f, 0.14f, 0f);
    [SerializeField, Min(0.1f)] private float _pulsePeriod = 1.8f;
    [SerializeField, Min(0.05f)] private float _fadeDuration = 0.2f;

    public bool IsAvailable => _available;
    public bool IsReloading => _reloading;

    private readonly HashSet<int> _pressedPointers = new HashSet<int>();
    private MaterialPropertyBlock _properties;
    private bool _subscribed;
    private bool _available;
    private bool _reloading;
    private float _elapsed;
    private static readonly int ColorId = Shader.PropertyToID("_Color");

    private void OnEnable()
    {
        if (_ship != null && _button != null && !_subscribed)
        {
            _ship.trip.onArrived.AddListener(HandleArrival);
            _button.WhenPointerEventRaised += HandlePointerEvent;
            _subscribed = true;
        }
        SetAvailable(_ship != null && _ship.trip.Phase == TripPhase.Arrived);
    }

    private void Start()
    {
        if (_ship == null || _button == null || _interactionRoot == null || _buttonMesh == null ||
            _pressSurface == null || _viewer == null || _guidance == null || _outline == null ||
            _prompt == null || _promptOpacity == null || _leader == null || _pressArrow == null)
        {
            Debug.LogError("Trip replay needs its ship, hand-press surface, viewer and onboarding references assigned.", this);
            enabled = false;
            return;
        }
        SetAvailable(_ship.trip.Phase == TripPhase.Arrived);
    }

    private void HandleArrival() => SetAvailable(_ship.trip.Phase == TripPhase.Arrived);

    private void SetAvailable(bool available)
    {
        available &= !_reloading;
        if (available && !_available) _elapsed = 0f;
        _available = available;
        if (_interactionRoot != null) _interactionRoot.SetActive(available);
        if (_guidance != null) _guidance.SetActive(available);
        if (available) UpdateGuidance(0f);
    }

    private void HandlePointerEvent(PointerEvent pointerEvent)
    {
        if (pointerEvent.Type == PointerEventType.Select)
        {
            bool wasReleased = _pressedPointers.Count == 0;
            if (!_pressedPointers.Add(pointerEvent.Identifier) || !wasReleased || !_available ||
                _reloading || _ship.trip.Phase != TripPhase.Arrived) return;
            string scenePath = gameObject.scene.path;
            if (!Application.CanStreamedLevelBeLoaded(scenePath))
            {
                Debug.LogError("Add the Ship scene to the build scene list to enable replay.", this);
                return;
            }
            // Latch before loading so held presses and overlapping fingers cannot restart twice.
            _reloading = true;
            _available = false;
            _guidance.SetActive(false);
            StartCoroutine(ReloadTrip(scenePath));
        }
        else if (pointerEvent.Type == PointerEventType.Unselect || pointerEvent.Type == PointerEventType.Cancel)
        {
            _pressedPointers.Remove(pointerEvent.Identifier);
        }
    }

    private IEnumerator ReloadTrip(string scenePath)
    {
        // Finish dispatching the current SDK event before disabling its interactable.
        yield return null;
        _interactionRoot.SetActive(false);
        yield return SceneManager.LoadSceneAsync(scenePath, LoadSceneMode.Single);
    }

    private void LateUpdate()
    {
        if (_available) UpdateGuidance(Time.unscaledDeltaTime);
    }

    private void UpdateGuidance(float deltaTime)
    {
        _elapsed += deltaTime;
        float fade = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(_elapsed / _fadeDuration));
        float pulse = 0.5f + 0.5f * Mathf.Sin(_elapsed * Mathf.PI * 2f / _pulsePeriod);
        _properties ??= new MaterialPropertyBlock();
        _properties.SetColor(ColorId, new Color(_accent.r * 1.65f, _accent.g * 1.65f,
            _accent.b * 1.65f, fade * Mathf.Lerp(0.5f, 0.95f, pulse)));
        _outline.SetPropertyBlock(_properties);
        _promptOpacity.alpha = fade;

        Vector3 center = _buttonMesh.bounds.center;
        Vector3 up = _ship.transform.up;
        Vector3 toViewer = (_viewer.position - center).normalized;
        Vector3 viewRight = Vector3.Cross(toViewer, up).normalized;
        _prompt.position = center + _ship.transform.TransformDirection(_labelOffset) +
            viewRight * 0.05f + toViewer * 0.10f;
        Vector3 scale = _prompt.parent.lossyScale;
        _prompt.localScale = new Vector3(0.00065f / scale.x, 0.00065f / scale.y, 0.00065f / scale.z);
        _prompt.rotation = Quaternion.LookRotation(_prompt.position - _viewer.position, up);
        Vector3 bottom = _prompt.TransformPoint(new Vector3(0f, -73f, 0f));
        Vector3 tip = _pressSurface.position + _buttonMesh.transform.up * 0.004f;
        _leader.SetPosition(0, bottom);
        _leader.SetPosition(1, Vector3.Lerp(bottom, tip, 0.7f));
        _leader.SetPosition(2, tip);
        Vector3 normal = _buttonMesh.transform.up;
        Vector3 right = _buttonMesh.transform.right;
        tip += normal * (0.003f + pulse * 0.003f);
        _pressArrow.SetPosition(0, tip + normal * 0.013f - right * 0.007f);
        _pressArrow.SetPosition(1, tip);
        _pressArrow.SetPosition(2, tip + normal * 0.013f + right * 0.007f);
        _properties.SetColor(ColorId, new Color(_accent.r * 1.1f, _accent.g * 1.1f, _accent.b * 1.1f, fade * 0.7f));
        _leader.SetPropertyBlock(_properties);
        _pressArrow.SetPropertyBlock(_properties);
    }

    private void OnDisable()
    {
        if (_subscribed)
        {
            if (_ship != null) _ship.trip.onArrived.RemoveListener(HandleArrival);
            if (_button != null) _button.WhenPointerEventRaised -= HandlePointerEvent;
            _subscribed = false;
        }
        _pressedPointers.Clear();
        _available = false;
        if (_interactionRoot != null) _interactionRoot.SetActive(false);
        if (_guidance != null) _guidance.SetActive(false);
    }
}
