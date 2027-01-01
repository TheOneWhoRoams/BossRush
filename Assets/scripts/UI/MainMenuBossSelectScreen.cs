using System;
using System.Collections.Generic;
using UnityEngine;

public enum BossSelectMode
{
    Play = 0,
    Create = 1
}

public class MainMenuBossSelectScreen
{
    private const float ColumnWidth = 1040f;
    private const float TitleHeight = 64f;
    private const float SlashWidth = 520f;
    private const float SlashHeight = 26f;
    private const float ScrollViewportMaxHeight = 520f;
    private const float BackButtonWidth = 268f;
    private const float BackButtonHeight = 50f;

    private readonly ProceduralUiFactory _ui;
    private readonly MainMenuBossBannerSprites _sprites;
    private readonly MainMenuBossPreviewCamera _previewCamera;
    private readonly List<MainMenuBossBannerCard> _cards = new List<MainMenuBossBannerCard>();

    private GameObject _rootObject;
    private GameObject _columnObject;
    private UnityEngine.UI.Text _titleText;
    private UnityEngine.UI.Text _subtitleText;
    private UnityEngine.UI.Text _statusText;
    private RectTransform _rosterContentRect;
    private UnityEngine.UI.Button _backButton;
    private BossSelectMode _currentMode = BossSelectMode.Play;

    public bool IsOpen
    {
        get
        {
            if (_rootObject == null) { return false; }
            return _rootObject.activeSelf;
        }
    }

    public BossSelectMode CurrentMode { get { return _currentMode; } }
    public List<MainMenuBossBannerCard> Cards { get { return _cards; } }

    public event Action<BossArchetypeId, BossSelectMode> OnBossSelected;
    public event Action<BossArchetypeId> OnLoadPresetRequested;
    public event Action OnBackClicked;

    public MainMenuBossSelectScreen(
        ProceduralUiFactory ui,
        MainMenuBossBannerSprites sprites,
        MainMenuBossPreviewCamera previewCamera)
    {
        _ui = ui;
        _sprites = sprites;
        _previewCamera = previewCamera;
    }

    public void Build(Transform canvasTransform)
    {
        UiSkinBank skinBank = UiSkinService.GetBank();

        RectTransform overlayRect = _ui.CreatePanel("BossSelectOverlay", canvasTransform, new Color(0.02f, 0.015f, 0.022f, 0.34f), true);
        ProceduralUiFactory.StretchFull(overlayRect);
        _rootObject = overlayRect.gameObject;

        GameObject columnObj = new GameObject("BossSelectColumn");
        _columnObject = columnObj;
        columnObj.transform.SetParent(overlayRect, false);
        RectTransform columnRect = columnObj.AddComponent<RectTransform>();
        columnRect.anchorMin = new Vector2(0.5f, 0.5f);
        columnRect.anchorMax = new Vector2(0.5f, 0.5f);
        columnRect.pivot = new Vector2(0.5f, 0.5f);
        columnRect.anchoredPosition = new Vector2(0f, 6f);
        columnRect.sizeDelta = new Vector2(ColumnWidth, 0f);

        UnityEngine.UI.VerticalLayoutGroup colLayout = columnObj.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
        colLayout.padding = new RectOffset(0, 0, 10, 10);
        colLayout.spacing = 12f;
        colLayout.childAlignment = TextAnchor.UpperCenter;
        colLayout.childControlWidth = true;
        colLayout.childControlHeight = true;
        colLayout.childForceExpandWidth = true;
        colLayout.childForceExpandHeight = false;

        UnityEngine.UI.ContentSizeFitter colFitter = columnObj.AddComponent<UnityEngine.UI.ContentSizeFitter>();
        colFitter.horizontalFit = UnityEngine.UI.ContentSizeFitter.FitMode.Unconstrained;
        colFitter.verticalFit = UnityEngine.UI.ContentSizeFitter.FitMode.PreferredSize;

        BuildHeader(columnRect, skinBank);
        BuildRosterScrollView(columnRect);

        _statusText = _ui.CreateHeightLabel(
            "BossSelectStatusText", "", columnRect, 15, FontStyle.Normal,
            UiSkinService.WarmBoneText, 24f, TextAnchor.MiddleCenter);
        UiSkinService.EnsureTextShadow(_statusText.gameObject, new Color(0f, 0f, 0f, 0.96f), new Vector2(1.5f, -1.5f));

        MenuIrregularButtonSkin backSkin = null;
        if (skinBank != null) { backSkin = skinBank.MenuExitButtonSkin; }

        _backButton = MainMenuShardButtonBuilder.CreateStandaloneShardButton(
            _ui, "BossSelectBackButton", "Back", columnRect,
            BackButtonWidth, BackButtonHeight, 0f, 0f, 19,
            backSkin,
            new Color(0.16f, 0.14f, 0.15f, 1f),
            new Color(0.24f, 0.20f, 0.21f, 1f),
            new Color(0.11f, 0.09f, 0.10f, 1f));
        _backButton.onClick.AddListener(HandleBackPressed);

        if (_previewCamera != null)
        {
            _previewCamera.OnStillPortraitCaptured += HandleStillPortraitCaptured;
        }

        RebuildRosterCards();
        _rootObject.SetActive(false);
    }

    public void Open(BossSelectMode mode)
    {
        if (_rootObject == null) { return; }

        _currentMode = mode;
        UpdateHeaderCopy();
        RefreshAllCardsState();
        SetStatus("");
        _rootObject.SetActive(true);
    }

    public void SetContentVisible(bool visible)
    {
        if (_columnObject != null && _columnObject.activeSelf != visible)
        {
            _columnObject.SetActive(visible);
        }
    }

    public void Close()
    {
        if (_previewCamera != null) { _previewCamera.ClearHover(); }
        if (_rootObject != null && _rootObject.activeSelf == true)
        {
            _rootObject.SetActive(false);
        }
    }

    public void RefreshAllCardsState()
    {
        BossSession session = BossSession.Instance;
        for (int i = 0; i < _cards.Count; i++)
        {
            MainMenuBossBannerCard card = _cards[i];
            if (card == null) { continue; }

            string armedName = "Default";
            bool hasCustom = false;
            if (session != null)
            {
                hasCustom = session.HasArmedCustomPreset(card.ArchetypeId);
                armedName = session.GetArmedPresetDisplayName(card.ArchetypeId);
            }

            card.ApplyModeAndPresetState(_currentMode, armedName, hasCustom);
            card.RefreshPortraitTexture();
        }
    }

    public void SetStatus(string message)
    {
        if (_statusText != null && _statusText.text != message)
        {
            _statusText.text = message;
        }
    }

    public void Dispose()
    {
        if (_previewCamera != null)
        {
            _previewCamera.OnStillPortraitCaptured -= HandleStillPortraitCaptured;
        }

        ClearCards();
    }

    private void BuildHeader(Transform parent, UiSkinBank skinBank)
    {
        _titleText = _ui.CreateHeightLabel(
            "BossSelectTitle", "SELECT BOSS", parent, 54, FontStyle.Bold,
            UiSkinService.WarmBoneText, TitleHeight, TextAnchor.MiddleCenter);
        UiSkinService.ApplyTitleStyle(_titleText, true);
        UiSkinService.EnsureTextOutline(_titleText.gameObject, new Color(0.03f, 0.012f, 0.014f, 0.98f), 2.6f);
        UiSkinService.EnsureTextShadow(_titleText.gameObject, new Color(0f, 0f, 0f, 0.96f), new Vector2(3f, -3f));

        RectTransform slashSlot = MainMenuShardButtonBuilder.CreateRowSlot("BossSelectSlashSlot", parent, SlashHeight);
        GameObject slashObj = new GameObject("BossSelectSlash");
        slashObj.transform.SetParent(slashSlot, false);
        RectTransform slashRect = slashObj.AddComponent<RectTransform>();
        MainMenuShardButtonBuilder.CenterRect(slashRect, SlashWidth, SlashHeight, 0f);

        UnityEngine.UI.Image slashImg = slashObj.AddComponent<UnityEngine.UI.Image>();
        slashImg.raycastTarget = false;
        if (skinBank != null && skinBank.MenuTitleSlashSprite != null)
        {
            slashImg.sprite = skinBank.MenuTitleSlashSprite;
            slashImg.type = UnityEngine.UI.Image.Type.Simple;
            slashImg.color = Color.white;
        }
        else
        {
            slashImg.sprite = _ui.WhiteSprite;
            slashImg.color = UiSkinService.CrimsonAccent;
            slashRect.sizeDelta = new Vector2(360f, 3f);
        }

        _subtitleText = _ui.CreateHeightLabel(
            "BossSelectSubtitle",
            "Hover a boss to preview. Click to enter the arena, or load a saved preset.",
            parent, 16, FontStyle.Normal, UiSkinService.MutedAshText, 24f, TextAnchor.MiddleCenter);
        UiSkinService.EnsureTextShadow(_subtitleText.gameObject, new Color(0f, 0f, 0f, 0.95f), new Vector2(1.5f, -1.5f));
    }

    private void BuildRosterScrollView(Transform parent)
    {
        GameObject scrollObj = new GameObject("BossRosterScrollView");
        scrollObj.transform.SetParent(parent, false);
        scrollObj.AddComponent<RectTransform>();

        List<BossArchetypeDefinition> defs = BossArchetypeCatalog.GetAll();
        float estimatedContentHeight = (defs.Count * 164f) + 20f;
        float viewportHeight = Mathf.Min(ScrollViewportMaxHeight, Mathf.Max(200f, estimatedContentHeight));

        UnityEngine.UI.LayoutElement scrollElem = scrollObj.AddComponent<UnityEngine.UI.LayoutElement>();
        scrollElem.preferredHeight = viewportHeight;
        scrollElem.minHeight = viewportHeight;

        UnityEngine.UI.ScrollRect scrollRect = scrollObj.AddComponent<UnityEngine.UI.ScrollRect>();
        scrollRect.horizontal = false;
        scrollRect.vertical = true;
        scrollRect.movementType = UnityEngine.UI.ScrollRect.MovementType.Clamped;
        scrollRect.scrollSensitivity = 32f;

        GameObject viewportObj = new GameObject("Viewport");
        viewportObj.transform.SetParent(scrollObj.transform, false);
        RectTransform viewportRect = viewportObj.AddComponent<RectTransform>();
        ProceduralUiFactory.StretchFull(viewportRect);
        UnityEngine.UI.Image vpImg = viewportObj.AddComponent<UnityEngine.UI.Image>();
        vpImg.sprite = _ui.WhiteSprite;
        vpImg.color = new Color(0f, 0f, 0f, 0.001f);
        vpImg.raycastTarget = true;
        viewportObj.AddComponent<UnityEngine.UI.RectMask2D>();

        GameObject contentObj = new GameObject("Content");
        contentObj.transform.SetParent(viewportRect, false);
        _rosterContentRect = contentObj.AddComponent<RectTransform>();
        _rosterContentRect.anchorMin = new Vector2(0f, 1f);
        _rosterContentRect.anchorMax = new Vector2(1f, 1f);
        _rosterContentRect.pivot = new Vector2(0.5f, 1f);
        _rosterContentRect.anchoredPosition = Vector2.zero;
        _rosterContentRect.sizeDelta = Vector2.zero;

        UnityEngine.UI.VerticalLayoutGroup contentLayout = contentObj.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
        contentLayout.padding = new RectOffset(8, 8, 8, 8);
        contentLayout.spacing = 16f;
        contentLayout.childAlignment = TextAnchor.UpperCenter;
        contentLayout.childControlWidth = true;
        contentLayout.childControlHeight = true;
        contentLayout.childForceExpandWidth = true;
        contentLayout.childForceExpandHeight = false;

        UnityEngine.UI.ContentSizeFitter contentFitter = contentObj.AddComponent<UnityEngine.UI.ContentSizeFitter>();
        contentFitter.horizontalFit = UnityEngine.UI.ContentSizeFitter.FitMode.Unconstrained;
        contentFitter.verticalFit = UnityEngine.UI.ContentSizeFitter.FitMode.PreferredSize;

        scrollRect.viewport = viewportRect;
        scrollRect.content = _rosterContentRect;
    }

    private void RebuildRosterCards()
    {
        ClearCards();
        if (_rosterContentRect == null) { return; }

        List<BossArchetypeDefinition> defs = BossArchetypeCatalog.GetAll();
        for (int i = 0; i < defs.Count; i++)
        {
            BossArchetypeDefinition def = defs[i];
            if (def == null) { continue; }

            GameObject cardObj = new GameObject("BossRow_" + def.Id.ToString());
            cardObj.transform.SetParent(_rosterContentRect, false);

            MainMenuBossBannerCard card = cardObj.AddComponent<MainMenuBossBannerCard>();
            card.Initialize(def, _ui, _sprites, _previewCamera);
            card.OnBossClicked += HandleCardBossClicked;
            card.OnLoadPresetClicked += HandleCardLoadPresetClicked;
            _cards.Add(card);
        }
    }

    private void ClearCards()
    {
        for (int i = 0; i < _cards.Count; i++)
        {
            MainMenuBossBannerCard card = _cards[i];
            if (card != null)
            {
                card.OnBossClicked -= HandleCardBossClicked;
                card.OnLoadPresetClicked -= HandleCardLoadPresetClicked;
                UnityEngine.Object.Destroy(card.gameObject);
            }
        }
        _cards.Clear();
    }

    private void UpdateHeaderCopy()
    {
        if (_currentMode == BossSelectMode.Create)
        {
            if (_titleText != null) { _titleText.text = "CREATE BOSS"; }
            if (_subtitleText != null) { _subtitleText.text = "Choose a boss to design a custom moveset in the Boss Builder."; }
            return;
        }

        if (_titleText != null) { _titleText.text = "SELECT BOSS"; }
        if (_subtitleText != null) { _subtitleText.text = "Hover a boss to preview. Click to enter the arena, or load a saved preset."; }
    }

    private void HandleStillPortraitCaptured(BossArchetypeId capturedArchetype)
    {
        for (int i = 0; i < _cards.Count; i++)
        {
            if (_cards[i] != null && _cards[i].ArchetypeId == capturedArchetype)
            {
                _cards[i].RefreshPortraitTexture();
            }
        }
    }

    private void HandleCardBossClicked(BossArchetypeId archetype)
    {
        if (OnBossSelected != null) { OnBossSelected.Invoke(archetype, _currentMode); }
    }

    private void HandleCardLoadPresetClicked(BossArchetypeId archetype)
    {
        if (OnLoadPresetRequested != null) { OnLoadPresetRequested.Invoke(archetype); }
    }

    private void HandleBackPressed()
    {
        if (OnBackClicked != null) { OnBackClicked.Invoke(); }
    }
}
