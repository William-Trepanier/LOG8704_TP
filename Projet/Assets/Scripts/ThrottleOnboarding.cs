using System.Collections.Generic;
using Oculus.Interaction;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

/// <summary>Shows the throttle's grip and movement until the first grab in this scene run.</summary>
[DisallowMultipleComponent]
public sealed class ThrottleOnboarding : MonoBehaviour
{
    [Header("Throttle")]
    [SerializeField] private Grabbable _grabbable;
    [SerializeField] private OneGrabRotateTransformer _rotation;
    [SerializeField] private MeshRenderer[] _handles;
    [SerializeField] private Transform _viewer;

    [Header("Appearance")]
    [SerializeField] private Shader _cueShader;
    [SerializeField] private TMP_FontAsset _font;
    [SerializeField] private Color _accent = new Color(0.12f, 0.85f, 1f);
    [SerializeField, Min(0.0005f)] private float _outlineWidth = 0.0018f;
    [SerializeField, Min(0.1f)] private float _pulsePeriod = 1.8f;
    [SerializeField] private Vector3 _labelOffset = new Vector3(0f, 0.13f, 0f);
    [SerializeField, Min(0.05f)] private float _fadeDuration = 0.2f;

    [Header("Prompt")]
    [SerializeField] private string _title = "SAISISSEZ LA MANETTE";
    [SerializeField] private string _grabHint = "Saisissez ou pincez une poignée";
    [SerializeField] private string _moveHint = "Poussez vers l'avant ou tirez vers vous";

    public bool HasBeenGrabbed => _completed;

    private readonly List<GameObject> _generatedObjects = new List<GameObject>();
    private readonly Vector3[] _markerPositions = new Vector3[5];
    private Material _outlineMaterial;
    private Material _guideMaterial;
    private Material _markerMaterial;
    private Transform _guideRoot;
    private RectTransform _label;
    private CanvasGroup _labelOpacity;
    private LineRenderer _marker;
    private LineRenderer _leader;
    private Vector3 _axis;
    private Vector3 _radial;
    private Vector3 _lateral;
    private float _minAngle;
    private float _maxAngle;
    private float _elapsed;
    private float _visibility;
    private bool _completed;
    private bool _subscribed;

    private void OnEnable()
    {
        if (_completed) return;
        if (_grabbable != null && !_subscribed)
        {
            _grabbable.WhenPointerEventRaised += HandlePointerEvent;
            _subscribed = true;
        }
        foreach (var item in _generatedObjects)
            if (item != null) item.SetActive(true);
    }

    private void Start()
    {
        if (_completed)
        {
            enabled = false;
            return;
        }
        if (_grabbable == null || _rotation == null || _viewer == null ||
            _cueShader == null || _font == null || _handles == null || _handles.Length == 0 || _handles[0] == null)
        {
            Debug.LogError("Throttle onboarding needs its throttle, handles, viewer, shader and font assigned.", this);
            enabled = false;
            return;
        }
        // The cue can be enabled after another script has already selected the control.
        if (_grabbable.SelectingPointsCount > 0)
        {
            _completed = true;
            enabled = false;
            return;
        }
        BuildVisuals();
        UpdateVisuals(0f);
    }

    private void Update()
    {
        if (_guideRoot == null) return;
        UpdateVisuals(Time.unscaledDeltaTime);
    }

    private void HandlePointerEvent(PointerEvent pointerEvent)
    {
        if (pointerEvent.Type != PointerEventType.Select || _completed) return;
        _completed = true;
        // Both Hand Grab and Touch Hand Grab feed this same Grabbable. Neither
        // hovering nor an automatic throttle movement completes the onboarding.
        Unsubscribe();
    }

    private void BuildVisuals()
    {
        _outlineMaterial = NewMaterial("Throttle outline", 1.65f);
        _outlineMaterial.SetFloat("_OutlineWidth", _outlineWidth);
        _outlineMaterial.SetFloat("_Cull", (float)CullMode.Front);
        _guideMaterial = NewMaterial("Throttle movement arc", 1.1f);
        _markerMaterial = NewMaterial("Throttle movement marker", 2f);

        foreach (var handle in _handles)
        {
            if (handle == null || !handle.TryGetComponent<MeshFilter>(out var source)) continue;
            var shell = new GameObject("Onboarding outline", typeof(MeshFilter), typeof(MeshRenderer));
            shell.transform.SetParent(handle.transform, false);
            shell.GetComponent<MeshFilter>().sharedMesh = source.sharedMesh;
            var renderer = shell.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = _outlineMaterial;
            ConfigureRenderer(renderer);
            _generatedObjects.Add(shell);
        }

        var root = new GameObject("Throttle onboarding visuals");
        root.transform.SetParent(_rotation.Pivot, false);
        _guideRoot = root.transform;
        _generatedObjects.Add(root);
        _axis = Vector3.zero;
        _axis[(int)_rotation.RotationAxis] = 1f;
        Bounds gripBounds = GripBounds();
        Vector3 grip = _guideRoot.InverseTransformPoint(gripBounds.center);
        _radial = Vector3.ProjectOnPlane(grip, _axis);
        _radial = _radial.normalized * (_radial.magnitude + 0.03f);
        // Put the arc just beside the combined grip, out of the player's way.
        float halfWidth = 0f;
        foreach (var handle in _handles)
        {
            if (handle == null) continue;
            Vector3 local = _guideRoot.InverseTransformPoint(handle.bounds.center);
            halfWidth = Mathf.Max(halfWidth, Mathf.Abs(Vector3.Dot(local - grip, _axis)) + handle.bounds.extents.magnitude * 0.5f);
        }
        float visibleSide = Mathf.Sign(Vector3.Dot(_guideRoot.InverseTransformPoint(_viewer.position) - grip, _axis));
        _lateral = _axis * (Vector3.Dot(grip, _axis) + visibleSide * (halfWidth + 0.025f));
        _minAngle = _rotation.Constraints.MinAngle.Constrain ? _rotation.Constraints.MinAngle.Value : 0f;
        _maxAngle = _rotation.Constraints.MaxAngle.Constrain ? _rotation.Constraints.MaxAngle.Value : 45f;
        var arc = NewLine("Allowed movement", 33, 0.0017f, _guideMaterial);
        for (int i = 0; i < arc.positionCount; i++)
            arc.SetPosition(i, ArcPoint(Mathf.Lerp(_minAngle, _maxAngle, i / 32f)));
        AddArrow("Pull direction", _minAngle, -1f);
        AddArrow("Push direction", _maxAngle, 1f);
        _marker = NewLine("Animated movement", _markerPositions.Length, 0.004f, _markerMaterial);
        _leader = NewLine("Prompt leader", 3, 0.0008f, _guideMaterial);
        BuildLabel();
    }

    private Material NewMaterial(string materialName, float intensity)
    {
        var material = new Material(_cueShader) { name = materialName };
        material.SetColor("_Color", new Color(_accent.r * intensity, _accent.g * intensity, _accent.b * intensity, 0f));
        return material;
    }

    private static void ConfigureRenderer(Renderer renderer)
    {
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        renderer.lightProbeUsage = LightProbeUsage.Off;
        renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
    }

    private LineRenderer NewLine(string objectName, int points, float width, Material material)
    {
        var item = new GameObject(objectName, typeof(LineRenderer));
        item.transform.SetParent(_guideRoot, false);
        var line = item.GetComponent<LineRenderer>();
        line.useWorldSpace = false;
        line.positionCount = points;
        line.widthMultiplier = width;
        line.numCapVertices = 4;
        line.numCornerVertices = 4;
        line.sharedMaterial = material;
        ConfigureRenderer(line);
        return line;
    }

    private Vector3 ArcPoint(float angle)
    {
        return _lateral + Quaternion.AngleAxis(angle, _axis) * _radial;
    }

    private void AddArrow(string objectName, float angle, float direction)
    {
        var line = NewLine(objectName, 3, 0.002f, _guideMaterial);
        Vector3 radial = Quaternion.AngleAxis(angle, _axis) * _radial.normalized;
        Vector3 tangent = Vector3.Cross(_axis, radial) * direction;
        Vector3 tip = ArcPoint(angle);
        line.SetPosition(0, tip - tangent * 0.013f + radial * 0.007f);
        line.SetPosition(1, tip);
        line.SetPosition(2, tip - tangent * 0.013f - radial * 0.007f);
    }

    private void BuildLabel()
    {
        var item = new GameObject("Throttle grab prompt", typeof(RectTransform), typeof(Canvas), typeof(CanvasGroup));
        item.transform.SetParent(_guideRoot, false);
        _label = item.GetComponent<RectTransform>();
        _label.sizeDelta = new Vector2(360f, 146f);
        // Physical size is 23 x 9.5 cm, with no screen-space overlay or input blocker.
        Vector3 parentScale = _guideRoot.lossyScale;
        _label.localScale = new Vector3(0.00065f / parentScale.x, 0.00065f / parentScale.y, 0.00065f / parentScale.z);
        var canvas = item.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.worldCamera = _viewer.GetComponent<Camera>();
        _labelOpacity = item.GetComponent<CanvasGroup>();
        _labelOpacity.interactable = false;
        _labelOpacity.blocksRaycasts = false;
        Image background = AddImage("Background", new Color(0.012f, 0.028f, 0.047f, 0.95f));
        background.rectTransform.sizeDelta = _label.sizeDelta;
        Image stripe = AddImage("Accent", _accent);
        stripe.rectTransform.sizeDelta = new Vector2(3f, 114f);
        stripe.rectTransform.anchoredPosition = new Vector2(-178f, 0f);
        AddText("Section", "COMMANDES DE VOL", 11f, _accent, 48f, FontStyles.Bold, 2.2f);
        AddText("Title", _title, 23f, Color.white, 18f, FontStyles.Bold);
        AddText("Grab hint", _grabHint, 17f, new Color(0.77f, 0.86f, 0.9f), -14f);
        AddText("Movement hint", _moveHint, 17f, _accent, -43f);
    }

    private Image AddImage(string objectName, Color color)
    {
        var item = new GameObject(objectName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        item.transform.SetParent(_label, false);
        var image = item.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    private void AddText(string objectName, string content, float size, Color color, float y,
        FontStyles style = FontStyles.Normal, float spacing = 0f)
    {
        var item = new GameObject(objectName, typeof(RectTransform), typeof(TextMeshProUGUI));
        item.transform.SetParent(_label, false);
        var text = item.GetComponent<TextMeshProUGUI>();
        text.font = _font;
        text.text = content;
        text.fontSize = size;
        text.enableAutoSizing = true;
        text.fontSizeMin = size * 0.8f;
        text.fontSizeMax = size;
        text.fontStyle = style;
        text.color = color;
        text.characterSpacing = spacing;
        text.alignment = TextAlignmentOptions.MidlineLeft;
        text.raycastTarget = false;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.rectTransform.sizeDelta = new Vector2(320f, 30f);
        text.rectTransform.anchoredPosition = new Vector2(2f, y);
    }

    private Bounds GripBounds()
    {
        Bounds bounds = _handles[0].bounds;
        for (int i = 1; i < _handles.Length; i++)
            if (_handles[i] != null) bounds.Encapsulate(_handles[i].bounds);
        return bounds;
    }

    private void UpdateVisuals(float deltaTime)
    {
        _elapsed += deltaTime;
        _visibility = Mathf.MoveTowards(_visibility, _completed ? 0f : 1f, deltaTime / _fadeDuration);
        if (_completed && _visibility <= 0f)
        {
            ReleaseVisuals();
            enabled = false;
            return;
        }
        float pulse = 0.5f + 0.5f * Mathf.Sin(_elapsed * Mathf.PI * 2f / _pulsePeriod);
        SetOpacity(_outlineMaterial, _visibility * Mathf.Lerp(0.5f, 0.95f, pulse));
        SetOpacity(_guideMaterial, _visibility * 0.65f);
        SetOpacity(_markerMaterial, _visibility);
        _labelOpacity.alpha = _visibility;
        float progress = Mathf.SmoothStep(0f, 1f, Mathf.PingPong(_elapsed / 1.5f, 1f));
        for (int i = 0; i < _markerPositions.Length; i++)
        {
            float fraction = Mathf.Clamp01(progress + (i / 4f - 0.5f) * 0.13f);
            _markerPositions[i] = ArcPoint(Mathf.Lerp(_minAngle, _maxAngle, fraction));
        }
        _marker.SetPositions(_markerPositions);
        Vector3 gripCenter = GripBounds().center;
        Vector3 toViewer = _viewer.position - gripCenter;
        Vector3 viewRight = Vector3.Cross(toViewer.normalized, Vector3.up).normalized;
        _label.position = gripCenter + _labelOffset + viewRight * 0.10f + toViewer.normalized * 0.12f;
        Vector3 forward = _label.position - _viewer.position;
        if (forward.sqrMagnitude > 0.0001f)
            _label.rotation = Quaternion.LookRotation(forward, Vector3.up);
        Vector3 bottom = _label.TransformPoint(new Vector3(0f, -73f, 0f));
        _leader.SetPosition(0, _guideRoot.InverseTransformPoint(bottom));
        _leader.SetPosition(1, _guideRoot.InverseTransformPoint(Vector3.Lerp(bottom, gripCenter, 0.7f)));
        _leader.SetPosition(2, _guideRoot.InverseTransformPoint(gripCenter));
    }

    private static void SetOpacity(Material material, float alpha)
    {
        Color color = material.GetColor("_Color");
        color.a = alpha;
        material.SetColor("_Color", color);
    }

    private void Unsubscribe()
    {
        if (!_subscribed) return;
        if (_grabbable != null) _grabbable.WhenPointerEventRaised -= HandlePointerEvent;
        _subscribed = false;
    }

    private void OnDisable()
    {
        Unsubscribe();
        foreach (var item in _generatedObjects)
            if (item != null) item.SetActive(false);
    }

    private void OnDestroy()
    {
        Unsubscribe();
        ReleaseVisuals();
    }

    private void ReleaseVisuals()
    {
        foreach (var item in _generatedObjects)
        {
            if (item == null) continue;
            item.SetActive(false);
            Dispose(item);
        }
        _generatedObjects.Clear();
        if (_outlineMaterial != null) Dispose(_outlineMaterial);
        if (_guideMaterial != null) Dispose(_guideMaterial);
        if (_markerMaterial != null) Dispose(_markerMaterial);
        _outlineMaterial = null;
        _guideMaterial = null;
        _markerMaterial = null;
    }

    private static void Dispose(Object item)
    {
        if (Application.isPlaying) Destroy(item);
        else DestroyImmediate(item);
    }
}
