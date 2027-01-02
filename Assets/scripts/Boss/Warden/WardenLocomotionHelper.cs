using UnityEngine;

public class WardenLocomotionState
{
    public float WalkPhase;
    public float WalkBlend;
    public float NormalizedSpeed;

    public void Advance(WardenFormId currentForm, float horizontalSpeed, float deltaTime)
    {
        float safeDt = Mathf.Min(deltaTime, 0.05f);
        float maxRefSpeed = 2.4f;
        float phasePerMeter = 0.68f;
        if (currentForm == WardenFormId.Cavalry) { maxRefSpeed = 7.2f; phasePerMeter = 0.88f; }

        bool canLocomote = (currentForm == WardenFormId.Sentinel || currentForm == WardenFormId.Cavalry);
        float targetBlend = 0f;
        if (canLocomote == true && horizontalSpeed > 0.06f)
        {
            targetBlend = Mathf.Clamp01(horizontalSpeed / 1.1f);
            WalkPhase = WalkPhase + (horizontalSpeed * phasePerMeter * safeDt);
            if (WalkPhase > 6.2831853f) { WalkPhase = WalkPhase - 6.2831853f; }
        }

        WalkBlend = Mathf.MoveTowards(WalkBlend, targetBlend, safeDt * 3.6f);
        NormalizedSpeed = Mathf.Clamp01(horizontalSpeed / maxRefSpeed);
    }
}

public static class WardenLocomotionHelper
{
    public static bool TryApplyLocomotion(
        WardenModelArchetype archetype,
        WardenFormId currentForm,
        WardenLocomotionState state,
        float idleTime,
        WardenPlateRuntime[] plates,
        Transform coreTransform,
        Vector3 coreTargetPos)
    {
        if (state == null || plates == null || state.WalkBlend <= 0.005f) { return false; }
        if (archetype == WardenModelArchetype.SwordArray) { return WardenSwordMotionHelper.TryApplySwordLocomotion(currentForm, state, idleTime, plates, coreTransform, coreTargetPos); }
        if (currentForm == WardenFormId.Sentinel && archetype == WardenModelArchetype.JadeGolem) { ApplyGolemStompWalk(state, plates, coreTransform, coreTargetPos); return true; }
        if (currentForm == WardenFormId.Cavalry) { ApplyCavalryGallop(state, plates, coreTransform, coreTargetPos); return true; }
        if (currentForm == WardenFormId.Sentinel && archetype == WardenModelArchetype.LegacySpire) { ApplyLegacySpireWalk(state, plates, coreTransform, coreTargetPos); return true; }
        return false;
    }

    private static void ApplyGolemStompWalk(
        WardenLocomotionState state,
        WardenPlateRuntime[] plates,
        Transform coreTransform,
        Vector3 coreTargetPos)
    {
        float p = state.WalkPhase;
        float blend = state.WalkBlend;
        float speedScale = Mathf.Lerp(0.72f, 1.04f, state.NormalizedSpeed);

        // Evaluate heavy asymmetric stomp cycles for Right (p) and Left (p + PI) legs
        float rFwd;
        float rLift;
        float rImpact;
        EvaluateGolemLeg(p, out rFwd, out rLift, out rImpact);

        float lFwd;
        float lLift;
        float lImpact;
        EvaluateGolemLeg(p + Mathf.PI, out lFwd, out lLift, out lImpact);

        float impactDrop = Mathf.Max(rImpact, lImpact);
        float weightShiftX = (lLift - rLift) * 0.24f * blend;
        float bodyBobY = (((rLift + lLift) * 0.09f) - (impactDrop * 0.14f) - 0.04f) * blend;
        float torsoRollZ = ((rLift - lLift) * 4.4f - 1.5f) * blend;
        float torsoYaw = (rFwd - lFwd) * 3.8f * blend;
        float torsoLeanX = (7.5f + (impactDrop * 2.5f)) * blend * speedScale;
        float pelvisYaw = (lFwd - rFwd) * 2.8f * blend;

        Vector3 bodyShift = new Vector3(weightShiftX, bodyBobY, 0f);
        Quaternion pelvisRot = Quaternion.Euler(torsoLeanX * 0.3f, pelvisYaw, torsoRollZ * 0.35f);
        Quaternion torsoRot = Quaternion.Euler(torsoLeanX, torsoYaw, torsoRollZ);
        Quaternion headRot = Quaternion.Euler(7f + (impactDrop * 2.0f), -torsoYaw * 0.45f, -3f);

        Vector3 torsoPivot = new Vector3(weightShiftX, 3.04f + bodyBobY, 0f);
        ApplyUpperBodyHeave(plates, torsoPivot, bodyShift, pelvisRot, torsoRot, headRot, blend);

        if (coreTransform != null)
        {
            Vector3 cPos = RotateAroundPivot(coreTargetPos + bodyShift, torsoPivot, torsoRot);
            coreTransform.localPosition = Vector3.Lerp(coreTargetPos, cPos, blend);
        }

        // Right Jade Arm: heavy low-hanging stone pendulum (zero jaunty jogging arm-pump!)
        float rArmPitch = (-rFwd * 7.5f * speedScale) + 6f;
        float rForePitch = rArmPitch - 11f;
        Vector3 rShoulder = RotateAroundPivot(new Vector3(1.30f, 4.60f, 0.02f) + bodyShift, torsoPivot, torsoRot);
        Vector3 rElbow;
        Vector3 rWrist;
        BlendArmWalk(
            plates, 11, 12, 13, rShoulder,
            new Vector3(rArmPitch, torsoYaw * 0.6f, 11f), 0.60f,
            new Vector3(rForePitch, torsoYaw * 0.6f, 7f), 0.70f,
            new Vector3(rForePitch + 2f, torsoYaw * 0.6f, 5f), 0.32f,
            0.09f, blend, out rElbow, out rWrist
        );
        BlendSlot(plates[14], Vector3.Lerp(rElbow, rWrist, 0.84f), Quaternion.Euler(rForePitch, torsoYaw * 0.6f, 7f), blend);

        // Left Corrupted Crystal Arm: sluggish, dead-heavy crystal weight dragging behind each heave!
        float lArmPitch = (Mathf.Sin(p - 0.75f) * 4.5f * speedScale) + 9f;
        float lForePitch = lArmPitch - 8f;
        Vector3 lShoulder = RotateAroundPivot(new Vector3(-1.34f, 4.62f, 0.06f) + bodyShift, torsoPivot, torsoRot);
        Vector3 lElbow;
        Vector3 lWrist;
        BlendArmWalk(
            plates, 16, 17, 18, lShoulder,
            new Vector3(lArmPitch, torsoYaw * 0.6f, -15f), 0.64f,
            new Vector3(lForePitch, torsoYaw * 0.6f, -10f), 0.82f,
            new Vector3(lForePitch + 3f, torsoYaw * 0.6f, -8f), 0.40f,
            0.10f, blend, out lElbow, out lWrist
        );
        BlendSlot(plates[19], lElbow, Quaternion.Euler(lForePitch * 0.5f, torsoYaw * 0.6f, -11f), blend);

        // Right & Left Heavy Stomping Pillar Legs (stiff heavy knee-lift + flat-footed floor slap!)
        Vector3 rHip = RotateAroundPivot(new Vector3(0.44f, 2.94f, 0.02f) + bodyShift, torsoPivot, pelvisRot);
        Vector3 rKnee;
        Vector3 rAnkle;
        Quaternion rShinRot;
        BlendGolemLeg(plates, 20, 21, 23, rHip, rFwd, rLift, speedScale, 4.5f, blend, out rKnee, out rAnkle, out rShinRot);
        Vector3 rShinMid = Vector3.Lerp(rKnee, rAnkle, 0.58f);
        BlendSlot(plates[22], rShinMid + (rShinRot * new Vector3(0.18f, 0.04f, 0.08f)), rShinRot * Quaternion.Euler(-10f, 18f, -34f), blend);

        Vector3 lHip = RotateAroundPivot(new Vector3(-0.44f, 2.94f, 0.02f) + bodyShift, torsoPivot, pelvisRot);
        Vector3 lKnee;
        Vector3 lAnkle;
        Quaternion lShinRot;
        BlendGolemLeg(plates, 24, 25, 27, lHip, lFwd, lLift, speedScale, -4.5f, blend, out lKnee, out lAnkle, out lShinRot);
        BlendSlot(plates[26], lKnee + (lShinRot * new Vector3(-0.18f, -0.04f, 0.08f)), lShinRot * Quaternion.Euler(-14f, -14f, 24f), blend);
    }

    private static void EvaluateGolemLeg(float phaseRad, out float swingFwd, out float liftAmt, out float stompImpact)
    {
        float twoPi = 6.2831853f;
        float wrapped = phaseRad % twoPi;
        if (wrapped < 0f) { wrapped = wrapped + twoPi; }
        float u = wrapped / twoPi;

        stompImpact = 0f;
        if (u < 0.42f)
        {
            // Heavy haul & lift phase (42% of cycle)
            float t = u / 0.42f;
            float smoothT = t * t * (3f - (2f * t));
            swingFwd = Mathf.Lerp(-1f, 1f, smoothT);
            liftAmt = Mathf.Pow(Mathf.Sin(t * Mathf.PI), 1.15f);
            return;
        }

        liftAmt = 0f;
        if (u < 0.52f)
        {
            // Sharp flat-footed stomp impact + brief grounded weight compression pause!
            float tImp = (u - 0.42f) / 0.10f;
            swingFwd = 1f;
            stompImpact = Mathf.Sin(tImp * Mathf.PI);
            return;
        }

        // Planted stone stance sweeping beneath the heavy body (48% of cycle -> 58% total grounded!)
        float tStance = (u - 0.52f) / 0.48f;
        swingFwd = Mathf.Lerp(1f, -1f, tStance);
    }

    private static void ApplyUpperBodyHeave(
        WardenPlateRuntime[] plates,
        Vector3 torsoPivot,
        Vector3 bodyShift,
        Quaternion pelvisRot,
        Quaternion torsoRot,
        Quaternion headRot,
        float blend)
    {
        int[] pelvisIds = new int[] { 7, 5 };
        for (int i = 0; i < pelvisIds.Length; i++)
        {
            WardenPlateRuntime slot = plates[pelvisIds[i]];
            Vector3 pPos = RotateAroundPivot(slot.TargetPosition + bodyShift, torsoPivot, pelvisRot);
            BlendSlot(slot, pPos, pelvisRot * slot.TargetRotation, blend);
        }

        int[] torsoIds = new int[] { 3, 6, 4, 8, 9, 10, 15 };
        for (int i = 0; i < torsoIds.Length; i++)
        {
            WardenPlateRuntime slot = plates[torsoIds[i]];
            Vector3 tPos = RotateAroundPivot(slot.TargetPosition + bodyShift, torsoPivot, torsoRot);
            BlendSlot(slot, tPos, torsoRot * slot.TargetRotation, blend);
        }

        int[] headIds = new int[] { 0, 1, 2 };
        for (int i = 0; i < headIds.Length; i++)
        {
            WardenPlateRuntime slot = plates[headIds[i]];
            Vector3 hPos = RotateAroundPivot(slot.TargetPosition + bodyShift, torsoPivot, torsoRot);
            BlendSlot(slot, hPos, headRot, blend);
        }
    }

    private static void BlendArmWalk(
        WardenPlateRuntime[] plates,
        int upperIdx, int lowerIdx, int handIdx,
        Vector3 startJoint,
        Vector3 upperEuler, float upperHalfLen,
        Vector3 lowerEuler, float lowerHalfLen,
        Vector3 handEuler, float handWristOffset,
        float gap, float blend,
        out Vector3 elbowJoint, out Vector3 wristJoint)
    {
        Quaternion qUpper = Quaternion.Euler(upperEuler);
        Vector3 upperCenter = startJoint + (qUpper * new Vector3(0f, -upperHalfLen, 0f));
        elbowJoint = startJoint + (qUpper * new Vector3(0f, -(upperHalfLen * 2f) - gap, 0f));

        Quaternion qLower = Quaternion.Euler(lowerEuler);
        Vector3 lowerCenter = elbowJoint + (qLower * new Vector3(0f, -lowerHalfLen, 0f));
        wristJoint = elbowJoint + (qLower * new Vector3(0f, -(lowerHalfLen * 2f) - (gap * 0.8f), 0f));

        Quaternion qHand = Quaternion.Euler(handEuler);
        Vector3 handCenter = wristJoint + (qHand * new Vector3(0f, -handWristOffset, 0f));

        BlendSlot(plates[upperIdx], upperCenter, qUpper, blend);
        BlendSlot(plates[lowerIdx], lowerCenter, qLower, blend);
        BlendSlot(plates[handIdx], handCenter, qHand, blend);
    }

    private static void BlendGolemLeg(
        WardenPlateRuntime[] plates,
        int thighIdx, int shinIdx, int footIdx,
        Vector3 hipJoint,
        float swingFwd,
        float liftAmt,
        float speedScale,
        float outwardRollZ,
        float blend,
        out Vector3 kneeJoint, out Vector3 ankleJoint, out Quaternion qShin)
    {
        // Stiff, heavy stone-piston stride: modest thigh arc + heavy knee-lift + flat stomp landing!
        float thighPitchX = (-swingFwd * 17f * speedScale) - (liftAmt * 14f * speedScale);
        float kneeBend = (liftAmt * 24f * speedScale) + (Mathf.Max(0f, -swingFwd) * 8f * speedScale) + 4f;
        float shinPitchX = thighPitchX + kneeBend;

        Quaternion qThigh = Quaternion.Euler(thighPitchX, outwardRollZ * 1.4f, outwardRollZ);
        Vector3 thighCenter = hipJoint + (qThigh * new Vector3(0f, -0.68f, 0f));
        kneeJoint = hipJoint + (qThigh * new Vector3(0f, -1.43f, 0f));

        qShin = Quaternion.Euler(shinPitchX, outwardRollZ * 1.6f, outwardRollZ * 0.5f);
        Vector3 shinCenter = kneeJoint + (qShin * new Vector3(0f, -0.74f, 0f));
        ankleJoint = kneeJoint + (qShin * new Vector3(0f, -1.53f, 0f));

        // Keep stone sabatons flat and parallel to ground so each step SLAMS flat like a colossus!
        float footPitchX = liftAmt * 5f;
        float footY = Mathf.Max(0.03f, (ankleJoint.y - 0.14f) + (liftAmt * 0.22f));
        Vector3 footPos = new Vector3(ankleJoint.x, footY, ankleJoint.z);
        Quaternion qFoot = Quaternion.Euler(footPitchX, outwardRollZ * 2.2f, 0f);

        BlendSlot(plates[thighIdx], thighCenter, qThigh, blend);
        BlendSlot(plates[shinIdx], shinCenter, qShin, blend);
        BlendSlot(plates[footIdx], footPos, qFoot, blend);
    }

    private static void ApplyCavalryGallop(
        WardenLocomotionState state,
        WardenPlateRuntime[] plates,
        Transform coreTransform,
        Vector3 coreTargetPos)
    {
        float p = state.WalkPhase;
        float blend = state.WalkBlend;

        float gallopBob = Mathf.Sin(p) * 0.22f * blend;
        float gallopPitch = Mathf.Cos(p) * 6.5f * blend;
        Quaternion bodyTilt = Quaternion.Euler(gallopPitch, 0f, 0f);
        Vector3 pivot = new Vector3(0f, 2.50f, 0f);

        if (coreTransform != null)
        {
            Vector3 cPos = RotateAroundPivot(coreTargetPos, pivot, bodyTilt) + new Vector3(0f, gallopBob, 0f);
            coreTransform.localPosition = Vector3.Lerp(coreTargetPos, cPos, blend);
        }

        for (int i = 0; i < plates.Length; i++)
        {
            WardenPlateRuntime slot = plates[i];
            Vector3 pos = RotateAroundPivot(slot.TargetPosition, pivot, bodyTilt) + new Vector3(0f, gallopBob, 0f);
            Quaternion rot = bodyTilt * slot.TargetRotation;

            if (i == 22 || i == 26)
            {
                float legOff = 0f;
                if (i == 26) { legOff = 0.52f; }
                float swing = Mathf.Sin(p + legOff) * 34f * blend;
                Vector3 fPivot = new Vector3(slot.TargetPosition.x, 2.68f + gallopBob, 1.78f);
                Quaternion legQ = Quaternion.Euler(swing, 0f, 0f);
                pos = RotateAroundPivot(pos, fPivot, legQ);
                rot = legQ * rot;
            }
            else if (i == 14 || i == 19)
            {
                float legOff = Mathf.PI;
                if (i == 19) { legOff = Mathf.PI + 0.48f; }
                float swing = Mathf.Sin(p + legOff) * 32f * blend;
                Vector3 hPivot = new Vector3(slot.TargetPosition.x, 2.74f + gallopBob, -1.78f);
                Quaternion legQ = Quaternion.Euler(swing, 0f, 0f);
                pos = RotateAroundPivot(pos, hPivot, legQ);
                rot = legQ * rot;
            }

            BlendSlot(slot, pos, rot, blend);
        }
    }

    private static void ApplyLegacySpireWalk(
        WardenLocomotionState state,
        WardenPlateRuntime[] plates,
        Transform coreTransform,
        Vector3 coreTargetPos)
    {
        float p = state.WalkPhase;
        float blend = state.WalkBlend;
        float hoverBob = Mathf.Sin(p * 2f) * 0.10f * blend;
        Quaternion lean = Quaternion.Euler(10f * blend, 0f, 0f);
        Vector3 pivot = new Vector3(0f, 2.4f, 0f);

        if (coreTransform != null)
        {
            coreTransform.localPosition = RotateAroundPivot(coreTargetPos, pivot, lean) + new Vector3(0f, hoverBob, 0f);
        }

        for (int i = 0; i < plates.Length; i++)
        {
            WardenPlateRuntime slot = plates[i];
            Vector3 pos = RotateAroundPivot(slot.TargetPosition, pivot, lean) + new Vector3(0f, hoverBob, 0f);
            Quaternion rot = lean * slot.TargetRotation;
            BlendSlot(slot, pos, rot, blend);
        }
    }

    public static void TickWalkTestOrbit(
        Transform host,
        Vector3 homePos,
        WardenFormId currentForm,
        float walkSpeed,
        float walkRadius,
        float deltaTime,
        ref float orbitAngle)
    {
        if (host == null) { return; }
        float speed = walkSpeed;
        if (currentForm == WardenFormId.Cavalry) { speed = walkSpeed * 3.1f; }
        float safeRadius = Mathf.Max(2.5f, walkRadius);
        orbitAngle = orbitAngle + ((speed / safeRadius) * deltaTime);

        Vector3 center = new Vector3(homePos.x, homePos.y, -1.5f);
        Vector3 nextPos = center + new Vector3(Mathf.Sin(orbitAngle) * safeRadius, 0f, Mathf.Cos(orbitAngle) * safeRadius);
        Vector3 moveDir = nextPos - host.position;
        moveDir.y = 0f;
        host.position = nextPos;
        if (moveDir.sqrMagnitude > 0.0001f)
        {
            Quaternion targetRot = Quaternion.LookRotation(moveDir.normalized, Vector3.up);
            host.rotation = Quaternion.RotateTowards(host.rotation, targetRot, 360f * deltaTime);
        }
    }

    private static void BlendSlot(WardenPlateRuntime slot, Vector3 walkPos, Quaternion walkRot, float blend)
    {
        if (slot == null || slot.RootTransform == null) { return; }
        slot.RootTransform.localPosition = Vector3.Lerp(slot.TargetPosition, walkPos, blend);
        slot.RootTransform.localRotation = Quaternion.Slerp(slot.TargetRotation, walkRot, blend);
        slot.VisualTransform.localScale = slot.TargetScale;
    }

    private static Vector3 RotateAroundPivot(Vector3 point, Vector3 pivot, Quaternion rotation)
    {
        return pivot + (rotation * (point - pivot));
    }
}
