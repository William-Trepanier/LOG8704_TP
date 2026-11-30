using Oculus.Interaction;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>Highlights the joystick until its first grab in this scene run.</summary>
[DisallowMultipleComponent]
public sealed class JoystickOnboarding : MonoBehaviour
{
    [SerializeField] private Grabbable _grabbable;
    [SerializeField] private MeshRenderer _handle;
    [SerializeField] private Shader _cueShader;

    [Header("Appearance")]
    [SerializeField] private Color _accent = new Color(0.12f, 0.85f, 1f);
    [SerializeField, Min(0.0005f)] private float _outlineWidth = 0.0018f;
    [SerializeField, Min(0.1f)] private float _pulsePeriod = 1.8f;
    [SerializeField, Min(0.05f)] private float _fadeDuration = 0.2f;

    public bool HasBeenGrabbed => _completed;

    private GameObject _outline;
    private Material _material;
    private float _elapsed;
    private float _visibility;
    private bool _completed;
    private bool _subscribed;

    private void OnEnable()
    {
        if (_completed)
        {
            ReleaseVisuals();
            enabled = false;
            return;
        }
        if (_grabbable != null && !_subscribed)
        {
            _grabbable.WhenPointerEventRaised += HandlePointerEvent;
            _subscribed = true;
        }
        if (_outline != null) _outline.SetActive(true);
    }

    private void Start()
    {
        if (_completed) { enabled = false; return; }
        if (_grabbable == null || _handle == null || _cueShader == null ||
            !_handle.TryGetComponent<MeshFilter>(out var source) || source.sharedMesh == null)
        {
            Debug.LogError("Joystick onboarding needs its grabbable, handle mesh and highlight shader assigned.", this);
            enabled = false;
            return;
        }
        if (_grabbable.SelectingPointsCount > 0)
        {
            _completed = true;
            enabled = false;
            return;
        }

        _material = new Material(_cueShader) { name = "Joystick onboarding outline" };
        _material.SetFloat("_OutlineWidth", _outlineWidth);
        _material.SetFloat("_Cull", (float)CullMode.Front);
        _outline = new GameObject("Joystick onboarding outline", typeof(MeshFilter), typeof(MeshRenderer));
        _outline.layer = _handle.gameObject.layer;
        _outline.transform.SetParent(_handle.transform, false);
        _outline.GetComponent<MeshFilter>().sharedMesh = source.sharedMesh;
        var renderer = _outline.GetComponent<MeshRenderer>();
        var materials = new Material[source.sharedMesh.subMeshCount];
        for (int i = 0; i < materials.Length; i++) materials[i] = _material;
        renderer.sharedMaterials = materials;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        renderer.lightProbeUsage = LightProbeUsage.Off;
        renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
        UpdateVisuals(0f);
    }

    private void LateUpdate() => UpdateVisuals(Time.unscaledDeltaTime);

    private void HandlePointerEvent(PointerEvent pointerEvent)
    {
        if (_completed || pointerEvent.Type != PointerEventType.Select) return;
        // Pinch and Touch Hand Grab both select this same Grabbable.
        _completed = true;
        Unsubscribe();
    }

    private void UpdateVisuals(float deltaTime)
    {
        if (_material == null) return;
        _elapsed += deltaTime;
        _visibility = Mathf.MoveTowards(_visibility, _completed ? 0f : 1f, deltaTime / _fadeDuration);
        if (_completed && _visibility <= 0f)
        {
            ReleaseVisuals();
            enabled = false;
            return;
        }
        float pulse = 0.5f + 0.5f * Mathf.Sin(_elapsed * Mathf.PI * 2f / _pulsePeriod);
        _material.SetColor("_Color", new Color(_accent.r * 1.65f, _accent.g * 1.65f,
            _accent.b * 1.65f, _visibility * Mathf.Lerp(0.5f, 0.95f, pulse)));
    }

    private void Unsubscribe()
    {
        if (_subscribed && _grabbable != null) _grabbable.WhenPointerEventRaised -= HandlePointerEvent;
        _subscribed = false;
    }

    private void OnDisable()
    {
        Unsubscribe();
        if (_outline != null) _outline.SetActive(false);
    }

    private void OnDestroy()
    {
        Unsubscribe();
        ReleaseVisuals();
    }

    private void ReleaseVisuals()
    {
        if (_outline != null) { _outline.SetActive(false); Dispose(_outline); }
        if (_material != null) Dispose(_material);
        _outline = null;
        _material = null;
    }

    private static void Dispose(Object item)
    {
        if (Application.isPlaying) Destroy(item);
        else DestroyImmediate(item);
    }
}
