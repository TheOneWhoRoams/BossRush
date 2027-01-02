using UnityEngine;

public class WardenGateSealVisuals
{
    public Transform SealRoot;
    public Transform OuterRingQuad;
    public Transform InnerRingQuad;
    public Transform TaijiQuad;
    public Transform FrameRingRoot;
    public Light SealLight;

    public Transform[] Blades;
    public TrailRenderer[] BladeTrails;

    public Material OuterRingMat;
    public Material InnerRingMat;
    public Material TaijiMat;
    public Material GoldFrameMat;
    public Material CrimsonBladeMat;
    public Material TrailMat;

    public Mesh FrameBarMesh;
    public Mesh BladeMesh;

    public void Dispose()
    {
        DestroyRuntimeAsset(OuterRingMat);
        DestroyRuntimeAsset(InnerRingMat);
        DestroyRuntimeAsset(TaijiMat);
        DestroyRuntimeAsset(GoldFrameMat);
        DestroyRuntimeAsset(CrimsonBladeMat);
        DestroyRuntimeAsset(TrailMat);
        DestroyRuntimeAsset(FrameBarMesh);
        DestroyRuntimeAsset(BladeMesh);
    }

    public void SetRingColors(Color crimson, Color gold, float glowBoost)
    {
        SetMatColor(OuterRingMat, crimson * glowBoost);
        SetMatColor(InnerRingMat, gold * glowBoost);
        SetMatColor(TaijiMat, Color.Lerp(crimson, gold, 0.45f) * (glowBoost * 1.15f));
    }

    public void SetBladeTrails(bool active)
    {
        if (BladeTrails == null) { return; }
        for (int i = 0; i < BladeTrails.Length; i++)
        {
            if (BladeTrails[i] != null)
            {
                BladeTrails[i].emitting = active;
                if (active == false) { BladeTrails[i].Clear(); }
            }
        }
    }

    public void RotateRuneLayers(float angle)
    {
        Quaternion outerQ = Quaternion.Euler(0f, 0f, angle * 0.7f);
        if (OuterRingQuad != null) { OuterRingQuad.localRotation = outerQ; }
        if (FrameRingRoot != null) { FrameRingRoot.localRotation = outerQ; }
        if (InnerRingQuad != null) { InnerRingQuad.localRotation = Quaternion.Euler(0f, 0f, -angle * 1.35f); }
        if (TaijiQuad != null) { TaijiQuad.localRotation = Quaternion.Euler(0f, 0f, angle * 1.05f); }
    }

    private static void SetMatColor(Material mat, Color col)
    {
        if (mat == null) { return; }
        if (mat.HasProperty("_BaseColor") == true) { mat.SetColor("_BaseColor", col); }
        if (mat.HasProperty("_Color") == true) { mat.SetColor("_Color", col); }
    }

    private static void DestroyRuntimeAsset(Object asset)
    {
        if (asset == null) { return; }
        if (Application.isPlaying == true) { Object.Destroy(asset); }
        else { Object.DestroyImmediate(asset); }
    }
}

public static class WardenGateSealBuilder
{
    public static WardenGateSealVisuals Build(
        Transform host,
        int bladeCount,
        float gateDiameter,
        Texture2D outerTex,
        Texture2D innerTex,
        Texture2D taijiTex,
        Color sealedCrimson,
        Color enragedCrimson,
        Color enragedGold)
    {
        WardenGateSealVisuals v = new WardenGateSealVisuals();

        Transform existing = host.Find("SealRuntimeRoot");
        if (existing != null) { Object.Destroy(existing.gameObject); }

        GameObject rootObj = new GameObject("SealRuntimeRoot");
        rootObj.transform.SetParent(host, false);
        v.SealRoot = rootObj.transform;

        BuildMaterials(v, outerTex, innerTex, taijiTex);
        BuildRunePlanes(v, gateDiameter);
        BuildOctagonalFrame(v, gateDiameter);
        BuildTalismanBlades(v, host, bladeCount, enragedCrimson, enragedGold);
        BuildSealLight(v, sealedCrimson);
        return v;
    }

    private static void BuildMaterials(WardenGateSealVisuals v, Texture2D outerTex, Texture2D innerTex, Texture2D taijiTex)
    {
        Shader unlit = Shader.Find("Universal Render Pipeline/Unlit");
        if (unlit == null) { unlit = Shader.Find("Sprites/Default"); }

        v.OuterRingMat = CreateSealPlaneMaterial(unlit, outerTex, "Seal_OuterBaguaMat");
        v.InnerRingMat = CreateSealPlaneMaterial(unlit, innerTex, "Seal_InnerFuluMat");
        v.TaijiMat = CreateSealPlaneMaterial(unlit, taijiTex, "Seal_TaijiCoreMat");

        Shader lit = Shader.Find("Universal Render Pipeline/Lit");
        if (lit == null) { lit = unlit; }

        v.GoldFrameMat = new Material(lit);
        v.GoldFrameMat.name = "Seal_ImperialGoldFrameMat";
        v.GoldFrameMat.SetColor("_BaseColor", new Color(0.88f, 0.70f, 0.30f, 1f));
        v.GoldFrameMat.SetFloat("_Metallic", 0.78f);
        v.GoldFrameMat.SetFloat("_Smoothness", 0.72f);

        v.CrimsonBladeMat = new Material(lit);
        v.CrimsonBladeMat.name = "Seal_CinnabarBladeMat";
        v.CrimsonBladeMat.SetColor("_BaseColor", new Color(0.92f, 0.14f, 0.08f, 1f));
        v.CrimsonBladeMat.EnableKeyword("_EMISSION");
        v.CrimsonBladeMat.SetColor("_EmissionColor", new Color(1.00f, 0.24f, 0.08f, 1f) * 1.55f);

        v.TrailMat = new Material(Shader.Find("Sprites/Default"));
        v.TrailMat.name = "Seal_AbsorbTrailMat";
    }

    private static Material CreateSealPlaneMaterial(Shader shader, Texture2D tex, string matName)
    {
        Material mat = new Material(shader);
        mat.name = matName;
        if (tex != null)
        {
            if (mat.HasProperty("_BaseMap") == true) { mat.SetTexture("_BaseMap", tex); }
            if (mat.HasProperty("_MainTex") == true) { mat.SetTexture("_MainTex", tex); }
        }

        mat.SetFloat("_Surface", 1f);
        mat.SetFloat("_Blend", 0f);
        mat.SetFloat("_Cull", 0f);
        mat.SetFloat("_ZWrite", 0f);
        mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        mat.renderQueue = 3050;
        return mat;
    }

    private static void BuildRunePlanes(WardenGateSealVisuals v, float diameter)
    {
        v.OuterRingQuad = CreateSealQuad(v.SealRoot, "OuterBaguaRing", v.OuterRingMat, diameter, 0.00f);
        v.InnerRingQuad = CreateSealQuad(v.SealRoot, "InnerFuluRing", v.InnerRingMat, diameter * 0.68f, 0.18f);
        v.TaijiQuad = CreateSealQuad(v.SealRoot, "TaijiCoreDisc", v.TaijiMat, diameter * 0.26f, 0.34f);
    }

    private static Transform CreateSealQuad(Transform parent, string name, Material mat, float size, float zOffset)
    {
        GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
        quad.name = name;
        Collider col = quad.GetComponent<Collider>();
        if (col != null) { Object.Destroy(col); }

        quad.transform.SetParent(parent, false);
        quad.transform.localPosition = new Vector3(0f, 0f, zOffset);
        quad.transform.localScale = new Vector3(size, size, 1f);

        MeshRenderer mr = quad.GetComponent<MeshRenderer>();
        mr.sharedMaterial = mat;
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        mr.receiveShadows = false;
        return quad.transform;
    }

    private static void BuildOctagonalFrame(WardenGateSealVisuals v, float diameter)
    {
        GameObject frameObj = new GameObject("OctagonalGoldFrame");
        frameObj.transform.SetParent(v.SealRoot, false);
        v.FrameRingRoot = frameObj.transform;

        // Match outer Bagua octagon radius (0.92 * half-diameter = 0.46 * diameter) so corners stay 100% flush!
        float radius = diameter * 0.462f;
        float edgeLen = 2f * radius * Mathf.Tan(Mathf.PI / 8f);
        v.FrameBarMesh = WardenMeshMath.BuildBeveledSlab("Seal_OctagonBar", edgeLen + 0.14f, 0.24f, 0.28f, 0.05f);

        for (int i = 0; i < 8; i++)
        {
            float deg = i * 45f;
            float rad = deg * Mathf.Deg2Rad;
            GameObject bar = new GameObject("FrameBar_" + i.ToString());
            bar.transform.SetParent(v.FrameRingRoot, false);
            bar.transform.localPosition = new Vector3(Mathf.Sin(rad) * radius, Mathf.Cos(rad) * radius, -0.08f);
            bar.transform.localRotation = Quaternion.Euler(0f, 0f, -deg);

            MeshFilter mf = bar.AddComponent<MeshFilter>();
            mf.sharedMesh = v.FrameBarMesh;
            MeshRenderer mr = bar.AddComponent<MeshRenderer>();
            mr.sharedMaterial = v.GoldFrameMat;
        }
    }

    private static void BuildTalismanBlades(WardenGateSealVisuals v, Transform host, int bladeCount, Color enragedCrimson, Color enragedGold)
    {
        v.BladeMesh = WardenMeshMath.BuildTaperedSpike("Seal_TalismanBlade", 0.24f, 0.14f, 1.55f, 0.0f);
        v.Blades = new Transform[bladeCount];
        v.BladeTrails = new TrailRenderer[bladeCount];

        for (int i = 0; i < bladeCount; i++)
        {
            GameObject bladeObj = new GameObject("SealTalismanBlade_" + i.ToString());
            bladeObj.transform.SetParent(host, false);

            MeshFilter mf = bladeObj.AddComponent<MeshFilter>();
            mf.sharedMesh = v.BladeMesh;
            MeshRenderer mr = bladeObj.AddComponent<MeshRenderer>();
            mr.sharedMaterial = v.CrimsonBladeMat;

            TrailRenderer tr = bladeObj.AddComponent<TrailRenderer>();
            tr.sharedMaterial = v.TrailMat;
            tr.time = 0.28f;
            tr.startWidth = 0.34f;
            tr.endWidth = 0.02f;
            tr.emitting = false;
            Gradient grad = new Gradient();
            grad.SetKeys(
                new GradientColorKey[] { new GradientColorKey(enragedGold, 0f), new GradientColorKey(enragedCrimson, 0.5f), new GradientColorKey(new Color(0.55f, 0.04f, 0.02f), 1f) },
                new GradientAlphaKey[] { new GradientAlphaKey(0.95f, 0f), new GradientAlphaKey(0.60f, 0.55f), new GradientAlphaKey(0f, 1f) }
            );
            tr.colorGradient = grad;

            v.Blades[i] = bladeObj.transform;
            v.BladeTrails[i] = tr;
        }
    }

    private static void BuildSealLight(WardenGateSealVisuals v, Color sealedCrimson)
    {
        GameObject lightObj = new GameObject("SealCrimsonLight");
        lightObj.transform.SetParent(v.SealRoot, false);
        lightObj.transform.localPosition = new Vector3(0f, 0f, 0.65f);
        v.SealLight = lightObj.AddComponent<Light>();
        v.SealLight.type = LightType.Point;
        v.SealLight.color = sealedCrimson;
        v.SealLight.range = 14f;
        v.SealLight.intensity = 4.6f;
    }
}
