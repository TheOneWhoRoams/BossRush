using UnityEngine;

[System.Serializable]
public class BossHealthBarSkin
{
    [SerializeField] private string bossId = "CorruptedTree";
    [SerializeField] private Sprite cavitySprite;
    [SerializeField] private Sprite fillSprite;
    [SerializeField] private Sprite overlayPhase1Sprite;
    [SerializeField] private Sprite overlayPhase2Sprite;
    [SerializeField] private float fillMinNormalized = 0.0f;
    [SerializeField] private float fillMaxNormalized = 1.0f;
    [SerializeField] private Color phase1FillColor = new Color(0.20f, 0.88f, 1.00f, 1f);
    [SerializeField] private Color phase2FillColor = new Color(0.94f, 0.12f, 0.16f, 1f);

    public string BossId { get { return bossId; } }
    public Sprite CavitySprite { get { return cavitySprite; } }
    public Sprite FillSprite { get { return fillSprite; } }
    public Sprite OverlayPhase1Sprite { get { return overlayPhase1Sprite; } }
    public Sprite OverlayPhase2Sprite { get { return overlayPhase2Sprite; } }
    public float FillMinNormalized { get { return fillMinNormalized; } }
    public float FillMaxNormalized { get { return fillMaxNormalized; } }
    public Color Phase1FillColor { get { return phase1FillColor; } }
    public Color Phase2FillColor { get { return phase2FillColor; } }

    public bool IsValid
    {
        get
        {
            return cavitySprite != null && fillSprite != null && overlayPhase1Sprite != null;
        }
    }
}

[System.Serializable]
public class HudGlassTubeSkin
{
    [SerializeField] private Sprite cavitySprite;
    [SerializeField] private Sprite fillSprite;
    [SerializeField] private Sprite glassSprite;
    [SerializeField] private float fillMinNormalized = 0.025f;
    [SerializeField] private float fillMaxNormalized = 0.974f;

    public Sprite CavitySprite { get { return cavitySprite; } }
    public Sprite FillSprite { get { return fillSprite; } }
    public Sprite GlassSprite { get { return glassSprite; } }
    public float FillMinNormalized { get { return fillMinNormalized; } }
    public float FillMaxNormalized { get { return fillMaxNormalized; } }

    public bool IsValid
    {
        get { return cavitySprite != null && fillSprite != null && glassSprite != null; }
    }
}

[System.Serializable]
public class MenuIrregularButtonSkin
{
    [SerializeField] private Sprite normalSprite;
    [SerializeField] private Sprite hoverSprite;
    [SerializeField] private Sprite pressedSprite;

    public Sprite NormalSprite { get { return normalSprite; } }
    public Sprite HoverSprite { get { return hoverSprite; } }
    public Sprite PressedSprite { get { return pressedSprite; } }

    public bool IsValid
    {
        get { return normalSprite != null; }
    }
}

[CreateAssetMenu(fileName = "DefaultUiSkinBank", menuName = "BossRush/UI Skin Bank")]
public class UiSkinBank : ScriptableObject
{
    [Header("Typography")]
    [SerializeField] private Font titleFont;
    [SerializeField] private Font bodyFont;
    [SerializeField] private Font bodyBoldFont;

    [Header("Corrupted Bark Buttons (9-Sliced)")]
    [SerializeField] private Sprite barkButtonNormal;
    [SerializeField] private Sprite barkButtonHover;
    [SerializeField] private Sprite barkButtonPressed;

    [Header("Primary Crimson Bark Buttons (9-Sliced)")]
    [SerializeField] private Sprite barkPrimaryNormal;
    [SerializeField] private Sprite barkPrimaryHover;
    [SerializeField] private Sprite barkPrimaryPressed;

    [Header("Main Menu Irregular Bark Shards")]
    [SerializeField] private Sprite menuTitleSlashSprite;
    [SerializeField] private Sprite menuLoadedRibbonSprite;
    [SerializeField] private MenuIrregularButtonSkin menuPlayButtonSkin = new MenuIrregularButtonSkin();
    [SerializeField] private MenuIrregularButtonSkin menuCreateButtonSkin = new MenuIrregularButtonSkin();
    [SerializeField] private MenuIrregularButtonSkin menuLoadButtonSkin = new MenuIrregularButtonSkin();
    [SerializeField] private MenuIrregularButtonSkin menuFolderButtonSkin = new MenuIrregularButtonSkin();
    [SerializeField] private MenuIrregularButtonSkin menuTutorialButtonSkin = new MenuIrregularButtonSkin();
    [SerializeField] private MenuIrregularButtonSkin menuSettingsButtonSkin = new MenuIrregularButtonSkin();
    [SerializeField] private MenuIrregularButtonSkin menuCreditsButtonSkin = new MenuIrregularButtonSkin();
    [SerializeField] private MenuIrregularButtonSkin menuExitButtonSkin = new MenuIrregularButtonSkin();

    [Header("Panels & Bar Frames (9-Sliced)")]
    [SerializeField] private Sprite smokedBarkPanelFrame;
    [SerializeField] private Sprite barkBarFrame;

    [Header("Combat HUD Flair")]
    [SerializeField] private Sprite lifeFlaskCavitySprite;
    [SerializeField] private Sprite lifeFlaskFillSprite;
    [SerializeField] private Sprite lifeFlaskGlassSprite;
    [SerializeField] private HudGlassTubeSkin staminaTubeSkin = new HudGlassTubeSkin();
    [SerializeField] private Sprite playerAxeDividerSprite;
    [SerializeField] private Sprite flaskFullSprite;
    [SerializeField] private Sprite flaskEmptySprite;
    [SerializeField] private BossHealthBarSkin corruptedTreeBossBar = new BossHealthBarSkin();

    [Header("Palette & Opacity Controls")]
    [SerializeField] private Color warmBoneText = new Color(0.96f, 0.93f, 0.86f, 1f);
    [SerializeField] private Color mutedAshText = new Color(0.78f, 0.72f, 0.66f, 1f);
    [SerializeField] private Color crimsonAccent = new Color(0.86f, 0.12f, 0.15f, 1f);
    [SerializeField] private Color emberHighlight = new Color(0.96f, 0.74f, 0.34f, 1f);
    [SerializeField] private Color framelessBackdrop = new Color(0.03f, 0.02f, 0.025f, 0.68f);
    [SerializeField] private Color modalBackdrop = new Color(0.025f, 0.018f, 0.020f, 0.72f);
    [SerializeField] private Color smokedPanelTint = new Color(1f, 1f, 1f, 0.96f);
    [SerializeField] private Color mutedButtonTint = new Color(0.82f, 0.78f, 0.76f, 1f);

    public Font TitleFont { get { return titleFont; } }
    public Font BodyFont { get { return bodyFont; } }
    public Font BodyBoldFont { get { return bodyBoldFont; } }

    public Sprite BarkButtonNormal { get { return barkButtonNormal; } }
    public Sprite BarkButtonHover { get { return barkButtonHover; } }
    public Sprite BarkButtonPressed { get { return barkButtonPressed; } }

    public Sprite BarkPrimaryNormal { get { return barkPrimaryNormal; } }
    public Sprite BarkPrimaryHover { get { return barkPrimaryHover; } }
    public Sprite BarkPrimaryPressed { get { return barkPrimaryPressed; } }

    public Sprite MenuTitleSlashSprite { get { return menuTitleSlashSprite; } }
    public Sprite MenuLoadedRibbonSprite { get { return menuLoadedRibbonSprite; } }
    public MenuIrregularButtonSkin MenuPlayButtonSkin { get { return menuPlayButtonSkin; } }
    public MenuIrregularButtonSkin MenuCreateButtonSkin { get { return menuCreateButtonSkin; } }
    public MenuIrregularButtonSkin MenuLoadButtonSkin { get { return menuLoadButtonSkin; } }
    public MenuIrregularButtonSkin MenuFolderButtonSkin { get { return menuFolderButtonSkin; } }
    public MenuIrregularButtonSkin MenuTutorialButtonSkin { get { return menuTutorialButtonSkin; } }
    public MenuIrregularButtonSkin MenuSettingsButtonSkin { get { return menuSettingsButtonSkin; } }
    public MenuIrregularButtonSkin MenuCreditsButtonSkin { get { return menuCreditsButtonSkin; } }
    public MenuIrregularButtonSkin MenuExitButtonSkin { get { return menuExitButtonSkin; } }

    public Sprite SmokedBarkPanelFrame { get { return smokedBarkPanelFrame; } }
    public Sprite BarkBarFrame { get { return barkBarFrame; } }

    public Sprite LifeFlaskCavitySprite { get { return lifeFlaskCavitySprite; } }
    public Sprite LifeFlaskFillSprite { get { return lifeFlaskFillSprite; } }
    public Sprite LifeFlaskGlassSprite { get { return lifeFlaskGlassSprite; } }
    public HudGlassTubeSkin StaminaTubeSkin { get { return staminaTubeSkin; } }
    public Sprite PlayerAxeDividerSprite { get { return playerAxeDividerSprite; } }
    public Sprite FlaskFullSprite { get { return flaskFullSprite; } }
    public Sprite FlaskEmptySprite { get { return flaskEmptySprite; } }
    public BossHealthBarSkin CorruptedTreeBossBar { get { return corruptedTreeBossBar; } }

    public Color WarmBoneText { get { return warmBoneText; } }
    public Color MutedAshText { get { return mutedAshText; } }
    public Color CrimsonAccent { get { return crimsonAccent; } }
    public Color EmberHighlight { get { return emberHighlight; } }
    public Color FramelessBackdrop { get { return framelessBackdrop; } }
    public Color ModalBackdrop { get { return modalBackdrop; } }
    public Color SmokedPanelTint { get { return smokedPanelTint; } }
    public Color MutedButtonTint { get { return mutedButtonTint; } }
}
