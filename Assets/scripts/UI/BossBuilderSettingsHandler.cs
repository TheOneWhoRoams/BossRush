using System;
using System.IO;
using UnityEngine;

public class BossBuilderSettingsHandler
{
    private const float GridTilePixelSize = 128f;

    private readonly BossRulePresets _presets;
    private readonly BossBlueprintStorage _storage;
    private readonly BossBuilderLayout _layout;
    private readonly BossBuilderGraphSession _session;
    private readonly Action _applySplitModeCallback;
    private readonly Action<string> _setStatusCallback;

    private string _cachedBaseThreatText = "";
    private Color _cachedBaseThreatColor;
    private string _cachedEnrageThreatText = "";
    private Color _cachedEnrageThreatColor;
    private Vector2 _lastBaseGridSize;
    private Vector2 _lastEnrageGridSize;
    private string _cleanBlueprintSnapshotJson = "";

    public BossBuilderSettingsHandler(
        BossRulePresets presets,
        BossBlueprintStorage storage,
        BossBuilderLayout layout,
        BossBuilderGraphSession session,
        Action applySplitModeCallback,
        Action<string> setStatusCallback)
    {
        _presets = presets;
        _storage = storage;
        _layout = layout;
        _session = session;
        _applySplitModeCallback = applySplitModeCallback;
        _setStatusCallback = setStatusCallback;
    }

    public static BossBlueprintData CreateEmptyBlueprint(BossRulePresets presets, string defaultBlueprintName)
    {
        BossBlueprintData data = new BossBlueprintData();
        data.blueprintName = defaultBlueprintName;
        if (presets != null) { data.bossArchetype = presets.ActiveArchetype; }
        data.enrageHealthRatio = 0.5f;
        data.paceMode = BossPaceMode.Normal;
        data.maxThreatBudget = presets.GetBaseThreatBudgetCap(data.enrageHealthRatio, data.paceMode);
        data.maxEnrageThreatBudget = presets.GetEnrageThreatBudgetCap(data.enrageHealthRatio, data.paceMode);
        return data;
    }

    public static string FormatCount(int count, string singular, string plural)
    {
        if (count == 1) { return "1 " + singular; }
        return count.ToString() + " " + plural;
    }

    public void InvalidateGridTilingCache()
    {
        _lastBaseGridSize = Vector2.zero;
        _lastEnrageGridSize = Vector2.zero;
    }

    public void UpdateGridTiling()
    {
        if (_layout == null) { return; }
        UpdateSingleGridTiling(_layout.BaseGridRawImage, _layout.BaseWorkspaceRect, ref _lastBaseGridSize);
        UpdateSingleGridTiling(_layout.EnrageGridRawImage, _layout.EnrageWorkspaceRect, ref _lastEnrageGridSize);
    }

    public void LoadPendingBlueprintIfAny()
    {
        BossSession session = BossSession.Instance;
        BossBlueprintData pending = null;
        if (session != null) { pending = session.ConsumePendingEditBlueprint(); }

        if (pending == null)
        {
            BossArchetypeId selectedArchetype = BossArchetypeId.CorruptedTree;
            if (session != null) { selectedArchetype = session.SelectedArchetype; }
            _presets.SetActiveArchetype(selectedArchetype);

            if (GameSettingsService.GetCreateStartsWithDefaultMoveset() == true)
            {
                string starterName = "My Boss";
                if (_session.WorkingBlueprint != null && string.IsNullOrWhiteSpace(_session.WorkingBlueprint.blueprintName) == false)
                {
                    starterName = _session.WorkingBlueprint.blueprintName;
                }

                BossBlueprintData starter = BossDefaultBlueprintFactory.CreateDefaultForArchetype(selectedArchetype);
                starter.blueprintName = starterName;
                _session.WorkingBlueprint = starter;
                if (_layout.NameInputField != null) { _layout.NameInputField.text = starter.blueprintName; }

                SyncToolbarDropdownsFromBlueprint();
                _session.NextBlockNumber = BossGraphCompiler.EnsureGraphPopulated(starter, _presets);
                _session.RebuildAllBlockViewsFromBlueprint();
                SetStatus("Loaded default moveset as a starting template (change in Settings).");
                return;
            }

            if (_session.WorkingBlueprint != null) { _session.WorkingBlueprint.bossArchetype = selectedArchetype; }
            SyncToolbarDropdownsFromBlueprint();
            SetStatus("Right-click anywhere on the workspace (or click '+ Insert Block') to insert Condition, Action, and Modifier blocks.");
            return;
        }

        _presets.SetActiveArchetype(pending.bossArchetype);
        _session.WorkingBlueprint = pending;
        if (_layout.NameInputField != null) { _layout.NameInputField.text = pending.blueprintName; }

        SyncToolbarDropdownsFromBlueprint();
        _session.NextBlockNumber = BossGraphCompiler.EnsureGraphPopulated(pending, _presets);
        _session.RebuildAllBlockViewsFromBlueprint();
        SetStatus("Editing " + pending.blueprintName + " (" + FormatCount(pending.graphBlocks.Count, "block", "blocks") + " loaded).");
    }

    public void SyncToolbarDropdownsFromBlueprint()
    {
        BossBlueprintData blueprint = _session.WorkingBlueprint;
        if (_layout == null || blueprint == null) { return; }

        _layout.EnrageThresholdDropdown.SetValueWithoutNotify(_presets.GetEnrageThresholdIndex(blueprint.enrageHealthRatio));
        _layout.EnrageThresholdDropdown.RefreshShownValue();

        _layout.EnrageModifierDropdown.SetValueWithoutNotify((int)blueprint.enrageModifier);
        _layout.EnrageModifierDropdown.RefreshShownValue();
        _layout.EnrageModifierDropdown.interactable = blueprint.enrageHealthRatio > 0.001f;

        _layout.HealPunishDropdown.SetValueWithoutNotify((int)blueprint.healPunishMode);
        _layout.HealPunishDropdown.RefreshShownValue();

        _layout.PaceDropdown.SetValueWithoutNotify(_presets.GetPaceIndex(blueprint.paceMode));
        _layout.PaceDropdown.RefreshShownValue();

        BossArchetypeDefinition archDef = BossArchetypeCatalog.Get(blueprint.bossArchetype);
        if (_layout.ArchetypeBadgeText != null) { _layout.ArchetypeBadgeText.text = archDef.ShortTag; }
        if (_layout.ArchetypeBadgeImage != null)
        {
            _layout.ArchetypeBadgeImage.color = new Color(archDef.AccentColor.r * 0.36f, archDef.AccentColor.g * 0.36f, archDef.AccentColor.b * 0.36f, 0.95f);
        }
    }

    public void SyncBlueprintNameFromInput()
    {
        if (_layout != null && _layout.NameInputField != null && _session.WorkingBlueprint != null)
        {
            _session.WorkingBlueprint.blueprintName = _layout.NameInputField.text;
        }
    }

    public void HandleNameChanged(string newName)
    {
        if (_session.WorkingBlueprint != null) { _session.WorkingBlueprint.blueprintName = newName; }
    }

    public void HandleEnrageThresholdChanged(int selectedIndex)
    {
        _session.WorkingBlueprint.enrageHealthRatio = _presets.GetEnrageThresholdValue(selectedIndex);
        if (_applySplitModeCallback != null) { _applySplitModeCallback.Invoke(); }
        UpdateThreatSummary();
        ReportEnrageStatus();
    }

    public void HandleEnrageModifierChanged(int selectedIndex)
    {
        _session.WorkingBlueprint.enrageModifier = (BossEnrageModifier)selectedIndex;
        UpdateThreatSummary();
        ReportEnrageStatus();
    }

    public void HandleHealPunishChanged(int selectedIndex)
    {
        BossBlueprintData blueprint = _session.WorkingBlueprint;
        blueprint.healPunishMode = (BossHealPunishMode)selectedIndex;
        UpdateThreatSummary();

        int cost = blueprint.healPunishThreatCost;
        if (blueprint.healPunishMode == BossHealPunishMode.Off)
        {
            SetStatus("Healing response set to Ignore (+0 Phase 1 threat): the boss ignores player healing.");
        }
        else if (blueprint.healPunishMode == BossHealPunishMode.PunishInNeutral)
        {
            SetStatus("Healing response set to When Idle (+" + cost.ToString() + " Phase 1 threat): interrupts healing when the boss is idle.");
        }
        else
        {
            SetStatus("Healing response set to Strict (+" + cost.ToString() + " Phase 1 threat): aggressively interrupts player healing.");
        }
    }

    public void HandlePaceChanged(int selectedIndex)
    {
        BossBlueprintData blueprint = _session.WorkingBlueprint;
        blueprint.paceMode = _presets.GetPaceMode(selectedIndex);
        UpdateThreatSummary();

        int delta = _presets.GetPaceBudgetDelta(blueprint.paceMode);
        if (blueprint.paceMode == BossPaceMode.Deliberate)
        {
            SetStatus("Pace set to Slow (+" + delta.ToString() + " threat budget): longer pauses between attacks give more room for stronger rules.");
        }
        else if (blueprint.paceMode == BossPaceMode.Aggressive)
        {
            SetStatus("Pace set to Fast (" + delta.ToString() + " threat budget): shorter pauses between attacks cost threat budget.");
        }
        else
        {
            SetStatus("Pace set to Normal (+0): balanced pauses between attacks.");
        }
    }

    public void UpdateThreatSummary()
    {
        BossBlueprintData blueprint = _session.WorkingBlueprint;
        if (_layout == null || blueprint == null) { return; }

        bool enrageEnabled = blueprint.enrageHealthRatio > 0.001f;
        blueprint.maxThreatBudget = _presets.GetBaseThreatBudgetCap(blueprint.enrageHealthRatio, blueprint.paceMode);
        blueprint.maxEnrageThreatBudget = _presets.GetEnrageThreatBudgetCap(blueprint.enrageHealthRatio, blueprint.paceMode);
        blueprint.enrageThreatCost = _presets.CalculateEnrageThreatCost(blueprint);
        blueprint.healPunishThreatCost = _presets.CalculateHealPunishThreatCost(blueprint);

        int baseThreat = blueprint.CalculateBaseThreatCost();
        int baseCap = blueprint.maxThreatBudget;

        if (_layout.BaseThreatText != null)
        {
            string prefix = "Threat: ";
            if (enrageEnabled == true) { prefix = "Phase 1: "; }
            string baseText = prefix + baseThreat.ToString() + " / " + baseCap.ToString();
            Color baseColor = ResolveMeterColor(baseThreat, baseCap, new Color(0.45f, 0.88f, 0.62f, 1f));

            if (_cachedBaseThreatText != baseText) { _cachedBaseThreatText = baseText; _layout.BaseThreatText.text = baseText; }
            if (_cachedBaseThreatColor != baseColor) { _cachedBaseThreatColor = baseColor; _layout.BaseThreatText.color = baseColor; }
        }

        if (_layout.EnrageThreatText != null && enrageEnabled == true)
        {
            int enrageThreat = blueprint.CalculateEnrageTotalThreatCost();
            int enrageCap = blueprint.maxEnrageThreatBudget;
            string enrageText = "Phase 2: " + enrageThreat.ToString() + " / " + enrageCap.ToString();
            Color enrageColor = ResolveMeterColor(enrageThreat, enrageCap, new Color(0.98f, 0.56f, 0.66f, 1f));

            if (_cachedEnrageThreatText != enrageText) { _cachedEnrageThreatText = enrageText; _layout.EnrageThreatText.text = enrageText; }
            if (_cachedEnrageThreatColor != enrageColor) { _cachedEnrageThreatColor = enrageColor; _layout.EnrageThreatText.color = enrageColor; }
        }
    }

    public void CaptureCleanSnapshot()
    {
        if (_session == null || _session.WorkingBlueprint == null)
        {
            _cleanBlueprintSnapshotJson = "";
            return;
        }

        SyncBlueprintNameFromInput();
        _cleanBlueprintSnapshotJson = JsonUtility.ToJson(_session.WorkingBlueprint);
    }

    public bool HasUnsavedChanges()
    {
        if (_session == null || _session.WorkingBlueprint == null)
        {
            return false;
        }

        SyncBlueprintNameFromInput();
        string currentJson = JsonUtility.ToJson(_session.WorkingBlueprint);
        if (currentJson != _cleanBlueprintSnapshotJson)
        {
            return true;
        }

        return false;
    }

    public bool SaveBlueprint(BossGraphCompileResult compileResult)
    {
        BossBlueprintData blueprint = _session.WorkingBlueprint;
        string savedPath;
        string errorMessage;
        bool saved = _storage.TrySaveToFile(blueprint, out savedPath, out errorMessage);
        if (saved == true)
        {
            UiAudioService.PlaySave();
            string savedFileName = Path.GetFileName(savedPath);
            BossSession session = BossSession.GetOrCreate();
            session.SetActiveBlueprint(blueprint, savedFileName);
            CaptureCleanSnapshot();

            string extra = "";
            if (compileResult.IncompleteBlockCount > 0)
            {
                extra = " (" + FormatCount(compileResult.IncompleteBlockCount, "unlinked block", "unlinked blocks") + " ignored in combat)";
            }
            SetStatus("Saved and loaded " + savedFileName + " with " + FormatCount(blueprint.rules.Count, "active rule", "active rules") + extra + ".");
            return true;
        }

        UiAudioService.PlayError();
        SetStatus("Save failed: " + errorMessage);
        return false;
    }

    public void CopyBlueprintCode()
    {
        BossBlueprintData blueprint = _session.WorkingBlueprint;
        GUIUtility.systemCopyBuffer = _storage.ToJson(blueprint);
        UiAudioService.PlayConfirm();
        SetStatus("Copied boss code (" + FormatCount(blueprint.rules.Count, "active rule", "active rules") + ") to the clipboard.");
    }

    public bool TryMirrorPhase1ToPhase2()
    {
        BossBlueprintData blueprint = _session.WorkingBlueprint;
        if (blueprint == null || blueprint.enrageHealthRatio <= 0.001f)
        {
            UiAudioService.PlayError();
            SetStatus("Choose an Enrage health threshold first to copy Phase 1 blocks into Phase 2.");
            return false;
        }

        int phase1Count = _session.CountBlocksInPhase(BossRulePhase.Always);
        if (phase1Count == 0)
        {
            UiAudioService.PlayError();
            SetStatus("Insert at least one Phase 1 (blue) block before copying to Phase 2.");
            return false;
        }

        _session.MirrorPhase1ToPhase2();
        UiAudioService.PlayConfirm();
        SetStatus("Copied " + FormatCount(phase1Count, "block", "blocks") + " and their links from Phase 1 to Phase 2.");
        return true;
    }

    public bool SaveAndEnterCombat(BossGraphCompileResult compileResult, string combatSceneName)
    {
        if (SaveBlueprint(compileResult) == false)
        {
            return false;
        }

        BossSession activeSession = BossSession.GetOrCreate();
        activeSession.SetTutorialMode(false);

        string targetScene = activeSession.ResolveActiveCombatSceneName();
        if (string.IsNullOrEmpty(targetScene) == true) { targetScene = combatSceneName; }
        if (string.IsNullOrEmpty(targetScene) == false)
        {
            UnityEngine.SceneManagement.SceneManager.LoadScene(targetScene);
        }
        return true;
    }

    private void ReportEnrageStatus()
    {
        BossBlueprintData blueprint = _session.WorkingBlueprint;
        bool enrageEnabled = blueprint.enrageHealthRatio > 0.001f;
        int baseCap = _presets.GetBaseThreatBudgetCap(blueprint.enrageHealthRatio, blueprint.paceMode);
        int enrageCap = _presets.GetEnrageThreatBudgetCap(blueprint.enrageHealthRatio, blueprint.paceMode);

        if (enrageEnabled == false)
        {
            SetStatus("Enrage disabled: single moveset with a threat budget of " + baseCap.ToString() + " (Phase 2 blocks are hidden).");
            return;
        }

        int thresholdPct = Mathf.RoundToInt(blueprint.enrageHealthRatio * 100f);
        SetStatus(
            "Enrage at " + thresholdPct.ToString() + "% health. Budgets: Phase 1 " + baseCap.ToString()
            + ", Phase 2 " + enrageCap.ToString() + " (Bonus: +" + blueprint.enrageThreatCost.ToString() + " Phase 2 threat)."
        );
    }

    private void UpdateSingleGridTiling(UnityEngine.UI.RawImage gridImage, RectTransform paneRect, ref Vector2 cachedSize)
    {
        if (gridImage == null || paneRect == null || paneRect.gameObject.activeInHierarchy == false) { return; }
        Rect rect = paneRect.rect;
        if (rect.width <= 0f || rect.height <= 0f) { return; }
        if (Mathf.Abs(rect.width - cachedSize.x) < 0.5f && Mathf.Abs(rect.height - cachedSize.y) < 0.5f) { return; }

        cachedSize = new Vector2(rect.width, rect.height);
        gridImage.uvRect = new Rect(0f, 0f, rect.width / GridTilePixelSize, rect.height / GridTilePixelSize);
    }

    private Color ResolveMeterColor(int current, int maxBudget, Color healthyColor)
    {
        if (maxBudget > 0 && current > maxBudget) { return new Color(0.98f, 0.35f, 0.32f, 1f); }
        if (maxBudget > 0 && current >= maxBudget * 0.75f) { return new Color(0.98f, 0.75f, 0.25f, 1f); }
        return healthyColor;
    }

    private void SetStatus(string message) { if (_setStatusCallback != null) { _setStatusCallback.Invoke(message); } }
}
