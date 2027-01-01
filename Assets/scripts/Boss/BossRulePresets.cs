using System.Collections.Generic;
using UnityEngine;

public class BossRulePresets
{
    private readonly List<string> _conditionLabels;
    private readonly List<string> _phase2ConditionLabels;
    private BossArchetypeId _activeArchetype = BossArchetypeId.CorruptedTree;

    private readonly List<string> _rangeLabels;
    private readonly float[] _rangeValues;

    private readonly List<string> _windupLabels;
    private readonly float[] _windupValues;

    private readonly List<string> _damageLabels;
    private readonly float[] _damageValues;

    private readonly List<string> _radiusLabels;
    private readonly float[] _radiusValues;

    private readonly List<string> _cooldownLabels;
    private readonly float[] _cooldownValues;

    private readonly List<string> _phaseLabels;

    private readonly List<string> _enrageThresholdLabels;
    private readonly float[] _enrageThresholdValues;

    private readonly List<string> _enrageModifierLabels;
    private readonly List<string> _healPunishLabels;

    private readonly List<string> _paceLabels;
    private readonly BossPaceMode[] _paceModes;

    private readonly BossAttackModifierCatalog _modifierCatalog;
    private readonly BossThreatBudgetCalculator _threatCalculator;

    public List<string> ConditionLabels { get { return _conditionLabels; } }
    public List<string> Phase2ConditionLabels { get { return _phase2ConditionLabels; } }
    public BossArchetypeId ActiveArchetype { get { return _activeArchetype; } }
    public List<string> CommandLabels { get { return BossArchetypeCatalog.Get(_activeArchetype).CommandLabels; } }
    public List<BossCommandType> ActiveCommands { get { return BossArchetypeCatalog.Get(_activeArchetype).Commands; } }
    public BossCommandType DefaultCommand { get { return BossArchetypeCatalog.Get(_activeArchetype).DefaultCommand; } }
    public List<string> RangeLabels { get { return _rangeLabels; } }
    public List<string> WindupLabels { get { return _windupLabels; } }
    public List<string> DamageLabels { get { return _damageLabels; } }
    public List<string> RadiusLabels { get { return _radiusLabels; } }
    public List<string> CooldownLabels { get { return _cooldownLabels; } }
    public List<string> PhaseLabels { get { return _phaseLabels; } }
    public List<string> EnrageThresholdLabels { get { return _enrageThresholdLabels; } }
    public List<string> EnrageModifierLabels { get { return _enrageModifierLabels; } }
    public List<string> HealPunishLabels { get { return _healPunishLabels; } }
    public List<string> PaceLabels { get { return _paceLabels; } }
    public BossAttackModifierCatalog ModifierCatalog { get { return _modifierCatalog; } }

    public BossRulePresets()
    {
        _conditionLabels = BuildList("Player is Within", "Player is Beyond", "Fight Starts (Once)");
        _phase2ConditionLabels = BuildList("Player is Within", "Player is Beyond", "Boss Enrages (Once)");

        _rangeLabels = BuildList("Close Range", "Medium Range", "Far Range");
        _rangeValues = new float[] { 6f, 12f, 18f };

        _windupLabels = BuildList("Fast", "Medium", "Slow");
        _windupValues = new float[] { 0.7f, 1.2f, 1.9f };

        _damageLabels = BuildList("Light", "Medium", "Heavy");
        _damageValues = new float[] { 15f, 25f, 40f };

        _radiusLabels = BuildList("Small", "Medium", "Large");
        _radiusValues = new float[] { 6f, 10f, 14f };

        _cooldownLabels = BuildList("Short", "Normal", "Long");
        _cooldownValues = new float[] { 2.5f, 4.5f, 8.0f };

        _phaseLabels = BuildList("Always", "Enraged Only");

        _enrageThresholdLabels = BuildList("Off (No Enrage)", "At 25% Health", "At 50% Health", "At 75% Health");
        _enrageThresholdValues = new float[] { 0f, 0.25f, 0.50f, 0.75f };

        _enrageModifierLabels = BuildList("None (+0)", "Faster Cooldowns (+14)", "Faster Wind-Ups (+18)", "Relentless (+30)");
        _healPunishLabels = BuildList("Ignore (+0)", "When Idle (+8)", "Strict (+16)");

        _paceLabels = BuildList("Slow (+20 Budget)", "Normal (+0)", "Fast (-20 Budget)");
        _paceModes = new BossPaceMode[] { BossPaceMode.Deliberate, BossPaceMode.Normal, BossPaceMode.Aggressive };

        _modifierCatalog = new BossAttackModifierCatalog();
        _threatCalculator = new BossThreatBudgetCalculator();
    }

    public void SetActiveArchetype(BossArchetypeId archetype)
    {
        _activeArchetype = archetype;
    }

    public int GetCommandDropdownIndex(BossCommandType commandType)
    {
        return BossArchetypeCatalog.Get(_activeArchetype).GetCommandIndex(commandType);
    }

    public BossCommandType GetCommandByDropdownIndex(int index)
    {
        return BossArchetypeCatalog.Get(_activeArchetype).GetCommandAtIndex(index);
    }

    public string GetCommandLabel(BossCommandType commandType)
    {
        string scoped = BossArchetypeCatalog.Get(_activeArchetype).GetCommandLabel(commandType);
        if (string.IsNullOrEmpty(scoped) == false) { return scoped; }
        return BossArchetypeCatalog.GetCommandLabelGlobal(commandType);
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
        int thresholdIndex = GetEnrageThresholdIndex(enrageHealthRatio);
        int paceIndex = GetPaceIndex(paceMode);
        return _threatCalculator.GetBaseThreatBudgetCap(thresholdIndex, paceIndex);
    }

    public int GetEnrageThreatBudgetCap(float enrageHealthRatio)
    {
        return GetEnrageThreatBudgetCap(enrageHealthRatio, BossPaceMode.Normal);
    }

    public int GetEnrageThreatBudgetCap(float enrageHealthRatio, BossPaceMode paceMode)
    {
        int thresholdIndex = GetEnrageThresholdIndex(enrageHealthRatio);
        int paceIndex = GetPaceIndex(paceMode);
        return _threatCalculator.GetEnrageThreatBudgetCap(enrageHealthRatio, thresholdIndex, paceIndex);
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
        return _threatCalculator.GetPaceBudgetDelta(GetPaceIndex(paceMode));
    }

    public int CalculateEnrageThreatCost(BossBlueprintData blueprint)
    {
        return _threatCalculator.CalculateEnrageThreatCost(blueprint);
    }

    public int CalculateHealPunishThreatCost(BossBlueprintData blueprint)
    {
        return _threatCalculator.CalculateHealPunishThreatCost(blueprint);
    }

    public int CalculateThreatCost(BossRuleData ruleData)
    {
        if (ruleData == null)
        {
            return 0;
        }

        return _threatCalculator.CalculateRuleThreatCost(
            ruleData,
            GetWindupIndex(ruleData.windupDuration),
            GetDamageIndex(ruleData.damage),
            GetRadiusIndex(ruleData.radius),
            GetCooldownIndex(ruleData.cooldownDuration),
            _modifierCatalog
        );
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
        rule.commandType = DefaultCommand;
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

    private List<string> BuildList(params string[] items)
    {
        List<string> list = new List<string>(items.Length);
        for (int i = 0; i < items.Length; i++)
        {
            list.Add(items[i]);
        }

        return list;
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
