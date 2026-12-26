using UnityEngine;
using UnityEngine.Rendering;

public class BossVineLashRig
{
    private const int SegmentCount = 7;
    private const float VineHeightOffset = 0.98f;
    private const float TrunkStartOffset = 1.10f;

    private static readonly float[] PitchUndulation = new float[] { 4f, -6f, 5f, -5f, 4f, -4f, 3f };
    private static readonly float[] RollTwist = new float[] { 14f, -18f, 16f, -15f, 20f, -17f, 12f };

    private Transform _pivot;
    private readonly Transform[] _jointPivots = new Transform[SegmentCount];
    private readonly Transform[] _segmentMeshes = new Transform[SegmentCount];
    private readonly Transform[] _thornLeft = new Transform[SegmentCount];
    private readonly Transform[] _thornRight = new Transform[SegmentCount];
    private readonly Transform[] _sapBuds = new Transform[SegmentCount];

    public void Build(
        Transform parent,
        Material barkDarkMat,
        Material barkRidgeMat,
        Material warningGlowMat)
    {
        GameObject pivotObj = new GameObject("VineLashPivot");
        pivotObj.transform.SetParent(parent, false);
        _pivot = pivotObj.transform;

        Transform currentParent = _pivot;
        for (int i = 0; i < SegmentCount; i++)
        {
            GameObject jointObj = new GameObject("VineJoint_" + i.ToString());
            jointObj.transform.SetParent(currentParent, false);
            _jointPivots[i] = jointObj.transform;

            Material stalkMat = barkDarkMat;
            if ((i % 2) == 1)
            {
                stalkMat = barkRidgeMat;
            }

            _segmentMeshes[i] = CreatePrimitive("VineStalk_" + i.ToString(), _jointPivots[i], stalkMat);

            if (i < SegmentCount - 1)
            {
                _thornLeft[i] = CreatePrimitive("VineThornL_" + i.ToString(), _jointPivots[i], barkRidgeMat);
                _thornRight[i] = CreatePrimitive("VineThornR_" + i.ToString(), _jointPivots[i], barkDarkMat);
                _sapBuds[i] = CreatePrimitive("VineSapBud_" + i.ToString(), _jointPivots[i], warningGlowMat);
            }
            else
            {
                // Sharp hooked crimson-veined briar tip at the lash end
                _thornLeft[i] = CreatePrimitive("VineTipHook_" + i.ToString(), _jointPivots[i], barkRidgeMat);
                _sapBuds[i] = CreatePrimitive("VineTipGlow_" + i.ToString(), _jointPivots[i], warningGlowMat);
            }

            currentParent = _jointPivots[i];
        }

        SetVisible(false);
    }

    public void SetVisible(bool isVisible)
    {
        if (_pivot != null && _pivot.gameObject.activeSelf != isVisible)
        {
            _pivot.gameObject.SetActive(isVisible);
        }
    }

    public void UpdateVisual(
        Vector3 trunkCenterXZ,
        float floorY,
        float yawDegrees,
        float reach,
        float extensionFactor,
        float whipBend)
    {
        if (_pivot == null)
        {
            return;
        }

        float clampedExt = Mathf.Clamp01(extensionFactor);
        float totalLength = Mathf.Max(0.35f, reach * clampedExt);
        float segLen = totalLength / (float)SegmentCount;
        float clampedBend = Mathf.Clamp(whipBend, -1.25f, 1.25f);

        _pivot.position = new Vector3(trunkCenterXZ.x, floorY + VineHeightOffset, trunkCenterXZ.z);
        _pivot.rotation = Quaternion.Euler(0f, yawDegrees, 0f);

        for (int i = 0; i < SegmentCount; i++)
        {
            Transform joint = _jointPivots[i];
            if (joint == null)
            {
                continue;
            }

            float t = (float)i / (float)(SegmentCount - 1);

            if (i == 0)
            {
                joint.localPosition = new Vector3(0f, 0f, TrunkStartOffset);
            }
            else
            {
                joint.localPosition = new Vector3(0f, 0f, segLen);
            }

            // Whip curvature escalates gently toward the outer tip segments
            float bendWeight = Mathf.Lerp(0.45f, 1.35f, t);
            float jointYaw = clampedBend * 14f * bendWeight;
            float jointPitch = PitchUndulation[i] * clampedExt;
            joint.localRotation = Quaternion.Euler(jointPitch, jointYaw, 0f);

            float width = Mathf.Lerp(0.38f, 0.10f, t);
            float height = Mathf.Lerp(0.34f, 0.09f, t);

            Transform stalk = _segmentMeshes[i];
            if (stalk != null)
            {
                stalk.localPosition = new Vector3(0f, 0f, segLen * 0.5f);
                stalk.localRotation = Quaternion.Euler(0f, 0f, RollTwist[i]);
                stalk.localScale = new Vector3(width, height, segLen * 1.14f);
            }

            if (i < SegmentCount - 1)
            {
                LayoutSegmentThorns(i, t, width, height, segLen);
            }
            else
            {
                LayoutTipHook(width, segLen);
            }
        }
    }

    private void LayoutSegmentThorns(int index, float t, float width, float height, float segLen)
    {
        float thornLen = Mathf.Lerp(0.46f, 0.22f, t);
        float thornThick = Mathf.Lerp(0.10f, 0.055f, t);

        Transform leftThorn = _thornLeft[index];
        if (leftThorn != null)
        {
            leftThorn.localPosition = new Vector3(-width * 0.52f, height * 0.22f, segLen * 0.35f);
            leftThorn.localRotation = Quaternion.Euler(-16f, -54f, 14f);
            leftThorn.localScale = new Vector3(thornThick, thornThick, thornLen);
        }

        Transform rightThorn = _thornRight[index];
        if (rightThorn != null)
        {
            rightThorn.localPosition = new Vector3(width * 0.52f, -height * 0.14f, segLen * 0.72f);
            rightThorn.localRotation = Quaternion.Euler(12f, 52f, -14f);
            rightThorn.localScale = new Vector3(thornThick, thornThick, thornLen * 0.92f);
        }

        // Small pulsing crimson sap bud tucked between thorns (not a full strip)
        Transform bud = _sapBuds[index];
        if (bud != null)
        {
            float side = 1f;
            if ((index % 2) == 1)
            {
                side = -1f;
            }

            bud.localPosition = new Vector3(side * width * 0.36f, height * 0.38f, segLen * 0.52f);
            bud.localRotation = Quaternion.Euler(18f, side * 24f, 0f);
            float budSize = Mathf.Lerp(0.13f, 0.08f, t);
            bud.localScale = new Vector3(budSize, budSize, budSize * 1.8f);
        }
    }

    private void LayoutTipHook(float width, float segLen)
    {
        Transform tipHook = _thornLeft[SegmentCount - 1];
        if (tipHook != null)
        {
            tipHook.localPosition = new Vector3(0.04f, 0.04f, segLen * 1.05f);
            tipHook.localRotation = Quaternion.Euler(-14f, 22f, 0f);
            tipHook.localScale = new Vector3(width * 0.75f, width * 0.75f, segLen * 0.85f);
        }

        Transform tipGlow = _sapBuds[SegmentCount - 1];
        if (tipGlow != null)
        {
            tipGlow.localPosition = new Vector3(0f, 0.05f, segLen * 0.75f);
            tipGlow.localRotation = Quaternion.identity;
            tipGlow.localScale = new Vector3(0.08f, 0.08f, segLen * 0.75f);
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
