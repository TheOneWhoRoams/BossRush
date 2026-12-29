using System.Collections.Generic;
using UnityEngine;

public class BossRulePresets
{
    private readonly List<string> _conditionLabels;
    private readonly List<string> _phase2ConditionLabels;
    private readonly List<string> _commandLabels;

    private readonly List<string> _rangeLabels;
    private readonly float[] _rangeValues;

    private readonly List<string> _windupLabels;
    private readonly float[] _windupValues;
    private readonly int[] _windupThreatCosts;

    private readonly List<string> _damageLabels;
    private readonly float[] _damageValues;
    private readonly int[] _damageThreatCosts;

    private readonly List<string> _radiusLabels;
    private readonly float[] _radiusValues;
    private readonly int[] _radiusThreatCosts;

    private readonly List<string> _cooldownLabels;
    private readonly float[] _cooldownValues;
    private readonly int[] _cooldownThreatCosts;

    private readonly List<string> _phaseLabels;

    private readonly List<string> _enrageThresholdLabels;
    private readonly float[] _enrageThresholdValues;
    private readonly int[] _baseThreatBudgetCaps;
    private readonly int[] _enrageThreatBudgetCaps;

    private readonly List<string> _enrageModifierLabels;
    private readonly int[] _enrageModifierBaseCosts;

    private readonly List<string> _healPunishLabels;
    private readonly int[] _healPunishThreatCosts;

    private readonly List<string> _paceLabels;
    private readonly BossPaceMode[] _paceModes;
    private readonly int[] _paceBudgetDeltas;

    private readonly BossAttackModifierCatalog _modifierCatalog;

    public List<string> ConditionLabels
    {
        get { return _conditionLabels; }
    }

    public List<string> Phase2ConditionLabels
    {
        get { return _phase2ConditionLabels; }
    }

    public List<string> CommandLabels
    {
        get { return _commandLabels; }
    }

    public List<string> RangeLabels
    {
        get { return _rangeLabels; }
    }

    public List<string> WindupLabels
    {
        get { return _windupLabels; }
    }

    public List<string> DamageLabels
    {
        get { return _damageLabels; }
    }

    public List<string> RadiusLabels
    {
        get { return _radiusLabels; }
    }

    public List<string> CooldownLabels
    {
        get { return _cooldownLabels; }
    }

    public List<string> PhaseLabels
    {
        get { return _phaseLabels; }
    }

    public List<string> EnrageThresholdLabels
    {
        get { return _enrageThresholdLabels; }
    }

    public List<string> EnrageModifierLabels
    {
        get { return _enrageModifierLabels; }
    }

    public List<string> HealPunishLabels
    {
        get { return _healPunishLabels; }
    }

    public List<string> PaceLabels
    {
        get { return _paceLabels; }
    }

    public BossAttackModifierCatalog ModifierCatalog
    {
        get { return _modifierCatalog; }
    }

    public BossRulePresets()
    {
        _conditionLabels = new List<string>();
        _conditionLabels.Add("Player is Within");
        _conditionLabels.Add("Player is Beyond");

        _phase2ConditionLabels = new List<string>();
        _phase2ConditionLabels.Add("Player is Within");
        _phase2ConditionLabels.Add("Player is Beyond");
        _phase2ConditionLabels.Add("Boss Enrages (Once)");

        _commandLabels = new List<string>();
        _commandLabels.Add("Shockwave");
        _commandLabels.Add("Root Sweep");
        _commandLabels.Add("Vine Lash Combo");
        _commandLabels.Add("Focus Lens");
        _commandLabels.Add("Bloom");
        _commandLabels.Add("Glyph Rupture");

        _rangeLabels = new List<string>();
        _rangeLabels.Add("Close Range");
        _rangeLabels.Add("Medium Range");
        _rangeLabels.Add("Far Range");
        _rangeValues = new float[] { 6f, 12f, 18f };

        // Convex threat curve: basic moves stay cheap (~9-23) while maxed upgrades climb sharply (~44-61)
        _windupLabels = new List<string>();
        _windupLabels.Add("Fast");
        _windupLabels.Add("Medium");
        _windupLabels.Add("Slow");
        _windupValues = new float[] { 0.7f, 1.2f, 1.9f };
        _windupThreatCosts = new int[] { 14, 6, 2 };

        _damageLabels = new List<string>();
        _damageLabels.Add("Light");
        _damageLabels.Add("Medium");
        _damageLabels.Add("Heavy");
        _damageValues = new float[] { 15f, 25f, 40f };
        _damageThreatCosts = new int[] { 3, 7, 15 };

        _radiusLabels = new List<string>();
        _radiusLabels.Add("Small");
        _radiusLabels.Add("Medium");
        _radiusLabels.Add("Large");
        _radiusValues = new float[] { 6f, 10f, 14f };
        _radiusThreatCosts = new int[] { 2, 5, 11 };

        _cooldownLabels = new List<string>();
        _cooldownLabels.Add("Short");
        _cooldownLabels.Add("Normal");
        _cooldownLabels.Add("Long");
        _cooldownValues = new float[] { 2.5f, 4.5f, 8.0f };
        _cooldownThreatCosts = new int[] { 11, 5, 2 };

        _phaseLabels = new List<string>();
        _phaseLabels.Add("Always");
        _phaseLabels.Add("Enraged Only");

        _enrageThresholdLabels = new List<string>();
        _enrageThresholdLabels.Add("Off (No Enrage)");
        _enrageThresholdLabels.Add("At 25% Health");
        _enrageThresholdLabels.Add("At 50% Health");
        _enrageThresholdLabels.Add("At 75% Health");
        _enrageThresholdValues = new float[] { 0f, 0.25f, 0.50f, 0.75f };
        // Diminishing-returns budget curve: Off=150 single phase, 75%=(100/130), 50%=(100/150), 25%=(100/190)
        _baseThreatBudgetCaps = new int[] { 150, 100, 100, 100 };
        _enrageThreatBudgetCaps = new int[] { 0, 190, 150, 130 };

        _enrageModifierLabels = new List<string>();
        _enrageModifierLabels.Add("None (+0)");
        _enrageModifierLabels.Add("Faster Cooldowns (+14)");
        _enrageModifierLabels.Add("Faster Wind-Ups (+18)");
        _enrageModifierLabels.Add("Relentless (+30)");
        _enrageModifierBaseCosts = new int[] { 0, 14, 18, 30 };

        _healPunishLabels = new List<string>();
        _healPunishLabels.Add("Ignore (+0)");
        _healPunishLabels.Add("When Idle (+8)");
        _healPunishLabels.Add("Strict (+16)");
        _healPunishThreatCosts = new int[] { 0, 8, 16 };

        _paceLabels = new List<string>();
        _paceLabels.Add("Slow (+20 Budget)");
        _paceLabels.Add("Normal (+0)");
        _paceLabels.Add("Fast (-20 Budget)");
        _paceModes = new BossPaceMode[] { BossPaceMode.Deliberate, BossPaceMode.Normal, BossPaceMode.Aggressive };
        _paceBudgetDeltas = new int[] { 20, 0, -20 };

        _modifierCatalog = new BossAttackModifierCatalog();
    }

    public float GetRangeValue(int index)
    {
        return GetSafeFloat(_rangeValues, index, 12f);
    }

    public float GetWindupValue(int index)
    {
        return GetSafeFloat(_windupValues, index, 1.2f);
    }

    public float GetDamageValue(int index)
    {
        return GetSafeFloat(_damageValues, index, 25f);
    }

    public float GetRadiusValue(int index)
    {
        return GetSafeFloat(_radiusValues, index, 10f);
    }

    public float GetCooldownValue(int index)
    {
        return GetSafeFloat(_cooldownValues, index, 4.0f);
    }

    public int GetRangeIndex(float value)
    {
        return FindNearestIndex(_rangeValues, value);
    }

    public int GetWindupIndex(float value)
    {
        return FindNearestIndex(_windupValues, value);
    }

    public int GetDamageIndex(float value)
    {
        return FindNearestIndex(_damageValues, value);
    }

    public int GetRadiusIndex(float value)
    {
        return FindNearestIndex(_radiusValues, value);
    }

    public int GetCooldownIndex(float value)
    {
        return FindNearestIndex(_cooldownValues, value);
    }

    public float GetEnrageThresholdValue(int index)
    {
        return GetSafeFloat(_enrageThresholdValues, index, 0.5f);
    }

    public int GetEnrageThresholdIndex(float value)
    {
        return FindNearestIndex(_enrageThresholdValues, value);
    }

    public int GetBaseThreatBudgetCap(float enrageHealthRatio)
    {
        return GetBaseThreatBudgetCap(enrageHealthRatio, BossPaceMode.Normal);
    }

    public int GetBaseThreatBudgetCap(float enrageHealthRatio, BossPaceMode paceMode)
    {
        int index = GetEnrageThresholdIndex(enrageHealthRatio);
        int baseCap = GetSafeInt(_baseThreatBudgetCaps, index, 100);
        int adjusted = baseCap + GetPaceBudgetDelta(paceMode);
        if (adjusted < 20)
        {
            adjusted = 20;
        }

        return adjusted;
    }

    public int GetEnrageThreatBudgetCap(float enrageHealthRatio)
    {
        return GetEnrageThreatBudgetCap(enrageHealthRatio, BossPaceMode.Normal);
    }

    public int GetEnrageThreatBudgetCap(float enrageHealthRatio, BossPaceMode paceMode)
    {
        if (enrageHealthRatio <= 0.001f)
        {
            return 0;
        }

        int index = GetEnrageThresholdIndex(enrageHealthRatio);
        int baseCap = GetSafeInt(_enrageThreatBudgetCaps, index, 150);
        int adjusted = baseCap + GetPaceBudgetDelta(paceMode);
        if (adjusted < 20)
        {
            adjusted = 20;
        }

        return adjusted;
    }

    public BossPaceMode GetPaceMode(int dropdownIndex)
    {
        if (_paceModes == null || _paceModes.Length == 0)
        {
            return BossPaceMode.Normal;
        }

        if (dropdownIndex < 0)
        {
            return _paceModes[0];
        }

        if (dropdownIndex >= _paceModes.Length)
        {
            return _paceModes[_paceModes.Length - 1];
        }

        return _paceModes[dropdownIndex];
    }

    public int GetPaceIndex(BossPaceMode paceMode)
    {
        if (_paceModes == null)
        {
            return 1;
        }

        for (int i = 0; i < _paceModes.Length; i++)
        {
            if (_paceModes[i] == paceMode)
            {
                return i;
            }
        }

        return 1;
    }

    public int GetPaceBudgetDelta(BossPaceMode paceMode)
    {
        int index = GetPaceIndex(paceMode);
        return GetSafeInt(_paceBudgetDeltas, index, 0);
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

    public int CalculateThreatCost(BossRuleData ruleData)
    {
        if (ruleData == null)
        {
            return 0;
        }

        int windupIndex = GetWindupIndex(ruleData.windupDuration);
        int damageIndex = GetDamageIndex(ruleData.damage);
        int radiusIndex = GetRadiusIndex(ruleData.radius);
        int cooldownIndex = GetCooldownIndex(ruleData.cooldownDuration);

        int total = 0;
        total = total + GetSafeInt(_windupThreatCosts, windupIndex, 8);
        total = total + GetSafeInt(_damageThreatCosts, damageIndex, 10);
        total = total + GetSafeInt(_radiusThreatCosts, radiusIndex, 8);
        total = total + GetSafeInt(_cooldownThreatCosts, cooldownIndex, 6);

        if (_modifierCatalog != null)
        {
            total = total + _modifierCatalog.GetThreatCostDelta(ruleData.commandType, ruleData.attackModifier);
        }

        if (ruleData.conditionType == BossConditionType.OnEnrage)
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

    public int CalculateThreatCost(BossRuleData ruleData, float enrageHealthRatio)
    {
        return CalculateThreatCost(ruleData);
    }

    public BossRuleData CreateDefaultRule(string nodeId, float posX, float posY)
    {
        BossRuleData rule = new BossRuleData();
        rule.nodeId = nodeId;
        rule.nextNodeId = "";
        rule.uiPosX = posX;
        rule.uiPosY = posY;
        rule.conditionType = BossConditionType.PlayerDistanceLessThan;
        rule.conditionThreshold = GetRangeValue(1);
        rule.commandType = BossCommandType.RadialShockwave;
        rule.windupDuration = GetWindupValue(1);
        rule.recoveryDuration = 1.0f;
        rule.cooldownDuration = GetCooldownValue(1);
        rule.damage = GetDamageValue(1);
        rule.radius = GetRadiusValue(1);
        rule.poiseDamage = 100f;
        rule.knockbackForce = 18f;
        rule.knockbackUpwardForce = 6f;
        rule.threatCost = CalculateThreatCost(rule);

        return rule;
    }

    private float GetSafeFloat(float[] values, int index, float fallback)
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

    private int FindNearestIndex(float[] values, float targetValue)
    {
        if (values == null || values.Length == 0)
        {
            return 0;
        }

        int bestIndex = 0;
        float bestDifference = Mathf.Abs(values[0] - targetValue);

        for (int i = 1; i < values.Length; i++)
        {
            float currentDifference = Mathf.Abs(values[i] - targetValue);
            if (currentDifference < bestDifference)
            {
                bestDifference = currentDifference;
                bestIndex = i;
            }
        }

        return bestIndex;
    }
}
