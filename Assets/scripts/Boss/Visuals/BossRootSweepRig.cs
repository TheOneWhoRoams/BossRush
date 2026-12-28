using UnityEngine;
using UnityEngine.Rendering;

public class BossRootSweepRig
{
    private const int SegmentsPerArm = 7;

    private static readonly float[] SwayPatternPos = new float[] { 0.00f, 0.34f, -0.28f, 0.42f, -0.36f, 0.26f, -0.18f, 0.00f };
    private static readonly float[] SwayPatternNeg = new float[] { 0.00f, -0.30f, 0.36f, -0.32f, 0.40f, -0.24f, 0.20f, 0.00f };
    private static readonly float[] HeightPattern = new float[] { 0.05f, 0.03f, -0.02f, 0.04f, -0.02f, 0.02f, -0.03f, -0.05f };
    private static readonly float[] RollPattern = new float[] { 12f, -17f, 15f, -13f, 19f, -15f, 11f };

    private Transform _pivot;
    private Material _barkDarkMat;
    private Material _barkRidgeMat;
    private Material _warningGlowMat;
    private bool _isHighSweepAccent;
    private BossRootSweepBeamRig _beamRig;
    private readonly Transform[] _armPosSegments = new Transform[SegmentsPerArm];
    private readonly Transform[] _armNegSegments = new Transform[SegmentsPerArm];
    private readonly Transform[] _armPosKnuckles = new Transform[SegmentsPerArm];
    private readonly Transform[] _armNegKnuckles = new Transform[SegmentsPerArm];
    private readonly Transform[] _armPosCracks = new Transform[SegmentsPerArm];
    private readonly Transform[] _armNegCracks = new Transform[SegmentsPerArm];
    private readonly Transform[] _armPosThorns = new Transform[SegmentsPerArm];
    private readonly Transform[] _armNegThorns = new Transform[SegmentsPerArm];
    private readonly Renderer[] _armPosKnuckleRenderers = new Renderer[SegmentsPerArm];
    private readonly Renderer[] _armNegKnuckleRenderers = new Renderer[SegmentsPerArm];
    private readonly Renderer[] _armPosThornRenderers = new Renderer[SegmentsPerArm];
    private readonly Renderer[] _armNegThornRenderers = new Renderer[SegmentsPerArm];

    private float _cachedInnerRadius = -1f;
    private float _cachedOuterRadius = -1f;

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
            _armPosSegments,
            _armPosKnuckles,
            _armPosCracks,
            _armPosThorns,
            _armPosKnuckleRenderers,
            _armPosThornRenderers,
            barkDarkMat,
            barkRidgeMat,
            warningGlowMat
        );

        BuildArm(
            "Neg",
            _armNegSegments,
            _armNegKnuckles,
            _armNegCracks,
            _armNegThorns,
            _armNegKnuckleRenderers,
            _armNegThornRenderers,
            barkDarkMat,
            barkRidgeMat,
            warningGlowMat
        );

        _beamRig = new BossRootSweepBeamRig();
        _beamRig.Build(parent);

        SetVisible(false);
    }

    public void SetHighSweepAccent(bool isHighSweep)
    {
        if (_isHighSweepAccent == isHighSweep)
        {
            return;
        }

        _isHighSweepAccent = isHighSweep;
        Material knuckleMat = _barkRidgeMat;
        Material thornMat = _barkDarkMat;
        if (_isHighSweepAccent == true)
        {
            knuckleMat = _warningGlowMat;
            thornMat = _warningGlowMat;
        }

        ApplyAccentMaterials(_armPosKnuckleRenderers, _armPosThornRenderers, knuckleMat, thornMat);
        ApplyAccentMaterials(_armNegKnuckleRenderers, _armNegThornRenderers, knuckleMat, thornMat);

        // Force crack scale update cleanly on next UpdateVisual
        _cachedInnerRadius = -1f;
        _cachedOuterRadius = -1f;
    }

    private void ApplyAccentMaterials(Renderer[] knuckleRenderers, Renderer[] thornRenderers, Material knuckleMat, Material thornMat)
    {
        for (int i = 0; i < SegmentsPerArm; i++)
        {
            if (knuckleRenderers[i] != null && knuckleMat != null)
            {
                knuckleRenderers[i].sharedMaterial = knuckleMat;
            }
            if (thornRenderers[i] != null && thornMat != null)
            {
                thornRenderers[i].sharedMaterial = thornMat;
            }
        }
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

    public void Dispose()
    {
        if (_beamRig != null)
        {
            _beamRig.Dispose();
            _beamRig = null;
        }
    }

    public void UpdateVisual(
        Vector3 trunkCenterXZ,
        float armY,
        float yawDegrees,
        float innerRadius,
        float outerRadius)
    {
        if (_pivot == null)
        {
            return;
        }

        _pivot.position = new Vector3(trunkCenterXZ.x, armY, trunkCenterXZ.z);
        _pivot.rotation = Quaternion.Euler(0f, yawDegrees, 0f);

        bool radiusChanged = Mathf.Abs(innerRadius - _cachedInnerRadius) > 0.02f
            || Mathf.Abs(outerRadius - _cachedOuterRadius) > 0.02f;

        if (radiusChanged == true)
        {
            _cachedInnerRadius = innerRadius;
            _cachedOuterRadius = outerRadius;
            LayoutArm(1f, innerRadius, outerRadius, SwayPatternPos, _armPosSegments, _armPosKnuckles, _armPosCracks, _armPosThorns);
            LayoutArm(-1f, innerRadius, outerRadius, SwayPatternNeg, _armNegSegments, _armNegKnuckles, _armNegCracks, _armNegThorns);
        }
    }

    private void BuildArm(
        string suffix,
        Transform[] segments,
        Transform[] knuckles,
        Transform[] cracks,
        Transform[] thorns,
        Renderer[] knuckleRenderers,
        Renderer[] thornRenderers,
        Material barkDarkMat,
        Material barkRidgeMat,
        Material warningGlowMat)
    {
        for (int i = 0; i < SegmentsPerArm; i++)
        {
            Material segMat = barkDarkMat;
            if ((i % 2) == 1)
            {
                segMat = barkRidgeMat;
            }

            segments[i] = CreatePrimitive("RootSeg_" + suffix + "_" + i.ToString(), _pivot, segMat);
            knuckles[i] = CreatePrimitive("RootKnuckle_" + suffix + "_" + i.ToString(), _pivot, barkRidgeMat);
            cracks[i] = CreatePrimitive("RootSapCrack_" + suffix + "_" + i.ToString(), _pivot, warningGlowMat);
            thorns[i] = CreatePrimitive("RootThorn_" + suffix + "_" + i.ToString(), _pivot, barkDarkMat);

            knuckleRenderers[i] = knuckles[i].GetComponent<Renderer>();
            thornRenderers[i] = thorns[i].GetComponent<Renderer>();
        }
    }

    private void LayoutArm(
        float directionSign,
        float innerRadius,
        float outerRadius,
        float[] swayPattern,
        Transform[] segments,
        Transform[] knuckles,
        Transform[] cracks,
        Transform[] thorns)
    {
        float totalLength = Mathf.Max(2f, outerRadius - innerRadius);

        for (int i = 0; i < SegmentsPerArm; i++)
        {
            float t0 = (float)i / (float)SegmentsPerArm;
            float t1 = (float)(i + 1) / (float)SegmentsPerArm;
            float tMid = (t0 + t1) * 0.5f;

            Vector3 p0 = new Vector3(
                swayPattern[i],
                HeightPattern[i],
                directionSign * (innerRadius + (totalLength * t0))
            );
            Vector3 p1 = new Vector3(
                swayPattern[i + 1],
                HeightPattern[i + 1],
                directionSign * (innerRadius + (totalLength * t1))
            );

            Vector3 delta = p1 - p0;
            float segLen = delta.magnitude;
            if (segLen < 0.05f)
            {
                segLen = 0.05f;
            }

            Quaternion segForward = Quaternion.LookRotation(delta / segLen, Vector3.up);
            float width = Mathf.Lerp(0.68f, 0.18f, tMid);
            float height = Mathf.Lerp(0.44f, 0.17f, tMid);

            Transform seg = segments[i];
            if (seg != null)
            {
                seg.localPosition = (p0 + p1) * 0.5f;
                seg.localRotation = segForward * Quaternion.Euler(0f, 0f, RollPattern[i] * directionSign);
                seg.localScale = new Vector3(width, height, segLen * 1.10f);
            }

            float jointWidth = Mathf.Lerp(0.74f, 0.24f, t0);
            float jointHeight = Mathf.Lerp(0.48f, 0.20f, t0);

            Transform knuckle = knuckles[i];
            if (knuckle != null)
            {
                knuckle.localPosition = p0 + new Vector3(0f, 0.03f, 0f);
                knuckle.localRotation = segForward * Quaternion.Euler(10f, 22f * directionSign, -16f);
                knuckle.localScale = new Vector3(jointWidth * 0.92f, jointHeight * 0.88f, jointWidth * 1.15f);
            }

            // Sparse glowing sap fissure tucked into each root joint rather than a solid neon bar
            Transform crack = cracks[i];
            if (crack != null)
            {
                float sideSign = 1f;
                if ((i % 2) == 1)
                {
                    sideSign = -1f;
                }

                crack.localPosition = p0 + new Vector3(sideSign * width * 0.16f, (height * 0.44f) + 0.02f, 0f);
                crack.localRotation = segForward * Quaternion.Euler(6f, sideSign * 28f, sideSign * 14f);

                float crackWidth = 0.09f;
                float crackHeight = 0.08f;
                float crackLen = Mathf.Lerp(0.72f, 0.34f, tMid);
                if (_isHighSweepAccent == true)
                {
                    crackWidth = 0.20f;
                    crackHeight = 0.16f;
                    crackLen = Mathf.Lerp(1.35f, 0.75f, tMid);
                }

                crack.localScale = new Vector3(crackWidth, crackHeight, crackLen);
            }

            // Side jagged bark spur angled outward along the root
            Transform thorn = thorns[i];
            if (thorn != null)
            {
                float thornSide = -1f;
                if ((i % 2) == 1)
                {
                    thornSide = 1f;
                }

                Vector3 spurBase = Vector3.Lerp(p0, p1, 0.55f);
                thorn.localPosition = spurBase + new Vector3(thornSide * width * 0.45f, height * 0.28f, 0f);
                thorn.localRotation = segForward * Quaternion.Euler(-22f, thornSide * 48f, thornSide * -18f);
                float thornLen = Mathf.Lerp(0.78f, 0.35f, tMid);
                thorn.localScale = new Vector3(0.14f, 0.13f, thornLen);
            }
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
