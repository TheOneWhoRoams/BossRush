using UnityEngine;

public static class BossTreeCorruptionVeinBuilder
{
    private struct TrunkVeinParams
    {
        public string NamePrefix;
        public float StartAngleDeg;
        public float StartY;
        public float EndY;
        public int Segments;
        public float InitialDriftDeg;
        public float DriftCurvature;
        public float StartWidth;
        public float EndWidth;
        public float StartDepth;
        public float EndDepth;
        public float MinRadius;
        public float MaxRadius;
        public float RadiusPhase;
        public bool SteerToTargetAngle;
        public float TargetAngleDeg;
        public int Seed;
    }

    private struct VeinPathResult
    {
        public Vector3[] Nodes;
        public float[] Angles;
    }

    public static void BuildLowerTrunkCorruptionStreaks(Transform trunkTransform, float baseY, Material corruptionMagentaMat, int layer)
    {
        if (trunkTransform == null || corruptionMagentaMat == null)
        {
            return;
        }

        // Cluster 0 (~28 deg): dominant sweeping fracture + companion vein + low root crevice
        VeinPathResult c0 = BuildTrunkVeinPath(trunkTransform, CreateParams("CorruptionStreak_Lower_C0_P0_", 26f, baseY + 0.12f, baseY + 3.12f, 7, 14f, -9f, 0.118f, 0.034f, 0.095f, 0.034f, 1.24f, 1.40f, 0.45f, false, 0f, 5401), corruptionMagentaMat, layer);
        BuildBranchSplinterFromNode(trunkTransform, "CorruptionStreak_Lower_C0_F0_", c0, 2, 24f, baseY + 2.08f, 3, 0.066f, 0.028f, 0.060f, 0.030f, 1.25f, 1.38f, 5441, corruptionMagentaMat, layer);
        BuildTrunkVeinPath(trunkTransform, CreateParams("CorruptionStreak_Lower_C0_P1_", 38f, baseY + 0.42f, baseY + 2.48f, 5, -11f, 8f, 0.088f, 0.030f, 0.074f, 0.032f, 1.24f, 1.39f, 2.05f, false, 0f, 5477), corruptionMagentaMat, layer);
        BuildTrunkVeinPath(trunkTransform, CreateParams("CorruptionStreak_Lower_C0_S0_", 16f, baseY + 0.18f, baseY + 1.02f, 3, -15f, -5f, 0.072f, 0.030f, 0.064f, 0.030f, 1.25f, 1.38f, 1.10f, false, 0f, 5513), corruptionMagentaMat, layer);

        // Cluster 1 (~152 deg): gnarled twisting cleft + mid-height bark splinter + short root tear
        VeinPathResult c1 = BuildTrunkVeinPath(trunkTransform, CreateParams("CorruptionStreak_Lower_C1_P0_", 150f, baseY + 0.18f, baseY + 3.04f, 6, -16f, 11f, 0.115f, 0.032f, 0.092f, 0.034f, 1.24f, 1.40f, 1.35f, false, 0f, 5603), corruptionMagentaMat, layer);
        BuildBranchSplinterFromNode(trunkTransform, "CorruptionStreak_Lower_C1_F0_", c1, 3, -26f, baseY + 2.40f, 2, 0.058f, 0.028f, 0.054f, 0.028f, 1.25f, 1.37f, 5647, corruptionMagentaMat, layer);
        BuildTrunkVeinPath(trunkTransform, CreateParams("CorruptionStreak_Lower_C1_S0_", 164f, baseY + 0.78f, baseY + 2.15f, 4, -12f, -7f, 0.076f, 0.030f, 0.066f, 0.030f, 1.24f, 1.39f, 2.75f, false, 0f, 5689), corruptionMagentaMat, layer);
        BuildTrunkVeinPath(trunkTransform, CreateParams("CorruptionStreak_Lower_C1_S1_", 140f, baseY + 0.14f, baseY + 0.92f, 2, 13f, 6f, 0.082f, 0.034f, 0.070f, 0.032f, 1.26f, 1.39f, 0.70f, false, 0f, 5717), corruptionMagentaMat, layer);

        // Cluster 2 (~262 deg): sweeping diagonal rent + opposing mid-trunk vein + stub fork
        BuildTrunkVeinPath(trunkTransform, CreateParams("CorruptionStreak_Lower_C2_P0_", 264f, baseY + 0.15f, baseY + 3.10f, 6, 15f, -7f, 0.112f, 0.034f, 0.090f, 0.034f, 1.24f, 1.40f, 0.85f, false, 0f, 5807), corruptionMagentaMat, layer);
        VeinPathResult c2 = BuildTrunkVeinPath(trunkTransform, CreateParams("CorruptionStreak_Lower_C2_P1_", 252f, baseY + 0.30f, baseY + 2.62f, 5, -13f, 9f, 0.092f, 0.030f, 0.078f, 0.032f, 1.24f, 1.38f, 2.30f, false, 0f, 5851), corruptionMagentaMat, layer);
        BuildBranchSplinterFromNode(trunkTransform, "CorruptionStreak_Lower_C2_F0_", c2, 2, 25f, baseY + 1.84f, 2, 0.054f, 0.028f, 0.050f, 0.028f, 1.25f, 1.37f, 5897, corruptionMagentaMat, layer);
    }

    public static void BuildUpperTrunkCorruptionStreaks(Transform pivotCenterTransform, float upperTrunkHeight, int boughCount, Material corruptionMagentaMat, int layer)
    {
        if (pivotCenterTransform == null || corruptionMagentaMat == null)
        {
            return;
        }

        // Upper Cluster 0 (~16 deg, loosely above Lower Cluster 0) -> deep bough crawl onto UpperBough_0 toward CorruptionPod_0
        float bough0Angle = ResolveBoughAngleDeg(pivotCenterTransform, 0, boughCount, 0f);
        VeinPathResult u0 = BuildTrunkVeinPath(pivotCenterTransform, CreateParams("CorruptionStreak_Upper_C0_P0_", 16f, 0.08f, upperTrunkHeight - 0.18f, 6, -10f, 6f, 0.108f, 0.058f, 0.086f, 0.054f, 1.20f, 1.35f, 0.55f, true, bough0Angle, 6203), corruptionMagentaMat, layer);
        BuildSelectBoughStreak(pivotCenterTransform, "CorruptionStreak_Upper_Bough0_", 0, u0.Nodes[u0.Nodes.Length - 1], 5, 0.44f, 0.060f, 0.028f, -0.34f, 0.18f, true, true, 6257, corruptionMagentaMat, layer);
        BuildTrunkVeinPath(pivotCenterTransform, CreateParams("CorruptionStreak_Upper_C0_S0_", 29f, 0.22f, 1.92f, 4, 14f, -8f, 0.078f, 0.028f, 0.066f, 0.028f, 1.20f, 1.34f, 1.90f, false, 0f, 6299), corruptionMagentaMat, layer);
        BuildTrunkVeinPath(pivotCenterTransform, CreateParams("CorruptionStreak_Upper_C0_S1_", 6f, 0.05f, 0.98f, 3, -12f, 5f, 0.074f, 0.030f, 0.062f, 0.030f, 1.21f, 1.33f, 2.80f, false, 0f, 6337), corruptionMagentaMat, layer);

        // Upper Cluster 1 (~138 deg, loosely above Lower Cluster 1) -> mid-distance crawl onto UpperBough_2
        float bough2Angle = ResolveBoughAngleDeg(pivotCenterTransform, 2, boughCount, 120f);
        VeinPathResult u1 = BuildTrunkVeinPath(pivotCenterTransform, CreateParams("CorruptionStreak_Upper_C1_P0_", 138f, 0.12f, upperTrunkHeight - 0.14f, 5, -12f, 7f, 0.105f, 0.055f, 0.084f, 0.050f, 1.20f, 1.35f, 1.45f, true, bough2Angle, 6421), corruptionMagentaMat, layer);
        BuildSelectBoughStreak(pivotCenterTransform, "CorruptionStreak_Upper_Bough2_", 2, u1.Nodes[u1.Nodes.Length - 1], 4, 0.26f, 0.056f, 0.028f, 0.36f, -0.20f, false, false, 6473, corruptionMagentaMat, layer);
        VeinPathResult u1Sub = BuildTrunkVeinPath(pivotCenterTransform, CreateParams("CorruptionStreak_Upper_C1_P1_", 151f, 0.56f, 2.45f, 4, 13f, -9f, 0.076f, 0.028f, 0.064f, 0.028f, 1.20f, 1.34f, 2.50f, false, 0f, 6521), corruptionMagentaMat, layer);
        BuildBranchSplinterFromNode(pivotCenterTransform, "CorruptionStreak_Upper_C1_F0_", u1Sub, 2, -24f, 1.95f, 2, 0.048f, 0.026f, 0.044f, 0.026f, 1.21f, 1.33f, 6563, corruptionMagentaMat, layer);

        // Upper Cluster 2 (~276 deg, loosely above Lower Cluster 2) -> short crawl onto UpperBough_5
        float bough5Angle = ResolveBoughAngleDeg(pivotCenterTransform, 5, boughCount, 300f);
        VeinPathResult u2 = BuildTrunkVeinPath(pivotCenterTransform, CreateParams("CorruptionStreak_Upper_C2_P0_", 276f, 0.10f, upperTrunkHeight - 0.20f, 6, 12f, -6f, 0.102f, 0.052f, 0.082f, 0.048f, 1.20f, 1.35f, 0.95f, true, bough5Angle, 6619), corruptionMagentaMat, layer);
        BuildSelectBoughStreak(pivotCenterTransform, "CorruptionStreak_Upper_Bough5_", 5, u2.Nodes[u2.Nodes.Length - 1], 3, 0.10f, 0.052f, 0.026f, -0.38f, 0.10f, false, false, 6673, corruptionMagentaMat, layer);
        BuildTrunkVeinPath(pivotCenterTransform, CreateParams("CorruptionStreak_Upper_C2_S0_", 262f, 0.28f, 2.18f, 4, -14f, 8f, 0.080f, 0.028f, 0.068f, 0.028f, 1.20f, 1.34f, 2.15f, false, 0f, 6709), corruptionMagentaMat, layer);
        BuildTrunkVeinPath(pivotCenterTransform, CreateParams("CorruptionStreak_Upper_C2_S1_", 286f, 1.10f, 2.52f, 3, 11f, -5f, 0.060f, 0.026f, 0.054f, 0.026f, 1.21f, 1.33f, 0.35f, false, 0f, 6761), corruptionMagentaMat, layer);
    }

    private static TrunkVeinParams CreateParams(
        string namePrefix, float startAngleDeg, float startY, float endY, int segments,
        float initialDriftDeg, float driftCurvature, float startWidth, float endWidth,
        float startDepth, float endDepth, float minRadius, float maxRadius, float radiusPhase,
        bool steerToTargetAngle, float targetAngleDeg, int seed)
    {
        TrunkVeinParams p = new TrunkVeinParams();
        p.NamePrefix = namePrefix;
        p.StartAngleDeg = startAngleDeg;
        p.StartY = startY;
        p.EndY = endY;
        p.Segments = segments;
        p.InitialDriftDeg = initialDriftDeg;
        p.DriftCurvature = driftCurvature;
        p.StartWidth = startWidth;
        p.EndWidth = endWidth;
        p.StartDepth = startDepth;
        p.EndDepth = endDepth;
        p.MinRadius = minRadius;
        p.MaxRadius = maxRadius;
        p.RadiusPhase = radiusPhase;
        p.SteerToTargetAngle = steerToTargetAngle;
        p.TargetAngleDeg = targetAngleDeg;
        p.Seed = seed;
        return p;
    }

    private static VeinPathResult BuildTrunkVeinPath(Transform parent, TrunkVeinParams p, Material mat, int layer)
    {
        int segCount = Mathf.Max(2, p.Segments);
        VeinPathResult result = new VeinPathResult();
        result.Nodes = new Vector3[segCount + 1];
        result.Angles = new float[segCount + 1];

        float[] uStops = BuildUnevenStops(segCount, p.Seed + 3);
        float startR = EvaluateCreviceRadius(0f, p.MinRadius, p.MaxRadius, p.RadiusPhase, p.Seed + 7);
        float prevAngle = p.StartAngleDeg;
        float prevY = p.StartY;
        float angVel = p.InitialDriftDeg;

        Vector3 prevPt = PointOnTrunkSurface(prevAngle, prevY, startR);
        result.Nodes[0] = prevPt;
        result.Angles[0] = prevAngle;

        for (int s = 0; s < segCount; s++)
        {
            int segSeed = p.Seed + 17 + (s * 19);
            float prevU = uStops[s];
            float nextU = uStops[s + 1];
            float uMid = (prevU + nextU) * 0.5f;

            float nextY = Mathf.Lerp(p.StartY, p.EndY, nextU);
            float dy = Mathf.Abs(nextY - prevY);

            angVel = angVel + (p.DriftCurvature * (nextU - prevU) * 3.0f) + HashRange(segSeed + 1, -5.5f, 5.5f);
            angVel = Mathf.Clamp(angVel, -32f, 32f);

            float nextAngle = prevAngle + (angVel * dy);
            if (p.SteerToTargetAngle == true && nextU > 0.42f)
            {
                float steerT = Mathf.Clamp01((nextU - 0.42f) / 0.58f);
                float steerWeight = steerT * steerT * 0.65f;
                if (s == segCount - 1)
                {
                    steerWeight = 0.88f;
                }
                nextAngle = Mathf.LerpAngle(nextAngle, p.TargetAngleDeg, steerWeight);
            }

            float nextR = EvaluateCreviceRadius(nextU, p.MinRadius, p.MaxRadius, p.RadiusPhase, segSeed + 2);
            Vector3 nextPt = PointOnTrunkSurface(nextAngle, nextY, nextR);

            float taper = Mathf.Pow(uMid, 0.88f);
            float width = Mathf.Lerp(p.StartWidth, p.EndWidth, taper);
            float depth = Mathf.Lerp(p.StartDepth, p.EndDepth, taper);

            Vector3 mid = (prevPt + nextPt) * 0.5f;
            Vector3 radialOut = ComputeRadialOutNormal(mid);
            CreateCorruptionStreakSpan(parent, p.NamePrefix + s.ToString(), prevPt, nextPt, radialOut, width, depth, mat, layer);

            result.Nodes[s + 1] = nextPt;
            result.Angles[s + 1] = nextAngle;
            prevAngle = nextAngle;
            prevY = nextY;
            prevPt = nextPt;
        }

        return result;
    }

    private static void BuildBranchSplinterFromNode(
        Transform parent, string namePrefix, VeinPathResult host, int nodeIndex, float forkDriftDeg,
        float endY, int segments, float startWidth, float endWidth, float startDepth, float endDepth,
        float minRadius, float maxRadius, int seed, Material mat, int layer)
    {
        if (host.Nodes == null || host.Angles == null || nodeIndex < 0 || nodeIndex >= host.Nodes.Length)
        {
            return;
        }

        int segCount = Mathf.Max(2, segments);
        Vector3 prevPt = host.Nodes[nodeIndex];
        float prevAngle = host.Angles[nodeIndex];
        float startY = prevPt.y;
        float prevY = startY;
        float angVel = forkDriftDeg;
        float[] uStops = BuildUnevenStops(segCount, seed + 5);
        float radiusPhase = HashRange(seed + 9, 0f, 3.14f);

        for (int s = 0; s < segCount; s++)
        {
            int segSeed = seed + 23 + (s * 17);
            float prevU = uStops[s];
            float nextU = uStops[s + 1];
            float uMid = (prevU + nextU) * 0.5f;

            float nextY = Mathf.Lerp(startY, endY, nextU);
            float dy = Mathf.Abs(nextY - prevY);

            angVel = (angVel * 0.86f) + HashRange(segSeed + 1, -5f, 5f);
            float nextAngle = prevAngle + (angVel * dy);
            float nextR = EvaluateCreviceRadius(nextU, minRadius, maxRadius, radiusPhase, segSeed + 2);
            Vector3 nextPt = PointOnTrunkSurface(nextAngle, nextY, nextR);

            float width = Mathf.Lerp(startWidth, endWidth, uMid);
            float depth = Mathf.Lerp(startDepth, endDepth, uMid);
            Vector3 radialOut = ComputeRadialOutNormal((prevPt + nextPt) * 0.5f);

            CreateCorruptionStreakSpan(parent, namePrefix + s.ToString(), prevPt, nextPt, radialOut, width, depth, mat, layer);

            prevAngle = nextAngle;
            prevY = nextY;
            prevPt = nextPt;
        }
    }

    private static void BuildSelectBoughStreak(
        Transform pivotCenterTransform, string namePrefix, int boughIndex, Vector3 trunkAttachPoint,
        int segments, float endNormY, float startWidth, float endWidth, float startNormX, float endNormX,
        bool reachCorruptionPod, bool addSideSplinter, int seed, Material mat, int layer)
    {
        Transform bough = pivotCenterTransform.Find("UpperBough_" + boughIndex.ToString());
        if (bough == null)
        {
            return;
        }

        Transform pod = null;
        if (reachCorruptionPod == true)
        {
            pod = pivotCenterTransform.Find("CorruptionPod_" + boughIndex.ToString());
        }

        int segCount = Mathf.Max(2, segments);
        float startNormY = -0.22f;
        Vector3 prevPt = trunkAttachPoint;
        Vector3 splinterOrigin = prevPt;
        bool capturedSplinterOrigin = false;

        for (int s = 0; s < segCount; s++)
        {
            int segSeed = seed + 13 + (s * 17);
            float u = (float)(s + 1) / segCount;
            float uMid = ((float)s + 0.5f) / segCount;

            float normY = Mathf.Lerp(startNormY, endNormY, u);
            float curveOffset = Mathf.Sin(u * Mathf.PI) * HashRange(segSeed + 1, -0.14f, 0.14f);
            float normX = Mathf.Clamp(Mathf.Lerp(startNormX, endNormX, u) + curveOffset, -0.50f, 0.50f);

            // Crawl along the bough underside (+Z face) and gently tuck on final tip
            float normZ = Mathf.Lerp(0.50f, 0.44f, u * u) + HashRange(segSeed + 2, -0.04f, 0.03f);
            Vector3 nextPt = PointOnBough(bough, normX, normY, normZ);

            if (s == segCount - 1 && pod != null)
            {
                Vector3 toPod = pod.localPosition - prevPt;
                nextPt = prevPt + (toPod * 0.92f);
            }

            Vector3 localNormal = new Vector3(normX * 0.75f, 0f, normZ);
            if (localNormal.sqrMagnitude < 0.001f)
            {
                localNormal = Vector3.forward;
            }
            Vector3 surfaceNormal = (bough.localRotation * localNormal).normalized;

            float width = Mathf.Lerp(startWidth, endWidth, Mathf.Pow(uMid, 0.85f));
            float depth = Mathf.Lerp(startWidth * 0.85f, endWidth * 0.92f, uMid);
            CreateCorruptionStreakSpan(pivotCenterTransform, namePrefix + s.ToString(), prevPt, nextPt, surfaceNormal, width, depth, mat, layer);

            if (s == 1)
            {
                splinterOrigin = nextPt;
                capturedSplinterOrigin = true;
            }

            prevPt = nextPt;
        }

        if (addSideSplinter == true && capturedSplinterOrigin == true)
        {
            float sideSign = 1f;
            if (endNormX >= 0f)
            {
                sideSign = -1f;
            }

            Vector3 spMid = PointOnBough(bough, sideSign * 0.46f, 0.12f, 0.34f);
            Vector3 spTip = PointOnBough(bough, sideSign * 0.48f, 0.24f, 0.14f);
            Vector3 spNormal = (bough.localRotation * new Vector3(sideSign, 0f, 0.45f)).normalized;

            CreateCorruptionStreakSpan(pivotCenterTransform, namePrefix + "Splinter_0", splinterOrigin, spMid, spNormal, 0.042f, 0.036f, mat, layer);
            CreateCorruptionStreakSpan(pivotCenterTransform, namePrefix + "Splinter_1", spMid, spTip, spNormal, 0.024f, 0.024f, mat, layer);
        }
    }

    private static float ResolveBoughAngleDeg(Transform pivotCenterTransform, int boughIndex, int boughCount, float fallbackAngleDeg)
    {
        Transform bough = pivotCenterTransform.Find("UpperBough_" + boughIndex.ToString());
        if (bough != null)
        {
            Vector3 pos = bough.localPosition;
            if ((pos.x * pos.x) + (pos.z * pos.z) > 0.01f)
            {
                return Mathf.Atan2(pos.z, pos.x) * Mathf.Rad2Deg;
            }
        }

        if (boughCount > 0)
        {
            int boughSeed = 1500 + (boughIndex * 31);
            return ((360f / boughCount) * boughIndex) + HashRange(boughSeed + 1, -14f, 14f);
        }

        return fallbackAngleDeg;
    }

    private static float[] BuildUnevenStops(int segments, int seed)
    {
        float[] weights = new float[segments];
        float total = 0f;

        for (int i = 0; i < segments; i++)
        {
            float w = HashRange(seed + (i * 11), 0.68f, 1.38f);
            weights[i] = w;
            total = total + w;
        }

        float[] stops = new float[segments + 1];
        stops[0] = 0f;
        float accum = 0f;

        for (int i = 0; i < segments; i++)
        {
            accum = accum + (weights[i] / total);
            stops[i + 1] = Mathf.Clamp01(accum);
        }

        stops[segments] = 1f;
        return stops;
    }

    private static float EvaluateCreviceRadius(float u, float minRadius, float maxRadius, float phase, int seed)
    {
        // Smooth organic weave: partially tucks behind bark slabs, swells outward through open crevices
        float wave = 0.5f + (0.5f * Mathf.Sin((u * Mathf.PI * 2.15f) + phase));
        float jitter = HashRange(seed, -0.022f, 0.022f);
        float r = Mathf.Lerp(minRadius, maxRadius, wave) + jitter;

        // Tuck fine crack tips snugly into the wood surface so they never protrude into thin air
        if (u > 0.80f)
        {
            float tipT = Mathf.Clamp01((u - 0.80f) / 0.20f);
            float snugR = Mathf.Lerp(minRadius, maxRadius, 0.46f);
            r = Mathf.Lerp(r, snugR, tipT * 0.65f);
        }

        return Mathf.Clamp(r, minRadius, maxRadius);
    }

    private static Vector3 ComputeRadialOutNormal(Vector3 point)
    {
        Vector3 radialOut = new Vector3(point.x, 0f, point.z);
        if (radialOut.sqrMagnitude < 0.0001f)
        {
            radialOut = Vector3.forward;
        }
        return radialOut.normalized;
    }

    private static Vector3 PointOnTrunkSurface(float angleDeg, float localY, float radius)
    {
        float rad = angleDeg * Mathf.Deg2Rad;
        return new Vector3(Mathf.Cos(rad) * radius, localY, Mathf.Sin(rad) * radius);
    }

    private static Vector3 PointOnBough(Transform bough, float normX, float normY, float normZ)
    {
        Vector3 scaled = new Vector3(normX * bough.localScale.x, normY * bough.localScale.y, normZ * bough.localScale.z);
        return bough.localPosition + (bough.localRotation * scaled);
    }

    private static void CreateCorruptionStreakSpan(
        Transform parent, string partName, Vector3 startLocal, Vector3 endLocal, Vector3 surfaceNormal,
        float width, float depth, Material mat, int layer)
    {
        Vector3 delta = endLocal - startLocal;
        float len = delta.magnitude;
        if (len < 0.03f)
        {
            return;
        }

        Vector3 dir = delta / len;
        Vector3 upNormal = surfaceNormal;
        if (upNormal.sqrMagnitude < 0.0001f || Mathf.Abs(Vector3.Dot(dir, upNormal.normalized)) > 0.96f)
        {
            upNormal = Vector3.up;
            if (Mathf.Abs(Vector3.Dot(dir, upNormal)) > 0.96f)
            {
                upNormal = Vector3.right;
            }
        }
        upNormal.Normalize();

        Vector3 mid = (startLocal + endLocal) * 0.5f;
        Quaternion rot = Quaternion.LookRotation(dir, upNormal);
        float jointOverlap = Mathf.Clamp(width * 0.45f, 0.014f, 0.045f);

        GameObject obj = GameObject.CreatePrimitive(PrimitiveType.Cube);
        obj.name = partName;
        obj.layer = layer;
        obj.transform.SetParent(parent, false);
        obj.transform.localPosition = mid;
        obj.transform.localRotation = rot;
        obj.transform.localScale = new Vector3(width, depth, len + jointOverlap);

        Collider col = obj.GetComponent<Collider>();
        if (col != null)
        {
            Object.DestroyImmediate(col);
        }

        Renderer r = obj.GetComponent<Renderer>();
        if (r != null)
        {
            if (mat != null)
            {
                r.sharedMaterial = mat;
            }
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
    }

    private static float Hash01(int seed)
    {
        float val = Mathf.Sin((seed * 127.1f) + 311.7f) * 43758.5453f;
        return val - Mathf.Floor(val);
    }

    private static float HashRange(int seed, float minVal, float maxVal)
    {
        return Mathf.Lerp(minVal, maxVal, Hash01(seed));
    }
}
