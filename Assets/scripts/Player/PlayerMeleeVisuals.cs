using UnityEngine;

public struct PlayerMeleeRig
{
    public Transform PlayerTransform;
    public Transform TorsoPivot;
    public Transform HeadPivot;
    public Transform ScarfTailPivot;
    public Transform LeftHandPivot;
    public Transform RightHandPivot;
    public Transform LeftFootPivot;
    public Transform RightFootPivot;
    public Transform WeaponPivot;
    public Vector3 TorsoRestPos;
    public Vector3 HeadRestPos;
    public Vector3 LeftHandRestPos;
    public Vector3 RightHandRestPos;
    public Vector3 LeftFootRestPos;
    public Vector3 RightFootRestPos;
    public Vector3 SwordIdleEuler;
    public Vector3 AttackHandOffset;
    public Quaternion ScarfRestRot;
    public float AttackSnapSpeed;
}

public class PlayerMeleeVisuals
{
    private readonly PlayerMeleeVfxPool _vfxPool = new PlayerMeleeVfxPool();
    private readonly PlayerMeleeHitVfx _hitVfx = new PlayerMeleeHitVfx();
    private readonly PlayerMeleeHeavyPoseHelper _heavyPoseHelper = new PlayerMeleeHeavyPoseHelper();
    private PlayerMeleePhase _lastPhase;

    public void Initialize(string ownerName)
    {
        _vfxPool.Initialize(ownerName);
        _hitVfx.Initialize(ownerName);
        _lastPhase = PlayerMeleePhase.None;
    }

    public void HideAll()
    {
        _lastPhase = PlayerMeleePhase.None;
        _vfxPool.HideAll();
        _hitVfx.Hide();
    }

    public void NotifyAttackInactive()
    {
        _lastPhase = PlayerMeleePhase.None;
        _vfxPool.ResetChargeAuraState();
    }

    public void Dispose()
    {
        _vfxPool.Dispose();
        _hitVfx.Dispose();
    }

    public void SpawnGroundImpact(Vector3 worldImpactPos, float chargeRatio)
    {
        _vfxPool.SpawnGroundImpact(worldImpactPos, chargeRatio);
    }

    public void SpawnHitSparks(Vector3 worldHitPos)
    {
        _hitVfx.SpawnAt(worldHitPos);
    }

    public void TickVfx(float dt)
    {
        _vfxPool.TickVfx(dt);
        _hitVfx.Tick(dt);
    }

    public void AnimateAttack(float dt, PlayerCombat combat, ref PlayerMeleeRig rig)
    {
        if (combat == null)
        {
            NotifyAttackInactive();
            return;
        }

        PlayerMeleePhase phase = combat.ActiveMeleePhase;
        PlayerAttackKind kind = combat.ActiveAttackKind;

        if (phase == PlayerMeleePhase.Active && _lastPhase != PlayerMeleePhase.Active)
        {
            _vfxPool.TriggerSlashArc(
                rig.PlayerTransform, kind, combat.IsActiveSwingRightToLeft, combat.HeavyChargeProgress
            );
        }

        Vector3 pivotPos = Vector3.zero;
        Quaternion pivotRot = Quaternion.identity;
        if (rig.WeaponPivot != null)
        {
            pivotPos = rig.WeaponPivot.localPosition;
            pivotRot = rig.WeaponPivot.localRotation;
        }

        Vector3 axePos = pivotPos + (pivotRot * rig.AttackHandOffset);

        if (kind == PlayerAttackKind.OverheadHeavy)
        {
            _heavyPoseHelper.AnimateHeavy(dt, combat, phase, axePos, pivotRot, _vfxPool, this, ref rig);
        }
        else
        {
            _vfxPool.HideAuraOnly();
            AnimateLight(dt, combat, phase, axePos, pivotRot, ref rig);
        }

        _lastPhase = phase;
    }

    internal void SetBody(
        ref PlayerMeleeRig rig,
        Vector3 torsoOff,
        Vector3 torsoRot,
        Vector3 headOff,
        Vector3 headRot,
        float blend)
    {
        SetPivot(rig.TorsoPivot, rig.TorsoRestPos + torsoOff, Quaternion.Euler(torsoRot), blend);
        SetPivot(rig.HeadPivot, rig.HeadRestPos + headOff, Quaternion.Euler(headRot), blend);
    }

    internal void SetHands(
        ref PlayerMeleeRig rig,
        Vector3 rPos,
        Quaternion rRot,
        Vector3 lPos,
        Quaternion lRot,
        float rBlend,
        float lBlend)
    {
        SetPivot(rig.RightHandPivot, rPos, rRot, rBlend);
        SetPivot(rig.LeftHandPivot, lPos, lRot, lBlend);
    }

    internal void SetFeetAndScarf(
        ref PlayerMeleeRig rig,
        float footX,
        float leftZ,
        float rightZ,
        float footYaw,
        Vector3 scarfEuler,
        float blend)
    {
        SetPivot(
            rig.LeftFootPivot,
            new Vector3(-footX, rig.LeftFootRestPos.y, rig.LeftFootRestPos.z + leftZ),
            Quaternion.Euler(0f, -footYaw, 0f),
            blend
        );
        SetPivot(
            rig.RightFootPivot,
            new Vector3(footX, rig.RightFootRestPos.y, rig.RightFootRestPos.z + rightZ),
            Quaternion.Euler(0f, footYaw, 0f),
            blend
        );
        if (rig.ScarfTailPivot != null)
        {
            rig.ScarfTailPivot.localRotation = Quaternion.Slerp(
                rig.ScarfTailPivot.localRotation,
                rig.ScarfRestRot * Quaternion.Euler(scarfEuler),
                blend
            );
        }
    }

    private void AnimateLight(
        float dt,
        PlayerCombat combat,
        PlayerMeleePhase phase,
        Vector3 axePos,
        Quaternion pivotRot,
        ref PlayerMeleeRig rig)
    {
        float dir = 1f;
        if (combat.IsActiveSwingRightToLeft == true)
        {
            dir = -1f;
        }

        float p = Mathf.Clamp01(combat.ActivePhaseProgress);
        float s = Mathf.Clamp01(combat.ActiveSwingBlend);
        float blend = Mathf.Clamp01(22f * dt);
        float snap = Mathf.Clamp01(rig.AttackSnapSpeed * dt);

        if (phase == PlayerMeleePhase.Windup)
        {
            float c = Mathf.SmoothStep(0f, 1f, p);
            SetBody(
                ref rig,
                new Vector3(-dir * 0.05f * c, -0.03f * c, -0.06f * c),
                new Vector3(-6f * c, -dir * 34f * c, dir * 6f * c),
                new Vector3(-dir * 0.02f * c, -0.02f * c, 0.02f * c),
                new Vector3(4f * c, dir * 12f * c, -dir * 6f * c),
                blend
            );
            SetHands(
                ref rig,
                axePos + new Vector3(-dir * 0.14f * c, 0.06f * c, -0.22f * c),
                pivotRot * Quaternion.Euler(-8f * c, -dir * 14f * c, dir * 8f * c),
                rig.LeftHandRestPos + new Vector3(dir * 0.16f * c, 0.10f * c, 0.34f * c),
                Quaternion.Euler(-22f * c, dir * 24f * c, 14f * c),
                snap,
                blend
            );
            SetFeetAndScarf(
                ref rig,
                rig.RightFootRestPos.x + (0.06f * c),
                -dir * 0.16f * c,
                dir * 0.16f * c,
                10f * c,
                new Vector3(18f * c, dir * 26f * c, -dir * 10f * c),
                blend
            );
        }
        else if (phase == PlayerMeleePhase.Active)
        {
            SetBody(
                ref rig,
                new Vector3(dir * 0.06f * s, -0.05f * Mathf.Sin(s * Mathf.PI), Mathf.Lerp(-0.06f, 0.12f, s)),
                new Vector3(Mathf.Lerp(-6f, 16f, s), Mathf.Lerp(-dir * 34f, dir * 42f, s), Mathf.Lerp(dir * 6f, -dir * 10f, s)),
                new Vector3(dir * 0.03f * s, -0.03f * s, 0.08f * s),
                new Vector3(8f * s, Mathf.Lerp(dir * 12f, -dir * 10f, s), -dir * 5f * s),
                snap
            );
            Vector3 leftStart = rig.LeftHandRestPos + new Vector3(dir * 0.16f, 0.10f, 0.34f);
            Vector3 leftEnd = rig.LeftHandRestPos + new Vector3(-0.18f, 0.04f, -0.34f);
            SetHands(
                ref rig,
                axePos,
                pivotRot,
                Vector3.Lerp(leftStart, leftEnd, s),
                Quaternion.Euler(Mathf.Lerp(-22f, 38f, s), Mathf.Lerp(dir * 24f, -dir * 32f, s), 18f),
                snap,
                snap
            );
            SetFeetAndScarf(
                ref rig,
                rig.RightFootRestPos.x + 0.08f,
                -dir * 0.20f,
                dir * 0.20f,
                14f,
                new Vector3(34f, -dir * 38f * s, dir * 16f * s),
                snap
            );
        }
        else
        {
            // Hold heavy follow-through momentum across the first 35% of recovery,
            // then draw back deliberately over the remaining 65% so motion matches attack cadence.
            float followThroughEnd = 0.35f;
            float b = 0f;
            float yaw;
            if (p < followThroughEnd)
            {
                float ft = Mathf.Clamp01(p / followThroughEnd);
                yaw = Mathf.Lerp(dir * 42f, dir * 48f, ft);
            }
            else
            {
                b = Mathf.SmoothStep(0f, 1f, (p - followThroughEnd) / (1f - followThroughEnd));
                yaw = Mathf.Lerp(dir * 48f, dir * 10f, b);
            }

            SetBody(
                ref rig,
                Vector3.Lerp(new Vector3(dir * 0.06f, -0.03f, 0.11f), Vector3.zero, b),
                new Vector3(Mathf.Lerp(16f, 4f, b), yaw, Mathf.Lerp(-dir * 10f, 0f, b)),
                Vector3.Lerp(new Vector3(dir * 0.02f, -0.02f, 0.06f), Vector3.zero, b),
                new Vector3(Mathf.Lerp(8f, 0f, b), Mathf.Lerp(-dir * 10f, 0f, b), 0f),
                blend
            );
            SetHands(
                ref rig,
                Vector3.Lerp(axePos, rig.RightHandRestPos, b),
                Quaternion.Slerp(pivotRot, Quaternion.Euler(rig.SwordIdleEuler), b),
                Vector3.Lerp(rig.LeftHandRestPos + new Vector3(-0.18f, 0.04f, -0.34f), rig.LeftHandRestPos, b),
                Quaternion.Slerp(Quaternion.Euler(38f, -dir * 32f, 18f), Quaternion.identity, b),
                blend,
                blend
            );
            SetFeetAndScarf(
                ref rig,
                rig.RightFootRestPos.x + (0.08f * (1f - b)),
                -dir * 0.20f * (1f - b),
                dir * 0.20f * (1f - b),
                14f * (1f - b),
                new Vector3(Mathf.Lerp(28f, 8f, b), -dir * 26f * (1f - b), 0f),
                blend
            );
        }
    }

    private void SetPivot(Transform pivot, Vector3 pos, Quaternion rot, float blend)
    {
        if (pivot == null)
        {
            return;
        }

        pivot.localPosition = Vector3.Lerp(pivot.localPosition, pos, blend);
        pivot.localRotation = Quaternion.Slerp(pivot.localRotation, rot, blend);
    }
}
