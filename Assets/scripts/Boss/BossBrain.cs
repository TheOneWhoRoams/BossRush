using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public class BossBrain : MonoBehaviour
{
    private const int MinOverlapBufferSize = 4;
    private const int RingSegmentCount = 36;
    private const float RingInnerRadius = 0.84f;
    private const float RingOuterRadius = 1.0f;
    private const float RingBaseHeight = 0.45f;

    [Header("References")]
    [SerializeField] private Transform bossOrigin;
    [SerializeField] private Resources bossResources;
    [SerializeField] private Transform playerTransform;
    [SerializeField] private PlayerStateMachine playerStateMachine;
    [SerializeField] private GameObject telegraphVisualRoot;
    [SerializeField] private Material shockwaveMaterial;
    [SerializeField] private BossTreeVisualController treeVisuals;

    [Header("Combat Settings")]
    [SerializeField] private LayerMask damageableLayers = ~0;
    [SerializeField] private int overlapBufferSize = 16;
    [SerializeField] private float shockwaveGroundOffsetY = 0.12f;
    [SerializeField] private float phase2HealthRatio = 0.5f;
    [SerializeField] private bool startEncounterOnStart = true;

    [Header("Default Blueprint")]
    [SerializeField] private BossBlueprintData defaultBlueprint = BossBlueprintData.CreateDefaultVerticalSlice();

    private BossRuleCompiler _compiler;
    private BossContext _context;
    private List<ConditionalCommand> _compiledRules;
    private BossBlueprintData _activeBlueprint;

    private Coroutine _activeCommandCoroutine;
    private IBossCommand _activeCommand;
    private bool _isEncounterActive;
    private bool _isExecutingCommand;
    private bool _isStaggered;
    private bool _isPhase2;
    private bool _isInitialized;

    private GameObject _shockwaveRingObject;
    private Mesh _shockwaveRingMesh;

    public bool IsEncounterActive
    {
        get { return _isEncounterActive; }
    }

    public bool IsExecutingCommand
    {
        get { return _isExecutingCommand; }
    }

    public bool IsStaggered
    {
        get { return _isStaggered; }
    }

    public bool IsPhase2
    {
        get { return _isPhase2; }
    }

    public BossBlueprintData ActiveBlueprint
    {
        get { return _activeBlueprint; }
    }

    private void Awake()
    {
        InitializeBrain();
        LoadInitialBlueprint();
    }

    private void OnEnable()
    {
        if (bossResources != null)
        {
            bossResources.OnDied += HandleBossDied;
            bossResources.OnPoiseBroken += HandleBossPoiseBroken;
            bossResources.OnHealthChanged += HandleBossHealthChanged;
        }

        if (treeVisuals != null)
        {
            treeVisuals.OnStaggerRecovered += HandleStaggerRecovered;
        }
    }

    private void OnDisable()
    {
        if (bossResources != null)
        {
            bossResources.OnDied -= HandleBossDied;
            bossResources.OnPoiseBroken -= HandleBossPoiseBroken;
            bossResources.OnHealthChanged -= HandleBossHealthChanged;
        }

        if (treeVisuals != null)
        {
            treeVisuals.OnStaggerRecovered -= HandleStaggerRecovered;
        }

        StopAndReset();
    }

    private void Start()
    {
        if (startEncounterOnStart == true)
        {
            StartEncounter();
        }
    }

    private void Update()
    {
        if (CanEvaluateRules() == false)
        {
            return;
        }

        EvaluateRules();
    }

    private void OnDestroy()
    {
        if (_shockwaveRingMesh != null)
        {
            Destroy(_shockwaveRingMesh);
            _shockwaveRingMesh = null;
        }

        if (_shockwaveRingObject != null)
        {
            Destroy(_shockwaveRingObject);
            _shockwaveRingObject = null;
        }
    }

    public void StartEncounter()
    {
        InitializeBrain();

        if (bossResources != null && bossResources.IsDead() == true)
        {
            return;
        }

        _isEncounterActive = true;
    }

    public void StopAndReset()
    {
        _isEncounterActive = false;
        _isStaggered = false;
        _isPhase2 = false;

        CancelActiveCommand();

        if (_context != null)
        {
            _context.SetPhase2(false);
        }

        if (treeVisuals != null)
        {
            treeVisuals.SetPhase2(false);
            treeVisuals.SetCoreExposed(false);
        }

        ResetAllCooldowns();
    }

    private void CancelActiveCommand()
    {
        if (_activeCommandCoroutine != null)
        {
            StopCoroutine(_activeCommandCoroutine);
            _activeCommandCoroutine = null;
        }

        if (_activeCommand != null && _context != null)
        {
            _activeCommand.Cleanup(_context);
        }

        _activeCommand = null;
        _isExecutingCommand = false;

        if (_context != null)
        {
            _context.SetTelegraphVisualEnabled(false);
            _context.SetShockwaveVisualEnabled(false);
        }
    }

    public void LoadBlueprint(BossBlueprintData blueprint)
    {
        InitializeBrain();
        StopAndReset();

        _activeBlueprint = blueprint;
        _compiledRules = _compiler.Compile(blueprint);
    }

    private void InitializeBrain()
    {
        if (_isInitialized == true)
        {
            return;
        }

        ResolveFallbackReferences();

        _compiler = new BossRuleCompiler();
        _compiledRules = new List<ConditionalCommand>();

        Renderer[] telegraphRenderers = CollectTelegraphRenderers();
        MeshRenderer shockwaveRenderer = BuildProceduralShockwaveVisual(telegraphRenderers);

        int safeBufferSize = overlapBufferSize;
        if (safeBufferSize < MinOverlapBufferSize)
        {
            safeBufferSize = MinOverlapBufferSize;
        }

        Collider[] overlapBuffer = new Collider[safeBufferSize];
        List<IDamageable> hitTargetsBuffer = new List<IDamageable>(safeBufferSize);

        float groundY = transform.position.y + shockwaveGroundOffsetY;

        Transform shockwaveTransform = null;
        if (_shockwaveRingObject != null)
        {
            shockwaveTransform = _shockwaveRingObject.transform;
        }

        _context = new BossContext(
            bossOrigin,
            transform,
            bossResources,
            playerTransform,
            playerStateMachine,
            overlapBuffer,
            hitTargetsBuffer,
            damageableLayers,
            telegraphRenderers,
            shockwaveTransform,
            shockwaveRenderer,
            groundY,
            treeVisuals
        );

        _context.SetTelegraphVisualEnabled(false);
        _context.SetShockwaveVisualEnabled(false);

        _isInitialized = true;
    }

    private void LoadInitialBlueprint()
    {
        BossSession activeSession = BossSession.Instance;
        if (activeSession != null && activeSession.HasCustomBlueprint == true)
        {
            LoadBlueprint(activeSession.ActiveBlueprint);
            return;
        }

        bool hasValidDefault = false;
        if (defaultBlueprint != null && defaultBlueprint.rules != null)
        {
            if (defaultBlueprint.rules.Count > 0)
            {
                hasValidDefault = true;
            }
        }

        if (hasValidDefault == true)
        {
            LoadBlueprint(defaultBlueprint);
        }
        else
        {
            BossBlueprintData fallbackBlueprint = BossBlueprintData.CreateDefaultVerticalSlice();
            LoadBlueprint(fallbackBlueprint);
        }
    }

    private void ResolveFallbackReferences()
    {
        if (bossOrigin == null)
        {
            bossOrigin = transform;
        }

        if (bossResources == null)
        {
            bossResources = GetComponentInChildren<Resources>();
        }

        if (treeVisuals == null)
        {
            treeVisuals = GetComponent<BossTreeVisualController>();
        }

        if (playerTransform == null && playerStateMachine != null)
        {
            playerTransform = playerStateMachine.transform;
        }

        if (playerStateMachine == null && playerTransform != null)
        {
            playerStateMachine = playerTransform.GetComponent<PlayerStateMachine>();
        }
    }

    private Renderer[] CollectTelegraphRenderers()
    {
        if (telegraphVisualRoot == null)
        {
            return new Renderer[0];
        }

        return telegraphVisualRoot.GetComponentsInChildren<Renderer>(true);
    }

    private MeshRenderer BuildProceduralShockwaveVisual(Renderer[] telegraphRenderers)
    {
        _shockwaveRingObject = new GameObject(gameObject.name + "_ShockwaveRing");
        _shockwaveRingObject.transform.SetParent(transform, true);

        MeshFilter meshFilter = _shockwaveRingObject.AddComponent<MeshFilter>();
        MeshRenderer meshRenderer = _shockwaveRingObject.AddComponent<MeshRenderer>();

        _shockwaveRingMesh = CreateShockwaveRingMesh(RingSegmentCount, RingInnerRadius, RingOuterRadius, RingBaseHeight);
        meshFilter.sharedMesh = _shockwaveRingMesh;

        Material resolvedMaterial = ResolveShockwaveMaterial(telegraphRenderers);
        if (resolvedMaterial != null)
        {
            meshRenderer.sharedMaterial = resolvedMaterial;
        }

        meshRenderer.shadowCastingMode = ShadowCastingMode.Off;
        meshRenderer.receiveShadows = false;
        meshRenderer.enabled = false;

        return meshRenderer;
    }

    private Material ResolveShockwaveMaterial(Renderer[] telegraphRenderers)
    {
        if (shockwaveMaterial != null)
        {
            return shockwaveMaterial;
        }

        if (telegraphRenderers != null)
        {
            for (int i = 0; i < telegraphRenderers.Length; i++)
            {
                Renderer currentRenderer = telegraphRenderers[i];
                if (currentRenderer != null && currentRenderer.sharedMaterial != null)
                {
                    return currentRenderer.sharedMaterial;
                }
            }
        }

        return null;
    }

    private Mesh CreateShockwaveRingMesh(int segmentCount, float innerRadius, float outerRadius, float height)
    {
        Mesh mesh = new Mesh();
        mesh.name = "ProceduralShockwaveRing";

        int ringVertexCount = segmentCount * 4;
        Vector3[] vertices = new Vector3[ringVertexCount];
        Vector3[] normals = new Vector3[ringVertexCount];
        int[] triangles = new int[segmentCount * 18];

        float angleStep = (Mathf.PI * 2f) / segmentCount;

        for (int i = 0; i < segmentCount; i++)
        {
            float angle = i * angleStep;
            float cosAngle = Mathf.Cos(angle);
            float sinAngle = Mathf.Sin(angle);

            int baseVertex = i * 4;

            // 0: inner bottom, 1: inner top, 2: outer top, 3: outer bottom
            vertices[baseVertex + 0] = new Vector3(cosAngle * innerRadius, 0f, sinAngle * innerRadius);
            vertices[baseVertex + 1] = new Vector3(cosAngle * innerRadius, height, sinAngle * innerRadius);
            vertices[baseVertex + 2] = new Vector3(cosAngle * outerRadius, height, sinAngle * outerRadius);
            vertices[baseVertex + 3] = new Vector3(cosAngle * outerRadius, 0f, sinAngle * outerRadius);

            normals[baseVertex + 0] = new Vector3(-cosAngle, 0f, -sinAngle);
            normals[baseVertex + 1] = Vector3.up;
            normals[baseVertex + 2] = Vector3.up;
            normals[baseVertex + 3] = new Vector3(cosAngle, 0f, sinAngle);

            int nextSegment = i + 1;
            if (nextSegment >= segmentCount)
            {
                nextSegment = 0;
            }

            int nextBaseVertex = nextSegment * 4;
            int triOffset = i * 18;

            // Top face (+Y normal, clockwise when viewed from above)
            triangles[triOffset + 0] = baseVertex + 1;
            triangles[triOffset + 1] = nextBaseVertex + 1;
            triangles[triOffset + 2] = nextBaseVertex + 2;

            triangles[triOffset + 3] = baseVertex + 1;
            triangles[triOffset + 4] = nextBaseVertex + 2;
            triangles[triOffset + 5] = baseVertex + 2;

            // Outer wall (outward radial normal)
            triangles[triOffset + 6] = baseVertex + 2;
            triangles[triOffset + 7] = nextBaseVertex + 2;
            triangles[triOffset + 8] = nextBaseVertex + 3;

            triangles[triOffset + 9] = baseVertex + 2;
            triangles[triOffset + 10] = nextBaseVertex + 3;
            triangles[triOffset + 11] = baseVertex + 3;

            // Inner wall (inward radial normal)
            triangles[triOffset + 12] = baseVertex + 0;
            triangles[triOffset + 13] = nextBaseVertex + 0;
            triangles[triOffset + 14] = nextBaseVertex + 1;

            triangles[triOffset + 15] = baseVertex + 0;
            triangles[triOffset + 16] = nextBaseVertex + 1;
            triangles[triOffset + 17] = baseVertex + 1;
        }

        mesh.vertices = vertices;
        mesh.normals = normals;
        mesh.triangles = triangles;
        mesh.RecalculateBounds();

        return mesh;
    }

    private bool CanEvaluateRules()
    {
        if (_isEncounterActive == false)
        {
            return false;
        }

        if (_isExecutingCommand == true)
        {
            return false;
        }

        if (_isStaggered == true)
        {
            return false;
        }

        if (_compiledRules == null || _compiledRules.Count == 0)
        {
            return false;
        }

        if (bossResources != null && bossResources.IsDead() == true)
        {
            return false;
        }

        if (playerStateMachine != null && playerStateMachine.IsDead == true)
        {
            return false;
        }

        return true;
    }

    private void EvaluateRules()
    {
        float currentTime = Time.time;

        for (int i = 0; i < _compiledRules.Count; i++)
        {
            ConditionalCommand rule = _compiledRules[i];
            if (rule == null)
            {
                continue;
            }

            if (rule.CanExecute(_context, currentTime) == true)
            {
                StartRuleExecution(rule, currentTime);
                return;
            }
        }
    }

    private void StartRuleExecution(ConditionalCommand rule, float triggerTime)
    {
        rule.MarkTriggered(triggerTime);
        _activeCommand = rule.Command;
        _isExecutingCommand = true;
        _activeCommandCoroutine = StartCoroutine(ExecuteCommandRoutine(_activeCommand));
    }

    private IEnumerator ExecuteCommandRoutine(IBossCommand command)
    {
        if (command != null)
        {
            IEnumerator commandRoutine = command.Execute(_context);
            if (commandRoutine != null)
            {
                while (commandRoutine.MoveNext() == true)
                {
                    yield return commandRoutine.Current;
                }
            }
        }

        _activeCommand = null;
        _activeCommandCoroutine = null;
        _isExecutingCommand = false;
    }

    private void ResetAllCooldowns()
    {
        if (_compiledRules == null)
        {
            return;
        }

        for (int i = 0; i < _compiledRules.Count; i++)
        {
            ConditionalCommand rule = _compiledRules[i];
            if (rule != null)
            {
                rule.ResetCooldown();
            }
        }
    }

    private void HandleBossPoiseBroken()
    {
        if (bossResources != null && bossResources.IsDead() == true)
        {
            return;
        }

        if (_isStaggered == true)
        {
            return;
        }

        CancelActiveCommand();
        _isStaggered = true;

        if (treeVisuals != null)
        {
            treeVisuals.TriggerStagger(playerTransform);
        }
        else
        {
            _isStaggered = false;
            if (bossResources != null)
            {
                bossResources.RestorePoise();
            }
        }
    }

    private void HandleStaggerRecovered()
    {
        _isStaggered = false;

        if (bossResources != null && bossResources.IsDead() == false)
        {
            bossResources.RestorePoise();
        }
    }

    private void HandleBossHealthChanged(float currentHealth, float maxHealth)
    {
        if (_isPhase2 == true)
        {
            return;
        }

        if (maxHealth <= 0f || currentHealth <= 0f)
        {
            return;
        }

        float healthRatio = currentHealth / maxHealth;
        if (healthRatio <= phase2HealthRatio)
        {
            _isPhase2 = true;

            if (_context != null)
            {
                _context.SetPhase2(true);
            }

            if (treeVisuals != null)
            {
                treeVisuals.SetPhase2(true);
            }
        }
    }

    private void HandleBossDied()
    {
        StopAndReset();
    }
}
