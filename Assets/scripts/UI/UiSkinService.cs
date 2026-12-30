using UnityEngine;

public enum UiButtonSkinVariant
{
    StandardBark = 0,
    PrimaryCrimsonBark = 1,
    MutedBark = 2
}

public static class UiSkinService
{
    private const string BankResourcePath = "DefaultUiSkinBank";

    private static UiSkinBank _cachedBank;
    private static bool _hasLoadedBank;
    private static Font _fallbackFont;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStaticState()
    {
        _cachedBank = null;
        _hasLoadedBank = false;
        _fallbackFont = null;
    }

    public static UiSkinBank GetBank()
    {
        if (_hasLoadedBank == false)
        {
            _cachedBank = UnityEngine.Resources.Load<UiSkinBank>(BankResourcePath);
            _hasLoadedBank = true;
        }

        return _cachedBank;
    }

    public static Font GetTitleFont()
    {
        UiSkinBank bank = GetBank();
        if (bank != null && bank.TitleFont != null)
        {
            return bank.TitleFont;
        }

        return GetBodyBoldFont();
    }

    public static Font GetBodyFont()
    {
        UiSkinBank bank = GetBank();
        if (bank != null && bank.BodyFont != null)
        {
            return bank.BodyFont;
        }

        return GetFallbackFont();
    }

    public static Font GetBodyBoldFont()
    {
        UiSkinBank bank = GetBank();
        if (bank != null && bank.BodyBoldFont != null)
        {
            return bank.BodyBoldFont;
        }

        return GetBodyFont();
    }

    public static Color WarmBoneText
    {
        get
        {
            UiSkinBank bank = GetBank();
            if (bank != null) { return bank.WarmBoneText; }
            return new Color(0.96f, 0.93f, 0.86f, 1f);
        }
    }

    public static Color MutedAshText
    {
        get
        {
            UiSkinBank bank = GetBank();
            if (bank != null) { return bank.MutedAshText; }
            return new Color(0.78f, 0.72f, 0.66f, 1f);
        }
    }

    public static Color CrimsonAccent
    {
        get
        {
            UiSkinBank bank = GetBank();
            if (bank != null) { return bank.CrimsonAccent; }
            return new Color(0.86f, 0.12f, 0.15f, 1f);
        }
    }

    public static Color EmberHighlight
    {
        get
        {
            UiSkinBank bank = GetBank();
            if (bank != null) { return bank.EmberHighlight; }
            return new Color(0.96f, 0.74f, 0.34f, 1f);
        }
    }

    public static Color FramelessBackdrop
    {
        get
        {
            UiSkinBank bank = GetBank();
            if (bank != null) { return bank.FramelessBackdrop; }
            return new Color(0.03f, 0.02f, 0.025f, 0.68f);
        }
    }

    public static Color ModalBackdrop
    {
        get
        {
            UiSkinBank bank = GetBank();
            if (bank != null) { return bank.ModalBackdrop; }
            return new Color(0.025f, 0.018f, 0.020f, 0.72f);
        }
    }

    public static void ApplyTitleStyle(UnityEngine.UI.Text text, bool addOutline)
    {
        if (text == null)
        {
            return;
        }

        text.font = GetTitleFont();
        text.fontStyle = FontStyle.Normal;
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        text.verticalOverflow = VerticalWrapMode.Overflow;

        if (addOutline == true)
        {
            EnsureTextOutline(text.gameObject, new Color(0.03f, 0.015f, 0.015f, 0.96f), 2f);
        }

        EnsureTextShadow(text.gameObject, new Color(0f, 0f, 0f, 0.94f), new Vector2(2f, -2f));
    }

    public static void ApplyBodyFontForStyle(UnityEngine.UI.Text text, FontStyle requestedStyle)
    {
        if (text == null)
        {
            return;
        }

        bool useBoldFont = (requestedStyle == FontStyle.Bold || requestedStyle == FontStyle.BoldAndItalic) && text.fontSize >= 15;
        if (useBoldFont == true)
        {
            text.font = GetBodyBoldFont();
            text.fontStyle = FontStyle.Normal;
        }
        else
        {
            text.font = GetBodyFont();
            if (requestedStyle == FontStyle.Italic || requestedStyle == FontStyle.BoldAndItalic)
            {
                text.fontStyle = FontStyle.Italic;
            }
            else
            {
                text.fontStyle = FontStyle.Normal;
            }
        }
    }

    public static bool ApplyBarkButtonSkin(
        UnityEngine.UI.Button button,
        UnityEngine.UI.Image targetImage,
        UnityEngine.UI.Text labelText,
        UiButtonSkinVariant variant)
    {
        UiSkinBank bank = GetBank();
        if (bank == null || button == null || targetImage == null)
        {
            return false;
        }

        Sprite normalSprite = bank.BarkButtonNormal;
        Sprite hoverSprite = bank.BarkButtonHover;
        Sprite pressedSprite = bank.BarkButtonPressed;
        Color baseTint = Color.white;

        if (variant == UiButtonSkinVariant.PrimaryCrimsonBark)
        {
            normalSprite = bank.BarkPrimaryNormal;
            hoverSprite = bank.BarkPrimaryHover;
            pressedSprite = bank.BarkPrimaryPressed;
        }
        else if (variant == UiButtonSkinVariant.MutedBark)
        {
            baseTint = bank.MutedButtonTint;
        }

        if (normalSprite == null)
        {
            return false;
        }

        targetImage.sprite = normalSprite;
        targetImage.type = UnityEngine.UI.Image.Type.Sliced;
        targetImage.pixelsPerUnitMultiplier = 1f;
        targetImage.color = baseTint;

        button.targetGraphic = targetImage;
        button.transition = UnityEngine.UI.Selectable.Transition.SpriteSwap;

        UnityEngine.UI.SpriteState spriteState = new UnityEngine.UI.SpriteState();
        if (hoverSprite != null)
        {
            spriteState.highlightedSprite = hoverSprite;
            spriteState.selectedSprite = hoverSprite;
        }
        if (pressedSprite != null)
        {
            spriteState.pressedSprite = pressedSprite;
        }
        spriteState.disabledSprite = normalSprite;
        button.spriteState = spriteState;

        if (labelText != null)
        {
            if (labelText.fontSize >= 15)
            {
                labelText.font = GetBodyBoldFont();
            }
            else
            {
                labelText.font = GetBodyFont();
            }
            labelText.fontStyle = FontStyle.Normal;
            labelText.color = WarmBoneText;
            EnsureTextShadow(labelText.gameObject, new Color(0.02f, 0.01f, 0.01f, 0.96f), new Vector2(1.5f, -1.5f));
        }

        return true;
    }

    public static bool ApplySmokedBarkPanel(UnityEngine.UI.Image targetImage, float opacityScale)
    {
        UiSkinBank bank = GetBank();
        if (bank == null || targetImage == null || bank.SmokedBarkPanelFrame == null)
        {
            return false;
        }

        targetImage.sprite = bank.SmokedBarkPanelFrame;
        targetImage.type = UnityEngine.UI.Image.Type.Sliced;
        targetImage.pixelsPerUnitMultiplier = 1f;

        Color tint = bank.SmokedPanelTint;
        tint.a = Mathf.Clamp01(tint.a * opacityScale);
        targetImage.color = tint;
        return true;
    }

    public static Sprite GetLifeFlaskCavitySprite()
    {
        UiSkinBank bank = GetBank();
        if (bank != null) { return bank.LifeFlaskCavitySprite; }
        return null;
    }

    public static Sprite GetLifeFlaskFillSprite()
    {
        UiSkinBank bank = GetBank();
        if (bank != null) { return bank.LifeFlaskFillSprite; }
        return null;
    }

    public static Sprite GetLifeFlaskGlassSprite()
    {
        UiSkinBank bank = GetBank();
        if (bank != null) { return bank.LifeFlaskGlassSprite; }
        return null;
    }

    public static HudGlassTubeSkin GetStaminaTubeSkin()
    {
        UiSkinBank bank = GetBank();
        if (bank != null) { return bank.StaminaTubeSkin; }
        return null;
    }

    public static Sprite GetPlayerAxeDividerSprite()
    {
        UiSkinBank bank = GetBank();
        if (bank != null) { return bank.PlayerAxeDividerSprite; }
        return null;
    }

    public static Sprite GetFlaskFullSprite()
    {
        UiSkinBank bank = GetBank();
        if (bank != null) { return bank.FlaskFullSprite; }
        return null;
    }

    public static Sprite GetFlaskEmptySprite()
    {
        UiSkinBank bank = GetBank();
        if (bank != null) { return bank.FlaskEmptySprite; }
        return null;
    }

    public static BossHealthBarSkin GetBossHealthBarSkin()
    {
        UiSkinBank bank = GetBank();
        if (bank != null) { return bank.CorruptedTreeBossBar; }
        return null;
    }

    public static bool ApplyBarkBarFrame(UnityEngine.UI.Image targetImage)
    {
        UiSkinBank bank = GetBank();
        if (bank == null || targetImage == null || bank.BarkBarFrame == null)
        {
            return false;
        }

        targetImage.sprite = bank.BarkBarFrame;
        targetImage.type = UnityEngine.UI.Image.Type.Sliced;
        targetImage.pixelsPerUnitMultiplier = 1f;
        targetImage.color = Color.white;
        return true;
    }

    public static void EnsureTextShadow(GameObject target, Color shadowColor, Vector2 distance)
    {
        if (target == null)
        {
            return;
        }

        UnityEngine.UI.Shadow existing = target.GetComponent<UnityEngine.UI.Shadow>();
        if (existing == null)
        {
            existing = target.AddComponent<UnityEngine.UI.Shadow>();
        }

        existing.effectColor = shadowColor;
        existing.effectDistance = distance;
    }

    public static void EnsureTextOutline(GameObject target, Color outlineColor, float distance)
    {
        if (target == null)
        {
            return;
        }

        UnityEngine.UI.Outline existing = target.GetComponent<UnityEngine.UI.Outline>();
        if (existing == null)
        {
            existing = target.AddComponent<UnityEngine.UI.Outline>();
        }

        existing.effectColor = outlineColor;
        existing.effectDistance = new Vector2(distance, -distance);
    }

    private static Font GetFallbackFont()
    {
        if (_fallbackFont == null)
        {
            _fallbackFont = UnityEngine.Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        }

        return _fallbackFont;
    }
}
