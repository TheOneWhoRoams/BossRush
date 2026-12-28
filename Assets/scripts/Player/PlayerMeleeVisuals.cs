using UnityEngine;
using UnityEngine.Rendering;

public struct PlayerMeleeRig
{
    public Transform PlayerTransform, TorsoPivot, HeadPivot, ScarfTailPivot;
    public Transform LeftHandPivot, RightHandPivot, LeftFootPivot, RightFootPivot, WeaponPivot;
    public Vector3 TorsoRestPos, HeadRestPos, LeftHandRestPos, RightHandRestPos;
    public Vector3 LeftFootRestPos, RightFootRestPos, SwordIdleEuler, AttackHandOffset;
    public Quaternion ScarfRestRot;
    public float AttackSnapSpeed;
}

public class PlayerMeleeVisuals
{
    private struct VfxSlot { public Transform T; public Renderer R; }

    private const int SlashCount = 7, AuraCount = 6, ImpactRingCount = 12, ImpactShardCount = 8;
    private const float LightSlashDuration = 0.17f, HeavySlashDuration = 0.28f;
    private const float ChargeFlashDuration = 0.20f, ImpactDuration = 0.36f;

    private GameObject _vfxRoot, _slashRoot, _auraRoot, _impactRoot;
    private Material _unlitMat, _stoneMat;
    private MaterialPropertyBlock _propBlock;
    private int _baseColorId, _colorId;

    private readonly VfxSlot[] _slash = new VfxSlot[SlashCount];
    private readonly VfxSlot[] _aura = new VfxSlot[AuraCount];
    private readonly VfxSlot[] _ring = new VfxSlot[ImpactRingCount];
    private readonly VfxSlot[] _shards = new VfxSlot[ImpactShardCount];
    private readonly Vector3[] _shardVel = new Vector3[ImpactShardCount];

    private PlayerMeleePhase _lastPhase;
    private bool _wasFullyCharged, _slashActive, _slashVertical, _slashRightToLeft, _impactActive;
    private float _trembleTime, _auraSpin, _flashTimer, _slashTimer, _slashDuration, _slashCharge;
    private float _impactTimer, _impactScale, _impactCharge;

    public void Initialize(string ownerName)
    {
        Dispose();
        _propBlock = new MaterialPropertyBlock();
        _baseColorId = Shader.PropertyToID("_BaseColor");
        _colorId = Shader.PropertyToID("_Color");
        CreateMaterials(ownerName);

        _vfxRoot = new GameObject(ownerName + "_MeleeVfx");
        _slashRoot = CreatePool(null, "SlashArcPool", "SlashSeg_", _slash, _unlitMat, null);
        _auraRoot = CreatePool(null, "ChargeAuraPool", "AuraShard_", _aura, _unlitMat, null);
        _impactRoot = CreatePool(null, "GroundImpactPool", "ShockRing_", _ring, _unlitMat, null);
        CreatePool(_impactRoot.transform, null, "ImpactShard_", _shards, _stoneMat, _unlitMat);
        HideAll();
    }

    public void HideAll()
    {
        NotifyAttackInactive();
        _slashActive = false; _slashTimer = 0f; _impactActive = false; _impactTimer = 0f;
        if (_slashRoot != null) { _slashRoot.SetActive(false); }
        if (_impactRoot != null) { _impactRoot.SetActive(false); }
    }

    public void NotifyAttackInactive()
    {
        _lastPhase = PlayerMeleePhase.None; _wasFullyCharged = false; _flashTimer = 0f;
        if (_auraRoot != null && _auraRoot.activeSelf == true) { _auraRoot.SetActive(false); }
    }

    public void Dispose()
    {
        if (_vfxRoot != null) { Object.Destroy(_vfxRoot); _vfxRoot = null; }
        if (_unlitMat != null) { Object.Destroy(_unlitMat); _unlitMat = null; }
        if (_stoneMat != null) { Object.Destroy(_stoneMat); _stoneMat = null; }
        _slashRoot = null; _auraRoot = null; _impactRoot = null; _slashActive = false; _impactActive = false;
    }

    public void SpawnGroundImpact(Vector3 worldImpactPos, float chargeRatio)
    {
        if (_impactRoot == null) { return; }
        _impactCharge = Mathf.Clamp01(chargeRatio);
        _impactScale = Mathf.Lerp(1.0f, 1.85f, _impactCharge);
        _impactTimer = 0f; _impactActive = true;
        _impactRoot.transform.position = worldImpactPos;
        _impactRoot.transform.rotation = Quaternion.identity;
        _impactRoot.SetActive(true);
        for (int i = 0; i < ImpactShardCount; i++)
        {
            if (_shards[i].T == null) { continue; }
            float rad = ((i * 45f) + ((i % 2) * 14f)) * Mathf.Deg2Rad;
            Vector3 dir = new Vector3(Mathf.Sin(rad), 0f, Mathf.Cos(rad));
            _shards[i].T.localPosition = (dir * (0.22f * _impactScale)) + new Vector3(0f, 0.08f, 0f);
            _shards[i].T.localRotation = Quaternion.Euler(i * 42f, i * 68f, i * 29f);
            _shardVel[i] = (dir * (Mathf.Lerp(2.4f, 4.1f, (i % 3) * 0.5f) * _impactScale)) + (Vector3.up * (Mathf.Lerp(2.0f, 3.6f, (i + 1) % 2) * _impactScale));
        }
        TickGroundImpact(0.001f);
    }

    public void TickVfx(float dt)
    {
        if (dt <= 0f) { return; }
        if (_slashActive == true) { TickSlashArc(dt); }
        if (_impactActive == true) { TickGroundImpact(dt); }
    }

    public void AnimateAttack(float dt, PlayerCombat combat, ref PlayerMeleeRig rig)
    {
        if (combat == null) { NotifyAttackInactive(); return; }
        PlayerMeleePhase phase = combat.ActiveMeleePhase;
        PlayerAttackKind kind = combat.ActiveAttackKind;
        if (phase == PlayerMeleePhase.Active && _lastPhase != PlayerMeleePhase.Active) { TriggerSlashArc(ref rig, kind, combat.IsActiveSwingRightToLeft, combat.HeavyChargeProgress); }
        Vector3 pivotPos = Vector3.zero; Quaternion pivotRot = Quaternion.identity;
        if (rig.WeaponPivot != null) { pivotPos = rig.WeaponPivot.localPosition; pivotRot = rig.WeaponPivot.localRotation; }
        Vector3 axePos = pivotPos + (pivotRot * rig.AttackHandOffset);
        if (kind == PlayerAttackKind.OverheadHeavy) { AnimateHeavy(dt, combat, phase, axePos, pivotRot, ref rig); }
        else { if (_auraRoot != null && _auraRoot.activeSelf == true) { _auraRoot.SetActive(false); } AnimateLight(dt, combat, phase, axePos, pivotRot, ref rig); }
        _lastPhase = phase;
    }

    private void AnimateLight(float dt, PlayerCombat combat, PlayerMeleePhase phase, Vector3 axePos, Quaternion pivotRot, ref PlayerMeleeRig rig)
    {
        float dir = 1f;
        if (combat.IsActiveSwingRightToLeft == true) { dir = -1f; }
        float p = Mathf.Clamp01(combat.ActivePhaseProgress);
        float s = Mathf.Clamp01(combat.ActiveSwingBlend);
        float blend = Mathf.Clamp01(22f * dt), snap = Mathf.Clamp01(rig.AttackSnapSpeed * dt);

        if (phase == PlayerMeleePhase.Windup)
        {
            float c = Mathf.SmoothStep(0f, 1f, p);
            SetBody(ref rig, new Vector3(-dir * 0.05f * c, -0.03f * c, -0.06f * c), new Vector3(-6f * c, -dir * 34f * c, dir * 6f * c), new Vector3(-dir * 0.02f * c, -0.02f * c, 0.02f * c), new Vector3(4f * c, dir * 12f * c, -dir * 6f * c), blend);
            SetHands(ref rig, axePos + new Vector3(-dir * 0.14f * c, 0.06f * c, -0.22f * c), pivotRot * Quaternion.Euler(-8f * c, -dir * 14f * c, dir * 8f * c), rig.LeftHandRestPos + new Vector3(dir * 0.16f * c, 0.10f * c, 0.34f * c), Quaternion.Euler(-22f * c, dir * 24f * c, 14f * c), snap, blend);
            SetFeetAndScarf(ref rig, rig.RightFootRestPos.x + (0.06f * c), -dir * 0.16f * c, dir * 0.16f * c, 10f * c, new Vector3(18f * c, dir * 26f * c, -dir * 10f * c), blend);
        }
        else if (phase == PlayerMeleePhase.Active)
        {
            SetBody(ref rig, new Vector3(dir * 0.06f * s, -0.05f * Mathf.Sin(s * Mathf.PI), Mathf.Lerp(-0.06f, 0.12f, s)), new Vector3(Mathf.Lerp(-6f, 16f, s), Mathf.Lerp(-dir * 34f, dir * 42f, s), Mathf.Lerp(dir * 6f, -dir * 10f, s)), new Vector3(dir * 0.03f * s, -0.03f * s, 0.08f * s), new Vector3(8f * s, Mathf.Lerp(dir * 12f, -dir * 10f, s), -dir * 5f * s), snap);
            Vector3 lPos = Vector3.Lerp(rig.LeftHandRestPos + new Vector3(dir * 0.16f, 0.10f, 0.34f), rig.LeftHandRestPos + new Vector3(-0.18f, 0.04f, -0.34f), s);
            SetHands(ref rig, axePos, pivotRot, lPos, Quaternion.Euler(Mathf.Lerp(-22f, 38f, s), Mathf.Lerp(dir * 24f, -dir * 32f, s), 18f), snap, snap);
            SetFeetAndScarf(ref rig, rig.RightFootRestPos.x + 0.08f, -dir * 0.20f, dir * 0.20f, 14f, new Vector3(34f, -dir * 38f * s, dir * 16f * s), snap);
        }
        else
        {
            float yaw = Mathf.Lerp(dir * 42f, dir * 46f, Mathf.Clamp01(p / 0.25f));
            if (p >= 0.25f) { yaw = Mathf.Lerp(dir * 46f, dir * 16f, Mathf.SmoothStep(0f, 1f, (p - 0.25f) / 0.75f)); }
            float b = Mathf.SmoothStep(0f, 1f, p);
            SetBody(ref rig, Vector3.Lerp(new Vector3(dir * 0.05f, -0.02f, 0.10f), Vector3.zero, b), new Vector3(Mathf.Lerp(16f, 4f, b), yaw, Mathf.Lerp(-dir * 10f, 0f, b)), Vector3.Lerp(new Vector3(dir * 0.02f, -0.02f, 0.06f), Vector3.zero, b), new Vector3(Mathf.Lerp(8f, 0f, b), Mathf.Lerp(-dir * 10f, 0f, b), 0f), blend);
            SetHands(ref rig, Vector3.Lerp(axePos, rig.RightHandRestPos, b), Quaternion.Slerp(pivotRot, Quaternion.Euler(rig.SwordIdleEuler), b), Vector3.Lerp(rig.LeftHandRestPos + new Vector3(-0.18f, 0.04f, -0.34f), rig.LeftHandRestPos, b), Quaternion.Slerp(Quaternion.Euler(38f, -dir * 32f, 18f), Quaternion.identity, b), blend, blend);
            SetFeetAndScarf(ref rig, rig.RightFootRestPos.x + (0.08f * (1f - b)), -dir * 0.20f * (1f - b), dir * 0.20f * (1f - b), 14f * (1f - b), new Vector3(Mathf.Lerp(28f, 8f, b), -dir * 26f * (1f - b), 0f), blend);
        }
    }

    private void AnimateHeavy(float dt, PlayerCombat combat, PlayerMeleePhase phase, Vector3 axePos, Quaternion pivotRot, ref PlayerMeleeRig rig)
    {
        if (phase != PlayerMeleePhase.Charging)
        {
            if (_auraRoot != null && _auraRoot.activeSelf == true) { _auraRoot.SetActive(false); }
            _wasFullyCharged = false;
        }

        float p = Mathf.Clamp01(combat.ActivePhaseProgress), c = Mathf.Clamp01(combat.HeavyChargeProgress);
        float blend = Mathf.Clamp01(20f * dt), snap = Mathf.Clamp01(rig.AttackSnapSpeed * dt);
        Quaternion idleRot = Quaternion.Euler(rig.SwordIdleEuler), vertRot = pivotRot * Quaternion.Euler(0f, 0f, 90f), leftVertRot = pivotRot * Quaternion.Euler(0f, 0f, -90f);
        Vector3 lowerGrip = axePos + (vertRot * new Vector3(0f, 0.10f, -0.18f));

        if (phase == PlayerMeleePhase.Windup)
        {
            float h = Mathf.SmoothStep(0f, 1f, p);
            SetBody(ref rig, new Vector3(0f, 0.05f * h, -0.04f * h), new Vector3(-14f * h, 0f, 0f), new Vector3(0f, 0.04f * h, -0.03f * h), new Vector3(-10f * h, 0f, 0f), blend);
            SetHands(ref rig, Vector3.Lerp(rig.RightHandRestPos, new Vector3(0.11f, 1.18f, 0.06f), h), Quaternion.Slerp(idleRot, Quaternion.Euler(-118f, 0f, 90f), h), Vector3.Lerp(rig.LeftHandRestPos, new Vector3(-0.09f, 1.04f, 0.16f), h), Quaternion.Slerp(Quaternion.identity, Quaternion.Euler(-118f, 0f, -90f), h), snap, snap);
            SetFeetAndScarf(ref rig, Mathf.Lerp(0.22f, 0.28f, h), 0.10f * h, -0.10f * h, 12f * h, new Vector3(16f * h, 0f, 0f), blend);
        }
        else if (phase == PlayerMeleePhase.Charging) { AnimateHeavyCharging(dt, c, combat.IsHeavyFullyCharged, ref rig); }
        else if (phase == PlayerMeleePhase.Active)
        {
            float s = Mathf.Clamp01(combat.ActiveSwingBlend), dropY = Mathf.Lerp(0.03f, -0.09f, s);
            SetBody(ref rig, new Vector3(0f, dropY, Mathf.Lerp(-0.06f, 0.14f, s)), new Vector3(Mathf.Lerp(-18f, 30f, s), 0f, 0f), new Vector3(0f, dropY * 0.9f, Mathf.Lerp(-0.04f, 0.22f, s)), new Vector3(Mathf.Lerp(-10f, 24f, s), 0f, 0f), snap);
            SetHands(ref rig, axePos, vertRot, lowerGrip, leftVertRot, snap, snap);
            SetFeetAndScarf(ref rig, 0.28f, 0.16f, -0.16f, 12f, new Vector3(Mathf.Lerp(26f, 48f, s), 0f, 0f), snap);
        }
        else
        {
            float lift = 0f, recoil = 0f;
            if (p < 0.38f) { recoil = Mathf.Sin((p / 0.38f) * Mathf.PI) * 0.025f; }
            else { lift = Mathf.SmoothStep(0f, 1f, (p - 0.38f) / 0.62f); }
            SetBody(ref rig, Vector3.Lerp(new Vector3(0f, -0.09f - recoil, 0.14f), Vector3.zero, lift), new Vector3(Mathf.Lerp(32f, 0f, lift), 0f, 0f), Vector3.Lerp(new Vector3(0f, -0.09f - recoil, 0.22f), Vector3.zero, lift), new Vector3(Mathf.Lerp(26f, 0f, lift), 0f, 0f), blend);
            SetHands(ref rig, Vector3.Lerp(axePos, rig.RightHandRestPos, lift), Quaternion.Slerp(vertRot, idleRot, lift), Vector3.Lerp(lowerGrip, rig.LeftHandRestPos, lift), Quaternion.Slerp(leftVertRot, Quaternion.identity, lift), blend, blend);
            SetFeetAndScarf(ref rig, Mathf.Lerp(0.28f, 0.22f, lift), 0.16f * (1f - lift), -0.16f * (1f - lift), 12f * (1f - lift), new Vector3(Mathf.Lerp(34f, 8f, p), 0f, 0f), blend);
        }
    }

    private void AnimateHeavyCharging(float dt, float c, bool isFull, ref PlayerMeleeRig rig)
    {
        _trembleTime = _trembleTime + (Mathf.Lerp(22f, 52f, c) * dt);
        float pAmp = Mathf.Lerp(0.008f, 0.045f, c), rAmp = Mathf.Lerp(1.5f, 5.5f, c), tight = Mathf.Clamp01(45f * dt);
        Vector3 jit = new Vector3(Mathf.Sin(_trembleTime) * pAmp, Mathf.Cos(_trembleTime * 1.37f) * pAmp * 0.7f, Mathf.Sin(_trembleTime * 0.83f) * pAmp * 0.6f);
        float rP = Mathf.Sin(_trembleTime * 1.13f) * rAmp, rR = Mathf.Cos(_trembleTime * 0.91f) * rAmp * 0.8f;

        SetBody(ref rig, new Vector3(jit.x * 0.25f, Mathf.Lerp(0.05f, 0.01f, c), Mathf.Lerp(-0.04f, -0.09f, c)), new Vector3(Mathf.Lerp(-14f, -20f, c) + (rP * 0.35f), 0f, rR * 0.35f), new Vector3(jit.x * 0.2f, Mathf.Lerp(0.04f, 0.01f, c), Mathf.Lerp(-0.03f, -0.07f, c)), new Vector3(Mathf.Lerp(-10f, -14f, c), 0f, 0f), tight);
        SetHands(ref rig, new Vector3(0.11f, 1.18f + (0.04f * c), 0.06f - (0.04f * c)) + jit, Quaternion.Euler((-118f - (8f * c)) + rP, 0f, 90f + rR), new Vector3(-0.09f, 1.04f + (0.03f * c), 0.16f - (0.03f * c)) + (jit * 0.85f), Quaternion.Euler((-118f - (8f * c)) + rP, 0f, -90f + rR), tight, tight);
        SetFeetAndScarf(ref rig, 0.28f + (0.02f * c), 0.12f, -0.12f, 14f, new Vector3(Mathf.Lerp(24f, 44f, c) + (Mathf.Sin(_trembleTime * 0.45f) * 8f), Mathf.Sin(_trembleTime * 0.30f) * 14f, 0f), Mathf.Clamp01(18f * dt));
        UpdateChargeAura(dt, ref rig, c, isFull);
    }

    private void TriggerSlashArc(ref PlayerMeleeRig rig, PlayerAttackKind kind, bool rightToLeft, float chargeRatio)
    {
        if (_slashRoot == null || rig.PlayerTransform == null) { return; }
        _slashVertical = kind == PlayerAttackKind.OverheadHeavy;
        _slashRightToLeft = rightToLeft; _slashCharge = Mathf.Clamp01(chargeRatio);
        _slashTimer = 0f; _slashActive = true; _slashDuration = LightSlashDuration;
        float yOff = -0.05f;
        if (_slashVertical == true) { _slashDuration = HeavySlashDuration; yOff = 0.05f; }
        Vector3 fwd = rig.PlayerTransform.forward; fwd.y = 0f;
        if (fwd.sqrMagnitude > 0.001f) { fwd.Normalize(); } else { fwd = Vector3.forward; }
        _slashRoot.transform.position = rig.PlayerTransform.position + (Vector3.up * yOff) + (fwd * 0.12f);
        _slashRoot.transform.rotation = Quaternion.LookRotation(fwd, Vector3.up);
        _slashRoot.SetActive(true);
        TickSlashArc(0.001f);
    }

    private void TickSlashArc(float dt)
    {
        _slashTimer = _slashTimer + dt;
        if (_slashTimer >= _slashDuration) { _slashActive = false; if (_slashRoot != null) { _slashRoot.SetActive(false); } return; }
        float u = Mathf.Clamp01(_slashTimer / _slashDuration), front = Mathf.Clamp01(0.35f + (u * 2.2f)), r = 1.88f;
        if (_slashVertical == true) { r = Mathf.Lerp(1.92f, 2.22f, _slashCharge); }
        r = r * (1f + (0.07f * u));
        for (int i = 0; i < SlashCount; i++)
        {
            if (_slash[i].T == null) { continue; }
            float segT = (float)i / (float)(SlashCount - 1);
            if (segT > front) { _slash[i].T.gameObject.SetActive(false); continue; }
            _slash[i].T.gameObject.SetActive(true);
            float fade = Mathf.Clamp01((u - (segT * 0.35f)) / 0.65f);
            float alpha = (1f - fade) * Mathf.Lerp(0.34f, 0.96f, segT);
            float taper = Mathf.Sin(((segT * 0.84f) + 0.10f) * Mathf.PI) * (1f - (fade * 0.55f));
            if (_slashVertical == true)
            {
                float deg = Mathf.Lerp(-82f, 36f, segT), rad = deg * Mathf.Deg2Rad;
                Color unc = Color.Lerp(new Color(0.45f, 0.90f, 1.0f, alpha), new Color(0.92f, 0.98f, 1.0f, alpha), segT);
                Color chg = Color.Lerp(new Color(0.48f, 0.96f, 0.88f, alpha), new Color(1.0f, 0.88f, 0.28f, alpha), segT);
                SetSlot(_slash[i], new Vector3(0f, -Mathf.Sin(rad) * r, Mathf.Cos(rad) * r), Quaternion.Euler(deg, 0f, 0f), new Vector3(Mathf.Lerp(0.055f, 0.095f, _slashCharge), 0.72f, Mathf.Lerp(0.50f, 0.78f, _slashCharge) * taper), Color.Lerp(unc, chg, _slashCharge));
            }
            else
            {
                float deg = Mathf.Lerp(-76f, 76f, segT);
                if (_slashRightToLeft == true) { deg = Mathf.Lerp(76f, -76f, segT); }
                float rad = deg * Mathf.Deg2Rad;
                SetSlot(_slash[i], new Vector3(Mathf.Sin(rad) * r, 0f, Mathf.Cos(rad) * r), Quaternion.Euler(0f, deg, 0f), new Vector3(0.80f, 0.036f, 0.48f * taper), Color.Lerp(new Color(0.46f, 0.90f, 1.0f, alpha), new Color(0.92f, 0.97f, 1.0f, alpha), segT));
            }
        }
    }

    private void UpdateChargeAura(float dt, ref PlayerMeleeRig rig, float c, bool isFull)
    {
        if (_auraRoot == null || rig.RightHandPivot == null) { return; }
        if (_auraRoot.activeSelf == false) { _auraRoot.SetActive(true); }
        if (isFull == true && _wasFullyCharged == false) { _flashTimer = ChargeFlashDuration; }
        _wasFullyCharged = isFull;
        float flash = 0f, spin = Mathf.Lerp(120f, 410f, c);
        if (_flashTimer > 0f) { _flashTimer = Mathf.Max(0f, _flashTimer - dt); flash = Mathf.Sin((1f - (_flashTimer / ChargeFlashDuration)) * Mathf.PI); }
        if (isFull == true) { spin = 480f; }
        _auraSpin = _auraSpin + (spin * dt);
        _auraRoot.transform.position = rig.RightHandPivot.TransformPoint(new Vector3(0f, 0f, 1.42f));
        if (rig.PlayerTransform != null) { _auraRoot.transform.rotation = rig.PlayerTransform.rotation; }
        float baseR = Mathf.Lerp(0.74f, 0.42f, c) + (0.36f * flash), boost = 1f + (0.65f * flash);
        if (isFull == true) { baseR = baseR + (Mathf.Sin(_trembleTime * 0.45f) * 0.045f); }
        Color auraCol = Color.Lerp(new Color(0.30f, 0.94f, 1.0f, 0.90f), new Color(1.0f, 0.85f, 0.24f, 0.96f), c);
        if (isFull == true) { auraCol = Color.Lerp(auraCol, new Color(1.0f, 0.97f, 0.72f, 1.0f), 0.25f + (0.65f * flash)); }
        for (int i = 0; i < AuraCount; i++)
        {
            if (_aura[i].T == null) { continue; }
            float deg = _auraSpin + (i * (360f / AuraCount)), rad = deg * Mathf.Deg2Rad, r = baseR, tiltX = 16f; Color col = auraCol;
            if ((i % 2) == 1) { r = baseR * 0.78f; tiltX = -16f; col = Color.Lerp(auraCol, new Color(0.62f, 0.98f, 1.0f, 0.94f), 0.35f); }
            SetSlot(_aura[i], new Vector3(Mathf.Cos(rad) * r, Mathf.Sin(rad) * r, 0f), Quaternion.Euler(tiltX, 0f, deg + 90f), new Vector3(0.28f * boost, 0.055f * boost, 0.055f * boost), col);
        }
    }

    private void TickGroundImpact(float dt)
    {
        _impactTimer = _impactTimer + dt;
        if (_impactTimer >= ImpactDuration) { _impactActive = false; if (_impactRoot != null) { _impactRoot.SetActive(false); } return; }
        float u = Mathf.Clamp01(_impactTimer / ImpactDuration), expand = 1f - ((1f - u) * (1f - u)), fade = 1f - (u * u);
        float outerR = Mathf.Lerp(0.32f, 1.72f * _impactScale, expand), segW = Mathf.Lerp(0.24f, 0.03f, u) * _impactScale;
        Color ringCol = Color.Lerp(new Color(0.54f, 0.94f, 1.0f, 0.92f * fade), new Color(1.0f, 0.84f, 0.24f, 0.96f * fade), _impactCharge);
        Color innerCol = Color.Lerp(new Color(0.82f, 0.98f, 1.0f, 0.82f * fade), new Color(1.0f, 0.95f, 0.60f, 0.88f * fade), _impactCharge);
        for (int i = 0; i < ImpactRingCount; i++)
        {
            if (_ring[i].T == null) { continue; }
            float deg = i * 45f, r = outerR, len = r * 0.84f, w = segW; Color col = ringCol;
            if (i >= 8) { deg = ((i - 8) * 90f) + 45f; r = outerR * 0.54f; len = r * 1.48f; w = segW * 0.72f; col = innerCol; }
            float rad = deg * Mathf.Deg2Rad;
            SetSlot(_ring[i], new Vector3(Mathf.Sin(rad) * r, 0.04f, Mathf.Cos(rad) * r), Quaternion.Euler(0f, deg, 0f), new Vector3(len, 0.035f, w), col);
        }
        for (int i = 0; i < ImpactShardCount; i++)
        {
            if (_shards[i].T == null) { continue; }
            _shardVel[i] = _shardVel[i] + (Vector3.down * (10.5f * dt));
            Vector3 pos = _shards[i].T.localPosition + (_shardVel[i] * dt);
            if (pos.y < 0.04f) { pos.y = 0.04f; }
            _shards[i].T.localPosition = pos; _shards[i].T.Rotate(new Vector3(240f, 320f, 190f) * dt, Space.Self);
            float sz = Mathf.Lerp(0.19f, 0.01f, Mathf.Clamp01((u - 0.18f) / 0.82f)) * _impactScale;
            if (u < 0.18f) { sz = Mathf.Lerp(0.08f, 0.19f, u / 0.18f) * _impactScale; }
            if ((i % 2) == 1) { _shards[i].T.localScale = new Vector3(sz * 0.55f, sz * 0.55f, sz * 1.65f); ApplyColor(_shards[i].R, Color.Lerp(ringCol, new Color(0.76f, 1.0f, 0.96f, fade), 0.35f)); }
            else { _shards[i].T.localScale = new Vector3(sz, sz * 0.78f, sz); }
        }
    }

    private void CreateMaterials(string ownerName)
    {
        Shader unlit = Shader.Find("Universal Render Pipeline/Unlit");
        if (unlit == null) { unlit = Shader.Find("Sprites/Default"); }
        if (unlit != null)
        {
            _unlitMat = new Material(unlit); _unlitMat.name = ownerName + "_MeleeUnlitMat";
            SetMatFloat(_unlitMat, "_Surface", 1f); SetMatFloat(_unlitMat, "_Blend", 0f); SetMatFloat(_unlitMat, "_ZWrite", 0f);
            SetMatFloat(_unlitMat, "_SrcBlend", (float)BlendMode.SrcAlpha); SetMatFloat(_unlitMat, "_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            SetMatFloat(_unlitMat, "_Cull", (float)CullMode.Off); _unlitMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); _unlitMat.renderQueue = (int)RenderQueue.Transparent + 6;
        }
        Shader lit = Shader.Find("Universal Render Pipeline/Lit");
        if (lit == null) { lit = Shader.Find("Standard"); }
        if (lit != null)
        {
            _stoneMat = new Material(lit); _stoneMat.name = ownerName + "_MeleeStoneMat";
            Color col = new Color(0.60f, 0.57f, 0.52f, 1f);
            if (_stoneMat.HasProperty("_BaseColor") == true) { _stoneMat.SetColor("_BaseColor", col); }
            if (_stoneMat.HasProperty("_Color") == true) { _stoneMat.SetColor("_Color", col); }
            SetMatFloat(_stoneMat, "_Smoothness", 0.08f);
        }
    }

    private void SetMatFloat(Material mat, string prop, float val) { if (mat.HasProperty(prop) == true) { mat.SetFloat(prop, val); } }

    private GameObject CreatePool(Transform existingParent, string groupName, string prefix, VfxSlot[] slots, Material primaryMat, Material altMat)
    {
        Transform parent = existingParent; GameObject grp = null;
        if (parent == null) { grp = new GameObject(groupName); grp.transform.SetParent(_vfxRoot.transform, false); parent = grp.transform; }
        for (int i = 0; i < slots.Length; i++)
        {
            GameObject obj = GameObject.CreatePrimitive(PrimitiveType.Cube);
            obj.name = prefix + i.ToString(); obj.transform.SetParent(parent, false);
            Collider col = obj.GetComponent<Collider>(); if (col != null) { Object.Destroy(col); }
            MeshRenderer mr = obj.GetComponent<MeshRenderer>();
            if (mr != null)
            {
                Material chosen = primaryMat; if (altMat != null && (i % 2) == 1) { chosen = altMat; }
                if (chosen != null) { mr.sharedMaterial = chosen; }
                mr.shadowCastingMode = ShadowCastingMode.Off; mr.receiveShadows = false;
            }
            slots[i].T = obj.transform; slots[i].R = mr;
        }
        return grp;
    }

    private void SetSlot(VfxSlot slot, Vector3 pos, Quaternion rot, Vector3 scale, Color color)
    {
        slot.T.localPosition = pos; slot.T.localRotation = rot; slot.T.localScale = scale; ApplyColor(slot.R, color);
    }

    private void ApplyColor(Renderer rend, Color color)
    {
        if (rend == null || _propBlock == null) { return; }
        _propBlock.Clear(); _propBlock.SetColor(_baseColorId, color); _propBlock.SetColor(_colorId, color); rend.SetPropertyBlock(_propBlock);
    }

    private void SetBody(ref PlayerMeleeRig rig, Vector3 torsoOff, Vector3 torsoRot, Vector3 headOff, Vector3 headRot, float blend)
    {
        SetPivot(rig.TorsoPivot, rig.TorsoRestPos + torsoOff, Quaternion.Euler(torsoRot), blend);
        SetPivot(rig.HeadPivot, rig.HeadRestPos + headOff, Quaternion.Euler(headRot), blend);
    }

    private void SetHands(ref PlayerMeleeRig rig, Vector3 rPos, Quaternion rRot, Vector3 lPos, Quaternion lRot, float rBlend, float lBlend)
    {
        SetPivot(rig.RightHandPivot, rPos, rRot, rBlend); SetPivot(rig.LeftHandPivot, lPos, lRot, lBlend);
    }

    private void SetFeetAndScarf(ref PlayerMeleeRig rig, float footX, float leftZ, float rightZ, float footYaw, Vector3 scarfEuler, float blend)
    {
        SetPivot(rig.LeftFootPivot, new Vector3(-footX, rig.LeftFootRestPos.y, rig.LeftFootRestPos.z + leftZ), Quaternion.Euler(0f, -footYaw, 0f), blend);
        SetPivot(rig.RightFootPivot, new Vector3(footX, rig.RightFootRestPos.y, rig.RightFootRestPos.z + rightZ), Quaternion.Euler(0f, footYaw, 0f), blend);
        if (rig.ScarfTailPivot != null) { rig.ScarfTailPivot.localRotation = Quaternion.Slerp(rig.ScarfTailPivot.localRotation, rig.ScarfRestRot * Quaternion.Euler(scarfEuler), blend); }
    }

    private void SetPivot(Transform pivot, Vector3 pos, Quaternion rot, float blend)
    {
        if (pivot == null) { return; }
        pivot.localPosition = Vector3.Lerp(pivot.localPosition, pos, blend);
        pivot.localRotation = Quaternion.Slerp(pivot.localRotation, rot, blend);
    }
}
