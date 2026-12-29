using System.Collections.Generic;
using UnityEngine;

public struct SlabCrackSegment
{
    public Vector2 A;
    public Vector2 B;
    public float HalfWidthA;
    public float HalfWidthB;
    public float DepthWeight;
    public float Length;
    public float Seed;
    public float MinX;
    public float MinZ;
    public float MaxX;
    public float MaxZ;
}

public class SlabFractureData
{
    public float SlabRadius;
    public int RimSegments;
    public float[] CraterRimRadii;
    public float[] OuterRimRadii;
    public float[] RootAnglesRad;
    public SlabCrackSegment[] Segments;
    public int GridResolution;
    public List<int>[] SpatialBuckets;
}

public static class ArenaSlabFractureLayout
{
    private const float TwoPi = 6.28318530718f;
    private const int DefaultRimSegments = 72;
    private const int DefaultGridResolution = 32;
    public const float DefaultSlabRadius = 22.5f;

    public static SlabFractureData BuildFractureData(float slabRadius, float[] rootAnglesRad)
    {
        float[] roots = ArenaSlabFractureBuilder.NormalizeRootAngles(rootAnglesRad);
        int rimCount = DefaultRimSegments;

        float[] craterRadii = ArenaSlabFractureBuilder.BuildJaggedCraterProfile(rimCount, roots);
        float[] outerRadii = ArenaSlabFractureBuilder.BuildNotchedOuterProfile(rimCount, slabRadius, roots);

        List<SlabCrackSegment> segments = new List<SlabCrackSegment>(320);
        ArenaSlabFractureBuilder.GenerateCrackNetwork(segments, slabRadius, craterRadii, roots);

        SlabFractureData data = new SlabFractureData();
        data.SlabRadius = slabRadius;
        data.RimSegments = rimCount;
        data.CraterRimRadii = craterRadii;
        data.OuterRimRadii = outerRadii;
        data.RootAnglesRad = roots;
        data.Segments = segments.ToArray();
        data.GridResolution = DefaultGridResolution;
        data.SpatialBuckets = ArenaSlabFractureBuilder.BuildSpatialBuckets(data.Segments, slabRadius, DefaultGridResolution);
        return data;
    }

    public static float EvaluateCraterRimRadiusAtAngle(SlabFractureData data, float angleRad)
    {
        return ArenaSlabFractureBuilder.SampleRingProfile(data.CraterRimRadii, angleRad);
    }

    public static float EvaluateOuterRimRadiusAtAngle(SlabFractureData data, float angleRad)
    {
        return ArenaSlabFractureBuilder.SampleRingProfile(data.OuterRimRadii, angleRad);
    }

    public static float EvaluateStoneMargin(SlabFractureData data, float x, float z)
    {
        if (data == null || data.CraterRimRadii == null)
        {
            return -10f;
        }

        float r = Mathf.Sqrt((x * x) + (z * z));
        if (r < 0.001f)
        {
            return -5.0f;
        }

        float ang = Mathf.Atan2(z, x);
        if (ang < 0f)
        {
            ang = ang + TwoPi;
        }

        float innerR = ArenaSlabFractureBuilder.SampleRingProfile(data.CraterRimRadii, ang);
        float outerR = ArenaSlabFractureBuilder.SampleRingProfile(data.OuterRimRadii, ang);

        float marginFromCrater = r - innerR;
        float marginFromOuter = outerR - r;
        if (marginFromCrater < marginFromOuter)
        {
            return marginFromCrater;
        }
        return marginFromOuter;
    }

    public static void EvaluateCrackField(
        SlabFractureData data,
        float x,
        float z,
        out float crackInterior,
        out float crackDepth,
        out float chipRim,
        out float creviceStain)
    {
        crackInterior = 0f;
        crackDepth = 0f;
        chipRim = 0f;
        creviceStain = 0f;

        if (data == null || data.SpatialBuckets == null || data.Segments == null)
        {
            return;
        }

        int grid = data.GridResolution;
        float invDiam = 1.0f / Mathf.Max(1f, data.SlabRadius * 2.0f);
        float u = (x * invDiam) + 0.5f;
        float v = (z * invDiam) + 0.5f;
        int cx = Mathf.Clamp(Mathf.FloorToInt(u * grid), 0, grid - 1);
        int cz = Mathf.Clamp(Mathf.FloorToInt(v * grid), 0, grid - 1);

        List<int> bucket = data.SpatialBuckets[(cz * grid) + cx];
        if (bucket == null || bucket.Count == 0)
        {
            return;
        }

        SlabCrackSegment[] segs = data.Segments;
        for (int i = 0; i < bucket.Count; i++)
        {
            EvaluateSegmentContribution(segs[bucket[i]], x, z, ref crackInterior, ref crackDepth, ref chipRim, ref creviceStain);
        }
    }

    private static void EvaluateSegmentContribution(
        SlabCrackSegment seg,
        float x,
        float z,
        ref float crackInterior,
        ref float crackDepth,
        ref float chipRim,
        ref float creviceStain)
    {
        if (x < seg.MinX || x > seg.MaxX || z < seg.MinZ || z > seg.MaxZ)
        {
            return;
        }

        float abx = seg.B.x - seg.A.x;
        float abz = seg.B.y - seg.A.y;
        float lenSq = (abx * abx) + (abz * abz);
        if (lenSq < 0.00001f)
        {
            return;
        }

        float t = (((x - seg.A.x) * abx) + ((z - seg.A.y) * abz)) / lenSq;
        if (t < 0f)
        {
            t = 0f;
        }
        else if (t > 1f)
        {
            t = 1f;
        }

        float px = seg.A.x + (abx * t);
        float pz = seg.A.y + (abz * t);
        float dx = x - px;
        float dz = z - pz;
        float dist = Mathf.Sqrt((dx * dx) + (dz * dz));

        // Sharp brittle jagged edge displacement (2D spatial noise, zero round caterpillar beading)
        float jagNoise = (SpatialHashNoise((x * 3.4f) + (seg.Seed * 19.0f), (z * 3.4f) + (seg.Seed * 7.0f)) - 0.5f) * 0.52f
            + (SpatialHashNoise((x * 9.2f) + (seg.Seed * 31.0f), (z * 9.2f) + (seg.Seed * 13.0f)) - 0.5f) * 0.34f;
        float baseHalfW = Mathf.Lerp(seg.HalfWidthA, seg.HalfWidthB, t);
        float localHalfW = Mathf.Max(0.005f, baseHalfW * (0.86f + jagNoise));

        if (t > 0.88f && seg.HalfWidthB < 0.025f)
        {
            float tipPinch = 1.0f - SmoothStep(0.88f, 1.0f, t);
            localHalfW = localHalfW * Mathf.Max(0.15f, tipPinch);
        }

        float aa = 0.018f;
        float inside = 1.0f - SmoothStep(localHalfW - aa, localHalfW + aa, dist);
        float weightedDepth = inside * seg.DepthWeight;

        if (inside > crackInterior)
        {
            crackInterior = inside;
        }
        if (weightedDepth > crackDepth)
        {
            crackDepth = weightedDepth;
        }

        float rimOuter = (localHalfW * 2.35f) + 0.055f;
        if (dist >= localHalfW * 0.75f && dist < rimOuter)
        {
            float rimT = 1.0f - ((dist - (localHalfW * 0.75f)) / Mathf.Max(0.01f, rimOuter - (localHalfW * 0.75f)));
            float rimVal = rimT * rimT * seg.DepthWeight;
            if (rimVal > chipRim)
            {
                chipRim = rimVal;
            }
        }

        float stainOuter = (localHalfW * 4.5f) + 0.18f;
        if (dist < stainOuter)
        {
            float sT = 1.0f - (dist / stainOuter);
            float stainVal = sT * sT * (0.45f + (seg.DepthWeight * 0.55f));
            if (stainVal > creviceStain)
            {
                creviceStain = stainVal;
            }
        }
    }

    private static float SmoothStep(float edge0, float edge1, float x)
    {
        float t = Mathf.Clamp01((x - edge0) / Mathf.Max(0.0001f, edge1 - edge0));
        return t * t * (3f - (2f * t));
    }

    private static float SpatialHashNoise(float x, float z)
    {
        int ix = Mathf.FloorToInt(x);
        int iz = Mathf.FloorToInt(z);
        float fx = x - ix;
        float fz = z - iz;
        float ux = fx * fx * (3.0f - (2.0f * fx));
        float uz = fz * fz * (3.0f - (2.0f * fz));

        float a = GridHash(ix, iz);
        float b = GridHash(ix + 1, iz);
        float c = GridHash(ix, iz + 1);
        float d = GridHash(ix + 1, iz + 1);
        return Mathf.Lerp(Mathf.Lerp(a, b, ux), Mathf.Lerp(c, d, ux), uz);
    }

    private static float GridHash(int x, int z)
    {
        float v = Mathf.Sin((x * 127.1f) + (z * 311.7f)) * 43758.5453f;
        return v - Mathf.Floor(v);
    }
}
