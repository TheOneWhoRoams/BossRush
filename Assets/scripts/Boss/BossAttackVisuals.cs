using UnityEngine;
using UnityEngine.Rendering;

public class BossAttackVisuals
{
    private const int RingSegmentCount = 36;
    private const float RingInnerRadius = 0.84f;
    private const float RingOuterRadius = 1.0f;
    private const float RingBaseHeight = 0.45f;

    private GameObject _shockwaveRingObject;
    private Mesh _shockwaveRingMesh;
    private MeshRenderer _shockwaveRingRenderer;
    private BossOuterRuptureRingVisual _outerRingVisual;

    public Transform ShockwaveRingTransform
    {
        get
        {
            if (_shockwaveRingObject != null)
            {
                return _shockwaveRingObject.transform;
            }

            return null;
        }
    }

    public MeshRenderer ShockwaveRingRenderer
    {
        get { return _shockwaveRingRenderer; }
    }

    public void InitializeShockwaveVisual(
        Transform parentTransform,
        string ownerName,
        Material shockwaveMaterial,
        Renderer[] telegraphRenderers)
    {
        Dispose();

        _shockwaveRingObject = new GameObject(ownerName + "_ShockwaveRing");
        if (parentTransform != null)
        {
            _shockwaveRingObject.transform.SetParent(parentTransform, true);
        }

        MeshFilter meshFilter = _shockwaveRingObject.AddComponent<MeshFilter>();
        MeshRenderer meshRenderer = _shockwaveRingObject.AddComponent<MeshRenderer>();

        _shockwaveRingMesh = CreateShockwaveRingMesh(
            RingSegmentCount,
            RingInnerRadius,
            RingOuterRadius,
            RingBaseHeight
        );
        meshFilter.sharedMesh = _shockwaveRingMesh;

        Material resolvedMaterial = ResolveShockwaveMaterial(shockwaveMaterial, telegraphRenderers);
        if (resolvedMaterial != null)
        {
            meshRenderer.sharedMaterial = resolvedMaterial;
        }

        meshRenderer.shadowCastingMode = ShadowCastingMode.Off;
        meshRenderer.receiveShadows = false;
        meshRenderer.enabled = false;

        _shockwaveRingRenderer = meshRenderer;

        _outerRingVisual = new BossOuterRuptureRingVisual();
        _outerRingVisual.Initialize(parentTransform, ownerName);
    }

    public void SetOuterRingEnabled(bool isEnabled)
    {
        if (_outerRingVisual == null)
        {
            return;
        }

        _outerRingVisual.SetEnabled(isEnabled);
    }

    public void UpdateOuterRingVisual(
        Vector3 origin,
        float groundY,
        float innerRadius,
        float outerRadius,
        float heightScale,
        Color ringColor)
    {
        if (_outerRingVisual == null)
        {
            return;
        }

        _outerRingVisual.UpdateVisual(
            origin,
            groundY,
            innerRadius,
            outerRadius,
            heightScale,
            ringColor
        );
    }

    public void Dispose()
    {
        if (_shockwaveRingMesh != null)
        {
            Object.Destroy(_shockwaveRingMesh);
            _shockwaveRingMesh = null;
        }

        if (_shockwaveRingObject != null)
        {
            Object.Destroy(_shockwaveRingObject);
            _shockwaveRingObject = null;
        }

        if (_outerRingVisual != null)
        {
            _outerRingVisual.Dispose();
            _outerRingVisual = null;
        }

        _shockwaveRingRenderer = null;
    }

    private Material ResolveShockwaveMaterial(Material preferredMaterial, Renderer[] telegraphRenderers)
    {
        if (preferredMaterial != null)
        {
            return preferredMaterial;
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
}
