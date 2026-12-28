using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

public static class BossArenaAtmosphereBuilder
{
    private const string MeshFolder = "Assets/Meshes/Arena";
    private const string MaterialFolder = "Assets/Materials/Arena";
    private const float TwoPi = 6.28318530718f;

    private const float SunDiscRadius = 4.80f;
    private const float MoonDiscRadius = 4.65f;
    private const float CoronaInnerRadius = 3.95f;
    private const float CoronaOuterRadius = 6.60f;
    private const float ShaftTopRadius = 13.2f;
    private const float ShaftBottomRadius = 16.8f;

    public static void BuildSkylightAndAtmosphere(
        Transform arenaRoot,
        float domeHeight,
        Vector2 skylightOffsetXZ,
        int layer)
    {
        if (arenaRoot == null)
        {
            return;
        }

        Mesh sunDiscMesh = SaveOrUpdateMesh("SkylightSunDisc.asset", BuildDownwardDiscMesh(SunDiscRadius, 48));
        Mesh coronaRingMesh = SaveOrUpdateMesh("SkylightCoronaRing.asset", BuildCoronaRingMesh(CoronaInnerRadius, CoronaOuterRadius, 64));
        Vector3 shaftTop = new Vector3(skylightOffsetXZ.x, domeHeight + 0.5f, skylightOffsetXZ.y);
        Vector3 shaftBottom = new Vector3(0.85f, 0.15f, 1.85f);
        Mesh shaftConeMesh = SaveOrUpdateMesh("SkylightShaftCone.asset", BuildSkylightShaftConeMesh(shaftTop, ShaftTopRadius, shaftBottom, ShaftBottomRadius, 48, 12));

        Material sunMat = CreateOrUpdateUnlitMat("Arena_SkylightSunMat.mat", new Color(1.00f, 0.92f, 0.72f, 1f) * 2.8f);
        Material moonMat = CreateOrUpdateUnlitMat("Arena_SkylightMoonMat.mat", new Color(0.24f, 0.28f, 0.36f, 1f));
        Material coronaMat = CreateOrUpdateUnlitMat("Arena_SkylightCoronaMat.mat", new Color(0.92f, 0.14f, 0.52f, 1f) * 0.05f);
        Material shaftMat = CreateOrUpdateShaftMat("Arena_SkylightShaftMat.mat");

        GameObject celestialRig = new GameObject("SkylightCelestialRig");
        celestialRig.layer = layer;
        celestialRig.transform.SetParent(arenaRoot, false);
        Vector3 rigLocalPos = new Vector3(skylightOffsetXZ.x + 1.8f, domeHeight + 13.5f, skylightOffsetXZ.y - 3.5f);
        Vector3 downTowardArena = (new Vector3(0f, 3.0f, 6.0f) - rigLocalPos).normalized;
        celestialRig.transform.localPosition = rigLocalPos;
        celestialRig.transform.localRotation = Quaternion.FromToRotation(Vector3.down, downTowardArena);

        GameObject sunObj = CreatePart("SunDisc", celestialRig.transform, sunDiscMesh, sunMat, Vector3.zero, Vector3.one, layer);
        float moonScale = MoonDiscRadius / SunDiscRadius;
        GameObject moonObj = CreatePart("MoonDisc", celestialRig.transform, sunDiscMesh, moonMat, new Vector3(9.5f, -0.35f, -2.5f), new Vector3(moonScale, 1f, moonScale), layer);
        GameObject coronaObj = CreatePart("EclipseCoronaRing", celestialRig.transform, coronaRingMesh, coronaMat, new Vector3(0f, 0.18f, 0f), new Vector3(0.72f, 1f, 0.72f), layer);
        MeshRenderer coronaMr = coronaObj.GetComponent<MeshRenderer>();
        coronaMr.enabled = false;

        GameObject shaftObj = CreatePart("SkylightLightShaft", arenaRoot, shaftConeMesh, shaftMat, Vector3.zero, Vector3.one, layer);

        BossBrain bossBrain = UnityEngine.Object.FindAnyObjectByType<BossBrain>();
        BossTreeVisualController treeVisuals = UnityEngine.Object.FindAnyObjectByType<BossTreeVisualController>();
        Light directionalLight = FindPrimaryDirectionalLight();
        Transform wallRootsRoot = arenaRoot.Find("CorruptedWallRoots");

        BossArenaAtmosphereController atmosphere = WireAtmosphereController(
            arenaRoot.gameObject,
            bossBrain,
            treeVisuals,
            directionalLight,
            sunObj.transform,
            moonObj.transform,
            coronaObj.transform,
            sunObj.GetComponent<MeshRenderer>(),
            moonObj.GetComponent<MeshRenderer>(),
            coronaMr,
            shaftObj.GetComponent<MeshRenderer>(),
            wallRootsRoot
        );

        WireBossBrainAtmosphereRef(bossBrain, atmosphere);
        WireEntranceCutsceneComponent(arenaRoot.gameObject, bossBrain, treeVisuals, atmosphere);
    }

    private static BossArenaAtmosphereController WireAtmosphereController(
        GameObject arenaRootObj,
        BossBrain bossBrain,
        BossTreeVisualController treeVisuals,
        Light directionalLight,
        Transform sunTrans,
        Transform moonTrans,
        Transform coronaTrans,
        MeshRenderer sunMr,
        MeshRenderer moonMr,
        MeshRenderer coronaMr,
        MeshRenderer shaftMr,
        Transform wallRootsRoot)
    {
        BossArenaAtmosphereController ctrl = arenaRootObj.GetComponent<BossArenaAtmosphereController>();
        if (ctrl == null)
        {
            ctrl = arenaRootObj.AddComponent<BossArenaAtmosphereController>();
        }
        SerializedObject so = new SerializedObject(ctrl);
        AssignObj(so, "bossBrain", bossBrain);
        AssignObj(so, "treeVisuals", treeVisuals);
        AssignObj(so, "directionalLight", directionalLight);
        AssignObj(so, "sunDiscTransform", sunTrans);
        AssignObj(so, "moonDiscTransform", moonTrans);
        AssignObj(so, "coronaRingTransform", coronaTrans);
        AssignObj(so, "sunDiscRenderer", sunMr);
        AssignObj(so, "moonDiscRenderer", moonMr);
        AssignObj(so, "coronaRingRenderer", coronaMr);
        AssignObj(so, "skylightShaftRenderer", shaftMr);
        AssignObj(so, "wallRootsRoot", wallRootsRoot);
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(ctrl);
        return ctrl;
    }

    private static void WireBossBrainAtmosphereRef(BossBrain bossBrain, BossArenaAtmosphereController atmosphere)
    {
        if (bossBrain == null || atmosphere == null)
        {
            return;
        }
        SerializedObject so = new SerializedObject(bossBrain);
        AssignObj(so, "atmosphereController", atmosphere);
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(bossBrain);
    }

    private static void WireEntranceCutsceneComponent(
        GameObject arenaRootObj,
        BossBrain bossBrain,
        BossTreeVisualController treeVisuals,
        BossArenaAtmosphereController atmosphere)
    {
        Type cutsceneType = Type.GetType("BossEntranceCutscene, Assembly-CSharp");
        if (cutsceneType == null)
        {
            return;
        }
        Component comp = arenaRootObj.GetComponent(cutsceneType);
        if (comp == null)
        {
            comp = arenaRootObj.AddComponent(cutsceneType);
        }
        SerializedObject so = new SerializedObject(comp);
        AssignObj(so, "bossBrain", bossBrain);
        AssignObj(so, "bossTreeVisuals", treeVisuals);
        AssignObj(so, "atmosphereController", atmosphere);
        AssignObj(so, "cameraHandler", UnityEngine.Object.FindAnyObjectByType<CameraHandler>());
        AssignObj(so, "combatHud", UnityEngine.Object.FindAnyObjectByType<CombatHudController>());
        AssignObj(so, "audioController", UnityEngine.Object.FindAnyObjectByType<CombatAudioController>());
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(comp);
    }

    private static void AssignObj(SerializedObject so, string propName, UnityEngine.Object value)
    {
        SerializedProperty prop = so.FindProperty(propName);
        if (prop != null)
        {
            prop.objectReferenceValue = value;
        }
    }

    private static Light FindPrimaryDirectionalLight()
    {
        Light[] lights = UnityEngine.Object.FindObjectsByType<Light>(FindObjectsInactive.Include);
        for (int i = 0; i < lights.Length; i++)
        {
            if (lights[i] != null && lights[i].type == LightType.Directional)
            {
                return lights[i];
            }
        }
        return null;
    }

    private static GameObject CreatePart(
        string objectName,
        Transform parent,
        Mesh mesh,
        Material mat,
        Vector3 localPos,
        Vector3 localScale,
        int layer)
    {
        GameObject obj = new GameObject(objectName);
        obj.layer = layer;
        obj.transform.SetParent(parent, false);
        obj.transform.localPosition = localPos;
        obj.transform.localRotation = Quaternion.identity;
        obj.transform.localScale = localScale;
        obj.AddComponent<MeshFilter>().sharedMesh = mesh;
        MeshRenderer mr = obj.AddComponent<MeshRenderer>();
        mr.sharedMaterial = mat;
        mr.shadowCastingMode = ShadowCastingMode.Off;
        mr.receiveShadows = false;
        return obj;
    }

    private static Mesh BuildDownwardDiscMesh(float radius, int segments)
    {
        List<Vector3> verts = new List<Vector3>(segments + 2);
        List<Vector3> normals = new List<Vector3>(segments + 2);
        List<Vector2> uvs = new List<Vector2>(segments + 2);
        List<int> tris = new List<int>(segments * 3);

        verts.Add(Vector3.zero);
        normals.Add(Vector3.down);
        uvs.Add(new Vector2(0.5f, 0.5f));
        for (int i = 0; i <= segments; i++)
        {
            float angle = ((float)i / segments) * TwoPi;
            float cosA = Mathf.Cos(angle);
            float sinA = Mathf.Sin(angle);
            verts.Add(new Vector3(cosA * radius, 0f, sinA * radius));
            normals.Add(Vector3.down);
            uvs.Add(new Vector2(0.5f + (cosA * 0.5f), 0.5f + (sinA * 0.5f)));
        }
        for (int i = 1; i <= segments; i++)
        {
            tris.Add(0);
            tris.Add(i);
            tris.Add(i + 1);
        }
        return FinalizeMesh("SkylightSunDiscMesh", verts, normals, uvs, tris);
    }

    private static Mesh BuildCoronaRingMesh(float innerRadius, float outerRadius, int segments)
    {
        List<Vector3> verts = new List<Vector3>((segments + 1) * 2);
        List<Vector3> normals = new List<Vector3>((segments + 1) * 2);
        List<Vector2> uvs = new List<Vector2>((segments + 1) * 2);
        List<int> tris = new List<int>(segments * 6);

        for (int i = 0; i <= segments; i++)
        {
            float u = (float)i / segments;
            float angle = u * TwoPi;
            float cosA = Mathf.Cos(angle);
            float sinA = Mathf.Sin(angle);
            float flare = (Mathf.Sin(angle * 7f) * 0.32f) + (Mathf.Cos((angle * 13f) + 0.8f) * 0.22f);
            float variedOuter = outerRadius + flare;

            verts.Add(new Vector3(cosA * innerRadius, 0f, sinA * innerRadius));
            normals.Add(Vector3.down);
            uvs.Add(new Vector2(u, 0f));
            verts.Add(new Vector3(cosA * variedOuter, 0f, sinA * variedOuter));
            normals.Add(Vector3.down);
            uvs.Add(new Vector2(u, 1f));
        }
        for (int i = 0; i < segments; i++)
        {
            int idx = i * 2;
            int nextIdx = idx + 2;
            tris.Add(idx);
            tris.Add(idx + 1);
            tris.Add(nextIdx + 1);
            tris.Add(idx);
            tris.Add(nextIdx + 1);
            tris.Add(nextIdx);
        }
        return FinalizeMesh("SkylightCoronaRingMesh", verts, normals, uvs, tris);
    }

    private static Mesh BuildSkylightShaftConeMesh(
        Vector3 topCenter,
        float topRadius,
        Vector3 bottomCenter,
        float bottomRadius,
        int radialSegments,
        int heightRings)
    {
        int cols = radialSegments + 1;
        int count = cols * (heightRings + 1);
        List<Vector3> verts = new List<Vector3>(count);
        List<Vector3> normals = new List<Vector3>(count);
        List<Vector2> uvs = new List<Vector2>(count);
        List<int> tris = new List<int>(radialSegments * heightRings * 6);

        float slopeY = (bottomRadius - topRadius) / Mathf.Max(0.1f, topCenter.y - bottomCenter.y);
        for (int r = 0; r <= heightRings; r++)
        {
            float v = (float)r / heightRings;
            Vector3 center = Vector3.Lerp(bottomCenter, topCenter, v);
            float radius = Mathf.Lerp(bottomRadius, topRadius, v);
            for (int s = 0; s <= radialSegments; s++)
            {
                float u = (float)s / radialSegments;
                float angle = u * TwoPi;
                float cosA = Mathf.Cos(angle);
                float sinA = Mathf.Sin(angle);
                verts.Add(new Vector3(center.x + (cosA * radius), center.y, center.z + (sinA * radius)));
                normals.Add(new Vector3(cosA, slopeY, sinA).normalized);
                uvs.Add(new Vector2(u, v));
            }
        }
        for (int r = 0; r < heightRings; r++)
        {
            int row = r * cols;
            int nextRow = (r + 1) * cols;
            for (int s = 0; s < radialSegments; s++)
            {
                int i00 = row + s;
                int i10 = i00 + 1;
                int i01 = nextRow + s;
                int i11 = i01 + 1;
                tris.Add(i00);
                tris.Add(i01);
                tris.Add(i11);
                tris.Add(i00);
                tris.Add(i11);
                tris.Add(i10);
            }
        }
        return FinalizeMesh("SkylightShaftConeMesh", verts, normals, uvs, tris);
    }

    private static Mesh FinalizeMesh(string meshName, List<Vector3> verts, List<Vector3> normals, List<Vector2> uvs, List<int> tris)
    {
        Mesh mesh = new Mesh();
        mesh.name = meshName;
        mesh.SetVertices(verts);
        mesh.SetNormals(normals);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateBounds();
        return mesh;
    }

    private static Material CreateOrUpdateUnlitMat(string fileName, Color color)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
        if (shader == null)
        {
            shader = Shader.Find("Unlit/Color");
        }
        Material mat = EnsureMaterialAsset(MaterialFolder + "/" + fileName, shader);
        if (mat.HasProperty("_BaseColor") == true)
        {
            mat.SetColor("_BaseColor", color);
        }
        if (mat.HasProperty("_Color") == true)
        {
            mat.SetColor("_Color", color);
        }
        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static Material CreateOrUpdateShaftMat(string fileName)
    {
        Shader shader = Shader.Find("BossRush/BossSkylightShaft");
        if (shader == null)
        {
            shader = Shader.Find("Universal Render Pipeline/Unlit");
        }
        Material mat = EnsureMaterialAsset(MaterialFolder + "/" + fileName, shader);
        if (mat.HasProperty("_Color") == true)
        {
            mat.SetColor("_Color", new Color(1.00f, 0.94f, 0.78f, 0.14f));
        }
        if (mat.HasProperty("_Intensity") == true)
        {
            mat.SetFloat("_Intensity", 1.0f);
        }
        if (mat.HasProperty("_TopFade") == true)
        {
            mat.SetFloat("_TopFade", 0.24f);
        }
        if (mat.HasProperty("_BottomFade") == true)
        {
            mat.SetFloat("_BottomFade", 0.30f);
        }
        if (mat.HasProperty("_FresnelPower") == true)
        {
            mat.SetFloat("_FresnelPower", 2.2f);
        }
        if (mat.HasProperty("_DustSpeed") == true)
        {
            mat.SetFloat("_DustSpeed", 0.35f);
        }
        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static Material EnsureMaterialAsset(string path, Shader shader)
    {
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, path);
        }
        else if (mat.shader != shader)
        {
            mat.shader = shader;
        }
        return mat;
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
            existing.RecalculateBounds();
            UnityEngine.Object.DestroyImmediate(newMesh);
            EditorUtility.SetDirty(existing);
            return existing;
        }
        AssetDatabase.CreateAsset(newMesh, path);
        EditorUtility.SetDirty(newMesh);
        return newMesh;
    }
}
