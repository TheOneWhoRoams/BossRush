using UnityEngine;

public class MainMenuCreditsModal
{
    private readonly ProceduralUiFactory _ui;

    private GameObject _rootObject;
    private RectTransform _cardRect;
    private UnityEngine.UI.Button _closeButton;

    public bool IsOpen
    {
        get { return _rootObject != null && _rootObject.activeSelf == true; }
    }

    public RectTransform CardRect
    {
        get { return _cardRect; }
    }

    public UnityEngine.UI.Button CloseButton
    {
        get { return _closeButton; }
    }

    public MainMenuCreditsModal(ProceduralUiFactory ui)
    {
        _ui = ui;
    }

    public void Build(Transform canvasTransform)
    {
        if (canvasTransform == null || _ui == null)
        {
            return;
        }

        RectTransform backdrop = _ui.CreatePanel("CreditsModalBackdrop", canvasTransform, UiSkinService.ModalBackdrop, true);
        ProceduralUiFactory.StretchFull(backdrop);
        _rootObject = backdrop.gameObject;

        _cardRect = _ui.CreatePanel("CreditsCard", backdrop, new Color(0.08f, 0.06f, 0.055f, 0.80f), true);
        _cardRect.anchorMin = new Vector2(0.5f, 0.5f);
        _cardRect.anchorMax = new Vector2(0.5f, 0.5f);
        _cardRect.pivot = new Vector2(0.5f, 0.5f);
        _cardRect.anchoredPosition = Vector2.zero;
        _cardRect.sizeDelta = new Vector2(620f, 0f);

        bool appliedPanel = UiSkinService.ApplySmokedBarkPanel(_cardRect.GetComponent<UnityEngine.UI.Image>(), 1.0f);
        if (appliedPanel == false)
        {
            UnityEngine.UI.Outline outline = _cardRect.gameObject.AddComponent<UnityEngine.UI.Outline>();
            outline.effectColor = new Color(0.45f, 0.25f, 0.20f, 0.72f);
            outline.effectDistance = new Vector2(1.5f, -1.5f);
        }

        UnityEngine.UI.VerticalLayoutGroup cardLayout = _cardRect.gameObject.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
        cardLayout.padding = new RectOffset(30, 30, 24, 24);
        cardLayout.spacing = 10f;
        cardLayout.childAlignment = TextAnchor.UpperCenter;
        cardLayout.childControlWidth = true;
        cardLayout.childControlHeight = true;
        cardLayout.childForceExpandWidth = true;
        cardLayout.childForceExpandHeight = false;

        UnityEngine.UI.ContentSizeFitter fitter = _cardRect.gameObject.AddComponent<UnityEngine.UI.ContentSizeFitter>();
        fitter.horizontalFit = UnityEngine.UI.ContentSizeFitter.FitMode.Unconstrained;
        fitter.verticalFit = UnityEngine.UI.ContentSizeFitter.FitMode.PreferredSize;

        BuildAccentRule(_cardRect, UiSkinService.CrimsonAccent, 3f);

        UnityEngine.UI.Text titleLabel = _ui.CreateHeightLabel(
            "TitleLabel",
            "CREDITS",
            _cardRect,
            24,
            FontStyle.Bold,
            UiSkinService.WarmBoneText,
            36f,
            TextAnchor.MiddleLeft
        );
        UiSkinService.ApplyTitleStyle(titleLabel, false);

        BuildSectionBox(
            _cardRect,
            "CREATED BY",
            UiSkinService.EmberHighlight,
            new string[] { "Eliasz Warzocha" },
            new string[] { "Game Design, Systems Architecture, Combat, Boss Builder & Audio Design" }
        );

        BuildSectionBox(
            _cardRect,
            "MUSIC",
            new Color(0.92f, 0.42f, 0.36f, 1f),
            new string[] { "Marllon Silva (xDeviruchi)" },
            new string[] { "16-Bit Fantasy & Adventure Music Pack  (itch.io)" }
        );

        BuildSectionBox(
            _cardRect,
            "SOUND EFFECTS",
            new Color(0.68f, 0.84f, 0.56f, 1f),
            new string[] { "Atelier Magicae", "TomMusic" },
            new string[] { "Be Not Afraid UI / Unholy SFX  (itch.io)", "Free Fantasy SFX Pack  (itch.io)" }
        );

        BuildSectionBox(
            _cardRect,
            "TYPOGRAPHY (SIL OFL)",
            UiSkinService.EmberHighlight,
            new string[] { "Jason Kottke  |  Stefie Justprince" },
            new string[] { "Silkscreen (Titles)  |  Pixelify Sans (UI Body)" }
        );

        string versionLabel = "BossRush  v" + Application.version + "   |   Built with Unity";
        _ui.CreateHeightLabel(
            "FooterVersionLabel",
            versionLabel,
            _cardRect,
            14,
            FontStyle.Normal,
            UiSkinService.MutedAshText,
            22f,
            TextAnchor.MiddleLeft
        );

        BuildFooterRow(_cardRect);
        _rootObject.SetActive(false);
    }

    public void Open()
    {
        if (_rootObject == null)
        {
            return;
        }

        _rootObject.transform.SetAsLastSibling();
        _rootObject.SetActive(true);
    }

    public void Close()
    {
        if (_rootObject != null)
        {
            _rootObject.SetActive(false);
        }
    }

    public void Dispose()
    {
        if (_closeButton != null)
        {
            _closeButton.onClick.RemoveListener(HandleCloseClicked);
            _closeButton = null;
        }

        if (_rootObject != null)
        {
            Object.Destroy(_rootObject);
            _rootObject = null;
        }
        _cardRect = null;
    }

    private void BuildSectionBox(
        Transform parent,
        string sectionTitle,
        Color titleColor,
        string[] names,
        string[] roles)
    {
        RectTransform boxRect = _ui.CreatePanel("Section_" + sectionTitle, parent, new Color(0.11f, 0.08f, 0.075f, 0.60f), false);

        UnityEngine.UI.VerticalLayoutGroup layout = boxRect.gameObject.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
        layout.padding = new RectOffset(16, 16, 10, 10);
        layout.spacing = 4f;
        layout.childAlignment = TextAnchor.UpperLeft;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;

        _ui.CreateHeightLabel(
            "SectionHeader",
            sectionTitle,
            boxRect,
            13,
            FontStyle.Bold,
            titleColor,
            18f,
            TextAnchor.MiddleLeft
        );

        int count = names.Length;
        for (int i = 0; i < count; i++)
        {
            if (i > 0)
            {
                _ui.CreateVerticalSpacer(boxRect, 4f);
            }

            _ui.CreateHeightLabel(
                "CreditName_" + i.ToString(),
                names[i],
                boxRect,
                16,
                FontStyle.Bold,
                UiSkinService.WarmBoneText,
                22f,
                TextAnchor.MiddleLeft
            );

            if (roles != null && i < roles.Length && string.IsNullOrEmpty(roles[i]) == false)
            {
                UnityEngine.UI.Text roleText = _ui.CreateHeightLabel(
                    "CreditRole_" + i.ToString(),
                    roles[i],
                    boxRect,
                    14,
                    FontStyle.Normal,
                    UiSkinService.MutedAshText,
                    20f,
                    TextAnchor.MiddleLeft
                );
                roleText.horizontalOverflow = HorizontalWrapMode.Wrap;
            }
        }
    }

    private void BuildFooterRow(Transform parent)
    {
        GameObject row = _ui.CreateHorizontalRow("CreditsFooterRow", parent, 44f, 12f, Color.clear);
        _ui.CreateFlexibleHorizontalSpacer("FooterSpacer", row.transform);

        _closeButton = _ui.CreateButton(
            "CreditsCloseButton",
            "Close",
            row.transform,
            148f,
            44f,
            16,
            new Color(0.96f, 0.97f, 1f, 1f),
            new Color(0.74f, 0.22f, 0.20f, 1f),
            new Color(0.86f, 0.28f, 0.26f, 1f),
            new Color(0.56f, 0.15f, 0.14f, 1f),
            true
        );
        _closeButton.onClick.AddListener(HandleCloseClicked);
    }

    private void BuildAccentRule(Transform parent, Color color, float height)
    {
        RectTransform rule = _ui.CreatePanel("TopAccentRule", parent, color, false);
        UnityEngine.UI.LayoutElement element = rule.gameObject.AddComponent<UnityEngine.UI.LayoutElement>();
        element.preferredHeight = height;
        element.minHeight = height;
    }

    private void HandleCloseClicked()
    {
        UiAudioService.PlayClick();
        Close();
    }
}
