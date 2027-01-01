using UnityEngine;

public enum WardenFormId
{
    Sentinel = 0,
    SpearRush = 1,
    JavelinThrow = 2,
    Cavalry = 3,
    ShardAssault = 4,
    Ascension = 5,
    FinalMeasure = 6
}

public enum WardenPlateGroup
{
    Crown = 0,
    TorsoRightHalf = 1,
    TorsoLeftHalf = 2,
    RightArm = 3,
    LeftArm = 4,
    RightLeg = 5,
    LeftLeg = 6,
    Mote = 7
}

public enum WardenMeshShape
{
    KitePlate = 0,
    BladeShard = 1,
    SpireNeedle = 2,
    FacetWedge = 3,
    PrismCore = 4
}

public struct WardenPlateDefinition
{
    public string PlateName;
    public WardenPlateGroup Group;
    public WardenMeshShape MeshShape;
    public bool UseAccentMaterial;
    public float TrailWidth;

    public WardenPlateDefinition(
        string plateName,
        WardenPlateGroup group,
        WardenMeshShape meshShape,
        bool useAccentMaterial,
        float trailWidth)
    {
        PlateName = plateName;
        Group = group;
        MeshShape = meshShape;
        UseAccentMaterial = useAccentMaterial;
        TrailWidth = trailWidth;
    }
}

public struct WardenPlatePose
{
    public Vector3 LocalPosition;
    public Vector3 LocalEuler;
    public Vector3 LocalScale;
    public bool IsDetached;
    public float ArcBias;
    public float PeelOrder;

    public WardenPlatePose(
        Vector3 localPosition,
        Vector3 localEuler,
        Vector3 localScale,
        bool isDetached,
        float arcBias,
        float peelOrder)
    {
        LocalPosition = localPosition;
        LocalEuler = localEuler;
        LocalScale = localScale;
        IsDetached = isDetached;
        ArcBias = arcBias;
        PeelOrder = peelOrder;
    }
}

public class WardenPlateRuntime
{
    public int Index;
    public WardenPlateDefinition Definition;
    public Transform RootTransform;
    public Transform VisualTransform;
    public MeshRenderer Renderer;
    public TrailRenderer Trail;

    public Vector3 StartPosition;
    public Quaternion StartRotation;
    public Vector3 StartScale;

    public Vector3 TargetPosition;
    public Quaternion TargetRotation;
    public Vector3 TargetScale;
    public Vector3 ControlPoint;

    public bool IsDetachedInTarget;
    public bool MovesSignificantly;
    public float Delay;
    public float Duration;
    public float IdlePhaseOffset;
    public float BaseTrailWidth;
}
