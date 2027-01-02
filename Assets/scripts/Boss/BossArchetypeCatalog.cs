using System.Collections.Generic;
using UnityEngine;

public enum BossArchetypeId
{
    CorruptedTree = 0,
    CrystallineWarden = 1
}

public enum BossBannerThemeId
{
    CorruptedBark = 0,
    CrystallineGem = 1
}

public class BossArchetypeDefinition
{
    private readonly BossArchetypeId _id;
    private readonly string _displayName;
    private readonly string _subtitle;
    private readonly string _shortTag;
    private readonly string _combatSceneName;
    private readonly string _defaultBlueprintName;
    private readonly BossBannerThemeId _bannerTheme;
    private readonly Color _accentColor;
    private readonly bool _isPlayable;
    private readonly bool _isBuilderEnabled;
    private readonly Vector3 _portraitCameraOffset;
    private readonly Vector3 _portraitLookOffset;
    private readonly float _portraitFieldOfView;
    private readonly List<BossCommandType> _commands;
    private readonly List<string> _commandLabels;
    private readonly BossCommandType _defaultCommand;
    private readonly BossCommandType _healPunishCloseCommand;
    private readonly BossCommandType _healPunishFarCommand;

    public BossArchetypeId Id { get { return _id; } }
    public string DisplayName { get { return _displayName; } }
    public string Subtitle { get { return _subtitle; } }
    public string ShortTag { get { return _shortTag; } }
    public string CombatSceneName { get { return _combatSceneName; } }
    public string DefaultBlueprintName { get { return _defaultBlueprintName; } }
    public BossBannerThemeId BannerTheme { get { return _bannerTheme; } }
    public Color AccentColor { get { return _accentColor; } }
    public bool IsPlayable { get { return _isPlayable; } }
    public bool IsBuilderEnabled { get { return _isBuilderEnabled; } }
    public Vector3 PortraitCameraOffset { get { return _portraitCameraOffset; } }
    public Vector3 PortraitLookOffset { get { return _portraitLookOffset; } }
    public float PortraitFieldOfView { get { return _portraitFieldOfView; } }
    public List<BossCommandType> Commands { get { return _commands; } }
    public List<string> CommandLabels { get { return _commandLabels; } }
    public BossCommandType DefaultCommand { get { return _defaultCommand; } }
    public BossCommandType HealPunishCloseCommand { get { return _healPunishCloseCommand; } }
    public BossCommandType HealPunishFarCommand { get { return _healPunishFarCommand; } }

    public BossArchetypeDefinition(
        BossArchetypeId id,
        string displayName,
        string subtitle,
        string shortTag,
        string combatSceneName,
        string defaultBlueprintName,
        BossBannerThemeId bannerTheme,
        Color accentColor,
        bool isPlayable,
        bool isBuilderEnabled,
        Vector3 portraitCameraOffset,
        Vector3 portraitLookOffset,
        float portraitFieldOfView,
        List<BossCommandType> commands,
        List<string> commandLabels,
        BossCommandType defaultCommand,
        BossCommandType healPunishCloseCommand,
        BossCommandType healPunishFarCommand)
    {
        _id = id;
        _displayName = displayName;
        _subtitle = subtitle;
        _shortTag = shortTag;
        _combatSceneName = combatSceneName;
        _defaultBlueprintName = defaultBlueprintName;
        _bannerTheme = bannerTheme;
        _accentColor = accentColor;
        _isPlayable = isPlayable;
        _isBuilderEnabled = isBuilderEnabled;
        _portraitCameraOffset = portraitCameraOffset;
        _portraitLookOffset = portraitLookOffset;
        _portraitFieldOfView = portraitFieldOfView;
        _commands = commands;
        _commandLabels = commandLabels;
        _defaultCommand = defaultCommand;
        _healPunishCloseCommand = healPunishCloseCommand;
        _healPunishFarCommand = healPunishFarCommand;
    }

    public bool ContainsCommand(BossCommandType commandType)
    {
        if (_commands == null)
        {
            return false;
        }

        for (int i = 0; i < _commands.Count; i++)
        {
            if (_commands[i] == commandType)
            {
                return true;
            }
        }

        return false;
    }

    public int GetCommandIndex(BossCommandType commandType)
    {
        if (_commands == null)
        {
            return 0;
        }

        for (int i = 0; i < _commands.Count; i++)
        {
            if (_commands[i] == commandType)
            {
                return i;
            }
        }

        return 0;
    }

    public BossCommandType GetCommandAtIndex(int index)
    {
        if (_commands == null || _commands.Count == 0)
        {
            return _defaultCommand;
        }

        if (index < 0)
        {
            return _commands[0];
        }

        if (index >= _commands.Count)
        {
            return _commands[_commands.Count - 1];
        }

        return _commands[index];
    }

    public string GetCommandLabel(BossCommandType commandType)
    {
        if (_commands == null || _commandLabels == null)
        {
            return "";
        }

        int count = _commands.Count;
        if (_commandLabels.Count < count)
        {
            count = _commandLabels.Count;
        }

        for (int i = 0; i < count; i++)
        {
            if (_commands[i] == commandType)
            {
                return _commandLabels[i];
            }
        }

        return "";
    }
}

public static class BossArchetypeCatalog
{
    private static List<BossArchetypeDefinition> _definitions;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStaticState()
    {
        _definitions = null;
    }

    public static List<BossArchetypeDefinition> GetAll()
    {
        EnsureInitialized();
        return _definitions;
    }

    public static BossArchetypeDefinition Get(BossArchetypeId archetypeId)
    {
        EnsureInitialized();

        for (int i = 0; i < _definitions.Count; i++)
        {
            BossArchetypeDefinition def = _definitions[i];
            if (def != null && def.Id == archetypeId)
            {
                return def;
            }
        }

        return _definitions[0];
    }

    public static string GetCombatSceneName(BossArchetypeId archetypeId)
    {
        BossArchetypeDefinition def = Get(archetypeId);
        if (def == null || string.IsNullOrEmpty(def.CombatSceneName) == true)
        {
            return "SampleScene";
        }

        return def.CombatSceneName;
    }

    public static bool IsCommandValidForArchetype(BossArchetypeId archetypeId, BossCommandType commandType)
    {
        BossArchetypeDefinition def = Get(archetypeId);
        if (def == null)
        {
            return false;
        }

        return def.ContainsCommand(commandType);
    }

    public static BossCommandType SanitizeCommandForArchetype(BossArchetypeId archetypeId, BossCommandType commandType)
    {
        BossArchetypeDefinition def = Get(archetypeId);
        if (def == null)
        {
            return BossCommandType.RadialShockwave;
        }

        if (def.ContainsCommand(commandType) == true)
        {
            return commandType;
        }

        return def.DefaultCommand;
    }

    public static string GetCommandLabelGlobal(BossCommandType commandType)
    {
        EnsureInitialized();

        for (int i = 0; i < _definitions.Count; i++)
        {
            BossArchetypeDefinition def = _definitions[i];
            if (def == null)
            {
                continue;
            }

            string label = def.GetCommandLabel(commandType);
            if (string.IsNullOrEmpty(label) == false)
            {
                return label;
            }
        }

        return commandType.ToString();
    }

    private static void EnsureInitialized()
    {
        if (_definitions != null && _definitions.Count > 0)
        {
            return;
        }

        _definitions = new List<BossArchetypeDefinition>(2);
        RegisterCorruptedTree();
        RegisterCrystallineWarden();
    }

    private static void RegisterCorruptedTree()
    {
        List<BossCommandType> commands = new List<BossCommandType>(8);
        commands.Add(BossCommandType.RadialShockwave);
        commands.Add(BossCommandType.RootSweep);
        commands.Add(BossCommandType.VineLashCombo);
        commands.Add(BossCommandType.FocusLens);
        commands.Add(BossCommandType.Bloom);
        commands.Add(BossCommandType.GlyphRupture);
        commands.Add(BossCommandType.RoundRobinBeams);
        commands.Add(BossCommandType.BuzzsawCore);

        List<string> labels = new List<string>(8);
        labels.Add("Shockwave");
        labels.Add("Root Sweep");
        labels.Add("Vine Lash Combo");
        labels.Add("Focus Lens");
        labels.Add("Bloom");
        labels.Add("Glyph Rupture");
        labels.Add("Round-Robin Beams");
        labels.Add("Buzzsaw Core");

        BossArchetypeDefinition def = new BossArchetypeDefinition(
            BossArchetypeId.CorruptedTree,
            "Corrupted Tree",
            "Ancient Cavern Sentinel",
            "TREE",
            "SampleScene",
            "CorruptedTree_Boss01",
            BossBannerThemeId.CorruptedBark,
            new Color(0.86f, 0.24f, 0.20f, 1f),
            true,
            true,
            new Vector3(-3.0f, 5.6f, -13.6f),
            new Vector3(-2.8f, 4.9f, 0f),
            38f,
            commands,
            labels,
            BossCommandType.RadialShockwave,
            BossCommandType.VineLashCombo,
            BossCommandType.FocusLens
        );

        _definitions.Add(def);
    }

    private static void RegisterCrystallineWarden()
    {
        List<BossCommandType> commands = new List<BossCommandType>(8);
        commands.Add(BossCommandType.WardenReflectedLaser);
        commands.Add(BossCommandType.WardenJavelinThrow);
        commands.Add(BossCommandType.WardenShardAssault);
        commands.Add(BossCommandType.WardenSpearRush);
        commands.Add(BossCommandType.WardenTwinSwordCross);
        commands.Add(BossCommandType.WardenCavalryCharge);
        commands.Add(BossCommandType.WardenAscension);
        commands.Add(BossCommandType.WardenFinalMeasure);

        List<string> labels = new List<string>(8);
        labels.Add("Reflected Laser");
        labels.Add("Javelin Throw");
        labels.Add("Shard Assault");
        labels.Add("Spear Rush");
        labels.Add("Twin Blade Cross");
        labels.Add("Calling in the Cavalry");
        labels.Add("Ascension");
        labels.Add("Final Measure");

        BossArchetypeDefinition def = new BossArchetypeDefinition(
            BossArchetypeId.CrystallineWarden,
            "Crystalline Warden",
            "Prism Construct (In Development)",
            "WARDEN",
            "CrystallineWardenScene",
            "CrystallineWarden_Boss02",
            BossBannerThemeId.CrystallineGem,
            new Color(0.32f, 0.84f, 0.98f, 1f),
            false,
            false,
            new Vector3(0.3f, 4.4f, -10.0f),
            new Vector3(0f, 3.8f, 0f),
            36f,
            commands,
            labels,
            BossCommandType.WardenSpearRush,
            BossCommandType.WardenSpearRush,
            BossCommandType.WardenJavelinThrow
        );

        _definitions.Add(def);
    }
}
