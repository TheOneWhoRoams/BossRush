using UnityEngine;
using UnityEngine.InputSystem;

public class WardenVisualController : MonoBehaviour
{
    [Header("Morph Feel")]
    [SerializeField] private float morphDuration = 0.30f;
    [SerializeField] private float arcCurveStrength = 1.18f;
    [SerializeField] private float velocityStretchAmount = 2.25f;
    [SerializeField] private float staggerSpread = 0.11f;
    [SerializeField] private bool enableFlightTrails = true;

    [Header("Inspection")]
    [SerializeField] private bool showDebugOverlay = true;
    [SerializeField] private bool autoFacePlayer = false;
    [SerializeField] private float faceTurnSpeed = 220f;
    [SerializeField] private Transform playerTransform;

    private WardenCrystalMeshBuilder _meshBuilder;
    private WardenPlateMotionController _motionController;
    private WardenDebugOverlay _debugOverlay;

    private Transform _rigRoot;
    private Transform _coreTransform;
    private Light _coreLight;
    private WardenPlateRuntime[] _plates;
    private bool _isEnrageGlowPreview;
    private bool _isBuilt;

    public WardenFormId CurrentForm
    {
        get
        {
            if (_motionController == null) { return WardenFormId.Sentinel; }
            return _motionController.CurrentForm;
        }
    }

    public bool IsMorphing
    {
        get
        {
            if (_motionController == null) { return false; }
            return _motionController.IsMorphing;
        }
    }

    public int DetachedPlateCount
    {
        get
        {
            if (_motionController == null) { return 0; }
            return _motionController.DetachedPlateCount;
        }
    }

    public float MorphDuration { get { return morphDuration; } }
    public float VelocityStretchAmount { get { return velocityStretchAmount; } }
    public bool AutoFacePlayer { get { return autoFacePlayer; } }
    public bool EnableFlightTrails { get { return enableFlightTrails; } }
    public bool IsEnrageGlowPreview { get { return _isEnrageGlowPreview; } }

    private void Awake()
    {
        EnsureBuilt();
        ResolvePlayerReference();
    }

    private void Update()
    {
        EnsureBuilt();
        HandleHotkeys();
        UpdateFacing(Time.deltaTime);

        if (_motionController != null)
        {
            _motionController.Tick(Time.deltaTime, velocityStretchAmount, enableFlightTrails);
        }
    }

    private void OnGUI()
    {
        if (showDebugOverlay == false)
        {
            return;
        }

        if (_debugOverlay == null)
        {
            _debugOverlay = new WardenDebugOverlay();
        }

        _debugOverlay.Draw(this);
    }

    private void OnDestroy()
    {
        if (_debugOverlay != null)
        {
            _debugOverlay.ResetTimeScaleIfNeeded();
        }

        if (_meshBuilder != null)
        {
            _meshBuilder.Dispose();
            _meshBuilder = null;
        }
    }

    public void EnsureBuilt()
    {
        if (_isBuilt == true)
        {
            return;
        }

        _meshBuilder = new WardenCrystalMeshBuilder();
        _meshBuilder.Initialize();

        BuildRigHierarchy();

        _motionController = new WardenPlateMotionController();
        _motionController.Initialize(_plates, _coreTransform, _coreLight);
        _debugOverlay = new WardenDebugOverlay();
        _isBuilt = true;
    }

    public void TransitionToForm(WardenFormId targetForm)
    {
        EnsureBuilt();
        if (_motionController == null)
        {
            return;
        }

        _motionController.BeginMorph(
            targetForm,
            morphDuration,
            arcCurveStrength,
            staggerSpread,
            enableFlightTrails
        );
    }

    public void ApplyFormImmediate(WardenFormId targetForm)
    {
        EnsureBuilt();
        if (_motionController == null)
        {
            return;
        }

        _motionController.ApplyFormImmediate(targetForm);
    }

    public void ReplayCurrentFromSentinel()
    {
        EnsureBuilt();
        if (_motionController == null)
        {
            return;
        }

        WardenFormId targetForm = _motionController.CurrentForm;
        if (targetForm == WardenFormId.Sentinel)
        {
            _motionController.ApplyFormImmediate(WardenFormId.ShardAssault);
        }
        else
        {
            _motionController.ApplyFormImmediate(WardenFormId.Sentinel);
        }

        _motionController.BeginMorph(
            targetForm,
            morphDuration,
            arcCurveStrength,
            staggerSpread,
            enableFlightTrails
        );
    }

    public void SetAutoFacePlayer(bool enabled)
    {
        autoFacePlayer = enabled;
    }

    public void SetEnableFlightTrails(bool enabled)
    {
        enableFlightTrails = enabled;
    }

    public void SetEnrageGlowPreview(bool enabled)
    {
        _isEnrageGlowPreview = enabled;
        if (_meshBuilder != null)
        {
            _meshBuilder.ApplyEnrageTint(_isEnrageGlowPreview);
        }

        if (_coreLight != null)
        {
            if (_isEnrageGlowPreview == true)
            {
                _coreLight.color = new Color(0.84f, 0.42f, 1.00f, 1f);
            }
            else
            {
                _coreLight.color = new Color(0.36f, 0.68f, 1.00f, 1f);
            }
        }
    }

    private void BuildRigHierarchy()
    {
        Transform existingRoot = transform.Find("WardenRigRoot");
        if (existingRoot != null)
        {
            Destroy(existingRoot.gameObject);
        }

        GameObject rootObj = new GameObject("WardenRigRoot");
        rootObj.transform.SetParent(transform, false);
        _rigRoot = rootObj.transform;

        BuildInnerCore();

        WardenPlateDefinition[] defs = WardenPoseLibrary.CreatePlateDefinitions();
        _plates = new WardenPlateRuntime[defs.Length];

        for (int i = 0; i < defs.Length; i++)
        {
            _plates[i] = CreatePlateObject(i, defs[i]);
        }
    }

    private void BuildInnerCore()
    {
        GameObject coreObj = new GameObject("InnerPrismCore");
        coreObj.transform.SetParent(_rigRoot, false);
        _coreTransform = coreObj.transform;

        MeshFilter filter = coreObj.AddComponent<MeshFilter>();
        filter.sharedMesh = _meshBuilder.GetMesh(WardenMeshShape.PrismCore);

        MeshRenderer renderer = coreObj.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = _meshBuilder.InnerCoreMaterial;

        GameObject lightObj = new GameObject("InnerCoreLight");
        lightObj.transform.SetParent(_coreTransform, false);
        _coreLight = lightObj.AddComponent<Light>();
        _coreLight.type = LightType.Point;
        _coreLight.color = new Color(0.36f, 0.68f, 1.00f, 1f);
        _coreLight.range = 8.5f;
        _coreLight.intensity = 2.8f;
    }

    private WardenPlateRuntime CreatePlateObject(int index, WardenPlateDefinition def)
    {
        GameObject plateRoot = new GameObject("Plate_" + index.ToString("00") + "_" + def.PlateName);
        plateRoot.transform.SetParent(_rigRoot, false);

        GameObject visualObj = new GameObject("CrystalMesh");
        visualObj.transform.SetParent(plateRoot.transform, false);

        MeshFilter filter = visualObj.AddComponent<MeshFilter>();
        filter.sharedMesh = _meshBuilder.GetMesh(def.MeshShape);

        MeshRenderer renderer = visualObj.AddComponent<MeshRenderer>();
        if (def.UseAccentMaterial == true)
        {
            renderer.sharedMaterial = _meshBuilder.AccentCrystalMaterial;
        }
        else
        {
            renderer.sharedMaterial = _meshBuilder.PrimaryCrystalMaterial;
        }

        TrailRenderer trail = ConfigureTrail(plateRoot, def.TrailWidth);

        WardenPlateRuntime runtime = new WardenPlateRuntime();
        runtime.Index = index;
        runtime.Definition = def;
        runtime.RootTransform = plateRoot.transform;
        runtime.VisualTransform = visualObj.transform;
        runtime.Renderer = renderer;
        runtime.Trail = trail;
        runtime.IdlePhaseOffset = index * 0.57f;
        runtime.BaseTrailWidth = def.TrailWidth;
        return runtime;
    }

    private TrailRenderer ConfigureTrail(GameObject host, float width)
    {
        TrailRenderer trail = host.AddComponent<TrailRenderer>();
        trail.sharedMaterial = _meshBuilder.FlightTrailMaterial;
        trail.time = 0.12f;
        trail.minVertexDistance = 0.08f;
        trail.startWidth = width;
        trail.endWidth = 0.01f;
        trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        trail.receiveShadows = false;
        trail.emitting = false;

        Gradient grad = new Gradient();
        grad.SetKeys(
            new GradientColorKey[]
            {
                new GradientColorKey(new Color(0.84f, 0.98f, 1.00f), 0.0f),
                new GradientColorKey(new Color(0.32f, 0.72f, 1.00f), 0.55f),
                new GradientColorKey(new Color(0.38f, 0.28f, 0.95f), 1.0f)
            },
            new GradientAlphaKey[]
            {
                new GradientAlphaKey(0.85f, 0.0f),
                new GradientAlphaKey(0.45f, 0.55f),
                new GradientAlphaKey(0.0f, 1.0f)
            }
        );
        trail.colorGradient = grad;
        return trail;
    }

    private void HandleHotkeys()
    {
        if (showDebugOverlay == false)
        {
            return;
        }

        Keyboard kb = Keyboard.current;
        if (kb == null)
        {
            return;
        }

        if (kb.digit1Key.wasPressedThisFrame == true) { TransitionToForm(WardenFormId.Sentinel); }
        else if (kb.digit2Key.wasPressedThisFrame == true) { TransitionToForm(WardenFormId.SpearRush); }
        else if (kb.digit3Key.wasPressedThisFrame == true) { TransitionToForm(WardenFormId.JavelinThrow); }
        else if (kb.digit4Key.wasPressedThisFrame == true) { TransitionToForm(WardenFormId.Cavalry); }
        else if (kb.digit5Key.wasPressedThisFrame == true) { TransitionToForm(WardenFormId.ShardAssault); }
        else if (kb.digit6Key.wasPressedThisFrame == true) { TransitionToForm(WardenFormId.Ascension); }
        else if (kb.digit7Key.wasPressedThisFrame == true) { TransitionToForm(WardenFormId.FinalMeasure); }
        else if (kb.rKey.wasPressedThisFrame == true) { ReplayCurrentFromSentinel(); }
    }

    private void UpdateFacing(float deltaTime)
    {
        if (autoFacePlayer == false)
        {
            return;
        }

        if (playerTransform == null)
        {
            ResolvePlayerReference();
        }

        if (playerTransform == null)
        {
            return;
        }

        Vector3 toPlayer = playerTransform.position - transform.position;
        toPlayer.y = 0f;
        if (toPlayer.sqrMagnitude < 0.01f)
        {
            return;
        }

        Quaternion targetRot = Quaternion.LookRotation(toPlayer.normalized, Vector3.up);
        transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRot, faceTurnSpeed * deltaTime);
    }

    private void ResolvePlayerReference()
    {
        if (playerTransform != null)
        {
            return;
        }

        GameObject playerObj = GameObject.Find("Player");
        if (playerObj != null)
        {
            playerTransform = playerObj.transform;
        }
    }
}
