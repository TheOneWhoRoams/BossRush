using System.Collections.Generic;
using UnityEngine;

public class BossDebugOverlay
{
    private const float PanelWidth = 264f;
    private const float PanelMargin = 14f;
    private const float BasePanelHeight = 324f;
    private const float AttackRowHeight = 26f;
    private const int MaxModifierSlotIndex = 3;

    private readonly string[] _attackLabels;
    private readonly BossCommandType[] _attackTypes;
    private readonly BossAttackModifierCatalog _modifierCatalog;
    private readonly string[] _modSlotLabels;
    private int _selectedModifierSlot = 0;

    public BossDebugOverlay()
    {
        BossRulePresets presets = new BossRulePresets();
        _modifierCatalog = presets.ModifierCatalog;
        List<string> labels = presets.CommandLabels;

        int count = 0;
        if (labels != null)
        {
            count = labels.Count;
        }

        _attackLabels = new string[count];
        _attackTypes = new BossCommandType[count];

        for (int i = 0; i < count; i++)
        {
            _attackLabels[i] = FormatShortButtonLabel(labels[i]);
            _attackTypes[i] = (BossCommandType)i;
        }

        _modSlotLabels = new string[]
        {
            "Test Mod Slot: Base (0)",
            "Test Mod Slot: Variant #1",
            "Test Mod Slot: Variant #2",
            "Test Mod Slot: Variant #3"
        };
    }

    public void Draw(BossTreeVisualController visuals, BossBrain brain, Transform playerTransform)
    {
        if (visuals == null)
        {
            return;
        }

        int attackRows = (_attackLabels.Length + 1) / 2;
        float panelHeight = BasePanelHeight + (attackRows * AttackRowHeight);
        Rect panelRect = new Rect(Screen.width - PanelWidth - PanelMargin, PanelMargin, PanelWidth, panelHeight);

        GUILayout.BeginArea(panelRect, GUI.skin.box);
        GUILayout.Label("Boss Debug (Hold Alt for Cursor)");

        DrawStatusLines(visuals, brain);
        DrawAiControlButtons(brain);
        DrawAttackTriggerGrid(brain);
        DrawVisualPreviewButtons(visuals, playerTransform);

        GUILayout.EndArea();
    }

    private void DrawStatusLines(BossTreeVisualController visuals, BossBrain brain)
    {
        string aiStateLabel = "N/A";
        string activeAttackLabel = "Idle";
        string punishLabel = "Off";
        string paceLabel = "Normal";

        if (brain != null)
        {
            if (brain.IsAiAutoEvaluationEnabled == true)
            {
                aiStateLabel = "ON";
            }
            else
            {
                aiStateLabel = "OFF";
            }

            if (brain.IsExecutingCommand == true && string.IsNullOrEmpty(brain.ActiveCommandName) == false)
            {
                activeAttackLabel = brain.ActiveCommandName;
            }
            else if (brain.RemainingNeutralLockout > 0.01f)
            {
                activeAttackLabel = "Neutral (" + brain.RemainingNeutralLockout.ToString("0.0") + "s)";
            }

            punishLabel = GetHealPunishLabel(brain.ActiveHealPunishMode);
            paceLabel = GetPaceLabel(brain.ActivePaceMode);
        }

        string coreLabel = "SHIELDED";
        if (visuals.IsCoreExposed == true)
        {
            coreLabel = "EXPOSED";
        }

        GUILayout.Label("AI: " + aiStateLabel + " | Pace: " + paceLabel);
        GUILayout.Label("HealPunish: " + punishLabel);
        GUILayout.Label("Attack: " + activeAttackLabel);
        GUILayout.Label("Visual: " + visuals.VisualStateName + " | Core: " + coreLabel);
    }

    private void DrawAiControlButtons(BossBrain brain)
    {
        if (brain == null)
        {
            return;
        }

        string toggleLabel = "Disable Boss AI (Manual Mode)";
        if (brain.IsAiAutoEvaluationEnabled == false)
        {
            toggleLabel = "Enable Boss AI (Auto Mode)";
        }

        if (GUILayout.Button(toggleLabel) == true)
        {
            bool nextEnabled = brain.IsAiAutoEvaluationEnabled == false;
            brain.SetAiAutoEvaluationEnabled(nextEnabled);
        }

        if (GUILayout.Button("Stop Attack & Clear Hazards") == true)
        {
            brain.ClearActiveAttackAndHazards();
        }
    }

    private void DrawAttackTriggerGrid(BossBrain brain)
    {
        if (brain == null || _attackLabels.Length == 0)
        {
            return;
        }

        GUILayout.Label("--- Trigger Attack ---");

        string modSlotLabel = _modSlotLabels[0];
        if (_selectedModifierSlot >= 0 && _selectedModifierSlot < _modSlotLabels.Length)
        {
            modSlotLabel = _modSlotLabels[_selectedModifierSlot];
        }

        if (GUILayout.Button(modSlotLabel) == true)
        {
            _selectedModifierSlot = _selectedModifierSlot + 1;
            if (_selectedModifierSlot > MaxModifierSlotIndex)
            {
                _selectedModifierSlot = 0;
            }
        }

        int index = 0;
        while (index < _attackLabels.Length)
        {
            GUILayout.BeginHorizontal();

            if (GUILayout.Button(_attackLabels[index]) == true)
            {
                TriggerWithSelectedModSlot(brain, _attackTypes[index]);
            }

            int secondIndex = index + 1;
            if (secondIndex < _attackLabels.Length)
            {
                if (GUILayout.Button(_attackLabels[secondIndex]) == true)
                {
                    TriggerWithSelectedModSlot(brain, _attackTypes[secondIndex]);
                }
            }

            GUILayout.EndHorizontal();
            index = index + 2;
        }
    }

    private void TriggerWithSelectedModSlot(BossBrain brain, BossCommandType commandType)
    {
        BossAttackModifier chosenModifier = BossAttackModifier.None;

        if (_selectedModifierSlot > 0 && _modifierCatalog != null)
        {
            List<BossAttackModifier> validMods = _modifierCatalog.GetModifiersForCommand(commandType);
            if (_selectedModifierSlot < validMods.Count)
            {
                chosenModifier = validMods[_selectedModifierSlot];
            }
        }

        brain.TriggerManualAttack(commandType, chosenModifier);
    }

    private void DrawVisualPreviewButtons(BossTreeVisualController visuals, Transform playerTransform)
    {
        GUILayout.Label("--- Visual Previews ---");

        if (GUILayout.Button("Trigger Stagger Bounce") == true)
        {
            visuals.TriggerStagger(playerTransform);
        }

        if (GUILayout.Button("Toggle Core Expose") == true)
        {
            visuals.ToggleCoreExposedPreview();
        }

        string p2Label = "Phase 2 Enrage: OFF";
        if (visuals.IsPhase2 == true)
        {
            p2Label = "Phase 2 Enrage: ON";
        }

        if (GUILayout.Button(p2Label) == true)
        {
            if (visuals.IsPhase2 == true)
            {
                visuals.SetPhase2(false);
            }
            else
            {
                visuals.SetPhase2(true);
            }
        }
    }

    private string GetHealPunishLabel(BossHealPunishMode mode)
    {
        if (mode == BossHealPunishMode.PunishInNeutral)
        {
            return "PunishInNeutral";
        }

        if (mode == BossHealPunishMode.Strict)
        {
            return "Strict";
        }

        return "Off";
    }

    private string GetPaceLabel(BossPaceMode mode)
    {
        if (mode == BossPaceMode.Deliberate)
        {
            return "Deliberate";
        }

        if (mode == BossPaceMode.Aggressive)
        {
            return "Aggressive";
        }

        return "Normal";
    }

    private string FormatShortButtonLabel(string rawLabel)
    {
        if (rawLabel == "Vine Lash Combo")
        {
            return "Vine Lash";
        }

        if (rawLabel == "Round-Robin Beams")
        {
            return "Round-Robin";
        }

        return rawLabel;
    }
}
