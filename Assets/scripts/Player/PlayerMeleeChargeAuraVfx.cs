using UnityEngine;

public class PlayerMeleeChargeAuraVfx
{
    private const int AuraCount = 6;
    private const float ChargeFlashDuration = 0.20f;

    private GameObject _auraRoot;
    private readonly PlayerMeleeVfxSlot[] _aura = new PlayerMeleeVfxSlot[AuraCount];

    private bool _wasFullyCharged;
    private float _auraSpin;
    private float _flashTimer;

    public void Initialize(PlayerMeleeVfxPool pool, Material unlitMat)
    {
        _auraRoot = pool.CreatePool(null, "ChargeAuraPool", "AuraShard_", _aura, unlitMat, null);
        ResetState();
    }

    public void HideOnly()
    {
        if (_auraRoot != null && _auraRoot.activeSelf == true)
        {
            _auraRoot.SetActive(false);
        }
    }

    public void ResetState()
    {
        _wasFullyCharged = false;
        _flashTimer = 0f;
        HideOnly();
    }

    public void ClearFullFlagAndHide()
    {
        HideOnly();
        _wasFullyCharged = false;
    }

    public void ClearReferences()
    {
        _auraRoot = null;
        _wasFullyCharged = false;
        _flashTimer = 0f;
    }

    public void UpdateChargeAura(
        PlayerMeleeVfxPool pool,
        float dt,
        Transform rightHandPivot,
        Transform playerTransform,
        float chargeProgress,
        bool isFull,
        float trembleTime)
    {
        if (_auraRoot == null || rightHandPivot == null)
        {
            return;
        }

        if (_auraRoot.activeSelf == false)
        {
            _auraRoot.SetActive(true);
        }

        if (isFull == true && _wasFullyCharged == false)
        {
            _flashTimer = ChargeFlashDuration;
        }

        _wasFullyCharged = isFull;

        float flash = 0f;
        float spin = Mathf.Lerp(120f, 410f, chargeProgress);
        if (_flashTimer > 0f)
        {
            _flashTimer = Mathf.Max(0f, _flashTimer - dt);
            flash = Mathf.Sin((1f - (_flashTimer / ChargeFlashDuration)) * Mathf.PI);
        }

        if (isFull == true)
        {
            spin = 480f;
        }

        _auraSpin = _auraSpin + (spin * dt);
        _auraRoot.transform.position = rightHandPivot.TransformPoint(new Vector3(0f, 0f, 1.42f));
        if (playerTransform != null)
        {
            _auraRoot.transform.rotation = playerTransform.rotation;
        }

        float baseR = Mathf.Lerp(0.74f, 0.42f, chargeProgress) + (0.36f * flash);
        float boost = 1f + (0.65f * flash);
        if (isFull == true)
        {
            baseR = baseR + (Mathf.Sin(trembleTime * 0.45f) * 0.045f);
        }

        Color auraCol = Color.Lerp(
            new Color(0.30f, 0.94f, 1.0f, 0.90f),
            new Color(1.0f, 0.85f, 0.24f, 0.96f),
            chargeProgress
        );
        if (isFull == true)
        {
            auraCol = Color.Lerp(auraCol, new Color(1.0f, 0.97f, 0.72f, 1.0f), 0.25f + (0.65f * flash));
        }

        for (int i = 0; i < AuraCount; i++)
        {
            if (_aura[i].Transform == null)
            {
                continue;
            }

            float deg = _auraSpin + (i * (360f / AuraCount));
            float rad = deg * Mathf.Deg2Rad;
            float r = baseR;
            float tiltX = 16f;
            Color col = auraCol;

            if ((i % 2) == 1)
            {
                r = baseR * 0.78f;
                tiltX = -16f;
                col = Color.Lerp(auraCol, new Color(0.62f, 0.98f, 1.0f, 0.94f), 0.35f);
            }

            pool.SetSlot(
                _aura[i],
                new Vector3(Mathf.Cos(rad) * r, Mathf.Sin(rad) * r, 0f),
                Quaternion.Euler(tiltX, 0f, deg + 90f),
                new Vector3(0.28f * boost, 0.055f * boost, 0.055f * boost),
                col
            );
        }
    }
}
