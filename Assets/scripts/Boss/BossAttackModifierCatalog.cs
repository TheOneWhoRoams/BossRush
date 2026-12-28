using System.Collections.Generic;

public class BossAttackModifierDefinition
{
    private readonly BossCommandType _ownerCommand;
    private readonly BossAttackModifier _modifier;
    private readonly string _displayLabel;
    private readonly int _threatCostDelta;
    private readonly string _shortHint;

    public BossCommandType OwnerCommand
    {
        get { return _ownerCommand; }
    }

    public BossAttackModifier Modifier
    {
        get { return _modifier; }
    }

    public string DisplayLabel
    {
        get { return _displayLabel; }
    }

    public int ThreatCostDelta
    {
        get { return _threatCostDelta; }
    }

    public string ShortHint
    {
        get { return _shortHint; }
    }

    public BossAttackModifierDefinition(
        BossCommandType ownerCommand,
        BossAttackModifier modifier,
        string displayLabel,
        int threatCostDelta,
        string shortHint)
    {
        _ownerCommand = ownerCommand;
        _modifier = modifier;
        _displayLabel = displayLabel;
        _threatCostDelta = threatCostDelta;
        _shortHint = shortHint;
    }
}

public class BossAttackModifierCatalog
{
    private const string BaseModifierLabel = "None (Base)";
    private const string BaseModifierHint = "Standard attack behavior";

    private readonly List<BossAttackModifierDefinition> _definitions;

    public BossAttackModifierCatalog()
    {
        _definitions = new List<BossAttackModifierDefinition>();
        RegisterAllModifiers();
    }

    public List<BossAttackModifier> GetModifiersForCommand(BossCommandType commandType)
    {
        List<BossAttackModifier> result = new List<BossAttackModifier>();
        result.Add(BossAttackModifier.None);

        for (int i = 0; i < _definitions.Count; i++)
        {
            BossAttackModifierDefinition def = _definitions[i];
            if (def != null && def.OwnerCommand == commandType)
            {
                result.Add(def.Modifier);
            }
        }

        return result;
    }

    public List<string> GetModifierLabelsForCommand(BossCommandType commandType)
    {
        List<string> labels = new List<string>();
        labels.Add(BaseModifierLabel);

        for (int i = 0; i < _definitions.Count; i++)
        {
            BossAttackModifierDefinition def = _definitions[i];
            if (def != null && def.OwnerCommand == commandType)
            {
                labels.Add(def.DisplayLabel);
            }
        }

        return labels;
    }

    public bool IsModifierValidForCommand(BossCommandType commandType, BossAttackModifier modifier)
    {
        if (modifier == BossAttackModifier.None)
        {
            return true;
        }

        for (int i = 0; i < _definitions.Count; i++)
        {
            BossAttackModifierDefinition def = _definitions[i];
            if (def != null && def.OwnerCommand == commandType && def.Modifier == modifier)
            {
                return true;
            }
        }

        return false;
    }

    public BossAttackModifier SanitizeModifierForCommand(BossCommandType commandType, BossAttackModifier modifier)
    {
        if (IsModifierValidForCommand(commandType, modifier) == true)
        {
            return modifier;
        }

        return BossAttackModifier.None;
    }

    public int GetThreatCostDelta(BossCommandType commandType, BossAttackModifier modifier)
    {
        if (modifier == BossAttackModifier.None)
        {
            return 0;
        }

        for (int i = 0; i < _definitions.Count; i++)
        {
            BossAttackModifierDefinition def = _definitions[i];
            if (def != null && def.OwnerCommand == commandType && def.Modifier == modifier)
            {
                return def.ThreatCostDelta;
            }
        }

        return 0;
    }

    public string GetShortHint(BossCommandType commandType, BossAttackModifier modifier)
    {
        if (modifier == BossAttackModifier.None)
        {
            return BaseModifierHint;
        }

        for (int i = 0; i < _definitions.Count; i++)
        {
            BossAttackModifierDefinition def = _definitions[i];
            if (def != null && def.OwnerCommand == commandType && def.Modifier == modifier)
            {
                return def.ShortHint;
            }
        }

        return BaseModifierHint;
    }

    public string GetDisplayLabel(BossCommandType commandType, BossAttackModifier modifier)
    {
        if (modifier == BossAttackModifier.None)
        {
            return BaseModifierLabel;
        }

        for (int i = 0; i < _definitions.Count; i++)
        {
            BossAttackModifierDefinition def = _definitions[i];
            if (def != null && def.OwnerCommand == commandType && def.Modifier == modifier)
            {
                return def.DisplayLabel;
            }
        }

        return BaseModifierLabel;
    }

    private void RegisterAllModifiers()
    {
        // Vine Lash Combo
        Register(BossCommandType.VineLashCombo, BossAttackModifier.VineLash_TrunkSpin90, "90 deg Trunk Spin (+6)", 6, "Replaces slam with a 360 deg sideways spin");
        Register(BossCommandType.VineLashCombo, BossAttackModifier.VineLash_TruncatedMixUp, "Truncated Mix-Up (+2)", 2, "Stops after Lash 2 with fast recovery");
        Register(BossCommandType.VineLashCombo, BossAttackModifier.VineLash_StandaloneSlam, "Standalone Slam (-4)", -4, "Skips lashes; fires delayed slam directly");

        // Root Sweep
        Register(BossCommandType.RootSweep, BossAttackModifier.RootSweep_EchoingStrike, "Echoing Strike (+8)", 8, "Fires a delayed 2nd sweep along same path");
        Register(BossCommandType.RootSweep, BossAttackModifier.RootSweep_HighSweep, "High Sweep (+6)", 6, "Ground roots + twin Core anti-air beams (cannot jump; must roll)");

        // Focus Lens
        Register(BossCommandType.FocusLens, BossAttackModifier.FocusLens_ChargeMixUp, "Charge Mix-Up (+5)", 5, "Delayed charge hold to punish early rolls");
        Register(BossCommandType.FocusLens, BossAttackModifier.FocusLens_BurstFire, "Burst Fire (+10)", 10, "Custom multi-shot cadence (e.g. quick -> delayed)");
        Register(BossCommandType.FocusLens, BossAttackModifier.FocusLens_ChasingBeam, "Chasing Beam (+10)", 10, "Mid/Far: sweeping beam with fixed turn rate");

        // Bloom
        Register(BossCommandType.Bloom, BossAttackModifier.Bloom_Staggered, "Staggered Bloom (+4)", 4, "Flowers bloom sequentially one-by-one");
        Register(BossCommandType.Bloom, BossAttackModifier.Bloom_PursuitOrb, "Pursuit Orb (+9)", 9, "Spawns one large timed chaser orb");
        Register(BossCommandType.Bloom, BossAttackModifier.Bloom_Minefield, "Bloom Minefield (+6)", 6, "Flowers arm in place as proximity mines");

        // Glyph Rupture
        Register(BossCommandType.GlyphRupture, BossAttackModifier.GlyphRupture_Aftershock, "Aftershock (+8)", 8, "Fires a 2nd inner pulse before outer bloom");
        Register(BossCommandType.GlyphRupture, BossAttackModifier.GlyphRupture_InvertedSequence, "Inverted Sequence (+7)", 7, "Outer bloom triggers first, then inner blast");
        Register(BossCommandType.GlyphRupture, BossAttackModifier.GlyphRupture_CompactRepel, "Compact Repel (-4)", -4, "Smaller fast pushback; disables outer bloom");
    }

    private void Register(
        BossCommandType ownerCommand,
        BossAttackModifier modifier,
        string displayLabel,
        int threatCostDelta,
        string shortHint)
    {
        _definitions.Add(new BossAttackModifierDefinition(ownerCommand, modifier, displayLabel, threatCostDelta, shortHint));
    }
}
