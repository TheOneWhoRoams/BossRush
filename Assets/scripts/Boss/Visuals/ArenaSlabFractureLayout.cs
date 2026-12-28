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
        float[] roots = NormalizeRootAngles(rootAnglesRad);
        int rimCount = DefaultRimSegments;

        float[] craterRadii = BuildJaggedCraterProfile(rimCount, roots);
        float[] outerRadii = BuildNotchedOuterProfile(rimCount, slabRadius, roots);

        List<SlabCrackSegment> segments = new List<SlabCrackSegment>(320);
        GenerateCrackNetwork(segments, slabRadius, rimCount, craterRadii, roots);

        SlabFractureData data = new SlabFractureData();
        data.SlabRadius = slabRadius;
        data.RimSegments = rimCount;
        data.CraterRimRadii = craterRadii;
        data.OuterRimRadii = outerRadii;
        data.RootAnglesRad = roots;
        data.Segments = segments.ToArray();
        data.GridResolution = DefaultGridResolution;
        data.SpatialBuckets = BuildSpatialBuckets(data.Segments, slabRadius, DefaultGridResolution);
        return data;
    }

    public static float EvaluateCraterRimRadiusAtAngle(SlabFractureData data, float angleRad)
    {
        return SampleRingProfile(data.CraterRimRadii, angleRad);
    }

    public static float EvaluateOuterRimRadiusAtAngle(SlabFractureData data, float angleRad)
    {
        return SampleRingProfile(data.OuterRimRadii, angleRad);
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

        float innerR = SampleRingProfile(data.CraterRimRadii, ang);
        float outerR = SampleRingProfile(data.OuterRimRadii, ang);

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
            SlabCrackSegment seg = segs[bucket[i]];
            if (x < seg.MinX || x > seg.MaxX || z < seg.MinZ || z > seg.MaxZ)
            {
                continue;
            }

            float abx = seg.B.x - seg.A.x;
            float abz = seg.B.y - seg.A.y;
            float lenSq = (abx * abx) + (abz * abz);
            if (lenSq < 0.00001f)
            {
                continue;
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

            // Sharp brittle jagged edge displacement (2D spatial noise, zero round caterpillar beading!)
            float jagNoise = (SpatialHashNoise((x * 3.4f) + (seg.Seed * 19.0f), (z * 3.4f) + (seg.Seed * 7.0f)) - 0.5f) * 0.52f
                + (SpatialHashNoise((x * 9.2f) + (seg.Seed * 31.0f), (z * 9.2f) + (seg.Seed * 13.0f)) - 0.5f) * 0.34f;
            float baseHalfW = Mathf.Lerp(seg.HalfWidthA, seg.HalfWidthB, t);
            float localHalfW = Mathf.Max(0.005f, baseHalfW * (0.86f + jagNoise));

            // Pinch segment ends to crisp sharp points instead of blunt round bulbs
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
    }

    private static float[] BuildJaggedCraterProfile(int segments, float[] roots)
    {
        float[] radii = new float[segments];
        int rootCount = roots.Length;

        // Asymmetric broken slab shelf pockets: 4 sectors snapped wider outward for dramatic uneven impact destruction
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

            // Sharp V-tear cutouts where each of the 6 giant tree roots erupted upward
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

            // Asymmetric snapped-off inner stone slab blocks (stepped angular corners, not smooth waves)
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

            // Crisp jagged fracture teeth along the snapped stone cliff
            float stepBlock = HashSigned(((i / 2) * 31) + 11) * 0.55f;
            float sharpTooth = HashSigned((i * 53) + 19) * 0.38f;
            r = Mathf.Clamp(r + stepBlock + sharpTooth, 4.85f, 10.25f);
            radii[i] = r;
        }

        return radii;
    }

    private static float[] BuildNotchedOuterProfile(int segments, float slabRadius, float[] roots)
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

    private static void GenerateCrackNetwork(
        List<SlabCrackSegment> output,
        float slabRadius,
        int rimSegments,
        float[] craterRadii,
        float[] roots)
    {
        int seedCounter = 100;
        List<Vector2> primaryMidPoints = new List<Vector2>(40);
        List<float> primaryMidAngles = new List<float>(40);
        List<float> primaryMidWidths = new List<float>(40);

        // Tier 0: 6 Major Root Fault Fractures starting cleanly inside the blown-out crater tips (zero blunt start caps!)
        for (int i = 0; i < roots.Length; i++)
        {
            seedCounter = seedCounter + 17;
            float ang = roots[i] + (HashSigned(seedCounter + 3) * 0.045f);
            float startR = Mathf.Max(4.2f, SampleRingProfile(craterRadii, ang) - 0.85f);
            float endR;
            if (i == 1 || i == 4)
            {
                endR = slabRadius - (2.2f + (Hash01(seedCounter + 9) * 2.4f));
            }
            else
            {
                endR = slabRadius + 0.15f;
            }

            float startHalfW = 0.145f + (Hash01(seedCounter + 5) * 0.045f);
            float endHalfW = 0.016f;
            if (endR > slabRadius - 0.5f)
            {
                endHalfW = 0.042f;
            }

            AddJaggedBranch(
                output,
                PolarToXZ(ang, startR),
                PolarToXZ(ang + (HashSigned(seedCounter + 11) * 0.07f), endR),
                startHalfW,
                endHalfW,
                1.0f,
                0.76f,
                8,
                seedCounter,
                primaryMidPoints,
                primaryMidAngles,
                primaryMidWidths
            );
        }

        // Tier 1: 14 Primary Impact Radial Fractures starting deep inside jagged crater corners
        int radialCount = 14;
        for (int i = 0; i < radialCount; i++)
        {
            seedCounter = seedCounter + 23;
            float baseAng = (((float)i + 0.5f) / radialCount) * TwoPi;
            float ang = baseAng + (HashSigned(seedCounter + 2) * 0.14f);

            // Avoid overlapping directly on top of a root fault crack
            bool tooCloseToRoot = false;
            for (int r = 0; r < roots.Length; r++)
            {
                if (Mathf.Abs(ShortestAngleDelta(ang, roots[r])) < 0.12f)
                {
                    tooCloseToRoot = true;
                    break;
                }
            }
            if (tooCloseToRoot == true)
            {
                ang = ang + 0.14f;
            }

            float startR = Mathf.Max(4.2f, SampleRingProfile(craterRadii, ang) - 0.75f);
            float length = 5.8f + (Hash01(seedCounter + 7) * 9.8f);
            float endR = Mathf.Min(slabRadius - 0.55f, startR + length);
            float startHalfW = 0.095f + (Hash01(seedCounter + 13) * 0.055f);

            AddJaggedBranch(
                output,
                PolarToXZ(ang, startR),
                PolarToXZ(ang + (HashSigned(seedCounter + 19) * 0.15f), endR),
                startHalfW,
                0.008f,
                0.92f,
                0.64f,
                7,
                seedCounter,
                primaryMidPoints,
                primaryMidAngles,
                primaryMidWidths
            );
        }

        // Tier 2: Secondary Brittle Forks splitting off Primary/Root cracks at sharp 28..62 deg angles
        for (int i = 0; i < primaryMidPoints.Count; i++)
        {
            seedCounter = seedCounter + 31;
            Vector2 origin = primaryMidPoints[i];
            float r = origin.magnitude;
            if (r > slabRadius - 2.0f)
            {
                continue;
            }

            float sideSign = 1f;
            if (i % 2 == 1)
            {
                sideSign = -1f;
            }

            float forkAngle = primaryMidAngles[i] + (sideSign * (0.48f + (Hash01(seedCounter + 4) * 0.58f)));
            float forkLen = 2.4f + (Hash01(seedCounter + 8) * 4.4f);
            Vector2 forkEnd = origin + new Vector2(Mathf.Cos(forkAngle) * forkLen, Mathf.Sin(forkAngle) * forkLen);
            float forkEndR = forkEnd.magnitude;
            if (forkEndR > slabRadius - 0.45f)
            {
                forkEnd = forkEnd.normalized * (slabRadius - 0.45f);
            }

            float forkStartW = Mathf.Max(0.032f, primaryMidWidths[i] * 0.62f);
            AddJaggedBranch(
                output,
                origin,
                forkEnd,
                forkStartW,
                0.009f,
                0.70f,
                0.38f,
                4,
                seedCounter,
                null,
                null,
                null
            );

            // Occasional Tier 4 hairline micro-twig off secondary forks
            if (i % 2 == 0)
            {
                seedCounter = seedCounter + 13;
                Vector2 twigStart = Vector2.Lerp(origin, forkEnd, 0.48f);
                float twigAng = forkAngle - (sideSign * (0.55f + (Hash01(seedCounter + 2) * 0.45f)));
                float twigLen = 1.25f + (Hash01(seedCounter + 6) * 1.95f);
                Vector2 twigEnd = twigStart + new Vector2(Mathf.Cos(twigAng) * twigLen, Mathf.Sin(twigAng) * twigLen);
                if (twigEnd.magnitude < slabRadius - 0.4f)
                {
                    AddJaggedBranch(
                        output,
                        twigStart,
                        twigEnd,
                        forkStartW * 0.48f,
                        0.008f,
                        0.42f,
                        0.20f,
                        3,
                        seedCounter,
                        null,
                        null,
                        null
                    );
                }
            }
        }

        // Tier 3: Concentric Impact Spall Cracks (jagged shatter bridges around the high-stress inner crater ring)
        int spallCount = 16;
        for (int i = 0; i < spallCount; i++)
        {
            seedCounter = seedCounter + 37;
            float a0 = (((float)i / spallCount) * TwoPi) + (HashSigned(seedCounter + 3) * 0.12f);
            float baseCrater = SampleRingProfile(craterRadii, a0);
            float r0 = baseCrater + 0.65f + (Hash01(seedCounter + 7) * 3.95f);
            float arcSpan = 0.22f + (Hash01(seedCounter + 11) * 0.28f);
            float a1 = a0 + arcSpan;
            float r1 = r0 + (HashSigned(seedCounter + 15) * 1.15f);

            AddJaggedBranch(
                output,
                PolarToXZ(a0, r0),
                PolarToXZ(a1, r1),
                0.052f + (Hash01(seedCounter + 19) * 0.026f),
                0.009f,
                0.78f,
                0.36f,
                4,
                seedCounter,
                null,
                null,
                null
            );
        }
    }

    private static void AddJaggedBranch(
        List<SlabCrackSegment> output,
        Vector2 start,
        Vector2 end,
        float startHalfW,
        float endHalfW,
        float depthWeight,
        float jagAmplitude,
        int subSegments,
        int seed,
        List<Vector2> forkOriginsOut,
        List<float> forkAnglesOut,
        List<float> forkWidthsOut)
    {
        Vector2 delta = end - start;
        float totalLen = delta.magnitude;
        if (totalLen < 0.25f || subSegments < 1)
        {
            return;
        }

        Vector2 dir = delta / totalLen;
        Vector2 perp = new Vector2(-dir.y, dir.x);
        float baseAngle = Mathf.Atan2(dir.y, dir.x);

        Vector2[] pts = new Vector2[subSegments + 1];
        pts[0] = start;
        pts[subSegments] = end;

        float lateralDrift = 0f;
        for (int i = 1; i < subSegments; i++)
        {
            float u = (float)i / subSegments;
            float envelope = Mathf.Sin(u * Mathf.PI);
            // Sharp brittle random walk kinks (alternating signs with irregular magnitude)
            float kinkSign = 1f;
            if (i % 2 == 1)
            {
                kinkSign = -1f;
            }
            float kinkStep = (kinkSign * (0.45f + (Hash01((seed * 7) + (i * 19)) * 0.55f)))
                + (HashSigned((seed * 13) + (i * 29)) * 0.45f);
            lateralDrift = (lateralDrift * 0.45f) + (kinkStep * jagAmplitude * envelope);
            float alongJitter = HashSigned((seed * 17) + (i * 37)) * (totalLen / subSegments) * 0.16f;

            pts[i] = Vector2.Lerp(start, end, u) + (perp * lateralDrift) + (dir * alongJitter);
        }

        for (int i = 0; i < subSegments; i++)
        {
            float u0 = (float)i / subSegments;
            float u1 = (float)(i + 1) / subSegments;
            // Non-linear taper: stays noticeably wide near base, narrows sharply toward hairline tip
            float w0 = Mathf.Lerp(startHalfW, endHalfW, Mathf.Pow(u0, 0.78f));
            float w1 = Mathf.Lerp(startHalfW, endHalfW, Mathf.Pow(u1, 0.78f));

            Vector2 a = pts[i];
            Vector2 b = pts[i + 1];
            float segLen = (b - a).magnitude;
            if (segLen < 0.05f)
            {
                continue;
            }

            float maxW = w0;
            if (w1 > maxW)
            {
                maxW = w1;
            }
            float pad = (maxW * 4.6f) + 0.22f;

            SlabCrackSegment seg = new SlabCrackSegment();
            seg.A = a;
            seg.B = b;
            seg.HalfWidthA = w0;
            seg.HalfWidthB = w1;
            seg.DepthWeight = depthWeight;
            seg.Length = segLen;
            seg.Seed = Hash01((seed * 31) + (i * 11));
            seg.MinX = Mathf.Min(a.x, b.x) - pad;
            seg.MaxX = Mathf.Max(a.x, b.x) + pad;
            seg.MinZ = Mathf.Min(a.y, b.y) - pad;
            seg.MaxZ = Mathf.Max(a.y, b.y) + pad;
            output.Add(seg);

            // Register 2 staggered mid-vertices for brittle secondary forks
            if (forkOriginsOut != null && (i == 1 || i == 3))
            {
                forkOriginsOut.Add(b);
                forkAnglesOut.Add(baseAngle);
                forkWidthsOut.Add(w1);
            }
        }
    }

    private static List<int>[] BuildSpatialBuckets(SlabCrackSegment[] segs, float slabRadius, int grid)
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

    private static float SampleRingProfile(float[] profile, float angleRad)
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

    private static float[] NormalizeRootAngles(float[] rawAngles)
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

    private static Vector2 PolarToXZ(float angleRad, float radius)
    {
        return new Vector2(Mathf.Cos(angleRad) * radius, Mathf.Sin(angleRad) * radius);
    }

    private static float ShortestAngleDelta(float a, float b)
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

    private static float SmoothStep(float edge0, float edge1, float x)
    {
        float t = Mathf.Clamp01((x - edge0) / Mathf.Max(0.0001f, edge1 - edge0));
        return t * t * (3f - (2f * t));
    }

    private static float Hash01(int seed)
    {
        float val = Mathf.Sin((seed * 127.1f) + 311.7f) * 43758.5453f;
        return val - Mathf.Floor(val);
    }

    private static float HashSigned(int seed)
    {
        return (Hash01(seed) * 2.0f) - 1.0f;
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
