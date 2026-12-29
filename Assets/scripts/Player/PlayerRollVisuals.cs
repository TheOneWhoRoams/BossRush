using UnityEngine;

public class PlayerRollVisuals
{
    private const float FullSpinDegrees = 360f;
    private const float LeapVisualHopHeight = 0.26f;
    private const float TouchdownCrouchDropY = -0.22f;

    private readonly PlayerRollDustVfx _dustVfx = new PlayerRollDustVfx();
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

        if (motor != null)
        {
            isInRecovery = motor.IsInRollRecovery;
            leapProgress = motor.RollLeapProgress;
            recoveryProgress = motor.RollRecoveryProgress;
        }

        if (isInRecovery == false)
        {
            AnimateLeapPhase(
                dt,
                leapProgress,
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
                _dustVfx.SpawnTouchdownDust(playerTransform);
            }

            AnimateRecoveryPhase(
                dt,
                recoveryProgress,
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

        if (visualRoot != null)
        {
            visualRoot.localPosition = new Vector3(0f, arcSin * LeapVisualHopHeight, 0f);
            visualRoot.localRotation = Quaternion.Euler(FullSpinDegrees * easedSpin, 0f, 0f);
            visualRoot.localScale = new Vector3(
                1f - (0.08f * arcSin),
                1f - (0.06f * arcSin),
                1f + (0.14f * arcSin)
            );
        }

        // Tight Rayman cannonball tuck: unmistakable airborne invulnerability silhouette
        float blend = Mathf.Clamp01(28f * dt);
        SetPivot(torsoPivot, torsoRestPos + new Vector3(0f, 0.02f, 0f), Quaternion.Euler(26f, 0f, 0f), blend);
        SetPivot(headPivot, headRestPos + new Vector3(0f, -0.22f, 0.14f), Quaternion.Euler(34f, 0f, 0f), blend);
        SetPivot(leftFootPivot, leftFootRestPos + new Vector3(0.04f, 0.44f, -0.10f), Quaternion.Euler(-58f, 0f, 0f), blend);
        SetPivot(rightFootPivot, rightFootRestPos + new Vector3(-0.04f, 0.44f, -0.10f), Quaternion.Euler(-58f, 0f, 0f), blend);
        SetPivot(leftHandPivot, leftHandRestPos + new Vector3(0.24f, 0.04f, 0.24f), Quaternion.Euler(40f, 0f, 18f), blend);
        SetPivot(rightHandPivot, rightHandRestPos + new Vector3(-0.22f, 0.04f, 0.16f), Quaternion.Euler(-68f, 12f, -16f), blend);
    }

    private void AnimateRecoveryPhase(
        float dt,
        float recoveryProgress,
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

        // 3-point grounded skid crouch rising smoothly back onto feet
        float blend = Mathf.Clamp01(30f * dt);

        SetPivot(
            torsoPivot,
            torsoRestPos + new Vector3(0f, -0.04f * crouchWeight, 0.06f * crouchWeight),
            Quaternion.Euler(28f * crouchWeight, -12f * crouchWeight, 0f),
            blend
        );

        SetPivot(
            headPivot,
            headRestPos + new Vector3(0f, -0.06f * crouchWeight, 0.12f * crouchWeight),
            Quaternion.Euler(-10f * crouchWeight, 10f * crouchWeight, 0f),
            blend
        );

        // Compensate boot Y by -rootDropY so boots plant flush on the floor during the skid
        SetPivot(
            leftFootPivot,
            leftFootRestPos + new Vector3(-0.04f * crouchWeight, (-rootDropY) + (0.04f * crouchWeight), 0.34f * crouchWeight),
            Quaternion.Euler(-26f * crouchWeight, 0f, 0f),
            blend
        );

        SetPivot(
            rightFootPivot,
            rightFootRestPos + new Vector3(0.06f * crouchWeight, -rootDropY, -0.26f * crouchWeight),
            Quaternion.Euler(22f * crouchWeight, 0f, 0f),
            blend
        );

        // Left hand braces low near the floor for 3-point stability
        SetPivot(
            leftHandPivot,
            leftHandRestPos + new Vector3(0.14f * crouchWeight, -0.44f * crouchWeight, 0.36f * crouchWeight),
            Quaternion.Euler(52f * crouchWeight, 0f, -14f * crouchWeight),
            blend
        );

        // Right sword hand sweeps low-back for counterbalance, recovering to vertical idle grip
        Quaternion swordIdleRot = Quaternion.Euler(swordIdleEuler);
        Quaternion swordSkidRot = Quaternion.Euler(swordIdleEuler.x + 28f, swordIdleEuler.y + 24f, swordIdleEuler.z + 18f);
        SetPivot(
            rightHandPivot,
            rightHandRestPos + new Vector3(0.18f * crouchWeight, -0.14f * crouchWeight, -0.26f * crouchWeight),
            Quaternion.Slerp(swordIdleRot, swordSkidRot, crouchWeight),
            blend
        );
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
