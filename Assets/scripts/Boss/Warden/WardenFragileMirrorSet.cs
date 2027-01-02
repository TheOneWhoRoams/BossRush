using UnityEngine;

public class WardenFragileMirrorSet
{
    public const int FragileMirrorCount = 6;

    private const float SlabWidth = 2.85f;
    private const float SlabHeight = 4.10f;
    private const float SlabDepth = 0.18f;

    private Transform _root;
    private WardenMirrorVisuals _sharedVisuals;
    private WardenLaserWebSolver _solver;
    private Mesh _slabMesh;
    private Mesh _frameMesh;
    private Material _glassMat;
    private Material _frameMat;

    private Transform[] _roots;
    private Vector3[] _positions;
    private Quaternion[] _rotations;
    private int _activeCount;
    private float _arenaFloorY;
    private Vector2 _plazaCenterXZ;
    private float _plazaRadius;
    private bool _isInitialized;

    private readonly Vector3[] _fragilePosScratch = new Vector3[FragileMirrorCount];

    public bool IsActive { get { return _activeCount > 0; } }
    public int ActiveCount { get { return _activeCount; } }

    public void Initialize(
        Transform ownerRoot,
        WardenMirrorVisuals sharedVisuals,
        float arenaFloorY,
        Vector2 plazaCenterXZ,
        float plazaRadius)
    {
        if (_isInitialized == true) { return; }

        _sharedVisuals = sharedVisuals;
        _solver = new WardenLaserWebSolver();
        _arenaFloorY = arenaFloorY;
        _plazaCenterXZ = plazaCenterXZ;
        _plazaRadius = Mathf.Max(8.0f, plazaRadius);

        GameObject rootObj = new GameObject("WardenFragileMirrors");
        _root = rootObj.transform;

        _slabMesh = WardenMeshMath.BuildBeveledSlab("FragileMirror_Slab", SlabWidth, SlabHeight, SlabDepth, 0.06f);
        _frameMesh = WardenMeshMath.BuildBeveledSlab("FragileMirror_Frame", SlabWidth + 0.24f, SlabHeight + 0.24f, SlabDepth * 0.55f, 0.05f);

        _glassMat = CreateMat("FragileMirror_GlassMat", new Color(0.70f, 0.98f, 1.00f, 0.52f), 14);
        _frameMat = CreateMat("FragileMirror_FrameMat", new Color(0.86f, 0.96f, 1.00f, 0.88f), 12);

        _roots = new Transform[FragileMirrorCount];
        _positions = new Vector3[FragileMirrorCount];
        _rotations = new Quaternion[FragileMirrorCount];

        for (int i = 0; i < FragileMirrorCount; i++)
        {
            GameObject slotObj = new GameObject("FragileMirror_" + i.ToString("00"));
            slotObj.transform.SetParent(_root, false);

            CreateMeshChild("Frame", slotObj.transform, _frameMesh, _frameMat, new Vector3(0f, SlabHeight * 0.5f, -0.02f));
            CreateMeshChild("Glass", slotObj.transform, _slabMesh, _glassMat, new Vector3(0f, SlabHeight * 0.5f, 0.01f));

            slotObj.SetActive(false);
            _roots[i] = slotObj.transform;
        }

        _isInitialized = true;
    }

    public void SetPlazaCenter(Vector2 plazaCenterXZ)
    {
        _plazaCenterXZ = plazaCenterXZ;
    }

    public int BuildCombinedSafeStarWeb(
        Vector3 bossPos,
        Vector3 playerPos,
        float beamHeightY,
        float beamHitRadius,
        Vector3[] persistentMirrors,
        int persistentCount,
        Vector3[] outPoints,
        out Vector3 guaranteedSafePos)
    {
        Vector3 plazaCenter = new Vector3(_plazaCenterXZ.x, _arenaFloorY, _plazaCenterXZ.y);
        guaranteedSafePos = plazaCenter;
        if (_isInitialized == false || _solver == null || outPoints == null) { return 0; }

        float rimRadius = Mathf.Clamp(_plazaRadius - 2.6f, 12.0f, 16.0f);
        int fragileToActivate;
        int pointCount = _solver.SolveCombinedWeb(
            bossPos,
            playerPos,
            plazaCenter,
            rimRadius,
            beamHeightY,
            beamHitRadius,
            persistentMirrors,
            persistentCount,
            _fragilePosScratch,
            out fragileToActivate,
            outPoints,
            out guaranteedSafePos
        );

        ActivateFragileMirrors(_fragilePosScratch, fragileToActivate, plazaCenter);
        return pointCount;
    }

    public void SetRevealProgress(float progress01)
    {
        if (_isInitialized == false || _activeCount <= 0) { return; }

        float p = Mathf.Clamp01(progress01);
        float denom = Mathf.Max(0.15f, 1f - (_activeCount * 0.08f));
        for (int i = 0; i < _activeCount; i++)
        {
            float stagger = i * 0.08f;
            float localT = Mathf.Clamp01((p - stagger) / denom);
            float ease = 1f - ((1f - localT) * (1f - localT));
            float scaleY = Mathf.Lerp(0.05f, 1.0f, ease);
            float scaleXZ = Mathf.Lerp(0.45f, 1.0f, ease);
            _roots[i].localScale = new Vector3(scaleXZ, scaleY, scaleXZ);
        }
    }

    public void ShatterAll()
    {
        if (_isInitialized == false || _activeCount <= 0) { return; }

        for (int i = 0; i < _activeCount; i++)
        {
            if (_sharedVisuals != null)
            {
                _sharedVisuals.TriggerShatterBurst(_positions[i], _rotations[i]);
            }

            if (_roots[i] != null)
            {
                _roots[i].gameObject.SetActive(false);
            }
        }

        _activeCount = 0;
    }

    public void ClearImmediate()
    {
        if (_roots != null)
        {
            for (int i = 0; i < _roots.Length; i++)
            {
                if (_roots[i] != null) { _roots[i].gameObject.SetActive(false); }
            }
        }

        _activeCount = 0;
    }

    public void Dispose()
    {
        ClearImmediate();
        DestroyAsset(_slabMesh);
        DestroyAsset(_frameMesh);
        DestroyAsset(_glassMat);
        DestroyAsset(_frameMat);
        if (_root != null) { DestroyAsset(_root.gameObject); }

        _slabMesh = null;
        _frameMesh = null;
        _glassMat = null;
        _frameMat = null;
        _root = null;
        _roots = null;
        _solver = null;
        _isInitialized = false;
    }

    private void ActivateFragileMirrors(Vector3[] positions, int count, Vector3 plazaCenter)
    {
        ClearImmediate();

        int clamped = Mathf.Clamp(count, 0, FragileMirrorCount);
        for (int i = 0; i < clamped; i++)
        {
            Vector3 pos = positions[i];
            Vector3 inward = plazaCenter - pos;
            inward.y = 0f;
            if (inward.sqrMagnitude < 0.001f) { inward = Vector3.forward; }
            Quaternion rot = Quaternion.LookRotation(inward.normalized, Vector3.up);

            _positions[i] = pos;
            _rotations[i] = rot;
            _roots[i].position = pos;
            _roots[i].rotation = rot;
            _roots[i].localScale = new Vector3(0.45f, 0.05f, 0.45f);
            _roots[i].gameObject.SetActive(true);
        }

        _activeCount = clamped;
    }

    private static Material CreateMat(string matName, Color col, int queueOffset)
    {
        Material mat = new Material(BossVfxMaterialUtility.FindUnlitShader(true));
        mat.name = matName;
        BossVfxMaterialUtility.ConfigureAlphaBlendedUnlit(mat, true, queueOffset);
        BossVfxMaterialUtility.SetPrimaryColor(mat, col);
        return mat;
    }

    private static void CreateMeshChild(string name, Transform parent, Mesh mesh, Material mat, Vector3 localPos)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent, false);
        obj.transform.localPosition = localPos;
        obj.AddComponent<MeshFilter>().sharedMesh = mesh;
        MeshRenderer mr = obj.AddComponent<MeshRenderer>();
        mr.sharedMaterial = mat;
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        mr.receiveShadows = false;
    }

    private static void DestroyAsset(Object asset)
    {
        if (asset == null) { return; }
        if (Application.isPlaying == true) { Object.Destroy(asset); }
        else { Object.DestroyImmediate(asset); }
    }
}
