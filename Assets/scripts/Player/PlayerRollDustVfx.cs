using UnityEngine;
using UnityEngine.Rendering;

public class PlayerRollDustVfx
{
    private const int DustPoolCount = 4;
    private const float DustLifetime = 0.28f;

    private GameObject _dustRoot;
    private Material _dustMaterial;
    private readonly Transform[] _dustTransforms = new Transform[DustPoolCount];
    private readonly Vector3[] _dustVelocities = new Vector3[DustPoolCount];
    private readonly float[] _dustTimers = new float[DustPoolCount];
    private readonly bool[] _dustActive = new bool[DustPoolCount];
    private bool _hasActiveDust;

    public void Initialize(string ownerName)
    {
        Dispose();

        _dustRoot = new GameObject(ownerName + "_RollSkidDust");
        Shader litShader = Shader.Find("Universal Render Pipeline/Lit");
        if (litShader == null)
        {
            litShader = Shader.Find("Standard");
        }

        if (litShader != null)
        {
            _dustMaterial = new Material(litShader);
            Color dustColor = new Color(0.76f, 0.74f, 0.70f, 1f);
            if (_dustMaterial.HasProperty("_BaseColor") == true)
            {
                _dustMaterial.SetColor("_BaseColor", dustColor);
            }

            if (_dustMaterial.HasProperty("_Color") == true)
            {
                _dustMaterial.SetColor("_Color", dustColor);
            }

            if (_dustMaterial.HasProperty("_Smoothness") == true)
            {
                _dustMaterial.SetFloat("_Smoothness", 0.08f);
            }
        }

        for (int i = 0; i < DustPoolCount; i++)
        {
            GameObject puff = GameObject.CreatePrimitive(PrimitiveType.Cube);
            puff.name = "SkidDust_" + i.ToString();
            puff.transform.SetParent(_dustRoot.transform, false);

            Collider col = puff.GetComponent<Collider>();
            if (col != null)
            {
                Object.Destroy(col);
            }

            MeshRenderer rend = puff.GetComponent<MeshRenderer>();
            if (rend != null)
            {
                if (_dustMaterial != null)
                {
                    rend.sharedMaterial = _dustMaterial;
                }

                rend.shadowCastingMode = ShadowCastingMode.Off;
                rend.receiveShadows = false;
            }

            puff.SetActive(false);
            _dustTransforms[i] = puff.transform;
            _dustActive[i] = false;
            _dustTimers[i] = 0f;
        }

        _hasActiveDust = false;
    }

    public void Hide()
    {
        _hasActiveDust = false;
        for (int i = 0; i < DustPoolCount; i++)
        {
            _dustActive[i] = false;
            _dustTimers[i] = 0f;
            if (_dustTransforms[i] != null)
            {
                _dustTransforms[i].gameObject.SetActive(false);
            }
        }
    }

    public void Dispose()
    {
        if (_dustRoot != null)
        {
            Object.Destroy(_dustRoot);
            _dustRoot = null;
        }

        if (_dustMaterial != null)
        {
            Object.Destroy(_dustMaterial);
            _dustMaterial = null;
        }

        for (int i = 0; i < DustPoolCount; i++)
        {
            _dustTransforms[i] = null;
            _dustActive[i] = false;
            _dustTimers[i] = 0f;
        }

        _hasActiveDust = false;
    }

    public void Tick(float dt)
    {
        if (dt <= 0f || _hasActiveDust == false)
        {
            return;
        }

        bool anyActive = false;
        for (int i = 0; i < DustPoolCount; i++)
        {
            if (_dustActive[i] == false || _dustTransforms[i] == null)
            {
                continue;
            }

            _dustTimers[i] = _dustTimers[i] + dt;
            if (_dustTimers[i] >= DustLifetime)
            {
                _dustActive[i] = false;
                _dustTransforms[i].gameObject.SetActive(false);
                continue;
            }

            anyActive = true;
            float u = Mathf.Clamp01(_dustTimers[i] / DustLifetime);
            _dustVelocities[i] = Vector3.Lerp(_dustVelocities[i], Vector3.zero, Mathf.Clamp01(dt * 7.5f));
            _dustTransforms[i].position = _dustTransforms[i].position + (_dustVelocities[i] * dt);
            _dustTransforms[i].Rotate(new Vector3(140f, 190f, 110f) * dt, Space.Self);

            float scale;
            if (u < 0.28f)
            {
                scale = Mathf.Lerp(0.08f, 0.20f, u / 0.28f);
            }
            else
            {
                scale = Mathf.Lerp(0.20f, 0.01f, (u - 0.28f) / 0.72f);
            }

            _dustTransforms[i].localScale = new Vector3(scale, scale * 0.65f, scale);
        }

        _hasActiveDust = anyActive;
    }

    public void SpawnTouchdownDust(Transform playerTransform, Vector3 rollDirection)
    {
        if (playerTransform == null)
        {
            return;
        }

        // Spawn directly at grounded boot level (not the previous frame's mid-air tucked foot pivots)
        Vector3 spawnOrigin = new Vector3(
            playerTransform.position.x,
            playerTransform.position.y - 0.94f,
            playerTransform.position.z
        );

        Vector3 forward = rollDirection;
        forward.y = 0f;
        if (forward.sqrMagnitude > 0.001f)
        {
            forward.Normalize();
        }
        else
        {
            forward = playerTransform.forward;
            forward.y = 0f;
            if (forward.sqrMagnitude > 0.001f)
            {
                forward.Normalize();
            }
            else
            {
                forward = Vector3.forward;
            }
        }

        Vector3 right = Vector3.Cross(Vector3.up, forward).normalized;

        for (int i = 0; i < DustPoolCount; i++)
        {
            Transform puff = _dustTransforms[i];
            if (puff == null)
            {
                continue;
            }

            float sideSign = -1f;
            if ((i % 2) == 1)
            {
                sideSign = 1f;
            }

            float spreadScale = 1.0f;
            if (i >= 2)
            {
                spreadScale = 1.55f;
            }

            Vector3 offset = (right * (sideSign * 0.22f * spreadScale)) + (forward * (0.12f - (0.14f * i)));
            puff.position = spawnOrigin + offset;
            puff.rotation = Quaternion.Euler(i * 35f, i * 65f, i * 25f);
            puff.localScale = new Vector3(0.08f, 0.06f, 0.08f);
            puff.gameObject.SetActive(true);

            _dustVelocities[i] = (right * (sideSign * (1.3f + (0.35f * spreadScale))))
                + (forward * (-1.3f - (0.25f * i)))
                + (Vector3.up * (0.48f + (0.18f * (i % 2))));
            _dustTimers[i] = 0f;
            _dustActive[i] = true;
            _hasActiveDust = true;
        }
    }
}
