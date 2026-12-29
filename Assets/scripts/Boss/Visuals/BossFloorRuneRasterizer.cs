using UnityEngine;

public static class BossFloorRuneRasterizer
{
    public static void DrawGlyphRing(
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

    public static void DrawRing(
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

    public static void DrawSegment(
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
            DrawSegment(strokeBuf, grooveBuf, jitterBuf, size, bot, top, sw, gw, jitter);
            DrawSegment(strokeBuf, grooveBuf, jitterBuf, size, center, topL, sw, gw, jitter);
            DrawSegment(strokeBuf, grooveBuf, jitterBuf, size, center, topR, sw, gw, jitter);
        }
        else if (patternId == 1)
        {
            DrawSegment(strokeBuf, grooveBuf, jitterBuf, size, botL, topL, sw, gw, jitter);
            DrawSegment(strokeBuf, grooveBuf, jitterBuf, size, topL, right, sw, gw, jitter);
            DrawSegment(strokeBuf, grooveBuf, jitterBuf, size, center - (tangent * hw), botR, sw, gw, jitter);
        }
        else if (patternId == 2)
        {
            DrawSegment(strokeBuf, grooveBuf, jitterBuf, size, top, right, sw, gw, jitter);
            DrawSegment(strokeBuf, grooveBuf, jitterBuf, size, right, bot, sw, gw, jitter);
            DrawSegment(strokeBuf, grooveBuf, jitterBuf, size, bot, left, sw, gw, jitter);
            DrawSegment(strokeBuf, grooveBuf, jitterBuf, size, left, top, sw, gw, jitter);
        }
        else if (patternId == 3)
        {
            DrawSegment(strokeBuf, grooveBuf, jitterBuf, size, botL, topL, sw, gw, jitter);
            DrawSegment(strokeBuf, grooveBuf, jitterBuf, size, botR, topR, sw, gw, jitter);
            DrawSegment(strokeBuf, grooveBuf, jitterBuf, size, botL, topR, sw, gw, jitter);
            DrawSegment(strokeBuf, grooveBuf, jitterBuf, size, topL, botR, sw, gw, jitter);
        }
        else if (patternId == 4)
        {
            DrawSegment(strokeBuf, grooveBuf, jitterBuf, size, topR, midUp - (tangent * (hw * 0.65f)), sw, gw, jitter);
            DrawSegment(strokeBuf, grooveBuf, jitterBuf, size, midUp - (tangent * (hw * 0.65f)), midDn + (tangent * (hw * 0.65f)), sw, gw, jitter);
            DrawSegment(strokeBuf, grooveBuf, jitterBuf, size, midDn + (tangent * (hw * 0.65f)), botL, sw, gw, jitter);
        }
        else if (patternId == 5)
        {
            DrawSegment(strokeBuf, grooveBuf, jitterBuf, size, bot, top, sw, gw, jitter);
            DrawSegment(strokeBuf, grooveBuf, jitterBuf, size, top, midUp - (tangent * hw), sw, gw, jitter);
            DrawSegment(strokeBuf, grooveBuf, jitterBuf, size, top, midUp + (tangent * hw), sw, gw, jitter);
            DrawSegment(strokeBuf, grooveBuf, jitterBuf, size, (left * 0.5f) + (center * 0.5f), (right * 0.5f) + (center * 0.5f), sw, gw, jitter);
        }
        else if (patternId == 6)
        {
            DrawSegment(strokeBuf, grooveBuf, jitterBuf, size, botL, topL, sw, gw, jitter);
            DrawSegment(strokeBuf, grooveBuf, jitterBuf, size, botR, topR, sw, gw, jitter);
            DrawSegment(strokeBuf, grooveBuf, jitterBuf, size, midUp - (tangent * hw), midDn + (tangent * hw), sw, gw, jitter);
        }
        else
        {
            DrawSegment(strokeBuf, grooveBuf, jitterBuf, size, bot, midUp, sw, gw, jitter);
            DrawSegment(strokeBuf, grooveBuf, jitterBuf, size, topL, midDn, sw, gw, jitter);
            DrawSegment(strokeBuf, grooveBuf, jitterBuf, size, topR, midDn, sw, gw, jitter);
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
