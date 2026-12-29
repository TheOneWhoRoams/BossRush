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
        BossTreeStaggerMotion.ComputeStaggerDirections(
            ownerTransform,
            trunkAnchor,
            corePivot,
            coreRestWorldPos,
            instigator,
            coreBounceAngleOffset,
            out _fallDirXZ,
            out _bounceDirXZ
        );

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

        Vector3 trunkImpactPos;
        bool inRebound = BossTreeStaggerMotion.EvaluateUpperTrunkCollapse(
            _staggerElapsed,
            upperTrunkPivot,
            _fallDirXZ,
            _upperFallStartPos,
            _upperFallStartRot,
            upperRestWorldPos,
            upperRestWorldRot,
            floorY,
            upperFallOutwardOffset,
            upperFallGroundedY,
            upperDropDuration,
            upperTipDuration,
            upperReboundDuration,
            out trunkImpactPos
        );

        if (inRebound == true && _hasTriggeredTrunkImpact == false)
        {
            _hasTriggeredTrunkImpact = true;
            if (OnTrunkCollapseImpact != null)
            {
                OnTrunkCollapseImpact.Invoke(trunkImpactPos);
            }
        }

        int bounceIndex;
        float bounceStrength;
        Vector3 bounceImpactPos;
        BossTreeStaggerMotion.EvaluateCorePingPongBounce(
            _staggerElapsed,
            dt,
            corePivot,
            _bounceDirXZ,
            _coreFallStartPos,
            coreRestWorldPos,
            floorY,
            coreDropRadius,
            coreVisualRadius,
            bounce1Height,
            bounce2Height,
            bounce3Height,
            ref _coreRollAngle,
            out bounceIndex,
            out bounceStrength,
            out bounceImpactPos
        );

        if (bounceIndex > 0)
        {
            TriggerBounceSquashOnce(bounceIndex, bounceStrength, bounceImpactPos);
        }

        UpdateCoreSquash(dt, corePivot, coreRestScale);

        float upperTotal = upperDropDuration + upperTipDuration + upperReboundDuration;
        float maxFallDuration = Mathf.Max(upperTotal, BossTreeStaggerMotion.CoreBounce3End);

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
