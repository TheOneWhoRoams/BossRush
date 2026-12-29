using System.Collections.Generic;
using UnityEngine;

public static class ArenaSlabCrackGenerator
{
    private const float TwoPi = 6.28318530718f;

    public static void GenerateCrackNetwork(
        List<SlabCrackSegment> output,
        float slabRadius,
        float[] craterRadii,
        float[] roots)
    {
        int seedCounter = 100;
        List<Vector2> primaryMidPoints = new List<Vector2>(40);
        List<float> primaryMidAngles = new List<float>(40);
        List<float> primaryMidWidths = new List<float>(40);

        AddRootFaultCracks(output, slabRadius, craterRadii, roots, ref seedCounter, primaryMidPoints, primaryMidAngles, primaryMidWidths);
        AddPrimaryRadialCracks(output, slabRadius, craterRadii, roots, ref seedCounter, primaryMidPoints, primaryMidAngles, primaryMidWidths);
        AddSecondaryForkCracks(output, slabRadius, ref seedCounter, primaryMidPoints, primaryMidAngles, primaryMidWidths);
        AddConcentricSpallCracks(output, craterRadii, ref seedCounter);
    }

    private static void AddRootFaultCracks(
        List<SlabCrackSegment> output,
        float slabRadius,
        float[] craterRadii,
        float[] roots,
        ref int seedCounter,
        List<Vector2> primaryMidPoints,
        List<float> primaryMidAngles,
        List<float> primaryMidWidths)
    {
        for (int i = 0; i < roots.Length; i++)
        {
            seedCounter = seedCounter + 17;
            float ang = roots[i] + (ArenaSlabFractureBuilder.HashSigned(seedCounter + 3) * 0.045f);
            float startR = Mathf.Max(4.2f, ArenaSlabFractureBuilder.SampleRingProfile(craterRadii, ang) - 0.85f);
            float endR;
            if (i == 1 || i == 4)
            {
                endR = slabRadius - (2.2f + (ArenaSlabFractureBuilder.Hash01(seedCounter + 9) * 2.4f));
            }
            else
            {
                endR = slabRadius + 0.15f;
            }

            float startHalfW = 0.145f + (ArenaSlabFractureBuilder.Hash01(seedCounter + 5) * 0.045f);
            float endHalfW = 0.016f;
            if (endR > slabRadius - 0.5f)
            {
                endHalfW = 0.042f;
            }

            AddJaggedBranch(
                output,
                PolarToXZ(ang, startR),
                PolarToXZ(ang + (ArenaSlabFractureBuilder.HashSigned(seedCounter + 11) * 0.07f), endR),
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
    }

    private static void AddPrimaryRadialCracks(
        List<SlabCrackSegment> output,
        float slabRadius,
        float[] craterRadii,
        float[] roots,
        ref int seedCounter,
        List<Vector2> primaryMidPoints,
        List<float> primaryMidAngles,
        List<float> primaryMidWidths)
    {
        int radialCount = 14;
        for (int i = 0; i < radialCount; i++)
        {
            seedCounter = seedCounter + 23;
            float baseAng = (((float)i + 0.5f) / radialCount) * TwoPi;
            float ang = baseAng + (ArenaSlabFractureBuilder.HashSigned(seedCounter + 2) * 0.14f);

            bool tooCloseToRoot = false;
            for (int r = 0; r < roots.Length; r++)
            {
                if (Mathf.Abs(ArenaSlabFractureBuilder.ShortestAngleDelta(ang, roots[r])) < 0.12f)
                {
                    tooCloseToRoot = true;
                    break;
                }
            }
            if (tooCloseToRoot == true)
            {
                ang = ang + 0.14f;
            }

            float startR = Mathf.Max(4.2f, ArenaSlabFractureBuilder.SampleRingProfile(craterRadii, ang) - 0.75f);
            float length = 5.8f + (ArenaSlabFractureBuilder.Hash01(seedCounter + 7) * 9.8f);
            float endR = Mathf.Min(slabRadius - 0.55f, startR + length);
            float startHalfW = 0.095f + (ArenaSlabFractureBuilder.Hash01(seedCounter + 13) * 0.055f);

            AddJaggedBranch(
                output,
                PolarToXZ(ang, startR),
                PolarToXZ(ang + (ArenaSlabFractureBuilder.HashSigned(seedCounter + 19) * 0.15f), endR),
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
    }

    private static void AddSecondaryForkCracks(
        List<SlabCrackSegment> output,
        float slabRadius,
        ref int seedCounter,
        List<Vector2> primaryMidPoints,
        List<float> primaryMidAngles,
        List<float> primaryMidWidths)
    {
        for (int i = 0; i < primaryMidPoints.Count; i++)
        {
            seedCounter = seedCounter + 31;
            Vector2 origin = primaryMidPoints[i];
            if (origin.magnitude > slabRadius - 2.0f)
            {
                continue;
            }

            float sideSign = 1f;
            if (i % 2 == 1)
            {
                sideSign = -1f;
            }

            float forkAngle = primaryMidAngles[i] + (sideSign * (0.48f + (ArenaSlabFractureBuilder.Hash01(seedCounter + 4) * 0.58f)));
            float forkLen = 2.4f + (ArenaSlabFractureBuilder.Hash01(seedCounter + 8) * 4.4f);
            Vector2 forkEnd = origin + new Vector2(Mathf.Cos(forkAngle) * forkLen, Mathf.Sin(forkAngle) * forkLen);
            if (forkEnd.magnitude > slabRadius - 0.45f)
            {
                forkEnd = forkEnd.normalized * (slabRadius - 0.45f);
            }

            float forkStartW = Mathf.Max(0.032f, primaryMidWidths[i] * 0.62f);
            AddJaggedBranch(output, origin, forkEnd, forkStartW, 0.009f, 0.70f, 0.38f, 4, seedCounter, null, null, null);

            if (i % 2 == 0)
            {
                seedCounter = seedCounter + 13;
                Vector2 twigStart = Vector2.Lerp(origin, forkEnd, 0.48f);
                float twigAng = forkAngle - (sideSign * (0.55f + (ArenaSlabFractureBuilder.Hash01(seedCounter + 2) * 0.45f)));
                float twigLen = 1.25f + (ArenaSlabFractureBuilder.Hash01(seedCounter + 6) * 1.95f);
                Vector2 twigEnd = twigStart + new Vector2(Mathf.Cos(twigAng) * twigLen, Mathf.Sin(twigAng) * twigLen);
                if (twigEnd.magnitude < slabRadius - 0.4f)
                {
                    AddJaggedBranch(output, twigStart, twigEnd, forkStartW * 0.48f, 0.008f, 0.42f, 0.20f, 3, seedCounter, null, null, null);
                }
            }
        }
    }

    private static void AddConcentricSpallCracks(
        List<SlabCrackSegment> output,
        float[] craterRadii,
        ref int seedCounter)
    {
        int spallCount = 16;
        for (int i = 0; i < spallCount; i++)
        {
            seedCounter = seedCounter + 37;
            float a0 = (((float)i / spallCount) * TwoPi) + (ArenaSlabFractureBuilder.HashSigned(seedCounter + 3) * 0.12f);
            float baseCrater = ArenaSlabFractureBuilder.SampleRingProfile(craterRadii, a0);
            float r0 = baseCrater + 0.65f + (ArenaSlabFractureBuilder.Hash01(seedCounter + 7) * 3.95f);
            float arcSpan = 0.22f + (ArenaSlabFractureBuilder.Hash01(seedCounter + 11) * 0.28f);
            float a1 = a0 + arcSpan;
            float r1 = r0 + (ArenaSlabFractureBuilder.HashSigned(seedCounter + 15) * 1.15f);

            AddJaggedBranch(
                output,
                PolarToXZ(a0, r0),
                PolarToXZ(a1, r1),
                0.052f + (ArenaSlabFractureBuilder.Hash01(seedCounter + 19) * 0.026f),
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
            float kinkSign = 1f;
            if (i % 2 == 1)
            {
                kinkSign = -1f;
            }
            float kinkStep = (kinkSign * (0.45f + (ArenaSlabFractureBuilder.Hash01((seed * 7) + (i * 19)) * 0.55f)))
                + (ArenaSlabFractureBuilder.HashSigned((seed * 13) + (i * 29)) * 0.45f);
            lateralDrift = (lateralDrift * 0.45f) + (kinkStep * jagAmplitude * envelope);
            float alongJitter = ArenaSlabFractureBuilder.HashSigned((seed * 17) + (i * 37)) * (totalLen / subSegments) * 0.16f;

            pts[i] = Vector2.Lerp(start, end, u) + (perp * lateralDrift) + (dir * alongJitter);
        }

        for (int i = 0; i < subSegments; i++)
        {
            float u0 = (float)i / subSegments;
            float u1 = (float)(i + 1) / subSegments;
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
            seg.Seed = ArenaSlabFractureBuilder.Hash01((seed * 31) + (i * 11));
            seg.MinX = Mathf.Min(a.x, b.x) - pad;
            seg.MaxX = Mathf.Max(a.x, b.x) + pad;
            seg.MinZ = Mathf.Min(a.y, b.y) - pad;
            seg.MaxZ = Mathf.Max(a.y, b.y) + pad;
            output.Add(seg);

            if (forkOriginsOut != null && (i == 1 || i == 3))
            {
                forkOriginsOut.Add(b);
                forkAnglesOut.Add(baseAngle);
                forkWidthsOut.Add(w1);
            }
        }
    }

    private static Vector2 PolarToXZ(float angleRad, float radius)
    {
        return new Vector2(Mathf.Cos(angleRad) * radius, Mathf.Sin(angleRad) * radius);
    }
}
