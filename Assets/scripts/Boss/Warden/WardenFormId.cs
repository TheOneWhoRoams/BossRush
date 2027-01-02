using UnityEngine;

public enum WardenModelArchetype
{
    JadeGolem = 0,
    LegacySpire = 1,
    SwordArray = 2
}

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

public enum WardenMeshId
{
    // Connected Sentinel anatomy meshes
    CrownHelm = 0,
    CrownSpire = 1,
    CrownCrest = 2,
    TorsoRightHalf = 3,
    TorsoLeftHalf = 4,
    PelvisBlock = 5,
    BackCrystalSpike = 6,
    PauldronCap = 7,
    UpperArmBlock = 8,
    ForearmBlade = 9,
    HandClaw = 10,
    ThighBlock = 11,
    ShinGreave = 12,
    FootPoint = 13,
    AccentSplinter = 14,
    PrismCore = 15,
    LeftPauldronCap = 33,
    LeftForearmBlade = 34,
    GlaiveHandBlade = 35,
    LeftUpperArmCrystal = 36,
    LeftCrystalClaw = 37,

    // Sculpted transformation meshes (swapped invisibly mid-smear!)
    HorseHead = 16,
    HorseNeckMane = 17,
    HorseChest = 18,
    HorseBarrel = 19,
    HorseCroup = 20,
    HorseTail = 21,
    HorseForelegReached = 22,
    HorseForelegTucked = 23,
    HorseHindlegDrive = 24,
    WeaponShaft = 25,
    SpearHeadGuard = 26,
    GlaiveCurvedBlade = 27,
    JavelinTipWings = 28,
    OrbShellFacet = 29,
    OrbLongSpike = 30,
    MirrorSlab = 31,
    HaloChevron = 32,

    // Wuxia Floating Sword Array meshes
    SwordJianPrimary = 38,
    SwordJianCrystal = 39,
    SwordJianGrand = 40,
    SwordRingArc = 41,
    SwordCoreFinial = 42
}

public struct WardenPlateDefinition
{
    public string PlateName;
    public WardenPlateGroup Group;
    public WardenMeshId BaseMeshId;
    public bool UseAccentMaterial;
    public float TrailWidth;

    public WardenPlateDefinition(
        string plateName,
        WardenPlateGroup group,
        WardenMeshId baseMeshId,
        bool useAccentMaterial,
        float trailWidth)
    {
        PlateName = plateName;
        Group = group;
        BaseMeshId = baseMeshId;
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
    public WardenMeshId MeshId;

    public WardenPlatePose(
        Vector3 localPosition,
        Vector3 localEuler,
        Vector3 localScale,
        bool isDetached,
        float arcBias,
        float peelOrder,
        WardenMeshId meshId)
    {
        LocalPosition = localPosition;
        LocalEuler = localEuler;
        LocalScale = localScale;
        IsDetached = isDetached;
        ArcBias = arcBias;
        PeelOrder = peelOrder;
        MeshId = meshId;
    }
}

public class WardenPlateRuntime
{
    public int Index;
    public WardenPlateDefinition Definition;
    public Transform RootTransform;
    public Transform VisualTransform;
    public MeshFilter MeshFilter;
    public MeshRenderer Renderer;
    public TrailRenderer Trail;

    public Vector3 StartPosition;
    public Quaternion StartRotation;
    public Vector3 StartScale;

    public Vector3 TargetPosition;
    public Quaternion TargetRotation;
    public Vector3 TargetScale;
    public Vector3 ControlPoint;

    public WardenMeshId CurrentMeshId;
    public WardenMeshId TargetMeshId;
    public bool HasSwappedMesh;

    public bool IsDetachedInTarget;
    public bool MovesSignificantly;
    public float Delay;
    public float Duration;
    public float IdlePhaseOffset;
    public float BaseTrailWidth;
}
