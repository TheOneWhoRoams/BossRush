using UnityEngine;

public class WardenVisualController : MonoBehaviour
{
    [Header("Morph Feel")]
    [SerializeField] private float morphDuration = 0.30f;
    [SerializeField] private float arcCurveStrength = 1.18f;
    [SerializeField] private float velocityStretchAmount = 2.25f;
    [SerializeField] private float staggerSpread = 0.11f;
    [SerializeField] private bool enableFlightTrails = true;
    [SerializeField, Range(0.20f, 1.00f)] private float crystalOpacity = 0.60f;
    [SerializeField] private WardenModelArchetype modelArchetype = WardenModelArchetype.SwordArray;
    [SerializeField] private WardenMaterialPresetId materialPreset = WardenMaterialPresetId.StylizedMatCapJade;

    [Header("Inspection")]
    [SerializeField] private bool showDebugOverlay = true;
    [SerializeField] private bool autoFacePlayer = false;
    [SerializeField] private float faceTurnSpeed = 220f;
    [SerializeField] private float walkTestSpeed = 2.1f;
    [SerializeField] private float walkTestRadius = 6.5f;
    [SerializeField] private Transform playerTransform;
    [SerializeField] private WardenGateSealController gateSeal;

    private WardenCrystalMeshBuilder _meshBuilder;
    private WardenPlateMotionController _motionController;
    private WardenDebugOverlay _debugOverlay;

    private Transform _rigRoot;
    private Transform _coreTransform;
    private Light _coreLight;
    private WardenPlateRuntime[] _plates;
    private bool _isEnrageGlowPreview;
    private bool _isWalkTestActive;
    private float _walkTestAngle;
    private Vector3 _homePosition;
    private Quaternion _homeRotation;
    private Vector3 _prevWorldPos;
    private bool _isBuilt;

    public WardenFormId CurrentForm
    {
        get { if (_motionController == null) { return WardenFormId.Sentinel; } return _motionController.CurrentForm; }
    }
    public bool IsMorphing
    {
        get { if (_motionController == null) { return false; } return _motionController.IsMorphing; }
    }
    public int DetachedPlateCount
    {
        get { if (_motionController == null) { return 0; } return _motionController.DetachedPlateCount; }
    }

    public float MorphDuration { get { return morphDuration; } }
    public float VelocityStretchAmount { get { return velocityStretchAmount; } }
    public bool AutoFacePlayer { get { return autoFacePlayer; } }
    public bool EnableFlightTrails { get { return enableFlightTrails; } }
    public bool IsEnrageGlowPreview { get { return _isEnrageGlowPreview; } }
    public bool IsWalkTestActive { get { return _isWalkTestActive; } }
    public WardenModelArchetype CurrentModelArchetype { get { return modelArchetype; } }
    public WardenMaterialPresetId CurrentMaterialPreset { get { return materialPreset; } }
    public WardenPlateRuntime[] Plates { get { return _plates; } }
    private void Awake()
    {
        _homePosition = transform.position;
        _homeRotation = transform.rotation;
        _prevWorldPos = transform.position;
        EnsureBuilt();
        ResolvePlayerReference();
    }

    private void Update()
    {
        EnsureBuilt();

        if (_isWalkTestActive == true)
        {
            WardenLocomotionHelper.TickWalkTestOrbit(transform, _homePosition, CurrentForm, walkTestSpeed, walkTestRadius, Time.deltaTime, ref _walkTestAngle);
        }
        else { UpdateFacing(Time.deltaTime); }

        Vector3 horizDelta = transform.position - _prevWorldPos;
        horizDelta.y = 0f;
        float horizSpeed = 0f;
        if (Time.deltaTime > 0.0001f) { horizSpeed = horizDelta.magnitude / Time.deltaTime; }
        _prevWorldPos = transform.position;

        if (_motionController != null)
        {
            _motionController.Tick(Time.deltaTime, velocityStretchAmount, enableFlightTrails, horizSpeed);
        }

        if (_meshBuilder != null)
        {
            _meshBuilder.UpdateBossRootPosition(transform.position);
            if (_meshBuilder.ActiveArchetype != modelArchetype) { ApplyArchetypeSwitch(); }
            if (_meshBuilder.ActivePreset != materialPreset) { ApplyCurrentMaterialLook(); }
            else { _meshBuilder.SetCrystalOpacity(crystalOpacity); }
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
        _meshBuilder.Initialize(modelArchetype);
        _meshBuilder.UpdateBossRootPosition(transform.position);

        BuildRigHierarchy();
        ApplyCurrentMaterialLook();

        _motionController = new WardenPlateMotionController();
        _motionController.Initialize(_plates, _meshBuilder, _coreTransform, _coreLight);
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

    public void SetModelArchetype(WardenModelArchetype archetype)
    {
        modelArchetype = archetype;
        if (archetype == WardenModelArchetype.LegacySpire) { materialPreset = WardenMaterialPresetId.LegacyCyan; }
        else if (materialPreset == WardenMaterialPresetId.LegacyCyan) { materialPreset = WardenMaterialPresetId.StylizedMatCapJade; }
        ApplyArchetypeSwitch();
        ApplyCurrentMaterialLook();
    }

    public void ToggleModelArchetype()
    {
        if (modelArchetype == WardenModelArchetype.SwordArray) { SetModelArchetype(WardenModelArchetype.JadeGolem); }
        else if (modelArchetype == WardenModelArchetype.JadeGolem) { SetModelArchetype(WardenModelArchetype.LegacySpire); }
        else { SetModelArchetype(WardenModelArchetype.SwordArray); }
    }

    public void SetMaterialPreset(WardenMaterialPresetId preset)
    {
        materialPreset = preset;
        ApplyCurrentMaterialLook();
    }

    public void CycleMaterialPreset()
    {
        int next = ((int)materialPreset + 1) % WardenMaterialPresets.PresetCount;
        SetMaterialPreset((WardenMaterialPresetId)next);
    }

    public void SetWalkTestActive(bool enabled)
    {
        _isWalkTestActive = enabled;
        if (enabled == false)
        {
            transform.position = _homePosition;
            transform.rotation = _homeRotation;
            _prevWorldPos = _homePosition;
        }
    }

    public void SetEnrageGlowPreview(bool enabled)
    {
        _isEnrageGlowPreview = enabled;
        ApplyCurrentMaterialLook();
        if (gateSeal == null) { gateSeal = Object.FindAnyObjectByType<WardenGateSealController>(); }
        if (gateSeal != null) { gateSeal.SetEnrageAbsorbed(enabled, this); }
    }

    private void ApplyCurrentMaterialLook()
    {
        if (_meshBuilder != null)
        {
            _meshBuilder.ApplyMaterialPreset(materialPreset, _isEnrageGlowPreview, crystalOpacity);
        }

        if (_coreLight != null)
        {
            _coreLight.color = WardenMaterialPresets.GetCoreLightColor(materialPreset, _isEnrageGlowPreview);
        }
    }

    private void ApplyArchetypeSwitch()
    {
        if (_meshBuilder == null) { return; }
        _meshBuilder.SwitchArchetype(modelArchetype);
        RefreshPlateMaterialsAndMeshes();
    }

    private void RefreshPlateMaterialsAndMeshes()
    {
        if (_plates == null || _meshBuilder == null) { return; }
        for (int i = 0; i < _plates.Length; i++)
        {
            WardenPlateRuntime slot = _plates[i];
            if (slot != null && slot.Renderer != null)
            {
                slot.Renderer.sharedMaterial = _meshBuilder.ResolvePlateMaterial(i, slot.Definition);
            }
        }
        if (_coreTransform != null)
        {
            MeshFilter cf = _coreTransform.GetComponent<MeshFilter>();
            if (cf != null) { cf.sharedMesh = _meshBuilder.GetMesh(WardenMeshId.PrismCore); }
        }
        if (_motionController != null) { _motionController.ApplyFormImmediate(_motionController.CurrentForm); }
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
        filter.sharedMesh = _meshBuilder.GetMesh(WardenMeshId.PrismCore);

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
        filter.sharedMesh = _meshBuilder.GetMesh(def.BaseMeshId);

        MeshRenderer renderer = visualObj.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = _meshBuilder.ResolvePlateMaterial(index, def);

        TrailRenderer trail = WardenDebugOverlay.ConfigureTrail(plateRoot, _meshBuilder.FlightTrailMaterial, def.TrailWidth);

        WardenPlateRuntime runtime = new WardenPlateRuntime();
        runtime.Index = index;
        runtime.Definition = def;
        runtime.RootTransform = plateRoot.transform;
        runtime.VisualTransform = visualObj.transform;
        runtime.MeshFilter = filter;
        runtime.Renderer = renderer;
        runtime.Trail = trail;
        runtime.CurrentMeshId = def.BaseMeshId;
        runtime.TargetMeshId = def.BaseMeshId;
        runtime.HasSwappedMesh = true;
        runtime.IdlePhaseOffset = index * 0.57f;
        runtime.BaseTrailWidth = def.TrailWidth;
        return runtime;
    }

    private void UpdateFacing(float deltaTime)
    {
        if (autoFacePlayer == false) { return; }
        if (playerTransform == null) { ResolvePlayerReference(); }
        if (playerTransform == null) { return; }

        Vector3 toPlayer = playerTransform.position - transform.position;
        toPlayer.y = 0f;
        if (toPlayer.sqrMagnitude < 0.01f) { return; }

        Quaternion targetRot = Quaternion.LookRotation(toPlayer.normalized, Vector3.up);
        transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRot, faceTurnSpeed * deltaTime);
    }

    private void ResolvePlayerReference()
    {
        if (playerTransform != null) { return; }
        GameObject playerObj = GameObject.Find("Player");
        if (playerObj != null) { playerTransform = playerObj.transform; }
    }
}
