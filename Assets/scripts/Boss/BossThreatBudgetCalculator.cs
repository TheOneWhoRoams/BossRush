using UnityEngine;

public class BossThreatBudgetCalculator
{
    private readonly int[] _windupThreatCosts;
    private readonly int[] _damageThreatCosts;
    private readonly int[] _radiusThreatCosts;
    private readonly int[] _cooldownThreatCosts;
    private readonly int[] _baseThreatBudgetCaps;
    private readonly int[] _enrageThreatBudgetCaps;
    private readonly int[] _enrageModifierBaseCosts;
    private readonly int[] _healPunishThreatCosts;
    private readonly int[] _paceBudgetDeltas;

    public BossThreatBudgetCalculator()
    {
        // Convex threat curve: basic moves stay cheap (~9-23) while maxed upgrades climb sharply (~44-61)
        _windupThreatCosts = new int[] { 14, 6, 2 };
        _damageThreatCosts = new int[] { 3, 7, 15 };
        _radiusThreatCosts = new int[] { 2, 5, 11 };
        _cooldownThreatCosts = new int[] { 11, 5, 2 };

        // Diminishing-returns budget curve: Off=150 single phase, 75%=(100/130), 50%=(100/150), 25%=(100/190)
        _baseThreatBudgetCaps = new int[] { 150, 100, 100, 100 };
        _enrageThreatBudgetCaps = new int[] { 0, 190, 150, 130 };

        _enrageModifierBaseCosts = new int[] { 0, 14, 18, 30 };
        _healPunishThreatCosts = new int[] { 0, 8, 16 };
        _paceBudgetDeltas = new int[] { 20, 0, -20 };
    }

    public int GetBaseThreatBudgetCap(int enrageThresholdIndex, int paceIndex)
    {
        int baseCap = GetSafeInt(_baseThreatBudgetCaps, enrageThresholdIndex, 100);
        int adjusted = baseCap + GetPaceBudgetDelta(paceIndex);
        if (adjusted < 20)
        {
            adjusted = 20;
        }

        return adjusted;
    }

    public int GetEnrageThreatBudgetCap(float enrageHealthRatio, int enrageThresholdIndex, int paceIndex)
    {
        if (enrageHealthRatio <= 0.001f)
        {
            return 0;
        }

        int baseCap = GetSafeInt(_enrageThreatBudgetCaps, enrageThresholdIndex, 150);
        int adjusted = baseCap + GetPaceBudgetDelta(paceIndex);
        if (adjusted < 20)
        {
            adjusted = 20;
        }

        return adjusted;
    }

    public int GetPaceBudgetDelta(int paceIndex)
    {
        return GetSafeInt(_paceBudgetDeltas, paceIndex, 0);
    }

    public int CalculateEnrageThreatCost(BossBlueprintData blueprint)
    {
        if (blueprint == null)
        {
            return 0;
        }

        if (blueprint.enrageHealthRatio <= 0.001f)
        {
            return 0;
        }

        int modifierIndex = (int)blueprint.enrageModifier;
        int baseCost = GetSafeInt(_enrageModifierBaseCosts, modifierIndex, 0);
        if (baseCost <= 0)
        {
            return 0;
        }

        return baseCost;
    }

    public int CalculateHealPunishThreatCost(BossBlueprintData blueprint)
    {
        if (blueprint == null)
        {
            return 0;
        }

        int modeIndex = (int)blueprint.healPunishMode;
        return GetSafeInt(_healPunishThreatCosts, modeIndex, 0);
    }

    public int CalculateRuleThreatCost(
        BossRuleData ruleData,
        int windupIndex,
        int damageIndex,
        int radiusIndex,
        int cooldownIndex,
        BossAttackModifierCatalog modifierCatalog)
    {
        if (ruleData == null)
        {
            return 0;
        }

        BossAttackFieldSpec spec = BossAttackTuningSpec.Resolve(
            ruleData.commandType,
            ruleData.attackModifier,
            ruleData.conditionType
        );

        int total = 0;
        if (spec.ShowWindup == true)
        {
            total = total + GetSafeInt(_windupThreatCosts, windupIndex, 8);
        }
        else
        {
            total = total + spec.LockedWindupThreat;
        }

        total = total + GetSafeInt(_damageThreatCosts, damageIndex, 10);

        if (spec.ShowSize == true)
        {
            total = total + GetSafeInt(_radiusThreatCosts, radiusIndex, 8);
        }
        else
        {
            total = total + spec.LockedSizeThreat;
        }

        if (spec.ShowCooldown == true)
        {
            total = total + GetSafeInt(_cooldownThreatCosts, cooldownIndex, 6);
        }

        if (modifierCatalog != null)
        {
            total = total + modifierCatalog.GetThreatCostDelta(ruleData.commandType, ruleData.attackModifier);
        }

        if (ruleData.conditionType == BossConditionType.OnEnrage || ruleData.conditionType == BossConditionType.OnFightStart)
        {
            total = Mathf.RoundToInt(total * 0.5f);
            if (total < 5)
            {
                total = 5;
            }

            return total;
        }

        if (total < 1)
        {
            total = 1;
        }

        return total;
    }

    private int GetSafeInt(int[] values, int index, int fallback)
    {
        if (values == null || values.Length == 0)
        {
            return fallback;
        }

        if (index < 0)
        {
            return values[0];
        }

        if (index >= values.Length)
        {
            return values[values.Length - 1];
        }

        return values[index];
    }
}
