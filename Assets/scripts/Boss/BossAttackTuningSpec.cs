using System.Collections.Generic;

public struct BossAttackFieldSpec
{
    public bool ShowWindup;
    public bool ShowDamage;
    public bool ShowSize;
    public bool ShowCooldown;
    public string SizeFieldHeader;
    public string SizeTooltipTitle;
    public string SizeTooltipBody;
    public string SmallOptionLabel;
    public string MediumOptionLabel;
    public string LargeOptionLabel;
    public int LockedWindupThreat;
    public int LockedSizeThreat;
}

public static class BossAttackTuningSpec
{
    public static BossAttackFieldSpec Resolve(
        BossCommandType commandType,
        BossAttackModifier modifier,
        BossConditionType conditionType)
    {
        bool isOneShot = conditionType == BossConditionType.OnEnrage
            || conditionType == BossConditionType.OnFightStart;
        return Resolve(commandType, modifier, isOneShot);
    }

    public static BossAttackFieldSpec Resolve(
        BossCommandType commandType,
        BossAttackModifier modifier,
        bool isOneShotTrigger)
    {
        BossAttackFieldSpec spec = new BossAttackFieldSpec();
        spec.ShowWindup = true;
        spec.ShowDamage = true;
        spec.ShowSize = true;
        spec.ShowCooldown = isOneShotTrigger == false;
        spec.SizeFieldHeader = "BLAST SIZE";
        spec.SizeTooltipTitle = "Blast Size";
        spec.SizeTooltipBody = "How wide the attack area reaches around the boss.";
        spec.SmallOptionLabel = "Small";
        spec.MediumOptionLabel = "Medium";
        spec.LargeOptionLabel = "Large";
        spec.LockedWindupThreat = 0;
        spec.LockedSizeThreat = 0;

        if (commandType == BossCommandType.RootSweep)
        {
            spec.ShowSize = false;
            spec.LockedSizeThreat = 5;
            return spec;
        }

        if (commandType == BossCommandType.FocusLens)
        {
            spec.ShowSize = false;
            spec.LockedSizeThreat = 5;
            if (modifier == BossAttackModifier.FocusLens_ChasingBeam)
            {
                spec.ShowWindup = false;
                spec.LockedWindupThreat = 4;
            }
            return spec;
        }

        if (commandType == BossCommandType.VineLashCombo)
        {
            spec.SizeFieldHeader = "REACH";
            spec.SizeTooltipTitle = "Attack Reach";
            spec.SizeTooltipBody = "How far the vine sweeps and trunk slam can reach away from the boss.";
            spec.SmallOptionLabel = "Short";
            spec.MediumOptionLabel = "Medium";
            spec.LargeOptionLabel = "Long";
            return spec;
        }

        if (commandType == BossCommandType.Bloom)
        {
            if (modifier == BossAttackModifier.Bloom_Staggered)
            {
                spec.ShowWindup = false;
                spec.LockedWindupThreat = 2;
            }

            if (modifier == BossAttackModifier.Bloom_PursuitOrb)
            {
                spec.ShowSize = false;
                spec.LockedSizeThreat = 2;
                return spec;
            }

            if (modifier == BossAttackModifier.Bloom_Minefield)
            {
                spec.SizeFieldHeader = "MINES";
                spec.SizeTooltipTitle = "Mine Count";
                spec.SizeTooltipBody = "How many proximity mines erupt across the arena during this cast.";
                spec.SmallOptionLabel = "3 Mines";
                spec.MediumOptionLabel = "4 Mines";
                spec.LargeOptionLabel = "6 Mines";
                return spec;
            }

            spec.SizeFieldHeader = "FLOWERS";
            spec.SizeTooltipTitle = "Flower Count";
            spec.SizeTooltipBody = "How many corrupted flowers bloom around the arena and release chasing orbs.";
            spec.SmallOptionLabel = "3 Flowers";
            spec.MediumOptionLabel = "4 Flowers";
            spec.LargeOptionLabel = "6 Flowers";
            return spec;
        }

        if (commandType == BossCommandType.GlyphRupture)
        {
            spec.ShowWindup = false;
            spec.LockedWindupThreat = 2;
            spec.SizeFieldHeader = "BLAST SIZE";
            spec.SizeTooltipTitle = "Inner Blast Size";
            spec.SizeTooltipBody = "How wide the inner rune detonation reaches before the outer ring erupts. Wind-up scales automatically so players can sprint out.";
            return spec;
        }

        if (commandType == BossCommandType.RoundRobinBeams)
        {
            spec.SizeFieldHeader = "BEAMS";
            spec.SizeTooltipTitle = "Beam Count";
            spec.SizeTooltipBody = "How many sequential beams fire around the tree during one circle.";
            spec.SmallOptionLabel = "6 Beams";
            spec.MediumOptionLabel = "8 Beams";
            spec.LargeOptionLabel = "10 Beams";
            return spec;
        }

        if (commandType == BossCommandType.BuzzsawCore)
        {
            spec.SizeFieldHeader = "SAW SIZE";
            spec.SizeTooltipTitle = "Buzzsaw Blade Width";
            spec.SizeTooltipBody = "How wide the spinning bark blades extend around the core as it sweeps low across the floor.";
            spec.SmallOptionLabel = "Compact";
            spec.MediumOptionLabel = "Medium";
            spec.LargeOptionLabel = "Wide";
            return spec;
        }

        if (commandType == BossCommandType.WardenReflectedLaser)
        {
            spec.ShowSize = false;
            spec.LockedSizeThreat = 5;
            return spec;
        }

        if (commandType == BossCommandType.WardenJavelinThrow)
        {
            spec.ShowSize = false;
            spec.LockedSizeThreat = 4;
            return spec;
        }

        if (commandType == BossCommandType.WardenShardAssault)
        {
            spec.SizeFieldHeader = "SHARD SPREAD";
            spec.SizeTooltipTitle = "Shard Spread";
            spec.SizeTooltipBody = "How wide the crystal shard barrage fans across the arena.";
            spec.SmallOptionLabel = "Narrow";
            spec.MediumOptionLabel = "Medium";
            spec.LargeOptionLabel = "Wide";
            return spec;
        }

        if (commandType == BossCommandType.WardenSpearRush)
        {
            spec.SizeFieldHeader = "REACH";
            spec.SizeTooltipTitle = "Lunge Reach";
            spec.SizeTooltipBody = "How far the Warden surges forward during the crystalline spear thrust.";
            spec.SmallOptionLabel = "Short";
            spec.MediumOptionLabel = "Medium";
            spec.LargeOptionLabel = "Long";
            return spec;
        }

        if (commandType == BossCommandType.WardenTwinSwordCross)
        {
            spec.SizeFieldHeader = "SLASH REACH";
            spec.SizeTooltipTitle = "Slash Reach";
            spec.SizeTooltipBody = "How wide the twin flank greatswords sweep during the left-right-cross combo.";
            spec.SmallOptionLabel = "Short";
            spec.MediumOptionLabel = "Medium";
            spec.LargeOptionLabel = "Long";
            return spec;
        }

        if (commandType == BossCommandType.WardenCavalryCharge)
        {
            spec.SizeFieldHeader = "CHARGE WIDTH";
            spec.SizeTooltipTitle = "Charge Width";
            spec.SizeTooltipBody = "How wide the crystalline cavalry stampede sweeps across the arena.";
            spec.SmallOptionLabel = "Narrow";
            spec.MediumOptionLabel = "Medium";
            spec.LargeOptionLabel = "Wide";
            return spec;
        }

        if (commandType == BossCommandType.WardenAscension)
        {
            spec.ShowWindup = false;
            spec.LockedWindupThreat = 2;
            spec.SizeFieldHeader = "BLAST SIZE";
            spec.SizeTooltipTitle = "Impact Radius";
            spec.SizeTooltipBody = "How wide the aerial descent shockwave spreads when the Warden crashes down.";
            return spec;
        }

        if (commandType == BossCommandType.WardenFinalMeasure)
        {
            spec.ShowWindup = false;
            spec.LockedWindupThreat = 2;
            spec.SizeFieldHeader = "WAVE SIZE";
            spec.SizeTooltipTitle = "Shockwave Reach";
            spec.SizeTooltipBody = "How far the prismatic detonation waves expand across the sanctuary floor.";
            return spec;
        }

        // RadialShockwave
        spec.SizeFieldHeader = "BLAST SIZE";
        spec.SizeTooltipTitle = "Blast Size";
        spec.SizeTooltipBody = "How wide the shockwave ring expands around the trunk before exploding.";
        return spec;
    }

    public static List<string> BuildSizeOptionList(BossAttackFieldSpec spec)
    {
        List<string> labels = new List<string>(3);
        labels.Add(spec.SmallOptionLabel);
        labels.Add(spec.MediumOptionLabel);
        labels.Add(spec.LargeOptionLabel);
        return labels;
    }

    public static string GetSizePhraseForSentence(BossAttackFieldSpec spec, int sizeIndex)
    {
        string raw = spec.MediumOptionLabel;
        if (sizeIndex <= 0)
        {
            raw = spec.SmallOptionLabel;
        }
        else if (sizeIndex >= 2)
        {
            raw = spec.LargeOptionLabel;
        }

        return raw.ToLower();
    }
}
