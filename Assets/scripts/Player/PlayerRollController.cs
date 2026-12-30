using System.Collections;
using UnityEngine;

public struct PlayerRollConfig
{
    public float RollSpeed;
    public float RollDuration;
    public float IFrameDuration;
    public float RollStaminaCost;
    public float LeapStartMultiplier;
    public float LeapEndMultiplier;
    public float RecoveryStartMultiplier;

    public PlayerRollConfig(
        float rollSpeed,
        float rollDuration,
        float iFrameDuration,
        float rollStaminaCost,
        float leapStartMultiplier,
        float leapEndMultiplier,
        float recoveryStartMultiplier)
    {
        RollSpeed = rollSpeed;
        RollDuration = rollDuration;
        IFrameDuration = iFrameDuration;
        RollStaminaCost = rollStaminaCost;
        LeapStartMultiplier = leapStartMultiplier;
        LeapEndMultiplier = leapEndMultiplier;
        RecoveryStartMultiplier = recoveryStartMultiplier;
    }
}

public class PlayerRollController
{
    private const float MovementThreshold = 0.01f;

    private bool _isInRollIFrames;
    private bool _isInRollRecovery;
    private float _rollLeapProgress;
    private float _rollRecoveryProgress;
    private float _bufferedRollExpireTime;
    private Vector3 _activeRollDirection = Vector3.forward;
    private float _localRollDirX;
    private float _localRollDirZ = 1f;
    private bool _isLockedOnRoll;

    public bool IsInRollIFrames
    {
        get { return _isInRollIFrames; }
    }

    public bool IsInRollRecovery
    {
        get { return _isInRollRecovery; }
    }

    public float RollLeapProgress
    {
        get { return _rollLeapProgress; }
    }

    public float RollRecoveryProgress
    {
        get { return _rollRecoveryProgress; }
    }

    public Vector3 ActiveRollDirection
    {
        get { return _activeRollDirection; }
    }

    public float LocalRollDirX
    {
        get { return _localRollDirX; }
    }

    public float LocalRollDirZ
    {
        get { return _localRollDirZ; }
    }

    public bool IsLockedOnRoll
    {
        get { return _isLockedOnRoll; }
    }

    public bool CanStartRoll(PlayerStateMachine stateMachine, CharacterController controller, Resources resources)
    {
        if (stateMachine.CanRoll == false)
        {
            return false;
        }

        if (controller.isGrounded == false)
        {
            return false;
        }

        if (resources.HasStamina() == false)
        {
            return false;
        }

        return true;
    }

    public bool HandleRollInput(
        bool canStartRoll,
        float rollInputBufferDuration,
        PlayerStateMachine stateMachine)
    {
        if (canStartRoll == true)
        {
            _bufferedRollExpireTime = 0f;
            return true;
        }

        if (rollInputBufferDuration > 0f && stateMachine.IsDead == false && stateMachine.IsStaggered == false)
        {
            _bufferedRollExpireTime = Time.time + rollInputBufferDuration;
        }

        return false;
    }

    public bool TryConsumeBufferedRoll(bool canStartRoll)
    {
        if (_bufferedRollExpireTime <= 0f)
        {
            return false;
        }

        if (Time.time > _bufferedRollExpireTime)
        {
            _bufferedRollExpireTime = 0f;
            return false;
        }

        if (canStartRoll == false)
        {
            return false;
        }

        _bufferedRollExpireTime = 0f;
        return true;
    }

    public void ClearBuffer()
    {
        _bufferedRollExpireTime = 0f;
    }

    public Vector3 ResolveRollDirection(Vector3 moveDirection, Vector3 ownerForward)
    {
        Vector3 rollDirection = moveDirection;

        // Roll forward if no movement keys are held while unlocked
        if (rollDirection.sqrMagnitude < MovementThreshold)
        {
            rollDirection = ownerForward;
        }

        rollDirection.Normalize();
        return rollDirection;
    }

    public Vector3 ResolveLockedRollDirection(
        Vector3 moveDirection,
        Vector3 lockForward,
        out float localRollX,
        out float localRollZ)
    {
        Vector3 flatForward = new Vector3(lockForward.x, 0f, lockForward.z);
        if (flatForward.sqrMagnitude < MovementThreshold)
        {
            flatForward = Vector3.forward;
        }
        else
        {
            flatForward.Normalize();
        }

        Vector3 flatRight = Vector3.Cross(Vector3.up, flatForward).normalized;
        Vector3 rollDirection;

        // Neutral Shift tap while locked on performs a backflip away from the boss
        if (moveDirection.sqrMagnitude < MovementThreshold)
        {
            rollDirection = -flatForward;
            localRollX = 0f;
            localRollZ = -1f;
            return rollDirection;
        }

        rollDirection = new Vector3(moveDirection.x, 0f, moveDirection.z).normalized;
        localRollX = Vector3.Dot(rollDirection, flatRight);
        localRollZ = Vector3.Dot(rollDirection, flatForward);

        float mag = Mathf.Sqrt((localRollX * localRollX) + (localRollZ * localRollZ));
        if (mag > 0.001f)
        {
            localRollX = localRollX / mag;
            localRollZ = localRollZ / mag;
        }
        else
        {
            localRollX = 0f;
            localRollZ = -1f;
        }

        return rollDirection;
    }

    public void ResetStateAndVisualModel(Transform visualModel)
    {
        _isInRollIFrames = false;
        _isInRollRecovery = false;
        _rollLeapProgress = 0f;
        _rollRecoveryProgress = 0f;
        _isLockedOnRoll = false;
        _localRollDirX = 0f;
        _localRollDirZ = 1f;

        if (visualModel != null)
        {
            visualModel.localPosition = Vector3.zero;
            visualModel.localRotation = Quaternion.identity;
            visualModel.localScale = Vector3.one;
        }
    }

    public IEnumerator RunRollRoutine(
        PlayerMotor owner,
        Vector3 rollDirection,
        bool isLockedOnRoll,
        float localRollX,
        float localRollZ,
        PlayerStateMachine stateMachine,
        Resources resources,
        CharacterController controller,
        Transform visualModel,
        PlayerRollConfig config)
    {
        _activeRollDirection = rollDirection;
        _isLockedOnRoll = isLockedOnRoll;
        _localRollDirX = localRollX;
        _localRollDirZ = localRollZ;

        stateMachine.SetState(PlayerState.Rolling);
        resources.SpendStamina(config.RollStaminaCost);
        resources.IsInvulnerable = true;

        float totalDuration = config.RollDuration;
        if (totalDuration < 0.1f)
        {
            totalDuration = 0.1f;
        }

        float leapDuration = Mathf.Clamp(config.IFrameDuration, 0.05f, totalDuration);
        float recoveryDuration = totalDuration - leapDuration;

        // Phase 1: Front-loaded tucked leap (exact i-frame window)
        _isInRollIFrames = true;
        _isInRollRecovery = false;
        _rollLeapProgress = 0f;
        _rollRecoveryProgress = 0f;

        float leapElapsed = 0f;
        while (leapElapsed < leapDuration)
        {
            float dt = Time.deltaTime;
            leapElapsed = leapElapsed + dt;
            float leapT = Mathf.Clamp01(leapElapsed / leapDuration);
            _rollLeapProgress = leapT;

            float speedMultiplier = Mathf.Lerp(config.LeapStartMultiplier, config.LeapEndMultiplier, leapT);
            Vector3 velocity = rollDirection * (config.RollSpeed * speedMultiplier);
            velocity.y = owner.VerticalVelocity;
            controller.Move(velocity * dt);

            yield return null;
        }

        // Exact frame i-frames end: plant feet into grounded skid-recovery
        resources.IsInvulnerable = false;
        _isInRollIFrames = false;
        _rollLeapProgress = 1f;

        // Phase 2: Grounded skid deceleration & stand-up recovery (vulnerable)
        if (recoveryDuration > 0.001f)
        {
            _isInRollRecovery = true;
            _rollRecoveryProgress = 0f;

            owner.NotifyRollSkidStarted();

            float recoveryElapsed = 0f;
            while (recoveryElapsed < recoveryDuration)
            {
                float dt = Time.deltaTime;
                recoveryElapsed = recoveryElapsed + dt;
                float recT = Mathf.Clamp01(recoveryElapsed / recoveryDuration);
                _rollRecoveryProgress = recT;

                float decay = 1f - recT;
                float speedMultiplier = config.RecoveryStartMultiplier * decay * (1f - (0.20f * recT));
                Vector3 velocity = rollDirection * (config.RollSpeed * speedMultiplier);
                velocity.y = owner.VerticalVelocity;
                controller.Move(velocity * dt);

                yield return null;
            }
        }

        ResetStateAndVisualModel(visualModel);
        stateMachine.SetState(PlayerState.Idle);
        owner.TryConsumeBufferedRollNow();
    }
}
