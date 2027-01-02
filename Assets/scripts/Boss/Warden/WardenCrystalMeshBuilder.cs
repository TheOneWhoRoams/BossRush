using UnityEngine;

public class WardenCrystalMeshBuilder
{
    private const int MeshSlotCount = 43;

    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    private static readonly int ShadowColorId = Shader.PropertyToID("_ShadowColor");
    private static readonly int RimColorId = Shader.PropertyToID("_RimColor");
    private static readonly int PrismColorId = Shader.PropertyToID("_PrismColor");
    private static readonly int FractureColorId = Shader.PropertyToID("_FractureColor");
    private static readonly int CoreBreathColorId = Shader.PropertyToID("_CoreBreathColor");
    private static readonly int BreathSpeedId = Shader.PropertyToID("_BreathSpeed");
    private static readonly int BreathDepthId = Shader.PropertyToID("_BreathDepth");
    private static readonly int CoreWorldPosId = Shader.PropertyToID("_CoreWorldPos");
    private static readonly int BossRootPosId = Shader.PropertyToID("_BossRootPos");
    private static readonly int FractureStrengthId = Shader.PropertyToID("_FractureStrength");
    private static readonly int EdgeStrengthId = Shader.PropertyToID("_EdgeStrength");
    private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
    private static readonly int CrystalAlphaId = Shader.PropertyToID("_CrystalAlpha");
    private static readonly int ColorId = Shader.PropertyToID("_Color");

    private Mesh[] _meshes;
    private Shader _legacyCrystalShader;
    private Shader _jadeMaterialShader;
    private Material _primaryCrystalMaterial;
    private Material _accentCrystalMaterial;
    private Material _trimCrystalMaterial;
    private Material _corruptedCrystalMaterial;
    private Material _innerCoreMaterial;
    private Material _flightTrailMaterial;
    private WardenMaterialPresetId _activePreset;
    private WardenModelArchetype _activeArchetype;
    private bool _isInitialized;

    public Material PrimaryCrystalMaterial { get { return _primaryCrystalMaterial; } }
    public Material AccentCrystalMaterial { get { return _accentCrystalMaterial; } }
    public Material TrimCrystalMaterial { get { return _trimCrystalMaterial; } }
    public Material CorruptedCrystalMaterial { get { return _corruptedCrystalMaterial; } }
    public Material InnerCoreMaterial { get { return _innerCoreMaterial; } }
    public Material FlightTrailMaterial { get { return _flightTrailMaterial; } }
    public WardenMaterialPresetId ActivePreset { get { return _activePreset; } }
    public WardenModelArchetype ActiveArchetype { get { return _activeArchetype; } }

    public void Initialize(WardenModelArchetype archetype)
    {
        if (_isInitialized == true)
        {
            return;
        }

        _activeArchetype = archetype;
        _meshes = new Mesh[MeshSlotCount];
        PopulateBodyMeshesForArchetype(archetype);
        WardenMorphMeshFactory.PopulateMorphMeshes(_meshes);

        BuildMaterials();
        _isInitialized = true;
    }

    public void SwitchArchetype(WardenModelArchetype archetype)
    {
        if (_isInitialized == false || _activeArchetype == archetype)
        {
            return;
        }

        _activeArchetype = archetype;
        DestroyBodyMeshes();
        PopulateBodyMeshesForArchetype(archetype);
    }

    public Material ResolvePlateMaterial(int index, WardenPlateDefinition def)
    {
        if (_activeArchetype == WardenModelArchetype.SwordArray)
        {
            if (WardenSwordMeshFactory.IsGoldTrimSlot(index) == true) { return _trimCrystalMaterial; }
            if (WardenSwordMeshFactory.IsCorruptedCrystalSlot(index) == true) { return _corruptedCrystalMaterial; }
            return _primaryCrystalMaterial;
        }

        if (_activeArchetype == WardenModelArchetype.JadeGolem)
        {
            if (index == 1) { return _innerCoreMaterial; }
            if (WardenMaterialPresets.IsTrimPlateIndex(index) == true) { return _trimCrystalMaterial; }
            if (WardenMaterialPresets.IsCorruptedCrystalPlateIndex(index) == true) { return _corruptedCrystalMaterial; }
            if (WardenMaterialPresets.IsGuardianAccentPlateIndex(index) == true) { return _accentCrystalMaterial; }
            return _primaryCrystalMaterial;
        }

        if (WardenMaterialPresets.IsTrimPlateIndex(index) == true) { return _trimCrystalMaterial; }
        if (def.UseAccentMaterial == true) { return _accentCrystalMaterial; }
        return _primaryCrystalMaterial;
    }

    public Mesh GetMesh(WardenMeshId meshId)
    {
        if (_meshes == null)
        {
            return null;
        }

        int idx = (int)meshId;
        if (idx < 0 || idx >= _meshes.Length)
        {
            return _meshes[0];
        }

        return _meshes[idx];
    }

    public void SetCrystalOpacity(float opacity)
    {
        if (_activePreset != WardenMaterialPresetId.LegacyCyan)
        {
            return;
        }

        float clamped = Mathf.Clamp(opacity, 0.20f, 1.00f);
        if (_primaryCrystalMaterial != null && _primaryCrystalMaterial.HasProperty(CrystalAlphaId) == true)
        {
            _primaryCrystalMaterial.SetFloat(CrystalAlphaId, clamped);
        }

        if (_accentCrystalMaterial != null && _accentCrystalMaterial.HasProperty(CrystalAlphaId) == true)
        {
            _accentCrystalMaterial.SetFloat(CrystalAlphaId, Mathf.Clamp(clamped + 0.12f, 0.25f, 1.00f));
        }
    }

    public void UpdateCoreWorldPosition(Vector3 worldPosition)
    {
        Vector4 packed = new Vector4(worldPosition.x, worldPosition.y, worldPosition.z, 1f);
        SetVectorIfPresent(_primaryCrystalMaterial, CoreWorldPosId, packed);
        SetVectorIfPresent(_accentCrystalMaterial, CoreWorldPosId, packed);
        SetVectorIfPresent(_trimCrystalMaterial, CoreWorldPosId, packed);
        SetVectorIfPresent(_corruptedCrystalMaterial, CoreWorldPosId, packed);
    }

    public void UpdateBossRootPosition(Vector3 rootWorldPosition)
    {
        Vector4 packed = new Vector4(rootWorldPosition.x, rootWorldPosition.y, rootWorldPosition.z, 1f);
        SetVectorIfPresent(_primaryCrystalMaterial, BossRootPosId, packed);
        SetVectorIfPresent(_accentCrystalMaterial, BossRootPosId, packed);
        SetVectorIfPresent(_trimCrystalMaterial, BossRootPosId, packed);
        SetVectorIfPresent(_corruptedCrystalMaterial, BossRootPosId, packed);
    }

    public void ApplyMaterialPreset(WardenMaterialPresetId preset, bool isEnraged, float legacyOpacity)
    {
        _activePreset = preset;

        if (preset == WardenMaterialPresetId.LegacyCyan)
        {
            AssignShaderIfNeeded(_primaryCrystalMaterial, _legacyCrystalShader);
            AssignShaderIfNeeded(_accentCrystalMaterial, _legacyCrystalShader);
            AssignShaderIfNeeded(_trimCrystalMaterial, _legacyCrystalShader);
            AssignShaderIfNeeded(_corruptedCrystalMaterial, _jadeMaterialShader);
            ApplyLegacyCyanLook(isEnraged);
            WardenMaterialPresets.ApplyCorruptedCyanCrystal(_corruptedCrystalMaterial, isEnraged);
            SetCrystalOpacity(legacyOpacity);
            return;
        }

        AssignShaderIfNeeded(_primaryCrystalMaterial, _jadeMaterialShader);
        AssignShaderIfNeeded(_accentCrystalMaterial, _jadeMaterialShader);
        AssignShaderIfNeeded(_trimCrystalMaterial, _jadeMaterialShader);
        AssignShaderIfNeeded(_corruptedCrystalMaterial, _jadeMaterialShader);

        WardenMaterialPresets.ApplyJadePreset(
            preset,
            isEnraged,
            _primaryCrystalMaterial,
            _accentCrystalMaterial,
            _trimCrystalMaterial,
            _innerCoreMaterial,
            _flightTrailMaterial
        );
        WardenMaterialPresets.ApplyCorruptedCyanCrystal(_corruptedCrystalMaterial, isEnraged);
    }

    public void ApplyEnrageTint(bool isEnraged)
    {
        ApplyMaterialPreset(_activePreset, isEnraged, 0.60f);
    }

    private void ApplyLegacyCyanLook(bool isEnraged)
    {
        if (_primaryCrystalMaterial == null || _accentCrystalMaterial == null || _innerCoreMaterial == null)
        {
            return;
        }

        Color cyanTrail = new Color(0.58f, 0.98f, 1.00f, 0.85f);
        if (_flightTrailMaterial != null)
        {
            if (_flightTrailMaterial.HasProperty(BaseColorId) == true) { _flightTrailMaterial.SetColor(BaseColorId, cyanTrail); }
            if (_flightTrailMaterial.HasProperty(ColorId) == true) { _flightTrailMaterial.SetColor(ColorId, cyanTrail); }
        }

        if (isEnraged == true)
        {
            ApplyFacetMaterial(_primaryCrystalMaterial, new Color(0.24f, 0.86f, 0.96f, 1f), new Color(0.06f, 0.10f, 0.30f, 1f), new Color(0.95f, 0.84f, 1.00f, 1f), new Color(0.10f, 0.28f, 0.48f, 1f));
            ApplyFractureDetail(_primaryCrystalMaterial, new Color(0.96f, 0.42f, 1.00f, 1f), new Color(0.90f, 0.28f, 1.00f, 1f), 0.92f, 0.38f);
            ApplyBreathSettings(_primaryCrystalMaterial, new Color(1.00f, 0.14f, 0.92f, 1f), 2.95f, 1.25f);
            ApplyFacetMaterial(_accentCrystalMaterial, new Color(0.18f, 0.20f, 0.48f, 1f), new Color(0.04f, 0.04f, 0.14f, 1f), new Color(0.88f, 0.52f, 1.00f, 1f), new Color(0.20f, 0.08f, 0.38f, 1f));
            ApplyFractureDetail(_accentCrystalMaterial, new Color(0.92f, 0.48f, 1.00f, 1f), new Color(0.84f, 0.40f, 1.00f, 1f), 0.00f, 0.08f);
            ApplyFacetMaterial(_innerCoreMaterial, new Color(0.96f, 0.14f, 0.88f, 1f), new Color(0.42f, 0.04f, 0.56f, 1f), new Color(1.00f, 0.65f, 1.00f, 1f), new Color(1.00f, 0.10f, 0.86f, 1f) * 1.95f);
        }
        else
        {
            ApplyFacetMaterial(_primaryCrystalMaterial, new Color(0.14f, 0.80f, 0.86f, 1f), new Color(0.02f, 0.11f, 0.22f, 1f), new Color(0.84f, 0.99f, 1.00f, 1f), new Color(0.03f, 0.20f, 0.26f, 1f));
            ApplyFractureDetail(_primaryCrystalMaterial, new Color(0.72f, 0.92f, 1.00f, 1f), new Color(0.62f, 0.36f, 1.00f, 1f), 0.76f, 0.26f);
            ApplyBreathSettings(_primaryCrystalMaterial, new Color(0.74f, 0.10f, 1.00f, 1f), 1.65f, 1.15f);
            ApplyFacetMaterial(_accentCrystalMaterial, new Color(0.08f, 0.28f, 0.44f, 1f), new Color(0.02f, 0.05f, 0.12f, 1f), new Color(0.66f, 0.96f, 1.00f, 1f), new Color(0.02f, 0.10f, 0.20f, 1f));
            ApplyFractureDetail(_accentCrystalMaterial, new Color(0.66f, 0.90f, 1.00f, 1f), new Color(0.56f, 0.44f, 0.96f, 1f), 0.00f, 0.05f);
            ApplyFacetMaterial(_innerCoreMaterial, new Color(0.54f, 0.08f, 0.96f, 1f), new Color(0.22f, 0.04f, 0.52f, 1f), new Color(0.86f, 0.62f, 1.00f, 1f), new Color(0.62f, 0.06f, 1.00f, 1f) * 1.45f);
        }

        if (_trimCrystalMaterial != null)
        {
            _trimCrystalMaterial.CopyPropertiesFromMaterial(_accentCrystalMaterial);
        }
    }

    public void Dispose()
    {
        if (_meshes != null)
        {
            for (int i = 0; i < _meshes.Length; i++)
            {
                DestroyAsset(_meshes[i]);
                _meshes[i] = null;
            }
            _meshes = null;
        }

        DestroyAsset(_primaryCrystalMaterial);
        DestroyAsset(_accentCrystalMaterial);
        DestroyAsset(_trimCrystalMaterial);
        DestroyAsset(_corruptedCrystalMaterial);
        DestroyAsset(_innerCoreMaterial);
        DestroyAsset(_flightTrailMaterial);

        _primaryCrystalMaterial = null;
        _accentCrystalMaterial = null;
        _trimCrystalMaterial = null;
        _corruptedCrystalMaterial = null;
        _innerCoreMaterial = null;
        _flightTrailMaterial = null;
        _isInitialized = false;
    }

    private void PopulateBodyMeshesForArchetype(WardenModelArchetype archetype)
    {
        if (archetype == WardenModelArchetype.SwordArray)
        {
            WardenSwordMeshFactory.PopulateSwordArrayMeshes(_meshes);
            return;
        }
        if (archetype == WardenModelArchetype.JadeGolem)
        {
            WardenGuardianMeshFactory.PopulateGuardianBodyMeshes(_meshes);
            return;
        }
        WardenBodyMeshFactory.PopulateBodyMeshes(_meshes);
    }

    private void DestroyBodyMeshes()
    {
        if (_meshes == null) { return; }
        for (int i = 0; i <= 15; i++) { DestroyAsset(_meshes[i]); _meshes[i] = null; }
        for (int i = 33; i < _meshes.Length; i++) { DestroyAsset(_meshes[i]); _meshes[i] = null; }
    }

    private void BuildMaterials()
    {
        _legacyCrystalShader = Shader.Find("BossRush/WardenCrystalFacet");
        if (_legacyCrystalShader == null)
        {
            _legacyCrystalShader = Shader.Find("Universal Render Pipeline/Lit");
        }

        _jadeMaterialShader = Shader.Find("BossRush/WardenJadeMaterial");
        if (_jadeMaterialShader == null)
        {
            _jadeMaterialShader = _legacyCrystalShader;
        }

        _primaryCrystalMaterial = new Material(_jadeMaterialShader);
        _primaryCrystalMaterial.name = "Warden_CrystalPrimaryMat";
        _primaryCrystalMaterial.renderQueue = 3000;

        _accentCrystalMaterial = new Material(_jadeMaterialShader);
        _accentCrystalMaterial.name = "Warden_CrystalAccentMat";
        _accentCrystalMaterial.renderQueue = 3000;

        _trimCrystalMaterial = new Material(_jadeMaterialShader);
        _trimCrystalMaterial.name = "Warden_CrystalTrimMat";
        _trimCrystalMaterial.renderQueue = 3000;

        _corruptedCrystalMaterial = new Material(_jadeMaterialShader);
        _corruptedCrystalMaterial.name = "Warden_CorruptedCyanMat";
        _corruptedCrystalMaterial.renderQueue = 3000;

        // Inner Prism Core stays strictly OPAQUE (queue 2010) so it draws BEFORE the translucent outer shell!
        Shader coreShader = Shader.Find("Universal Render Pipeline/Lit");
        if (coreShader == null)
        {
            coreShader = Shader.Find("Standard");
        }

        _innerCoreMaterial = new Material(coreShader);
        _innerCoreMaterial.name = "Warden_InnerCoreMat";
        _innerCoreMaterial.EnableKeyword("_EMISSION");
        _innerCoreMaterial.renderQueue = 2010;

        Shader trailShader = Shader.Find("Sprites/Default");
        if (trailShader == null)
        {
            trailShader = Shader.Find("Universal Render Pipeline/Unlit");
        }

        _flightTrailMaterial = new Material(trailShader);
        _flightTrailMaterial.name = "Warden_FlightTrailMat";
        if (_flightTrailMaterial.HasProperty(BaseColorId) == true)
        {
            _flightTrailMaterial.SetColor(BaseColorId, new Color(0.58f, 0.98f, 1.00f, 0.85f));
        }

        if (_flightTrailMaterial.HasProperty(ColorId) == true)
        {
            _flightTrailMaterial.SetColor(ColorId, new Color(0.58f, 0.98f, 1.00f, 0.85f));
        }

        _activePreset = WardenMaterialPresetId.StylizedMatCapJade;
        ApplyMaterialPreset(_activePreset, false, 0.60f);
    }

    private void AssignShaderIfNeeded(Material mat, Shader targetShader)
    {
        if (mat == null || targetShader == null) { return; }
        if (mat.shader != targetShader)
        {
            mat.shader = targetShader;
            mat.renderQueue = 3000;
        }
    }

    private void SetVectorIfPresent(Material mat, int propId, Vector4 value)
    {
        if (mat != null && mat.HasProperty(propId) == true)
        {
            mat.SetVector(propId, value);
        }
    }

    private void ApplyFacetMaterial(Material mat, Color baseCol, Color shadowCol, Color rimCol, Color emissionCol)
    {
        if (mat == null) { return; }

        if (mat.HasProperty(BaseColorId) == true) { mat.SetColor(BaseColorId, baseCol); }
        if (mat.HasProperty(ShadowColorId) == true) { mat.SetColor(ShadowColorId, shadowCol); }
        if (mat.HasProperty(RimColorId) == true) { mat.SetColor(RimColorId, rimCol); }
        if (mat.HasProperty(EmissionColorId) == true) { mat.SetColor(EmissionColorId, emissionCol); }
        if (mat.HasProperty(ColorId) == true) { mat.SetColor(ColorId, baseCol); }
    }

    private void ApplyFractureDetail(Material mat, Color fractureCol, Color prismCol, float fractureStrength, float edgeStrength)
    {
        if (mat == null) { return; }

        if (mat.HasProperty(FractureColorId) == true) { mat.SetColor(FractureColorId, fractureCol); }
        if (mat.HasProperty(PrismColorId) == true) { mat.SetColor(PrismColorId, prismCol); }
        if (mat.HasProperty(FractureStrengthId) == true) { mat.SetFloat(FractureStrengthId, fractureStrength); }
        if (mat.HasProperty(EdgeStrengthId) == true) { mat.SetFloat(EdgeStrengthId, edgeStrength); }
    }

    private void ApplyBreathSettings(Material mat, Color breathCol, float speed, float depth)
    {
        if (mat == null) { return; }

        if (mat.HasProperty(CoreBreathColorId) == true) { mat.SetColor(CoreBreathColorId, breathCol); }
        if (mat.HasProperty(BreathSpeedId) == true) { mat.SetFloat(BreathSpeedId, speed); }
        if (mat.HasProperty(BreathDepthId) == true) { mat.SetFloat(BreathDepthId, depth); }
    }

    private void DestroyAsset(Object asset)
    {
        if (asset == null) { return; }
        if (Application.isPlaying == true) { Object.Destroy(asset); }
        else { Object.DestroyImmediate(asset); }
    }
}
