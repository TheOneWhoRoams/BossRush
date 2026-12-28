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

        // 1. Concentric geometric framing rings & bold outer crimson blast seal
        DrawRing(strokeBuffer, grooveBuffer, jitterBuffer, size, 0.11f, 0.0065f, 0.017f, 0.5f);
        DrawRing(strokeBuffer, grooveBuffer, jitterBuffer, size, 0.145f, 0.0042f, 0.012f, 0.5f);

        DrawRing(strokeBuffer, grooveBuffer, jitterBuffer, size, 0.26f, 0.0040f, 0.011f, 0.5f);
        DrawRing(strokeBuffer, grooveBuffer, jitterBuffer, size, 0.40f, 0.0046f, 0.013f, 0.5f);

        DrawRing(strokeBuffer, grooveBuffer, jitterBuffer, size, 0.52f, 0.0040f, 0.011f, 0.5f);
        DrawRing(strokeBuffer, grooveBuffer, jitterBuffer, size, 0.66f, 0.0048f, 0.013f, 0.5f);

        DrawRing(strokeBuffer, grooveBuffer, jitterBuffer, size, 0.76f, 0.0040f, 0.011f, 0.5f);
        DrawRing(strokeBuffer, grooveBuffer, jitterBuffer, size, 0.89f, 0.0045f, 0.012f, 0.5f);

        // Bold double outer containment seal right at OuterSealNormalizedRadius (0.96)
        DrawRing(strokeBuffer, grooveBuffer, jitterBuffer, size, 0.928f, 0.0062f, 0.016f, 0.48f);
        DrawRing(strokeBuffer, grooveBuffer, jitterBuffer, size, OuterSealNormalizedRadius, 0.0085f, 0.022f, 0.5f);

        // 2. Six-fold radial ley lines (aligned with tree roots) + secondary channels & diamond nodes
        DrawRadialLeyNetwork(strokeBuffer, grooveBuffer, jitterBuffer, size);

        // 3. Interlaced arcane hexagram chords across mid-ring
        DrawHexagramChords(strokeBuffer, grooveBuffer, jitterBuffer, size, 0.40f, 0.76f);

        // 4. Three concentric rings of sharp angular arcane glyphs
        DrawGlyphRing(strokeBuffer, grooveBuffer, jitterBuffer, size, 0.33f, 0.048f, 12, 0.0046f, 11);
        DrawGlyphRing(strokeBuffer, grooveBuffer, jitterBuffer, size, 0.59f, 0.052f, 24, 0.0044f, 29);
        DrawGlyphRing(strokeBuffer, grooveBuffer, jitterBuffer, size, 0.825f, 0.048f, 36, 0.0042f, 47);

        // 5. Outer seal boundary chevron teeth (36 crisp ticks bridging 0.928 -> 0.96)
        DrawOuterSealTeeth(strokeBuffer, grooveBuffer, jitterBuffer, size, 36);

        // Pack into RGBA32 texture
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

    private static void DrawRadialLeyNetwork(
        float[] strokeBuf,
        float[] grooveBuf,
        float[] jitterBuf,
        int size)
    {
        for (int i = 0; i < 6; i++)
        {
            float angle = (Mathf.PI * 2f / 6f) * i;
            Vector2 dir = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));

            // Primary bold radial channel from inner collar to outer seal
            DrawSegment(strokeBuf, grooveBuf, jitterBuf, size, dir * 0.145f, dir * 0.928f, 0.0052f, 0.014f, 0.45f);

            // Secondary midway radial channel + diamond nodes
            float midAngle = angle + (Mathf.PI / 6f);
            Vector2 midDir = new Vector2(Mathf.Cos(midAngle), Mathf.Sin(midAngle));
            DrawSegment(strokeBuf, grooveBuf, jitterBuf, size, midDir * 0.145f, midDir * 0.26f, 0.0038f, 0.011f, 0.55f);
            DrawSegment(strokeBuf, grooveBuf, jitterBuf, size, midDir * 0.40f, midDir * 0.52f, 0.0038f, 0.011f, 0.55f);
            DrawSegment(strokeBuf, grooveBuf, jitterBuf, size, midDir * 0.66f, midDir * 0.76f, 0.0038f, 0.011f, 0.55f);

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

            DrawSegment(strokeBuf, grooveBuf, jitterBuf, size, pInner0, pOuterMid, 0.0034f, 0.010f, 0.52f);
            DrawSegment(strokeBuf, grooveBuf, jitterBuf, size, pOuterMid, pInner1, 0.0034f, 0.010f, 0.52f);
        }
    }

    private static void DrawGlyphRing(
        float[] strokeBuf,
        float[] grooveBuf,
        float[] jitterBuf,
        int size,
        float ringRadius,
        float glyphHalfHeight,
        int glyphCount,
        float strokeWidth,
        int seedOffset)
    {
        float glyphHalfWidth = glyphHalfHeight * 0.62f;
        float grooveWidth = strokeWidth * 2.65f;

        for (int i = 0; i < glyphCount; i++)
        {
            float angle = ((Mathf.PI * 2f) / glyphCount) * (i + 0.5f);
            Vector2 radial = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            Vector2 tangent = new Vector2(-radial.y, radial.x);
            Vector2 center = radial * ringRadius;

            int patternId = (i * 7 + seedOffset) % 8;
            float jitter = 0.25f + (((i * 19 + seedOffset * 3) % 10) * 0.055f);

            DrawSingleArcaneGlyph(
                strokeBuf,
                grooveBuf,
                jitterBuf,
                size,
                center,
                radial,
                tangent,
                glyphHalfHeight,
                glyphHalfWidth,
                strokeWidth,
                grooveWidth,
                jitter,
                patternId
            );
        }
    }

    private static void DrawSingleArcaneGlyph(
        float[] strokeBuf,
        float[] grooveBuf,
        float[] jitterBuf,
        int size,
        Vector2 center,
        Vector2 radial,
        Vector2 tangent,
        float hh,
        float hw,
        float sw,
        float gw,
        float jitter,
        int patternId)
    {
        Vector2 top = center + (radial * hh);
        Vector2 bot = center - (radial * hh);
        Vector2 left = center - (tangent * hw);
        Vector2 right = center + (tangent * hw);
        Vector2 topL = top - (tangent * hw);
        Vector2 topR = top + (tangent * hw);
        Vector2 botL = bot - (tangent * hw);
        Vector2 botR = bot + (tangent * hw);
        Vector2 midUp = center + (radial * (hh * 0.35f));
        Vector2 midDn = center - (radial * (hh * 0.35f));

        if (patternId == 0)
        {
            // Spearhead rune (Algiz-style)
            DrawSegment(strokeBuf, grooveBuf, jitterBuf, size, bot, top, sw, gw, jitter);
            DrawSegment(strokeBuf, grooveBuf, jitterBuf, size, center, topL, sw, gw, jitter);
            DrawSegment(strokeBuf, grooveBuf, jitterBuf, size, center, topR, sw, gw, jitter);
        }
        else if (patternId == 1)
        {
            // Split fang rune (Ansuz-style)
            DrawSegment(strokeBuf, grooveBuf, jitterBuf, size, botL, topL, sw, gw, jitter);
            DrawSegment(strokeBuf, grooveBuf, jitterBuf, size, topL, right, sw, gw, jitter);
            DrawSegment(strokeBuf, grooveBuf, jitterBuf, size, center - (tangent * hw), botR, sw, gw, jitter);
        }
        else if (patternId == 2)
        {
            // Diamond sigil (Ingwaz-style)
            DrawSegment(strokeBuf, grooveBuf, jitterBuf, size, top, right, sw, gw, jitter);
            DrawSegment(strokeBuf, grooveBuf, jitterBuf, size, right, bot, sw, gw, jitter);
            DrawSegment(strokeBuf, grooveBuf, jitterBuf, size, bot, left, sw, gw, jitter);
            DrawSegment(strokeBuf, grooveBuf, jitterBuf, size, left, top, sw, gw, jitter);
        }
        else if (patternId == 3)
        {
            // Hourglass ward (Dagaz-style)
            DrawSegment(strokeBuf, grooveBuf, jitterBuf, size, botL, topL, sw, gw, jitter);
            DrawSegment(strokeBuf, grooveBuf, jitterBuf, size, botR, topR, sw, gw, jitter);
            DrawSegment(strokeBuf, grooveBuf, jitterBuf, size, botL, topR, sw, gw, jitter);
            DrawSegment(strokeBuf, grooveBuf, jitterBuf, size, topL, botR, sw, gw, jitter);
        }
        else if (patternId == 4)
        {
            // Lightning cleft (Sowilo-style)
            DrawSegment(strokeBuf, grooveBuf, jitterBuf, size, topR, midUp - (tangent * (hw * 0.65f)), sw, gw, jitter);
            DrawSegment(strokeBuf, grooveBuf, jitterBuf, size, midUp - (tangent * (hw * 0.65f)), midDn + (tangent * (hw * 0.65f)), sw, gw, jitter);
            DrawSegment(strokeBuf, grooveBuf, jitterBuf, size, midDn + (tangent * (hw * 0.65f)), botL, sw, gw, jitter);
        }
        else if (patternId == 5)
        {
            // Twin chevron arrow (Tiwaz-style)
            DrawSegment(strokeBuf, grooveBuf, jitterBuf, size, bot, top, sw, gw, jitter);
            DrawSegment(strokeBuf, grooveBuf, jitterBuf, size, top, midUp - (tangent * hw), sw, gw, jitter);
            DrawSegment(strokeBuf, grooveBuf, jitterBuf, size, top, midUp + (tangent * hw), sw, gw, jitter);
            DrawSegment(strokeBuf, grooveBuf, jitterBuf, size, left * 0.5f + center * 0.5f, right * 0.5f + center * 0.5f, sw, gw, jitter);
        }
        else if (patternId == 6)
        {
            // Crossed stave (Hagalaz-style)
            DrawSegment(strokeBuf, grooveBuf, jitterBuf, size, botL, topL, sw, gw, jitter);
            DrawSegment(strokeBuf, grooveBuf, jitterBuf, size, botR, topR, sw, gw, jitter);
            DrawSegment(strokeBuf, grooveBuf, jitterBuf, size, midUp - (tangent * hw), midDn + (tangent * hw), sw, gw, jitter);
        }
        else
        {
            // Arcane trident / ward fork
            DrawSegment(strokeBuf, grooveBuf, jitterBuf, size, bot, midUp, sw, gw, jitter);
            DrawSegment(strokeBuf, grooveBuf, jitterBuf, size, topL, midDn, sw, gw, jitter);
            DrawSegment(strokeBuf, grooveBuf, jitterBuf, size, topR, midDn, sw, gw, jitter);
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

        DrawSegment(strokeBuf, grooveBuf, jitterBuf, size, p0, p1, sw, gw, 0.48f);
        DrawSegment(strokeBuf, grooveBuf, jitterBuf, size, p1, p2, sw, gw, 0.48f);
        DrawSegment(strokeBuf, grooveBuf, jitterBuf, size, p2, p3, sw, gw, 0.48f);
        DrawSegment(strokeBuf, grooveBuf, jitterBuf, size, p3, p0, sw, gw, 0.48f);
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
            DrawSegment(strokeBuf, grooveBuf, jitterBuf, size, dir * 0.928f, dir * OuterSealNormalizedRadius, 0.0046f, 0.012f, 0.50f);
        }
    }

    private static void DrawRing(
        float[] strokeBuf,
        float[] grooveBuf,
        float[] jitterBuf,
        int size,
        float radiusNorm,
        float halfStrokeWidth,
        float halfGrooveWidth,
        float jitterValue)
    {
        float halfSize = size * 0.5f;
        float rPx = radiusNorm * halfSize;
        float strokePx = Mathf.Max(1.0f, halfStrokeWidth * halfSize);
        float groovePx = Mathf.Max(strokePx + 1.5f, halfGrooveWidth * halfSize);
        float minR = rPx - groovePx - 2f;
        float maxR = rPx + groovePx + 2f;
        float minRSq = Mathf.Max(0f, minR) * Mathf.Max(0f, minR);
        float maxRSq = maxR * maxR;

        int minCoord = Mathf.Clamp(Mathf.FloorToInt(halfSize - maxR), 0, size - 1);
        int maxCoord = Mathf.Clamp(Mathf.CeilToInt(halfSize + maxR), 0, size - 1);

        for (int y = minCoord; y <= maxCoord; y++)
        {
            float dy = (y + 0.5f) - halfSize;
            float dySq = dy * dy;
            int rowOffset = y * size;

            for (int x = minCoord; x <= maxCoord; x++)
            {
                float dx = (x + 0.5f) - halfSize;
                float dSq = (dx * dx) + dySq;
                if (dSq < minRSq || dSq > maxRSq)
                {
                    continue;
                }

                float distToRing = Mathf.Abs(Mathf.Sqrt(dSq) - rPx);
                WriteStrokeSample(strokeBuf, grooveBuf, jitterBuf, rowOffset + x, distToRing, strokePx, groovePx, jitterValue);
            }
        }
    }

    private static void DrawSegment(
        float[] strokeBuf,
        float[] grooveBuf,
        float[] jitterBuf,
        int size,
        Vector2 aNorm,
        Vector2 bNorm,
        float halfStrokeWidth,
        float halfGrooveWidth,
        float jitterValue)
    {
        float halfSize = size * 0.5f;
        float ax = (aNorm.x * halfSize) + halfSize;
        float ay = (aNorm.y * halfSize) + halfSize;
        float bx = (bNorm.x * halfSize) + halfSize;
        float by = (bNorm.y * halfSize) + halfSize;

        float strokePx = Mathf.Max(1.0f, halfStrokeWidth * halfSize);
        float groovePx = Mathf.Max(strokePx + 1.5f, halfGrooveWidth * halfSize);
        float pad = groovePx + 2f;

        int minX = Mathf.Clamp(Mathf.FloorToInt(Mathf.Min(ax, bx) - pad), 0, size - 1);
        int maxX = Mathf.Clamp(Mathf.CeilToInt(Mathf.Max(ax, bx) + pad), 0, size - 1);
        int minY = Mathf.Clamp(Mathf.FloorToInt(Mathf.Min(ay, by) - pad), 0, size - 1);
        int maxY = Mathf.Clamp(Mathf.CeilToInt(Mathf.Max(ay, by) + pad), 0, size - 1);

        float abx = bx - ax;
        float aby = by - ay;
        float abLenSq = (abx * abx) + (aby * aby);

        for (int y = minY; y <= maxY; y++)
        {
            float py = y + 0.5f;
            float apy = py - ay;
            int rowOffset = y * size;

            for (int x = minX; x <= maxX; x++)
            {
                float px = x + 0.5f;
                float apx = px - ax;

                float t = 0f;
                if (abLenSq > 0.0001f)
                {
                    t = Mathf.Clamp01(((apx * abx) + (apy * aby)) / abLenSq);
                }

                float cx = ax + (abx * t);
                float cy = ay + (aby * t);
                float dx = px - cx;
                float dy = py - cy;
                float dist = Mathf.Sqrt((dx * dx) + (dy * dy));

                if (dist <= groovePx + 1.5f)
                {
                    WriteStrokeSample(strokeBuf, grooveBuf, jitterBuf, rowOffset + x, dist, strokePx, groovePx, jitterValue);
                }
            }
        }
    }

    private static void WriteStrokeSample(
        float[] strokeBuf,
        float[] grooveBuf,
        float[] jitterBuf,
        int idx,
        float dist,
        float strokePx,
        float groovePx,
        float jitterValue)
    {
        float stroke = 1f - SmoothStep(strokePx - 1.1f, strokePx + 1.1f, dist);
        float groove = 1f - SmoothStep(strokePx * 0.4f, groovePx, dist);

        if (stroke > strokeBuf[idx])
        {
            strokeBuf[idx] = stroke;
            jitterBuf[idx] = jitterValue;
        }

        if (groove > grooveBuf[idx])
        {
            grooveBuf[idx] = groove;
        }
    }

    private static float SmoothStep(float edge0, float edge1, float x)
    {
        if (edge1 <= edge0)
        {
            if (x < edge0)
            {
                return 0f;
            }
            return 1f;
        }

        float t = Mathf.Clamp01((x - edge0) / (edge1 - edge0));
        return t * t * (3f - (2f * t));
    }
}
