using UnityEngine;

public class WardenCombatDebugPanel
{
    private const float PanelWidth = 286f;
    private const float PanelMargin = 12f;
    private const float PanelTopOffset = 132f;
    private const float PanelHeight = 462f;

    private readonly string[] _attackLabels;
    private readonly BossCommandType[] _attackCommands;
    private float _nextMirrorSideSign = 1f;

    public WardenCombatDebugPanel()
    {
        _attackLabels = new string[]
        {
            "Reflected Laser",
            "Javelin Throw",
            "Shard Assault",
            "Spear Rush",
            "Twin Blade Cross",
            "Cavalry Charge",
            "Ascension",
            "Final Measure"
        };

        _attackCommands = new BossCommandType[]
        {
            BossCommandType.WardenReflectedLaser,
            BossCommandType.WardenJavelinThrow,
            BossCommandType.WardenShardAssault,
            BossCommandType.WardenSpearRush,
            BossCommandType.WardenTwinSwordCross,
            BossCommandType.WardenCavalryCharge,
            BossCommandType.WardenAscension,
            BossCommandType.WardenFinalMeasure
        };
    }

    public void Draw(
        WardenVisualController controller,
        BossBrain brain,
        WardenCombatController combat,
        Resources bossResources)
    {
        if (controller == null || brain == null)
        {
            return;
        }

        Rect panelRect = new Rect(PanelMargin, PanelTopOffset, PanelWidth, PanelHeight);
        GUILayout.BeginArea(panelRect, GUI.skin.box);
        GUILayout.Label("Warden Combat Debug (Hold Alt)");

        DrawStatus(brain, combat, bossResources);
        DrawAiControls(brain);
        DrawMirrorControls(controller, brain, combat);
        DrawAttackButtons(brain);
        DrawFightStateControls(brain, combat, bossResources);

        GUILayout.EndArea();
    }

    private void DrawStatus(BossBrain brain, WardenCombatController combat, Resources bossResources)
    {
        string hpText = "N/A";
        string poiseText = "N/A";

        if (bossResources != null)
        {
            float hpPct = 0f;
            if (bossResources.MaxHealth > 0.001f)
            {
                hpPct = (bossResources.CurrentHealth / bossResources.MaxHealth) * 100f;
            }

            hpText = bossResources.CurrentHealth.ToString("0") + "/" + bossResources.MaxHealth.ToString("0")
                + " (" + hpPct.ToString("0") + "%)";
            poiseText = bossResources.CurrentPoise.ToString("0") + "/" + bossResources.MaxPoise.ToString("0");
        }

        string phaseText = "P1";
        if (brain.IsPhase2 == true)
        {
            phaseText = "P2 ENRAGED";
        }
        else if (combat != null && combat.IsPhase2 == true)
        {
            phaseText = "P2 ENRAGED";
        }

        string staggerText = "";
        if (brain.IsStaggered == true)
        {
            staggerText = " | STAGGERED";
        }
        else if (combat != null && combat.IsStaggered == true)
        {
            staggerText = " | STAGGERED";
        }

        string commandText = "Idle";
        if (brain.IsExecutingCommand == true && string.IsNullOrEmpty(brain.ActiveCommandName) == false)
        {
            commandText = brain.ActiveCommandName;
        }
        else if (brain.RemainingNeutralLockout > 0.01f)
        {
            commandText = "Neutral (" + brain.RemainingNeutralLockout.ToString("0.0") + "s)";
        }

        int mirrorCount = 0;
        if (combat != null && combat.MirrorManager != null)
        {
            mirrorCount = combat.MirrorManager.ActiveCombatMirrorCount;
        }

        GUILayout.Label("HP: " + hpText);
        GUILayout.Label("Poise: " + poiseText + " | Phase: " + phaseText + staggerText);
        GUILayout.Label("Command: " + commandText);
        GUILayout.Label("Active Mirrors: " + mirrorCount.ToString());
    }

    private void DrawAiControls(BossBrain brain)
    {
        string aiLabel = "AI Auto-Fight: OFF";
        if (brain.IsAiAutoEvaluationEnabled == true)
        {
            aiLabel = "AI Auto-Fight: ON";
        }

        if (GUILayout.Button(aiLabel) == true)
        {
            bool nextEnabled = brain.IsAiAutoEvaluationEnabled == false;
            brain.SetAiAutoEvaluationEnabled(nextEnabled);
        }

        if (GUILayout.Button("Stop Attack & Clear") == true)
        {
            brain.ClearActiveAttackAndHazards();
        }
    }

    private void DrawMirrorControls(
        WardenVisualController controller,
        BossBrain brain,
        WardenCombatController combat)
    {
        GUILayout.Label("--- Mirrors ---");
        GUILayout.BeginHorizontal();

        if (GUILayout.Button("Spawn Test Mirror") == true)
        {
            SpawnTestMirror(controller, brain, combat);
        }

        if (GUILayout.Button("Shatter Mirrors") == true)
        {
            if (combat != null && combat.MirrorManager != null)
            {
                combat.MirrorManager.ShatterAllCombatMirrors();
            }
        }

        GUILayout.EndHorizontal();
    }

    private void DrawAttackButtons(BossBrain brain)
    {
        GUILayout.Label("--- Trigger Warden Attack ---");

        int index = 0;
        while (index < _attackCommands.Length)
        {
            GUILayout.BeginHorizontal();

            if (GUILayout.Button(_attackLabels[index]) == true)
            {
                brain.TriggerManualAttack(_attackCommands[index]);
            }

            int secondIndex = index + 1;
            if (secondIndex < _attackCommands.Length)
            {
                if (GUILayout.Button(_attackLabels[secondIndex]) == true)
                {
                    brain.TriggerManualAttack(_attackCommands[secondIndex]);
                }
            }

            GUILayout.EndHorizontal();
            index = index + 2;
        }
    }

    private void DrawFightStateControls(BossBrain brain, WardenCombatController combat, Resources bossResources)
    {
        GUILayout.Label("--- Fight State ---");
        GUILayout.BeginHorizontal();

        if (GUILayout.Button("Trigger Enrage (50%)") == true)
        {
            TriggerEnragePreview(combat, bossResources);
        }

        if (GUILayout.Button("Reset Fight") == true)
        {
            ResetFight(brain, bossResources);
        }

        GUILayout.EndHorizontal();
    }

    private void SpawnTestMirror(
        WardenVisualController controller,
        BossBrain brain,
        WardenCombatController combat)
    {
        if (combat == null)
        {
            return;
        }

        combat.EnsureInitialized();
        if (combat.MirrorManager == null)
        {
            return;
        }

        Vector3 bossPos = controller.transform.position;
        Vector3 playerPos = bossPos + (controller.transform.forward * 8f);
        BossContext context = brain.ActiveContext;
        if (context != null && context.PlayerTransform != null)
        {
            playerPos = context.PlayerTransform.position;
        }

        combat.MirrorManager.SpawnMirrorNearFlank(bossPos, playerPos, _nextMirrorSideSign);
        _nextMirrorSideSign = -_nextMirrorSideSign;
    }

    private void TriggerEnragePreview(WardenCombatController combat, Resources bossResources)
    {
        if (bossResources != null && bossResources.IsDead() == false)
        {
            float targetHp = bossResources.MaxHealth * 0.49f;
            if (bossResources.CurrentHealth > targetHp)
            {
                bool wasInvulnerable = bossResources.IsInvulnerable;
                bossResources.IsInvulnerable = false;
                bossResources.TakeDamage(bossResources.CurrentHealth - targetHp);
                bossResources.IsInvulnerable = wasInvulnerable;
                return;
            }
        }

        if (combat != null)
        {
            combat.SetPhase2(true);
        }
    }

    private void ResetFight(BossBrain brain, Resources bossResources)
    {
        brain.StopAndReset();

        if (bossResources != null)
        {
            bossResources.ResetResources();
        }

        brain.StartEncounter();
    }
}
