using UnityEngine;

public class BlueprintTextures
{
    private const int GridTextureSize = 128;
    private const int GridMinorStep = 32;
    private const int CursorTextureSize = 32;

    private Texture2D _whiteTexture;
    private Sprite _whiteSprite;
    private Texture2D _gridTexture;
    private Texture2D _enrageGridTexture;
    private Texture2D _placeCursorTexture;

    public Sprite WhiteSprite
    {
        get { return _whiteSprite; }
    }

    public Texture2D GridTexture
    {
        get { return _gridTexture; }
    }

    public Texture2D EnrageGridTexture
    {
        get { return _enrageGridTexture; }
    }

    public Texture2D PlaceCursorTexture
    {
        get { return _placeCursorTexture; }
    }

    public int CursorSize
    {
        get { return CursorTextureSize; }
    }

    public void InitializeWhiteSpriteOnly()
    {
        CreateWhiteSprite();
    }

    public void InitializeBuilderTextures()
    {
        CreateWhiteSprite();
        _gridTexture = BuildGridTexture(
            new Color(0.06f, 0.12f, 0.22f, 1f),
            new Color(0.09f, 0.17f, 0.31f, 1f),
            new Color(0.14f, 0.27f, 0.46f, 1f)
        );
        _enrageGridTexture = BuildGridTexture(
            new Color(0.20f, 0.06f, 0.09f, 1f),
            new Color(0.29f, 0.09f, 0.13f, 1f),
            new Color(0.45f, 0.14f, 0.20f, 1f)
        );
        _placeCursorTexture = BuildCrosshairCursorTexture();
    }

    public void Dispose()
    {
        if (_whiteSprite != null)
        {
            Object.Destroy(_whiteSprite);
            _whiteSprite = null;
        }

        if (_whiteTexture != null)
        {
            Object.Destroy(_whiteTexture);
            _whiteTexture = null;
        }

        if (_gridTexture != null)
        {
            Object.Destroy(_gridTexture);
            _gridTexture = null;
        }

        if (_enrageGridTexture != null)
        {
            Object.Destroy(_enrageGridTexture);
            _enrageGridTexture = null;
        }

        if (_placeCursorTexture != null)
        {
            Object.Destroy(_placeCursorTexture);
            _placeCursorTexture = null;
        }
    }

    private void CreateWhiteSprite()
    {
        if (_whiteSprite != null)
        {
            return;
        }

        _whiteTexture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        Color[] whitePixels = new Color[] { Color.white, Color.white, Color.white, Color.white };
        _whiteTexture.SetPixels(whitePixels);
        _whiteTexture.Apply();

        _whiteSprite = Sprite.Create(
            _whiteTexture,
            new Rect(0f, 0f, 2f, 2f),
            new Vector2(0.5f, 0.5f)
        );
    }

    private Texture2D BuildGridTexture(Color baseColor, Color minorLineColor, Color majorLineColor)
    {
        Texture2D texture = new Texture2D(GridTextureSize, GridTextureSize, TextureFormat.RGBA32, false);
        texture.wrapMode = TextureWrapMode.Repeat;
        texture.filterMode = FilterMode.Point;

        Color[] pixels = new Color[GridTextureSize * GridTextureSize];

        for (int y = 0; y < GridTextureSize; y++)
        {
            for (int x = 0; x < GridTextureSize; x++)
            {
                bool isMajor = (x == 0 || y == 0);
                bool isMinor = ((x % GridMinorStep) == 0 || (y % GridMinorStep) == 0);

                Color pixelColor;
                if (isMajor == true)
                {
                    pixelColor = majorLineColor;
                }
                else if (isMinor == true)
                {
                    pixelColor = minorLineColor;
                }
                else
                {
                    pixelColor = baseColor;
                }

                pixels[(y * GridTextureSize) + x] = pixelColor;
            }
        }

        texture.SetPixels(pixels);
        texture.Apply();
        return texture;
    }

    private Texture2D BuildCrosshairCursorTexture()
    {
        Texture2D texture = new Texture2D(CursorTextureSize, CursorTextureSize, TextureFormat.RGBA32, false);
        texture.filterMode = FilterMode.Point;

        Color transparent = new Color(0f, 0f, 0f, 0f);
        Color outlineColor = new Color(0.04f, 0.08f, 0.14f, 1f);
        Color crossColor = new Color(0.45f, 0.90f, 1f, 1f);

        Color[] pixels = new Color[CursorTextureSize * CursorTextureSize];
        for (int i = 0; i < pixels.Length; i++)
        {
            pixels[i] = transparent;
        }

        int center = CursorTextureSize / 2;

        for (int offset = -10; offset <= 10; offset++)
        {
            if (Mathf.Abs(offset) < 3)
            {
                continue;
            }

            SetCursorPixel(pixels, center + offset, center - 1, outlineColor);
            SetCursorPixel(pixels, center + offset, center + 1, outlineColor);
            SetCursorPixel(pixels, center - 1, center + offset, outlineColor);
            SetCursorPixel(pixels, center + 1, center + offset, outlineColor);
        }

        for (int offset = -10; offset <= 10; offset++)
        {
            if (Mathf.Abs(offset) < 3)
            {
                continue;
            }

            SetCursorPixel(pixels, center + offset, center, crossColor);
            SetCursorPixel(pixels, center, center + offset, crossColor);
        }

        SetCursorPixel(pixels, center, center, crossColor);

        texture.SetPixels(pixels);
        texture.Apply();
        return texture;
    }

    private void SetCursorPixel(Color[] pixels, int x, int y, Color color)
    {
        if (x < 0 || x >= CursorTextureSize)
        {
            return;
        }

        if (y < 0 || y >= CursorTextureSize)
        {
            return;
        }

        pixels[(y * CursorTextureSize) + x] = color;
    }
}
