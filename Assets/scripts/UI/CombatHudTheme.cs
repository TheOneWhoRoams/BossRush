using UnityEngine;

public static class CombatHudTheme
{
    public const float ReferenceWidth = 1920f;
    public const float ReferenceHeight = 1080f;

    // Safe screen margins (1080p reference)
    public const float EdgeMarginX = 32f;
    public const float TopMarginY = 30f;
    public const float BottomMarginY = 34f;

    // Top-left player cluster dimensions
    public const float PlayerHealthWidth = 376f;
    public const float PlayerHealthHeight = 24f;
    public const float PlayerStaminaWidth = 312f;
    public const float PlayerStaminaHeight = 14f;
    public const float PlayerBarGap = 8f;
    public const float BarBorderThickness = 2f;

    // Flask pip cluster directly under Stamina
    public const float FlaskTopGap = 10f;
    public const float FlaskPanelHeight = 40f;
    public const float FlaskPipWidth = 18f;
    public const float FlaskPipHeight = 24f;
    public const float FlaskPipSpacing = 6f;

    // Bottom-center Boss bar (exact 3/4 of 1920px reference width)
    public const float BossBarWidth = 1440f;
    public const float BossHealthHeight = 24f;
    public const float BossPoiseHeight = 5f;
    public const float BossNameGap = 7f;

    // Center ranged reticle & charge bar
    public const float ReticleTickLength = 10f;
    public const float ReticleTickThickness = 2f;
    public const float ReticleCenterGap = 7f;
    public const float ChargeBarWidth = 80f;
    public const float ChargeBarHeight = 7f;

    // Type scale (1080p reference)
    public const int CaptionFontSize = 13;
    public const int BodyFontSize = 16;
    public const int FlaskCountFontSize = 18;
    public const int BossNameFontSize = 24;
    public const int ButtonFontSize = 18;
    public const int OutcomeSubtitleFontSize = 20;
    public const int OutcomeTitleFontSize = 52;

    // Palette tokens — Classic Soulslike Arcane-Slate
    public static readonly Color FrameOuter = new Color(0.05f, 0.06f, 0.09f, 0.90f);
    public static readonly Color FrameBorder = new Color(0.42f, 0.46f, 0.54f, 0.72f);
    public static readonly Color BarTrack = new Color(0.09f, 0.10f, 0.14f, 0.94f);
    public static readonly Color FlaskBacking = new Color(0.06f, 0.08f, 0.12f, 0.80f);

    public static readonly Color PlayerHealthFill = new Color(0.78f, 0.16f, 0.20f, 1f);
    public static readonly Color DamageTrailFill = new Color(0.95f, 0.76f, 0.24f, 0.94f);
    public static readonly Color StaminaFill = new Color(0.20f, 0.68f, 0.36f, 1f);
    public static readonly Color StaminaLowFill = new Color(0.86f, 0.50f, 0.15f, 1f);

    public static readonly Color FlaskFullFill = new Color(0.18f, 0.86f, 0.48f, 1f);
    public static readonly Color FlaskEmptyFill = new Color(0.16f, 0.18f, 0.23f, 0.78f);
    public static readonly Color FlaskCorkFull = new Color(0.92f, 0.74f, 0.28f, 1f);
    public static readonly Color FlaskCorkEmpty = new Color(0.26f, 0.28f, 0.34f, 0.75f);

    public static readonly Color BossHealthPhase1 = new Color(0.74f, 0.14f, 0.18f, 1f);
    public static readonly Color BossHealthPhase2 = new Color(0.84f, 0.14f, 0.44f, 1f);
    public static readonly Color BossPoiseFill = new Color(0.56f, 0.84f, 0.96f, 0.92f);
    public static readonly Color BossNameText = new Color(0.96f, 0.94f, 0.88f, 1f);

    public static readonly Color EnragedBadgeBg = new Color(0.46f, 0.08f, 0.22f, 0.92f);
    public static readonly Color EnragedBadgeText = new Color(1.0f, 0.64f, 0.78f, 1f);

    public static readonly Color PrimaryText = new Color(0.95f, 0.96f, 0.98f, 1f);
    public static readonly Color SecondaryText = new Color(0.80f, 0.84f, 0.92f, 1f);
    public static readonly Color SubtleHintText = new Color(0.90f, 0.93f, 0.98f, 0.90f);
    public static readonly Color SubtleHintBg = new Color(0.05f, 0.06f, 0.09f, 0.68f);
    public static readonly Color BarTopHighlight = new Color(1.0f, 1.0f, 1.0f, 0.16f);
    public static readonly Color TextShadow = new Color(0f, 0f, 0f, 0.92f);
    public static readonly Color TextOutline = new Color(0.03f, 0.04f, 0.06f, 0.90f);

    public static readonly Color ReticleColor = new Color(0.95f, 0.97f, 1f, 0.90f);
    public static readonly Color ChargeStartColor = new Color(0.18f, 0.84f, 1.0f, 1f);
    public static readonly Color ChargeReadyColor = new Color(1.0f, 0.82f, 0.18f, 1f);

    public static readonly Color OverlayBackdrop = new Color(0.03f, 0.04f, 0.07f, 0.76f);
    public static readonly Color OverlayCardBg = new Color(0.08f, 0.10f, 0.15f, 0.96f);
    public static readonly Color VictoryAccent = new Color(0.95f, 0.78f, 0.30f, 1f);
    public static readonly Color DefeatAccent = new Color(0.88f, 0.20f, 0.22f, 1f);
    public static readonly Color PauseAccent = new Color(0.68f, 0.82f, 0.98f, 1f);

    public static readonly Color PrimaryButtonNormal = new Color(0.72f, 0.20f, 0.22f, 1f);
    public static readonly Color PrimaryButtonHover = new Color(0.86f, 0.26f, 0.28f, 1f);
    public static readonly Color SecondaryButtonNormal = new Color(0.18f, 0.28f, 0.44f, 1f);
    public static readonly Color SecondaryButtonHover = new Color(0.24f, 0.38f, 0.58f, 1f);
    public static readonly Color NeutralButtonNormal = new Color(0.16f, 0.19f, 0.26f, 1f);
    public static readonly Color NeutralButtonHover = new Color(0.24f, 0.28f, 0.37f, 1f);
}
