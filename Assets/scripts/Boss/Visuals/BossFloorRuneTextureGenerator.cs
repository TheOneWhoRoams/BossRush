using UnityEngine;

public static class BossFloorRuneTextureGenerator
{
    public const float OuterSealNormalizedRadius = 0.96f;

    public static Texture2D Generate(int resolution, bool makeNoLongerReadable = true)
    {
        int size = resolution;
        if (size < 256)
        {
            size = 256;
        }

        Color32[] pixels = new Color32[size * size];
        float[] strokeBuffer = new float[size * size];
        float[] grooveBuffer = new float[size * size];
        float[] jitterBuffer = new float[size * size];

        for (int i = 0; i < jitterBuffer.Length; i++)
        {
            jitterBuffer[i] = 0.5f;
        }

        DrawFramingRings(strokeBuffer, grooveBuffer, jitterBuffer, size);
        DrawRadialLeyNetwork(strokeBuffer, grooveBuffer, jitterBuffer, size);
        DrawHexagramChords(strokeBuffer, grooveBuffer, jitterBuffer, size, 0.40f, 0.76f);

        BossFloorRuneRasterizer.DrawGlyphRing(strokeBuffer, grooveBuffer, jitterBuffer, size, 0.33f, 0.048f, 12, 0.0046f, 11);
        BossFloorRuneRasterizer.DrawGlyphRing(strokeBuffer, grooveBuffer, jitterBuffer, size, 0.59f, 0.052f, 24, 0.0044f, 29);
        BossFloorRuneRasterizer.DrawGlyphRing(strokeBuffer, grooveBuffer, jitterBuffer, size, 0.825f, 0.048f, 36, 0.0042f, 47);

        DrawOuterSealTeeth(strokeBuffer, grooveBuffer, jitterBuffer, size, 36);

        for (int i = 0; i < pixels.Length; i++)
        {
            byte r = (byte)Mathf.Clamp(Mathf.RoundToInt(strokeBuffer[i] * 255f), 0, 255);
            byte g = (byte)Mathf.Clamp(Mathf.RoundToInt(grooveBuffer[i] * 255f), 0, 255);
            byte b = (byte)Mathf.Clamp(Mathf.RoundToInt(jitterBuffer[i] * 255f), 0, 255);
            pixels[i] = new Color32(r, g, b, 255);
        }

        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, true, true);
        tex.name = "BossFloorRuneMask_" + size.ToString();
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;
        tex.anisoLevel = 4;
        tex.SetPixels32(pixels);
        tex.Apply(true, makeNoLongerReadable);

        return tex;
    }

    private static void DrawFramingRings(float[] strokeBuf, float[] grooveBuf, float[] jitterBuf, int size)
    {
        BossFloorRuneRasterizer.DrawRing(strokeBuf, grooveBuf, jitterBuf, size, 0.11f, 0.0065f, 0.017f, 0.5f);
        BossFloorRuneRasterizer.DrawRing(strokeBuf, grooveBuf, jitterBuf, size, 0.145f, 0.0042f, 0.012f, 0.5f);

        BossFloorRuneRasterizer.DrawRing(strokeBuf, grooveBuf, jitterBuf, size, 0.26f, 0.0040f, 0.011f, 0.5f);
        BossFloorRuneRasterizer.DrawRing(strokeBuf, grooveBuf, jitterBuf, size, 0.40f, 0.0046f, 0.013f, 0.5f);

        BossFloorRuneRasterizer.DrawRing(strokeBuf, grooveBuf, jitterBuf, size, 0.52f, 0.0040f, 0.011f, 0.5f);
        BossFloorRuneRasterizer.DrawRing(strokeBuf, grooveBuf, jitterBuf, size, 0.66f, 0.0048f, 0.013f, 0.5f);

        BossFloorRuneRasterizer.DrawRing(strokeBuf, grooveBuf, jitterBuf, size, 0.76f, 0.0040f, 0.011f, 0.5f);
        BossFloorRuneRasterizer.DrawRing(strokeBuf, grooveBuf, jitterBuf, size, 0.89f, 0.0045f, 0.012f, 0.5f);

        BossFloorRuneRasterizer.DrawRing(strokeBuf, grooveBuf, jitterBuf, size, 0.928f, 0.0062f, 0.016f, 0.48f);
        BossFloorRuneRasterizer.DrawRing(strokeBuf, grooveBuf, jitterBuf, size, OuterSealNormalizedRadius, 0.0085f, 0.022f, 0.5f);
    }

    private static void DrawRadialLeyNetwork(float[] strokeBuf, float[] grooveBuf, float[] jitterBuf, int size)
    {
        for (int i = 0; i < 6; i++)
        {
            float angle = (Mathf.PI * 2f / 6f) * i;
            Vector2 dir = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));

            BossFloorRuneRasterizer.DrawSegment(strokeBuf, grooveBuf, jitterBuf, size, dir * 0.145f, dir * 0.928f, 0.0052f, 0.014f, 0.45f);

            float midAngle = angle + (Mathf.PI / 6f);
            Vector2 midDir = new Vector2(Mathf.Cos(midAngle), Mathf.Sin(midAngle));
            BossFloorRuneRasterizer.DrawSegment(strokeBuf, grooveBuf, jitterBuf, size, midDir * 0.145f, midDir * 0.26f, 0.0038f, 0.011f, 0.55f);
            BossFloorRuneRasterizer.DrawSegment(strokeBuf, grooveBuf, jitterBuf, size, midDir * 0.40f, midDir * 0.52f, 0.0038f, 0.011f, 0.55f);
            BossFloorRuneRasterizer.DrawSegment(strokeBuf, grooveBuf, jitterBuf, size, midDir * 0.66f, midDir * 0.76f, 0.0038f, 0.011f, 0.55f);

            DrawDiamondNode(strokeBuf, grooveBuf, jitterBuf, size, dir, 0.205f, 0.032f, 0.0040f);
            DrawDiamondNode(strokeBuf, grooveBuf, jitterBuf, size, dir, 0.46f, 0.036f, 0.0042f);
            DrawDiamondNode(strokeBuf, grooveBuf, jitterBuf, size, dir, 0.71f, 0.034f, 0.0040f);
        }
    }

    private static void DrawHexagramChords(
        float[] strokeBuf,
        float[] grooveBuf,
        float[] jitterBuf,
        int size,
        float innerR,
        float outerR)
    {
        for (int i = 0; i < 6; i++)
        {
            float a0 = (Mathf.PI * 2f / 6f) * i;
            float a1 = (Mathf.PI * 2f / 6f) * ((i + 1) % 6);
            float aMid = a0 + (Mathf.PI / 6f);

            Vector2 pInner0 = new Vector2(Mathf.Cos(a0), Mathf.Sin(a0)) * innerR;
            Vector2 pInner1 = new Vector2(Mathf.Cos(a1), Mathf.Sin(a1)) * innerR;
            Vector2 pOuterMid = new Vector2(Mathf.Cos(aMid), Mathf.Sin(aMid)) * outerR;

            BossFloorRuneRasterizer.DrawSegment(strokeBuf, grooveBuf, jitterBuf, size, pInner0, pOuterMid, 0.0034f, 0.010f, 0.52f);
            BossFloorRuneRasterizer.DrawSegment(strokeBuf, grooveBuf, jitterBuf, size, pOuterMid, pInner1, 0.0034f, 0.010f, 0.52f);
        }
    }

    private static void DrawDiamondNode(
        float[] strokeBuf,
        float[] grooveBuf,
        float[] jitterBuf,
        int size,
        Vector2 radial,
        float centerR,
        float radius,
        float sw)
    {
        Vector2 tangent = new Vector2(-radial.y, radial.x);
        Vector2 center = radial * centerR;
        Vector2 p0 = center + (radial * radius);
        Vector2 p1 = center + (tangent * (radius * 0.72f));
        Vector2 p2 = center - (radial * radius);
        Vector2 p3 = center - (tangent * (radius * 0.72f));
        float gw = sw * 2.6f;

        BossFloorRuneRasterizer.DrawSegment(strokeBuf, grooveBuf, jitterBuf, size, p0, p1, sw, gw, 0.48f);
        BossFloorRuneRasterizer.DrawSegment(strokeBuf, grooveBuf, jitterBuf, size, p1, p2, sw, gw, 0.48f);
        BossFloorRuneRasterizer.DrawSegment(strokeBuf, grooveBuf, jitterBuf, size, p2, p3, sw, gw, 0.48f);
        BossFloorRuneRasterizer.DrawSegment(strokeBuf, grooveBuf, jitterBuf, size, p3, p0, sw, gw, 0.48f);
    }

    private static void DrawOuterSealTeeth(
        float[] strokeBuf,
        float[] grooveBuf,
        float[] jitterBuf,
        int size,
        int toothCount)
    {
        for (int i = 0; i < toothCount; i++)
        {
            float angle = ((Mathf.PI * 2f) / toothCount) * i;
            Vector2 dir = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            BossFloorRuneRasterizer.DrawSegment(strokeBuf, grooveBuf, jitterBuf, size, dir * 0.928f, dir * OuterSealNormalizedRadius, 0.0046f, 0.012f, 0.50f);
        }
    }
}
