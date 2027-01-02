using UnityEngine;

public static class WardenIdleMotionHelper
{
    public static void TickIdle(
        WardenModelArchetype archetype,
        WardenFormId currentForm,
        WardenLocomotionState locomotion,
        float idleTime,
        WardenPlateRuntime[] plates,
        Transform coreTransform,
        Light coreLight,
        Vector3 coreTargetPos,
        Vector3 coreTargetScale)
    {
        UpdateCoreIdle(currentForm, idleTime, coreTransform, coreLight, coreTargetPos, coreTargetScale);

        if (plates == null)
        {
            return;
        }

        if (WardenLocomotionHelper.TryApplyLocomotion(archetype, currentForm, locomotion, idleTime, plates, coreTransform, coreTargetPos) == true)
        {
            return;
        }

        if (archetype == WardenModelArchetype.SwordArray)
        {
            WardenSwordMotionHelper.TickSwordArrayIdle(currentForm, idleTime, plates, coreTransform, coreLight, coreTargetPos, coreTargetScale);
            return;
        }

        for (int i = 0; i < plates.Length; i++)
        {
            WardenPlateRuntime slot = plates[i];
            Vector3 pos = slot.TargetPosition;
            Quaternion rot = slot.TargetRotation;
            Vector3 scale = slot.TargetScale;

            if (currentForm == WardenFormId.ShardAssault)
            {
                ApplyShardAssaultIdle(i, idleTime, coreTargetPos, ref pos, ref rot);
            }
            else if (currentForm == WardenFormId.Ascension && slot.IsDetachedInTarget == true)
            {
                ApplyAscensionHaloIdle(idleTime, ref pos, ref rot);
            }
            else if (currentForm == WardenFormId.FinalMeasure)
            {
                ApplyFinalMeasureIdle(slot, idleTime, ref pos, ref rot);
            }
            else if (currentForm == WardenFormId.Cavalry)
            {
                ApplyCavalryIdle(idleTime, ref pos, ref rot);
            }
            else
            {
                ApplyDefaultHoverIdle(slot, idleTime, ref pos);
            }

            slot.RootTransform.localPosition = pos;
            slot.RootTransform.localRotation = rot;
            slot.VisualTransform.localScale = scale;
        }
    }

    private static void UpdateCoreIdle(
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
                ApplyFinalMeasureCoreShake(idleTime, coreTransform, coreTargetPos, coreTargetScale);
            }
            else
            {
                float coreBob = Mathf.Sin(idleTime * 2.1f) * 0.08f;
                coreTransform.localPosition = coreTargetPos + new Vector3(0f, coreBob, 0f);
                coreTransform.localScale = coreTargetScale * (1f + (Mathf.Sin(idleTime * 3.4f) * 0.06f));
                coreTransform.localRotation = Quaternion.Euler(idleTime * 32f, idleTime * 68f, 0f);
            }
        }

        if (coreLight != null)
        {
            if (currentForm == WardenFormId.FinalMeasure)
            {
                float erraticFlicker = (Mathf.Sin(idleTime * 47f) * 0.95f) + (Mathf.Cos(idleTime * 79f) * 0.65f);
                coreLight.intensity = 5.6f + erraticFlicker;
            }
            else
            {
                float pulseBase = 2.6f;
                if (currentForm == WardenFormId.ShardAssault)
                {
                    pulseBase = 4.2f;
                }

                coreLight.intensity = pulseBase + (Mathf.Sin(idleTime * 4.2f) * 0.55f);
            }
        }
    }

    private static void ApplyFinalMeasureCoreShake(
        float idleTime,
        Transform coreTransform,
        Vector3 coreTargetPos,
        Vector3 coreTargetScale)
    {
        float jx = (Mathf.Sin(idleTime * 61f) * 0.60f) + (Mathf.Cos(idleTime * 97f) * 0.40f);
        float jy = (Mathf.Cos(idleTime * 71f) * 0.58f) + (Mathf.Sin(idleTime * 113f) * 0.42f);
        float jz = (Mathf.Sin(idleTime * 53f) * 0.62f) + (Mathf.Cos(idleTime * 89f) * 0.38f);
        Vector3 violentJitter = new Vector3(jx * 0.10f, jy * 0.10f, jz * 0.10f);

        float pulseWave = (Mathf.Sin(idleTime * 39f) * 0.095f) + (Mathf.Cos(idleTime * 73f) * 0.065f);
        float scalePulse = Mathf.Clamp(1.02f + pulseWave, 0.86f, 1.18f);
        float squashX = 1f + (Mathf.Sin(idleTime * 67f) * 0.07f);
        float squashY = 1f + (Mathf.Cos(idleTime * 83f) * 0.07f);
        float squashZ = 1f + (Mathf.Sin(idleTime * 59f) * 0.07f);

        coreTransform.localPosition = coreTargetPos + violentJitter;
        coreTransform.localScale = new Vector3(
            coreTargetScale.x * scalePulse * squashX,
            coreTargetScale.y * scalePulse * squashY,
            coreTargetScale.z * scalePulse * squashZ
        );
        coreTransform.localRotation = Quaternion.Euler(
            (idleTime * 210f) + (Mathf.Sin(idleTime * 43f) * 28f),
            (idleTime * 340f) + (Mathf.Cos(idleTime * 57f) * 32f),
            Mathf.Sin(idleTime * 63f) * 24f
        );
    }

    private static void ApplyShardAssaultIdle(int plateIndex, float idleTime, Vector3 orbCenter, ref Vector3 pos, ref Quaternion rot)
    {
        Quaternion orbSpin = Quaternion.Euler(Mathf.Sin(idleTime * 0.9f) * 14f, idleTime * 58f, 0f);
        Vector3 radial = pos - orbCenter;
        float spikePulse = 1f;
        if (plateIndex >= 8)
        {
            spikePulse = 1f + (Mathf.Sin((idleTime * 5.2f) + (plateIndex * 0.45f)) * 0.08f);
        }

        pos = orbCenter + (orbSpin * (radial * spikePulse));
        rot = orbSpin * rot;
    }

    private static void ApplyAscensionHaloIdle(float idleTime, ref Vector3 pos, ref Quaternion rot)
    {
        Vector3 haloCenter = new Vector3(0.00f, 4.86f, -0.56f);
        Quaternion haloSpin = Quaternion.Euler(0f, 0f, idleTime * 36f);
        pos = haloCenter + (haloSpin * (pos - haloCenter));
        rot = haloSpin * rot;
    }

    private static void ApplyFinalMeasureIdle(WardenPlateRuntime slot, float idleTime, ref Vector3 pos, ref Quaternion rot)
    {
        if (slot.IsDetachedInTarget == true)
        {
            Vector3 crownCenter = new Vector3(0.00f, 4.42f, -0.95f);
            Quaternion crownSpin = Quaternion.Euler(0f, 0f, -idleTime * 54f);
            float tremorX = Mathf.Sin((idleTime * 58f) + slot.IdlePhaseOffset) * 0.045f;
            float tremorY = Mathf.Cos((idleTime * 64f) + slot.IdlePhaseOffset) * 0.045f;
            pos = crownCenter + (crownSpin * (pos - crownCenter)) + new Vector3(tremorX, tremorY, 0f);
            rot = crownSpin * rot;
            return;
        }

        float phase = slot.IdlePhaseOffset * 1.9f;
        float posAmpXZ = 0.022f;
        float posAmpY = 0.012f;
        float rotAmpDeg = 1.2f;

        if (IsFinalMeasureArmPlate(slot.Index) == true)
        {
            posAmpXZ = 0.085f;
            posAmpY = 0.078f;
            rotAmpDeg = 5.5f;
        }
        else if (IsFinalMeasureHeadPlate(slot.Index) == true)
        {
            posAmpXZ = 0.056f;
            posAmpY = 0.046f;
            rotAmpDeg = 3.8f;
        }
        else if (IsFinalMeasureTorsoPlate(slot.Index) == true)
        {
            posAmpXZ = 0.048f;
            posAmpY = 0.036f;
            rotAmpDeg = 2.8f;
        }

        float sx = (Mathf.Sin((idleTime * 57f) + phase) * 0.55f) + (Mathf.Cos((idleTime * 83f) - (phase * 1.3f)) * 0.45f);
        float sy = (Mathf.Cos((idleTime * 67f) + (phase * 0.8f)) * 0.52f) + (Mathf.Sin((idleTime * 101f) + phase) * 0.48f);
        float sz = (Mathf.Sin((idleTime * 73f) - phase) * 0.56f) + (Mathf.Cos((idleTime * 113f) + (phase * 1.1f)) * 0.44f);

        pos = pos + new Vector3(sx * posAmpXZ, sy * posAmpY, sz * posAmpXZ);

        float rx = ((Mathf.Sin((idleTime * 63f) + phase) * 0.55f) + (Mathf.Cos((idleTime * 91f) - phase) * 0.45f)) * rotAmpDeg;
        float ry = ((Mathf.Cos((idleTime * 59f) - phase) * 0.55f) + (Mathf.Sin((idleTime * 107f) + phase) * 0.45f)) * rotAmpDeg;
        float rz = ((Mathf.Sin((idleTime * 79f) + (phase * 1.4f)) * 0.55f) + (Mathf.Cos((idleTime * 119f) - phase) * 0.45f)) * rotAmpDeg;
        rot = rot * Quaternion.Euler(rx, ry, rz);
    }

    private static bool IsFinalMeasureArmPlate(int index)
    {
        if (index == 11 || index == 12 || index == 13 || index == 14)
        {
            return true;
        }

        if (index == 16 || index == 17 || index == 18 || index == 19)
        {
            return true;
        }

        return false;
    }

    private static bool IsFinalMeasureTorsoPlate(int index)
    {
        if (index == 3 || index == 6 || index == 10 || index == 15)
        {
            return true;
        }

        return false;
    }

    private static bool IsFinalMeasureHeadPlate(int index)
    {
        if (index == 0 || index == 1 || index == 2)
        {
            return true;
        }

        return false;
    }

    private static void ApplyCavalryIdle(float idleTime, ref Vector3 pos, ref Quaternion rot)
    {
        float gallopBob = Mathf.Sin(idleTime * 3.4f) * 0.12f;
        float gallopPitch = Mathf.Sin(idleTime * 3.4f) * 3.5f;
        Quaternion gallopTilt = Quaternion.Euler(gallopPitch, 0f, 0f);
        Vector3 pivot = new Vector3(0f, 2.2f, 0f);
        pos = pivot + (gallopTilt * (pos - pivot)) + new Vector3(0f, gallopBob, 0f);
        rot = gallopTilt * rot;
    }

    private static void ApplyDefaultHoverIdle(WardenPlateRuntime slot, float idleTime, ref Vector3 pos)
    {
        // Connected body parts hover in unison so crystal seams stay 100% flush; detached/floating splinters breathe independently
        if (slot.IsDetachedInTarget == true || slot.Definition.BaseMeshId == WardenMeshId.AccentSplinter)
        {
            float hoverY = Mathf.Sin((idleTime * 2.1f) + slot.IdlePhaseOffset) * 0.10f;
            pos = pos + new Vector3(0f, hoverY, 0f);
            return;
        }

        float bodyHoverY = Mathf.Sin(idleTime * 1.9f) * 0.06f;
        pos = pos + new Vector3(0f, bodyHoverY, 0f);
    }

    public static Vector3 ComputeCurvedControlPoint(
        Vector3 startPos,
        Vector3 endPos,
        Vector3 delta,
        float dist,
        float arcBias,
        float arcCurveStrength,
        bool movesSignificantly)
    {
        Vector3 mid = (startPos + endPos) * 0.5f;
        if (movesSignificantly == false)
        {
            return mid;
        }

        Vector3 dir = delta / Mathf.Max(0.001f, dist);
        Vector3 lateral = Vector3.Cross(Vector3.up, dir);
        if (lateral.sqrMagnitude < 0.01f)
        {
            lateral = Vector3.right;
        }
        else
        {
            lateral = lateral.normalized;
        }

        Vector3 radial = new Vector3(mid.x, 0f, mid.z);
        if (radial.sqrMagnitude < 0.01f)
        {
            radial = lateral;
        }
        else
        {
            radial = radial.normalized;
        }

        float bowScale = Mathf.Clamp(dist * 0.52f, 0.72f, 2.35f) * arcCurveStrength;
        Vector3 offset = (lateral * (arcBias * bowScale))
            + (radial * (bowScale * 0.42f))
            + (Vector3.up * (bowScale * 0.48f));

        return mid + offset;
    }

    public static Vector3 EvaluateQuadraticBezier(Vector3 p0, Vector3 p1, Vector3 p2, float t)
    {
        float inv = 1f - t;
        return (inv * inv * p0) + (2f * inv * t * p1) + (t * t * p2);
    }

    public static Vector3 EvaluateQuadraticBezierTangent(Vector3 p0, Vector3 p1, Vector3 p2, float t)
    {
        float inv = 1f - t;
        return (2f * inv * (p1 - p0)) + (2f * t * (p2 - p1));
    }

    public static float SmoothWhipEase(float t)
    {
        float clamped = Mathf.Clamp01(t);
        if (clamped < 0.5f)
        {
            return 4f * clamped * clamped * clamped;
        }

        float inv = -2f * clamped + 2f;
        return 1f - ((inv * inv * inv) * 0.5f);
    }
}
