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
    private const string BaseModifierLabel = "None (Standard)";
    private const string BaseModifierHint = "Uses the standard attack behavior.";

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
        Register(BossCommandType.VineLashCombo, BossAttackModifier.VineLash_TrunkSpin90, "Sideways Trunk Spin (+6)", 6, "Replaces the final slam with a full-circle sideways spin.");
        Register(BossCommandType.VineLashCombo, BossAttackModifier.VineLash_TruncatedMixUp, "Shortened Combo (+3)", 3, "Stops after the second lash and recovers quickly.");
        Register(BossCommandType.VineLashCombo, BossAttackModifier.VineLash_StandaloneSlam, "Direct Slam (-4)", -4, "Skips the vine lashes and uses a delayed slam directly.");

        // Root Sweep
        Register(BossCommandType.RootSweep, BossAttackModifier.RootSweep_EchoingStrike, "Echoing Strike (+8)", 8, "Sends a delayed second sweep along the same path.");
        Register(BossCommandType.RootSweep, BossAttackModifier.RootSweep_HighSweep, "High Sweep (+6)", 6, "Adds twin energy beams above the roots so the player must dodge.");

        // Focus Lens
        Register(BossCommandType.FocusLens, BossAttackModifier.FocusLens_ChargeMixUp, "Delayed Shot (+5)", 5, "Holds the charge longer to catch early dodges.");
        Register(BossCommandType.FocusLens, BossAttackModifier.FocusLens_BurstFire, "Multi-Shot Burst (+10)", 10, "Fires several shots in a custom rhythm to disrupt dodging.");
        Register(BossCommandType.FocusLens, BossAttackModifier.FocusLens_ChasingBeam, "Chasing Beam (+10)", 10, "At medium or far range, sweeps a steady tracking beam across the arena.");

        // Bloom
        Register(BossCommandType.Bloom, BossAttackModifier.Bloom_Staggered, "Staggered Bloom (+4)", 4, "Blooms flowers one after another instead of all at once.");
        Register(BossCommandType.Bloom, BossAttackModifier.Bloom_PursuitOrb, "Pursuit Orb (+9)", 9, "Creates one large glowing orb that chases the player.");
        Register(BossCommandType.Bloom, BossAttackModifier.Bloom_Minefield, "Minefield (+5)", 5, "Leaves flowers armed in place as proximity mines.");

        // Glyph Rupture
        Register(BossCommandType.GlyphRupture, BossAttackModifier.GlyphRupture_Aftershock, "Aftershock (+8)", 8, "Triggers a second inner pulse before the outer blast.");
        Register(BossCommandType.GlyphRupture, BossAttackModifier.GlyphRupture_InvertedSequence, "Reversed Order (+6)", 6, "Triggers the outer blast first, followed by the inner blast.");
        Register(BossCommandType.GlyphRupture, BossAttackModifier.GlyphRupture_CompactRepel, "Close Pushback (-3)", -3, "Creates a smaller, faster pushback and removes the outer blast.");

        // Round-Robin Beams
        Register(BossCommandType.RoundRobinBeams, BossAttackModifier.RoundRobin_TwinSpokes, "Twin Spokes (+9)", 9, "Fires two beams at once from opposite sides of the trunk.");
        Register(BossCommandType.RoundRobinBeams, BossAttackModifier.RoundRobin_ReverseSweep, "Reverse Sweep (+7)", 7, "Reverses spin direction halfway through the beam circle.");

        // Buzzsaw Core
        Register(BossCommandType.BuzzsawCore, BossAttackModifier.BuzzsawCore_OrbitSweep, "Low Orbit Saw (+8)", 8, "Curves the spinning core in a wide low arc around the arena before returning.");
        Register(BossCommandType.BuzzsawCore, BossAttackModifier.BuzzsawCore_DoublePass, "Double Pass (+9)", 9, "Retargets the player and launches a second fast buzzsaw pass before lifting back up.");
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
