using System.Collections.Generic;
using Oculus.Interaction;
using UnityEngine;

/// <summary>A finger press on the HUD sphere toggles its hologram once per press.</summary>
[DisallowMultipleComponent]
public sealed class HudHologramButton : MonoBehaviour
{
    [Header("Interaction")]
    [SerializeField] private PokeInteractable _button;
    [SerializeField] private GameObject _hologram;

    [Header("First-press guidance")]
    [SerializeField] private MeshRenderer _highlight;
    [SerializeField] private RectTransform _hint;
    [SerializeField] private LineRenderer _hintArrow;
    [SerializeField] private Transform _pressSurface;
    [SerializeField] private Transform _viewer;
    [SerializeField, Min(0.2f)] private float _pulsePeriod = 1.8f;

    public bool HasPressedOnce => _hasPressed;
    public bool IsHologramVisible => _hologram != null && _hologram.activeSelf;

    private readonly HashSet<int> _pressedPointers = new HashSet<int>();
    private MaterialPropertyBlock _highlightProperties;
    private bool _subscribed;
    private bool _hasPressed;
    private float _elapsed;
    private static readonly int ColorId = Shader.PropertyToID("_Color");

    private void OnEnable()
    {
        if (_button != null && !_subscribed)
        {
            _button.WhenPointerEventRaised += HandlePointerEvent;
            _subscribed = true;
        }
        SetGuidanceVisible(!_hasPressed);
    }

    private void Start()
    {
        if (_button == null || _hologram == null || _highlight == null || _hint == null ||
            _hintArrow == null || _pressSurface == null || _viewer == null)
        {
            Debug.LogError("The HUD sphere button needs its poke interaction, hologram and guidance references assigned.", this);
            enabled = false;
        }
    }

    private void HandlePointerEvent(PointerEvent pointerEvent)
    {
        if (pointerEvent.Type == PointerEventType.Select)
        {
            bool wasReleased = _pressedPointers.Count == 0;
            if (!_pressedPointers.Add(pointerEvent.Identifier) || !wasReleased) return;
            // Only the hologram root is hidden. This button is its sibling and
            // remains reachable when the panel and projection beams are closed.
            _hologram.SetActive(!_hologram.activeSelf);
            _hasPressed = true;
            SetGuidanceVisible(false);
        }
        else if (pointerEvent.Type == PointerEventType.Unselect || pointerEvent.Type == PointerEventType.Cancel)
        {
            _pressedPointers.Remove(pointerEvent.Identifier);
        }
    }

    private void LateUpdate()
    {
        if (!_hasPressed) UpdateGuidance(Time.unscaledDeltaTime);
    }

    private void UpdateGuidance(float deltaTime)
    {
        if (_highlight == null || _pressSurface == null || _viewer == null || _hint == null || _hintArrow == null) return;
        _elapsed += deltaTime;
        float pulse = 0.5f + 0.5f * Mathf.Sin(_elapsed * Mathf.PI * 2f / _pulsePeriod);
        _highlightProperties ??= new MaterialPropertyBlock();
        _highlightProperties.SetColor(ColorId, new Color(0.12f, 1.1f, 1.5f, Mathf.Lerp(0.2f, 0.5f, pulse)));
        _highlight.SetPropertyBlock(_highlightProperties);
        Vector3 up = transform.root.up;
        Vector3 toViewer = (_viewer.position - _pressSurface.position).normalized;
        _hint.position = _pressSurface.position + up * 0.085f + toViewer * 0.02f;
        Vector3 forward = _hint.position - _viewer.position;
        if (forward.sqrMagnitude > 0.0001f) _hint.rotation = Quaternion.LookRotation(forward, up);
        Vector3 tip = _pressSurface.position + up * 0.012f;
        _hintArrow.SetPosition(0, tip + up * 0.012f - transform.right * 0.008f);
        _hintArrow.SetPosition(1, tip);
        _hintArrow.SetPosition(2, tip + up * 0.012f + transform.right * 0.008f);
    }

    private void SetGuidanceVisible(bool visible)
    {
        if (_highlight != null) _highlight.enabled = visible;
        if (_hint != null) _hint.gameObject.SetActive(visible);
        if (_hintArrow != null) _hintArrow.enabled = visible;
    }

    private void OnDisable()
    {
        if (_subscribed && _button != null) _button.WhenPointerEventRaised -= HandlePointerEvent;
        _subscribed = false;
        _pressedPointers.Clear();
        SetGuidanceVisible(false);
    }
}
