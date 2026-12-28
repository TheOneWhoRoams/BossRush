using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

public static class BossArenaBuilder
{
    private const string MeshFolder = "Assets/Meshes/Arena";
    private const string MaterialFolder = "Assets/Materials/Arena";

    private const float ArenaWallRadius = 35.5f;
    private const float ArenaColliderRadius = 34.5f;
    private const float ArenaDomeHeight = 28.5f;
    private const float SkylightRadius = 15.0f;
    private const float RitualSlabRadius = 22.5f;

    [MenuItem("Tools/BossRush/Build Cavern Arena")]
    public static void BuildFromMenu()
    {
        string result = BuildCavernArenaInActiveScene();
        Debug.Log("[BossRush Arena] " + result);
    }

    public static string BuildCavernArenaInActiveScene()
    {
        EnsureFolders();

        Scene activeScene = SceneManager.GetActiveScene();
        BossTreeVisualController treeVisuals = Object.FindAnyObjectByType<BossTreeVisualController>();
        Vector3 arenaCenter = new Vector3(3.05f, 0f, -16.50f);
        if (treeVisuals != null && treeVisuals.TrunkAnchor != null)
        {
            arenaCenter = new Vector3(treeVisuals.TrunkAnchor.position.x, treeVisuals.FloorY, treeVisuals.TrunkAnchor.position.z);
        }

        float[] rootAnglesRad = DetectTreeRootAngles(arenaCenter);

        // Offset skylight slightly behind the tree so the sun & opening frame cleanly right above the canopy
        Vector2 skylightOffsetXZ = new Vector2(0.5f, -2.0f);

        // Create / update shared GPU-instanced materials
        Material cavernRockMat = CreateOrUpdateLitMat("Arena_CavernRockMat.mat", new Color(0.22f, 0.24f, 0.29f, 1f), 0.05f, 0.14f, false, Color.black);
        Material cavernSoilMat = CreateOrUpdateLitMat("Arena_CavernSoilMat.mat", new Color(0.09f, 0.095f, 0.115f, 1f), 0.02f, 0.06f, false, Color.black);
        // Ritual slab uses neutral white tint because weathered stone color & dark cracks live directly in Arena_RitualSlabAlbedo.png
        Material ritualSlabMat = CreateOrUpdateLitMat("Arena_RitualSlabMat.mat", new Color(0.96f, 0.97f, 1.00f, 1f), 0.05f, 0.24f, false, Color.black);
        Material slabBorderMat = CreateOrUpdateLitMat("Arena_SlabBorderMat.mat", new Color(0.38f, 0.41f, 0.47f, 1f), 0.08f, 0.22f, false, Color.black);
        Material wallBarkMat = CreateOrUpdateLitMat("Arena_CorruptedWallBarkMat.mat", new Color(0.11f, 0.09f, 0.12f, 1f), 0.04f, 0.12f, false, Color.black);
        // Very subtle daytime corruption baseline (escalates dramatically in Batch 2 Eclipse + Bloom flare!)
        Material wallVeinMat = CreateOrUpdateLitMat("Arena_CorruptedWallVeinMat.mat", new Color(0.34f, 0.07f, 0.18f, 1f), 0.05f, 0.35f, true, new Color(0.50f, 0.08f, 0.24f, 1f) * 0.32f);

        // Build brittle fracture crater + branching lightning cracks once and bake matched 1024x1024 Albedo/Normal/SigilMask textures!
        SlabFractureData fractureData = ArenaSlabFractureLayout.BuildFractureData(RitualSlabRadius, rootAnglesRad);
        BakedSlabTextures bakedSlab = BossArenaSlabTextureBaker.BakeAllSlabTextures(fractureData, 1024);
        ApplySlabSurfaceTextures(ritualSlabMat, bakedSlab.AlbedoMap, bakedSlab.NormalMap, 1.40f);

        // Save procedural meshes as persistent assets so SampleScene stays lean
        Mesh domeMesh = SaveOrUpdateMesh("CavernArenaDome.asset", BossArenaMeshFactory.BuildCavernDomeMesh(ArenaWallRadius, ArenaDomeHeight, SkylightRadius, skylightOffsetXZ));
        Mesh floorMesh = SaveOrUpdateMesh("CavernFloorDisc.asset", BossArenaMeshFactory.BuildCircularFloorMesh(ArenaWallRadius + 4.5f, 48));
        Mesh slabMesh = SaveOrUpdateMesh("CrackedRitualSlab.asset", BossArenaSlabMeshBuilder.BuildMonolithicCrackedSlabMesh(fractureData));
        Mesh borderMesh = SaveOrUpdateMesh("RitualSlabBorder.asset", BossArenaSlabMeshBuilder.BuildBrokenSlabBorderRingMesh(RitualSlabRadius - 0.54f, RitualSlabRadius + 0.14f, BossArenaSlabMeshBuilder.SlabTopHeight + 0.014f, 64, fractureData));
        Mesh brokenChunksMesh = SaveOrUpdateMesh("CraterBrokenChunks.asset", BossArenaSlabMeshBuilder.BuildCraterBrokenChunksMesh(fractureData));
        Mesh sigilQuadMesh = SaveOrUpdateMesh("ArenaPermanentSigilQuad.asset", BossArenaMeshFactory.BuildFloorQuadMesh());

        Mesh[] boulderMeshes = new Mesh[3];
        boulderMeshes[0] = SaveOrUpdateMesh("StylizedBoulder_0.asset", BossArenaMeshFactory.BuildFacetedRockMesh(11));
        boulderMeshes[1] = SaveOrUpdateMesh("StylizedBoulder_1.asset", BossArenaMeshFactory.BuildFacetedRockMesh(29));
        boulderMeshes[2] = SaveOrUpdateMesh("StylizedBoulder_2.asset", BossArenaMeshFactory.BuildFacetedRockMesh(47));

        // Locate World root and replace legacy white placeholder Planes cleanly
        GameObject worldObj = GameObject.Find("World");
        if (worldObj == null)
        {
            worldObj = new GameObject("World");
        }

        int layer = worldObj.layer;
        RemoveLegacyWorldPlanes(worldObj.transform);

        Transform existingArena = worldObj.transform.Find("CavernArena");
        if (existingArena != null)
        {
            Object.DestroyImmediate(existingArena.gameObject);
        }

        GameObject arenaRoot = new GameObject("CavernArena");
        arenaRoot.layer = layer;
        arenaRoot.transform.SetParent(worldObj.transform, false);
        arenaRoot.transform.position = arenaCenter;
        arenaRoot.transform.rotation = Quaternion.identity;
        arenaRoot.transform.localScale = Vector3.one;

        // 1. Single clean flat circular floor + collider at y = 0 (zero collision snag!)
        GameObject floorObj = new GameObject("CavernFloor");
        floorObj.layer = layer;
        floorObj.transform.SetParent(arenaRoot.transform, false);
        floorObj.AddComponent<MeshFilter>().sharedMesh = floorMesh;
        MeshRenderer floorMr = floorObj.AddComponent<MeshRenderer>();
        floorMr.sharedMaterial = cavernSoilMat;
        floorMr.shadowCastingMode = ShadowCastingMode.Off;
        floorMr.receiveShadows = true;
        MeshCollider floorCol = floorObj.AddComponent<MeshCollider>();
        floorCol.sharedMesh = floorMesh;
        floorObj.isStatic = true;

        // 2. Solid double-walled stylized cavern dome + overhead skylight oculus (light-tight shadows!)
        GameObject domeObj = new GameObject("CavernDome");
        domeObj.layer = layer;
        domeObj.transform.SetParent(arenaRoot.transform, false);
        domeObj.AddComponent<MeshFilter>().sharedMesh = domeMesh;
        MeshRenderer domeMr = domeObj.AddComponent<MeshRenderer>();
        domeMr.sharedMaterial = cavernRockMat;
        domeMr.shadowCastingMode = ShadowCastingMode.On;
        domeMr.receiveShadows = true;
        domeObj.isStatic = true;

        // 3. Heavily Shattered 22.5m Ancient Ritual Sealing Slab + Broken Outer Curb (purely visual, flush over floor)
        GameObject slabObj = new GameObject("CrackedRitualSlab");
        slabObj.layer = layer;
        slabObj.transform.SetParent(arenaRoot.transform, false);
        slabObj.AddComponent<MeshFilter>().sharedMesh = slabMesh;
        MeshRenderer slabMr = slabObj.AddComponent<MeshRenderer>();
        slabMr.sharedMaterial = ritualSlabMat;
        slabMr.shadowCastingMode = ShadowCastingMode.Off;
        slabMr.receiveShadows = true;
        slabObj.isStatic = true;

        GameObject borderObj = new GameObject("RitualSlabRim");
        borderObj.layer = layer;
        borderObj.transform.SetParent(arenaRoot.transform, false);
        borderObj.AddComponent<MeshFilter>().sharedMesh = borderMesh;
        MeshRenderer borderMr = borderObj.AddComponent<MeshRenderer>();
        borderMr.sharedMaterial = slabBorderMat;
        borderMr.shadowCastingMode = ShadowCastingMode.Off;
        borderMr.receiveShadows = true;
        borderObj.isStatic = true;

        GameObject chunksObj = new GameObject("CraterBrokenChunks");
        chunksObj.layer = layer;
        chunksObj.transform.SetParent(arenaRoot.transform, false);
        chunksObj.AddComponent<MeshFilter>().sharedMesh = brokenChunksMesh;
        MeshRenderer chunksMr = chunksObj.AddComponent<MeshRenderer>();
        chunksMr.sharedMaterial = ritualSlabMat;
        chunksMr.shadowCastingMode = ShadowCastingMode.On;
        chunksMr.receiveShadows = true;
        chunksObj.isStatic = true;

        // 4. Permanent Dormant Carved Sigil masked 1:1 to the torn crater & branching lightning cracks
        BossArenaDetailBuilder.BuildPermanentSigilDecal(arenaRoot.transform, sigilQuadMesh, bakedSlab.StoneMaskMap, arenaCenter, RitualSlabRadius, layer);

        // 5. Broken seal shards right around lower trunk flare (clear of 3.2m Core bounce)
        BossArenaDetailBuilder.BuildTrunkBreakoutShards(arenaRoot.transform, rootAnglesRad, ritualSlabMat, slabBorderMat, layer);

        // 6. Ancient buried sanctum pillars, perimeter boulders, and skylight stalactites
        BossArenaDetailBuilder.BuildSanctumPillarsAndBoulders(
            arenaRoot.transform,
            ArenaWallRadius,
            ArenaDomeHeight,
            SkylightRadius,
            skylightOffsetXZ,
            boulderMeshes,
            cavernRockMat,
            slabBorderMat,
            layer
        );

        // 7. Wall-climbing corrupted roots (12 tendrils hugging the cavern cliffs)
        BossArenaDetailBuilder.BuildCorruptedWallRoots(
            arenaRoot.transform,
            ArenaWallRadius,
            ArenaDomeHeight,
            SkylightRadius,
            skylightOffsetXZ,
            rootAnglesRad,
            wallBarkMat,
            wallVeinMat,
            layer
        );

        // 8. Smooth invisible circular wall colliders (r = 34.5m) for frictionless player & camera collision
        BossArenaDetailBuilder.BuildSmoothBoundaryColliders(arenaRoot.transform, ArenaColliderRadius, layer);

        // 9. Calibrate Phase 1 Cavern Skylight daylight baseline (Batch 2 adds animated Eclipse transition on top)
        ConfigureBaselineCavernLighting();

        // 10. Build celestial skylight rig (Sun, Moon, Corona), volumetric light shaft, and wire atmosphere + entrance cutscene
        BossArenaAtmosphereBuilder.BuildSkylightAndAtmosphere(
            arenaRoot.transform,
            ArenaDomeHeight,
            skylightOffsetXZ,
            layer
        );

        EditorUtility.SetDirty(worldObj);
        EditorSceneManager.MarkSceneDirty(activeScene);
        EditorSceneManager.SaveScene(activeScene);
        AssetDatabase.SaveAssets();

        return "BUILT CavernArena at " + arenaCenter.ToString("F2")
            + " | SlabRadius=" + RitualSlabRadius.ToString("F1") + "m"
            + " | WallRadius=" + ArenaWallRadius.ToString("F1") + "m"
            + " | ColliderRadius=" + ArenaColliderRadius.ToString("F1") + "m"
            + " | RootsAligned=" + rootAnglesRad.Length.ToString();
    }

    private static void ConfigureBaselineCavernLighting()
    {
        // Brighter cool-daylight subterranean bounce so Phase 1 reads clearly (and Phase 2 Eclipse contrast pops hard!)
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.46f, 0.54f, 0.66f, 1f);
        RenderSettings.ambientEquatorColor = new Color(0.28f, 0.32f, 0.40f, 1f);
        RenderSettings.ambientGroundColor = new Color(0.15f, 0.16f, 0.20f, 1f);
        RenderSettings.ambientIntensity = 1.0f;

        // Subtle atmospheric depth across the 35m cavern
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = new Color(0.14f, 0.17f, 0.24f, 1f);
        RenderSettings.fogDensity = 0.0068f;

        // Daylight key pitched down through the skylight slightly forward onto the front of the tree & ritual slab
        Light[] lights = Object.FindObjectsByType<Light>(FindObjectsInactive.Include);
        for (int i = 0; i < lights.Length; i++)
        {
            Light l = lights[i];
            if (l != null && l.type == LightType.Directional)
            {
                l.transform.rotation = Quaternion.Euler(76f, 14f, 0f);
                l.color = new Color(1.00f, 0.97f, 0.90f, 1f);
                l.intensity = 2.65f;
                l.shadows = LightShadows.Soft;
                l.shadowBias = 0.02f;
                l.shadowNormalBias = 0.15f;
                EditorUtility.SetDirty(l);
                break;
            }
        }
    }

    private static float[] DetectTreeRootAngles(Vector3 arenaCenter)
    {
        GameObject treeObj = GameObject.Find("tree");
        if (treeObj != null)
        {
            Transform roots = treeObj.transform.Find("model/roots");
            if (roots != null && roots.childCount > 0)
            {
                float[] angles = new float[roots.childCount];
                int valid = 0;

                for (int i = 0; i < roots.childCount; i++)
                {
                    Transform rootChild = roots.GetChild(i);
                    Transform cradle = rootChild.Find("FlowerbedCradle_" + i.ToString());
                    if (cradle == null)
                    {
                        for (int c = 0; c < rootChild.childCount; c++)
                        {
                            Transform sub = rootChild.GetChild(c);
                            if (sub.name.StartsWith("FlowerbedCradle") == true)
                            {
                                cradle = sub;
                                break;
                            }
                        }
                    }

                    if (cradle != null)
                    {
                        Vector3 delta = cradle.position - arenaCenter;
                        angles[valid] = Mathf.Atan2(delta.z, delta.x);
                        valid = valid + 1;
                    }
                }

                if (valid == roots.childCount)
                {
                    return angles;
                }
            }
        }

        float[] fallback = new float[6];
        for (int i = 0; i < 6; i++)
        {
            fallback[i] = ((float)i / 6f) * Mathf.PI * 2f;
        }
        return fallback;
    }

    private static void RemoveLegacyWorldPlanes(Transform worldTransform)
    {
        for (int i = worldTransform.childCount - 1; i >= 0; i--)
        {
            Transform child = worldTransform.GetChild(i);
            if (child.name.StartsWith("Plane") == true)
            {
                Object.DestroyImmediate(child.gameObject);
            }
        }
    }

    private static Mesh SaveOrUpdateMesh(string fileName, Mesh newMesh)
    {
        string path = MeshFolder + "/" + fileName;
        Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (existing != null)
        {
            existing.Clear();
            existing.indexFormat = newMesh.indexFormat;
            existing.vertices = newMesh.vertices;
            existing.normals = newMesh.normals;
            existing.uv = newMesh.uv;
            existing.triangles = newMesh.triangles;
            existing.tangents = newMesh.tangents;
            existing.RecalculateBounds();
            Object.DestroyImmediate(newMesh);
            EditorUtility.SetDirty(existing);
            return existing;
        }

        AssetDatabase.CreateAsset(newMesh, path);
        EditorUtility.SetDirty(newMesh);
        return newMesh;
    }

    private static void ApplySlabSurfaceTextures(Material mat, Texture2D albedoMap, Texture2D normalMap, float bumpScale)
    {
        if (mat == null)
        {
            return;
        }

        if (mat.HasProperty("_BaseMap") == true)
        {
            mat.SetTexture("_BaseMap", albedoMap);
        }
        if (mat.HasProperty("_MainTex") == true)
        {
            mat.SetTexture("_MainTex", albedoMap);
        }
        if (normalMap != null && mat.HasProperty("_BumpMap") == true)
        {
            mat.SetTexture("_BumpMap", normalMap);
            mat.EnableKeyword("_NORMALMAP");
            if (mat.HasProperty("_BumpScale") == true)
            {
                mat.SetFloat("_BumpScale", bumpScale);
            }
        }
        EditorUtility.SetDirty(mat);
    }

    private static Material CreateOrUpdateLitMat(
        string fileName,
        Color baseColor,
        float metallic,
        float smoothness,
        bool enableEmission,
        Color emissionColor)
    {
        string path = MaterialFolder + "/" + fileName;
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            if (urpLit == null)
            {
                urpLit = Shader.Find("Standard");
            }
            mat = new Material(urpLit);
            AssetDatabase.CreateAsset(mat, path);
        }

        if (mat.HasProperty("_BaseColor") == true)
        {
            mat.SetColor("_BaseColor", baseColor);
        }
        if (mat.HasProperty("_Color") == true)
        {
            mat.SetColor("_Color", baseColor);
        }
        if (mat.HasProperty("_Metallic") == true)
        {
            mat.SetFloat("_Metallic", metallic);
        }
        if (mat.HasProperty("_Smoothness") == true)
        {
            mat.SetFloat("_Smoothness", smoothness);
        }

        if (enableEmission == true)
        {
            mat.EnableKeyword("_EMISSION");
            if (mat.HasProperty("_EmissionColor") == true)
            {
                mat.SetColor("_EmissionColor", emissionColor);
            }
        }
        else
        {
            mat.DisableKeyword("_EMISSION");
            if (mat.HasProperty("_EmissionColor") == true)
            {
                mat.SetColor("_EmissionColor", Color.black);
            }
        }

        mat.enableInstancing = true;
        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static void EnsureFolders()
    {
        if (AssetDatabase.IsValidFolder("Assets/Meshes") == false)
        {
            AssetDatabase.CreateFolder("Assets", "Meshes");
        }
        if (AssetDatabase.IsValidFolder(MeshFolder) == false)
        {
            AssetDatabase.CreateFolder("Assets/Meshes", "Arena");
        }
        if (AssetDatabase.IsValidFolder("Assets/Materials") == false)
        {
            AssetDatabase.CreateFolder("Assets", "Materials");
        }
        if (AssetDatabase.IsValidFolder(MaterialFolder) == false)
        {
            AssetDatabase.CreateFolder("Assets/Materials", "Arena");
        }
    }
}
