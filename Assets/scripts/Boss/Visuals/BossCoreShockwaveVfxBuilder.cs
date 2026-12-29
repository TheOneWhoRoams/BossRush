using UnityEngine;
using UnityEngine.Rendering;

public static class BossCoreShockwaveVfxBuilder
{
    private const int ParticleTextureSize = 64;
    private const int RingSegmentCount = 40;

    public static ParticleSystem BuildParticleSystem(
        Transform rootParent,
        out Material particleMaterial,
        out Texture2D particleTexture)
    {
        GameObject psObj = new GameObject("CoreBurstParticles");
        psObj.transform.SetParent(rootParent, false);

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

        particleTexture = CreateShardParticleTexture(ParticleTextureSize);
        particleMaterial = CreateParticleMaterial(particleTexture);

        ParticleSystemRenderer psRenderer = psObj.GetComponent<ParticleSystemRenderer>();
        if (psRenderer != null)
        {
            psRenderer.renderMode = ParticleSystemRenderMode.Stretch;
            psRenderer.velocityScale = 0.055f;
            psRenderer.lengthScale = 2.4f;
            psRenderer.shadowCastingMode = ShadowCastingMode.Off;
            psRenderer.receiveShadows = false;
            if (particleMaterial != null)
            {
                psRenderer.sharedMaterial = particleMaterial;
            }
        }

        return ps;
    }

    public static void BuildExpandingWaveDome(
        Transform rootParent,
        out GameObject domeObject,
        out MeshRenderer domeRenderer,
        out Material domeMaterial)
    {
        domeMaterial = CreateTransparentUnlitMaterial("CoreShockwaveDomeMat");
        Transform domeTransform = BossVfxMaterialUtility.CreateVfxPrimitive("CoreShockwaveDome", PrimitiveType.Sphere, rootParent, domeMaterial);
        domeObject = domeTransform.gameObject;
        domeRenderer = domeObject.GetComponent<MeshRenderer>();
        if (domeRenderer != null)
        {
            domeRenderer.enabled = false;
        }
    }

    public static void BuildExpandingWaveRing(
        Transform rootParent,
        out GameObject ringObject,
        out Mesh ringMesh,
        out MeshRenderer ringRenderer,
        out Material ringMaterial)
    {
        ringObject = new GameObject("CoreShockwaveRing");
        ringObject.transform.SetParent(rootParent, false);

        MeshFilter filter = ringObject.AddComponent<MeshFilter>();
        ringRenderer = ringObject.AddComponent<MeshRenderer>();

        ringMesh = CreateBlastRingMesh(RingSegmentCount, 0.88f, 1.0f, 0.55f);
        filter.sharedMesh = ringMesh;

        ringMaterial = CreateTransparentUnlitMaterial("CoreShockwaveRingMat");
        ringRenderer.sharedMaterial = ringMaterial;
        ringRenderer.shadowCastingMode = ShadowCastingMode.Off;
        ringRenderer.receiveShadows = false;
        ringRenderer.enabled = false;
    }

    private static Texture2D CreateShardParticleTexture(int size)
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
                float diamond = (Mathf.Abs(nx) * 0.85f) + (Mathf.Abs(ny) * 1.15f);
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

    private static Material CreateParticleMaterial(Texture2D shardTex)
    {
        Shader shader = BossVfxMaterialUtility.FindParticleUnlitShader();
        Material mat = new Material(shader);
        mat.name = "CoreShockwaveParticleMat";
        BossVfxMaterialUtility.ConfigureAlphaBlendedUnlit(mat, true, 5);

        if (mat.HasProperty(BossVfxMaterialUtility.PropBaseMap) == true)
        {
            mat.SetTexture(BossVfxMaterialUtility.PropBaseMap, shardTex);
        }
        if (mat.HasProperty(BossVfxMaterialUtility.PropMainTex) == true)
        {
            mat.SetTexture(BossVfxMaterialUtility.PropMainTex, shardTex);
        }

        BossVfxMaterialUtility.SetPrimaryColor(mat, Color.white);
        return mat;
    }

    private static Material CreateTransparentUnlitMaterial(string materialName)
    {
        Shader shader = BossVfxMaterialUtility.FindUnlitShader(false);
        Material mat = new Material(shader);
        mat.name = materialName;
        BossVfxMaterialUtility.ConfigureAlphaBlendedUnlit(mat, true, 5);
        BossVfxMaterialUtility.SetPrimaryColor(mat, new Color(0.25f, 0.85f, 1.0f, 0.45f));
        return mat;
    }

    private static Mesh CreateBlastRingMesh(int segmentCount, float innerRadius, float outerRadius, float halfHeight)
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
}
