using System.Collections.Generic;
using UnityEngine;

public static class ArenaSlabFractureBuilder
{
    private const float TwoPi = 6.28318530718f;

    public static float[] NormalizeRootAngles(float[] rawAngles)
    {
        if (rawAngles == null || rawAngles.Length == 0)
        {
            float[] fallback = new float[6];
            for (int i = 0; i < 6; i++)
            {
                fallback[i] = ((float)i / 6f) * TwoPi;
            }
            return fallback;
        }

        float[] sorted = new float[rawAngles.Length];
        for (int i = 0; i < rawAngles.Length; i++)
        {
            float a = rawAngles[i] % TwoPi;
            if (a < 0f)
            {
                a = a + TwoPi;
            }
            sorted[i] = a;
        }

        for (int i = 1; i < sorted.Length; i++)
        {
            float key = sorted[i];
            int j = i - 1;
            while (j >= 0 && sorted[j] > key)
            {
                sorted[j + 1] = sorted[j];
                j = j - 1;
            }
            sorted[j + 1] = key;
        }

        return sorted;
    }

    public static float[] BuildJaggedCraterProfile(int segments, float[] roots)
    {
        float[] radii = new float[segments];
        int rootCount = roots.Length;

        float[] pocketAngles = new float[4];
        float[] pocketDepths = new float[4];
        pocketAngles[0] = roots[0] + 0.42f;
        pocketDepths[0] = 2.45f;
        pocketAngles[1] = roots[2 % rootCount] + 0.36f;
        pocketDepths[1] = 3.25f;
        pocketAngles[2] = roots[4 % rootCount] - 0.34f;
        pocketDepths[2] = 2.30f;
        pocketAngles[3] = roots[5 % rootCount] + 0.50f;
        pocketDepths[3] = 2.85f;

        for (int i = 0; i < segments; i++)
        {
            float ang = ((float)i / segments) * TwoPi;
            float r = 5.55f;

            for (int k = 0; k < rootCount; k++)
            {
                float dAng = Mathf.Abs(ShortestAngleDelta(ang, roots[k]));
                float coneWidth = 0.26f + (Hash01((k * 17) + 3) * 0.08f);
                if (dAng < coneWidth)
                {
                    float sharpV = 1.0f - (dAng / coneWidth);
                    float rootTear = sharpV * sharpV * (2.85f + (Hash01((k * 29) + 7) * 1.55f));
                    r = r + rootTear;
                }
            }

            for (int p = 0; p < pocketAngles.Length; p++)
            {
                float dAng = Mathf.Abs(ShortestAngleDelta(ang, pocketAngles[p]));
                if (dAng < 0.38f)
                {
                    float blockFactor = 1.0f - (dAng / 0.38f);
                    if (blockFactor > 0.32f)
                    {
                        r = r + (pocketDepths[p] * Mathf.Min(1.0f, blockFactor * 1.35f));
                    }
                }
            }

            float stepBlock = HashSigned(((i / 2) * 31) + 11) * 0.55f;
            float sharpTooth = HashSigned((i * 53) + 19) * 0.38f;
            r = Mathf.Clamp(r + stepBlock + sharpTooth, 4.85f, 10.25f);
            radii[i] = r;
        }

        return radii;
    }

    public static float[] BuildNotchedOuterProfile(int segments, float slabRadius, float[] roots)
    {
        float[] radii = new float[segments];
        int rootCount = roots.Length;

        for (int i = 0; i < segments; i++)
        {
            float ang = ((float)i / segments) * TwoPi;
            float r = slabRadius;

            for (int k = 0; k < rootCount; k++)
            {
                float dAng = Mathf.Abs(ShortestAngleDelta(ang, roots[k]));
                float notchHalf = 0.062f;
                if (dAng < notchHalf)
                {
                    float t = 1.0f - (dAng / notchHalf);
                    r = r - (t * (0.75f + (Hash01((k * 41) + 5) * 0.55f)));
                }
            }

            radii[i] = r;
        }

        return radii;
    }

    public static void GenerateCrackNetwork(
        List<SlabCrackSegment> output,
        float slabRadius,
        float[] craterRadii,
        float[] roots)
    {
        ArenaSlabCrackGenerator.GenerateCrackNetwork(output, slabRadius, craterRadii, roots);
    }

    public static List<int>[] BuildSpatialBuckets(SlabCrackSegment[] segs, float slabRadius, int grid)
    {
        List<int>[] buckets = new List<int>[grid * grid];
        float invDiam = 1.0f / Mathf.Max(1f, slabRadius * 2.0f);

        for (int i = 0; i < segs.Length; i++)
        {
            SlabCrackSegment seg = segs[i];
            int minCx = Mathf.Clamp(Mathf.FloorToInt(((seg.MinX * invDiam) + 0.5f) * grid), 0, grid - 1);
            int maxCx = Mathf.Clamp(Mathf.FloorToInt(((seg.MaxX * invDiam) + 0.5f) * grid), 0, grid - 1);
            int minCz = Mathf.Clamp(Mathf.FloorToInt(((seg.MinZ * invDiam) + 0.5f) * grid), 0, grid - 1);
            int maxCz = Mathf.Clamp(Mathf.FloorToInt(((seg.MaxZ * invDiam) + 0.5f) * grid), 0, grid - 1);

            for (int cz = minCz; cz <= maxCz; cz++)
            {
                for (int cx = minCx; cx <= maxCx; cx++)
                {
                    int idx = (cz * grid) + cx;
                    if (buckets[idx] == null)
                    {
                        buckets[idx] = new List<int>(8);
                    }
                    buckets[idx].Add(i);
                }
            }
        }

        return buckets;
    }

    public static float SampleRingProfile(float[] profile, float angleRad)
    {
        int count = profile.Length;
        float norm = angleRad % TwoPi;
        if (norm < 0f)
        {
            norm = norm + TwoPi;
        }

        float fIdx = (norm / TwoPi) * count;
        int i0 = Mathf.FloorToInt(fIdx) % count;
        int i1 = (i0 + 1) % count;
        float frac = fIdx - Mathf.Floor(fIdx);
        return Mathf.Lerp(profile[i0], profile[i1], frac);
    }

    public static float ShortestAngleDelta(float a, float b)
    {
        float diff = (a - b) % TwoPi;
        if (diff > Mathf.PI)
        {
            diff = diff - TwoPi;
        }
        if (diff < -Mathf.PI)
        {
            diff = diff + TwoPi;
        }
        return diff;
    }

    public static float Hash01(int seed)
    {
        float val = Mathf.Sin((seed * 127.1f) + 311.7f) * 43758.5453f;
        return val - Mathf.Floor(val);
    }

    public static float HashSigned(int seed)
    {
        return (Hash01(seed) * 2.0f) - 1.0f;
    }
}
