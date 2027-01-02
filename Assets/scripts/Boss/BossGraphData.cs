using System;

public enum BossGraphBlockType
{
    Condition = 0,
    Action = 1,
    Modifier = 2
}

public enum BossGraphLinkKind
{
    ConditionToAction = 0,
    ActionToModifier = 1
}

[Serializable]
public class BossGraphBlockData
{
    public string blockId = "";
    public BossGraphBlockType blockType = BossGraphBlockType.Condition;
    public BossRulePhase rulePhase = BossRulePhase.Always;
    public float uiPosX = 0f;
    public float uiPosY = 0f;

    // Condition properties
    public BossConditionType conditionType = BossConditionType.PlayerDistanceLessThan;
    public float conditionThreshold = 12f;

    // Action properties
    public BossCommandType commandType = BossCommandType.RadialShockwave;
    public float windupDuration = 1.2f;
    public float recoveryDuration = 1.0f;
    public float cooldownDuration = 4.5f;
    public float damage = 25f;
    public float radius = 10f;
    public float poiseDamage = 100f;
    public float knockbackForce = 18f;
    public float knockbackUpwardForce = 6f;
    public bool placesMirror = false;

    // Modifier properties
    public BossAttackModifier attackModifier = BossAttackModifier.None;
    public float[] customBurstDelays = new float[] { 0.58f, 1.18f };
}

[Serializable]
public class BossGraphLinkData
{
    public string fromBlockId = "";
    public string toBlockId = "";
    public BossGraphLinkKind linkKind = BossGraphLinkKind.ConditionToAction;
}
