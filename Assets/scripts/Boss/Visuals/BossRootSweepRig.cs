using UnityEngine;

public class BossRootSweepRig
{
    private static readonly float[] SwayPatternPos = new float[]
    {
        0.00f, 0.28f, -0.34f, 0.36f, -0.26f, 0.38f, -0.32f, 0.30f, -0.35f, 0.26f, -0.22f, 0.16f, 0.00f
    };

    private static readonly float[] SwayPatternNeg = new float[]
    {
        0.00f, -0.30f, 0.34f, -0.28f, 0.36f, -0.34f, 0.28f, -0.36f, 0.30f, -0.24f, 0.22f, -0.15f, 0.00f
    };

    private Transform _pivot;
    private bool _isHighSweepAccent;
    private BossRootSweepBeamRig _beamRig;

    private readonly BossRootSweepArmLayout _armPos = new BossRootSweepArmLayout();
    private readonly BossRootSweepArmLayout _armNeg = new BossRootSweepArmLayout();
    private readonly Vector3[] _spineBuffer = new Vector3[BossRootSweepArmLayout.SegmentsPerArm + 1];

    public void Build(
        Transform parent,
        Material barkDarkMat,
        Material barkRidgeMat,
        Material warningGlowMat,
        Texture sharedRuneTexture = null)
    {
        GameObject pivotObj = new GameObject("RootSweepPivot");
        pivotObj.transform.SetParent(parent, false);
        _pivot = pivotObj.transform;

        _armPos.Build("Pos", _pivot, barkDarkMat, barkRidgeMat, warningGlowMat);
        _armNeg.Build("Neg", _pivot, barkDarkMat, barkRidgeMat, warningGlowMat);

        _beamRig = new BossRootSweepBeamRig();
        _beamRig.Build(parent, sharedRuneTexture);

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

        _armPos.UpdateArm(1f, innerRadius, outerRadius, writhePhase, sweepBend, _isHighSweepAccent, SwayPatternPos, _spineBuffer);
        _armNeg.UpdateArm(-1f, innerRadius, outerRadius, writhePhase + 1.9f, sweepBend, _isHighSweepAccent, SwayPatternNeg, _spineBuffer);
    }

    public void Dispose()
    {
        if (_beamRig != null)
        {
            _beamRig.Dispose();
            _beamRig = null;
        }

        if (_pivot != null)
        {
            Object.Destroy(_pivot.gameObject);
            _pivot = null;
        }
    }
}
