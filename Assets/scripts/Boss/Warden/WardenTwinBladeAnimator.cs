using UnityEngine;

public enum WardenTwinBladePhase
{
    Inactive = 0,
    LeftWindup = 1,
    LeftSlash = 2,
    RightWindup = 3,
    RightSlash = 4,
    CrossDelay = 5,
    CrossSlash = 6,
    Recover = 7
}

public class WardenTwinBladeAnimator
{
    private const int RightBladeSlot = 24;
    private const int LeftBladeSlot = 25;
    private const int LowerRightSlot = 26;
    private const int LowerLeftSlot = 27;

    private const float SingleSlashRadius = 2.68f;
    private const float CrossSlashRadius = 3.05f;
    private const float SlashTrailWidth = 0.54f;
    private const float CrossTrailWidth = 0.68f;

    private WardenTwinBladePhase _phase = WardenTwinBladePhase.Inactive;
    private float _phaseProgress;
    private float _leftYawDeg;
    private float _rightYawDeg;
    private bool _trailsManaged;

    public bool IsActive { get { return _phase != WardenTwinBladePhase.Inactive; } }
    public float CurrentLeftYawDeg { get { return _leftYawDeg; } }
    public float CurrentRightYawDeg { get { return _rightYawDeg; } }

    public void SetState(WardenTwinBladePhase phase, float progress01)
    {
        _phase = phase;
        _phaseProgress = Mathf.Clamp01(progress01);
    }

    public void Reset(WardenVisualController visuals)
    {
        _phase = WardenTwinBladePhase.Inactive;
        _phaseProgress = 0f;
        RestoreBladeTrails(visuals);
    }

    public void ApplyLateUpdate(WardenVisualController visuals)
    {
        if (_phase == WardenTwinBladePhase.Inactive)
        {
            if (_trailsManaged == true) { RestoreBladeTrails(visuals); }
            return;
        }

        if (visuals == null || visuals.CurrentModelArchetype != WardenModelArchetype.SwordArray)
        {
            return;
        }

        WardenPlateRuntime[] plates = visuals.Plates;
        if (plates == null || plates.Length <= LowerLeftSlot)
        {
            return;
        }

        WardenPlateRuntime rightSlot = plates[RightBladeSlot];
        WardenPlateRuntime leftSlot = plates[LeftBladeSlot];
        if (rightSlot == null || leftSlot == null)
        {
            return;
        }

        Vector3 baseRightPos = rightSlot.RootTransform.localPosition;
        Quaternion baseRightRot = rightSlot.RootTransform.localRotation;
        Vector3 baseLeftPos = leftSlot.RootTransform.localPosition;
        Quaternion baseLeftRot = leftSlot.RootTransform.localRotation;

        Vector3 leftPos = baseLeftPos;
        Quaternion leftRot = baseLeftRot;
        Vector3 leftScale = Vector3.one;
        bool leftTrailOn = false;
        float leftTrailWidth = SlashTrailWidth;

        Vector3 rightPos = baseRightPos;
        Quaternion rightRot = baseRightRot;
        Vector3 rightScale = Vector3.one;
        bool rightTrailOn = false;
        float rightTrailWidth = SlashTrailWidth;

        EvaluatePhasePoses(
            baseLeftPos, baseLeftRot, baseRightPos, baseRightRot,
            ref leftPos, ref leftRot, ref leftScale, ref leftTrailOn, ref leftTrailWidth,
            ref rightPos, ref rightRot, ref rightScale, ref rightTrailOn, ref rightTrailWidth
        );

        ApplySlotPose(leftSlot, leftPos, leftRot, leftScale, leftTrailOn, leftTrailWidth);
        ApplySlotPose(rightSlot, rightPos, rightRot, rightScale, rightTrailOn, rightTrailWidth);
        FlareLowerGuardBlades(plates[LowerRightSlot], plates[LowerLeftSlot]);
        _trailsManaged = true;
    }

    private void EvaluatePhasePoses(
        Vector3 baseLeftPos,
        Quaternion baseLeftRot,
        Vector3 baseRightPos,
        Quaternion baseRightRot,
        ref Vector3 leftPos,
        ref Quaternion leftRot,
        ref Vector3 leftScale,
        ref bool leftTrailOn,
        ref float leftTrailWidth,
        ref Vector3 rightPos,
        ref Quaternion rightRot,
        ref Vector3 rightScale,
        ref bool rightTrailOn,
        ref float rightTrailWidth)
    {
        float t = _phaseProgress;
        float smooth = t * t * (3.0f - (2.0f * t));
        float whip = 1.0f - ((1.0f - t) * (1.0f - t) * (1.0f - t));

        if (_phase == WardenTwinBladePhase.LeftWindup)
        {
            // First 65%: both flank swords glide clearly out into wide dueling stance; final 35%: poised hold + pulse before Beat 1
            float moveU = Mathf.Clamp01(t / 0.65f);
            float moveSmooth = moveU * moveU * (3.0f - (2.0f * moveU));
            float holdJitter = 0f;
            float holdPull = 0f;
            if (t > 0.65f)
            {
                float holdU = (t - 0.65f) / 0.35f;
                holdJitter = Mathf.Sin(Time.time * 52.0f) * 2.4f * holdU;
                holdPull = holdU * 8.0f;
            }

            _leftYawDeg = -102f - holdPull + holdJitter;
            _rightYawDeg = 76f;
            Vector3 cockPos;
            Quaternion cockRot;
            ComputeSweepPose(_leftYawDeg, 2.55f, SingleSlashRadius * 0.96f, 0.24f, 0.18f, out cockPos, out cockRot);
            leftPos = Vector3.Lerp(baseLeftPos, cockPos, moveSmooth);
            leftRot = Quaternion.Slerp(baseLeftRot, cockRot, moveSmooth);
            leftScale = Vector3.Lerp(Vector3.one, new Vector3(1.14f, 1.24f, 1.14f), moveSmooth);

            Vector3 guardPos;
            Quaternion guardRot;
            ComputeSweepPose(_rightYawDeg, 2.65f, SingleSlashRadius * 0.92f, 0.26f, -0.14f, out guardPos, out guardRot);
            rightPos = Vector3.Lerp(baseRightPos, guardPos, moveSmooth);
            rightRot = Quaternion.Slerp(baseRightRot, guardRot, moveSmooth);
            rightScale = Vector3.Lerp(Vector3.one, new Vector3(1.08f, 1.14f, 1.08f), moveSmooth);
            return;
        }

        if (_phase == WardenTwinBladePhase.LeftSlash)
        {
            float swing = EvaluateHeavySwingCurve(t);
            _leftYawDeg = Mathf.Lerp(-104f, 88f, swing);
            _rightYawDeg = Mathf.Lerp(76f, 96f, smooth);
            float heightY = Mathf.Lerp(2.35f, 1.55f, swing);
            ComputeSweepPose(_leftYawDeg, heightY, SingleSlashRadius, -0.06f, 0.22f, out leftPos, out leftRot);
            leftScale = Vector3.Lerp(new Vector3(1.12f, 1.22f, 1.12f), new Vector3(1.18f, 1.36f, 1.18f), swing);
            leftTrailOn = true;

            ComputeSweepPose(_rightYawDeg, 2.55f, SingleSlashRadius * 0.92f, 0.22f, -0.18f, out rightPos, out rightRot);
            rightScale = new Vector3(1.08f, 1.14f, 1.08f);
            return;
        }

        if (_phase == WardenTwinBladePhase.RightWindup)
        {
            // Single pause (1 -> 2): right blade pulls wide back-right in first 60% then holds a crisp readable beat!
            float pullU = Mathf.Clamp01(t / 0.60f);
            float pullSmooth = pullU * pullU * (3.0f - (2.0f * pullU));
            float rightJitter = 0f;
            if (t > 0.60f)
            {
                float holdU = (t - 0.60f) / 0.40f;
                rightJitter = Mathf.Sin(Time.time * 54.0f) * 2.2f * holdU;
            }

            _leftYawDeg = Mathf.Lerp(88f, 66f, pullSmooth);
            _rightYawDeg = Mathf.Lerp(92f, 110f, pullSmooth) + rightJitter;
            ComputeSweepPose(_leftYawDeg, 2.15f, SingleSlashRadius * 0.90f, 0.14f, 0.12f, out leftPos, out leftRot);
            ComputeSweepPose(_rightYawDeg, 2.52f, SingleSlashRadius * 0.96f, 0.24f, -0.20f, out rightPos, out rightRot);
            rightScale = new Vector3(1.14f, 1.24f, 1.14f);
            return;
        }

        if (_phase == WardenTwinBladePhase.RightSlash)
        {
            float swing = EvaluateHeavySwingCurve(t);
            _leftYawDeg = Mathf.Lerp(66f, -92f, smooth);
            _rightYawDeg = Mathf.Lerp(110f, -88f, swing);
            float heightY = Mathf.Lerp(2.25f, 1.48f, swing);
            ComputeSweepPose(_rightYawDeg, heightY, SingleSlashRadius, -0.06f, -0.22f, out rightPos, out rightRot);
            rightScale = Vector3.Lerp(new Vector3(1.12f, 1.22f, 1.12f), new Vector3(1.18f, 1.36f, 1.18f), swing);
            rightTrailOn = true;

            ComputeSweepPose(_leftYawDeg, 2.65f, SingleSlashRadius * 0.92f, 0.22f, 0.16f, out leftPos, out leftRot);
            leftScale = new Vector3(1.08f, 1.14f, 1.08f);
            return;
        }

        if (_phase == WardenTwinBladePhase.CrossDelay)
        {
            // Double pause (pause, pause -> 3): both blades sweep wide & high in first 55%, then hold & quiver before X-cross!
            float flareU = Mathf.Clamp01(t / 0.55f);
            float flareSmooth = flareU * flareU * (3.0f - (2.0f * flareU));
            float jitter = 0f;
            if (t > 0.65f)
            {
                float chargeU = (t - 0.65f) / 0.35f;
                jitter = Mathf.Sin(Time.time * 74.0f) * 4.2f * chargeU;
            }

            _leftYawDeg = Mathf.Lerp(-92f, -114f, flareSmooth) + jitter;
            _rightYawDeg = Mathf.Lerp(-88f, 114f, flareSmooth) - jitter;
            float liftY = Mathf.Lerp(2.35f, 3.05f, flareSmooth);
            float pullRad = Mathf.Lerp(SingleSlashRadius * 0.94f, CrossSlashRadius * 0.94f, flareSmooth);

            ComputeSweepPose(_leftYawDeg, liftY, pullRad, 0.28f, 0.30f, out leftPos, out leftRot);
            ComputeSweepPose(_rightYawDeg, liftY - 0.12f, pullRad, 0.24f, -0.30f, out rightPos, out rightRot);
            Vector3 tensionScale = Vector3.Lerp(new Vector3(1.10f, 1.18f, 1.10f), new Vector3(1.24f, 1.38f, 1.24f), flareSmooth);
            leftScale = tensionScale;
            rightScale = tensionScale;
            return;
        }

        if (_phase == WardenTwinBladePhase.CrossSlash)
        {
            // Violent twin X-scissor cleave straight through center from opposite flanks!
            _leftYawDeg = Mathf.Lerp(-112f, 84f, whip);
            _rightYawDeg = Mathf.Lerp(112f, -84f, whip);

            float leftY = Mathf.Lerp(2.45f, 1.42f, whip);
            float rightY = Mathf.Lerp(2.05f, 1.78f, whip);
            ComputeSweepPose(_leftYawDeg, leftY, CrossSlashRadius, -0.14f, 0.34f, out leftPos, out leftRot);
            ComputeSweepPose(_rightYawDeg, rightY, CrossSlashRadius, -0.02f, -0.34f, out rightPos, out rightRot);

            Vector3 crossScale = new Vector3(1.24f, 1.44f, 1.24f);
            leftScale = crossScale;
            rightScale = crossScale;
            leftTrailOn = true;
            rightTrailOn = true;
            leftTrailWidth = CrossTrailWidth;
            rightTrailWidth = CrossTrailWidth;
            return;
        }

        if (_phase == WardenTwinBladePhase.Recover)
        {
            Vector3 endLeftPos;
            Quaternion endLeftRot;
            Vector3 endRightPos;
            Quaternion endRightRot;
            ComputeSweepPose(84f, 1.55f, CrossSlashRadius * 0.92f, -0.10f, 0.20f, out endLeftPos, out endLeftRot);
            ComputeSweepPose(-84f, 1.78f, CrossSlashRadius * 0.92f, -0.04f, -0.20f, out endRightPos, out endRightRot);

            leftPos = Vector3.Lerp(endLeftPos, baseLeftPos, smooth);
            leftRot = Quaternion.Slerp(endLeftRot, baseLeftRot, smooth);
            leftScale = Vector3.Lerp(new Vector3(1.18f, 1.32f, 1.18f), Vector3.one, smooth);

            rightPos = Vector3.Lerp(endRightPos, baseRightPos, smooth);
            rightRot = Quaternion.Slerp(endRightRot, baseRightRot, smooth);
            rightScale = Vector3.Lerp(new Vector3(1.18f, 1.32f, 1.18f), Vector3.one, smooth);
        }
    }

    public static float EvaluateHeavySwingCurve(float t)
    {
        float clamped = Mathf.Clamp01(t);
        if (clamped < 0.52f)
        {
            float u = clamped / 0.52f;
            return 0.24f * u * u;
        }

        if (clamped < 0.84f)
        {
            float u = (clamped - 0.52f) / 0.32f;
            float accel = u * (1.28f - (0.28f * u));
            return 0.24f + (0.66f * accel);
        }

        float tailU = (clamped - 0.84f) / 0.16f;
        float easeOut = 1.0f - ((1.0f - tailU) * (1.0f - tailU));
        return 0.90f + (0.10f * easeOut);
    }

    private void ComputeSweepPose(
        float yawDeg,
        float heightY,
        float radius,
        float pitchTilt,
        float edgeBank,
        out Vector3 localPos,
        out Quaternion localRot)
    {
        float rad = yawDeg * Mathf.Deg2Rad;
        Vector3 radial = new Vector3(Mathf.Sin(rad), 0f, Mathf.Cos(rad));
        Vector3 tangent = new Vector3(radial.z, 0f, -radial.x);

        localPos = new Vector3(radial.x * radius, heightY, (radial.z * radius) + 0.55f);

        // +Y points toward razor sword tip (outward along radial); +Z is blade flat (facing upward/banked)
        Vector3 tipDir = (radial + new Vector3(0f, pitchTilt, 0f)).normalized;
        Vector3 flatNormal = (Vector3.up + (tangent * edgeBank)).normalized;
        localRot = Quaternion.LookRotation(flatNormal, tipDir);
    }

    private void ApplySlotPose(
        WardenPlateRuntime slot,
        Vector3 localPos,
        Quaternion localRot,
        Vector3 localScale,
        bool trailOn,
        float trailWidth)
    {
        slot.RootTransform.localPosition = localPos;
        slot.RootTransform.localRotation = localRot;
        slot.VisualTransform.localScale = localScale;

        if (slot.Trail != null)
        {
            slot.Trail.emitting = trailOn;
            if (trailOn == true) { slot.Trail.widthMultiplier = trailWidth; }
            else { slot.Trail.widthMultiplier = slot.BaseTrailWidth; }
        }
    }

    private void FlareLowerGuardBlades(WardenPlateRuntime lowerRight, WardenPlateRuntime lowerLeft)
    {
        float flare = 0.72f;
        if (_phase == WardenTwinBladePhase.Recover) { flare = 0.72f * (1.0f - _phaseProgress); }
        if (lowerRight != null)
        {
            lowerRight.RootTransform.localPosition = lowerRight.RootTransform.localPosition + new Vector3(flare, 0.35f * flare, -0.45f * flare);
        }
        if (lowerLeft != null)
        {
            lowerLeft.RootTransform.localPosition = lowerLeft.RootTransform.localPosition + new Vector3(-flare, 0.35f * flare, -0.45f * flare);
        }
    }

    private void RestoreBladeTrails(WardenVisualController visuals)
    {
        _trailsManaged = false;
        if (visuals == null || visuals.Plates == null || visuals.Plates.Length <= LeftBladeSlot) { return; }

        ResetSingleTrail(visuals.Plates[RightBladeSlot]);
        ResetSingleTrail(visuals.Plates[LeftBladeSlot]);
    }

    private void ResetSingleTrail(WardenPlateRuntime slot)
    {
        if (slot == null || slot.Trail == null) { return; }
        slot.Trail.emitting = false;
        slot.Trail.widthMultiplier = slot.BaseTrailWidth;
    }
}
