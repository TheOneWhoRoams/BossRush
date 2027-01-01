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
            float coreBob = Mathf.Sin(idleTime * 2.1f) * 0.08f;
            Vector3 tremble = Vector3.zero;
            if (currentForm == WardenFormId.FinalMeasure)
            {
                tremble = new Vector3(
                    Mathf.Sin(idleTime * 46f) * 0.035f,
                    Mathf.Cos(idleTime * 53f) * 0.025f,
                    Mathf.Sin(idleTime * 39f) * 0.035f
                );
            }

            coreTransform.localPosition = coreTargetPos + new Vector3(0f, coreBob, 0f) + tremble;
            coreTransform.localScale = coreTargetScale * (1f + (Mathf.Sin(idleTime * 3.4f) * 0.06f));
            coreTransform.localRotation = Quaternion.Euler(idleTime * 32f, idleTime * 68f, 0f);
        }

        if (coreLight != null)
        {
            float pulseBase = 2.6f;
            if (currentForm == WardenFormId.ShardAssault || currentForm == WardenFormId.FinalMeasure)
            {
                pulseBase = 4.2f;
            }

            coreLight.intensity = pulseBase + (Mathf.Sin(idleTime * 4.2f) * 0.55f);
        }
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
            Quaternion ringSpin = Quaternion.Euler(0f, idleTime * 16f, 0f);
            float bob = Mathf.Sin((idleTime * 2.4f) + slot.IdlePhaseOffset) * 0.10f;
            pos = (ringSpin * pos) + new Vector3(0f, bob, 0f);
            rot = ringSpin * rot;
        }
        else
        {
            Vector3 shiver = new Vector3(
                Mathf.Sin((idleTime * 42f) + slot.IdlePhaseOffset) * 0.022f,
                Mathf.Cos((idleTime * 48f) + slot.IdlePhaseOffset) * 0.016f,
                0f
            );
            pos = pos + shiver;
        }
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
