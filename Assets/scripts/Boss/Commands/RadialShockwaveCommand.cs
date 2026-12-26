using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class RadialShockwaveCommand : IBossCommand
{
    private const float DefaultPulseDuration = 0.28f;
    private const float MinRingScale = 0.35f;
    private const float InitialRingHeightScale = 1.0f;
    private const float FinalRingHeightScale = 0.15f;

    private readonly float _windupDuration;
    private readonly float _recoveryDuration;
    private readonly float _damage;
    private readonly float _radius;
    private readonly float _poiseDamage;
    private readonly float _knockbackForce;
    private readonly float _knockbackUpwardForce;

    public RadialShockwaveCommand(
        float windupDuration,
        float recoveryDuration,
        float damage,
        float radius,
        float poiseDamage,
        float knockbackForce,
        float knockbackUpwardForce)
    {
        _windupDuration = ClampNonNegative(windupDuration);
        _recoveryDuration = ClampNonNegative(recoveryDuration);
        _damage = ClampNonNegative(damage);
        _radius = ClampNonNegative(radius);
        _poiseDamage = ClampNonNegative(poiseDamage);
        _knockbackForce = ClampNonNegative(knockbackForce);
        _knockbackUpwardForce = ClampNonNegative(knockbackUpwardForce);
    }

    public IEnumerator Execute(BossContext context)
    {
        if (context == null || context.BossTransform == null)
        {
            yield break;
        }

        context.SetTelegraphVisualEnabled(true);
        context.SetShockwaveVisualEnabled(false);

        float effectiveWindup = _windupDuration * context.ActiveWindupMultiplier;
        if (effectiveWindup > 0f)
        {
            float windupElapsed = 0f;
            while (windupElapsed < effectiveWindup)
            {
                windupElapsed = windupElapsed + Time.deltaTime;
                yield return null;
            }
        }

        Vector3 shockwaveOrigin = context.BossTransform.position;
        ApplyShockwaveHitCheck(context, shockwaveOrigin);

        float pulseDuration = CalculatePulseDuration();
        if (pulseDuration > 0f && _radius > 0f)
        {
            context.UpdateShockwaveVisual(shockwaveOrigin, MinRingScale, InitialRingHeightScale);
            context.SetShockwaveVisualEnabled(true);

            float pulseElapsed = 0f;
            while (pulseElapsed < pulseDuration)
            {
                pulseElapsed = pulseElapsed + Time.deltaTime;
                float linearProgress = Mathf.Clamp01(pulseElapsed / pulseDuration);
                float inverseProgress = 1f - linearProgress;
                float easedProgress = 1f - (inverseProgress * inverseProgress * inverseProgress);

                float currentRadius = Mathf.Lerp(MinRingScale, _radius, easedProgress);
                float currentHeight = Mathf.Lerp(InitialRingHeightScale, FinalRingHeightScale, linearProgress);
                context.UpdateShockwaveVisual(shockwaveOrigin, currentRadius, currentHeight);

                yield return null;
            }
        }

        context.SetShockwaveVisualEnabled(false);
        context.SetTelegraphVisualEnabled(false);

        float remainingRecovery = _recoveryDuration - pulseDuration;
        if (remainingRecovery > 0f)
        {
            float recoveryElapsed = 0f;
            while (recoveryElapsed < remainingRecovery)
            {
                recoveryElapsed = recoveryElapsed + Time.deltaTime;
                yield return null;
            }
        }
    }

    public void Cleanup(BossContext context)
    {
        if (context == null)
        {
            return;
        }

        context.SetShockwaveVisualEnabled(false);
        context.SetTelegraphVisualEnabled(false);
    }

    private void ApplyShockwaveHitCheck(BossContext context, Vector3 origin)
    {
        Collider[] overlapBuffer = context.OverlapBuffer;
        if (overlapBuffer == null || overlapBuffer.Length == 0)
        {
            return;
        }

        List<IDamageable> hitTargets = context.HitTargetsBuffer;
        if (hitTargets != null)
        {
            hitTargets.Clear();
        }

        int hitCount = Physics.OverlapSphereNonAlloc(origin, _radius, overlapBuffer, context.DamageableLayers);

        for (int i = 0; i < hitCount; i++)
        {
            Collider candidateCollider = overlapBuffer[i];
            if (candidateCollider == null)
            {
                continue;
            }

            IDamageable damageable = candidateCollider.GetComponentInParent<IDamageable>();
            if (damageable == null)
            {
                continue;
            }

            if (context.IsBossCollider(candidateCollider, damageable) == true)
            {
                continue;
            }

            if (hitTargets != null)
            {
                if (hitTargets.Contains(damageable) == true)
                {
                    continue;
                }

                hitTargets.Add(damageable);
            }

            ApplyHitEffects(candidateCollider, damageable, origin);
        }
    }

    private void ApplyHitEffects(Collider candidateCollider, IDamageable damageable, Vector3 origin)
    {
        Resources targetResources = candidateCollider.GetComponentInParent<Resources>();

        if (targetResources != null)
        {
            if (targetResources.CanTakeDamage() == false)
            {
                return;
            }
        }

        damageable.TakeDamage(_damage);

        if (targetResources == null)
        {
            return;
        }

        if (targetResources.IsDead() == true)
        {
            return;
        }

        if (_poiseDamage > 0f)
        {
            targetResources.TakePoiseDamage(_poiseDamage);
        }

        PlayerMotor playerMotor = candidateCollider.GetComponentInParent<PlayerMotor>();
        if (playerMotor != null)
        {
            Vector3 knockbackDirection = playerMotor.transform.position - origin;
            knockbackDirection.y = 0f;
            playerMotor.ApplyKnockback(knockbackDirection, _knockbackForce, _knockbackUpwardForce);
        }
    }

    private float CalculatePulseDuration()
    {
        if (_recoveryDuration > 0f && _recoveryDuration < DefaultPulseDuration)
        {
            return _recoveryDuration;
        }

        return DefaultPulseDuration;
    }

    private float ClampNonNegative(float value)
    {
        if (value < 0f)
        {
            return 0f;
        }

        return value;
    }
}
