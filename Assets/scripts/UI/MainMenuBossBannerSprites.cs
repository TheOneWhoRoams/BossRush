using System.Collections.Generic;
using UnityEngine;

public class MainMenuBossBannerSprites
{
    private const int FrameWidth = 290;
    private const int FrameHeight = 74;
    private const int PresetBtnWidth = 94;
    private const int PresetBtnHeight = 32;
    private const int PortraitWidth = 256;
    private const int PortraitHeight = 80;

    private readonly List<Texture2D> _ownedTextures = new List<Texture2D>();
    private readonly List<Sprite> _ownedSprites = new List<Sprite>();

    private Sprite _barkFrameNormal;
    private Sprite _barkFrameHover;
    private Sprite _gemFrameNormal;
    private Sprite _gemFrameHover;
    private Sprite _presetBtnNormal;
    private Sprite _presetBtnHover;
    private Sprite _presetBtnPressed;
    private Sprite _leftScrimSprite;
    private Texture2D _wardenFallbackPortrait;
    private Texture2D _treeFallbackPortrait;

    public Sprite LeftScrimSprite { get { return _leftScrimSprite; } }
    public Sprite PresetButtonNormal { get { return _presetBtnNormal; } }
    public Sprite PresetButtonHover { get { return _presetBtnHover; } }
    public Sprite PresetButtonPressed { get { return _presetBtnPressed; } }

    public void Initialize()
    {
        _barkFrameNormal = CreateBarkFrameSprite(false);
        _barkFrameHover = CreateBarkFrameSprite(true);
        _gemFrameNormal = CreateGemFrameSprite(false);
        _gemFrameHover = CreateGemFrameSprite(true);
        _presetBtnNormal = CreatePresetBarkShardSprite(0);
        _presetBtnHover = CreatePresetBarkShardSprite(1);
        _presetBtnPressed = CreatePresetBarkShardSprite(2);
        _leftScrimSprite = CreateLeftScrimSprite();
        _treeFallbackPortrait = CreateTreeFallbackPortrait();
        _wardenFallbackPortrait = CreateWardenFallbackPortrait();
    }

    public Sprite GetFrameSprite(BossBannerThemeId theme, bool hovered)
    {
        if (theme == BossBannerThemeId.CrystallineGem)
        {
            if (hovered == true) { return _gemFrameHover; }
            return _gemFrameNormal;
        }

        if (hovered == true) { return _barkFrameHover; }
        return _barkFrameNormal;
    }

    public Texture2D GetFallbackPortrait(BossArchetypeId archetype)
    {
        if (archetype == BossArchetypeId.CrystallineWarden) { return _wardenFallbackPortrait; }
        return _treeFallbackPortrait;
    }

    public void Dispose()
    {
        for (int i = 0; i < _ownedSprites.Count; i++) { if (_ownedSprites[i] != null) { Object.Destroy(_ownedSprites[i]); } }
        _ownedSprites.Clear();
        for (int i = 0; i < _ownedTextures.Count; i++) { if (_ownedTextures[i] != null) { Object.Destroy(_ownedTextures[i]); } }
        _ownedTextures.Clear();
    }

    private Sprite CreateBarkFrameSprite(bool hovered)
    {
        Texture2D tex = CreateTexture(FrameWidth, FrameHeight, FilterMode.Point, "BarkBossBannerFrame");
        Color[] pixels = new Color[FrameWidth * FrameHeight];

        Color outlineCol = new Color(0.035f, 0.020f, 0.020f, 1f);
        Color barkDark = new Color(0.12f, 0.075f, 0.065f, 1f);
        Color barkMid = new Color(0.20f, 0.130f, 0.105f, 1f);
        Color barkLight = new Color(0.30f, 0.195f, 0.155f, 1f);
        Color veinDark = new Color(0.56f, 0.10f, 0.11f, 1f);
        Color veinBright = new Color(0.88f, 0.22f, 0.18f, 1f);

        if (hovered == true)
        {
            barkMid = new Color(0.25f, 0.150f, 0.115f, 1f);
            barkLight = new Color(0.38f, 0.230f, 0.175f, 1f);
            veinBright = new Color(1.00f, 0.40f, 0.22f, 1f);
        }

        for (int y = 0; y < FrameHeight; y++)
        {
            for (int x = 0; x < FrameWidth; x++)
            {
                int idx = (y * FrameWidth) + x;
                int distLeft = x;
                int distRight = (FrameWidth - 1) - x;
                int distBottom = y;
                int distTop = (FrameHeight - 1) - y;
                int edgeDist = Mathf.Min(Mathf.Min(distLeft, distRight), Mathf.Min(distBottom, distTop));

                int outerJitter = 1;
                if ((HashPixel(x / 7, y / 5) % 3) == 0) { outerJitter = 2; }
                if (edgeDist < outerJitter) { pixels[idx] = Color.clear; continue; }

                int cornerDist = Mathf.Min(distLeft, distRight) + Mathf.Min(distBottom, distTop);
                int cornerKnot = 0;
                if (cornerDist < 16) { cornerKnot = (16 - cornerDist) / 4; }
                int innerEdge = 7 + (HashPixel(x / 9, y / 7) % 2) + cornerKnot;

                if (edgeDist > innerEdge)
                {
                    if (edgeDist == innerEdge + 1) { pixels[idx] = new Color(0.02f, 0.01f, 0.012f, 0.72f); }
                    else if (edgeDist == innerEdge + 2) { pixels[idx] = new Color(0.02f, 0.01f, 0.012f, 0.34f); }
                    else { pixels[idx] = Color.clear; }
                    continue;
                }

                if (edgeDist == outerJitter || edgeDist == innerEdge)
                {
                    if (hovered == true && edgeDist == innerEdge) { pixels[idx] = veinBright; }
                    else { pixels[idx] = outlineCol; }
                    continue;
                }

                int grainHash = HashPixel(x / 4, y);
                int ridgeHash = HashPixel(x / 8, y / 2);
                Color col = barkMid;
                if ((grainHash % 5) == 0) { col = barkDark; }
                else if ((ridgeHash % 4) == 0) { col = barkLight; }

                int veinPattern = Mathf.Abs(((x + (y * 2)) % 23) - 11);
                if (edgeDist >= innerEdge - 2 && veinPattern <= 1)
                {
                    if (hovered == true || veinPattern == 0) { col = veinBright; }
                    else { col = veinDark; }
                }
                pixels[idx] = col;
            }
        }

        tex.SetPixels(pixels);
        tex.Apply();
        return CreateSprite(tex);
    }

    private Sprite CreateGemFrameSprite(bool hovered)
    {
        Texture2D tex = CreateTexture(FrameWidth, FrameHeight, FilterMode.Point, "GemBossBannerFrame");
        Color[] pixels = new Color[FrameWidth * FrameHeight];

        Color outlineCol = new Color(0.03f, 0.05f, 0.09f, 1f);
        Color facetDark = new Color(0.09f, 0.16f, 0.25f, 1f);
        Color facetMid = new Color(0.16f, 0.28f, 0.40f, 1f);
        Color facetLight = new Color(0.28f, 0.48f, 0.64f, 1f);
        Color prismRim = new Color(0.46f, 0.88f, 1.00f, 1f);

        if (hovered == true)
        {
            facetMid = new Color(0.20f, 0.35f, 0.50f, 1f);
            facetLight = new Color(0.38f, 0.64f, 0.82f, 1f);
            prismRim = new Color(0.74f, 0.96f, 1.00f, 1f);
        }

        int halfW = FrameWidth / 2;
        int halfH = FrameHeight / 2;

        for (int y = 0; y < FrameHeight; y++)
        {
            for (int x = 0; x < FrameWidth; x++)
            {
                int idx = (y * FrameWidth) + x;
                int dx = Mathf.Abs(x - halfW);
                int dy = Mathf.Abs(y - halfH);

                int outerChamfer = (dx - (halfW - 14)) + (dy - (halfH - 12));
                if (dx >= halfW - 1 || dy >= halfH - 1 || outerChamfer > 10) { pixels[idx] = Color.clear; continue; }

                int innerChamfer = (dx - (halfW - 22)) + (dy - (halfH - 19));
                if (dx < halfW - 8 && dy < halfH - 7 && innerChamfer < 6)
                {
                    if (dx >= halfW - 9 || dy >= halfH - 8 || innerChamfer >= 5) { pixels[idx] = new Color(0.02f, 0.05f, 0.10f, 0.62f); }
                    else { pixels[idx] = Color.clear; }
                    continue;
                }

                if (dx == halfW - 8 || dy == halfH - 7 || innerChamfer == 6) { pixels[idx] = prismRim; continue; }
                if (dx == halfW - 2 || dy == halfH - 2 || outerChamfer == 10)
                {
                    if (hovered == true) { pixels[idx] = facetLight; }
                    else { pixels[idx] = outlineCol; }
                    continue;
                }

                // Crisp diagonal beveled crystal facets (no checkerboard)
                int diagCoord = (x + (y * 2)) / 26;
                int subSplit = ((x * 2) - (y * 3) + 600) / 58;
                int facetBand = (diagCoord + subSplit) % 3;
                if (facetBand < 0) { facetBand = facetBand + 3; }
                if (facetBand == 0) { pixels[idx] = facetDark; }
                else if (facetBand == 1) { pixels[idx] = facetMid; }
                else { pixels[idx] = facetLight; }
            }
        }

        tex.SetPixels(pixels);
        tex.Apply();
        return CreateSprite(tex);
    }

    private Sprite CreatePresetBarkShardSprite(int state)
    {
        // state: 0 = normal, 1 = hover, 2 = pressed
        Texture2D tex = CreateTexture(PresetBtnWidth, PresetBtnHeight, FilterMode.Point, "PresetBarkShard_" + state.ToString());
        Color[] pixels = new Color[PresetBtnWidth * PresetBtnHeight];

        Color outlineCol = new Color(0.03f, 0.018f, 0.018f, 1f);
        Color barkDark = new Color(0.11f, 0.070f, 0.062f, 1f);
        Color barkMid = new Color(0.19f, 0.125f, 0.105f, 1f);
        Color barkLight = new Color(0.28f, 0.185f, 0.150f, 1f);
        Color veinCol = new Color(0.68f, 0.14f, 0.14f, 1f);

        if (state == 1)
        {
            barkDark = new Color(0.15f, 0.090f, 0.078f, 1f);
            barkMid = new Color(0.25f, 0.155f, 0.125f, 1f);
            barkLight = new Color(0.36f, 0.225f, 0.175f, 1f);
            veinCol = new Color(0.96f, 0.30f, 0.20f, 1f);
        }
        else if (state == 2)
        {
            barkDark = new Color(0.08f, 0.050f, 0.046f, 1f);
            barkMid = new Color(0.14f, 0.090f, 0.078f, 1f);
            barkLight = new Color(0.20f, 0.130f, 0.110f, 1f);
            veinCol = new Color(0.54f, 0.11f, 0.11f, 1f);
        }

        for (int y = 0; y < PresetBtnHeight; y++)
        {
            int leftInset = 2 + (Mathf.Abs(y - 16) / 6) + (HashPixel(1, y / 4) % 2);
            int rightInset = 2 + (Mathf.Abs(y - 14) / 5) + (HashPixel(7, y / 4) % 2);

            for (int x = 0; x < PresetBtnWidth; x++)
            {
                int idx = (y * PresetBtnWidth) + x;
                int topInset = 1 + (HashPixel(x / 8, 3) % 2);
                int bottomInset = 1 + (HashPixel(x / 9, 11) % 2);

                if (x < leftInset || x >= PresetBtnWidth - rightInset || y < bottomInset || y >= PresetBtnHeight - topInset) { pixels[idx] = Color.clear; continue; }

                bool isBorder = x == leftInset || x == PresetBtnWidth - rightInset - 1 || y == bottomInset || y >= PresetBtnHeight - topInset - 1;
                if (isBorder == true)
                {
                    if (state == 1 && y == PresetBtnHeight - topInset - 1) { pixels[idx] = veinCol; }
                    else { pixels[idx] = outlineCol; }
                    continue;
                }

                int grain = HashPixel(x / 4, y);
                Color col = barkMid;
                if ((grain % 5) == 0) { col = barkDark; }
                else if (y == PresetBtnHeight - topInset - 2 || (grain % 7) == 0) { col = barkLight; }

                int veinY = 10 + (int)(Mathf.Sin(x * 0.14f) * 3f);
                if (y == veinY && x > 14 && x < PresetBtnWidth - 16) { col = veinCol; }
                pixels[idx] = col;
            }
        }

        tex.SetPixels(pixels);
        tex.Apply();
        return CreateSprite(tex);
    }

    private Sprite CreateLeftScrimSprite()
    {
        Texture2D tex = CreateTexture(64, 8, FilterMode.Bilinear, "BossBannerLeftScrim");
        Color[] pixels = new Color[64 * 8];
        for (int y = 0; y < 8; y++)
        {
            for (int x = 0; x < 64; x++)
            {
                float u = x / 63f;
                float alpha = Mathf.Lerp(0.92f, 0.04f, Mathf.SmoothStep(0.24f, 0.72f, u));
                pixels[(y * 64) + x] = new Color(0.022f, 0.018f, 0.025f, alpha);
            }
        }
        tex.SetPixels(pixels);
        tex.Apply();
        return CreateSprite(tex);
    }

    private Texture2D CreateTreeFallbackPortrait()
    {
        Texture2D tex = CreateTexture(PortraitWidth, PortraitHeight, FilterMode.Point, "TreeFallbackPortrait");
        Color[] pixels = new Color[PortraitWidth * PortraitHeight];
        Color bgDark = new Color(0.04f, 0.03f, 0.035f, 1f);
        Color bgMid = new Color(0.08f, 0.055f, 0.052f, 1f);
        Color coreGlow = new Color(0.18f, 0.78f, 0.92f, 1f);

        for (int y = 0; y < PortraitHeight; y++)
        {
            for (int x = 0; x < PortraitWidth; x++)
            {
                int dx = x - 186;
                int dy = y - 38;
                int distSq = (dx * dx) + (dy * dy);
                if (distSq < 120) { pixels[(y * PortraitWidth) + x] = coreGlow; }
                else if (y > 42) { pixels[(y * PortraitWidth) + x] = bgMid; }
                else { pixels[(y * PortraitWidth) + x] = bgDark; }
            }
        }
        tex.SetPixels(pixels);
        tex.Apply();
        return tex;
    }

    private Texture2D CreateWardenFallbackPortrait()
    {
        Texture2D tex = CreateTexture(PortraitWidth, PortraitHeight, FilterMode.Point, "WardenFallbackPortrait");
        Color[] pixels = new Color[PortraitWidth * PortraitHeight];

        Color bgDark = new Color(0.03f, 0.045f, 0.085f, 1f);
        Color bgMid = new Color(0.055f, 0.095f, 0.165f, 1f);
        Color haloCol = new Color(0.12f, 0.28f, 0.44f, 1f);
        Color shardDark = new Color(0.11f, 0.22f, 0.36f, 1f);
        Color shardMid = new Color(0.26f, 0.56f, 0.76f, 1f);
        Color shardLit = new Color(0.68f, 0.95f, 1.00f, 1f);

        for (int y = 0; y < PortraitHeight; y++)
        {
            float ny = y / (float)(PortraitHeight - 1);
            for (int x = 0; x < PortraitWidth; x++)
            {
                float nx = x / (float)(PortraitWidth - 1);
                float cx = nx - 0.80f;
                float cy = ny - 0.50f;
                float haloDist = (cx * cx * 24f) + (cy * cy * 5.5f);

                Color col = bgDark;
                if (haloDist < 0.42f) { col = haloCol; }
                else if (y > 34) { col = bgMid; }

                float bodyWidth = 0.010f;
                if (ny > 0.70f) { bodyWidth = Mathf.Lerp(0.050f, 0.004f, (ny - 0.70f) / 0.26f); }
                else if (ny > 0.48f) { bodyWidth = Mathf.Lerp(0.026f, 0.072f, (ny - 0.48f) / 0.22f); }
                else if (ny > 0.24f) { bodyWidth = Mathf.Lerp(0.014f, 0.026f, (ny - 0.24f) / 0.24f); }

                float crownTilt = 0f;
                if (ny > 0.70f) { crownTilt = (ny - 0.70f) * 0.07f; }
                bool inTorso = Mathf.Abs(cx - crownTilt) < bodyWidth && ny > 0.08f && ny < 0.95f;
                bool inLeftBlade = Mathf.Abs(cx + 0.070f + ((0.55f - ny) * 0.065f)) < 0.011f && ny > 0.14f && ny < 0.62f;
                bool inRightBlade = Mathf.Abs(cx - 0.070f - ((0.55f - ny) * 0.065f)) < 0.011f && ny > 0.14f && ny < 0.62f;
                bool inMote1 = Mathf.Abs(cx + 0.110f) + Mathf.Abs(ny - 0.78f) < 0.020f;
                bool inMote2 = Mathf.Abs(cx - 0.105f) + Mathf.Abs(ny - 0.74f) < 0.016f;

                if (inTorso == true || inLeftBlade == true || inRightBlade == true || inMote1 == true || inMote2 == true)
                {
                    // Directional planar crystal lighting (lit right-top edge, deep slate shadow left-bottom)
                    if (cx > 0.015f || ny > 0.78f) { col = shardLit; }
                    else if (cx > -0.025f) { col = shardMid; }
                    else { col = shardDark; }
                }

                pixels[(y * PortraitWidth) + x] = col;
            }
        }
        tex.SetPixels(pixels);
        tex.Apply();
        return tex;
    }

    private int HashPixel(int a, int b)
    {
        int h = (a * 374761393) + (b * 668265263);
        h = (h ^ (h >> 13)) * 1274126177;
        h = h ^ (h >> 16);
        if (h < 0) { h = -h; }
        return h;
    }

    private Texture2D CreateTexture(int width, int height, FilterMode filterMode, string textureName)
    {
        Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
        tex.name = textureName;
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = filterMode;
        _ownedTextures.Add(tex);
        return tex;
    }

    private Sprite CreateSprite(Texture2D tex)
    {
        Sprite sprite = Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
        _ownedSprites.Add(sprite);
        return sprite;
    }
}
