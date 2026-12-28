using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

public static class BossArenaDetailBuilder
{
    private const string MaterialFolder = "Assets/Materials/Arena";
    private const string PermanentSigilTexPath = "Assets/Materials/Arena/ArenaPermanentSigil.png";

    public static void BuildPermanentSigilDecal(
        Transform parent,
        Mesh quadMesh,
        Texture2D stoneMaskTex,
        Vector3 arenaCenterWorld,
        float slabRadius,
        int layer)
    {
        Texture2D sigilTex = EnsurePermanentSigilTexture();
        Material sigilMat = CreateOrUpdatePermanentSigilMaterial(sigilTex, stoneMaskTex, arenaCenterWorld, slabRadius);

        GameObject decalObj = new GameObject("PermanentCarvedSigil");
        decalObj.layer = layer;
        decalObj.transform.SetParent(parent, false);
        // Sit razor-flush above the monolithic slab surface (~0.054m) so runes never clip or hover
        decalObj.transform.localPosition = new Vector3(0f, BossArenaSlabMeshBuilder.SlabTopHeight + 0.012f, 0f);
        decalObj.transform.localRotation = Quaternion.identity;

        float quadRadius = slabRadius / BossFloorRuneTextureGenerator.OuterSealNormalizedRadius;
        decalObj.transform.localScale = new Vector3(quadRadius, 1f, quadRadius);

        MeshFilter mf = decalObj.AddComponent<MeshFilter>();
        mf.sharedMesh = quadMesh;

        MeshRenderer mr = decalObj.AddComponent<MeshRenderer>();
        mr.sharedMaterial = sigilMat;
        mr.shadowCastingMode = ShadowCastingMode.Off;
        mr.receiveShadows = false;
    }

    public static void BuildTrunkBreakoutShards(
        Transform parent,
        float[] rootAnglesRad,
        Material slabMat,
        Material borderMat,
        int layer)
    {
        GameObject shardsRoot = new GameObject("TrunkBreakoutShards");
        shardsRoot.layer = layer;
        shardsRoot.transform.SetParent(parent, false);

        // Steep upturned shattered seal slabs hugging right against the trunk flare (r = 1.65..2.26m, clear of 3.2m Core landing!)
        int shardCount = 12;
        for (int i = 0; i < shardCount; i++)
        {
            float baseAngle = ((float)i / shardCount) * Mathf.PI * 2f;
            if (rootAnglesRad != null && i < rootAnglesRad.Length)
            {
                baseAngle = rootAnglesRad[i] + (BossArenaMeshFactory.HashSigned(i * 19 + 7) * 0.25f);
            }

            float radius = 1.68f + (BossArenaMeshFactory.Hash01(i * 31 + 5) * 0.58f);
            float width = 0.55f + (BossArenaMeshFactory.Hash01(i * 17 + 9) * 0.45f);
            float height = 0.36f + (BossArenaMeshFactory.Hash01(i * 23 + 3) * 0.46f);
            float depth = 0.32f + (BossArenaMeshFactory.Hash01(i * 13 + 11) * 0.32f);

            Vector3 dir = new Vector3(Mathf.Cos(baseAngle), 0f, Mathf.Sin(baseAngle));
            float tiltOut = 32f + (BossArenaMeshFactory.Hash01(i * 41 + 2) * 26f);

            GameObject shard = GameObject.CreatePrimitive(PrimitiveType.Cube);
            shard.name = "SealShard_" + i.ToString();
            shard.layer = layer;
            shard.transform.SetParent(shardsRoot.transform, false);
            shard.transform.localPosition = new Vector3(dir.x * radius, height * 0.34f, dir.z * radius);
            shard.transform.localRotation = Quaternion.LookRotation(dir, Vector3.up) * Quaternion.Euler(-tiltOut, BossArenaMeshFactory.HashSigned(i * 7) * 18f, BossArenaMeshFactory.HashSigned(i * 11) * 12f);
            shard.transform.localScale = new Vector3(width, height, depth);

            RemoveCollider(shard);
            Material shardMat = borderMat;
            if (i % 2 == 0)
            {
                shardMat = slabMat;
            }
            ApplyStaticRenderer(shard, shardMat, true);
        }
    }

    public static void BuildSanctumPillarsAndBoulders(
        Transform parent,
        float wallRadius,
        float domeHeight,
        float skylightRadius,
        Vector2 skylightOffsetXZ,
        Mesh[] boulderMeshes,
        Material rockMat,
        Material borderMat,
        int layer)
    {
        GameObject pillarsRoot = new GameObject("AncientSanctumPillars");
        pillarsRoot.layer = layer;
        pillarsRoot.transform.SetParent(parent, false);

        int pillarCount = 10;
        for (int i = 0; i < pillarCount; i++)
        {
            float angle = (((float)i / pillarCount) * Mathf.PI * 2f) + (BossArenaMeshFactory.HashSigned(i * 37 + 5) * 0.08f);
            float cosA = Mathf.Cos(angle);
            float sinA = Mathf.Sin(angle);
            float dist = wallRadius - 0.15f + (BossArenaMeshFactory.HashSigned(i * 19 + 3) * 0.55f);

            bool isBrokenShort = (i % 2 == 1);
            float pillarHeight;
            if (isBrokenShort == true)
            {
                pillarHeight = 5.4f + (BossArenaMeshFactory.Hash01(i * 29 + 1) * 3.8f);
            }
            else
            {
                pillarHeight = 11.5f + (BossArenaMeshFactory.Hash01(i * 43 + 7) * 5.0f);
            }
            float radius = 1.65f + (BossArenaMeshFactory.Hash01(i * 17 + 13) * 0.55f);

            GameObject pillarHolder = new GameObject("SanctumPillar_" + i.ToString());
            pillarHolder.layer = layer;
            pillarHolder.transform.SetParent(pillarsRoot.transform, false);
            pillarHolder.transform.localPosition = new Vector3(cosA * dist, 0f, sinA * dist);

            float leanX = BossArenaMeshFactory.HashSigned(i * 11 + 2) * 5.5f;
            float leanZ = BossArenaMeshFactory.HashSigned(i * 23 + 9) * 5.5f;
            pillarHolder.transform.localRotation = Quaternion.Euler(leanX, -angle * Mathf.Rad2Deg, leanZ);

            // Chunky stepped base plinth
            GameObject plinth = GameObject.CreatePrimitive(PrimitiveType.Cube);
            plinth.name = "Plinth";
            plinth.layer = layer;
            plinth.transform.SetParent(pillarHolder.transform, false);
            plinth.transform.localPosition = new Vector3(0f, 0.70f, 0f);
            plinth.transform.localScale = new Vector3(radius * 2.4f, 1.4f, radius * 2.4f);
            RemoveCollider(plinth);
            ApplyStaticRenderer(plinth, borderMat, true);

            // Faceted blocky ancient stone monolith shaft (matches stylized blocky aesthetic!)
            GameObject shaft = GameObject.CreatePrimitive(PrimitiveType.Cube);
            shaft.name = "Shaft";
            shaft.layer = layer;
            shaft.transform.SetParent(pillarHolder.transform, false);
            shaft.transform.localPosition = new Vector3(0f, pillarHeight * 0.5f, 0f);
            shaft.transform.localScale = new Vector3(radius * 1.75f, pillarHeight, radius * 1.75f);
            RemoveCollider(shaft);
            ApplyStaticRenderer(shaft, borderMat, true);

            // Sheared/crumbled top cap
            GameObject brokenCap = GameObject.CreatePrimitive(PrimitiveType.Cube);
            brokenCap.name = "BrokenCap";
            brokenCap.layer = layer;
            brokenCap.transform.SetParent(pillarHolder.transform, false);
            brokenCap.transform.localPosition = new Vector3(0.20f, pillarHeight - 0.15f, -0.15f);
            brokenCap.transform.localRotation = Quaternion.Euler(14f, 22f, -18f);
            brokenCap.transform.localScale = new Vector3(radius * 2.05f, 0.85f, radius * 1.95f);
            RemoveCollider(brokenCap);
            ApplyStaticRenderer(brokenCap, borderMat, true);
        }

        // Perimeter boulders hugging the base of the cave wall (r = 34.6..36.2m, outside the 34.5m player collider)
        GameObject bouldersRoot = new GameObject("PerimeterRockClusters");
        bouldersRoot.layer = layer;
        bouldersRoot.transform.SetParent(parent, false);

        int boulderCount = 24;
        for (int i = 0; i < boulderCount; i++)
        {
            float angle = (((float)i / boulderCount) * Mathf.PI * 2f) + (BossArenaMeshFactory.HashSigned(i * 47 + 9) * 0.10f);
            float dist = wallRadius - 0.35f + (BossArenaMeshFactory.Hash01(i * 31 + 17) * 1.6f);
            float scaleX = 2.0f + (BossArenaMeshFactory.Hash01(i * 19 + 1) * 2.4f);
            float scaleY = 1.4f + (BossArenaMeshFactory.Hash01(i * 23 + 3) * 2.6f);
            float scaleZ = 1.8f + (BossArenaMeshFactory.Hash01(i * 29 + 7) * 2.2f);

            GameObject boulder = new GameObject("CavernBoulder_" + i.ToString());
            boulder.layer = layer;
            boulder.transform.SetParent(bouldersRoot.transform, false);
            boulder.transform.localPosition = new Vector3(Mathf.Cos(angle) * dist, scaleY * 0.38f, Mathf.Sin(angle) * dist);
            boulder.transform.localRotation = Quaternion.Euler(
                BossArenaMeshFactory.HashSigned(i * 7 + 1) * 20f,
                BossArenaMeshFactory.Hash01(i * 13 + 5) * 360f,
                BossArenaMeshFactory.HashSigned(i * 17 + 3) * 20f
            );
            boulder.transform.localScale = new Vector3(scaleX, scaleY, scaleZ);

            MeshFilter mf = boulder.AddComponent<MeshFilter>();
            mf.sharedMesh = boulderMeshes[i % boulderMeshes.Length];
            MeshRenderer mr = boulder.AddComponent<MeshRenderer>();
            mr.sharedMaterial = rockMat;
            mr.shadowCastingMode = ShadowCastingMode.On;
            mr.receiveShadows = true;
            boulder.isStatic = true;
        }

        // Jagged hanging stalactites around the overhead skylight opening
        GameObject stalactitesRoot = new GameObject("SkylightStalactites");
        stalactitesRoot.layer = layer;
        stalactitesRoot.transform.SetParent(parent, false);

        int stalactiteCount = 16;
        for (int i = 0; i < stalactiteCount; i++)
        {
            float angle = (((float)i / stalactiteCount) * Mathf.PI * 2f) + (BossArenaMeshFactory.HashSigned(i * 53 + 2) * 0.14f);
            float ringR = skylightRadius + 0.5f + (BossArenaMeshFactory.Hash01(i * 17 + 4) * 4.5f);
            float length = 2.4f + (BossArenaMeshFactory.Hash01(i * 29 + 8) * 3.8f);
            float width = 0.75f + (BossArenaMeshFactory.Hash01(i * 37 + 12) * 1.15f);

            GameObject spike = new GameObject("Stalactite_" + i.ToString());
            spike.layer = layer;
            spike.transform.SetParent(stalactitesRoot.transform, false);
            spike.transform.localPosition = new Vector3(
                skylightOffsetXZ.x + (Mathf.Cos(angle) * ringR),
                domeHeight + 0.65f - (length * 0.30f),
                skylightOffsetXZ.y + (Mathf.Sin(angle) * ringR)
            );
            spike.transform.localRotation = Quaternion.Euler(
                BossArenaMeshFactory.HashSigned(i * 11) * 10f,
                BossArenaMeshFactory.Hash01(i * 19) * 360f,
                BossArenaMeshFactory.HashSigned(i * 23) * 10f
            );
            spike.transform.localScale = new Vector3(width, length, width * 0.9f);

            MeshFilter mf = spike.AddComponent<MeshFilter>();
            mf.sharedMesh = boulderMeshes[(i + 1) % boulderMeshes.Length];
            MeshRenderer mr = spike.AddComponent<MeshRenderer>();
            mr.sharedMaterial = rockMat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = true;
            spike.isStatic = true;
        }
    }

    public static void BuildCorruptedWallRoots(
        Transform parent,
        float wallRadius,
        float domeHeight,
        float skylightRadius,
        Vector2 skylightOffsetXZ,
        float[] rootAnglesRad,
        Material wallBarkMat,
        Material wallVeinMat,
        int layer)
    {
        GameObject wallRootsRoot = new GameObject("CorruptedWallRoots");
        wallRootsRoot.layer = layer;
        wallRootsRoot.transform.SetParent(parent, false);

        // 12 climbing wall roots: 6 aligned directly behind the 6 floor roots + 6 secondary interstitial roots
        int totalClimbingRoots = 12;
        for (int r = 0; r < totalClimbingRoots; r++)
        {
            float baseAngle;
            bool isPrimary = (r < 6);
            if (isPrimary == true && rootAnglesRad != null && r < rootAnglesRad.Length)
            {
                baseAngle = rootAnglesRad[r];
            }
            else
            {
                int secIndex = r - 6;
                float a0;
                if (rootAnglesRad != null && rootAnglesRad.Length > 0)
                {
                    a0 = rootAnglesRad[secIndex % rootAnglesRad.Length];
                }
                else
                {
                    a0 = (secIndex / 6f) * Mathf.PI * 2f;
                }
                baseAngle = a0 + (Mathf.PI / 6f) + (BossArenaMeshFactory.HashSigned(r * 41 + 9) * 0.14f);
            }

            GameObject rootBranch = new GameObject("WallRoot_" + r.ToString());
            rootBranch.layer = layer;
            rootBranch.transform.SetParent(wallRootsRoot.transform, false);

            int segments;
            float maxHeight;
            float baseThickness;
            if (isPrimary == true)
            {
                segments = 7;
                maxHeight = domeHeight * 0.56f;
                baseThickness = 1.15f;
            }
            else
            {
                segments = 5;
                maxHeight = domeHeight * 0.40f;
                baseThickness = 0.78f;
            }

            Vector3 prevPoint = SampleCavernWallPoint(baseAngle, 0.05f, wallRadius, domeHeight, skylightRadius, skylightOffsetXZ, -1.25f);

            for (int seg = 1; seg <= segments; seg++)
            {
                float u = (float)seg / segments;
                float meanderAng = baseAngle + (Mathf.Sin((u * 4.5f) + (r * 1.7f)) * 0.075f);
                float segY = u * maxHeight;
                // Hug the inner cavern cliff face cleanly in front of jagged rock ridges so roots never break apart
                Vector3 nextPoint = SampleCavernWallPoint(meanderAng, segY, wallRadius, domeHeight, skylightRadius, skylightOffsetXZ, -1.25f);
                AddWallRootSegment(rootBranch.transform, prevPoint, nextPoint, meanderAng, Mathf.Lerp(baseThickness, baseThickness * 0.36f, u), "Main_" + seg.ToString(), wallBarkMat, wallVeinMat, layer);

                // Organic twisting fork offshoots clinging tightly along the cavern cliff
                if (seg == 2 || seg == 4)
                {
                    float forkSign = -1f;
                    if ((r + seg) % 2 == 0)
                    {
                        forkSign = 1f;
                    }
                    float forkAng = meanderAng + (forkSign * 0.14f);
                    float forkY = Mathf.Min(domeHeight * 0.62f, segY + (maxHeight * 0.16f));
                    Vector3 forkEnd = SampleCavernWallPoint(forkAng, forkY, wallRadius, domeHeight, skylightRadius, skylightOffsetXZ, -1.20f);
                    AddWallRootSegment(rootBranch.transform, nextPoint, forkEnd, forkAng, baseThickness * 0.44f, "Fork_" + seg.ToString(), wallBarkMat, wallVeinMat, layer);
                }

                prevPoint = nextPoint;
            }
        }
    }

    private static Vector3 SampleCavernWallPoint(
        float angleRad,
        float heightY,
        float wallRadius,
        float domeHeight,
        float skylightRadius,
        Vector2 skylightOffsetXZ,
        float radialBias)
    {
        float v = Mathf.Clamp01((heightY + 1.8f) / Mathf.Max(0.1f, domeHeight + 1.8f));
        float shift = Mathf.Clamp01((v - 0.25f) / 0.75f);
        float domeR = BossArenaMeshFactory.EvaluateDomeWallRadiusAtHeight(heightY, wallRadius, domeHeight, skylightRadius) + radialBias;

        return new Vector3(
            (skylightOffsetXZ.x * shift) + (Mathf.Cos(angleRad) * domeR),
            heightY,
            (skylightOffsetXZ.y * shift) + (Mathf.Sin(angleRad) * domeR)
        );
    }

    private static void AddWallRootSegment(
        Transform parent,
        Vector3 startPoint,
        Vector3 endPoint,
        float angleRad,
        float thickness,
        string suffix,
        Material wallBarkMat,
        Material wallVeinMat,
        int layer)
    {
        Vector3 delta = endPoint - startPoint;
        float segLen = delta.magnitude;
        if (segLen < 0.05f)
        {
            return;
        }

        Vector3 mid = (startPoint + endPoint) * 0.5f;
        Quaternion rot = Quaternion.LookRotation(delta.normalized, Vector3.up);

        GameObject barkSeg = GameObject.CreatePrimitive(PrimitiveType.Cube);
        barkSeg.name = "Bark_" + suffix;
        barkSeg.layer = layer;
        barkSeg.transform.SetParent(parent, false);
        barkSeg.transform.localPosition = mid;
        barkSeg.transform.localRotation = rot;
        barkSeg.transform.localScale = new Vector3(thickness, thickness * 0.85f, segLen * 1.10f);
        RemoveCollider(barkSeg);
        ApplyStaticRenderer(barkSeg, wallBarkMat, false);

        Vector3 inwardDir = new Vector3(-Mathf.Cos(angleRad), 0f, -Mathf.Sin(angleRad));
        GameObject veinSeg = GameObject.CreatePrimitive(PrimitiveType.Cube);
        veinSeg.name = "CorruptedVein_" + suffix;
        veinSeg.layer = layer;
        veinSeg.transform.SetParent(parent, false);
        veinSeg.transform.localPosition = mid + (inwardDir * (thickness * 0.45f));
        veinSeg.transform.localRotation = rot;
        veinSeg.transform.localScale = new Vector3(thickness * 0.34f, thickness * 0.28f, segLen * 1.02f);
        RemoveCollider(veinSeg);
        ApplyStaticRenderer(veinSeg, wallVeinMat, false);
    }

    public static void BuildSmoothBoundaryColliders(Transform parent, float colliderRadius, int layer)
    {
        GameObject boundsRoot = new GameObject("ArenaWallColliders");
        boundsRoot.layer = layer;
        boundsRoot.transform.SetParent(parent, false);

        int segments = 24;
        float chordLen = (2f * colliderRadius * Mathf.Sin(Mathf.PI / segments)) + 0.6f;
        float wallHeight = 16f;
        float wallThickness = 1.5f;

        for (int i = 0; i < segments; i++)
        {
            float angle = ((float)i / segments) * Mathf.PI * 2f;
            Vector3 outward = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));

            GameObject segObj = new GameObject("WallCol_" + i.ToString());
            segObj.layer = layer;
            segObj.transform.SetParent(boundsRoot.transform, false);
            segObj.transform.localPosition = outward * (colliderRadius + (wallThickness * 0.5f)) + new Vector3(0f, wallHeight * 0.5f, 0f);
            segObj.transform.localRotation = Quaternion.LookRotation(outward, Vector3.up);

            BoxCollider col = segObj.AddComponent<BoxCollider>();
            col.size = new Vector3(chordLen, wallHeight, wallThickness);
            segObj.isStatic = true;
        }
    }

    private static Texture2D EnsurePermanentSigilTexture()
    {
        Texture2D existing = AssetDatabase.LoadAssetAtPath<Texture2D>(PermanentSigilTexPath);
        if (existing != null)
        {
            return existing;
        }

        Texture2D generated = BossFloorRuneTextureGenerator.Generate(1024, false);
        byte[] pngBytes = generated.EncodeToPNG();
        Object.DestroyImmediate(generated);

        string projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
        string fullPath = Path.Combine(projectRoot, PermanentSigilTexPath.Replace('/', Path.DirectorySeparatorChar));
        string dir = Path.GetDirectoryName(fullPath);
        if (string.IsNullOrEmpty(dir) == false && Directory.Exists(dir) == false)
        {
            Directory.CreateDirectory(dir);
        }

        File.WriteAllBytes(fullPath, pngBytes);
        AssetDatabase.Refresh();

        TextureImporter importer = AssetImporter.GetAtPath(PermanentSigilTexPath) as TextureImporter;
        if (importer != null)
        {
            importer.sRGBTexture = false;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.mipmapEnabled = true;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
        }

        return AssetDatabase.LoadAssetAtPath<Texture2D>(PermanentSigilTexPath);
    }

    private static Material CreateOrUpdatePermanentSigilMaterial(
        Texture2D sigilTex,
        Texture2D stoneMaskTex,
        Vector3 arenaCenterWorld,
        float slabRadius)
    {
        string matPath = MaterialFolder + "/Arena_PermanentSigilMat.mat";
        Shader runeShader = Shader.Find("BossRush/BossFloorRuneShockwave");
        if (runeShader == null)
        {
            runeShader = Shader.Find("Universal Render Pipeline/Unlit");
        }

        Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
        if (mat == null)
        {
            mat = new Material(runeShader);
            AssetDatabase.CreateAsset(mat, matPath);
        }
        else if (mat.shader != runeShader)
        {
            mat.shader = runeShader;
        }

        mat.SetTexture("_MainTex", sigilTex);
        mat.SetTexture("_SlabMaskTex", stoneMaskTex);
        mat.SetVector("_SlabCenterXZ", new Vector4(arenaCenterWorld.x, arenaCenterWorld.z, 0f, 0f));
        mat.SetFloat("_SlabWorldRadius", slabRadius);
        mat.SetFloat("_UseSlabMask", 1.0f);

        // Dormant carved ancient stone runes: dark recessed stone with ultra-faint residual magic
        mat.SetColor("_InnerColor", new Color(0.10f, 0.17f, 0.22f, 1f));
        mat.SetColor("_MidColor", new Color(0.11f, 0.10f, 0.17f, 1f));
        mat.SetColor("_OuterColor", new Color(0.16f, 0.09f, 0.11f, 1f));
        mat.SetColor("_GrooveColor", new Color(0.04f, 0.045f, 0.06f, 1f));
        mat.SetFloat("_RevealProgress", 1.15f);
        mat.SetFloat("_FadeAlpha", 0.90f);
        mat.SetFloat("_FlashAmount", 0.0f);
        mat.SetFloat("_EmissionBoost", 0.55f);
        mat.SetFloat("_UnlitGroovePreview", 0.35f);
        mat.renderQueue = 2985;

        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static void RemoveCollider(GameObject obj)
    {
        Collider col = obj.GetComponent<Collider>();
        if (col != null)
        {
            Object.DestroyImmediate(col);
        }
    }

    private static void ApplyStaticRenderer(GameObject obj, Material mat, bool castShadows)
    {
        MeshRenderer mr = obj.GetComponent<MeshRenderer>();
        if (mr != null)
        {
            mr.sharedMaterial = mat;
            if (castShadows == true)
            {
                mr.shadowCastingMode = ShadowCastingMode.On;
            }
            else
            {
                mr.shadowCastingMode = ShadowCastingMode.Off;
            }
            mr.receiveShadows = true;
        }
        obj.isStatic = true;
    }
}
