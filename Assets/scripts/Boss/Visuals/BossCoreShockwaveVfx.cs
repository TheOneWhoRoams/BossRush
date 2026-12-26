using UnityEngine;
using UnityEngine.Rendering;

public class BossCoreShockwaveVfx
{
    private const int ParticleBurstCount = 96;
    private const int ParticleTextureSize = 64;
    private const float WaveDuration = 0.38f;
    private const float RingDuration = 0.34f;
    private const float RingStartRadius = 0.75f;
    private const float DomeStartRadius = 0.70f;
    private const int RingSegmentCount = 40;

    private GameObject _rootObject;
    private ParticleSystem _burstParticles;
    private Material _particleMaterial;
    private Texture2D _particleTexture;

    private GameObject _waveDomeObject;
    private MeshRenderer _waveDomeRenderer;
    private Material _waveDomeMaterial;

    private GameObject _waveRingObject;
    private Mesh _waveRingMesh;
    private MeshRenderer _waveRingRenderer;
    private Material _waveRingMaterial;

    private bool _isWaveActive;
    private float _waveElapsed;
    private float _waveTargetRadius;
    private Vector3 _waveOrigin;
    private float _arenaFloorY;

    public bool IsWaveActive
    {
        get { return _isWaveActive; }
    }

    public void Initialize(Transform parentTransform, string ownerName)
    {
        Dispose();

        _rootObject = new GameObject(ownerName + "_CoreShockwaveVfx");
        if (parentTransform != null)
        {
            _rootObject.transform.SetParent(parentTransform, true);
        }

        BuildParticleSystem();
        BuildExpandingWaveDome();
        BuildExpandingWaveRing();
    }

    public void TriggerCoreBurst(Vector3 coreWorldPosition, float blastRadius, float arenaFloorY)
    {
        if (_rootObject == null)
        {
            return;
        }

        float safeRadius = blastRadius;
        if (safeRadius < 2.0f)
        {
            safeRadius = 2.0f;
        }

        _waveOrigin = coreWorldPosition;
        _waveTargetRadius = safeRadius;
        _arenaFloorY = arenaFloorY;
        _waveElapsed = 0f;
        _isWaveActive = true;

        if (_burstParticles != null)
        {
            _burstParticles.transform.position = coreWorldPosition;
            ParticleSystem.MainModule main = _burstParticles.main;
            main.startSpeed = new ParticleSystem.MinMaxCurve(safeRadius * 1.95f, safeRadius * 2.65f);
            _burstParticles.Emit(ParticleBurstCount);
        }

        if (_waveDomeRenderer != null)
        {
            _waveDomeObject.transform.position = coreWorldPosition;
            _waveDomeObject.transform.localScale = new Vector3(DomeStartRadius * 2f, DomeStartRadius * 2f, DomeStartRadius * 2f);
            _waveDomeRenderer.enabled = true;
        }

        if (_waveRingRenderer != null)
        {
            _waveRingObject.transform.position = coreWorldPosition;
            _waveRingObject.transform.localScale = new Vector3(RingStartRadius, 1f, RingStartRadius);
            _waveRingRenderer.enabled = true;
        }
    }

    public void Tick(float dt)
    {
        if (_isWaveActive == false)
        {
            return;
        }

        _waveElapsed = _waveElapsed + dt;
        float domeProgress = Mathf.Clamp01(_waveElapsed / WaveDuration);
        float ringProgress = Mathf.Clamp01(_waveElapsed / RingDuration);

        UpdateWaveDome(domeProgress);
        UpdateWaveRing(ringProgress);

        if (_waveElapsed >= WaveDuration)
        {
            _isWaveActive = false;
            if (_waveDomeRenderer != null)
            {
                _waveDomeRenderer.enabled = false;
            }
            if (_waveRingRenderer != null)
            {
                _waveRingRenderer.enabled = false;
            }
        }
    }

    public void ResetImmediate()
    {
        _isWaveActive = false;
        _waveElapsed = 0f;

        if (_waveDomeRenderer != null)
        {
            _waveDomeRenderer.enabled = false;
        }

        if (_waveRingRenderer != null)
        {
            _waveRingRenderer.enabled = false;
        }

        if (_burstParticles != null)
        {
            _burstParticles.Clear(true);
        }
    }

    public void Dispose()
    {
        if (_rootObject != null)
        {
            Object.Destroy(_rootObject);
            _rootObject = null;
        }

        if (_waveRingMesh != null)
        {
            Object.Destroy(_waveRingMesh);
            _waveRingMesh = null;
        }

        DestroyMaterial(ref _particleMaterial);
        DestroyMaterial(ref _waveDomeMaterial);
        DestroyMaterial(ref _waveRingMaterial);

        if (_particleTexture != null)
        {
            Object.Destroy(_particleTexture);
            _particleTexture = null;
        }

        _burstParticles = null;
        _waveDomeObject = null;
        _waveDomeRenderer = null;
        _waveRingObject = null;
        _waveRingRenderer = null;
        _isWaveActive = false;
    }

    private void UpdateWaveDome(float progress)
    {
        if (_waveDomeObject == null || _waveDomeRenderer == null)
        {
            return;
        }

        float inv = 1f - progress;
        float eased = 1f - (inv * inv * inv);
        float radius = Mathf.Lerp(DomeStartRadius, _waveTargetRadius, eased);
        float verticalScale = radius * Mathf.Lerp(1.0f, 0.42f, eased);

        _waveDomeObject.transform.position = _waveOrigin;
        _waveDomeObject.transform.localScale = new Vector3(radius * 2f, verticalScale * 2f, radius * 2f);

        Color domeColor = EvaluateArcaneBlastColor(progress);
        float alpha = Mathf.Lerp(0.36f, 0.0f, progress * progress);
        float boost = Mathf.Lerp(1.85f, 1.15f, progress);
        SetTransparentColor(_waveDomeMaterial, new Color(domeColor.r * boost, domeColor.g * boost, domeColor.b * boost, alpha));
    }

    private void UpdateWaveRing(float progress)
    {
        if (_waveRingObject == null || _waveRingRenderer == null)
        {
            return;
        }

        if (progress >= 1f)
        {
            _waveRingRenderer.enabled = false;
            return;
        }

        float inv = 1f - progress;
        float eased = 1f - (inv * inv * inv);
        float radius = Mathf.Lerp(RingStartRadius, _waveTargetRadius, eased);
        float ringY = Mathf.Lerp(_waveOrigin.y, _arenaFloorY + 1.15f, eased);
        float thicknessY = Mathf.Lerp(1.35f, 0.28f, progress);

        _waveRingObject.transform.position = new Vector3(_waveOrigin.x, ringY, _waveOrigin.z);
        _waveRingObject.transform.localScale = new Vector3(radius, thicknessY, radius);

        Color ringColor = EvaluateArcaneBlastColor(progress);
        float alpha = Mathf.Lerp(0.84f, 0.0f, progress * progress);
        float boost = Mathf.Lerp(2.3f, 1.35f, progress);
        SetTransparentColor(_waveRingMaterial, new Color(ringColor.r * boost, ringColor.g * boost, ringColor.b * boost, alpha));
    }

    private Color EvaluateArcaneBlastColor(float progress)
    {
        Color cyanCore = new Color(0.18f, 0.78f, 1.0f, 1f);
        Color violetMid = new Color(0.56f, 0.16f, 0.92f, 1f);
        Color crimsonEdge = new Color(0.92f, 0.04f, 0.06f, 1f);

        if (progress < 0.45f)
        {
            return Color.Lerp(cyanCore, violetMid, progress / 0.45f);
        }

        return Color.Lerp(violetMid, crimsonEdge, (progress - 0.45f) / 0.55f);
    }

    private void BuildParticleSystem()
    {
        GameObject psObj = new GameObject("CoreBurstParticles");
        psObj.transform.SetParent(_rootObject.transform, false);

        ParticleSystem ps = psObj.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        ParticleSystem.MainModule main = ps.main;
        main.playOnAwake = false;
        main.loop = false;
        main.duration = 0.75f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 140;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.36f, 0.56f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.30f, 0.64f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(30f, 44f);
        main.gravityModifier = 0f;

        ParticleSystem.EmissionModule emission = ps.emission;
        emission.enabled = false;

        ParticleSystem.ShapeModule shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.52f;
        shape.scale = new Vector3(1.0f, 0.28f, 1.0f);

        ParticleSystem.LimitVelocityOverLifetimeModule limitVel = ps.limitVelocityOverLifetime;
        limitVel.enabled = true;
        limitVel.limit = 1.8f;
        limitVel.dampen = 0.22f;

        ParticleSystem.ColorOverLifetimeModule colOverLife = ps.colorOverLifetime;
        colOverLife.enabled = true;
        Gradient grad = new Gradient();
        grad.SetKeys(
            new GradientColorKey[]
            {
                new GradientColorKey(new Color(0.45f, 0.94f, 1.0f), 0.0f),
                new GradientColorKey(new Color(0.58f, 0.20f, 0.96f), 0.42f),
                new GradientColorKey(new Color(0.95f, 0.05f, 0.07f), 0.78f),
                new GradientColorKey(new Color(0.65f, 0.02f, 0.04f), 1.0f)
            },
            new GradientAlphaKey[]
            {
                new GradientAlphaKey(0.95f, 0.0f),
                new GradientAlphaKey(0.92f, 0.55f),
                new GradientAlphaKey(0.0f, 1.0f)
            }
        );
        colOverLife.color = new ParticleSystem.MinMaxGradient(grad);

        ParticleSystem.SizeOverLifetimeModule sizeOverLife = ps.sizeOverLifetime;
        sizeOverLife.enabled = true;
        AnimationCurve sizeCurve = new AnimationCurve();
        sizeCurve.AddKey(0.0f, 0.65f);
        sizeCurve.AddKey(0.18f, 1.15f);
        sizeCurve.AddKey(1.0f, 0.08f);
        sizeOverLife.size = new ParticleSystem.MinMaxCurve(1f, sizeCurve);

        _particleTexture = CreateShardParticleTexture(ParticleTextureSize);
        _particleMaterial = CreateParticleMaterial(_particleTexture);

        ParticleSystemRenderer psRenderer = psObj.GetComponent<ParticleSystemRenderer>();
        if (psRenderer != null)
        {
            psRenderer.renderMode = ParticleSystemRenderMode.Stretch;
            psRenderer.velocityScale = 0.055f;
            psRenderer.lengthScale = 2.4f;
            psRenderer.shadowCastingMode = ShadowCastingMode.Off;
            psRenderer.receiveShadows = false;
            if (_particleMaterial != null)
            {
                psRenderer.sharedMaterial = _particleMaterial;
            }
        }

        _burstParticles = ps;
    }

    private void BuildExpandingWaveDome()
    {
        _waveDomeObject = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        _waveDomeObject.name = "CoreShockwaveDome";
        _waveDomeObject.transform.SetParent(_rootObject.transform, false);

        Collider col = _waveDomeObject.GetComponent<Collider>();
        if (col != null)
        {
            Object.Destroy(col);
        }

        _waveDomeMaterial = CreateTransparentUnlitMaterial("CoreShockwaveDomeMat");
        _waveDomeRenderer = _waveDomeObject.GetComponent<MeshRenderer>();
        if (_waveDomeRenderer != null)
        {
            _waveDomeRenderer.sharedMaterial = _waveDomeMaterial;
            _waveDomeRenderer.shadowCastingMode = ShadowCastingMode.Off;
            _waveDomeRenderer.receiveShadows = false;
            _waveDomeRenderer.enabled = false;
        }
    }

    private void BuildExpandingWaveRing()
    {
        _waveRingObject = new GameObject("CoreShockwaveRing");
        _waveRingObject.transform.SetParent(_rootObject.transform, false);

        MeshFilter filter = _waveRingObject.AddComponent<MeshFilter>();
        _waveRingRenderer = _waveRingObject.AddComponent<MeshRenderer>();

        _waveRingMesh = CreateBlastRingMesh(RingSegmentCount, 0.88f, 1.0f, 0.55f);
        filter.sharedMesh = _waveRingMesh;

        _waveRingMaterial = CreateTransparentUnlitMaterial("CoreShockwaveRingMat");
        _waveRingRenderer.sharedMaterial = _waveRingMaterial;
        _waveRingRenderer.shadowCastingMode = ShadowCastingMode.Off;
        _waveRingRenderer.receiveShadows = false;
        _waveRingRenderer.enabled = false;
    }

    private Texture2D CreateShardParticleTexture(int size)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.name = "CoreShockwaveShardTex";
        tex.wrapMode = TextureWrapMode.Clamp;
        Color32[] pixels = new Color32[size * size];

        float half = size * 0.5f;
        for (int y = 0; y < size; y++)
        {
            float ny = ((y + 0.5f) - half) / half;
            for (int x = 0; x < size; x++)
            {
                float nx = ((x + 0.5f) - half) / half;
                // Crisp glowing diamond-shard profile
                float diamond = Mathf.Abs(nx) * 0.85f + Mathf.Abs(ny) * 1.15f;
                float radial = Mathf.Sqrt((nx * nx) + (ny * ny));
                float shape = Mathf.Min(diamond, radial);
                float alpha = Mathf.Clamp01(1f - shape);
                alpha = alpha * alpha;
                byte aByte = (byte)Mathf.RoundToInt(alpha * 255f);
                pixels[(y * size) + x] = new Color32(255, 255, 255, aByte);
            }
        }

        tex.SetPixels32(pixels);
        tex.Apply(false, true);
        return tex;
    }

    private Material CreateParticleMaterial(Texture2D shardTex)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if (shader == null)
        {
            shader = Shader.Find("Universal Render Pipeline/Unlit");
        }
        if (shader == null)
        {
            shader = Shader.Find("Sprites/Default");
        }

        Material mat = new Material(shader);
        mat.name = "CoreShockwaveParticleMat";
        ConfigureAlphaBlendedUnlit(mat);

        if (mat.HasProperty("_BaseMap") == true)
        {
            mat.SetTexture("_BaseMap", shardTex);
        }
        if (mat.HasProperty("_MainTex") == true)
        {
            mat.SetTexture("_MainTex", shardTex);
        }

        SetTransparentColor(mat, Color.white);
        return mat;
    }

    private Material CreateTransparentUnlitMaterial(string materialName)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
        if (shader == null)
        {
            shader = Shader.Find("Sprites/Default");
        }

        Material mat = new Material(shader);
        mat.name = materialName;
        ConfigureAlphaBlendedUnlit(mat);
        SetTransparentColor(mat, new Color(0.25f, 0.85f, 1.0f, 0.45f));
        return mat;
    }

    private void ConfigureAlphaBlendedUnlit(Material mat)
    {
        if (mat.HasProperty("_Surface") == true)
        {
            mat.SetFloat("_Surface", 1f);
        }
        if (mat.HasProperty("_Blend") == true)
        {
            mat.SetFloat("_Blend", 0f);
        }
        if (mat.HasProperty("_SrcBlend") == true)
        {
            mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        }
        if (mat.HasProperty("_DstBlend") == true)
        {
            mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        }
        if (mat.HasProperty("_ZWrite") == true)
        {
            mat.SetFloat("_ZWrite", 0f);
        }
        if (mat.HasProperty("_Cull") == true)
        {
            mat.SetFloat("_Cull", (float)CullMode.Off);
        }

        mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        mat.renderQueue = (int)RenderQueue.Transparent + 5;
    }

    private void SetTransparentColor(Material mat, Color color)
    {
        if (mat == null)
        {
            return;
        }

        if (mat.HasProperty("_BaseColor") == true)
        {
            mat.SetColor("_BaseColor", color);
        }
        else if (mat.HasProperty("_Color") == true)
        {
            mat.SetColor("_Color", color);
        }
    }

    private Mesh CreateBlastRingMesh(int segmentCount, float innerRadius, float outerRadius, float halfHeight)
    {
        Mesh mesh = new Mesh();
        mesh.name = "ProceduralCoreBlastRing";

        Vector3[] vertices = new Vector3[segmentCount * 4];
        Vector3[] normals = new Vector3[segmentCount * 4];
        int[] triangles = new int[segmentCount * 12];
        float angleStep = (Mathf.PI * 2f) / segmentCount;

        for (int i = 0; i < segmentCount; i++)
        {
            float angle = i * angleStep;
            float cosA = Mathf.Cos(angle);
            float sinA = Mathf.Sin(angle);
            int baseV = i * 4;

            // Slanted energy lip + horizontal disc
            vertices[baseV + 0] = new Vector3(cosA * innerRadius, 0f, sinA * innerRadius);
            vertices[baseV + 1] = new Vector3(cosA * outerRadius, halfHeight, sinA * outerRadius);
            vertices[baseV + 2] = new Vector3(cosA * outerRadius, -halfHeight, sinA * outerRadius);
            vertices[baseV + 3] = new Vector3(cosA * innerRadius, 0f, sinA * innerRadius);

            normals[baseV + 0] = Vector3.up;
            normals[baseV + 1] = new Vector3(cosA, 0.5f, sinA).normalized;
            normals[baseV + 2] = new Vector3(cosA, -0.5f, sinA).normalized;
            normals[baseV + 3] = Vector3.down;

            int nextSeg = i + 1;
            if (nextSeg >= segmentCount)
            {
                nextSeg = 0;
            }
            int nextV = nextSeg * 4;
            int triOffset = i * 12;

            triangles[triOffset + 0] = baseV + 0;
            triangles[triOffset + 1] = nextV + 0;
            triangles[triOffset + 2] = nextV + 1;
            triangles[triOffset + 3] = baseV + 0;
            triangles[triOffset + 4] = nextV + 1;
            triangles[triOffset + 5] = baseV + 1;

            triangles[triOffset + 6] = baseV + 1;
            triangles[triOffset + 7] = nextV + 1;
            triangles[triOffset + 8] = nextV + 2;
            triangles[triOffset + 9] = baseV + 1;
            triangles[triOffset + 10] = nextV + 2;
            triangles[triOffset + 11] = baseV + 2;
        }

        mesh.vertices = vertices;
        mesh.normals = normals;
        mesh.triangles = triangles;
        mesh.RecalculateBounds();
        return mesh;
    }

    private void DestroyMaterial(ref Material mat)
    {
        if (mat != null)
        {
            Object.Destroy(mat);
            mat = null;
        }
    }
}
