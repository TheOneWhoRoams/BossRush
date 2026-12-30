using UnityEngine;

public class PlayerRollVisuals
{
    private const float TouchdownCrouchDropY = -0.22f;

    private readonly PlayerRollDustVfx _dustVfx = new PlayerRollDustVfx();
    private readonly PlayerDirectionalRollPoseHelper _poseHelper = new PlayerDirectionalRollPoseHelper();
    private bool _wasInRoll;
    private bool _hasSpawnedTouchdownDust;

    public void Initialize(string ownerName)
    {
        _dustVfx.Initialize(ownerName);
    }

    public void HideDust()
    {
        _dustVfx.Hide();
    }

    public void Dispose()
    {
        _dustVfx.Dispose();
    }

    public void TickDust(float dt)
    {
        _dustVfx.Tick(dt);
    }

    public void EnsureResetFromRoll(Transform visualRoot)
    {
        if (_wasInRoll == false)
        {
            return;
        }

        _wasInRoll = false;
        _hasSpawnedTouchdownDust = false;

        if (visualRoot != null)
        {
            visualRoot.localPosition = Vector3.zero;
            visualRoot.localRotation = Quaternion.identity;
            visualRoot.localScale = Vector3.one;
        }
    }

    public void Animate(
        float dt,
        PlayerMotor motor,
        Transform playerTransform,
        Transform visualRoot,
        Transform torsoPivot,
        Transform headPivot,
        Transform leftFootPivot,
        Transform rightFootPivot,
        Transform leftHandPivot,
        Transform rightHandPivot,
        Vector3 torsoRestPos,
        Vector3 headRestPos,
        Vector3 leftFootRestPos,
        Vector3 rightFootRestPos,
        Vector3 leftHandRestPos,
        Vector3 rightHandRestPos,
        Vector3 swordIdleEuler)
    {
        if (_wasInRoll == false)
        {
            _wasInRoll = true;
            _hasSpawnedTouchdownDust = false;
        }

        bool isInRecovery = false;
        float leapProgress = 0.5f;
        float recoveryProgress = 0f;
        float localRollX = 0f;
        float localRollZ = 1f;
        Vector3 worldRollDir = Vector3.forward;

        if (playerTransform != null)
        {
            worldRollDir = playerTransform.forward;
        }

        if (motor != null)
        {
            isInRecovery = motor.IsInRollRecovery;
            leapProgress = motor.RollLeapProgress;
            recoveryProgress = motor.RollRecoveryProgress;
            localRollX = motor.LocalRollDirX;
            localRollZ = motor.LocalRollDirZ;
            if (motor.ActiveRollDirection.sqrMagnitude > 0.001f)
            {
                worldRollDir = motor.ActiveRollDirection;
            }
        }

        if (isInRecovery == false)
        {
            AnimateLeapPhase(
                dt,
                leapProgress,
                localRollX,
                localRollZ,
                visualRoot,
                torsoPivot,
                headPivot,
                leftFootPivot,
                rightFootPivot,
                leftHandPivot,
                rightHandPivot,
                torsoRestPos,
                headRestPos,
                leftFootRestPos,
                rightFootRestPos,
                leftHandRestPos,
                rightHandRestPos
            );
        }
        else
        {
            if (_hasSpawnedTouchdownDust == false)
            {
                _hasSpawnedTouchdownDust = true;
                _dustVfx.SpawnTouchdownDust(playerTransform, worldRollDir);
            }

            AnimateRecoveryPhase(
                dt,
                recoveryProgress,
                localRollX,
                localRollZ,
                visualRoot,
                torsoPivot,
                headPivot,
                leftFootPivot,
                rightFootPivot,
                leftHandPivot,
                rightHandPivot,
                torsoRestPos,
                headRestPos,
                leftFootRestPos,
                rightFootRestPos,
                leftHandRestPos,
                rightHandRestPos,
                swordIdleEuler
            );
        }
    }

    private void AnimateLeapPhase(
        float dt,
        float leapProgress,
        float localRollX,
        float localRollZ,
        Transform visualRoot,
        Transform torsoPivot,
        Transform headPivot,
        Transform leftFootPivot,
        Transform rightFootPivot,
        Transform leftHandPivot,
        Transform rightHandPivot,
        Vector3 torsoRestPos,
        Vector3 headRestPos,
        Vector3 leftFootRestPos,
        Vector3 rightFootRestPos,
        Vector3 leftHandRestPos,
        Vector3 rightHandRestPos)
    {
        float t = Mathf.Clamp01(leapProgress);
        float oneMinusT = 1f - t;
        float easedSpin = 1f - ((oneMinusT * oneMinusT * oneMinusT * 0.55f) + (oneMinusT * 0.45f));
        float arcSin = Mathf.Sin(t * Mathf.PI);

        _poseHelper.ApplyLeapRootTransform(visualRoot, easedSpin, arcSin, localRollX, localRollZ);

        PlayerRollPoseOffsets pose = _poseHelper.BuildLeapTuckPose(localRollX, localRollZ);
        float blend = Mathf.Clamp01(28f * dt);

        SetPivot(torsoPivot, torsoRestPos + pose.TorsoPos, Quaternion.Euler(pose.TorsoEuler), blend);
        SetPivot(headPivot, headRestPos + pose.HeadPos, Quaternion.Euler(pose.HeadEuler), blend);
        SetPivot(leftFootPivot, leftFootRestPos + pose.LeftFootPos, Quaternion.Euler(pose.LeftFootEuler), blend);
        SetPivot(rightFootPivot, rightFootRestPos + pose.RightFootPos, Quaternion.Euler(pose.RightFootEuler), blend);
        SetPivot(leftHandPivot, leftHandRestPos + pose.LeftHandPos, Quaternion.Euler(pose.LeftHandEuler), blend);
        SetPivot(rightHandPivot, rightHandRestPos + pose.RightHandPos, Quaternion.Euler(pose.RightHandEuler), blend);
    }

    private void AnimateRecoveryPhase(
        float dt,
        float recoveryProgress,
        float localRollX,
        float localRollZ,
        Transform visualRoot,
        Transform torsoPivot,
        Transform headPivot,
        Transform leftFootPivot,
        Transform rightFootPivot,
        Transform leftHandPivot,
        Transform rightHandPivot,
        Vector3 torsoRestPos,
        Vector3 headRestPos,
        Vector3 leftFootRestPos,
        Vector3 rightFootRestPos,
        Vector3 leftHandRestPos,
        Vector3 rightHandRestPos,
        Vector3 swordIdleEuler)
    {
        float t = Mathf.Clamp01(recoveryProgress);
        float standUp = Mathf.SmoothStep(0f, 1f, t);
        float crouchWeight = 1f - standUp;
        float rootDropY = TouchdownCrouchDropY * crouchWeight;

        if (visualRoot != null)
        {
            visualRoot.localPosition = new Vector3(0f, rootDropY, 0f);
            visualRoot.localRotation = Quaternion.identity;

            float squashXZ = 1f + (0.18f * crouchWeight);
            float squashY = 1f - (0.22f * crouchWeight);
            visualRoot.localScale = new Vector3(squashXZ, squashY, squashXZ);
        }

        PlayerRollPoseOffsets pose = _poseHelper.BuildRecoverySkidPose(
            localRollX, localRollZ, crouchWeight, rootDropY, swordIdleEuler
        );
        float blend = Mathf.Clamp01(30f * dt);

        SetPivot(torsoPivot, torsoRestPos + pose.TorsoPos, Quaternion.Euler(pose.TorsoEuler), blend);
        SetPivot(headPivot, headRestPos + pose.HeadPos, Quaternion.Euler(pose.HeadEuler), blend);
        SetPivot(leftFootPivot, leftFootRestPos + pose.LeftFootPos, Quaternion.Euler(pose.LeftFootEuler), blend);
        SetPivot(rightFootPivot, rightFootRestPos + pose.RightFootPos, Quaternion.Euler(pose.RightFootEuler), blend);
        SetPivot(leftHandPivot, leftHandRestPos + pose.LeftHandPos, Quaternion.Euler(pose.LeftHandEuler), blend);
        SetPivot(rightHandPivot, rightHandRestPos + pose.RightHandPos, Quaternion.Euler(pose.RightHandEuler), blend);
    }

    private void SetPivot(Transform pivot, Vector3 targetPos, Quaternion targetRot, float blend)
    {
        if (pivot == null)
        {
            return;
        }

        pivot.localPosition = Vector3.Lerp(pivot.localPosition, targetPos, blend);
        pivot.localRotation = Quaternion.Slerp(pivot.localRotation, targetRot, blend);
    }
}
