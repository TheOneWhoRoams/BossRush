using UnityEngine;

public static class BossBuilderTooltipCatalog
{
    public static void AttachToolbarTooltips(
        BossBuilderToolbarRefs refs,
        BossBuilderTooltipOverlay overlay,
        GameObject enrageThresholdLabel,
        GameObject enrageModifierLabel,
        GameObject healPunishLabel,
        GameObject paceLabel)
    {
        if (refs == null || overlay == null)
        {
            return;
        }

        if (refs.AddNodeButton != null)
        {
            BossBuilderTooltipTarget.Attach(
                refs.AddNodeButton.gameObject,
                overlay,
                "Insert Block",
                "Adds a Condition, Opener, Action, or Modifier block to the active pane. You can also right-click anywhere on the grid."
            );
        }

        AttachPair(
            enrageThresholdLabel,
            refs.EnrageThresholdDropdown,
            overlay,
            "Enrage Threshold",
            "Health percentage where the boss enters Phase 2, switches to its red enraged moveset, and triggers the eclipse."
        );

        AttachPair(
            enrageModifierLabel,
            refs.EnrageModifierDropdown,
            overlay,
            "Phase 2 Bonus",
            "Permanent speed buff gained when Phase 2 begins (faster cooldowns, faster wind-ups, or both)."
        );

        if (refs.MirrorToEnrageButton != null)
        {
            BossBuilderTooltipTarget.Attach(
                refs.MirrorToEnrageButton.gameObject,
                overlay,
                "Copy Phase 1 to Phase 2",
                "Copies all Phase 1 blocks and wires into Phase 2 as a starting point. Fight Start openers become Enrage openers."
            );
        }

        AttachPair(
            healPunishLabel,
            refs.HealPunishDropdown,
            overlay,
            "Heal Punish",
            "Controls how the boss reacts when the player drinks a healing flask (Ignore, punish When Idle, or Strict recovery cancel)."
        );

        AttachPair(
            paceLabel,
            refs.PaceDropdown,
            overlay,
            "Boss Pace",
            "Sets the breather between boss attacks. Slow gives +20 Threat budget; Fast cuts breathers and costs 20 budget."
        );

        if (refs.BaseThreatText != null)
        {
            refs.BaseThreatText.raycastTarget = true;
            BossBuilderTooltipTarget.Attach(
                refs.BaseThreatText.gameObject,
                overlay,
                "Phase 1 Threat Budget",
                "Difficulty points spent in Phase 1 versus the cap. You cannot save if either phase goes over budget."
            );
        }

        if (refs.EnrageThreatText != null)
        {
            refs.EnrageThreatText.raycastTarget = true;
            BossBuilderTooltipTarget.Attach(
                refs.EnrageThreatText.gameObject,
                overlay,
                "Phase 2 Threat Budget",
                "Difficulty points spent in Phase 2 versus the cap. You cannot save if either phase goes over budget."
            );
        }

        if (refs.CopyJsonButton != null)
        {
            BossBuilderTooltipTarget.Attach(
                refs.CopyJsonButton.gameObject,
                overlay,
                "Copy Boss Code",
                "Copies your boss blueprint as text so you can paste, share, or load it on another computer."
            );
        }

        if (refs.SaveButton != null)
        {
            BossBuilderTooltipTarget.Attach(
                refs.SaveButton.gameObject,
                overlay,
                "Save Boss",
                "Saves this blueprint to your Rulesets folder and sets it as the active boss."
            );
        }

        if (refs.SaveAndFightButton != null)
        {
            BossBuilderTooltipTarget.Attach(
                refs.SaveAndFightButton.gameObject,
                overlay,
                "Save & Fight",
                "Saves this blueprint and immediately enters the arena to test your boss."
            );
        }
    }

    public static void AttachConditionTooltips(BossGraphBlockRefs refs, BossBuilderTooltipOverlay overlay)
    {
        if (refs == null || overlay == null)
        {
            return;
        }

        if (refs.OutputPin != null)
        {
            BossBuilderTooltipTarget.Attach(
                refs.OutputPin.gameObject,
                overlay,
                "THEN Pin",
                "Drag or click to connect this Condition to an Action block's IF pin to activate a boss rule."
            );
        }

        AttachFieldContainer(
            refs.ConditionDropdown,
            overlay,
            "When (Condition)",
            "Chooses when this rule can trigger: by player distance, once at fight start, or once when the boss enrages."
        );

        AttachFieldContainer(
            refs.RangeDropdown,
            overlay,
            "Trigger Distance",
            "How close or far the player must be for this Condition to match (Close, Medium, or Far Range)."
        );
    }

    public static void AttachActionTooltips(BossGraphBlockRefs refs, BossBuilderTooltipOverlay overlay)
    {
        if (refs == null || overlay == null)
        {
            return;
        }

        if (refs.InputPin != null)
        {
            BossBuilderTooltipTarget.Attach(
                refs.InputPin.gameObject,
                overlay,
                "IF Pin",
                "Connect a Condition block's THEN pin here so the boss knows when to use this attack."
            );
        }

        if (refs.OutputPin != null)
        {
            BossBuilderTooltipTarget.Attach(
                refs.OutputPin.gameObject,
                overlay,
                "WITH Pin",
                "Optional: connect this pin to a Modifier block's ATTACK pin to give this attack a special twist."
            );
        }

        AttachFieldContainer(
            refs.CommandDropdown,
            overlay,
            "Boss Attack",
            "The move the boss performs when this rule triggers. Only stats that actually affect this attack are shown."
        );

        AttachFieldContainer(
            refs.WindupDropdown,
            overlay,
            "Wind-Up",
            "Warning time before the attack lands. Faster wind-ups give less time to react and cost much more Threat."
        );

        AttachFieldContainer(
            refs.DamageDropdown,
            overlay,
            "Damage",
            "Health lost by the player if hit by this attack. Heavier damage costs sharply more Threat."
        );

        refs.SizeTooltipTarget = AttachFieldContainer(
            refs.RadiusDropdown,
            overlay,
            "Blast Size",
            "How wide the attack area reaches around the boss."
        );

        AttachFieldContainer(
            refs.CooldownDropdown,
            overlay,
            "Cooldown",
            "Wait time before the boss can pick this exact attack again. Shorter cooldowns cost more Threat."
        );

        if (refs.ThreatRowObject != null)
        {
            UnityEngine.UI.Image rowBg = refs.ThreatRowObject.GetComponent<UnityEngine.UI.Image>();
            if (rowBg != null)
            {
                rowBg.raycastTarget = true;
            }
            BossBuilderTooltipTarget.Attach(
                refs.ThreatRowObject,
                overlay,
                "Rule Threat Cost",
                "How many Threat points this rule spends from your phase budget. Maxed stats climb steeply in cost."
            );
        }
    }

    public static void AttachModifierTooltips(BossGraphBlockRefs refs, BossBuilderTooltipOverlay overlay)
    {
        if (refs == null || overlay == null)
        {
            return;
        }

        if (refs.InputPin != null)
        {
            BossBuilderTooltipTarget.Attach(
                refs.InputPin.gameObject,
                overlay,
                "ATTACK Pin",
                "Connect an Action block's WITH pin here to unlock special effects for that attack."
            );
        }

        AttachFieldContainer(
            refs.ModifierDropdown,
            overlay,
            "Special Effect",
            "Modifies how the connected attack behaves. Choices update automatically for the linked Boss Attack."
        );

        AttachFieldContainer(
            refs.BurstShot2Dropdown,
            overlay,
            "Shot 2 Delay",
            "Pause before the second Focus Lens burst beam fires. Delayed shots can catch early dodge rolls."
        );

        AttachFieldContainer(
            refs.BurstShot3Dropdown,
            overlay,
            "Shot 3 Delay",
            "Pause before the third Focus Lens beam fires, or choose Two Shots to fire only twice."
        );
    }

    private static void AttachPair(
        GameObject labelObject,
        UnityEngine.UI.Dropdown dropdown,
        BossBuilderTooltipOverlay overlay,
        string title,
        string body)
    {
        if (labelObject != null)
        {
            UnityEngine.UI.Text text = labelObject.GetComponent<UnityEngine.UI.Text>();
            if (text != null)
            {
                text.raycastTarget = true;
            }
            BossBuilderTooltipTarget.Attach(labelObject, overlay, title, body);
        }

        if (dropdown != null)
        {
            BossBuilderTooltipTarget.Attach(dropdown.gameObject, overlay, title, body);
        }
    }

    private static BossBuilderTooltipTarget AttachFieldContainer(
        UnityEngine.UI.Dropdown dropdown,
        BossBuilderTooltipOverlay overlay,
        string title,
        string body)
    {
        if (dropdown == null || dropdown.transform.parent == null)
        {
            return null;
        }

        GameObject container = dropdown.transform.parent.gameObject;
        Transform labelTransform = container.transform.Find("FieldLabel");
        if (labelTransform != null)
        {
            UnityEngine.UI.Text labelText = labelTransform.GetComponent<UnityEngine.UI.Text>();
            if (labelText != null)
            {
                labelText.raycastTarget = true;
            }
        }

        return BossBuilderTooltipTarget.Attach(container, overlay, title, body);
    }
}
