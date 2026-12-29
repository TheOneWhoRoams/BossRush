using UnityEngine;
using UnityEngine.Rendering;

public static class BossVfxMaterialUtility
{
    public const float ChangeEpsilon = 0.0005f;

    public static readonly int PropBaseColor = Shader.PropertyToID("_BaseColor");
    public static readonly int PropColor = Shader.PropertyToID("_Color");
    public static readonly int PropEmissionColor = Shader.PropertyToID("_EmissionColor");
    public static readonly int PropBaseMap = Shader.PropertyToID("_BaseMap");
    public static readonly int PropMainTex = Shader.PropertyToID("_MainTex");
    public static readonly int PropSurface = Shader.PropertyToID("_Surface");
    public static readonly int PropBlend = Shader.PropertyToID("_Blend");
    public static readonly int PropSrcBlend = Shader.PropertyToID("_SrcBlend");
    public static readonly int PropDstBlend = Shader.PropertyToID("_DstBlend");
    public static readonly int PropZWrite = Shader.PropertyToID("_ZWrite");
    public static readonly int PropCull = Shader.PropertyToID("_Cull");

    public static bool ColorsAreClose(Color a, Color b, float epsilon)
    {
        if (Mathf.Abs(a.r - b.r) >= epsilon)
        {
            return false;
        }

        if (Mathf.Abs(a.g - b.g) >= epsilon)
        {
            return false;
        }

        if (Mathf.Abs(a.b - b.b) >= epsilon)
        {
            return false;
        }

        if (Mathf.Abs(a.a - b.a) >= epsilon)
        {
            return false;
        }

        return true;
    }

    public static bool FloatsAreClose(float a, float b, float epsilon)
    {
        return Mathf.Abs(a - b) < epsilon;
    }

    public static Shader FindLitShader()
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null)
        {
            shader = Shader.Find("Standard");
        }
        return shader;
    }

    public static Shader FindUnlitShader(bool allowLitFallback)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
        if (shader == null && allowLitFallback == true)
        {
            shader = Shader.Find("Universal Render Pipeline/Lit");
        }
        if (shader == null)
        {
            shader = Shader.Find("Sprites/Default");
        }
        return shader;
    }

    public static Shader FindParticleUnlitShader()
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
        return shader;
    }

    public static void ConfigureAlphaBlendedUnlit(Material mat, bool disableCulling, int renderQueueOffset)
    {
        if (mat == null)
        {
            return;
        }

        if (mat.HasProperty(PropSurface) == true)
        {
            mat.SetFloat(PropSurface, 1f);
        }
        if (mat.HasProperty(PropBlend) == true)
        {
            mat.SetFloat(PropBlend, 0f);
        }
        if (mat.HasProperty(PropSrcBlend) == true)
        {
            mat.SetFloat(PropSrcBlend, (float)BlendMode.SrcAlpha);
        }
        if (mat.HasProperty(PropDstBlend) == true)
        {
            mat.SetFloat(PropDstBlend, (float)BlendMode.OneMinusSrcAlpha);
        }
        if (mat.HasProperty(PropZWrite) == true)
        {
            mat.SetFloat(PropZWrite, 0f);
        }
        if (disableCulling == true && mat.HasProperty(PropCull) == true)
        {
            mat.SetFloat(PropCull, (float)CullMode.Off);
        }

        mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        mat.renderQueue = (int)RenderQueue.Transparent + renderQueueOffset;
    }

    public static void SetPrimaryColor(Material mat, Color color)
    {
        if (mat == null)
        {
            return;
        }

        if (mat.HasProperty(PropBaseColor) == true)
        {
            mat.SetColor(PropBaseColor, color);
        }
        else if (mat.HasProperty(PropColor) == true)
        {
            mat.SetColor(PropColor, color);
        }
    }

    public static void SetColorAndEmission(Material mat, Color color, float emissionIntensity)
    {
        if (mat == null)
        {
            return;
        }

        SetPrimaryColor(mat, color);
        if (emissionIntensity > 0f && mat.HasProperty(PropEmissionColor) == true)
        {
            mat.SetColor(PropEmissionColor, color * emissionIntensity);
        }
    }

    public static Transform CreateVfxPrimitive(string objectName, PrimitiveType type, Transform parent, Material mat)
    {
        GameObject obj = GameObject.CreatePrimitive(type);
        obj.name = objectName;
        obj.transform.SetParent(parent, false);

        Collider col = obj.GetComponent<Collider>();
        if (col != null)
        {
            Object.Destroy(col);
        }

        Renderer r = obj.GetComponent<Renderer>();
        if (r != null)
        {
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
        }

        return obj.transform;
    }

    public static void DestroyMaterial(ref Material mat)
    {
        if (mat != null)
        {
            Object.Destroy(mat);
            mat = null;
        }
    }
}
