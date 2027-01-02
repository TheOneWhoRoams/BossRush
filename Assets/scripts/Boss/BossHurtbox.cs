using UnityEngine;

public enum PlayerAttackKind
{
    Light = 0,
    OverheadHeavy = 1,
    Ranged = 2
}

public enum BossHurtboxZone
{
    LowerTrunk = 0,
    Core = 1
}

public class BossHurtbox : MonoBehaviour
{
    [Header("Configuration")]
    [SerializeField] private BossHurtboxZone hurtboxZone = BossHurtboxZone.LowerTrunk;
    [SerializeField] private Resources bossResources;
    [SerializeField] private BossTreeVisualController visualController;
    [SerializeField] private WardenCombatController wardenCombat;

    [Header("Base Zone Multipliers")]
    [Tooltip("Scales non-weakpoint HP damage on LowerTrunk, and all HP damage on Core.")]
    [Min(0f)]
    [SerializeField] private float damageTakenMultiplier = 1.0f;
    [Tooltip("Scales non-weakpoint poise damage on LowerTrunk, and all poise damage on Core.")]
    [Min(0f)]
    [SerializeField] private float poiseDamageMultiplier = 1.0f;

    [Header("Weakpoint Multipliers")]
    [SerializeField] private float heavyExposedDamageMultiplier = 1.6f;
    [SerializeField] private float rangedCoreDamageMultiplier = 2.0f;
    [SerializeField] private float meleeGroundedCoreDamageMultiplier = 1.85f;
    [SerializeField] private float weakpointPoiseMultiplier = 1.5f;

    public BossHurtboxZone HurtboxZone
    {
        get { return hurtboxZone; }
    }

    public float DamageTakenMultiplier
    {
        get { return damageTakenMultiplier; }
    }

    public float PoiseDamageMultiplier
    {
        get { return poiseDamageMultiplier; }
    }

    public IDamageable TargetDamageable
    {
        get { return bossResources; }
    }

    public void ConfigureForWarden(Resources resources, WardenCombatController warden)
    {
        bossResources = resources;
        wardenCombat = warden;
        visualController = null;
    }

    private void Awake()
    {
        if (bossResources == null)
        {
            bossResources = GetComponentInParent<Resources>();
        }

        if (visualController == null)
        {
            visualController = GetComponentInParent<BossTreeVisualController>();
        }

        if (wardenCombat == null)
        {
            wardenCombat = GetComponentInParent<WardenCombatController>();
        }
    }

    public bool ApplyHit(float baseDamage, float basePoiseDamage, PlayerAttackKind attackKind)
    {
        if (bossResources == null)
        {
            return false;
        }

        if (bossResources.CanTakeDamage() == false)
        {
            return false;
        }

        if (wardenCombat != null && wardenCombat.IsBarrierInvulnerable == true)
        {
            wardenCombat.NotifyBarrierBlockedHit();
            return false;
        }

        bool isCoreExposed = false;
        bool isStaggered = false;
        if (visualController != null)
        {
            isCoreExposed = visualController.IsCoreExposed;
            isStaggered = visualController.IsStaggered;
        }

        if (wardenCombat != null)
        {
            isStaggered = wardenCombat.IsStaggered;
        }

        if (hurtboxZone == BossHurtboxZone.Core && isCoreExposed == false)
        {
            return false;
        }

        float safeDamageMultiplier = Mathf.Max(0f, damageTakenMultiplier);
        float safePoiseMultiplier = Mathf.Max(0f, poiseDamageMultiplier);

        float finalDamage = baseDamage * safeDamageMultiplier;
        float finalPoise = basePoiseDamage * safePoiseMultiplier;
        bool isWeakpointCrit = false;

        if (hurtboxZone == BossHurtboxZone.LowerTrunk)
        {
            if (attackKind == PlayerAttackKind.OverheadHeavy && isCoreExposed == true)
            {
                finalDamage = baseDamage * heavyExposedDamageMultiplier;
                finalPoise = basePoiseDamage * weakpointPoiseMultiplier;
                isWeakpointCrit = true;
            }
        }
        else if (hurtboxZone == BossHurtboxZone.Core)
        {
            if (attackKind == PlayerAttackKind.Ranged)
            {
                finalDamage = baseDamage * safeDamageMultiplier * rangedCoreDamageMultiplier;
                finalPoise = basePoiseDamage * safePoiseMultiplier * weakpointPoiseMultiplier;
                isWeakpointCrit = true;
            }
            else
            {
                finalDamage = baseDamage * safeDamageMultiplier * meleeGroundedCoreDamageMultiplier;
                finalPoise = 0f;
                isWeakpointCrit = true;
            }
        }

        if (wardenCombat != null)
        {
            finalDamage = finalDamage * wardenCombat.IncomingDamageMultiplier;
            finalPoise = finalPoise * wardenCombat.IncomingPoiseMultiplier;
        }

        bossResources.TakeDamage(finalDamage);

        if (isStaggered == false && finalPoise > 0f && bossResources.IsDead() == false)
        {
            bossResources.TakePoiseDamage(finalPoise);
        }

        if (wardenCombat != null)
        {
            wardenCombat.NotifyHitReceived(finalDamage, finalPoise, attackKind);
        }

        if (isWeakpointCrit == true && visualController != null)
        {
            visualController.PlayCoreCritFeedback();
        }
        else if (isWeakpointCrit == false && visualController != null)
        {
            visualController.PlayTrunkHitFeedback();
        }

        if (hurtboxZone == BossHurtboxZone.Core
            && attackKind == PlayerAttackKind.Ranged
            && visualController != null
            && bossResources.IsDead() == false)
        {
            visualController.HandleCoreShotByRanged();
        }

        return true;
    }
}
