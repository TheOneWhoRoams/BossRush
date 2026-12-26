using UnityEngine;
using UnityEngine.Rendering;

public class BossOuterRuptureRingVisual
{
    private const int RingSegmentCount = 36;
    private const float OuterLipWidth = 0.38f;
    private const float OuterLipBaseHeight = 0.48f;
    private const float OuterBandFloorOffset = 0.03f;

    private GameObject _outerRingObject;
    private Mesh _outerRingMesh;
    private MeshRenderer _outerRingRenderer;
    private Material _outerRingMaterial;
    private Vector3[] _outerRingVertices;
    private Vector3[] _outerRingNormals;
    private int[] _outerRingTriangles;
    private float _cachedInnerRadius = -1f;
    private float _cachedOuterRadius = -1f;

    public void Initialize(Transform parentTransform, string ownerName)
    {
        Dispose();

        _outerRingObject = new GameObject(ownerName + "_OuterRuptureRing");
        if (parentTransform != null)
        {
            _outerRingObject.transform.SetParent(parentTransform, true);
        }

        MeshFilter filter = _outerRingObject.AddComponent<MeshFilter>();
        MeshRenderer renderer = _outerRingObject.AddComponent<MeshRenderer>();

        _outerRingMesh = new Mesh();
        _outerRingMesh.name = "ProceduralOuterRuptureRing";
        _outerRingVertices = new Vector3[RingSegmentCount * 6];
        _outerRingNormals = new Vector3[RingSegmentCount * 6];
        _outerRingTriangles = new int[RingSegmentCount * 24];

        BuildRingTopology();
        RebuildRingGeometry(10f, 28f);
        _cachedInnerRadius = 10f;
        _cachedOuterRadius = 28f;

        filter.sharedMesh = _outerRingMesh;

        _outerRingMaterial = CreateOuterRingMaterial();
        if (_outerRingMaterial != null)
        {
            renderer.sharedMaterial = _outerRingMaterial;
        }

        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        renderer.enabled = false;

        _outerRingRenderer = renderer;
    }

    public void SetEnabled(bool isEnabled)
    {
        if (_outerRingRenderer == null)
        {
            return;
        }

        _outerRingRenderer.enabled = isEnabled;
    }

    public void UpdateVisual(
        Vector3 origin,
        float groundY,
        float innerRadius,
        float outerRadius,
        float heightScale,
        Color ringColor)
    {
        if (_outerRingObject == null || _outerRingMesh == null)
        {
            return;
        }

        float safeInner = innerRadius;
        if (safeInner < 0.5f)
        {
            safeInner = 0.5f;
        }

        float safeOuter = outerRadius;
        if (safeOuter < safeInner + 1.0f)
        {
            safeOuter = safeInner + 1.0f;
        }

        bool needsMeshRebuild = Mathf.Abs(safeInner - _cachedInnerRadius) > 0.02f
            || Mathf.Abs(safeOuter - _cachedOuterRadius) > 0.02f;

        if (needsMeshRebuild == true)
        {
            RebuildRingGeometry(safeInner, safeOuter);
            _cachedInnerRadius = safeInner;
            _cachedOuterRadius = safeOuter;
        }

        float safeHeight = heightScale;
        if (safeHeight < 0.01f)
        {
            safeHeight = 0.01f;
        }

        _outerRingObject.transform.position = new Vector3(origin.x, groundY, origin.z);
        _outerRingObject.transform.localScale = new Vector3(1f, safeHeight, 1f);

        if (_outerRingMaterial != null)
        {
            if (_outerRingMaterial.HasProperty("_BaseColor") == true)
            {
                _outerRingMaterial.SetColor("_BaseColor", ringColor);
            }
            else if (_outerRingMaterial.HasProperty("_Color") == true)
            {
                _outerRingMaterial.SetColor("_Color", ringColor);
            }
        }
    }

    public void Dispose()
    {
        if (_outerRingMesh != null)
        {
            Object.Destroy(_outerRingMesh);
            _outerRingMesh = null;
        }

        if (_outerRingMaterial != null)
        {
            Object.Destroy(_outerRingMaterial);
            _outerRingMaterial = null;
        }

        if (_outerRingObject != null)
        {
            Object.Destroy(_outerRingObject);
            _outerRingObject = null;
        }

        _outerRingRenderer = null;
        _outerRingVertices = null;
        _outerRingNormals = null;
        _outerRingTriangles = null;
        _cachedInnerRadius = -1f;
        _cachedOuterRadius = -1f;
    }

    private Material CreateOuterRingMaterial()
    {
        Shader unlitShader = Shader.Find("Universal Render Pipeline/Unlit");
        if (unlitShader == null)
        {
            unlitShader = Shader.Find("Universal Render Pipeline/Lit");
        }
        if (unlitShader == null)
        {
            unlitShader = Shader.Find("Sprites/Default");
        }

        Material mat = new Material(unlitShader);
        mat.name = "OuterRuptureRingMat";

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
        mat.renderQueue = (int)RenderQueue.Transparent;

        Color initialColor = new Color(1.0f, 0.36f, 0.05f, 0.35f);
        if (mat.HasProperty("_BaseColor") == true)
        {
            mat.SetColor("_BaseColor", initialColor);
        }
        else if (mat.HasProperty("_Color") == true)
        {
            mat.SetColor("_Color", initialColor);
        }

        return mat;
    }

    private void BuildRingTopology()
    {
        for (int i = 0; i < RingSegmentCount; i++)
        {
            int nextSegment = i + 1;
            if (nextSegment >= RingSegmentCount)
            {
                nextSegment = 0;
            }

            int baseV = i * 6;
            int nextV = nextSegment * 6;
            int triOffset = i * 24;

            // Lip top face
            _outerRingTriangles[triOffset + 0] = baseV + 1;
            _outerRingTriangles[triOffset + 1] = nextV + 1;
            _outerRingTriangles[triOffset + 2] = nextV + 2;
            _outerRingTriangles[triOffset + 3] = baseV + 1;
            _outerRingTriangles[triOffset + 4] = nextV + 2;
            _outerRingTriangles[triOffset + 5] = baseV + 2;

            // Lip outer wall
            _outerRingTriangles[triOffset + 6] = baseV + 2;
            _outerRingTriangles[triOffset + 7] = nextV + 2;
            _outerRingTriangles[triOffset + 8] = nextV + 3;
            _outerRingTriangles[triOffset + 9] = baseV + 2;
            _outerRingTriangles[triOffset + 10] = nextV + 3;
            _outerRingTriangles[triOffset + 11] = baseV + 3;

            // Lip inner wall facing safe circle
            _outerRingTriangles[triOffset + 12] = baseV + 0;
            _outerRingTriangles[triOffset + 13] = nextV + 0;
            _outerRingTriangles[triOffset + 14] = nextV + 1;
            _outerRingTriangles[triOffset + 15] = baseV + 0;
            _outerRingTriangles[triOffset + 16] = nextV + 1;
            _outerRingTriangles[triOffset + 17] = baseV + 1;

            // Flat annular floor danger band
            _outerRingTriangles[triOffset + 18] = baseV + 4;
            _outerRingTriangles[triOffset + 19] = nextV + 4;
            _outerRingTriangles[triOffset + 20] = nextV + 5;
            _outerRingTriangles[triOffset + 21] = baseV + 4;
            _outerRingTriangles[triOffset + 22] = nextV + 5;
            _outerRingTriangles[triOffset + 23] = baseV + 5;
        }
    }

    private void RebuildRingGeometry(float innerRadius, float outerRadius)
    {
        float lipOuter = innerRadius + OuterLipWidth;
        if (lipOuter > outerRadius)
        {
            lipOuter = outerRadius;
        }

        float angleStep = (Mathf.PI * 2f) / RingSegmentCount;

        for (int i = 0; i < RingSegmentCount; i++)
        {
            float angle = i * angleStep;
            float cosAngle = Mathf.Cos(angle);
            float sinAngle = Mathf.Sin(angle);
            int baseV = i * 6;

            _outerRingVertices[baseV + 0] = new Vector3(cosAngle * innerRadius, 0f, sinAngle * innerRadius);
            _outerRingVertices[baseV + 1] = new Vector3(cosAngle * innerRadius, OuterLipBaseHeight, sinAngle * innerRadius);
            _outerRingVertices[baseV + 2] = new Vector3(cosAngle * lipOuter, OuterLipBaseHeight, sinAngle * lipOuter);
            _outerRingVertices[baseV + 3] = new Vector3(cosAngle * lipOuter, 0f, sinAngle * lipOuter);
            _outerRingVertices[baseV + 4] = new Vector3(cosAngle * innerRadius, OuterBandFloorOffset, sinAngle * innerRadius);
            _outerRingVertices[baseV + 5] = new Vector3(cosAngle * outerRadius, OuterBandFloorOffset, sinAngle * outerRadius);

            _outerRingNormals[baseV + 0] = new Vector3(-cosAngle, 0f, -sinAngle);
            _outerRingNormals[baseV + 1] = Vector3.up;
            _outerRingNormals[baseV + 2] = Vector3.up;
            _outerRingNormals[baseV + 3] = new Vector3(cosAngle, 0f, sinAngle);
            _outerRingNormals[baseV + 4] = Vector3.up;
            _outerRingNormals[baseV + 5] = Vector3.up;
        }

        _outerRingMesh.vertices = _outerRingVertices;
        _outerRingMesh.normals = _outerRingNormals;
        _outerRingMesh.triangles = _outerRingTriangles;
        _outerRingMesh.RecalculateBounds();
    }
}
