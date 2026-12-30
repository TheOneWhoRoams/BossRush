using System;
using UnityEngine;

public class BossBuilderUnsavedModal
{
    private GameObject _rootObject;
    private UnityEngine.UI.Text _messageText;
    private UnityEngine.UI.Button _saveAndLeaveButton;
    private UnityEngine.UI.Button _discardButton;
    private UnityEngine.UI.Button _cancelButton;

    private Action _onSaveAndLeave;
    private Action _onDiscard;
    private bool _isOpen;

    public bool IsOpen
    {
        get { return _isOpen; }
    }

    public UnityEngine.UI.Button SaveAndLeaveButton
    {
        get { return _saveAndLeaveButton; }
    }

    public UnityEngine.UI.Button DiscardButton
    {
        get { return _discardButton; }
    }

    public UnityEngine.UI.Button CancelButton
    {
        get { return _cancelButton; }
    }

    public void Build(Transform canvasTransform, ProceduralUiFactory ui, Action onSaveAndLeave, Action onDiscard)
    {
        if (canvasTransform == null || ui == null)
        {
            return;
        }

        _onSaveAndLeave = onSaveAndLeave;
        _onDiscard = onDiscard;

        RectTransform backdrop = ui.CreatePanel("UnsavedChangesBackdrop", canvasTransform, UiSkinService.ModalBackdrop, true);
        ProceduralUiFactory.StretchFull(backdrop);
        _rootObject = backdrop.gameObject;

        RectTransform cardRect = ui.CreatePanel("UnsavedChangesCard", backdrop, new Color(0.08f, 0.06f, 0.055f, 0.82f), true);
        cardRect.anchorMin = new Vector2(0.5f, 0.5f);
        cardRect.anchorMax = new Vector2(0.5f, 0.5f);
        cardRect.pivot = new Vector2(0.5f, 0.5f);
        cardRect.anchoredPosition = Vector2.zero;
        cardRect.sizeDelta = new Vector2(540f, 0f);

        bool appliedPanel = UiSkinService.ApplySmokedBarkPanel(cardRect.GetComponent<UnityEngine.UI.Image>(), 1.0f);
        if (appliedPanel == false)
        {
            UnityEngine.UI.Outline outline = cardRect.gameObject.AddComponent<UnityEngine.UI.Outline>();
            outline.effectColor = new Color(0.96f, 0.72f, 0.24f, 0.75f);
            outline.effectDistance = new Vector2(1.5f, -1.5f);
        }

        UnityEngine.UI.VerticalLayoutGroup cardLayout = cardRect.gameObject.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
        cardLayout.padding = new RectOffset(28, 28, 24, 24);
        cardLayout.spacing = 14f;
        cardLayout.childAlignment = TextAnchor.UpperCenter;
        cardLayout.childControlWidth = true;
        cardLayout.childControlHeight = true;
        cardLayout.childForceExpandWidth = true;
        cardLayout.childForceExpandHeight = false;

        UnityEngine.UI.ContentSizeFitter fitter = cardRect.gameObject.AddComponent<UnityEngine.UI.ContentSizeFitter>();
        fitter.horizontalFit = UnityEngine.UI.ContentSizeFitter.FitMode.Unconstrained;
        fitter.verticalFit = UnityEngine.UI.ContentSizeFitter.FitMode.PreferredSize;

        RectTransform accentBar = ui.CreatePanel("AccentBar", cardRect, UiSkinService.EmberHighlight, false);
        UnityEngine.UI.LayoutElement barElement = accentBar.gameObject.AddComponent<UnityEngine.UI.LayoutElement>();
        barElement.preferredHeight = 3f;
        barElement.minHeight = 3f;

        UnityEngine.UI.Text title = ui.CreateHeightLabel(
            "TitleLabel",
            "UNSAVED CHANGES",
            cardRect,
            20,
            FontStyle.Bold,
            UiSkinService.EmberHighlight,
            32f,
            TextAnchor.MiddleLeft
        );
        UiSkinService.ApplyTitleStyle(title, false);

        _messageText = ui.CreateHeightLabel(
            "MessageLabel",
            "You have unsaved edits in this boss blueprint. Save before leaving for the Main Menu?",
            cardRect,
            15,
            FontStyle.Normal,
            UiSkinService.WarmBoneText,
            40f,
            TextAnchor.MiddleLeft
        );
        _messageText.horizontalOverflow = HorizontalWrapMode.Wrap;
        _messageText.verticalOverflow = VerticalWrapMode.Overflow;

        BuildButtonsRow(cardRect, ui);
        _rootObject.SetActive(false);
        _isOpen = false;
    }

    public void Open(string customMessage)
    {
        if (_rootObject == null)
        {
            return;
        }

        if (_messageText != null && string.IsNullOrEmpty(customMessage) == false)
        {
            _messageText.text = customMessage;
        }

        _rootObject.transform.SetAsLastSibling();
        _rootObject.SetActive(true);
        _isOpen = true;
    }

    public void Close()
    {
        _isOpen = false;
        if (_rootObject != null)
        {
            _rootObject.SetActive(false);
        }
    }

    public void Dispose()
    {
        if (_saveAndLeaveButton != null)
        {
            _saveAndLeaveButton.onClick.RemoveListener(HandleSaveAndLeavePressed);
        }
        if (_discardButton != null)
        {
            _discardButton.onClick.RemoveListener(HandleDiscardPressed);
        }
        if (_cancelButton != null)
        {
            _cancelButton.onClick.RemoveListener(HandleCancelPressed);
        }

        _onSaveAndLeave = null;
        _onDiscard = null;
        _isOpen = false;
    }

    private void BuildButtonsRow(Transform parent, ProceduralUiFactory ui)
    {
        GameObject row = ui.CreateHorizontalRow("ButtonsRow", parent, 44f, 10f, Color.clear);
        UnityEngine.UI.HorizontalLayoutGroup rowLayout = row.GetComponent<UnityEngine.UI.HorizontalLayoutGroup>();
        if (rowLayout != null)
        {
            rowLayout.childForceExpandWidth = true;
        }

        _saveAndLeaveButton = ui.CreateButton(
            "SaveAndLeaveButton",
            "Save & Leave",
            row.transform,
            0f,
            44f,
            15,
            new Color(0.96f, 0.98f, 1f, 1f),
            new Color(0.18f, 0.52f, 0.34f, 1f),
            new Color(0.24f, 0.65f, 0.43f, 1f),
            new Color(0.14f, 0.40f, 0.26f, 1f),
            true
        );
        _saveAndLeaveButton.onClick.AddListener(HandleSaveAndLeavePressed);

        _discardButton = ui.CreateButton(
            "DiscardButton",
            "Discard",
            row.transform,
            0f,
            44f,
            15,
            new Color(0.98f, 0.95f, 0.95f, 1f),
            new Color(0.62f, 0.18f, 0.20f, 1f),
            new Color(0.76f, 0.24f, 0.26f, 1f),
            new Color(0.46f, 0.13f, 0.15f, 1f),
            true
        );
        _discardButton.onClick.AddListener(HandleDiscardPressed);

        _cancelButton = ui.CreateButton(
            "CancelButton",
            "Cancel",
            row.transform,
            0f,
            44f,
            15,
            new Color(0.94f, 0.96f, 1f, 1f),
            new Color(0.18f, 0.22f, 0.30f, 1f),
            new Color(0.26f, 0.31f, 0.42f, 1f),
            new Color(0.13f, 0.16f, 0.22f, 1f),
            true
        );
        _cancelButton.onClick.AddListener(HandleCancelPressed);
    }

    private void HandleSaveAndLeavePressed()
    {
        UiAudioService.PlayConfirm();
        Close();
        if (_onSaveAndLeave != null)
        {
            _onSaveAndLeave.Invoke();
        }
    }

    private void HandleDiscardPressed()
    {
        UiAudioService.PlayError();
        Close();
        if (_onDiscard != null)
        {
            _onDiscard.Invoke();
        }
    }

    private void HandleCancelPressed()
    {
        UiAudioService.PlayClick();
        Close();
    }
}
