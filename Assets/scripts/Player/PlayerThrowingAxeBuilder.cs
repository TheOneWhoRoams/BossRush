using UnityEngine;
using UnityEngine.Rendering;

public struct PlayerThrowingAxeVisualRefs
{
    public GameObject RootObject;
    public Transform SpinPivot;
    public Renderer EdgeRenderer;
    public TrailRenderer Trail;
}

public static class PlayerThrowingAxeBuilder
{
    public static PlayerThrowingAxeVisualRefs BuildHeldAxeVisual(
        Transform parent,
        Transform playerRoot,
        out Material[] ownedFallbackMaterials)
    {
        Material woodMat;
        Material leatherMat;
        Material bronzeMat;
        Material steelMat;
        Material edgeMat;
        ResolveAxeMaterials(playerRoot, out woodMat, out leatherMat, out bronzeMat, out steelMat, out edgeMat, out ownedFallbackMaterials);

        return BuildAxeVisualHierarchy(
            parent,
            "HeldThrowingAxe",
            woodMat,
            leatherMat,
            bronzeMat,
            steelMat,
            edgeMat,
            null,
            false
        );
    }

    public static PlayerThrowingAxeVisualRefs BuildAxeVisualHierarchy(
        Transform parent,
        string rootName,
        Material woodMat,
        Material leatherMat,
        Material bronzeMat,
        Material steelMat,
        Material edgeMat,
        Material trailMat,
        bool addTrail)
    {
        PlayerThrowingAxeVisualRefs refs = new PlayerThrowingAxeVisualRefs();

        GameObject root = new GameObject(rootName);
        if (parent != null)
        {
            root.transform.SetParent(parent, false);
        }
        refs.RootObject = root;

        GameObject spinObj = new GameObject("SpinPivot");
        spinObj.transform.SetParent(root.transform, false);
        spinObj.transform.localScale = new Vector3(1.25f, 1.25f, 1.25f);
        refs.SpinPivot = spinObj.transform;

        // Compact francisca / throwing hatchet centered on its balance point for end-over-end spin
        CreateAxePart(spinObj.transform, "Haft", new Vector3(0f, 0.02f, 0f), Vector3.zero, new Vector3(0.052f, 0.56f, 0.052f), woodMat);
        CreateAxePart(spinObj.transform, "Grip", new Vector3(0f, -0.14f, 0f), Vector3.zero, new Vector3(0.064f, 0.22f, 0.064f), leatherMat);
        CreateAxePart(spinObj.transform, "Pommel", new Vector3(0f, -0.27f, 0f), new Vector3(0f, 45f, 0f), new Vector3(0.072f, 0.055f, 0.072f), bronzeMat);
        CreateAxePart(spinObj.transform, "Collar", new Vector3(0f, 0.19f, 0f), Vector3.zero, new Vector3(0.080f, 0.055f, 0.080f), bronzeMat);
        CreateAxePart(spinObj.transform, "Socket", new Vector3(0f, 0.27f, 0.02f), Vector3.zero, new Vector3(0.078f, 0.14f, 0.13f), steelMat);
        CreateAxePart(spinObj.transform, "Poll", new Vector3(0f, 0.27f, -0.075f), Vector3.zero, new Vector3(0.064f, 0.095f, 0.085f), bronzeMat);
        CreateAxePart(spinObj.transform, "BladeNeck", new Vector3(0f, 0.27f, 0.14f), Vector3.zero, new Vector3(0.048f, 0.17f, 0.17f), steelMat);
        CreateAxePart(spinObj.transform, "BladeBeard", new Vector3(0f, 0.17f, 0.17f), new Vector3(18f, 0f, 0f), new Vector3(0.044f, 0.14f, 0.12f), steelMat);
        refs.EdgeRenderer = CreateAxePart(spinObj.transform, "BladeEdge", new Vector3(0f, 0.24f, 0.235f), Vector3.zero, new Vector3(0.032f, 0.28f, 0.065f), edgeMat);

        if (addTrail == true)
        {
            GameObject trailObj = new GameObject("SpinTrail");
            trailObj.transform.SetParent(spinObj.transform, false);
            trailObj.transform.localPosition = new Vector3(0f, 0.24f, 0.18f);

            TrailRenderer trail = trailObj.AddComponent<TrailRenderer>();
            trail.time = 0.16f;
            trail.minVertexDistance = 0.10f;
            trail.startWidth = 0.26f;
            trail.endWidth = 0.0f;
            trail.shadowCastingMode = ShadowCastingMode.Off;
            trail.receiveShadows = false;
            trail.sharedMaterial = trailMat;
            trail.startColor = new Color(0.92f, 0.96f, 1.0f, 0.78f);
            trail.endColor = new Color(0.72f, 0.84f, 0.98f, 0.0f);
            trail.emitting = false;
            refs.Trail = trail;
        }

        return refs;
    }

    public static void ResolveAxeMaterials(
        Transform playerRoot,
        out Material woodMat,
        out Material leatherMat,
        out Material bronzeMat,
        out Material steelMat,
        out Material edgeMat,
        out Material[] ownedFallbacks)
    {
        woodMat = FindPartMaterial(playerRoot, "AxeWoodHaft");
        leatherMat = FindPartMaterial(playerRoot, "AxeLeatherGrip");
        bronzeMat = FindPartMaterial(playerRoot, "AxePommelCap");
        steelMat = FindPartMaterial(playerRoot, "AxeHeadSocket");
        edgeMat = FindPartMaterial(playerRoot, "AxeEdgeCenterLeft");

        ownedFallbacks = new Material[5];
        if (woodMat == null)
        {
            woodMat = CreateFallbackLitMaterial("ThrowAxe_Wood", new Color(0.28f, 0.17f, 0.10f, 1f), 0.05f, 0.22f);
            ownedFallbacks[0] = woodMat;
        }
        if (leatherMat == null)
        {
            leatherMat = CreateFallbackLitMaterial("ThrowAxe_Leather", new Color(0.18f, 0.11f, 0.08f, 1f), 0.04f, 0.18f);
            ownedFallbacks[1] = leatherMat;
        }
        if (bronzeMat == null)
        {
            bronzeMat = CreateFallbackLitMaterial("ThrowAxe_Bronze", new Color(0.56f, 0.44f, 0.24f, 1f), 0.65f, 0.48f);
            ownedFallbacks[2] = bronzeMat;
        }
        if (steelMat == null)
        {
            steelMat = CreateFallbackLitMaterial("ThrowAxe_Steel", new Color(0.42f, 0.46f, 0.52f, 1f), 0.72f, 0.58f);
            ownedFallbacks[3] = steelMat;
        }
        if (edgeMat == null)
        {
            edgeMat = CreateFallbackLitMaterial("ThrowAxe_Edge", new Color(0.84f, 0.90f, 0.96f, 1f), 0.85f, 0.78f);
            ownedFallbacks[4] = edgeMat;
        }
    }

    public static Material CreateTrailMaterial()
    {
        Shader shader = Shader.Find("Sprites/Default");
        if (shader == null)
        {
            shader = Shader.Find("Universal Render Pipeline/Unlit");
        }

        Material mat = new Material(shader);
        mat.name = "ThrowAxe_TrailMat";
        return mat;
    }

    public static void DisposeMaterialArray(ref Material[] materials)
    {
        if (materials == null)
        {
            return;
        }

        for (int i = 0; i < materials.Length; i++)
        {
            if (materials[i] != null)
            {
                Object.Destroy(materials[i]);
                materials[i] = null;
            }
        }

        materials = null;
    }

    private static Renderer CreateAxePart(
        Transform parent,
        string partName,
        Vector3 localPos,
        Vector3 localEuler,
        Vector3 localScale,
        Material mat)
    {
        GameObject obj = GameObject.CreatePrimitive(PrimitiveType.Cube);
        obj.name = partName;
        obj.transform.SetParent(parent, false);
        obj.transform.localPosition = localPos;
        obj.transform.localRotation = Quaternion.Euler(localEuler);
        obj.transform.localScale = localScale;

        Collider col = obj.GetComponent<Collider>();
        if (col != null)
        {
            Object.Destroy(col);
        }

        Renderer rend = obj.GetComponent<Renderer>();
        if (rend != null)
        {
            if (mat != null)
            {
                rend.sharedMaterial = mat;
            }
            rend.shadowCastingMode = ShadowCastingMode.Off;
            rend.receiveShadows = false;
        }

        return rend;
    }

    private static Material FindPartMaterial(Transform root, string partName)
    {
        if (root == null)
        {
            return null;
        }

        Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
        for (int i = 0; i < renderers.Length; i++)
        {
            Renderer r = renderers[i];
            if (r != null && r.gameObject.name == partName && r.sharedMaterial != null)
            {
                return r.sharedMaterial;
            }
        }

        return null;
    }

    private static Material CreateFallbackLitMaterial(string matName, Color color, float metallic, float smoothness)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null)
        {
            shader = Shader.Find("Standard");
        }

        Material mat = new Material(shader);
        mat.name = matName;
        if (mat.HasProperty("_BaseColor") == true)
        {
            mat.SetColor("_BaseColor", color);
        }
        else if (mat.HasProperty("_Color") == true)
        {
            mat.SetColor("_Color", color);
        }
        if (mat.HasProperty("_Metallic") == true)
        {
            mat.SetFloat("_Metallic", metallic);
        }
        if (mat.HasProperty("_Smoothness") == true)
        {
            mat.SetFloat("_Smoothness", smoothness);
        }
        return mat;
    }
}
