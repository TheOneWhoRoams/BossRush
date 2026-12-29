using UnityEngine;

public class BossRootSweepArmLayout
{
    public const int SegmentsPerArm = 12;

    private static readonly float[] HeightPattern = new float[]
    {
        0.06f, 0.14f, -0.02f, 0.16f, 0.02f, -0.04f, 0.15f, 0.03f, -0.03f, 0.12f, 0.01f, 0.07f, -0.02f
    };

    private static readonly float[] RollTwist = new float[]
    {
        16f, -22f, 19f, -18f, 24f, -20f, 17f, -23f, 21f, -16f, 18f, -14f
    };

    private readonly Transform[] _stalks = new Transform[SegmentsPerArm];
    private readonly Transform[] _knuckles = new Transform[SegmentsPerArm];
    private readonly Transform[] _thornL = new Transform[SegmentsPerArm];
    private readonly Transform[] _thornR = new Transform[SegmentsPerArm];
    private readonly Transform[] _buds = new Transform[SegmentsPerArm];

    public void Build(
        string suffix,
        Transform pivot,
        Material barkDarkMat,
        Material barkRidgeMat,
        Material warningGlowMat)
    {
        for (int i = 0; i < SegmentsPerArm; i++)
        {
            Material stalkMat = barkDarkMat;
            if ((i % 2) == 1)
            {
                stalkMat = barkRidgeMat;
            }

            _stalks[i] = BossVfxMaterialUtility.CreateVfxPrimitive("RootStalk_" + suffix + "_" + i.ToString(), PrimitiveType.Cube, pivot, stalkMat);
            _knuckles[i] = BossVfxMaterialUtility.CreateVfxPrimitive("RootKnuckle_" + suffix + "_" + i.ToString(), PrimitiveType.Cube, pivot, barkRidgeMat);
            _buds[i] = BossVfxMaterialUtility.CreateVfxPrimitive("RootSapBud_" + suffix + "_" + i.ToString(), PrimitiveType.Cube, pivot, warningGlowMat);

            if (i < SegmentsPerArm - 1)
            {
                _thornL[i] = BossVfxMaterialUtility.CreateVfxPrimitive("RootThornL_" + suffix + "_" + i.ToString(), PrimitiveType.Cube, pivot, barkRidgeMat);
                _thornR[i] = BossVfxMaterialUtility.CreateVfxPrimitive("RootThornR_" + suffix + "_" + i.ToString(), PrimitiveType.Cube, pivot, barkDarkMat);
            }
            else
            {
                _thornL[i] = BossVfxMaterialUtility.CreateVfxPrimitive("RootTipHook_" + suffix + "_" + i.ToString(), PrimitiveType.Cube, pivot, barkRidgeMat);
                _thornR[i] = BossVfxMaterialUtility.CreateVfxPrimitive("RootTipSpur_" + suffix + "_" + i.ToString(), PrimitiveType.Cube, pivot, barkDarkMat);
            }
        }
    }

    public void UpdateArm(
        float directionSign,
        float innerRadius,
        float outerRadius,
        float writhePhase,
        float sweepBend,
        bool isHighSweepAccent,
        float[] swayPattern,
        Vector3[] spineBuffer)
    {
        float totalLength = Mathf.Max(2f, outerRadius - innerRadius);
        float clampedBend = Mathf.Clamp(sweepBend, -1f, 1f);

        for (int i = 0; i <= SegmentsPerArm; i++)
        {
            float u = (float)i / (float)SegmentsPerArm;
            float baseZ = directionSign * (innerRadius + (totalLength * u));

            float liveSway = Mathf.Sin((u * 10.5f) - (writhePhase * 5.8f)) * 0.13f * Mathf.Sin(u * Mathf.PI);
            float dragOffset = -directionSign * clampedBend * (u * u) * 0.42f;
            float localX = swayPattern[i] + liveSway + dragOffset;

            float liveArch = Mathf.Sin((u * 9.0f) - (writhePhase * 4.6f)) * 0.045f * Mathf.Sin(u * Mathf.PI);
            float localY = HeightPattern[i] + liveArch;

            spineBuffer[i] = new Vector3(localX, localY, baseZ);
        }

        for (int i = 0; i < SegmentsPerArm; i++)
        {
            float tMid = ((float)i + 0.5f) / (float)SegmentsPerArm;
            Vector3 p0 = spineBuffer[i];
            Vector3 p1 = spineBuffer[i + 1];
            Vector3 delta = p1 - p0;
            float segLen = delta.magnitude;
            if (segLen < 0.05f)
            {
                segLen = 0.05f;
            }

            Vector3 segDir = delta / segLen;
            Quaternion segForward = Quaternion.LookRotation(segDir, Vector3.up);
            Vector3 segRight = segForward * Vector3.right;
            Vector3 segUp = segForward * Vector3.up;

            float taper = Mathf.Pow(tMid, 0.85f);
            float width = Mathf.Lerp(0.66f, 0.13f, taper);
            float height = Mathf.Lerp(0.46f, 0.11f, taper);

            Transform stalk = _stalks[i];
            if (stalk != null)
            {
                stalk.localPosition = (p0 + p1) * 0.5f;
                stalk.localRotation = segForward * Quaternion.Euler(0f, 0f, RollTwist[i] * directionSign);
                stalk.localScale = new Vector3(width, height, segLen * 1.16f);
            }

            Transform knuckle = _knuckles[i];
            if (knuckle != null)
            {
                float kScale = Mathf.Lerp(0.70f, 0.18f, (float)i / (float)SegmentsPerArm);
                knuckle.localPosition = p0 + new Vector3(0f, height * 0.14f, 0f);
                knuckle.localRotation = segForward * Quaternion.Euler(14f, 26f * directionSign, -20f);
                knuckle.localScale = new Vector3(kScale * 0.88f, kScale * 0.72f, kScale * 1.18f);
            }

            if (i < SegmentsPerArm - 1)
            {
                LayoutSegmentThornsAndBud(i, tMid, directionSign, isHighSweepAccent, p0, p1, segForward, segRight, segUp, width, height);
            }
            else
            {
                LayoutBriarTip(directionSign, p0, p1, segForward, segRight, segUp, width, segLen);
            }
        }
    }

    private void LayoutSegmentThornsAndBud(
        int index,
        float t,
        float directionSign,
        bool isHighSweepAccent,
        Vector3 p0,
        Vector3 p1,
        Quaternion segForward,
        Vector3 segRight,
        Vector3 segUp,
        float width,
        float height)
    {
        float thornLen = Mathf.Lerp(0.95f, 0.36f, t);
        float thornThick = Mathf.Lerp(0.18f, 0.07f, t);

        Transform leftThorn = _thornL[index];
        if (leftThorn != null)
        {
            Vector3 anchorL = Vector3.Lerp(p0, p1, 0.34f);
            leftThorn.localPosition = anchorL - (segRight * (width * 0.56f)) + (segUp * (height * 0.24f));
            leftThorn.localRotation = segForward * Quaternion.Euler(-18f, -56f, 16f);
            leftThorn.localScale = new Vector3(thornThick, thornThick * 0.88f, thornLen);
        }

        Transform rightThorn = _thornR[index];
        if (rightThorn != null)
        {
            Vector3 anchorR = Vector3.Lerp(p0, p1, 0.72f);
            rightThorn.localPosition = anchorR + (segRight * (width * 0.56f)) + (segUp * (height * 0.08f));
            rightThorn.localRotation = segForward * Quaternion.Euler(-12f, 54f, -16f);
            rightThorn.localScale = new Vector3(thornThick * 0.94f, thornThick * 0.86f, thornLen * 0.90f);
        }

        Transform bud = _buds[index];
        if (bud != null)
        {
            float side = 1f;
            if ((index % 2) == 1)
            {
                side = -1f;
            }

            Vector3 anchorBud = Vector3.Lerp(p0, p1, 0.52f);
            bud.localPosition = anchorBud + (segRight * (side * width * 0.32f)) + (segUp * (height * 0.44f));
            bud.localRotation = segForward * Quaternion.Euler(16f, side * 26f * directionSign, side * 12f);

            float budWidth = Mathf.Lerp(0.16f, 0.08f, t);
            float budLen = Mathf.Lerp(0.42f, 0.18f, t);
            if (isHighSweepAccent == true)
            {
                budWidth = budWidth * 1.25f;
                budLen = budLen * 1.20f;
            }

            bud.localScale = new Vector3(budWidth, budWidth * 0.85f, budLen);
        }
    }

    private void LayoutBriarTip(
        float directionSign,
        Vector3 p0,
        Vector3 p1,
        Quaternion segForward,
        Vector3 segRight,
        Vector3 segUp,
        float width,
        float segLen)
    {
        int tipIdx = SegmentsPerArm - 1;
        Transform tipHook = _thornL[tipIdx];
        if (tipHook != null)
        {
            tipHook.localPosition = p1 + (segRight * (0.12f * directionSign)) + (segUp * 0.06f);
            tipHook.localRotation = segForward * Quaternion.Euler(-14f, 28f * directionSign, 10f);
            tipHook.localScale = new Vector3(width * 0.78f, width * 0.72f, segLen * 0.72f);
        }

        Transform tipSpur = _thornR[tipIdx];
        if (tipSpur != null)
        {
            tipSpur.localPosition = Vector3.Lerp(p0, p1, 0.65f) - (segRight * (width * 0.55f * directionSign)) + (segUp * 0.08f);
            tipSpur.localRotation = segForward * Quaternion.Euler(-22f, -48f * directionSign, -14f);
            tipSpur.localScale = new Vector3(width * 0.62f, width * 0.58f, segLen * 0.50f);
        }

        Transform tipBud = _buds[tipIdx];
        if (tipBud != null)
        {
            tipBud.localPosition = Vector3.Lerp(p0, p1, 0.78f) + (segUp * 0.07f);
            tipBud.localRotation = segForward * Quaternion.Euler(-6f, 12f * directionSign, 0f);
            tipBud.localScale = new Vector3(0.10f, 0.09f, segLen * 0.55f);
        }
    }
}
