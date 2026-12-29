using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PlayerMeleeHitDetector
{
    private const float HeavyGroundImpactBlendThreshold = 0.72f;
    private const float HeavyGroundImpactForwardDistance = 1.85f;

    private readonly HashSet<IDamageable> _hitTargets = new HashSet<IDamageable>();
    private readonly Collider[] _hitboxResults = new Collider[16];
    private bool _swingRight = true;

    public void ClearHits()
    {
        _hitTargets.Clear();
    }

    public void PrepareNextLightSwing(
        float swingAngle,
        PlayerMeleeTelemetry telemetry,
        out Quaternion startRotation,
        out Quaternion endRotation)
    {
        float startAngleY;
        float endAngleY;

        if (_swingRight == true)
        {
            startAngleY = swingAngle;
            endAngleY = -swingAngle;
            telemetry.IsActiveSwingRightToLeft = true;
            _swingRight = false;
        }
        else
        {
            startAngleY = -swingAngle;
            endAngleY = swingAngle;
            telemetry.IsActiveSwingRightToLeft = false;
            _swingRight = true;
        }

        startRotation = Quaternion.Euler(0f, startAngleY, 0f);
        endRotation = Quaternion.Euler(0f, endAngleY, 0f);
    }

    public IEnumerator RunLightAttackRoutine(
        PlayerCombat owner,
        PlayerStateMachine stateMachine,
        Resources resources,
        PlayerMeleeTelemetry telemetry,
        PlayerHeavyChargeRunner heavyRunner,
        Transform weaponPivot,
        Transform blade,
        LayerMask targetLayers,
        Quaternion startRotation,
        Quaternion endRotation,
        PlayerLightAttackConfig config)
    {
        stateMachine.SetState(PlayerState.Attacking);
        resources.SpendStamina(config.StaminaCost);
        _hitTargets.Clear();

        telemetry.ActiveAttackKind = PlayerAttackKind.Light;
        heavyRunner.ResetState();
        telemetry.ActiveMeleePhase = PlayerMeleePhase.Windup;
        telemetry.ActivePhaseProgress = 0f;
        telemetry.ActiveSwingBlend = 0f;

        if (weaponPivot != null)
        {
            weaponPivot.localRotation = startRotation;
        }

        SetBladeActive(blade, false);

        float windupElapsed = 0f;
        while (windupElapsed < config.WindupTime)
        {
            windupElapsed = windupElapsed + Time.deltaTime;
            telemetry.ActivePhaseProgress = ComputeNormalizedProgress(windupElapsed, config.WindupTime);
            yield return null;
        }

        telemetry.ActiveMeleePhase = PlayerMeleePhase.Active;
        telemetry.ActivePhaseProgress = 0f;
        telemetry.ActiveSwingBlend = 0f;
        SetBladeActive(blade, true);
        owner.NotifyMeleeSwingStarted(PlayerAttackKind.Light);

        float activeElapsed = 0f;
        float hitStopRemaining = 0f;
        bool hasTriggeredHitStop = false;
        bool hasFiredGroundImpact = true;

        while (activeElapsed < config.ActiveTime || hitStopRemaining > 0f)
        {
            StepActiveSwingFrame(
                owner,
                telemetry,
                weaponPivot,
                blade,
                targetLayers,
                Time.deltaTime,
                config.ActiveTime,
                config.Damage,
                config.PoiseDamage,
                PlayerAttackKind.Light,
                config.HitStopDuration,
                startRotation,
                endRotation,
                false,
                ref activeElapsed,
                ref hitStopRemaining,
                ref hasTriggeredHitStop,
                ref hasFiredGroundImpact
            );

            yield return null;
        }

        SetBladeActive(blade, false);
        telemetry.ActiveMeleePhase = PlayerMeleePhase.Recovery;
        telemetry.ActivePhaseProgress = 0f;
        telemetry.ActiveSwingBlend = 1f;

        float recoveryElapsed = 0f;
        while (recoveryElapsed < config.RecoveryTime)
        {
            recoveryElapsed = recoveryElapsed + Time.deltaTime;
            telemetry.ActivePhaseProgress = ComputeNormalizedProgress(recoveryElapsed, config.RecoveryTime);
            yield return null;
        }

        owner.ResetMeleeTelemetry();
        owner.ReturnToLocomotionState();
    }

    public void StepActiveSwingFrame(
        PlayerCombat owner,
        PlayerMeleeTelemetry telemetry,
        Transform weaponPivot,
        Transform blade,
        LayerMask targetLayers,
        float dt,
        float activeDuration,
        float attackDamage,
        float attackPoiseDamage,
        PlayerAttackKind attackKind,
        float hitStopDuration,
        Quaternion startRotation,
        Quaternion endRotation,
        bool useHeavySlamEase,
        ref float activeElapsed,
        ref float hitStopRemaining,
        ref bool hasTriggeredHitStop,
        ref bool hasFiredGroundImpact)
    {
        if (hitStopRemaining > 0f)
        {
            hitStopRemaining = hitStopRemaining - dt;
            if (hitStopRemaining < 0f)
            {
                hitStopRemaining = 0f;
            }

            return;
        }

        activeElapsed = activeElapsed + dt;
        float rawProgress = ComputeNormalizedProgress(activeElapsed, activeDuration);

        float eased;
        if (useHeavySlamEase == true)
        {
            eased = EvaluateHeavySlamEase(rawProgress);
        }
        else
        {
            eased = EvaluateEaseInOutCubic(rawProgress);
        }

        telemetry.ActivePhaseProgress = rawProgress;
        telemetry.ActiveSwingBlend = eased;

        if (weaponPivot != null)
        {
            weaponPivot.localRotation = Quaternion.Slerp(startRotation, endRotation, eased);
        }

        if (useHeavySlamEase == true && hasFiredGroundImpact == false && eased >= HeavyGroundImpactBlendThreshold)
        {
            hasFiredGroundImpact = true;
            owner.NotifyHeavySlamGroundImpact();
        }

        bool landedHit = CheckHitbox(owner, blade, targetLayers, attackDamage, attackPoiseDamage, attackKind);
        if (landedHit == true && hasTriggeredHitStop == false && hitStopDuration > 0f)
        {
            hasTriggeredHitStop = true;
            hitStopRemaining = hitStopDuration;
        }
    }

    public bool CheckHitbox(
        PlayerCombat owner,
        Transform blade,
        LayerMask targetLayers,
        float attackDamage,
        float attackPoiseDamage,
        PlayerAttackKind attackKind)
    {
        if (blade == null)
        {
            return false;
        }

        bool landedNewHit = false;
        Vector3 halfExtents = blade.lossyScale * 0.5f;
        int hitCount = Physics.OverlapBoxNonAlloc(blade.position, halfExtents, _hitboxResults, blade.rotation, targetLayers);
        Transform ownerTransform = owner.transform;

        for (int i = 0; i < hitCount; i++)
        {
            Collider col = _hitboxResults[i];
            if (col == null)
            {
                continue;
            }

            if (col.transform.root == ownerTransform)
            {
                continue;
            }

            if (TryApplyMeleeHitToCollider(owner, blade, col, attackDamage, attackPoiseDamage, attackKind) == true)
            {
                landedNewHit = true;
            }
        }

        return landedNewHit;
    }

    public Vector3 GetHeavySlamImpactPosition(Transform ownerTransform, CharacterController controller)
    {
        Vector3 forward = ownerTransform.forward;
        forward.y = 0f;
        if (forward.sqrMagnitude > 0.001f)
        {
            forward.Normalize();
        }
        else
        {
            forward = Vector3.forward;
        }

        float feetY = ownerTransform.position.y - 1.0f;
        if (controller != null)
        {
            float halfHeightOffset = (controller.center.y - (controller.height * 0.5f)) * ownerTransform.lossyScale.y;
            feetY = ownerTransform.position.y + halfHeightOffset;
        }

        Vector3 impactPosition = ownerTransform.position + (forward * HeavyGroundImpactForwardDistance);
        impactPosition.y = feetY;
        return impactPosition;
    }

    public float ComputeNormalizedProgress(float elapsed, float duration)
    {
        if (duration <= 0f)
        {
            return 1f;
        }

        return Mathf.Clamp01(elapsed / duration);
    }

    public void SetBladeActive(Transform blade, bool isActive)
    {
        if (blade != null)
        {
            blade.gameObject.SetActive(isActive);
        }
    }

    private bool TryApplyMeleeHitToCollider(
        PlayerCombat owner,
        Transform blade,
        Collider col,
        float attackDamage,
        float attackPoiseDamage,
        PlayerAttackKind attackKind)
    {
        BossHurtbox hurtbox = col.GetComponent<BossHurtbox>();
        if (hurtbox == null)
        {
            hurtbox = col.GetComponentInParent<BossHurtbox>();
        }

        if (hurtbox != null && hurtbox.TargetDamageable != null)
        {
            IDamageable bossTarget = hurtbox.TargetDamageable;
            if (_hitTargets.Contains(bossTarget) == false)
            {
                bool applied = hurtbox.ApplyHit(attackDamage, attackPoiseDamage, attackKind);
                if (applied == true)
                {
                    _hitTargets.Add(bossTarget);
                    owner.NotifyMeleeHitLanded(blade.position);
                    return true;
                }
            }

            return false;
        }

        IDamageable target = col.GetComponentInParent<IDamageable>();
        if (target == null || _hitTargets.Contains(target) == true)
        {
            return false;
        }

        _hitTargets.Add(target);
        target.TakeDamage(attackDamage);
        owner.NotifyMeleeHitLanded(blade.position);

        Resources targetResources = col.GetComponentInParent<Resources>();
        if (targetResources != null && attackPoiseDamage > 0f)
        {
            targetResources.TakePoiseDamage(attackPoiseDamage);
        }

        return true;
    }

    private float EvaluateEaseInOutCubic(float t)
    {
        float clamped = Mathf.Clamp01(t);
        if (clamped < 0.5f)
        {
            return 4f * clamped * clamped * clamped;
        }

        float inv = (-2f * clamped) + 2f;
        return 1f - ((inv * inv * inv) * 0.5f);
    }

    private float EvaluateHeavySlamEase(float t)
    {
        float clamped = Mathf.Clamp01(t);
        float inv = 1f - clamped;
        return 1f - (inv * inv * inv);
    }
}
