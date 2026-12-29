using UnityEngine;
using UnityEngine.Rendering;

public class PlayerMeleeVfxPool
{
    private const int SlashCount = 7;
    private const float LightSlashDuration = 0.17f;
    private const float HeavySlashDuration = 0.28f;

    private GameObject _vfxRoot;
    private GameObject _slashRoot;
    private Material _unlitMat;
    private Material _stoneMat;
    private MaterialPropertyBlock _propBlock;
    private int _baseColorId;
    private int _colorId;

    private readonly PlayerMeleeVfxSlot[] _slash = new PlayerMeleeVfxSlot[SlashCount];
    private readonly PlayerMeleeChargeAuraVfx _chargeAuraVfx = new PlayerMeleeChargeAuraVfx();
    private readonly PlayerMeleeGroundImpactVfx _groundImpactVfx = new PlayerMeleeGroundImpactVfx();

    private bool _slashActive;
    private bool _slashVertical;
    private bool _slashRightToLeft;
    private float _slashTimer;
    private float _slashDuration;
    private float _slashCharge;

    public void Initialize(string ownerName)
    {
        Dispose();
        _propBlock = new MaterialPropertyBlock();
        _baseColorId = Shader.PropertyToID("_BaseColor");
        _colorId = Shader.PropertyToID("_Color");
        CreateMaterials(ownerName);

        _vfxRoot = new GameObject(ownerName + "_MeleeVfx");
        _slashRoot = CreatePool(null, "SlashArcPool", "SlashSeg_", _slash, _unlitMat, null);
        _chargeAuraVfx.Initialize(this, _unlitMat);
        _groundImpactVfx.Initialize(this, _unlitMat, _stoneMat);
        HideAll();
    }

    public void HideAll()
    {
        _chargeAuraVfx.ResetState();
        _slashActive = false;
        _slashTimer = 0f;

        if (_slashRoot != null)
        {
            _slashRoot.SetActive(false);
        }

        _groundImpactVfx.Hide();
    }

    public void HideAuraOnly()
    {
        _chargeAuraVfx.HideOnly();
    }

    public void ResetChargeAuraState()
    {
        _chargeAuraVfx.ResetState();
    }

    public void ClearChargeFullFlagAndHideAura()
    {
        _chargeAuraVfx.ClearFullFlagAndHide();
    }

    public void Dispose()
    {
        if (_vfxRoot != null)
        {
            Object.Destroy(_vfxRoot);
            _vfxRoot = null;
        }

        if (_unlitMat != null)
        {
            Object.Destroy(_unlitMat);
            _unlitMat = null;
        }

        if (_stoneMat != null)
        {
            Object.Destroy(_stoneMat);
            _stoneMat = null;
        }

        _slashRoot = null;
        _slashActive = false;
        _chargeAuraVfx.ClearReferences();
        _groundImpactVfx.ClearReferences();
    }

    public void TickVfx(float dt)
    {
        if (dt <= 0f)
        {
            return;
        }

        if (_slashActive == true)
        {
            TickSlashArc(dt);
        }

        _groundImpactVfx.Tick(this, dt);
    }

    public void SpawnGroundImpact(Vector3 worldImpactPos, float chargeRatio)
    {
        _groundImpactVfx.SpawnGroundImpact(this, worldImpactPos, chargeRatio);
    }

    public void UpdateChargeAura(
        float dt,
        Transform rightHandPivot,
        Transform playerTransform,
        float chargeProgress,
        bool isFull,
        float trembleTime)
    {
        _chargeAuraVfx.UpdateChargeAura(this, dt, rightHandPivot, playerTransform, chargeProgress, isFull, trembleTime);
    }

    public void TriggerSlashArc(Transform playerTransform, PlayerAttackKind kind, bool rightToLeft, float chargeRatio)
    {
        if (_slashRoot == null || playerTransform == null)
        {
            return;
        }

        _slashVertical = kind == PlayerAttackKind.OverheadHeavy;
        _slashRightToLeft = rightToLeft;
        _slashCharge = Mathf.Clamp01(chargeRatio);
        _slashTimer = 0f;
        _slashActive = true;
        _slashDuration = LightSlashDuration;

        float yOff = -0.05f;
        if (_slashVertical == true)
        {
            _slashDuration = HeavySlashDuration;
            yOff = 0.05f;
        }

        Vector3 fwd = playerTransform.forward;
        fwd.y = 0f;
        if (fwd.sqrMagnitude > 0.001f)
        {
            fwd.Normalize();
        }
        else
        {
            fwd = Vector3.forward;
        }

        _slashRoot.transform.position = playerTransform.position + (Vector3.up * yOff) + (fwd * 0.12f);
        _slashRoot.transform.rotation = Quaternion.LookRotation(fwd, Vector3.up);
        _slashRoot.SetActive(true);
        TickSlashArc(0.001f);
    }

    internal GameObject CreatePool(
        Transform existingParent,
        string groupName,
        string prefix,
        PlayerMeleeVfxSlot[] slots,
        Material primaryMat,
        Material altMat)
    {
        Transform parent = existingParent;
        GameObject grp = null;
        if (parent == null)
        {
            grp = new GameObject(groupName);
            grp.transform.SetParent(_vfxRoot.transform, false);
            parent = grp.transform;
        }

        for (int i = 0; i < slots.Length; i++)
        {
            GameObject obj = GameObject.CreatePrimitive(PrimitiveType.Cube);
            obj.name = prefix + i.ToString();
            obj.transform.SetParent(parent, false);

            Collider col = obj.GetComponent<Collider>();
            if (col != null)
            {
                Object.Destroy(col);
            }

            MeshRenderer mr = obj.GetComponent<MeshRenderer>();
            if (mr != null)
            {
                Material chosen = primaryMat;
                if (altMat != null && (i % 2) == 1)
                {
                    chosen = altMat;
                }

                if (chosen != null)
                {
                    mr.sharedMaterial = chosen;
                }

                mr.shadowCastingMode = ShadowCastingMode.Off;
                mr.receiveShadows = false;
            }

            slots[i].Transform = obj.transform;
            slots[i].Renderer = mr;
        }

        return grp;
    }

    internal void SetSlot(PlayerMeleeVfxSlot slot, Vector3 pos, Quaternion rot, Vector3 scale, Color color)
    {
        slot.Transform.localPosition = pos;
        slot.Transform.localRotation = rot;
        slot.Transform.localScale = scale;
        ApplyColor(slot.Renderer, color);
    }

    internal void ApplyColor(Renderer rend, Color color)
    {
        if (rend == null || _propBlock == null)
        {
            return;
        }

        _propBlock.Clear();
        _propBlock.SetColor(_baseColorId, color);
        _propBlock.SetColor(_colorId, color);
        rend.SetPropertyBlock(_propBlock);
    }

    private void TickSlashArc(float dt)
    {
        _slashTimer = _slashTimer + dt;
        if (_slashTimer >= _slashDuration)
        {
            _slashActive = false;
            if (_slashRoot != null)
            {
                _slashRoot.SetActive(false);
            }

            return;
        }

        float u = Mathf.Clamp01(_slashTimer / _slashDuration);
        float front = Mathf.Clamp01(0.35f + (u * 2.2f));
        float r = 1.88f;
        if (_slashVertical == true)
        {
            r = Mathf.Lerp(1.92f, 2.22f, _slashCharge);
        }

        r = r * (1f + (0.07f * u));

        for (int i = 0; i < SlashCount; i++)
        {
            if (_slash[i].Transform == null)
            {
                continue;
            }

            float segT = (float)i / (float)(SlashCount - 1);
            if (segT > front)
            {
                _slash[i].Transform.gameObject.SetActive(false);
                continue;
            }

            _slash[i].Transform.gameObject.SetActive(true);
            float fade = Mathf.Clamp01((u - (segT * 0.35f)) / 0.65f);
            float alpha = (1f - fade) * Mathf.Lerp(0.34f, 0.96f, segT);
            float taper = Mathf.Sin(((segT * 0.84f) + 0.10f) * Mathf.PI) * (1f - (fade * 0.55f));
            UpdateSlashSegment(i, segT, r, alpha, taper);
        }
    }

    private void UpdateSlashSegment(int index, float segT, float r, float alpha, float taper)
    {
        if (_slashVertical == true)
        {
            float deg = Mathf.Lerp(-82f, 36f, segT);
            float rad = deg * Mathf.Deg2Rad;
            Color unc = Color.Lerp(new Color(0.45f, 0.90f, 1.0f, alpha), new Color(0.92f, 0.98f, 1.0f, alpha), segT);
            Color chg = Color.Lerp(new Color(0.48f, 0.96f, 0.88f, alpha), new Color(1.0f, 0.88f, 0.28f, alpha), segT);
            SetSlot(
                _slash[index],
                new Vector3(0f, -Mathf.Sin(rad) * r, Mathf.Cos(rad) * r),
                Quaternion.Euler(deg, 0f, 0f),
                new Vector3(Mathf.Lerp(0.055f, 0.095f, _slashCharge), 0.72f, Mathf.Lerp(0.50f, 0.78f, _slashCharge) * taper),
                Color.Lerp(unc, chg, _slashCharge)
            );
            return;
        }

        float horizDeg = Mathf.Lerp(-76f, 76f, segT);
        if (_slashRightToLeft == true)
        {
            horizDeg = Mathf.Lerp(76f, -76f, segT);
        }

        float horizRad = horizDeg * Mathf.Deg2Rad;
        SetSlot(
            _slash[index],
            new Vector3(Mathf.Sin(horizRad) * r, 0f, Mathf.Cos(horizRad) * r),
            Quaternion.Euler(0f, horizDeg, 0f),
            new Vector3(0.80f, 0.036f, 0.48f * taper),
            Color.Lerp(new Color(0.46f, 0.90f, 1.0f, alpha), new Color(0.92f, 0.97f, 1.0f, alpha), segT)
        );
    }

    private void CreateMaterials(string ownerName)
    {
        Shader unlit = Shader.Find("Universal Render Pipeline/Unlit");
        if (unlit == null)
        {
            unlit = Shader.Find("Sprites/Default");
        }

        if (unlit != null)
        {
            _unlitMat = new Material(unlit);
            _unlitMat.name = ownerName + "_MeleeUnlitMat";
            SetMatFloat(_unlitMat, "_Surface", 1f);
            SetMatFloat(_unlitMat, "_Blend", 0f);
            SetMatFloat(_unlitMat, "_ZWrite", 0f);
            SetMatFloat(_unlitMat, "_SrcBlend", (float)BlendMode.SrcAlpha);
            SetMatFloat(_unlitMat, "_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            SetMatFloat(_unlitMat, "_Cull", (float)CullMode.Off);
            _unlitMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            _unlitMat.renderQueue = (int)RenderQueue.Transparent + 6;
        }

        Shader lit = Shader.Find("Universal Render Pipeline/Lit");
        if (lit == null)
        {
            lit = Shader.Find("Standard");
        }

        if (lit != null)
        {
            _stoneMat = new Material(lit);
            _stoneMat.name = ownerName + "_MeleeStoneMat";
            Color col = new Color(0.60f, 0.57f, 0.52f, 1f);
            if (_stoneMat.HasProperty("_BaseColor") == true)
            {
                _stoneMat.SetColor("_BaseColor", col);
            }

            if (_stoneMat.HasProperty("_Color") == true)
            {
                _stoneMat.SetColor("_Color", col);
            }

            SetMatFloat(_stoneMat, "_Smoothness", 0.08f);
        }
    }

    private void SetMatFloat(Material mat, string prop, float val)
    {
        if (mat.HasProperty(prop) == true)
        {
            mat.SetFloat(prop, val);
        }
    }
}
