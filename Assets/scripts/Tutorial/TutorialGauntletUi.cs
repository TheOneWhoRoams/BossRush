using UnityEngine;

public class TutorialGauntletUi
{
    private const float ReferenceWidth = 1920f;
    private const float ReferenceHeight = 1080f;
    private const float BannerWidth = 820f;
    private const float TopOffsetY = 26f;

    private BlueprintTextures _textures;
    private GameObject _canvasObject;
    private RectTransform _bannerRect;
    private UnityEngine.UI.Image _accentBarImage;
    private UnityEngine.UI.Outline _cardOutline;
    private UnityEngine.UI.Text _stepBadgeText;
    private UnityEngine.UI.Text _titleText;
    private UnityEngine.UI.Text _instructionText;
    private UnityEngine.UI.Text _feedbackText;

    private string _lastFeedbackMessage = "";
    private Color _lastFeedbackColor;
    private bool _lastFeedbackVisible;

    public bool IsBuilt
    {
        get { return _canvasObject != null; }
    }

    public void Build(Transform parent)
    {
        if (_canvasObject != null)
        {
            return;
        }

        Font uiFont = UiSkinService.GetBodyFont();
        _textures = new BlueprintTextures();
        _textures.InitializeWhiteSpriteOnly();

        ProceduralUiFactory ui = new ProceduralUiFactory(uiFont, _textures.WhiteSprite);
        _canvasObject = ui.CreateOverlayCanvas("TutorialGauntletCanvas", parent, ReferenceWidth, ReferenceHeight);

        Canvas canvas = _canvasObject.GetComponent<Canvas>();
        if (canvas != null)
        {
            canvas.sortingOrder = 15;
        }

        UnityEngine.UI.GraphicRaycaster raycaster = _canvasObject.GetComponent<UnityEngine.UI.GraphicRaycaster>();
        if (raycaster != null)
        {
            raycaster.enabled = false;
        }

        _bannerRect = ui.CreatePanel("TutorialBanner", _canvasObject.transform, new Color(0.07f, 0.05f, 0.048f, 0.78f), false);
        _bannerRect.anchorMin = new Vector2(0.5f, 1f);
        _bannerRect.anchorMax = new Vector2(0.5f, 1f);
        _bannerRect.pivot = new Vector2(0.5f, 1f);
        _bannerRect.anchoredPosition = new Vector2(0f, -TopOffsetY);
        _bannerRect.sizeDelta = new Vector2(BannerWidth, 0f);

        bool appliedPanel = UiSkinService.ApplySmokedBarkPanel(_bannerRect.GetComponent<UnityEngine.UI.Image>(), 0.95f);
        if (appliedPanel == false)
        {
            _cardOutline = _bannerRect.gameObject.AddComponent<UnityEngine.UI.Outline>();
            _cardOutline.effectColor = new Color(0.32f, 0.78f, 0.96f, 0.78f);
            _cardOutline.effectDistance = new Vector2(1.5f, -1.5f);
        }
        else
        {
            _cardOutline = null;
        }

        UnityEngine.UI.VerticalLayoutGroup layout = _bannerRect.gameObject.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
        layout.padding = new RectOffset(24, 24, 14, 16);
        layout.spacing = 6f;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;

        UnityEngine.UI.ContentSizeFitter fitter = _bannerRect.gameObject.AddComponent<UnityEngine.UI.ContentSizeFitter>();
        fitter.horizontalFit = UnityEngine.UI.ContentSizeFitter.FitMode.Unconstrained;
        fitter.verticalFit = UnityEngine.UI.ContentSizeFitter.FitMode.PreferredSize;

        RectTransform topRule = ui.CreatePanel("TopAccentRule", _bannerRect, new Color(0.32f, 0.78f, 0.96f, 0.95f), false);
        UnityEngine.UI.LayoutElement ruleElement = topRule.gameObject.AddComponent<UnityEngine.UI.LayoutElement>();
        ruleElement.preferredHeight = 3f;
        ruleElement.minHeight = 3f;
        _accentBarImage = topRule.GetComponent<UnityEngine.UI.Image>();

        GameObject headerRow = ui.CreateHorizontalRow("HeaderRow", _bannerRect, 28f, 12f, Color.clear);
        _stepBadgeText = ui.CreateWidthLabel(
            "StepBadge",
            "STEP 1 / 8",
            headerRow.transform,
            110f,
            14,
            FontStyle.Bold,
            new Color(0.45f, 0.86f, 1.0f, 1f),
            TextAnchor.MiddleLeft
        );

        _titleText = ui.CreateFlexibleLabel(
            "StepTitle",
            "Movement",
            headerRow.transform,
            20,
            FontStyle.Bold,
            UiSkinService.WarmBoneText,
            TextAnchor.MiddleLeft
        );
        UiSkinService.ApplyTitleStyle(_titleText, false);

        _instructionText = ui.CreateHeightLabel(
            "InstructionText",
            "",
            _bannerRect,
            18,
            FontStyle.Normal,
            UiSkinService.WarmBoneText,
            46f,
            TextAnchor.UpperLeft
        );
        _instructionText.horizontalOverflow = HorizontalWrapMode.Wrap;
        _instructionText.verticalOverflow = VerticalWrapMode.Overflow;

        _feedbackText = ui.CreateHeightLabel(
            "FeedbackText",
            "",
            _bannerRect,
            15,
            FontStyle.Bold,
            new Color(0.98f, 0.78f, 0.32f, 1f),
            24f,
            TextAnchor.MiddleLeft
        );
        _feedbackText.gameObject.SetActive(false);
        _lastFeedbackVisible = false;
        _lastFeedbackMessage = "";
    }

    public void SetStep(int stepNumber, int totalSteps, string title, string instruction, Color accentColor)
    {
        if (_stepBadgeText != null)
        {
            string badgeLabel = "TUTORIAL";
            if (stepNumber > 0 && totalSteps > 0)
            {
                badgeLabel = "STEP " + stepNumber.ToString() + " / " + totalSteps.ToString();
            }

            if (_stepBadgeText.text != badgeLabel)
            {
                _stepBadgeText.text = badgeLabel;
            }
            if (_stepBadgeText.color != accentColor)
            {
                _stepBadgeText.color = accentColor;
            }
        }

        if (_titleText != null && _titleText.text != title)
        {
            _titleText.text = title;
        }

        if (_instructionText != null && _instructionText.text != instruction)
        {
            _instructionText.text = instruction;
        }

        if (_accentBarImage != null && _accentBarImage.color != accentColor)
        {
            _accentBarImage.color = accentColor;
        }

        if (_cardOutline != null)
        {
            Color outlineColor = new Color(accentColor.r, accentColor.g, accentColor.b, 0.78f);
            if (_cardOutline.effectColor != outlineColor)
            {
                _cardOutline.effectColor = outlineColor;
            }
        }

        ClearFeedback();
    }

    public void SetFeedback(string message, Color color)
    {
        if (_feedbackText == null)
        {
            return;
        }

        if (string.IsNullOrEmpty(message) == true)
        {
            ClearFeedback();
            return;
        }

        if (_lastFeedbackVisible == true && _lastFeedbackMessage == message && _lastFeedbackColor == color)
        {
            return;
        }

        _lastFeedbackMessage = message;
        _lastFeedbackColor = color;
        _lastFeedbackVisible = true;

        if (_feedbackText.text != message)
        {
            _feedbackText.text = message;
        }
        if (_feedbackText.color != color)
        {
            _feedbackText.color = color;
        }
        if (_feedbackText.gameObject.activeSelf == false)
        {
            _feedbackText.gameObject.SetActive(true);
        }
    }

    public void ClearFeedback()
    {
        if (_feedbackText == null)
        {
            return;
        }

        if (_lastFeedbackVisible == false && _lastFeedbackMessage == "")
        {
            return;
        }

        _lastFeedbackVisible = false;
        _lastFeedbackMessage = "";
        _feedbackText.text = "";
        if (_feedbackText.gameObject.activeSelf == true)
        {
            _feedbackText.gameObject.SetActive(false);
        }
    }

    public void Dispose()
    {
        if (_canvasObject != null)
        {
            Object.Destroy(_canvasObject);
            _canvasObject = null;
        }

        if (_textures != null)
        {
            _textures.Dispose();
            _textures = null;
        }
    }
}
