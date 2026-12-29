using UnityEngine;

public class PlayerActionPoseHelper
{
    public void AnimateAirbornePose(
        float dt,
        float idleTime,
        float poseBlendSpeed,
        float verticalVelocity,
        bool suppressRightHand,
        Vector3 swordIdleEuler,
        PlayerLocomotionVisuals locomotionVisuals,
        ref PlayerLocomotionRig rig)
    {
        float blend = Mathf.Clamp01(poseBlendSpeed * dt);
        float riseFactor = Mathf.Clamp(verticalVelocity / 8f, -1f, 1f);

        SetPivotTarget(
            rig.TorsoPivot,
            rig.TorsoRestPos + new Vector3(0f, 0.05f * riseFactor, 0f),
            Quaternion.Euler(-8f * riseFactor, 0f, 0f),
            blend
        );
        SetPivotTarget(
            rig.HeadPivot,
            rig.HeadRestPos + new Vector3(0f, 0.07f * riseFactor, 0f),
            Quaternion.Euler(-6f * riseFactor, 0f, 0f),
            blend
        );

        if (locomotionVisuals != null)
        {
            locomotionVisuals.AnimateScarf(dt, idleTime, 1f, ref rig);
        }

        SetPivotTarget(
            rig.LeftFootPivot,
            rig.LeftFootRestPos + new Vector3(0f, 0.16f, -0.10f),
            Quaternion.Euler(28f, 0f, 0f),
            blend
        );
        SetPivotTarget(
            rig.RightFootPivot,
            rig.RightFootRestPos + new Vector3(0f, 0.10f, 0.14f),
            Quaternion.Euler(-18f, 0f, 0f),
            blend
        );
        SetPivotTarget(
            rig.LeftHandPivot,
            rig.LeftHandRestPos + new Vector3(-0.08f, 0.22f, 0.06f),
            Quaternion.Euler(-35f, 0f, 18f),
            blend
        );

        if (suppressRightHand == false)
        {
            SetPivotTarget(
                rig.RightHandPivot,
                rig.RightHandRestPos + new Vector3(0.08f, 0.18f, 0.04f),
                Quaternion.Euler(swordIdleEuler.x - 16f, swordIdleEuler.y, swordIdleEuler.z - 12f),
                blend
            );
        }
    }

    public void AnimateStaggerPose(
        float dt,
        float idleTime,
        PlayerLocomotionVisuals locomotionVisuals,
        ref PlayerLocomotionRig rig)
    {
        float blend = Mathf.Clamp01(18f * dt);
        float wobble = Mathf.Sin(idleTime * 22f) * 6f;

        SetPivotTarget(
            rig.TorsoPivot,
            rig.TorsoRestPos + new Vector3(0f, -0.04f, -0.08f),
            Quaternion.Euler(-16f, wobble, 0f),
            blend
        );
        SetPivotTarget(
            rig.HeadPivot,
            rig.HeadRestPos + new Vector3(0f, -0.05f, -0.12f),
            Quaternion.Euler(-22f, -wobble, 0f),
            blend
        );
        SetPivotTarget(
            rig.LeftHandPivot,
            rig.LeftHandRestPos + new Vector3(-0.14f, 0.12f, -0.12f),
            Quaternion.Euler(-40f, 0f, 25f),
            blend
        );
        SetPivotTarget(
            rig.RightHandPivot,
            rig.RightHandRestPos + new Vector3(0.14f, 0.12f, -0.12f),
            Quaternion.Euler(-45f, 0f, -25f),
            blend
        );
        SetPivotTarget(rig.LeftFootPivot, rig.LeftFootRestPos, Quaternion.identity, blend);
        SetPivotTarget(rig.RightFootPivot, rig.RightFootRestPos, Quaternion.identity, blend);

        if (locomotionVisuals != null)
        {
            locomotionVisuals.AnimateScarf(dt, idleTime, 0.4f, ref rig);
        }
    }

    public void AnimateHealingPose(
        float dt,
        float idleTime,
        ref float healTimer,
        float poseBlendSpeed,
        float healAnimationDuration,
        float healDrinkPeakTime,
        Vector3 healHandLocalPos,
        Vector3 healHandDrinkEuler,
        Vector3 swordIdleEuler,
        float locomotionIntensity,
        PlayerLocomotionVisuals locomotionVisuals,
        ref PlayerLocomotionRig rig,
        ref PlayerLocomotionSettings settings)
    {
        float blend = Mathf.Clamp01(poseBlendSpeed * dt);
        healTimer = healTimer + dt;

        float raiseDuration = 0.32f;
        float lowerStart = Mathf.Max(healDrinkPeakTime + 0.35f, healAnimationDuration - 0.35f);
        float drinkWeight = 0f;
        if (healTimer < raiseDuration)
        {
            drinkWeight = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(healTimer / raiseDuration));
        }
        else if (healTimer <= lowerStart)
        {
            drinkWeight = 1f;
        }
        else
        {
            float lowerDuration = Mathf.Max(0.1f, healAnimationDuration - lowerStart);
            drinkWeight = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((healTimer - lowerStart) / lowerDuration));
        }

        float gulpBob = Mathf.Sin(healTimer * 10f) * 0.02f * drinkWeight;

        if (locomotionVisuals != null)
        {
            locomotionVisuals.AnimateFeetLocomotion(blend, 0.85f, ref rig, ref settings);
            locomotionVisuals.AnimateScarf(dt, idleTime, locomotionIntensity * 0.65f, ref rig);
        }

        SetPivotTarget(
            rig.TorsoPivot,
            rig.TorsoRestPos + new Vector3(0f, gulpBob * 0.5f, 0f),
            Quaternion.Euler(-6f * drinkWeight, 0f, 0f),
            blend
        );
        SetPivotTarget(
            rig.HeadPivot,
            rig.HeadRestPos + new Vector3(0f, 0.02f * drinkWeight, -0.04f * drinkWeight),
            Quaternion.Euler(-18f * drinkWeight, 0f, 0f),
            blend
        );

        Vector3 targetLeftPos = Vector3.Lerp(rig.LeftHandRestPos, healHandLocalPos, drinkWeight);
        targetLeftPos.y = targetLeftPos.y + gulpBob;
        SetPivotTarget(
            rig.LeftHandPivot,
            targetLeftPos,
            Quaternion.Slerp(Quaternion.identity, Quaternion.Euler(healHandDrinkEuler), drinkWeight),
            blend
        );

        SetPivotTarget(
            rig.RightHandPivot,
            rig.RightHandRestPos + new Vector3(0.06f * drinkWeight, -0.04f * drinkWeight, -0.04f * drinkWeight),
            Quaternion.Euler(swordIdleEuler.x + (12f * drinkWeight), swordIdleEuler.y, swordIdleEuler.z),
            blend
        );
    }

    public void AnimateShootingPose(
        float dt,
        float idleTime,
        float chargeProgress,
        bool isCharged,
        Vector3 aimLeftHandPos,
        Vector3 aimRightHandPos,
        Vector3 swordIdleEuler,
        float locomotionIntensity,
        PlayerLocomotionVisuals locomotionVisuals,
        ref PlayerLocomotionRig rig,
        ref PlayerLocomotionSettings settings)
    {
        float blend = Mathf.Clamp01(16f * dt);

        if (locomotionVisuals != null)
        {
            locomotionVisuals.AnimateFeetLocomotion(blend, 0.80f, ref rig, ref settings);
            locomotionVisuals.AnimateScarf(dt, idleTime, 0.35f + (locomotionIntensity * 0.55f), ref rig);
        }

        float recoilJitter = 0f;
        if (isCharged == true)
        {
            recoilJitter = Mathf.Sin(idleTime * 28f) * 0.012f;
        }

        SetPivotTarget(rig.TorsoPivot, rig.TorsoRestPos + new Vector3(0f, 0.02f, 0f), Quaternion.Euler(4f, 18f, 0f), blend);
        SetPivotTarget(rig.HeadPivot, rig.HeadRestPos + new Vector3(0f, 0.01f, 0.02f), Quaternion.Euler(2f, 0f, 0f), blend);
        SetPivotTarget(
            rig.LeftHandPivot,
            aimLeftHandPos + new Vector3(recoilJitter, recoilJitter, -0.05f * chargeProgress),
            Quaternion.identity,
            blend
        );
        SetPivotTarget(
            rig.RightHandPivot,
            aimRightHandPos,
            Quaternion.Euler(swordIdleEuler.x - 10f, swordIdleEuler.y + 18f, swordIdleEuler.z - 8f),
            blend
        );
    }

    public void ApplyLandingSquash(
        float dt,
        float landingSquashDuration,
        ref float landingSquashTimer,
        Transform visualRoot)
    {
        if (visualRoot == null)
        {
            return;
        }

        if (landingSquashTimer > 0f)
        {
            landingSquashTimer = landingSquashTimer - dt;
            if (landingSquashTimer < 0f)
            {
                landingSquashTimer = 0f;
            }

            float t = landingSquashTimer / landingSquashDuration;
            float squashY = Mathf.Lerp(1f, 0.84f, t);
            float stretchXZ = Mathf.Lerp(1f, 1.12f, t);
            visualRoot.localScale = new Vector3(stretchXZ, squashY, stretchXZ);
        }
        else if (visualRoot.localScale != Vector3.one)
        {
            visualRoot.localScale = Vector3.one;
        }
    }

    public void PopulateRigs(
        Transform playerTransform,
        Transform torsoPivot,
        Transform headPivot,
        Transform scarfTailPivot,
        Transform leftHandPivot,
        Transform rightHandPivot,
        Transform leftFootPivot,
        Transform rightFootPivot,
        Transform weaponPivot,
        Vector3 swordIdleEuler,
        Vector3 attackHandLocalOffset,
        float attackSnapSpeed,
        out PlayerLocomotionRig locomotionRig,
        out PlayerMeleeRig meleeRig)
    {
        locomotionRig = new PlayerLocomotionRig();
        meleeRig = new PlayerMeleeRig();

        Vector3 torsoRest = Vector3.zero;
        Vector3 headRest = Vector3.zero;
        Vector3 leftHandRest = Vector3.zero;
        Vector3 rightHandRest = Vector3.zero;
        Vector3 leftFootRest = Vector3.zero;
        Vector3 rightFootRest = Vector3.zero;
        Quaternion scarfRest = Quaternion.identity;

        if (torsoPivot != null)
        {
            torsoRest = torsoPivot.localPosition;
        }
        if (headPivot != null)
        {
            headRest = headPivot.localPosition;
        }
        if (leftHandPivot != null)
        {
            leftHandRest = leftHandPivot.localPosition;
        }
        if (rightHandPivot != null)
        {
            rightHandRest = rightHandPivot.localPosition;
        }
        if (leftFootPivot != null)
        {
            leftFootRest = leftFootPivot.localPosition;
        }
        if (rightFootPivot != null)
        {
            rightFootRest = rightFootPivot.localPosition;
        }
        if (scarfTailPivot != null)
        {
            scarfRest = scarfTailPivot.localRotation;
        }

        locomotionRig.TorsoPivot = torsoPivot;
        locomotionRig.HeadPivot = headPivot;
        locomotionRig.ScarfTailPivot = scarfTailPivot;
        locomotionRig.LeftHandPivot = leftHandPivot;
        locomotionRig.RightHandPivot = rightHandPivot;
        locomotionRig.LeftFootPivot = leftFootPivot;
        locomotionRig.RightFootPivot = rightFootPivot;
        locomotionRig.TorsoRestPos = torsoRest;
        locomotionRig.HeadRestPos = headRest;
        locomotionRig.LeftHandRestPos = leftHandRest;
        locomotionRig.RightHandRestPos = rightHandRest;
        locomotionRig.LeftFootRestPos = leftFootRest;
        locomotionRig.RightFootRestPos = rightFootRest;
        locomotionRig.ScarfRestRot = scarfRest;
        locomotionRig.SwordIdleEuler = swordIdleEuler;

        meleeRig.PlayerTransform = playerTransform;
        meleeRig.TorsoPivot = torsoPivot;
        meleeRig.HeadPivot = headPivot;
        meleeRig.ScarfTailPivot = scarfTailPivot;
        meleeRig.LeftHandPivot = leftHandPivot;
        meleeRig.RightHandPivot = rightHandPivot;
        meleeRig.LeftFootPivot = leftFootPivot;
        meleeRig.RightFootPivot = rightFootPivot;
        meleeRig.WeaponPivot = weaponPivot;
        meleeRig.TorsoRestPos = torsoRest;
        meleeRig.HeadRestPos = headRest;
        meleeRig.LeftHandRestPos = leftHandRest;
        meleeRig.RightHandRestPos = rightHandRest;
        meleeRig.LeftFootRestPos = leftFootRest;
        meleeRig.RightFootRestPos = rightFootRest;
        meleeRig.ScarfRestRot = scarfRest;
        meleeRig.SwordIdleEuler = swordIdleEuler;
        meleeRig.AttackHandOffset = attackHandLocalOffset;
        meleeRig.AttackSnapSpeed = attackSnapSpeed;
    }

    private void SetPivotTarget(Transform pivot, Vector3 targetLocalPos, Quaternion targetLocalRot, float blend)
    {
        if (pivot == null)
        {
            return;
        }

        pivot.localPosition = Vector3.Lerp(pivot.localPosition, targetLocalPos, blend);
        pivot.localRotation = Quaternion.Slerp(pivot.localRotation, targetLocalRot, blend);
    }
}
