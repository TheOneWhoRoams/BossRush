using UnityEngine;

public struct PlayerRollPoseOffsets
{
    public Vector3 TorsoPos;
    public Vector3 TorsoEuler;
    public Vector3 HeadPos;
    public Vector3 HeadEuler;
    public Vector3 LeftFootPos;
    public Vector3 LeftFootEuler;
    public Vector3 RightFootPos;
    public Vector3 RightFootEuler;
    public Vector3 LeftHandPos;
    public Vector3 LeftHandEuler;
    public Vector3 RightHandPos;
    public Vector3 RightHandEuler;
}

public class PlayerDirectionalRollPoseHelper
{
    private const float FullSpinDegrees = 360f;

    public void ComputeCardinalWeights(
        float localRollX,
        float localRollZ,
        out float forwardW,
        out float backwardW,
        out float leftW,
        out float rightW)
    {
        float rawF = Mathf.Clamp01(localRollZ);
        float rawB = Mathf.Clamp01(-localRollZ);
        float rawR = Mathf.Clamp01(localRollX);
        float rawL = Mathf.Clamp01(-localRollX);

        float sum = rawF + rawB + rawL + rawR;
        if (sum <= 0.0001f)
        {
            forwardW = 1f;
            backwardW = 0f;
            leftW = 0f;
            rightW = 0f;
            return;
        }

        forwardW = rawF / sum;
        backwardW = rawB / sum;
        leftW = rawL / sum;
        rightW = rawR / sum;
    }

    public void ApplyLeapRootTransform(
        Transform visualRoot,
        float easedSpin,
        float arcSin,
        float localRollX,
        float localRollZ)
    {
        if (visualRoot == null)
        {
            return;
        }

        float forwardW;
        float backwardW;
        float leftW;
        float rightW;
        ComputeCardinalWeights(localRollX, localRollZ, out forwardW, out backwardW, out leftW, out rightW);

        // Backflip gets an athletic higher arc; lateral barrel rolls hug tighter to the floor
        float hopHeight = (0.26f * forwardW) + (0.34f * backwardW) + (0.22f * (leftW + rightW));
        visualRoot.localPosition = new Vector3(0f, arcSin * hopHeight, 0f);

        // Exact perpendicular spin axis in Unity left-handed coords: Cross(Up, (x, 0, z)) = (z, 0, -x)
        Vector3 spinAxis = new Vector3(localRollZ, 0f, -localRollX);
        if (spinAxis.sqrMagnitude < 0.0001f)
        {
            spinAxis = Vector3.right;
        }
        else
        {
            spinAxis.Normalize();
        }

        visualRoot.localRotation = Quaternion.AngleAxis(FullSpinDegrees * easedSpin, spinAxis);

        float lateralStretch = leftW + rightW;
        float scaleX = Mathf.Lerp(1f - (0.08f * arcSin), 1f + (0.14f * arcSin), lateralStretch);
        float scaleY = 1f - (0.06f * arcSin);
        float scaleZ = Mathf.Lerp(1f + (0.14f * arcSin), 1f - (0.08f * arcSin), lateralStretch);
        visualRoot.localScale = new Vector3(scaleX, scaleY, scaleZ);
    }

    public PlayerRollPoseOffsets BuildLeapTuckPose(float localRollX, float localRollZ)
    {
        float fW;
        float bW;
        float lW;
        float rW;
        ComputeCardinalWeights(localRollX, localRollZ, out fW, out bW, out lW, out rW);

        PlayerRollPoseOffsets f = CreateForwardTuck();
        PlayerRollPoseOffsets b = CreateBackflipTuck();
        PlayerRollPoseOffsets l = CreateLeftBarrelTuck();
        PlayerRollPoseOffsets r = CreateRightBarrelTuck();

        return BlendPoses(ref f, fW, ref b, bW, ref l, lW, ref r, rW);
    }

    public PlayerRollPoseOffsets BuildRecoverySkidPose(
        float localRollX,
        float localRollZ,
        float crouchWeight,
        float rootDropY,
        Vector3 swordIdleEuler)
    {
        float fW;
        float bW;
        float lW;
        float rW;
        ComputeCardinalWeights(localRollX, localRollZ, out fW, out bW, out lW, out rW);

        PlayerRollPoseOffsets f = CreateForwardRecovery(crouchWeight, rootDropY, swordIdleEuler);
        PlayerRollPoseOffsets b = CreateBackwardRecovery(crouchWeight, rootDropY, swordIdleEuler);
        PlayerRollPoseOffsets l = CreateLeftRecovery(crouchWeight, rootDropY, swordIdleEuler);
        PlayerRollPoseOffsets r = CreateRightRecovery(crouchWeight, rootDropY, swordIdleEuler);

        return BlendPoses(ref f, fW, ref b, bW, ref l, lW, ref r, rW);
    }

    private PlayerRollPoseOffsets CreateForwardTuck()
    {
        PlayerRollPoseOffsets p = new PlayerRollPoseOffsets();
        p.TorsoPos = new Vector3(0f, 0.02f, 0f);
        p.TorsoEuler = new Vector3(26f, 0f, 0f);
        p.HeadPos = new Vector3(0f, -0.22f, 0.14f);
        p.HeadEuler = new Vector3(34f, 0f, 0f);
        p.LeftFootPos = new Vector3(0.04f, 0.44f, -0.10f);
        p.LeftFootEuler = new Vector3(-58f, 0f, 0f);
        p.RightFootPos = new Vector3(-0.04f, 0.44f, -0.10f);
        p.RightFootEuler = new Vector3(-58f, 0f, 0f);
        p.LeftHandPos = new Vector3(0.24f, 0.04f, 0.24f);
        p.LeftHandEuler = new Vector3(40f, 0f, 18f);
        p.RightHandPos = new Vector3(-0.22f, 0.04f, 0.16f);
        p.RightHandEuler = new Vector3(-68f, 12f, -16f);
        return p;
    }

    private PlayerRollPoseOffsets CreateBackflipTuck()
    {
        PlayerRollPoseOffsets p = new PlayerRollPoseOffsets();
        p.TorsoPos = new Vector3(0f, 0.04f, -0.02f);
        p.TorsoEuler = new Vector3(-22f, 0f, 0f);
        p.HeadPos = new Vector3(0f, -0.16f, -0.10f);
        p.HeadEuler = new Vector3(-24f, 0f, 0f);
        p.LeftFootPos = new Vector3(0.05f, 0.48f, 0.22f);
        p.LeftFootEuler = new Vector3(54f, 0f, 0f);
        p.RightFootPos = new Vector3(-0.05f, 0.48f, 0.22f);
        p.RightFootEuler = new Vector3(54f, 0f, 0f);
        p.LeftHandPos = new Vector3(0.24f, 0.10f, 0.22f);
        p.LeftHandEuler = new Vector3(-42f, 18f, 22f);
        p.RightHandPos = new Vector3(-0.20f, 0.08f, 0.18f);
        p.RightHandEuler = new Vector3(-34f, 24f, -44f);
        return p;
    }

    private PlayerRollPoseOffsets CreateLeftBarrelTuck()
    {
        PlayerRollPoseOffsets p = new PlayerRollPoseOffsets();
        p.TorsoPos = new Vector3(-0.02f, 0.02f, 0f);
        p.TorsoEuler = new Vector3(14f, 12f, 16f);
        p.HeadPos = new Vector3(-0.04f, -0.18f, 0.08f);
        p.HeadEuler = new Vector3(18f, -10f, 12f);
        p.LeftFootPos = new Vector3(0.06f, 0.42f, 0.02f);
        p.LeftFootEuler = new Vector3(-32f, 0f, 24f);
        p.RightFootPos = new Vector3(-0.06f, 0.44f, -0.04f);
        p.RightFootEuler = new Vector3(-36f, 0f, 20f);
        p.LeftHandPos = new Vector3(0.24f, 0.06f, 0.20f);
        p.LeftHandEuler = new Vector3(26f, 18f, 28f);
        p.RightHandPos = new Vector3(-0.22f, 0.04f, 0.14f);
        p.RightHandEuler = new Vector3(-44f, 26f, -34f);
        return p;
    }

    private PlayerRollPoseOffsets CreateRightBarrelTuck()
    {
        PlayerRollPoseOffsets p = new PlayerRollPoseOffsets();
        p.TorsoPos = new Vector3(0.02f, 0.02f, 0f);
        p.TorsoEuler = new Vector3(14f, -12f, -16f);
        p.HeadPos = new Vector3(0.04f, -0.18f, 0.08f);
        p.HeadEuler = new Vector3(18f, 10f, -12f);
        p.LeftFootPos = new Vector3(0.06f, 0.44f, -0.04f);
        p.LeftFootEuler = new Vector3(-36f, 0f, -20f);
        p.RightFootPos = new Vector3(-0.06f, 0.42f, 0.02f);
        p.RightFootEuler = new Vector3(-32f, 0f, -24f);
        p.LeftHandPos = new Vector3(0.26f, 0.06f, 0.18f);
        p.LeftHandEuler = new Vector3(22f, 24f, 14f);
        p.RightHandPos = new Vector3(-0.18f, 0.04f, 0.14f);
        p.RightHandEuler = new Vector3(-48f, 16f, -24f);
        return p;
    }

    private PlayerRollPoseOffsets CreateForwardRecovery(float cw, float rootDropY, Vector3 swordIdleEuler)
    {
        PlayerRollPoseOffsets p = new PlayerRollPoseOffsets();
        p.TorsoPos = new Vector3(0f, -0.04f * cw, 0.06f * cw);
        p.TorsoEuler = new Vector3(28f * cw, -12f * cw, 0f);
        p.HeadPos = new Vector3(0f, -0.06f * cw, 0.12f * cw);
        p.HeadEuler = new Vector3(-10f * cw, 10f * cw, 0f);
        p.LeftFootPos = new Vector3(-0.04f * cw, (-rootDropY) + (0.04f * cw), 0.34f * cw);
        p.LeftFootEuler = new Vector3(-26f * cw, 0f, 0f);
        p.RightFootPos = new Vector3(0.06f * cw, -rootDropY, -0.26f * cw);
        p.RightFootEuler = new Vector3(22f * cw, 0f, 0f);
        p.LeftHandPos = new Vector3(0.14f * cw, -0.44f * cw, 0.36f * cw);
        p.LeftHandEuler = new Vector3(52f * cw, 0f, -14f * cw);
        p.RightHandPos = new Vector3(0.18f * cw, -0.14f * cw, -0.26f * cw);
        p.RightHandEuler = Vector3.Lerp(swordIdleEuler, swordIdleEuler + new Vector3(28f, 24f, 18f), cw);
        return p;
    }

    private PlayerRollPoseOffsets CreateBackwardRecovery(float cw, float rootDropY, Vector3 swordIdleEuler)
    {
        PlayerRollPoseOffsets p = new PlayerRollPoseOffsets();
        p.TorsoPos = new Vector3(0f, -0.05f * cw, -0.06f * cw);
        p.TorsoEuler = new Vector3(22f * cw, 14f * cw, 0f);
        p.HeadPos = new Vector3(0f, -0.06f * cw, 0.08f * cw);
        p.HeadEuler = new Vector3(-12f * cw, -12f * cw, 0f);
        // Heels dug forward into ground braking backward slide
        p.LeftFootPos = new Vector3(-0.08f * cw, (-rootDropY) + (0.04f * cw), 0.32f * cw);
        p.LeftFootEuler = new Vector3(-28f * cw, -10f * cw, 0f);
        p.RightFootPos = new Vector3(0.10f * cw, (-rootDropY) + (0.02f * cw), 0.14f * cw);
        p.RightFootEuler = new Vector3(-22f * cw, 12f * cw, 0f);
        // Left gauntlet braces low-back; battleaxe poised forward-ready in defensive guard
        p.LeftHandPos = new Vector3(-0.06f * cw, -0.34f * cw, -0.26f * cw);
        p.LeftHandEuler = new Vector3(-36f * cw, 12f * cw, 18f * cw);
        p.RightHandPos = new Vector3(-0.04f * cw, 0.02f * cw, 0.24f * cw);
        p.RightHandEuler = Vector3.Lerp(swordIdleEuler, new Vector3(8f, 24f, -54f), cw);
        return p;
    }

    private PlayerRollPoseOffsets CreateLeftRecovery(float cw, float rootDropY, Vector3 swordIdleEuler)
    {
        PlayerRollPoseOffsets p = new PlayerRollPoseOffsets();
        p.TorsoPos = new Vector3(0.06f * cw, -0.05f * cw, 0.02f * cw);
        p.TorsoEuler = new Vector3(16f * cw, 16f * cw, -18f * cw);
        p.HeadPos = new Vector3(0.03f * cw, -0.05f * cw, 0.06f * cw);
        p.HeadEuler = new Vector3(-6f * cw, -14f * cw, 12f * cw);
        // Outer left boot plants wide to arrest leftward slide; right boot trails
        p.LeftFootPos = new Vector3(-0.30f * cw, (-rootDropY) + (0.03f * cw), 0.10f * cw);
        p.LeftFootEuler = new Vector3(-12f * cw, -22f * cw, 22f * cw);
        p.RightFootPos = new Vector3(0.18f * cw, -rootDropY, -0.10f * cw);
        p.RightFootEuler = new Vector3(10f * cw, -14f * cw, 14f * cw);
        p.LeftHandPos = new Vector3(-0.18f * cw, -0.38f * cw, 0.20f * cw);
        p.LeftHandEuler = new Vector3(38f * cw, 0f, 26f * cw);
        p.RightHandPos = new Vector3(0.08f * cw, -0.02f * cw, 0.14f * cw);
        p.RightHandEuler = Vector3.Lerp(swordIdleEuler, new Vector3(10f, 36f, -46f), cw);
        return p;
    }

    private PlayerRollPoseOffsets CreateRightRecovery(float cw, float rootDropY, Vector3 swordIdleEuler)
    {
        PlayerRollPoseOffsets p = new PlayerRollPoseOffsets();
        p.TorsoPos = new Vector3(-0.06f * cw, -0.05f * cw, 0.02f * cw);
        p.TorsoEuler = new Vector3(16f * cw, -16f * cw, 18f * cw);
        p.HeadPos = new Vector3(-0.03f * cw, -0.05f * cw, 0.06f * cw);
        p.HeadEuler = new Vector3(-6f * cw, 14f * cw, -12f * cw);
        // Outer right boot plants wide to arrest rightward slide; left boot trails
        p.LeftFootPos = new Vector3(-0.18f * cw, -rootDropY, -0.10f * cw);
        p.LeftFootEuler = new Vector3(10f * cw, 14f * cw, -14f * cw);
        p.RightFootPos = new Vector3(0.30f * cw, (-rootDropY) + (0.03f * cw), 0.10f * cw);
        p.RightFootEuler = new Vector3(-12f * cw, 22f * cw, -22f * cw);
        p.LeftHandPos = new Vector3(-0.22f * cw, -0.10f * cw, 0.16f * cw);
        p.LeftHandEuler = new Vector3(-20f * cw, 14f * cw, 28f * cw);
        p.RightHandPos = new Vector3(0.22f * cw, -0.18f * cw, 0.08f * cw);
        p.RightHandEuler = Vector3.Lerp(swordIdleEuler, new Vector3(22f, 52f, -30f), cw);
        return p;
    }

    private PlayerRollPoseOffsets BlendPoses(
        ref PlayerRollPoseOffsets f, float fW,
        ref PlayerRollPoseOffsets b, float bW,
        ref PlayerRollPoseOffsets l, float lW,
        ref PlayerRollPoseOffsets r, float rW)
    {
        PlayerRollPoseOffsets o = new PlayerRollPoseOffsets();
        o.TorsoPos = (f.TorsoPos * fW) + (b.TorsoPos * bW) + (l.TorsoPos * lW) + (r.TorsoPos * rW);
        o.TorsoEuler = (f.TorsoEuler * fW) + (b.TorsoEuler * bW) + (l.TorsoEuler * lW) + (r.TorsoEuler * rW);
        o.HeadPos = (f.HeadPos * fW) + (b.HeadPos * bW) + (l.HeadPos * lW) + (r.HeadPos * rW);
        o.HeadEuler = (f.HeadEuler * fW) + (b.HeadEuler * bW) + (l.HeadEuler * lW) + (r.HeadEuler * rW);
        o.LeftFootPos = (f.LeftFootPos * fW) + (b.LeftFootPos * bW) + (l.LeftFootPos * lW) + (r.LeftFootPos * rW);
        o.LeftFootEuler = (f.LeftFootEuler * fW) + (b.LeftFootEuler * bW) + (l.LeftFootEuler * lW) + (r.LeftFootEuler * rW);
        o.RightFootPos = (f.RightFootPos * fW) + (b.RightFootPos * bW) + (l.RightFootPos * lW) + (r.RightFootPos * rW);
        o.RightFootEuler = (f.RightFootEuler * fW) + (b.RightFootEuler * bW) + (l.RightFootEuler * lW) + (r.RightFootEuler * rW);
        o.LeftHandPos = (f.LeftHandPos * fW) + (b.LeftHandPos * bW) + (l.LeftHandPos * lW) + (r.LeftHandPos * rW);
        o.LeftHandEuler = (f.LeftHandEuler * fW) + (b.LeftHandEuler * bW) + (l.LeftHandEuler * lW) + (r.LeftHandEuler * rW);
        o.RightHandPos = (f.RightHandPos * fW) + (b.RightHandPos * bW) + (l.RightHandPos * lW) + (r.RightHandPos * rW);
        o.RightHandEuler = (f.RightHandEuler * fW) + (b.RightHandEuler * bW) + (l.RightHandEuler * lW) + (r.RightHandEuler * rW);
        return o;
    }
}
