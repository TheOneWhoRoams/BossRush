using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class RadialShockwaveCommand : IBossCommand
{
    private const float InitialRuneReveal = 0.08f;
    private const float DefaultRuneFadeDuration = 0.85f;
    private const float FlashDecayDuration = 0.24f;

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

        Vector3 trunkXZ = context.TrunkCenterXZ;
        Vector3 shockwaveOrigin = new Vector3(trunkXZ.x, context.ArenaFloorY, trunkXZ.z);

        context.SetTelegraphVisualEnabled(true);
        if (_radius > 0f)
        {
            context.UpdateShockwaveRuneVisual(shockwaveOrigin, _radius, InitialRuneReveal, 1.0f, 0.0f);
            context.SetShockwaveVisualEnabled(true);
        }
        else
        {
            context.SetShockwaveVisualEnabled(false);
        }

        float effectiveWindup = _windupDuration * context.ActiveWindupMultiplier;
        if (effectiveWindup > 0f)
        {
            float windupElapsed = 0f;
            while (windupElapsed < effectiveWindup)
            {
                windupElapsed = windupElapsed + Time.deltaTime;
                if (_radius > 0f)
                {
                    float progress = Mathf.Clamp01(windupElapsed / effectiveWindup);
                    float reveal = Mathf.Lerp(InitialRuneReveal, 1.02f, progress);
                    context.UpdateShockwaveRuneVisual(shockwaveOrigin, _radius, reveal, 1.0f, 0.0f);
                }
                yield return null;
            }
        }

        ApplyShockwaveHitCheck(context, context.BossTransform.position);
        context.SetTelegraphVisualEnabled(false);

        float fadeDuration = CalculateFadeDuration();
        if (fadeDuration > 0f && _radius > 0f)
        {
            float fadeElapsed = 0f;
            while (fadeElapsed < fadeDuration)
            {
                fadeElapsed = fadeElapsed + Time.deltaTime;
                float fadeProgress = Mathf.Clamp01(fadeElapsed / fadeDuration);
                float flashAmount = 1.0f - Mathf.Clamp01(fadeElapsed / FlashDecayDuration);
                float fadeAlpha = 1.0f - (fadeProgress * fadeProgress);

                context.UpdateShockwaveRuneVisual(shockwaveOrigin, _radius, 1.08f, fadeAlpha, flashAmount);
                yield return null;
            }
        }

        context.SetShockwaveVisualEnabled(false);

        float remainingRecovery = _recoveryDuration - fadeDuration;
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

    private float CalculateFadeDuration()
    {
        if (_recoveryDuration > 0f && _recoveryDuration < DefaultRuneFadeDuration)
        {
            return _recoveryDuration;
        }

        return DefaultRuneFadeDuration;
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
