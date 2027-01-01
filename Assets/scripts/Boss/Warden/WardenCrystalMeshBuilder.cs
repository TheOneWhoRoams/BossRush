using UnityEngine;

public class WardenCrystalMeshBuilder
{
    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    private static readonly int ColorId = Shader.PropertyToID("_Color");
    private static readonly int SmoothnessId = Shader.PropertyToID("_Smoothness");
    private static readonly int MetallicId = Shader.PropertyToID("_Metallic");
    private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

    private Mesh _kitePlateMesh;
    private Mesh _bladeShardMesh;
    private Mesh _spireNeedleMesh;
    private Mesh _facetWedgeMesh;
    private Mesh _prismCoreMesh;

    private Material _primaryCrystalMaterial;
    private Material _accentCrystalMaterial;
    private Material _innerCoreMaterial;
    private Material _flightTrailMaterial;

    private bool _isInitialized;

    public Material PrimaryCrystalMaterial { get { return _primaryCrystalMaterial; } }
    public Material AccentCrystalMaterial { get { return _accentCrystalMaterial; } }
    public Material InnerCoreMaterial { get { return _innerCoreMaterial; } }
    public Material FlightTrailMaterial { get { return _flightTrailMaterial; } }

    public void Initialize()
    {
        if (_isInitialized == true)
        {
            return;
        }

        _kitePlateMesh = BuildKitePlateMesh();
        _bladeShardMesh = BuildBladeShardMesh();
        _spireNeedleMesh = BuildSpireNeedleMesh();
        _facetWedgeMesh = BuildFacetWedgeMesh();
        _prismCoreMesh = BuildPrismCoreMesh();

        BuildMaterials();
        _isInitialized = true;
    }

    public Mesh GetMesh(WardenMeshShape shape)
    {
        if (shape == WardenMeshShape.BladeShard)
        {
            return _bladeShardMesh;
        }

        if (shape == WardenMeshShape.SpireNeedle)
        {
            return _spireNeedleMesh;
        }

        if (shape == WardenMeshShape.FacetWedge)
        {
            return _facetWedgeMesh;
        }

        if (shape == WardenMeshShape.PrismCore)
        {
            return _prismCoreMesh;
        }

        return _kitePlateMesh;
    }

    public void ApplyEnrageTint(bool isEnraged)
    {
        if (_primaryCrystalMaterial == null || _accentCrystalMaterial == null || _innerCoreMaterial == null)
        {
            return;
        }

        if (isEnraged == true)
        {
            ApplyMaterialColors(
                _primaryCrystalMaterial,
                new Color(0.56f, 0.88f, 1.00f, 1f),
                new Color(0.32f, 0.72f, 1.00f, 1f) * 1.15f
            );
            ApplyMaterialColors(
                _accentCrystalMaterial,
                new Color(0.28f, 0.24f, 0.52f, 1f),
                new Color(0.68f, 0.28f, 1.00f, 1f) * 1.35f
            );
            ApplyMaterialColors(
                _innerCoreMaterial,
                new Color(0.84f, 0.45f, 1.00f, 1f),
                new Color(0.92f, 0.40f, 1.00f, 1f) * 3.1f
            );
        }
        else
        {
            ApplyMaterialColors(
                _primaryCrystalMaterial,
                new Color(0.62f, 0.90f, 0.98f, 1f),
                new Color(0.14f, 0.42f, 0.58f, 1f) * 0.65f
            );
            ApplyMaterialColors(
                _accentCrystalMaterial,
                new Color(0.20f, 0.28f, 0.46f, 1f),
                new Color(0.18f, 0.30f, 0.62f, 1f) * 0.70f
            );
            ApplyMaterialColors(
                _innerCoreMaterial,
                new Color(0.36f, 0.26f, 0.84f, 1f),
                new Color(0.42f, 0.34f, 1.00f, 1f) * 2.25f
            );
        }
    }

    public void Dispose()
    {
        DestroyAsset(_kitePlateMesh);
        DestroyAsset(_bladeShardMesh);
        DestroyAsset(_spireNeedleMesh);
        DestroyAsset(_facetWedgeMesh);
        DestroyAsset(_prismCoreMesh);

        DestroyAsset(_primaryCrystalMaterial);
        DestroyAsset(_accentCrystalMaterial);
        DestroyAsset(_innerCoreMaterial);
        DestroyAsset(_flightTrailMaterial);

        _kitePlateMesh = null;
        _bladeShardMesh = null;
        _spireNeedleMesh = null;
        _facetWedgeMesh = null;
        _prismCoreMesh = null;

        _primaryCrystalMaterial = null;
        _accentCrystalMaterial = null;
        _innerCoreMaterial = null;
        _flightTrailMaterial = null;
        _isInitialized = false;
    }

    private void BuildMaterials()
    {
        Shader litShader = Shader.Find("Universal Render Pipeline/Lit");
        if (litShader == null)
        {
            litShader = Shader.Find("Standard");
        }

        _primaryCrystalMaterial = new Material(litShader);
        _primaryCrystalMaterial.name = "Warden_CrystalPrimaryMat";
        _primaryCrystalMaterial.EnableKeyword("_EMISSION");
        SetFloatIfPresent(_primaryCrystalMaterial, SmoothnessId, 0.88f);
        SetFloatIfPresent(_primaryCrystalMaterial, MetallicId, 0.22f);

        _accentCrystalMaterial = new Material(litShader);
        _accentCrystalMaterial.name = "Warden_CrystalAccentMat";
        _accentCrystalMaterial.EnableKeyword("_EMISSION");
        SetFloatIfPresent(_accentCrystalMaterial, SmoothnessId, 0.82f);
        SetFloatIfPresent(_accentCrystalMaterial, MetallicId, 0.38f);

        _innerCoreMaterial = new Material(litShader);
        _innerCoreMaterial.name = "Warden_InnerCoreMat";
        _innerCoreMaterial.EnableKeyword("_EMISSION");
        SetFloatIfPresent(_innerCoreMaterial, SmoothnessId, 0.94f);
        SetFloatIfPresent(_innerCoreMaterial, MetallicId, 0.15f);

        Shader trailShader = Shader.Find("Sprites/Default");
        if (trailShader == null)
        {
            trailShader = Shader.Find("Universal Render Pipeline/Unlit");
        }

        _flightTrailMaterial = new Material(trailShader);
        _flightTrailMaterial.name = "Warden_FlightTrailMat";
        ApplyMaterialColors(_flightTrailMaterial, new Color(0.58f, 0.95f, 1.00f, 0.82f), Color.black);

        ApplyEnrageTint(false);
    }

    private Mesh BuildKitePlateMesh()
    {
        Vector3 top = new Vector3(0.00f, 0.56f, 0.00f);
        Vector3 right = new Vector3(0.36f, 0.14f, 0.00f);
        Vector3 bottom = new Vector3(0.00f, -0.56f, 0.00f);
        Vector3 left = new Vector3(-0.32f, 0.08f, 0.00f);
        Vector3 frontApex = new Vector3(0.02f, 0.10f, 0.15f);
        Vector3 backApex = new Vector3(-0.02f, 0.06f, -0.14f);

        Vector3[] verts = new Vector3[]
        {
            top, right, bottom, left, frontApex, backApex
        };

        int[] tris = new int[]
        {
            4, 0, 1,
            4, 1, 2,
            4, 2, 3,
            4, 3, 0,
            5, 1, 0,
            5, 2, 1,
            5, 3, 2,
            5, 0, 3
        };

        return CreateFlatShadedMesh("Warden_KitePlate", verts, tris);
    }

    private Mesh BuildBladeShardMesh()
    {
        Vector3 tip = new Vector3(0.00f, 0.68f, 0.00f);
        Vector3 upperRight = new Vector3(0.22f, 0.18f, 0.02f);
        Vector3 lowerRight = new Vector3(0.11f, -0.36f, -0.01f);
        Vector3 tail = new Vector3(-0.02f, -0.68f, 0.00f);
        Vector3 leftEdge = new Vector3(-0.18f, -0.02f, 0.00f);
        Vector3 frontRidge = new Vector3(0.02f, 0.04f, 0.12f);
        Vector3 backRidge = new Vector3(-0.02f, 0.02f, -0.11f);

        Vector3[] verts = new Vector3[]
        {
            tip, upperRight, lowerRight, tail, leftEdge, frontRidge, backRidge
        };

        int[] tris = new int[]
        {
            5, 0, 1,
            5, 1, 2,
            5, 2, 3,
            5, 3, 4,
            5, 4, 0,
            6, 1, 0,
            6, 2, 1,
            6, 3, 2,
            6, 4, 3,
            6, 0, 4
        };

        return CreateFlatShadedMesh("Warden_BladeShard", verts, tris);
    }

    private Mesh BuildSpireNeedleMesh()
    {
        Vector3 tip = new Vector3(0.00f, 0.78f, 0.00f);
        Vector3 basePoint = new Vector3(0.00f, -0.58f, 0.00f);
        Vector3 rFront = new Vector3(0.14f, -0.12f, 0.12f);
        Vector3 rBack = new Vector3(0.14f, -0.14f, -0.12f);
        Vector3 lBack = new Vector3(-0.13f, -0.12f, -0.12f);
        Vector3 lFront = new Vector3(-0.13f, -0.10f, 0.12f);

        Vector3[] verts = new Vector3[]
        {
            tip, basePoint, rFront, rBack, lBack, lFront
        };

        int[] tris = new int[]
        {
            0, 2, 5,
            0, 3, 2,
            0, 4, 3,
            0, 5, 4,
            1, 5, 2,
            1, 2, 3,
            1, 3, 4,
            1, 4, 5
        };

        return CreateFlatShadedMesh("Warden_SpireNeedle", verts, tris);
    }

    private Mesh BuildFacetWedgeMesh()
    {
        Vector3 topRight = new Vector3(0.32f, 0.48f, 0.04f);
        Vector3 topLeft = new Vector3(-0.24f, 0.36f, -0.02f);
        Vector3 midRight = new Vector3(0.38f, -0.08f, 0.00f);
        Vector3 botPoint = new Vector3(-0.18f, -0.52f, 0.00f);
        Vector3 frontMid = new Vector3(0.06f, 0.06f, 0.18f);
        Vector3 backMid = new Vector3(0.02f, 0.02f, -0.17f);

        Vector3[] verts = new Vector3[]
        {
            topRight, topLeft, midRight, botPoint, frontMid, backMid
        };

        int[] tris = new int[]
        {
            4, 0, 2,
            4, 2, 3,
            4, 3, 1,
            4, 1, 0,
            5, 2, 0,
            5, 3, 2,
            5, 1, 3,
            5, 0, 1
        };

        return CreateFlatShadedMesh("Warden_FacetWedge", verts, tris);
    }

    private Mesh BuildPrismCoreMesh()
    {
        Vector3 top = new Vector3(0.00f, 0.54f, 0.00f);
        Vector3 bottom = new Vector3(0.00f, -0.54f, 0.00f);
        Vector3 front = new Vector3(0.00f, 0.00f, 0.36f);
        Vector3 right = new Vector3(0.34f, 0.00f, 0.00f);
        Vector3 back = new Vector3(0.00f, 0.00f, -0.36f);
        Vector3 left = new Vector3(-0.34f, 0.00f, 0.00f);

        Vector3[] verts = new Vector3[]
        {
            top, bottom, front, right, back, left
        };

        int[] tris = new int[]
        {
            0, 3, 2,
            0, 4, 3,
            0, 5, 4,
            0, 2, 5,
            1, 2, 3,
            1, 3, 4,
            1, 4, 5,
            1, 5, 2
        };

        return CreateFlatShadedMesh("Warden_PrismCore", verts, tris);
    }

    private Mesh CreateFlatShadedMesh(string meshName, Vector3[] sourceVerts, int[] sourceTris)
    {
        int triVertCount = sourceTris.Length;
        Vector3[] flatVerts = new Vector3[triVertCount];
        int[] flatTris = new int[triVertCount];

        for (int i = 0; i < triVertCount; i++)
        {
            flatVerts[i] = sourceVerts[sourceTris[i]];
            flatTris[i] = i;
        }

        Mesh mesh = new Mesh();
        mesh.name = meshName;
        mesh.vertices = flatVerts;
        mesh.triangles = flatTris;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    private void ApplyMaterialColors(Material mat, Color baseColor, Color emissionColor)
    {
        if (mat == null)
        {
            return;
        }

        if (mat.HasProperty(BaseColorId) == true)
        {
            mat.SetColor(BaseColorId, baseColor);
        }

        if (mat.HasProperty(ColorId) == true)
        {
            mat.SetColor(ColorId, baseColor);
        }

        if (mat.HasProperty(EmissionColorId) == true)
        {
            mat.SetColor(EmissionColorId, emissionColor);
        }
    }

    private void SetFloatIfPresent(Material mat, int propId, float value)
    {
        if (mat != null && mat.HasProperty(propId) == true)
        {
            mat.SetFloat(propId, value);
        }
    }

    private void DestroyAsset(Object asset)
    {
        if (asset == null)
        {
            return;
        }

        if (Application.isPlaying == true)
        {
            Object.Destroy(asset);
        }
        else
        {
            Object.DestroyImmediate(asset);
        }
    }
}
