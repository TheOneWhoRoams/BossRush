using System;
using UnityEngine;

public enum BossTreeVisualState
{
    Idle,
    StaggerFalling,
    StaggerGrounded,
    StaggerRecovering
}

public class BossTreeStaggerRig
{
    private const float CoreDropEnd = 0.42f;
    private const float CoreBounce1End = 0.70f;
    private const float CoreBounce2End = 0.88f;
    private const float CoreBounce3End = 0.98f;
    private const float SquashDecayDuration = 0.11f;

    private BossTreeVisualState _state = BossTreeVisualState.Idle;
    private float _staggerElapsed;
    private float _recoveryElapsed;

    private Vector3 _fallDirXZ = Vector3.forward;
    private Vector3 _bounceDirXZ = Vector3.right;
    private Vector3 _upperFallStartPos;
    private Quaternion _upperFallStartRot;
    private Vector3 _upperSettledPos;
    private Quaternion _upperSettledRot;
    private Vector3 _coreFallStartPos;
    private Vector3 _coreSettledPos;
    private Quaternion _coreSettledRot;

    private float _coreRollAngle;
    private int _lastBounceImpactIndex;
    private bool _hasTriggeredTrunkImpact;
    private float _squashTimer;
    private float _squashStrength;

    public event Action<Vector3> OnTrunkCollapseImpact;
    public event Action<int, float, Vector3> OnCoreBounceImpact;

    public BossTreeVisualState State
    {
        get { return _state; }
    }

    public bool IsStaggered
    {
        get { return _state != BossTreeVisualState.Idle; }
    }

    public bool IsSquashing
    {
        get { return _squashTimer > 0f; }
    }

    public float RecoveryElapsed
    {
        get { return _recoveryElapsed; }
    }

    public float StaggerElapsed
    {
        get { return _staggerElapsed; }
    }

    public void BeginStagger(
        Transform ownerTransform,
        Transform trunkAnchor,
        Transform upperTrunkPivot,
        Transform corePivot,
        Vector3 coreRestWorldPos,
        Vector3 coreRestScale,
        Transform instigator,
        float coreBounceAngleOffset,
        float coreDropRadius,
        float floorY,
        BossTreeBarkOrbitRig barkOrbitRig)
    {
        ComputeStaggerDirections(ownerTransform, trunkAnchor, corePivot, coreRestWorldPos, instigator, coreBounceAngleOffset);

        _state = BossTreeVisualState.StaggerFalling;
        _staggerElapsed = 0f;
        _coreRollAngle = 0f;
        _lastBounceImpactIndex = 0;
        _hasTriggeredTrunkImpact = false;
        _squashTimer = 0f;
        _squashStrength = 0f;

        if (upperTrunkPivot != null)
        {
            _upperFallStartPos = upperTrunkPivot.position;
            _upperFallStartRot = upperTrunkPivot.rotation;
        }

        if (corePivot != null)
        {
            _coreFallStartPos = corePivot.position;
            corePivot.localScale = coreRestScale;
        }

        if (barkOrbitRig != null)
        {
            barkOrbitRig.ComputeScatterTargets(coreRestWorldPos, _bounceDirXZ, coreDropRadius, floorY);
        }
    }

    public void BeginRecovery(
        Transform upperTrunkPivot,
        Transform corePivot,
        Vector3 coreRestScale,
        BossTreeBarkOrbitRig barkOrbitRig)
    {
        if (_state == BossTreeVisualState.Idle || _state == BossTreeVisualState.StaggerRecovering)
        {
            return;
        }

        if (upperTrunkPivot != null)
        {
            _upperSettledPos = upperTrunkPivot.position;
            _upperSettledRot = upperTrunkPivot.rotation;
        }

        if (corePivot != null)
        {
            _coreSettledPos = corePivot.position;
            _coreSettledRot = corePivot.rotation;
            corePivot.localScale = coreRestScale;
        }

        if (barkOrbitRig != null)
        {
            barkOrbitRig.CaptureSettledTransforms();
        }

        _recoveryElapsed = 0f;
        _state = BossTreeVisualState.StaggerRecovering;
    }

    public void UpdateFalling(
        float dt,
        Transform upperTrunkPivot,
        Transform corePivot,
        Vector3 upperRestWorldPos,
        Quaternion upperRestWorldRot,
        Vector3 coreRestWorldPos,
        Vector3 coreRestScale,
        float floorY,
        float upperFallOutwardOffset,
        float upperFallGroundedY,
        float upperDropDuration,
        float upperTipDuration,
        float upperReboundDuration,
        float coreDropRadius,
        float coreVisualRadius,
        float bounce1Height,
        float bounce2Height,
        float bounce3Height)
    {
        _staggerElapsed = _staggerElapsed + dt;

        UpdateUpperTrunkCollapse(
            _staggerElapsed,
            upperTrunkPivot,
            upperRestWorldPos,
            upperRestWorldRot,
            floorY,
            upperFallOutwardOffset,
            upperFallGroundedY,
            upperDropDuration,
            upperTipDuration,
            upperReboundDuration
        );

        UpdateCorePingPongBounce(
            _staggerElapsed,
            dt,
            corePivot,
            coreRestWorldPos,
            coreRestScale,
            floorY,
            coreDropRadius,
            coreVisualRadius,
            bounce1Height,
            bounce2Height,
            bounce3Height
        );

        float upperTotal = upperDropDuration + upperTipDuration + upperReboundDuration;
        float maxFallDuration = Mathf.Max(upperTotal, CoreBounce3End);

        if (_staggerElapsed >= maxFallDuration)
        {
            if (upperTrunkPivot != null)
            {
                _upperSettledPos = upperTrunkPivot.position;
                _upperSettledRot = upperTrunkPivot.rotation;
            }

            if (corePivot != null)
            {
                _coreSettledPos = corePivot.position;
                _coreSettledRot = corePivot.rotation;
            }

            _staggerElapsed = 0f;
            _state = BossTreeVisualState.StaggerGrounded;
        }
    }

    public bool UpdateGrounded(
        float dt,
        float elapsedIdleTime,
        Transform corePivot,
        Vector3 coreRestScale,
        float staggerHoldDuration)
    {
        _staggerElapsed = _staggerElapsed + dt;
        UpdateCoreSquash(dt, corePivot, coreRestScale);

        if (corePivot != null && _squashTimer <= 0f)
        {
            float pulse = 1f + (Mathf.Sin(elapsedIdleTime * 9f) * 0.045f);
            corePivot.localScale = coreRestScale * pulse;
        }

        if (staggerHoldDuration > 0f && _staggerElapsed >= staggerHoldDuration)
        {
            return true;
        }

        return false;
    }

    public bool UpdateRecovering(
        float dt,
        Transform upperTrunkPivot,
        Transform corePivot,
        Vector3 upperRestWorldPos,
        Quaternion upperRestWorldRot,
        Vector3 coreRestWorldPos,
        Vector3 coreRestScale,
        float staggerRecoveryDuration)
    {
        _recoveryElapsed = _recoveryElapsed + dt;
        float duration = Mathf.Max(0.1f, staggerRecoveryDuration);
        float u = Mathf.Clamp01(_recoveryElapsed / duration);
        float smooth = u * u * (3f - (2f * u));

        if (upperTrunkPivot != null)
        {
            upperTrunkPivot.position = Vector3.Lerp(_upperSettledPos, upperRestWorldPos, smooth);
            upperTrunkPivot.rotation = Quaternion.Slerp(_upperSettledRot, upperRestWorldRot, smooth);
        }

        if (corePivot != null)
        {
            Vector3 linearPos = Vector3.Lerp(_coreSettledPos, coreRestWorldPos, smooth);
            float liftArc = Mathf.Sin(smooth * Mathf.PI) * 0.65f;
            linearPos.y = linearPos.y + liftArc;

            corePivot.position = linearPos;
            corePivot.rotation = Quaternion.Slerp(_coreSettledRot, Quaternion.identity, smooth);
            corePivot.localScale = coreRestScale;
        }

        if (u >= 1f)
        {
            _state = BossTreeVisualState.Idle;
            return true;
        }

        return false;
    }

    private void ComputeStaggerDirections(
        Transform ownerTransform,
        Transform trunkAnchor,
        Transform corePivot,
        Vector3 coreRestWorldPos,
        Transform instigator,
        float coreBounceAngleOffset)
    {
        Vector3 bossCenter = ownerTransform.position;
        if (trunkAnchor != null)
        {
            bossCenter = trunkAnchor.position;
        }
        else if (corePivot != null)
        {
            bossCenter = coreRestWorldPos;
        }

        Vector3 awayFromPlayer = Vector3.forward;
        if (instigator != null)
        {
            Vector3 delta = bossCenter - instigator.position;
            delta.y = 0f;
            if (delta.sqrMagnitude > 0.001f)
            {
                awayFromPlayer = delta.normalized;
            }
        }

        _fallDirXZ = awayFromPlayer;
        Quaternion sidewaysRot = Quaternion.AngleAxis(coreBounceAngleOffset, Vector3.up);
        _bounceDirXZ = (sidewaysRot * _fallDirXZ).normalized;
    }

    private void UpdateUpperTrunkCollapse(
        float elapsed,
        Transform upperTrunkPivot,
        Vector3 upperRestWorldPos,
        Quaternion upperRestWorldRot,
        float floorY,
        float upperFallOutwardOffset,
        float upperFallGroundedY,
        float upperDropDuration,
        float upperTipDuration,
        float upperReboundDuration)
    {
        if (upperTrunkPivot == null)
        {
            return;
        }

        Vector3 tiltAxis = Vector3.Cross(Vector3.up, _fallDirXZ).normalized;
        Vector3 dropPos = new Vector3(upperRestWorldPos.x, 3.55f, upperRestWorldPos.z);
        Vector3 finalPos = new Vector3(
            upperRestWorldPos.x + (_fallDirXZ.x * upperFallOutwardOffset),
            floorY + upperFallGroundedY,
            upperRestWorldPos.z + (_fallDirXZ.z * upperFallOutwardOffset)
        );
        Quaternion finalRot = Quaternion.AngleAxis(90f, tiltAxis) * upperRestWorldRot;

        float tipEnd = upperDropDuration + upperTipDuration;
        float reboundEnd = tipEnd + upperReboundDuration;

        if (elapsed < upperDropDuration)
        {
            float u = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, upperDropDuration));
            float gravityEase = u * u;
            upperTrunkPivot.position = Vector3.Lerp(_upperFallStartPos, dropPos, gravityEase);
            upperTrunkPivot.rotation = Quaternion.Slerp(_upperFallStartRot, Quaternion.AngleAxis(5f, tiltAxis) * upperRestWorldRot, u);
        }
        else if (elapsed < tipEnd)
        {
            float u = Mathf.Clamp01((elapsed - upperDropDuration) / Mathf.Max(0.01f, upperTipDuration));
            float accelEase = u * u;
            float angle = Mathf.Lerp(5f, 90f, accelEase);

            upperTrunkPivot.position = Vector3.Lerp(dropPos, finalPos, accelEase);
            upperTrunkPivot.rotation = Quaternion.AngleAxis(angle, tiltAxis) * upperRestWorldRot;
        }
        else if (elapsed < reboundEnd)
        {
            if (_hasTriggeredTrunkImpact == false)
            {
                _hasTriggeredTrunkImpact = true;
                if (OnTrunkCollapseImpact != null)
                {
                    OnTrunkCollapseImpact.Invoke(finalPos);
                }
            }

            float u = Mathf.Clamp01((elapsed - tipEnd) / Mathf.Max(0.01f, upperReboundDuration));
            float thudArc = Mathf.Sin(u * Mathf.PI);
            float reboundAngle = 90f - (thudArc * 5.5f);
            Vector3 reboundPos = finalPos + new Vector3(0f, thudArc * 0.16f, 0f);

            upperTrunkPivot.position = reboundPos;
            upperTrunkPivot.rotation = Quaternion.AngleAxis(reboundAngle, tiltAxis) * upperRestWorldRot;
        }
        else
        {
            upperTrunkPivot.position = finalPos;
            upperTrunkPivot.rotation = finalRot;
        }
    }

    private void UpdateCorePingPongBounce(
        float elapsed,
        float dt,
        Transform corePivot,
        Vector3 coreRestWorldPos,
        Vector3 coreRestScale,
        float floorY,
        float coreDropRadius,
        float coreVisualRadius,
        float bounce1Height,
        float bounce2Height,
        float bounce3Height)
    {
        if (corePivot == null)
        {
            return;
        }

        float groundY = floorY + coreVisualRadius;
        float startY = _coreFallStartPos.y;
        float horizDistance = 0f;
        float posY = groundY;
        float rollSpeed = 0f;

        if (elapsed < CoreDropEnd)
        {
            float u = Mathf.Clamp01(elapsed / CoreDropEnd);
            horizDistance = Mathf.Lerp(0f, 0.60f, u) * coreDropRadius;
            posY = Mathf.Lerp(startY, groundY, u * u);
            rollSpeed = 420f;
        }
        else if (elapsed < CoreBounce1End)
        {
            float u = Mathf.Clamp01((elapsed - CoreDropEnd) / (CoreBounce1End - CoreDropEnd));
            horizDistance = Mathf.Lerp(0.60f, 0.86f, u) * coreDropRadius;
            posY = groundY + (4f * bounce1Height * u * (1f - u));
            rollSpeed = 320f;
            Vector3 impactPos = new Vector3(
                coreRestWorldPos.x + (_bounceDirXZ.x * (0.60f * coreDropRadius)),
                groundY,
                coreRestWorldPos.z + (_bounceDirXZ.z * (0.60f * coreDropRadius))
            );
            TriggerBounceSquashOnce(1, 1.0f, impactPos);
        }
        else if (elapsed < CoreBounce2End)
        {
            float u = Mathf.Clamp01((elapsed - CoreBounce1End) / (CoreBounce2End - CoreBounce1End));
            horizDistance = Mathf.Lerp(0.86f, 0.96f, u) * coreDropRadius;
            posY = groundY + (4f * bounce2Height * u * (1f - u));
            rollSpeed = 190f;
            Vector3 impactPos = new Vector3(
                coreRestWorldPos.x + (_bounceDirXZ.x * (0.86f * coreDropRadius)),
                groundY,
                coreRestWorldPos.z + (_bounceDirXZ.z * (0.86f * coreDropRadius))
            );
            TriggerBounceSquashOnce(2, 0.62f, impactPos);
        }
        else if (elapsed < CoreBounce3End)
        {
            float u = Mathf.Clamp01((elapsed - CoreBounce2End) / (CoreBounce3End - CoreBounce2End));
            horizDistance = Mathf.Lerp(0.96f, 1.0f, u) * coreDropRadius;
            posY = groundY + (4f * bounce3Height * u * (1f - u));
            rollSpeed = 75f;
            Vector3 impactPos = new Vector3(
                coreRestWorldPos.x + (_bounceDirXZ.x * (0.96f * coreDropRadius)),
                groundY,
                coreRestWorldPos.z + (_bounceDirXZ.z * (0.96f * coreDropRadius))
            );
            TriggerBounceSquashOnce(3, 0.30f, impactPos);
        }
        else
        {
            horizDistance = coreDropRadius;
            posY = groundY;
            rollSpeed = 0f;
        }

        Vector3 targetPos = new Vector3(
            coreRestWorldPos.x + (_bounceDirXZ.x * horizDistance),
            posY,
            coreRestWorldPos.z + (_bounceDirXZ.z * horizDistance)
        );
        corePivot.position = targetPos;

        if (rollSpeed > 0f)
        {
            _coreRollAngle = _coreRollAngle + (rollSpeed * dt);
            Vector3 rollAxis = Vector3.Cross(Vector3.up, _bounceDirXZ).normalized;
            corePivot.rotation = Quaternion.AngleAxis(_coreRollAngle, rollAxis);
        }

        UpdateCoreSquash(dt, corePivot, coreRestScale);
    }

    private void TriggerBounceSquashOnce(int bounceIndex, float strength, Vector3 impactWorldPos)
    {
        if (_lastBounceImpactIndex >= bounceIndex)
        {
            return;
        }

        _lastBounceImpactIndex = bounceIndex;
        _squashTimer = SquashDecayDuration;
        _squashStrength = strength;

        if (OnCoreBounceImpact != null)
        {
            OnCoreBounceImpact.Invoke(bounceIndex, strength, impactWorldPos);
        }
    }

    private void UpdateCoreSquash(float dt, Transform corePivot, Vector3 coreRestScale)
    {
        if (corePivot == null)
        {
            return;
        }

        if (_squashTimer > 0f)
        {
            _squashTimer = _squashTimer - dt;
            if (_squashTimer < 0f)
            {
                _squashTimer = 0f;
            }

            float t = _squashTimer / SquashDecayDuration;
            float factor = t * _squashStrength;
            float scaleY = Mathf.Lerp(1f, 0.68f, factor);
            float scaleXZ = Mathf.Lerp(1f, 1.22f, factor);

            corePivot.localScale = new Vector3(
                coreRestScale.x * scaleXZ,
                coreRestScale.y * scaleY,
                coreRestScale.z * scaleXZ
            );
        }
        else
        {
            corePivot.localScale = coreRestScale;
        }
    }
}
