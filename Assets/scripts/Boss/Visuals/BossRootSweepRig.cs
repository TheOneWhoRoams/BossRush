using UnityEngine;
using UnityEngine.Rendering;

public class BossRootSweepRig
{
    private const int SegmentsPerArm = 12;

    // Alternating gnarled root weave staying within the hitbox width while breaking up any straight-plank silhouette
    private static readonly float[] SwayPatternPos = new float[]
    {
        0.00f, 0.28f, -0.34f, 0.36f, -0.26f, 0.38f, -0.32f, 0.30f, -0.35f, 0.26f, -0.22f, 0.16f, 0.00f
    };

    private static readonly float[] SwayPatternNeg = new float[]
    {
        0.00f, -0.30f, 0.34f, -0.28f, 0.36f, -0.34f, 0.28f, -0.36f, 0.30f, -0.24f, 0.22f, -0.15f, 0.00f
    };

    // Arching vertical root humps dipping to floor level and knuckling upward organically (stays cleanly jumpable)
    private static readonly float[] HeightPattern = new float[]
    {
        0.06f, 0.14f, -0.02f, 0.16f, 0.02f, -0.04f, 0.15f, 0.03f, -0.03f, 0.12f, 0.01f, 0.07f, -0.02f
    };

    private static readonly float[] RollTwist = new float[]
    {
        16f, -22f, 19f, -18f, 24f, -20f, 17f, -23f, 21f, -16f, 18f, -14f
    };

    private Transform _pivot;
    private Material _barkDarkMat;
    private Material _barkRidgeMat;
    private Material _warningGlowMat;
    private bool _isHighSweepAccent;
    private BossRootSweepBeamRig _beamRig;

    private readonly Transform[] _armPosStalks = new Transform[SegmentsPerArm];
    private readonly Transform[] _armNegStalks = new Transform[SegmentsPerArm];
    private readonly Transform[] _armPosKnuckles = new Transform[SegmentsPerArm];
    private readonly Transform[] _armNegKnuckles = new Transform[SegmentsPerArm];
    private readonly Transform[] _armPosThornL = new Transform[SegmentsPerArm];
    private readonly Transform[] _armNegThornL = new Transform[SegmentsPerArm];
    private readonly Transform[] _armPosThornR = new Transform[SegmentsPerArm];
    private readonly Transform[] _armNegThornR = new Transform[SegmentsPerArm];
    private readonly Transform[] _armPosBuds = new Transform[SegmentsPerArm];
    private readonly Transform[] _armNegBuds = new Transform[SegmentsPerArm];

    private readonly Vector3[] _spineBuffer = new Vector3[SegmentsPerArm + 1];

    public void Build(
        Transform parent,
        Material barkDarkMat,
        Material barkRidgeMat,
        Material warningGlowMat)
    {
        _barkDarkMat = barkDarkMat;
        _barkRidgeMat = barkRidgeMat;
        _warningGlowMat = warningGlowMat;

        GameObject pivotObj = new GameObject("RootSweepPivot");
        pivotObj.transform.SetParent(parent, false);
        _pivot = pivotObj.transform;

        BuildArm(
            "Pos",
            _armPosStalks,
            _armPosKnuckles,
            _armPosThornL,
            _armPosThornR,
            _armPosBuds
        );

        BuildArm(
            "Neg",
            _armNegStalks,
            _armNegKnuckles,
            _armNegThornL,
            _armNegThornR,
            _armNegBuds
        );

        _beamRig = new BossRootSweepBeamRig();
        _beamRig.Build(parent);

        SetVisible(false);
    }

    public void SetHighSweepAccent(bool isHighSweep)
    {
        _isHighSweepAccent = isHighSweep;
    }

    public void SetVisible(bool isVisible)
    {
        if (_pivot != null && _pivot.gameObject.activeSelf != isVisible)
        {
            _pivot.gameObject.SetActive(isVisible);
        }

        if (isVisible == false && _beamRig != null)
        {
            _beamRig.SetVisible(false);
        }
    }

    public void SetHighSweepBeamsVisible(bool isVisible)
    {
        if (_beamRig != null)
        {
            _beamRig.SetVisible(isVisible);
        }
    }

    public void UpdateHighSweepBeams(
        Vector3 coreWorldPosition,
        Vector3 trunkCenterXZ,
        float beamWorldY,
        float yawDegrees,
        float innerRadius,
        float outerRadius,
        float beamOuterWidth,
        float prismScaleFactor,
        Color outerColor,
        Color coreColor)
    {
        if (_beamRig != null)
        {
            _beamRig.UpdateBeams(
                coreWorldPosition,
                trunkCenterXZ,
                beamWorldY,
                yawDegrees,
                innerRadius,
                outerRadius,
                beamOuterWidth,
                prismScaleFactor,
                outerColor,
                coreColor
            );
        }
    }

    public void UpdateVisual(
        Vector3 trunkCenterXZ,
        float armY,
        float yawDegrees,
        float innerRadius,
        float outerRadius,
        float writhePhase,
        float sweepBend)
    {
        if (_pivot == null)
        {
            return;
        }

        _pivot.position = new Vector3(trunkCenterXZ.x, armY, trunkCenterXZ.z);
        _pivot.rotation = Quaternion.Euler(0f, yawDegrees, 0f);

        UpdateArm(
            1f,
            innerRadius,
            outerRadius,
            writhePhase,
            sweepBend,
            SwayPatternPos,
            _armPosStalks,
            _armPosKnuckles,
            _armPosThornL,
            _armPosThornR,
            _armPosBuds
        );

        UpdateArm(
            -1f,
            innerRadius,
            outerRadius,
            writhePhase + 1.9f,
            sweepBend,
            SwayPatternNeg,
            _armNegStalks,
            _armNegKnuckles,
            _armNegThornL,
            _armNegThornR,
            _armNegBuds
        );
    }

    public void Dispose()
    {
        if (_beamRig != null)
        {
            _beamRig.Dispose();
            _beamRig = null;
        }
    }

    private void BuildArm(
        string suffix,
        Transform[] stalks,
        Transform[] knuckles,
        Transform[] thornL,
        Transform[] thornR,
        Transform[] buds)
    {
        for (int i = 0; i < SegmentsPerArm; i++)
        {
            Material stalkMat = _barkDarkMat;
            if ((i % 2) == 1)
            {
                stalkMat = _barkRidgeMat;
            }

            stalks[i] = CreatePrimitive("RootStalk_" + suffix + "_" + i.ToString(), _pivot, stalkMat);
            knuckles[i] = CreatePrimitive("RootKnuckle_" + suffix + "_" + i.ToString(), _pivot, _barkRidgeMat);
            buds[i] = CreatePrimitive("RootSapBud_" + suffix + "_" + i.ToString(), _pivot, _warningGlowMat);

            if (i < SegmentsPerArm - 1)
            {
                thornL[i] = CreatePrimitive("RootThornL_" + suffix + "_" + i.ToString(), _pivot, _barkRidgeMat);
                thornR[i] = CreatePrimitive("RootThornR_" + suffix + "_" + i.ToString(), _pivot, _barkDarkMat);
            }
            else
            {
                // Sharp crooked briar claw hook at the sweeping tip (matches Vine Lash tip silhouette)
                thornL[i] = CreatePrimitive("RootTipHook_" + suffix + "_" + i.ToString(), _pivot, _barkRidgeMat);
                thornR[i] = CreatePrimitive("RootTipSpur_" + suffix + "_" + i.ToString(), _pivot, _barkDarkMat);
            }
        }
    }

    private void UpdateArm(
        float directionSign,
        float innerRadius,
        float outerRadius,
        float writhePhase,
        float sweepBend,
        float[] swayPattern,
        Transform[] stalks,
        Transform[] knuckles,
        Transform[] thornL,
        Transform[] thornR,
        Transform[] buds)
    {
        float totalLength = Mathf.Max(2f, outerRadius - innerRadius);
        float clampedBend = Mathf.Clamp(sweepBend, -1f, 1f);

        // Compute articulated spine vertices directly in pivot space (zero alloc, stays tightly centered on hitbox)
        for (int i = 0; i <= SegmentsPerArm; i++)
        {
            float u = (float)i / (float)SegmentsPerArm;
            float baseZ = directionSign * (innerRadius + (totalLength * u));

            // Organic gnarl weave + subtle living writhe wave + slight trailing sweep momentum
            float liveSway = Mathf.Sin((u * 10.5f) - (writhePhase * 5.8f)) * 0.13f * Mathf.Sin(u * Mathf.PI);
            float dragOffset = -directionSign * clampedBend * (u * u) * 0.42f;
            float localX = swayPattern[i] + liveSway + dragOffset;

            float liveArch = Mathf.Sin((u * 9.0f) - (writhePhase * 4.6f)) * 0.045f * Mathf.Sin(u * Mathf.PI);
            float localY = HeightPattern[i] + liveArch;

            _spineBuffer[i] = new Vector3(localX, localY, baseZ);
        }

        for (int i = 0; i < SegmentsPerArm; i++)
        {
            float tMid = ((float)i + 0.5f) / (float)SegmentsPerArm;
            Vector3 p0 = _spineBuffer[i];
            Vector3 p1 = _spineBuffer[i + 1];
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

            // Thick gnarled ancient root base tapering sharply toward a briar whip tip
            float taper = Mathf.Pow(tMid, 0.85f);
            float width = Mathf.Lerp(0.66f, 0.13f, taper);
            float height = Mathf.Lerp(0.46f, 0.11f, taper);

            Transform stalk = stalks[i];
            if (stalk != null)
            {
                stalk.localPosition = (p0 + p1) * 0.5f;
                stalk.localRotation = segForward * Quaternion.Euler(0f, 0f, RollTwist[i] * directionSign);
                stalk.localScale = new Vector3(width, height, segLen * 1.16f);
            }

            // Gnarled wooden joint burl masking segment transitions organically
            Transform knuckle = knuckles[i];
            if (knuckle != null)
            {
                float kScale = Mathf.Lerp(0.70f, 0.18f, (float)i / (float)SegmentsPerArm);
                knuckle.localPosition = p0 + new Vector3(0f, height * 0.14f, 0f);
                knuckle.localRotation = segForward * Quaternion.Euler(14f, 26f * directionSign, -20f);
                knuckle.localScale = new Vector3(kScale * 0.88f, kScale * 0.72f, kScale * 1.18f);
            }

            if (i < SegmentsPerArm - 1)
            {
                LayoutSegmentThornsAndBud(
                    i,
                    tMid,
                    directionSign,
                    p0,
                    p1,
                    segForward,
                    segRight,
                    segUp,
                    width,
                    height,
                    thornL[i],
                    thornR[i],
                    buds[i]
                );
            }
            else
            {
                LayoutBriarTip(
                    directionSign,
                    p0,
                    p1,
                    segForward,
                    segRight,
                    segUp,
                    width,
                    segLen,
                    thornL[i],
                    thornR[i],
                    buds[i]
                );
            }
        }
    }

    private void LayoutSegmentThornsAndBud(
        int index,
        float t,
        float directionSign,
        Vector3 p0,
        Vector3 p1,
        Quaternion segForward,
        Vector3 segRight,
        Vector3 segUp,
        float width,
        float height,
        Transform leftThorn,
        Transform rightThorn,
        Transform bud)
    {
        float thornLen = Mathf.Lerp(0.95f, 0.36f, t);
        float thornThick = Mathf.Lerp(0.18f, 0.07f, t);

        if (leftThorn != null)
        {
            Vector3 anchorL = Vector3.Lerp(p0, p1, 0.34f);
            leftThorn.localPosition = anchorL - (segRight * (width * 0.56f)) + (segUp * (height * 0.24f));
            leftThorn.localRotation = segForward * Quaternion.Euler(-18f, -56f, 16f);
            leftThorn.localScale = new Vector3(thornThick, thornThick * 0.88f, thornLen);
        }

        if (rightThorn != null)
        {
            Vector3 anchorR = Vector3.Lerp(p0, p1, 0.72f);
            rightThorn.localPosition = anchorR + (segRight * (width * 0.56f)) + (segUp * (height * 0.08f));
            rightThorn.localRotation = segForward * Quaternion.Euler(-12f, 54f, -16f);
            rightThorn.localScale = new Vector3(thornThick * 0.94f, thornThick * 0.86f, thornLen * 0.90f);
        }

        // Small pulsing crimson sap bud tucked between thorns (matches Vine Lash organically, never an LED strip)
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
            if (_isHighSweepAccent == true)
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
        float segLen,
        Transform tipHook,
        Transform tipSpur,
        Transform tipBud)
    {
        if (tipHook != null)
        {
            tipHook.localPosition = p1 + (segRight * (0.12f * directionSign)) + (segUp * 0.06f);
            tipHook.localRotation = segForward * Quaternion.Euler(-14f, 28f * directionSign, 10f);
            tipHook.localScale = new Vector3(width * 0.78f, width * 0.72f, segLen * 0.72f);
        }

        if (tipSpur != null)
        {
            tipSpur.localPosition = Vector3.Lerp(p0, p1, 0.65f) - (segRight * (width * 0.55f * directionSign)) + (segUp * 0.08f);
            tipSpur.localRotation = segForward * Quaternion.Euler(-22f, -48f * directionSign, -14f);
            tipSpur.localScale = new Vector3(width * 0.62f, width * 0.58f, segLen * 0.50f);
        }

        if (tipBud != null)
        {
            tipBud.localPosition = Vector3.Lerp(p0, p1, 0.78f) + (segUp * 0.07f);
            tipBud.localRotation = segForward * Quaternion.Euler(-6f, 12f * directionSign, 0f);
            tipBud.localScale = new Vector3(0.10f, 0.09f, segLen * 0.55f);
        }
    }

    private Transform CreatePrimitive(string objectName, Transform parent, Material material)
    {
        GameObject cubeObj = GameObject.CreatePrimitive(PrimitiveType.Cube);
        cubeObj.name = objectName;
        cubeObj.transform.SetParent(parent, false);

        Collider col = cubeObj.GetComponent<Collider>();
        if (col != null)
        {
            Object.Destroy(col);
        }

        Renderer renderer = cubeObj.GetComponent<Renderer>();
        if (renderer != null)
        {
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        return cubeObj.transform;
    }
}
