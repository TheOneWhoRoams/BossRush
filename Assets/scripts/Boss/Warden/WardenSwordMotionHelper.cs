using UnityEngine;

public static class WardenSwordMotionHelper
{
    public static bool TryApplySwordLocomotion(
        WardenFormId currentForm,
        WardenLocomotionState state,
        float idleTime,
        WardenPlateRuntime[] plates,
        Transform coreTransform,
        Vector3 coreTargetPos)
    {
        if (state == null || plates == null || state.WalkBlend <= 0.005f)
        {
            return false;
        }

        if (currentForm != WardenFormId.Sentinel && currentForm != WardenFormId.Cavalry)
        {
            return false;
        }

        float blend = state.WalkBlend;
        float speedNorm = state.NormalizedSpeed;
        float glideBob = Mathf.Sin(idleTime * 3.1f) * 0.14f * blend;
        float forwardPitch = (10f + (speedNorm * 12f)) * blend;
        if (currentForm == WardenFormId.Cavalry)
        {
            forwardPitch = (14f + (speedNorm * 10f)) * blend;
        }

        Quaternion bankTilt = Quaternion.Euler(forwardPitch, 0f, Mathf.Sin(idleTime * 2.2f) * 3.2f * blend);
        Vector3 pivot = coreTargetPos;

        if (coreTransform != null)
        {
            coreTransform.localPosition = coreTargetPos + new Vector3(0f, glideBob, 0f);
            coreTransform.localRotation = Quaternion.Euler(idleTime * 48f, idleTime * 96f, 0f);
        }

        for (int i = 0; i < plates.Length; i++)
        {
            WardenPlateRuntime slot = plates[i];
            Vector3 pos = slot.TargetPosition;
            Quaternion rot = slot.TargetRotation;

            ApplyRingSpinIfCoreArc(i, idleTime * 1.45f, coreTargetPos, ref pos, ref rot);

            // Swept-back predatory hover trail as the sword array glides across the plaza!
            Vector3 trailed = pivot + (bankTilt * (pos - pivot)) + new Vector3(0f, glideBob, 0f);
            if (i >= 6)
            {
                float dragZ = -(0.22f + (speedNorm * 0.55f)) * blend;
                float rippleY = Mathf.Sin((idleTime * 4.4f) + slot.IdlePhaseOffset) * 0.09f * blend;
                trailed = trailed + new Vector3(0f, rippleY, dragZ);
            }

            slot.RootTransform.localPosition = Vector3.Lerp(slot.TargetPosition, trailed, blend);
            slot.RootTransform.localRotation = Quaternion.Slerp(slot.TargetRotation, bankTilt * rot, blend);
            slot.VisualTransform.localScale = slot.TargetScale;
        }

        return true;
    }

    public static void TickSwordArrayIdle(
        WardenFormId currentForm,
        float idleTime,
        WardenPlateRuntime[] plates,
        Transform coreTransform,
        Light coreLight,
        Vector3 coreTargetPos,
        Vector3 coreTargetScale)
    {
        UpdateSwordCore(currentForm, idleTime, coreTransform, coreLight, coreTargetPos, coreTargetScale);

        if (plates == null)
        {
            return;
        }

        for (int i = 0; i < plates.Length; i++)
        {
            WardenPlateRuntime slot = plates[i];
            Vector3 pos = slot.TargetPosition;
            Quaternion rot = slot.TargetRotation;
            Vector3 scale = slot.TargetScale;

            if (currentForm == WardenFormId.FinalMeasure)
            {
                ApplySwordCageContainmentTremor(slot, idleTime, coreTargetPos, ref pos, ref rot);
            }
            else if (currentForm == WardenFormId.ShardAssault)
            {
                ApplySwordSphereSpin(slot, idleTime, coreTargetPos, ref pos, ref rot);
            }
            else if (currentForm == WardenFormId.Ascension)
            {
                ApplyLotusMandalaSpin(slot, idleTime, coreTargetPos, ref pos, ref rot);
            }
            else if (currentForm == WardenFormId.JavelinThrow)
            {
                ApplyJavelinAimRingSpin(slot, idleTime, ref pos, ref rot);
            }
            else if (currentForm == WardenFormId.SpearRush)
            {
                ApplyCompositeLanceHum(slot, idleTime, ref pos, ref rot);
            }
            else if (currentForm == WardenFormId.Cavalry)
            {
                ApplyChariotHover(slot, idleTime, coreTargetPos, ref pos, ref rot);
            }
            else
            {
                ApplySentinelSwordAura(slot, idleTime, coreTargetPos, ref pos, ref rot);
            }

            slot.RootTransform.localPosition = pos;
            slot.RootTransform.localRotation = rot;
            slot.VisualTransform.localScale = scale;
        }
    }

    private static void UpdateSwordCore(
        WardenFormId currentForm,
        float idleTime,
        Transform coreTransform,
        Light coreLight,
        Vector3 coreTargetPos,
        Vector3 coreTargetScale)
    {
        if (coreTransform != null)
        {
            if (currentForm == WardenFormId.FinalMeasure)
            {
                float jx = (Mathf.Sin(idleTime * 67f) * 0.62f) + (Mathf.Cos(idleTime * 103f) * 0.38f);
                float jy = (Mathf.Cos(idleTime * 79f) * 0.60f) + (Mathf.Sin(idleTime * 119f) * 0.40f);
                float jz = (Mathf.Sin(idleTime * 59f) * 0.58f) + (Mathf.Cos(idleTime * 91f) * 0.42f);
                coreTransform.localPosition = coreTargetPos + new Vector3(jx * 0.13f, jy * 0.13f, jz * 0.13f);
                float pulse = Mathf.Clamp(1.04f + (Mathf.Sin(idleTime * 44f) * 0.12f) + (Mathf.Cos(idleTime * 81f) * 0.08f), 0.84f, 1.24f);
                coreTransform.localScale = coreTargetScale * pulse;
                coreTransform.localRotation = Quaternion.Euler(idleTime * 260f, idleTime * 390f, Mathf.Sin(idleTime * 71f) * 30f);
            }
            else
            {
                float bob = Mathf.Sin(idleTime * 2.2f) * 0.10f;
                coreTransform.localPosition = coreTargetPos + new Vector3(0f, bob, 0f);
                coreTransform.localScale = coreTargetScale * (1f + (Mathf.Sin(idleTime * 3.1f) * 0.05f));
                coreTransform.localRotation = Quaternion.Euler(idleTime * 28f, idleTime * 62f, 0f);
            }
        }

        if (coreLight != null)
        {
            if (currentForm == WardenFormId.FinalMeasure)
            {
                coreLight.intensity = 6.2f + (Mathf.Sin(idleTime * 52f) * 1.4f);
            }
            else
            {
                coreLight.intensity = 3.2f + (Mathf.Sin(idleTime * 3.8f) * 0.55f);
            }
        }
    }

    private static void ApplySentinelSwordAura(WardenPlateRuntime slot, float idleTime, Vector3 corePos, ref Vector3 pos, ref Quaternion rot)
    {
        if (ApplyRingSpinIfCoreArc(slot.Index, idleTime, corePos, ref pos, ref rot) == true)
        {
            return;
        }

        if (slot.Index >= 16 && slot.Index <= 23)
        {
            // Inner cyan crystal spirit halo slowly counter-rotates behind the core!
            Vector3 haloCenter = new Vector3(corePos.x, corePos.y, -0.52f);
            Quaternion spin = Quaternion.Euler(0f, 0f, idleTime * 22f);
            pos = haloCenter + (spin * (pos - haloCenter));
            rot = spin * rot;
            return;
        }

        float hoverY = Mathf.Sin((idleTime * 2.4f) + slot.IdlePhaseOffset) * 0.14f;
        float swayZ = Mathf.Cos((idleTime * 1.7f) + slot.IdlePhaseOffset) * 0.06f;
        pos = pos + new Vector3(0f, hoverY, swayZ);
    }

    private static void ApplyCompositeLanceHum(WardenPlateRuntime slot, float idleTime, ref Vector3 pos, ref Quaternion rot)
    {
        if (slot.Index >= 6 && slot.Index <= 23)
        {
            Vector3 axisCenter = new Vector3(0f, 2.85f, pos.z);
            float spinDir = 115f;
            if (slot.Index >= 16) { spinDir = -165f; }
            Quaternion spin = Quaternion.Euler(0f, 0f, idleTime * spinDir);
            pos = axisCenter + (spin * (pos - axisCenter));
            rot = spin * rot;
            return;
        }

        float hum = Mathf.Sin((idleTime * 18f) + slot.IdlePhaseOffset) * 0.025f;
        pos = pos + new Vector3(hum, hum * 0.5f, 0f);
    }

    private static void ApplyJavelinAimRingSpin(WardenPlateRuntime slot, float idleTime, ref Vector3 pos, ref Quaternion rot)
    {
        if (slot.Index >= 6 && slot.Index <= 15)
        {
            Vector3 ringCenter = new Vector3(0f, 4.95f, -0.45f);
            Quaternion spin = Quaternion.Euler(0f, 0f, -idleTime * 46f);
            pos = ringCenter + (spin * (pos - ringCenter));
            rot = spin * rot;
            return;
        }

        if (slot.Index >= 16 && slot.Index <= 23)
        {
            Vector3 railCenter = new Vector3(0f, 5.55f, pos.z);
            Quaternion spin = Quaternion.Euler(0f, 0f, idleTime * 78f);
            pos = railCenter + (spin * (pos - railCenter));
            rot = spin * rot;
            return;
        }

        float floatY = Mathf.Sin(idleTime * 4.5f) * 0.08f;
        pos = pos + new Vector3(0f, floatY, 0f);
    }

    private static void ApplyChariotHover(WardenPlateRuntime slot, float idleTime, Vector3 corePos, ref Vector3 pos, ref Quaternion rot)
    {
        ApplyRingSpinIfCoreArc(slot.Index, idleTime * 2.2f, corePos, ref pos, ref rot);
        float surgeY = Mathf.Sin((idleTime * 5.2f) + (slot.IdlePhaseOffset * 0.5f)) * 0.09f;
        pos = pos + new Vector3(0f, surgeY, 0f);
    }

    private static void ApplySwordSphereSpin(WardenPlateRuntime slot, float idleTime, Vector3 orbCenter, ref Vector3 pos, ref Quaternion rot)
    {
        Quaternion spin = Quaternion.Euler(Mathf.Sin(idleTime * 1.4f) * 24f, idleTime * 92f, idleTime * 28f);
        Vector3 radial = pos - orbCenter;
        float breathe = 1f + (Mathf.Sin((idleTime * 7.5f) + slot.IdlePhaseOffset) * 0.09f);
        pos = orbCenter + (spin * (radial * breathe));
        rot = spin * rot;
    }

    private static void ApplyLotusMandalaSpin(WardenPlateRuntime slot, float idleTime, Vector3 corePos, ref Vector3 pos, ref Quaternion rot)
    {
        if (slot.Index == 0 || slot.Index == 1)
        {
            Quaternion ringSpin = Quaternion.Euler(0f, idleTime * 34f, 0f);
            rot = ringSpin * rot;
            return;
        }

        if (slot.Index >= 6 && slot.Index <= 17)
        {
            Vector3 lotusCenter = new Vector3(0f, 2.25f, 0f);
            Quaternion spin = Quaternion.Euler(0f, idleTime * 24f, 0f);
            float floatY = Mathf.Sin((idleTime * 2.2f) + slot.IdlePhaseOffset) * 0.06f;
            pos = lotusCenter + (spin * (pos - lotusCenter)) + new Vector3(0f, floatY, 0f);
            rot = spin * rot;
            return;
        }

        if (slot.Index >= 18)
        {
            Vector3 haloCenter = new Vector3(0f, 4.35f, -0.95f);
            Quaternion haloSpin = Quaternion.Euler(0f, 0f, -idleTime * 28f);
            pos = haloCenter + (haloSpin * (pos - haloCenter));
            rot = haloSpin * rot;
        }
    }

    private static void ApplySwordCageContainmentTremor(WardenPlateRuntime slot, float idleTime, Vector3 cageCenter, ref Vector3 pos, ref Quaternion rot)
    {
        // Struggling violent spherical sword-cage trying to pin down the exploding energy ball!
        float p = slot.IdlePhaseOffset * 2.3f;
        float radialPush = (Mathf.Sin((idleTime * 48f) + p) * 0.14f) + (Mathf.Cos((idleTime * 87f) + p) * 0.09f);
        Vector3 outward = pos - cageCenter;
        float dist = outward.magnitude;
        Vector3 dir = Vector3.up;
        if (dist > 0.01f)
        {
            dir = outward / dist;
        }

        Quaternion slowStrainSpin = Quaternion.Euler(Mathf.Sin(idleTime * 6.5f) * 8f, idleTime * 24f, 0f);
        Vector3 jitter = new Vector3(
            Mathf.Sin((idleTime * 64f) + p) * 0.085f,
            Mathf.Cos((idleTime * 73f) + p) * 0.085f,
            Mathf.Sin((idleTime * 57f) + p) * 0.085f
        );

        pos = cageCenter + (slowStrainSpin * (outward + (dir * radialPush))) + jitter;

        float rx = Mathf.Sin((idleTime * 69f) + p) * 6.8f;
        float ry = Mathf.Cos((idleTime * 53f) + p) * 6.8f;
        float rz = Mathf.Sin((idleTime * 83f) + p) * 6.8f;
        rot = slowStrainSpin * rot * Quaternion.Euler(rx, ry, rz);
    }

    private static bool ApplyRingSpinIfCoreArc(int index, float idleTime, Vector3 corePos, ref Vector3 pos, ref Quaternion rot)
    {
        if (index == 0)
        {
            Quaternion spin = Quaternion.Euler(idleTime * 26f, idleTime * 44f, 0f);
            pos = corePos;
            rot = spin * rot;
            return true;
        }

        if (index == 1)
        {
            Quaternion spin = Quaternion.Euler(-idleTime * 32f, -idleTime * 38f, idleTime * 18f);
            pos = corePos;
            rot = spin * rot;
            return true;
        }

        return false;
    }
}
