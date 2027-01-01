using System;
using UnityEngine;
using UnityEngine.EventSystems;

public class BossBannerHoverRelay : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    public event Action<bool> OnHoverChanged;
    public void OnPointerEnter(PointerEventData eventData) { if (OnHoverChanged != null) { OnHoverChanged.Invoke(true); } }
    public void OnPointerExit(PointerEventData eventData) { if (OnHoverChanged != null) { OnHoverChanged.Invoke(false); } }
}

public class MainMenuBossBannerCard : MonoBehaviour
{
    private const float RowHeight = 148f;
    private const float BannerWidth = 580f;
    private const float PresetButtonGap = 16f;
    private const float PresetButtonWidth = 188f;
    private const float PresetButtonHeight = 64f;
    private const float HoverScaleTarget = 1.022f;
    private const float ScaleLerpSpeed = 12f;

    private BossArchetypeDefinition _definition;
    private MainMenuBossBannerSprites _sprites;
    private MainMenuBossPreviewCamera _previewCamera;

    private RectTransform _bannerRect;
    private UnityEngine.UI.Button _bannerButton;
    private UnityEngine.UI.Image _frameImage;
    private UnityEngine.UI.RawImage _portraitImage;
    private UnityEngine.UI.Text _statusBadgeText;
    private UnityEngine.UI.Text _presetSubLabelText;
    private GameObject _presetButtonContainer;
    private UnityEngine.UI.Button _presetButton;
    private BossBannerHoverRelay _hoverRelay;

    private bool _isHovered;
    private bool _isInteractive;
    private BossSelectMode _mode = BossSelectMode.Play;

    public BossArchetypeId ArchetypeId { get { if (_definition == null) { return BossArchetypeId.CorruptedTree; } return _definition.Id; } }
    public RectTransform BannerRect { get { return _bannerRect; } }
    public UnityEngine.UI.Button BannerButton { get { return _bannerButton; } }
    public UnityEngine.UI.Button PresetButton { get { return _presetButton; } }

    public event Action<BossArchetypeId> OnBossClicked;
    public event Action<BossArchetypeId> OnLoadPresetClicked;

    public void Initialize(
        BossArchetypeDefinition definition,
        ProceduralUiFactory ui,
        MainMenuBossBannerSprites sprites,
        MainMenuBossPreviewCamera previewCamera)
    {
        _definition = definition;
        _sprites = sprites;
        _previewCamera = previewCamera;

        RectTransform rowRect = GetComponent<RectTransform>();
        if (rowRect == null) { rowRect = gameObject.AddComponent<RectTransform>(); }

        UnityEngine.UI.LayoutElement rowElement = gameObject.AddComponent<UnityEngine.UI.LayoutElement>();
        rowElement.preferredHeight = RowHeight;
        rowElement.minHeight = RowHeight;

        BuildBannerButton(ui);
        BuildPresetButton(ui);
        RefreshPortraitTexture();
    }

    public void ApplyModeAndPresetState(BossSelectMode mode, string armedPresetName, bool hasCustomPreset)
    {
        _mode = mode;

        if (_definition == null) { return; }

        if (_mode == BossSelectMode.Play) { _isInteractive = _definition.IsPlayable; }
        else { _isInteractive = _definition.IsBuilderEnabled; }
        if (_bannerButton != null) { _bannerButton.interactable = _isInteractive; }

        bool showPresetBtn = _mode == BossSelectMode.Play && _definition.IsPlayable == true;
        if (_presetButtonContainer != null && _presetButtonContainer.activeSelf != showPresetBtn) { _presetButtonContainer.SetActive(showPresetBtn); }
        if (_presetButton != null && _presetButton.gameObject.activeSelf != showPresetBtn) { _presetButton.gameObject.SetActive(showPresetBtn); }

        if (_statusBadgeText != null)
        {
            if (_isInteractive == false)
            {
                _statusBadgeText.text = "IN DEVELOPMENT";
                _statusBadgeText.color = new Color(0.56f, 0.78f, 0.90f, 0.88f);
            }
            else if (_mode == BossSelectMode.Create)
            {
                _statusBadgeText.text = "OPEN IN BOSS BUILDER";
                _statusBadgeText.color = UiSkinService.EmberHighlight;
            }
            else if (hasCustomPreset == true)
            {
                _statusBadgeText.text = "PRESET: " + armedPresetName;
                _statusBadgeText.color = UiSkinService.EmberHighlight;
            }
            else
            {
                _statusBadgeText.text = "PRESET: Default";
                _statusBadgeText.color = UiSkinService.MutedAshText;
            }
        }

        if (_presetSubLabelText != null)
        {
            string shortPreset = armedPresetName;
            if (string.IsNullOrWhiteSpace(shortPreset) == true) { shortPreset = "Default"; }
            if (shortPreset.Length > 18) { shortPreset = shortPreset.Substring(0, 15) + "..."; }
            _presetSubLabelText.text = shortPreset;
            if (hasCustomPreset == true) { _presetSubLabelText.color = UiSkinService.EmberHighlight; }
            else { _presetSubLabelText.color = UiSkinService.MutedAshText; }
        }

        if (_portraitImage != null)
        {
            if (_isInteractive == true) { _portraitImage.color = Color.white; }
            else { _portraitImage.color = new Color(0.72f, 0.78f, 0.86f, 0.88f); }
        }
    }

    public void SetHoverVisualForTest(bool hovered) { HandleBannerHoverChanged(hovered); }

    public void RefreshPortraitTexture()
    {
        if (_portraitImage == null || _definition == null) { return; }
        if (_isHovered == true && _previewCamera != null && _previewCamera.IsLivePreviewActiveFor(_definition.Id) == true)
        {
            _portraitImage.texture = _previewCamera.LiveTexture;
            return;
        }
        if (_previewCamera != null) { _portraitImage.texture = _previewCamera.GetStillPortrait(_definition.Id); }
        else if (_sprites != null) { _portraitImage.texture = _sprites.GetFallbackPortrait(_definition.Id); }
    }

    private void Update()
    {
        if (_bannerRect == null) { return; }

        float targetScale = 1f;
        if (_isHovered == true && _isInteractive == true) { targetScale = HoverScaleTarget; }
        float current = _bannerRect.localScale.x;
        float next = Mathf.Lerp(current, targetScale, Mathf.Clamp01(Time.unscaledDeltaTime * ScaleLerpSpeed));
        if (Mathf.Abs(next - current) > 0.0005f)
        {
            _bannerRect.localScale = new Vector3(next, next, 1f);
        }

        if (_isHovered == true && _definition != null && _previewCamera != null)
        {
            if (_previewCamera.IsLivePreviewActiveFor(_definition.Id) == true && _portraitImage != null && _portraitImage.texture != _previewCamera.LiveTexture)
            {
                _portraitImage.texture = _previewCamera.LiveTexture;
            }
        }
    }

    private void OnDisable()
    {
        if (_isHovered == true)
        {
            _isHovered = false;
            if (_previewCamera != null && _definition != null)
            {
                _previewCamera.SetHoveredBoss(_definition.Id, false);
            }
            ApplyFrameSprite(false);
            RefreshPortraitTexture();
        }
        if (_bannerRect != null) { _bannerRect.localScale = Vector3.one; }
    }

    private void OnDestroy()
    {
        if (_hoverRelay != null) { _hoverRelay.OnHoverChanged -= HandleBannerHoverChanged; }
    }

    private void BuildBannerButton(ProceduralUiFactory ui)
    {
        GameObject bannerObj = new GameObject("BossBanner_" + _definition.Id.ToString());
        bannerObj.transform.SetParent(transform, false);
        _bannerRect = bannerObj.AddComponent<RectTransform>();
        MainMenuShardButtonBuilder.CenterRect(_bannerRect, BannerWidth, RowHeight, 0f);

        // Inner portrait viewport clipped strictly inside the themed border
        GameObject insideObj = new GameObject("InsidePortrait");
        insideObj.transform.SetParent(bannerObj.transform, false);
        RectTransform insideRect = insideObj.AddComponent<RectTransform>();
        insideRect.anchorMin = Vector2.zero;
        insideRect.anchorMax = Vector2.one;
        insideRect.offsetMin = new Vector2(12f, 11f);
        insideRect.offsetMax = new Vector2(-12f, -11f);
        insideObj.AddComponent<UnityEngine.UI.RectMask2D>();

        GameObject portraitObj = new GameObject("PortraitTexture");
        portraitObj.transform.SetParent(insideRect, false);
        RectTransform portraitRect = portraitObj.AddComponent<RectTransform>();
        ProceduralUiFactory.StretchFull(portraitRect);
        _portraitImage = portraitObj.AddComponent<UnityEngine.UI.RawImage>();
        _portraitImage.color = Color.white;
        _portraitImage.raycastTarget = false;

        GameObject scrimObj = new GameObject("LeftTextScrim");
        scrimObj.transform.SetParent(insideRect, false);
        RectTransform scrimRect = scrimObj.AddComponent<RectTransform>();
        ProceduralUiFactory.StretchFull(scrimRect);
        UnityEngine.UI.Image scrimImg = scrimObj.AddComponent<UnityEngine.UI.Image>();
        if (_sprites != null) { scrimImg.sprite = _sprites.LeftScrimSprite; }
        scrimImg.color = Color.white;
        scrimImg.raycastTarget = false;

        // Thematic carved border (bark or angular gem) drawn over the portrait edges
        GameObject frameObj = new GameObject("ThemedBorderFrame");
        frameObj.transform.SetParent(bannerObj.transform, false);
        RectTransform frameRect = frameObj.AddComponent<RectTransform>();
        ProceduralUiFactory.StretchFull(frameRect);
        _frameImage = frameObj.AddComponent<UnityEngine.UI.Image>();
        _frameImage.type = UnityEngine.UI.Image.Type.Simple;
        _frameImage.preserveAspect = false;
        _frameImage.color = Color.white;
        _frameImage.raycastTarget = true;
        ApplyFrameSprite(false);

        _bannerButton = bannerObj.AddComponent<UnityEngine.UI.Button>();
        _bannerButton.targetGraphic = _frameImage;
        _bannerButton.transition = UnityEngine.UI.Selectable.Transition.None;
        _bannerButton.onClick.AddListener(HandleBannerClicked);
        bannerObj.AddComponent<UiButtonHoverSound>();

        _hoverRelay = bannerObj.AddComponent<BossBannerHoverRelay>();
        _hoverRelay.OnHoverChanged += HandleBannerHoverChanged;

        BuildBannerLabels(bannerObj.transform, ui);
    }

    private void BuildBannerLabels(Transform bannerTransform, ProceduralUiFactory ui)
    {
        GameObject textCol = new GameObject("BannerTextColumn");
        textCol.transform.SetParent(bannerTransform, false);
        RectTransform textRect = textCol.AddComponent<RectTransform>();
        textRect.anchorMin = new Vector2(0f, 0f);
        textRect.anchorMax = new Vector2(1f, 1f);
        textRect.offsetMin = new Vector2(28f, 18f);
        textRect.offsetMax = new Vector2(-228f, -18f);

        UnityEngine.UI.VerticalLayoutGroup colLayout = textCol.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
        colLayout.spacing = 4f;
        colLayout.childAlignment = TextAnchor.MiddleLeft;
        colLayout.childControlWidth = true;
        colLayout.childControlHeight = true;
        colLayout.childForceExpandWidth = true;
        colLayout.childForceExpandHeight = false;

        UnityEngine.UI.Text nameText = ui.CreateHeightLabel(
            "BossNameText", _definition.DisplayName, textRect, 23, FontStyle.Bold,
            UiSkinService.WarmBoneText, 32f, TextAnchor.MiddleLeft);
        UiSkinService.ApplyTitleStyle(nameText, true);
        UiSkinService.EnsureTextOutline(nameText.gameObject, new Color(0.02f, 0.01f, 0.015f, 0.96f), 1.8f);
        UiSkinService.EnsureTextShadow(nameText.gameObject, new Color(0f, 0f, 0f, 0.96f), new Vector2(2f, -2f));

        UnityEngine.UI.Text subtitleText = ui.CreateHeightLabel(
            "BossSubtitleText", _definition.Subtitle, textRect, 15, FontStyle.Normal,
            UiSkinService.MutedAshText, 22f, TextAnchor.MiddleLeft);
        UiSkinService.EnsureTextShadow(subtitleText.gameObject, new Color(0f, 0f, 0f, 0.95f), new Vector2(1.4f, -1.4f));

        _statusBadgeText = ui.CreateHeightLabel(
            "BossStatusBadgeText", "PRESET: Default", textRect, 14, FontStyle.Bold,
            UiSkinService.EmberHighlight, 22f, TextAnchor.MiddleLeft);
        UiSkinService.EnsureTextShadow(_statusBadgeText.gameObject, new Color(0f, 0f, 0f, 0.95f), new Vector2(1.4f, -1.4f));
    }

    private void BuildPresetButton(ProceduralUiFactory ui)
    {
        _presetButtonContainer = new GameObject("LoadPresetSlot");
        _presetButtonContainer.transform.SetParent(transform, false);
        RectTransform slotRect = _presetButtonContainer.AddComponent<RectTransform>();
        float presetCenterX = (BannerWidth * 0.5f) + PresetButtonGap + (PresetButtonWidth * 0.5f);
        MainMenuShardButtonBuilder.CenterRect(slotRect, PresetButtonWidth, RowHeight, presetCenterX);

        GameObject btnObj = new GameObject("LoadPresetButton_" + _definition.Id.ToString());
        btnObj.transform.SetParent(_presetButtonContainer.transform, false);
        RectTransform btnRect = btnObj.AddComponent<RectTransform>();
        MainMenuShardButtonBuilder.CenterRect(btnRect, PresetButtonWidth, PresetButtonHeight, 0f);

        UnityEngine.UI.Image btnImg = btnObj.AddComponent<UnityEngine.UI.Image>();
        btnImg.type = UnityEngine.UI.Image.Type.Simple;
        btnImg.preserveAspect = false;
        btnImg.color = Color.white;
        btnImg.raycastTarget = true;

        _presetButton = btnObj.AddComponent<UnityEngine.UI.Button>();
        _presetButton.targetGraphic = btnImg;
        if (_sprites != null && _sprites.PresetButtonNormal != null)
        {
            btnImg.sprite = _sprites.PresetButtonNormal;
            _presetButton.transition = UnityEngine.UI.Selectable.Transition.SpriteSwap;
            UnityEngine.UI.SpriteState state = new UnityEngine.UI.SpriteState();
            state.highlightedSprite = _sprites.PresetButtonHover;
            state.selectedSprite = _sprites.PresetButtonHover;
            state.pressedSprite = _sprites.PresetButtonPressed;
            state.disabledSprite = _sprites.PresetButtonNormal;
            _presetButton.spriteState = state;
        }
        else
        {
            btnImg.sprite = ui.WhiteSprite;
            ProceduralUiFactory.ApplyButtonColors(_presetButton, new Color(0.18f, 0.14f, 0.13f, 1f), new Color(0.28f, 0.21f, 0.19f, 1f), new Color(0.12f, 0.09f, 0.09f, 1f), true);
        }
        btnObj.AddComponent<UiButtonHoverSound>();
        _presetButton.onClick.AddListener(HandleLoadPresetClicked);

        GameObject innerCol = new GameObject("PresetBtnLabels");
        innerCol.transform.SetParent(_presetButton.transform, false);
        RectTransform innerRect = innerCol.AddComponent<RectTransform>();
        innerRect.anchorMin = Vector2.zero;
        innerRect.anchorMax = Vector2.one;
        innerRect.offsetMin = new Vector2(12f, 6f);
        innerRect.offsetMax = new Vector2(-12f, -6f);

        UnityEngine.UI.VerticalLayoutGroup innerLayout = innerCol.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
        innerLayout.spacing = 2f;
        innerLayout.childAlignment = TextAnchor.MiddleCenter;
        innerLayout.childControlWidth = true;
        innerLayout.childControlHeight = true;
        innerLayout.childForceExpandWidth = true;
        innerLayout.childForceExpandHeight = false;

        UnityEngine.UI.Text titleLbl = ui.CreateHeightLabel(
            "PresetActionLabel", "Load Preset", innerRect, 16, FontStyle.Bold,
            UiSkinService.WarmBoneText, 22f, TextAnchor.MiddleCenter);
        UiSkinService.EnsureTextShadow(titleLbl.gameObject, new Color(0f, 0f, 0f, 0.95f), new Vector2(1.4f, -1.4f));

        _presetSubLabelText = ui.CreateHeightLabel(
            "PresetCurrentLabel", "Default", innerRect, 13, FontStyle.Normal,
            UiSkinService.MutedAshText, 18f, TextAnchor.MiddleCenter);
        UiSkinService.EnsureTextShadow(_presetSubLabelText.gameObject, new Color(0f, 0f, 0f, 0.95f), new Vector2(1.2f, -1.2f));
    }

    private void ApplyFrameSprite(bool hovered)
    {
        if (_frameImage == null || _sprites == null || _definition == null) { return; }
        _frameImage.sprite = _sprites.GetFrameSprite(_definition.BannerTheme, hovered);
    }

    private void HandleBannerHoverChanged(bool hovered)
    {
        _isHovered = hovered;
        ApplyFrameSprite(hovered && _isInteractive);

        if (_previewCamera != null && _definition != null)
        {
            _previewCamera.SetHoveredBoss(_definition.Id, hovered && _definition.IsPlayable);
        }

        RefreshPortraitTexture();
    }

    private void HandleBannerClicked()
    {
        if (_isInteractive == false || _definition == null) { return; }
        if (OnBossClicked != null) { OnBossClicked.Invoke(_definition.Id); }
    }

    private void HandleLoadPresetClicked()
    {
        if (_definition == null) { return; }
        if (OnLoadPresetClicked != null) { OnLoadPresetClicked.Invoke(_definition.Id); }
    }
}
