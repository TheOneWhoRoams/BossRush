using UnityEngine;

public class PlayerMeleeHeavyPoseHelper
{
    private float _trembleTime;

    public void AnimateHeavy(
        float dt,
        PlayerCombat combat,
        PlayerMeleePhase phase,
        Vector3 axePos,
        Quaternion pivotRot,
        PlayerMeleeVfxPool vfxPool,
        PlayerMeleeVisuals visuals,
        ref PlayerMeleeRig rig)
    {
        if (phase != PlayerMeleePhase.Charging)
        {
            vfxPool.ClearChargeFullFlagAndHideAura();
        }

        float p = Mathf.Clamp01(combat.ActivePhaseProgress);
        float c = Mathf.Clamp01(combat.HeavyChargeProgress);
        float blend = Mathf.Clamp01(20f * dt);
        float snap = Mathf.Clamp01(rig.AttackSnapSpeed * dt);
        Quaternion idleRot = Quaternion.Euler(rig.SwordIdleEuler);
        Quaternion vertRot = pivotRot * Quaternion.Euler(0f, 0f, 90f);
        Quaternion leftVertRot = pivotRot * Quaternion.Euler(0f, 0f, -90f);
        Vector3 lowerGrip = axePos + (vertRot * new Vector3(0f, 0.10f, -0.18f));

        if (phase == PlayerMeleePhase.Windup)
        {
            float h = Mathf.SmoothStep(0f, 1f, p);
            visuals.SetBody(
                ref rig,
                new Vector3(0f, 0.05f * h, -0.04f * h),
                new Vector3(-14f * h, 0f, 0f),
                new Vector3(0f, 0.04f * h, -0.03f * h),
                new Vector3(-10f * h, 0f, 0f),
                blend
            );
            visuals.SetHands(
                ref rig,
                Vector3.Lerp(rig.RightHandRestPos, new Vector3(0.11f, 1.18f, 0.06f), h),
                Quaternion.Slerp(idleRot, Quaternion.Euler(-118f, 0f, 90f), h),
                Vector3.Lerp(rig.LeftHandRestPos, new Vector3(-0.09f, 1.04f, 0.16f), h),
                Quaternion.Slerp(Quaternion.identity, Quaternion.Euler(-118f, 0f, -90f), h),
                snap,
                snap
            );
            visuals.SetFeetAndScarf(
                ref rig, Mathf.Lerp(0.22f, 0.28f, h), 0.10f * h, -0.10f * h, 12f * h, new Vector3(16f * h, 0f, 0f), blend
            );
        }
        else if (phase == PlayerMeleePhase.Charging)
        {
            AnimateHeavyCharging(dt, c, combat.IsHeavyFullyCharged, vfxPool, visuals, ref rig);
        }
        else if (phase == PlayerMeleePhase.Active)
        {
            float s = Mathf.Clamp01(combat.ActiveSwingBlend);
            float dropY = Mathf.Lerp(0.03f, -0.09f, s);
            visuals.SetBody(
                ref rig,
                new Vector3(0f, dropY, Mathf.Lerp(-0.06f, 0.14f, s)),
                new Vector3(Mathf.Lerp(-18f, 30f, s), 0f, 0f),
                new Vector3(0f, dropY * 0.9f, Mathf.Lerp(-0.04f, 0.22f, s)),
                new Vector3(Mathf.Lerp(-10f, 24f, s), 0f, 0f),
                snap
            );
            visuals.SetHands(ref rig, axePos, vertRot, lowerGrip, leftVertRot, snap, snap);
            visuals.SetFeetAndScarf(ref rig, 0.28f, 0.16f, -0.16f, 12f, new Vector3(Mathf.Lerp(26f, 48f, s), 0f, 0f), snap);
        }
        else
        {
            AnimateHeavyRecovery(p, axePos, idleRot, vertRot, leftVertRot, lowerGrip, blend, visuals, ref rig);
        }
    }

    private void AnimateHeavyCharging(
        float dt,
        float c,
        bool isFull,
        PlayerMeleeVfxPool vfxPool,
        PlayerMeleeVisuals visuals,
        ref PlayerMeleeRig rig)
    {
        _trembleTime = _trembleTime + (Mathf.Lerp(22f, 52f, c) * dt);
        float pAmp = Mathf.Lerp(0.008f, 0.045f, c);
        float rAmp = Mathf.Lerp(1.5f, 5.5f, c);
        float tight = Mathf.Clamp01(45f * dt);
        Vector3 jit = new Vector3(
            Mathf.Sin(_trembleTime) * pAmp,
            Mathf.Cos(_trembleTime * 1.37f) * pAmp * 0.7f,
            Mathf.Sin(_trembleTime * 0.83f) * pAmp * 0.6f
        );
        float rP = Mathf.Sin(_trembleTime * 1.13f) * rAmp;
        float rR = Mathf.Cos(_trembleTime * 0.91f) * rAmp * 0.8f;

        visuals.SetBody(
            ref rig,
            new Vector3(jit.x * 0.25f, Mathf.Lerp(0.05f, 0.01f, c), Mathf.Lerp(-0.04f, -0.09f, c)),
            new Vector3(Mathf.Lerp(-14f, -20f, c) + (rP * 0.35f), 0f, rR * 0.35f),
            new Vector3(jit.x * 0.2f, Mathf.Lerp(0.04f, 0.01f, c), Mathf.Lerp(-0.03f, -0.07f, c)),
            new Vector3(Mathf.Lerp(-10f, -14f, c), 0f, 0f),
            tight
        );
        visuals.SetHands(
            ref rig,
            new Vector3(0.11f, 1.18f + (0.04f * c), 0.06f - (0.04f * c)) + jit,
            Quaternion.Euler((-118f - (8f * c)) + rP, 0f, 90f + rR),
            new Vector3(-0.09f, 1.04f + (0.03f * c), 0.16f - (0.03f * c)) + (jit * 0.85f),
            Quaternion.Euler((-118f - (8f * c)) + rP, 0f, -90f + rR),
            tight,
            tight
        );
        visuals.SetFeetAndScarf(
            ref rig,
            0.28f + (0.02f * c),
            0.12f,
            -0.12f,
            14f,
            new Vector3(Mathf.Lerp(24f, 44f, c) + (Mathf.Sin(_trembleTime * 0.45f) * 8f), Mathf.Sin(_trembleTime * 0.30f) * 14f, 0f),
            Mathf.Clamp01(18f * dt)
        );
        vfxPool.UpdateChargeAura(dt, rig.RightHandPivot, rig.PlayerTransform, c, isFull, _trembleTime);
    }

    private void AnimateHeavyRecovery(
        float p,
        Vector3 axePos,
        Quaternion idleRot,
        Quaternion vertRot,
        Quaternion leftVertRot,
        Vector3 lowerGrip,
        float blend,
        PlayerMeleeVisuals visuals,
        ref PlayerMeleeRig rig)
    {
        float lift = 0f;
        float recoil = 0f;
        if (p < 0.38f)
        {
            recoil = Mathf.Sin((p / 0.38f) * Mathf.PI) * 0.025f;
        }
        else
        {
            lift = Mathf.SmoothStep(0f, 1f, (p - 0.38f) / 0.62f);
        }

        visuals.SetBody(
            ref rig,
            Vector3.Lerp(new Vector3(0f, -0.09f - recoil, 0.14f), Vector3.zero, lift),
            new Vector3(Mathf.Lerp(32f, 0f, lift), 0f, 0f),
            Vector3.Lerp(new Vector3(0f, -0.09f - recoil, 0.22f), Vector3.zero, lift),
            new Vector3(Mathf.Lerp(26f, 0f, lift), 0f, 0f),
            blend
        );
        visuals.SetHands(
            ref rig,
            Vector3.Lerp(axePos, rig.RightHandRestPos, lift),
            Quaternion.Slerp(vertRot, idleRot, lift),
            Vector3.Lerp(lowerGrip, rig.LeftHandRestPos, lift),
            Quaternion.Slerp(leftVertRot, Quaternion.identity, lift),
            blend,
            blend
        );
        visuals.SetFeetAndScarf(
            ref rig,
            Mathf.Lerp(0.28f, 0.22f, lift),
            0.16f * (1f - lift),
            -0.16f * (1f - lift),
            12f * (1f - lift),
            new Vector3(Mathf.Lerp(34f, 8f, p), 0f, 0f),
            blend
        );
    }
}
