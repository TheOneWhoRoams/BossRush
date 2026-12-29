using UnityEngine;
using UnityEngine.Rendering;

public class PlayerMeleeHitVfx
{
    private const int SparkCount = 8;
    private const float BurstDuration = 0.24f;

    private GameObject _root;
    private Material _sparkMat;
    private MaterialPropertyBlock _propBlock;
    private int _baseColorId;
    private int _colorId;

    private Transform _flashTransform;
    private Renderer _flashRenderer;
    private readonly Transform[] _sparkTransforms = new Transform[SparkCount];
    private readonly Renderer[] _sparkRenderers = new Renderer[SparkCount];
    private readonly Vector3[] _sparkDirections = new Vector3[SparkCount];
    private readonly float[] _sparkSpeeds = new float[SparkCount];

    private bool _active;
    private float _timer;
    private Vector3 _origin;

    public void Initialize(string ownerName)
    {
        Dispose();
        _propBlock = new MaterialPropertyBlock();
        _baseColorId = Shader.PropertyToID("_BaseColor");
        _colorId = Shader.PropertyToID("_Color");

        Shader unlit = Shader.Find("Universal Render Pipeline/Unlit");
        if (unlit == null) { unlit = Shader.Find("Sprites/Default"); }
        if (unlit != null)
        {
            _sparkMat = new Material(unlit);
            _sparkMat.name = ownerName + "_HitSparkMat";
            if (_sparkMat.HasProperty("_Surface") == true) { _sparkMat.SetFloat("_Surface", 1f); }
            if (_sparkMat.HasProperty("_Blend") == true) { _sparkMat.SetFloat("_Blend", 0f); }
            if (_sparkMat.HasProperty("_ZWrite") == true) { _sparkMat.SetFloat("_ZWrite", 0f); }
            if (_sparkMat.HasProperty("_SrcBlend") == true) { _sparkMat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); }
            if (_sparkMat.HasProperty("_DstBlend") == true) { _sparkMat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha); }
            if (_sparkMat.HasProperty("_Cull") == true) { _sparkMat.SetFloat("_Cull", (float)CullMode.Off); }
            _sparkMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            _sparkMat.renderQueue = (int)RenderQueue.Transparent + 8;
        }

        _root = new GameObject(ownerName + "_MeleeHitSparks");
        _flashTransform = CreateCubeChild("HitFlash", out _flashRenderer);

        for (int i = 0; i < SparkCount; i++)
        {
            _sparkTransforms[i] = CreateCubeChild("Spark_" + i.ToString(), out _sparkRenderers[i]);
            float angle = (i / (float)SparkCount) * Mathf.PI * 2f;
            float lift = 0.25f + ((i % 3) * 0.24f);
            Vector3 dir = new Vector3(Mathf.Cos(angle), lift, Mathf.Sin(angle));
            dir.Normalize();
            _sparkDirections[i] = dir;
            _sparkSpeeds[i] = 4.2f + ((i % 4) * 1.15f);
        }

        Hide();
    }

    public void Hide()
    {
        _active = false;
        _timer = 0f;
        if (_root != null) { _root.SetActive(false); }
    }

    public void Dispose()
    {
        if (_root != null)
        {
            Object.Destroy(_root);
            _root = null;
        }

        if (_sparkMat != null)
        {
            Object.Destroy(_sparkMat);
            _sparkMat = null;
        }

        _active = false;
    }

    public void SpawnAt(Vector3 worldPosition)
    {
        if (_root == null) { return; }

        _origin = worldPosition;
        _timer = 0f;
        _active = true;
        _root.transform.position = worldPosition;
        _root.transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
        _root.SetActive(true);
        Tick(0.001f);
    }

    public void Tick(float dt)
    {
        if (_active == false || dt <= 0f) { return; }

        _timer = _timer + dt;
        if (_timer >= BurstDuration)
        {
            Hide();
            return;
        }

        float u = Mathf.Clamp01(_timer / BurstDuration);
        float invU = 1f - u;

        if (_flashTransform != null)
        {
            float flashU = Mathf.Clamp01(u / 0.35f);
            float flashScale = Mathf.Lerp(0.18f, 0.72f, flashU);
            float flashAlpha = (1f - flashU) * 0.92f;
            _flashTransform.localPosition = Vector3.zero;
            _flashTransform.localScale = new Vector3(flashScale, flashScale, flashScale);
            _flashTransform.localRotation = Quaternion.Euler(45f, 45f + (u * 90f), 0f);
            ApplyColor(_flashRenderer, new Color(1.0f, 0.86f, 0.48f, flashAlpha));
        }

        float gravityDrop = 5.5f * _timer * _timer;
        for (int i = 0; i < SparkCount; i++)
        {
            Transform spark = _sparkTransforms[i];
            if (spark == null) { continue; }

            Vector3 dir = _sparkDirections[i];
            float dist = _sparkSpeeds[i] * _timer * (1f - (0.35f * u));
            Vector3 localPos = (dir * dist) + (Vector3.down * gravityDrop);
            spark.localPosition = localPos;
            spark.localRotation = Quaternion.LookRotation(dir, Vector3.up);

            float len = Mathf.Lerp(0.36f, 0.08f, u);
            float thick = Mathf.Lerp(0.065f, 0.02f, u);
            spark.localScale = new Vector3(thick, thick, len);

            Color sparkColor = Color.Lerp(new Color(1.0f, 0.88f, 0.42f, invU), new Color(0.95f, 0.42f, 0.16f, invU * 0.8f), u);
            if ((i % 3) == 0)
            {
                sparkColor = Color.Lerp(new Color(0.72f, 0.56f, 0.38f, invU), new Color(0.38f, 0.28f, 0.18f, invU * 0.7f), u);
            }
            ApplyColor(_sparkRenderers[i], sparkColor);
        }
    }

    private Transform CreateCubeChild(string childName, out Renderer outRenderer)
    {
        GameObject obj = GameObject.CreatePrimitive(PrimitiveType.Cube);
        obj.name = childName;
        obj.transform.SetParent(_root.transform, false);

        Collider col = obj.GetComponent<Collider>();
        if (col != null) { Object.Destroy(col); }

        MeshRenderer mr = obj.GetComponent<MeshRenderer>();
        if (mr != null)
        {
            if (_sparkMat != null) { mr.sharedMaterial = _sparkMat; }
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
        }

        outRenderer = mr;
        return obj.transform;
    }

    private void ApplyColor(Renderer rend, Color color)
    {
        if (rend == null || _propBlock == null) { return; }
        _propBlock.Clear();
        _propBlock.SetColor(_baseColorId, color);
        _propBlock.SetColor(_colorId, color);
        rend.SetPropertyBlock(_propBlock);
    }
}
