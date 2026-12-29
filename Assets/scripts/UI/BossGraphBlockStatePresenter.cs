using System.Collections.Generic;
using UnityEngine;

public class BossGraphBlockStatePresenter
{
    private const float MaxRuleThreatVisual = 55f;

    private static readonly float[] Shot2DelayOptions = new float[] { 0.58f, 0.85f, 1.18f };
    private static readonly float[] Shot3DelayOptions = new float[] { 0.0f, 0.58f, 0.85f, 1.18f };

    private readonly BossGraphBlockData _blockData;
    private readonly BossRulePresets _presets;
    private readonly BossGraphBlockRefs _refs;
    private readonly RectTransform _blockRect;

    private List<BossAttackModifier> _validModifiers = new List<BossAttackModifier>();
    private bool _hasModifierUiState;
    private bool _cachedModifierHasLinked;
    private BossCommandType _cachedModifierCommand;
    private BossAttackModifier _cachedModifierValue;
    private bool _hasActionSpecState;
    private BossCommandType _cachedActionCommand;
    private BossAttackModifier _cachedActionModifier;
    private bool _cachedActionOneShot;
    private float _cachedThreatFillRatio = -1f;

    public List<BossAttackModifier> ValidModifiers
    {
        get { return _validModifiers; }
    }

    public BossGraphBlockStatePresenter(
        BossGraphBlockData blockData,
        BossRulePresets presets,
        BossGraphBlockRefs refs,
        RectTransform blockRect)
    {
        _blockData = blockData;
        _presets = presets;
        _refs = refs;
        _blockRect = blockRect;
    }

    public float[] ResolveBurstDelaysFromDropdowns()
    {
        float d2 = Shot2DelayOptions[Mathf.Clamp(_refs.BurstShot2Dropdown.value, 0, Shot2DelayOptions.Length - 1)];
        float d3 = Shot3DelayOptions[Mathf.Clamp(_refs.BurstShot3Dropdown.value, 0, Shot3DelayOptions.Length - 1)];
        if (d3 <= 0.01f)
        {
            return new float[] { d2 };
        }
        return new float[] { d2, d3 };
    }

    public void ApplyCompiledState(BossGraphBlockVisualState state)
    {
        if (state == null || _blockData == null || _refs == null)
        {
            return;
        }

        UpdateCardOutlineAndStatus(state);

        if (_blockData.blockType == BossGraphBlockType.Action)
        {
            UpdateActionCompiledUi(state);
        }
        else if (_blockData.blockType == BossGraphBlockType.Modifier)
        {
            UpdateModifierCompiledUi(state);
        }
        else
        {
            UpdateConditionCompiledUi(state);
        }
    }

    private void UpdateCardOutlineAndStatus(BossGraphBlockVisualState state)
    {
        bool isEnrage = _blockData.rulePhase == BossRulePhase.EnragedOnly;
        if (_refs.CardOutline != null)
        {
            Color targetOutline = new Color(0.32f, 0.82f, 0.62f, 0.92f);
            if (state.IsActive == false)
            {
                targetOutline = new Color(0.95f, 0.68f, 0.22f, 0.85f);
            }
            else if (_blockData.blockType == BossGraphBlockType.Modifier)
            {
                targetOutline = new Color(0.96f, 0.78f, 0.30f, 0.92f);
            }
            else if (isEnrage == true)
            {
                targetOutline = new Color(0.95f, 0.28f, 0.42f, 0.94f);
            }

            if (_refs.CardOutline.effectColor != targetOutline)
            {
                _refs.CardOutline.effectColor = targetOutline;
            }
        }

        if (_refs.StatusText != null)
        {
            if (_refs.StatusText.text != state.StatusHint)
            {
                _refs.StatusText.text = state.StatusHint;
            }

            Color targetStatusColor = new Color(0.98f, 0.78f, 0.34f, 1f);
            if (state.IsActive == true)
            {
                targetStatusColor = new Color(0.56f, 0.92f, 0.72f, 1f);
            }
            if (_refs.StatusText.color != targetStatusColor)
            {
                _refs.StatusText.color = targetStatusColor;
            }
        }
    }

    private void UpdateConditionCompiledUi(BossGraphBlockVisualState state)
    {
        bool isOnEnrage = _blockData.conditionType == BossConditionType.OnEnrage;
        bool isOnFightStart = _blockData.conditionType == BossConditionType.OnFightStart;
        bool isOneShot = isOnEnrage == true || isOnFightStart == true;

        if (_refs.RangeFieldObject != null)
        {
            bool showRange = isOneShot == false;
            if (_refs.RangeFieldObject.activeSelf != showRange)
            {
                _refs.RangeFieldObject.SetActive(showRange);
            }
        }

        if (_refs.HeaderTitleText != null)
        {
            string title = "IF CONDITION";
            if (isOnEnrage == true)
            {
                title = "ON ENRAGE TRIGGER";
            }
            else if (isOnFightStart == true)
            {
                title = "ON FIGHT START TRIGGER";
            }
            else if (state.IsActive == true && state.PriorityRank > 0)
            {
                title = "IF CONDITION  (Priority " + state.PriorityRank.ToString() + ")";
            }

            if (_refs.HeaderTitleText.text != title)
            {
                _refs.HeaderTitleText.text = title;
            }
        }
    }

    private void UpdateActionCompiledUi(BossGraphBlockVisualState state)
    {
        bool isOneShot = state.IsOnEnrageRule == true || state.IsOnFightStartRule == true;
        UpdateActionFieldApplicability(state.LinkedModifier, isOneShot);

        if (_refs.HeaderTitleText != null)
        {
            string header = "THEN ACTION  (Not Linked)";
            if (state.IsActive == true && state.IsOnEnrageRule == true)
            {
                header = "THEN ACTION  (On Enrage)";
            }
            else if (state.IsActive == true && state.IsOnFightStartRule == true)
            {
                header = "THEN ACTION  (On Fight Start)";
            }
            else if (state.IsActive == true && state.PriorityRank > 0)
            {
                header = "THEN ACTION  (Priority " + state.PriorityRank.ToString() + ")";
            }
            if (_refs.HeaderTitleText.text != header)
            {
                _refs.HeaderTitleText.text = header;
            }
        }

        if (_refs.ThreatLabelText != null)
        {
            string threatText = "Threat: " + state.ThreatCost.ToString();
            if (isOneShot == true)
            {
                threatText = threatText + " (Once)";
            }
            if (_refs.ThreatLabelText.text != threatText)
            {
                _refs.ThreatLabelText.text = threatText;
            }
        }

        float ratio = Mathf.Clamp01(state.ThreatCost / MaxRuleThreatVisual);
        if (_refs.ThreatFillRect != null && Mathf.Abs(ratio - _cachedThreatFillRatio) > 0.001f)
        {
            _cachedThreatFillRatio = ratio;
            _refs.ThreatFillRect.anchorMax = new Vector2(ratio, 1f);
        }

        if (_refs.ThreatFillImage != null)
        {
            Color fillColor = new Color(0.28f, 0.78f, 0.45f, 1f);
            if (state.IsActive == false) { fillColor = new Color(0.50f, 0.54f, 0.62f, 1f); }
            else if (ratio >= 0.72f) { fillColor = new Color(0.88f, 0.28f, 0.25f, 1f); }
            else if (ratio >= 0.45f) { fillColor = new Color(0.92f, 0.68f, 0.22f, 1f); }

            if (_refs.ThreatFillImage.color != fillColor)
            {
                _refs.ThreatFillImage.color = fillColor;
            }
        }

        if (_refs.SentenceText != null)
        {
            string sentence = state.StatusHint;
            Color sentenceColor = new Color(0.98f, 0.78f, 0.34f, 1f);
            if (state.IsActive == true && string.IsNullOrEmpty(state.EnglishSentence) == false)
            {
                sentence = state.EnglishSentence;
                sentenceColor = new Color(0.84f, 0.94f, 1f, 1f);
            }

            if (_refs.SentenceText.text != sentence) { _refs.SentenceText.text = sentence; }
            if (_refs.SentenceText.color != sentenceColor) { _refs.SentenceText.color = sentenceColor; }
        }
    }

    private void UpdateActionFieldApplicability(BossAttackModifier linkedModifier, bool isOneShot)
    {
        if (_hasActionSpecState == true
            && _cachedActionCommand == _blockData.commandType
            && _cachedActionModifier == linkedModifier
            && _cachedActionOneShot == isOneShot)
        {
            return;
        }

        _hasActionSpecState = true;
        _cachedActionCommand = _blockData.commandType;
        _cachedActionModifier = linkedModifier;
        _cachedActionOneShot = isOneShot;

        BossAttackFieldSpec spec = BossAttackTuningSpec.Resolve(_blockData.commandType, linkedModifier, isOneShot);
        BossGraphBlockBodyBuilder.ApplyActionFieldSpec(_refs, _blockData, _presets, _blockRect, spec);
    }

    private void UpdateModifierCompiledUi(BossGraphBlockVisualState state)
    {
        if (_refs.ModifierDropdown == null || _presets == null || _presets.ModifierCatalog == null)
        {
            return;
        }

        bool optionsNeedRebuild = _hasModifierUiState == false
            || _cachedModifierHasLinked != state.HasLinkedCommand
            || (state.HasLinkedCommand == true && _cachedModifierCommand != state.LinkedCommand);

        bool valueChanged = _hasModifierUiState == false || _cachedModifierValue != _blockData.attackModifier;
        if (optionsNeedRebuild == false && valueChanged == false)
        {
            return;
        }

        _hasModifierUiState = true;
        _cachedModifierHasLinked = state.HasLinkedCommand;
        _cachedModifierCommand = state.LinkedCommand;
        _cachedModifierValue = _blockData.attackModifier;

        if (state.HasLinkedCommand == false)
        {
            ApplyUnlinkedModifierUi();
            return;
        }

        BossAttackModifierCatalog catalog = _presets.ModifierCatalog;
        if (optionsNeedRebuild == true)
        {
            _validModifiers = catalog.GetModifiersForCommand(state.LinkedCommand);
            List<string> labels = catalog.GetModifierLabelsForCommand(state.LinkedCommand);
            _refs.ModifierDropdown.ClearOptions();
            _refs.ModifierDropdown.AddOptions(labels);

            if (_refs.ModifierDropdown.template != null)
            {
                float popupH = Mathf.Clamp((labels.Count * 28f) + 6f, 34f, 220f);
                _refs.ModifierDropdown.template.sizeDelta = new Vector2(0f, popupH);
            }
            _refs.ModifierDropdown.interactable = labels.Count > 1;
        }

        int selIdx = 0;
        for (int i = 0; i < _validModifiers.Count; i++)
        {
            if (_validModifiers[i] == _blockData.attackModifier)
            {
                selIdx = i;
                break;
            }
        }

        _refs.ModifierDropdown.SetValueWithoutNotify(selIdx);
        _refs.ModifierDropdown.RefreshShownValue();

        if (_refs.ModifierHintText != null)
        {
            _refs.ModifierHintText.text = catalog.GetShortHint(state.LinkedCommand, _blockData.attackModifier);
            _refs.ModifierHintText.color = new Color(0.98f, 0.88f, 0.56f, 1f);
        }

        bool showBurst = state.LinkedCommand == BossCommandType.FocusLens
            && _blockData.attackModifier == BossAttackModifier.FocusLens_BurstFire;
        if (_refs.BurstRowObject != null)
        {
            if (_refs.BurstRowObject.activeSelf != showBurst)
            {
                _refs.BurstRowObject.SetActive(showBurst);
            }
            if (showBurst == true)
            {
                SyncBurstDropdowns();
            }
        }
    }

    private void ApplyUnlinkedModifierUi()
    {
        _validModifiers.Clear();
        _refs.ModifierDropdown.ClearOptions();
        List<string> waiting = new List<string> { "Link to an Action first" };
        _refs.ModifierDropdown.AddOptions(waiting);
        _refs.ModifierDropdown.SetValueWithoutNotify(0);
        _refs.ModifierDropdown.RefreshShownValue();
        _refs.ModifierDropdown.interactable = false;

        if (_refs.ModifierHintText != null)
        {
            _refs.ModifierHintText.text = "Connect an Action block's WITH pin to pick a special effect.";
            _refs.ModifierHintText.color = new Color(0.98f, 0.78f, 0.34f, 1f);
        }
        if (_refs.BurstRowObject != null && _refs.BurstRowObject.activeSelf == true)
        {
            _refs.BurstRowObject.SetActive(false);
        }
    }

    private void SyncBurstDropdowns()
    {
        float shot2 = 0.58f;
        float shot3 = 1.18f;
        if (_blockData.customBurstDelays != null && _blockData.customBurstDelays.Length >= 1)
        {
            shot2 = _blockData.customBurstDelays[0];
            if (_blockData.customBurstDelays.Length >= 2) { shot3 = _blockData.customBurstDelays[1]; }
            else { shot3 = 0f; }
        }

        _refs.BurstShot2Dropdown.SetValueWithoutNotify(FindNearestIndex(Shot2DelayOptions, shot2));
        _refs.BurstShot2Dropdown.RefreshShownValue();
        _refs.BurstShot3Dropdown.SetValueWithoutNotify(FindNearestIndex(Shot3DelayOptions, shot3));
        _refs.BurstShot3Dropdown.RefreshShownValue();
    }

    private int FindNearestIndex(float[] arr, float val)
    {
        int best = 0;
        float bestDiff = Mathf.Abs(arr[0] - val);
        for (int i = 1; i < arr.Length; i++)
        {
            float d = Mathf.Abs(arr[i] - val);
            if (d < bestDiff)
            {
                bestDiff = d;
                best = i;
            }
        }
        return best;
    }
}
