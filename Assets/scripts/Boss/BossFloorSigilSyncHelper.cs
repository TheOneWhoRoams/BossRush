using UnityEngine;

public class BossFloorSigilSyncResult
{
    public Material Material;
    public Texture2D RuneTexture;
    public bool OwnsRuneTexture;
    public bool HasPermanentArenaSigil;
    public Vector3 PermanentSigilCenterXZ;
    public float PermanentSlabRadius;
}

public static class BossFloorSigilSyncHelper
{
    private const int RuneTextureResolution = 1024;

    private static readonly int MainTexId = Shader.PropertyToID("_MainTex");
    private static readonly int RevealProgressId = Shader.PropertyToID("_RevealProgress");
    private static readonly int FadeAlphaId = Shader.PropertyToID("_FadeAlpha");
    private static readonly int FlashAmountId = Shader.PropertyToID("_FlashAmount");
    private static readonly int SlabMaskTexId = Shader.PropertyToID("_SlabMaskTex");
    private static readonly int SlabCenterXZId = Shader.PropertyToID("_SlabCenterXZ");
    private static readonly int SlabWorldRadiusId = Shader.PropertyToID("_SlabWorldRadius");
    private static readonly int UseSlabMaskId = Shader.PropertyToID("_UseSlabMask");
    private static readonly int ActiveBlastFractionId = Shader.PropertyToID("_ActiveBlastFraction");
    private static readonly int UnlitGroovePreviewId = Shader.PropertyToID("_UnlitGroovePreview");

    public static Mesh CreateUnitXZQuadMesh(string meshName)
    {
        Mesh mesh = new Mesh();
        mesh.name = meshName;

        Vector3[] vertices = new Vector3[4];
        vertices[0] = new Vector3(-1f, 0f, -1f);
        vertices[1] = new Vector3(-1f, 0f, 1f);
        vertices[2] = new Vector3(1f, 0f, 1f);
        vertices[3] = new Vector3(1f, 0f, -1f);

        Vector3[] normals = new Vector3[4];
        normals[0] = Vector3.up;
        normals[1] = Vector3.up;
        normals[2] = Vector3.up;
        normals[3] = Vector3.up;

        Vector2[] uvs = new Vector2[4];
        uvs[0] = new Vector2(0f, 0f);
        uvs[1] = new Vector2(0f, 1f);
        uvs[2] = new Vector2(1f, 1f);
        uvs[3] = new Vector2(1f, 0f);

        int[] triangles = new int[6];
        triangles[0] = 0;
        triangles[1] = 1;
        triangles[2] = 2;
        triangles[3] = 0;
        triangles[4] = 2;
        triangles[5] = 3;

        mesh.vertices = vertices;
        mesh.normals = normals;
        mesh.uv = uvs;
        mesh.triangles = triangles;
        mesh.RecalculateBounds();
        return mesh;
    }

    public static BossFloorSigilSyncResult CreateFloorRuneMaterial(Material fallbackMaterial, Renderer[] telegraphRenderers)
    {
        BossFloorSigilSyncResult result = new BossFloorSigilSyncResult();

        Shader runeShader = Shader.Find("BossRush/BossFloorRuneShockwave");
        if (runeShader != null)
        {
            Material mat = new Material(runeShader);
            mat.name = "BossFloorRuneShockwaveMat";
            mat.renderQueue = 2990;
            mat.SetFloat(RevealProgressId, 0f);
            mat.SetFloat(FadeAlphaId, 0f);
            mat.SetFloat(FlashAmountId, 0f);
            mat.SetFloat(ActiveBlastFractionId, 1.0f);

            bool syncedWithArena = TrySyncWithPermanentArenaSigil(mat, result);
            if (syncedWithArena == false)
            {
                result.RuneTexture = BossFloorRuneTextureGenerator.Generate(RuneTextureResolution);
                result.OwnsRuneTexture = true;
                mat.SetTexture(MainTexId, result.RuneTexture);
            }

            result.Material = mat;
            return result;
        }

        if (fallbackMaterial != null)
        {
            result.Material = new Material(fallbackMaterial);
            return result;
        }

        if (telegraphRenderers != null)
        {
            for (int i = 0; i < telegraphRenderers.Length; i++)
            {
                Renderer current = telegraphRenderers[i];
                if (current != null && current.sharedMaterial != null)
                {
                    result.Material = new Material(current.sharedMaterial);
                    return result;
                }
            }
        }

        return result;
    }

    private static bool TrySyncWithPermanentArenaSigil(Material targetMat, BossFloorSigilSyncResult result)
    {
        if (targetMat == null)
        {
            return false;
        }

        GameObject permanentSigilObj = GameObject.Find("World/CavernArena/PermanentCarvedSigil");
        if (permanentSigilObj == null)
        {
            targetMat.SetFloat(UseSlabMaskId, 0f);
            return false;
        }

        MeshRenderer permanentRenderer = permanentSigilObj.GetComponent<MeshRenderer>();
        if (permanentRenderer == null || permanentRenderer.sharedMaterial == null)
        {
            targetMat.SetFloat(UseSlabMaskId, 0f);
            return false;
        }

        Material sourceMat = permanentRenderer.sharedMaterial;
        Texture sharedRuneTex = sourceMat.GetTexture(MainTexId);
        if (sharedRuneTex != null)
        {
            result.RuneTexture = sharedRuneTex as Texture2D;
            result.OwnsRuneTexture = false;
            targetMat.SetTexture(MainTexId, sharedRuneTex);
        }

        if (sourceMat.HasProperty(SlabMaskTexId) == true)
        {
            Texture maskTex = sourceMat.GetTexture(SlabMaskTexId);
            if (maskTex != null)
            {
                Vector4 slabCenter = sourceMat.GetVector(SlabCenterXZId);
                float slabRadius = sourceMat.GetFloat(SlabWorldRadiusId);

                targetMat.SetTexture(SlabMaskTexId, maskTex);
                targetMat.SetVector(SlabCenterXZId, slabCenter);
                targetMat.SetFloat(SlabWorldRadiusId, slabRadius);
                targetMat.SetFloat(UseSlabMaskId, 1.0f);
                // Permanent carved decal already shows dormant stone grooves; avoid double-darkening ahead of the wave
                targetMat.SetFloat(UnlitGroovePreviewId, 0.0f);

                result.HasPermanentArenaSigil = true;
                result.PermanentSigilCenterXZ = new Vector3(slabCenter.x, 0f, slabCenter.y);
                result.PermanentSlabRadius = slabRadius;
            }
            else
            {
                targetMat.SetFloat(UseSlabMaskId, 0f);
            }
        }
        else
        {
            targetMat.SetFloat(UseSlabMaskId, 0f);
        }

        return sharedRuneTex != null;
    }
}
