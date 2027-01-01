using System.Collections.Generic;
using UnityEngine;

public class BossSession : MonoBehaviour
{
    private static BossSession _instance;

    private BossArchetypeId _selectedArchetype = BossArchetypeId.CorruptedTree;
    private readonly Dictionary<BossArchetypeId, BossBlueprintData> _armedBlueprintsByArchetype = new Dictionary<BossArchetypeId, BossBlueprintData>();
    private readonly Dictionary<BossArchetypeId, string> _armedFileNamesByArchetype = new Dictionary<BossArchetypeId, string>();
    private BossBlueprintData _activeBlueprint;
    private string _activeFileName = "";
    private bool _editActiveOnNextBuilderOpen;
    private bool _isTutorialMode;
    private bool _skipNextEntranceCutscene;
    private bool _isMenuShowcaseMode;

    public static BossSession Instance
    {
        get { return _instance; }
    }

    public static bool IsMenuShowcaseActive
    {
        get { return _instance != null && _instance._isMenuShowcaseMode == true; }
    }

    public bool IsTutorialMode
    {
        get { return _isTutorialMode; }
    }

    public bool IsMenuShowcaseMode
    {
        get { return _isMenuShowcaseMode; }
    }

    public BossArchetypeId SelectedArchetype
    {
        get { return _selectedArchetype; }
    }

    public BossBlueprintData ActiveBlueprint
    {
        get { return _activeBlueprint; }
    }

    public string ActiveFileName
    {
        get { return _activeFileName; }
    }

    public bool HasCustomBlueprint
    {
        get
        {
            if (_activeBlueprint != null)
            {
                return true;
            }

            return false;
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStaticState()
    {
        _instance = null;
    }

    public static BossSession GetOrCreate()
    {
        if (_instance != null)
        {
            return _instance;
        }

        BossSession existing = FindAnyObjectByType<BossSession>();
        if (existing != null)
        {
            _instance = existing;
            return _instance;
        }

        GameObject sessionObject = new GameObject("BossSession");
        _instance = sessionObject.AddComponent<BossSession>();
        DontDestroyOnLoad(sessionObject);

        return _instance;
    }

    private void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Destroy(gameObject);
            return;
        }

        _instance = this;
        DontDestroyOnLoad(gameObject);
    }

    private void OnDestroy()
    {
        if (_instance == this)
        {
            _instance = null;
        }
    }

    public void SetActiveBlueprint(BossBlueprintData blueprint, string fileName)
    {
        _activeBlueprint = CloneBlueprint(blueprint);

        if (string.IsNullOrWhiteSpace(fileName) == true)
        {
            _activeFileName = "";
        }
        else
        {
            _activeFileName = fileName.Trim();
        }

        if (_activeBlueprint != null)
        {
            _selectedArchetype = _activeBlueprint.bossArchetype;
            _armedBlueprintsByArchetype[_selectedArchetype] = CloneBlueprint(_activeBlueprint);
            _armedFileNamesByArchetype[_selectedArchetype] = _activeFileName;
        }
    }

    public void ArmPresetForArchetype(BossArchetypeId archetype, BossBlueprintData blueprint, string fileName)
    {
        if (blueprint == null)
        {
            _armedBlueprintsByArchetype.Remove(archetype);
            _armedFileNamesByArchetype.Remove(archetype);

            if (_selectedArchetype == archetype)
            {
                _activeBlueprint = null;
                _activeFileName = "";
            }
            return;
        }

        BossBlueprintData cloned = CloneBlueprint(blueprint);
        cloned.bossArchetype = archetype;
        string trimmedName = "";
        if (string.IsNullOrWhiteSpace(fileName) == false)
        {
            trimmedName = fileName.Trim();
        }

        _armedBlueprintsByArchetype[archetype] = cloned;
        _armedFileNamesByArchetype[archetype] = trimmedName;

        if (_selectedArchetype == archetype)
        {
            _activeBlueprint = CloneBlueprint(cloned);
            _activeFileName = trimmedName;
        }
    }

    public void SelectArchetypeForPlay(BossArchetypeId archetype)
    {
        _selectedArchetype = archetype;
        _editActiveOnNextBuilderOpen = false;

        BossBlueprintData armed;
        if (_armedBlueprintsByArchetype.TryGetValue(archetype, out armed) == true && armed != null)
        {
            _activeBlueprint = CloneBlueprint(armed);
            string armedName;
            if (_armedFileNamesByArchetype.TryGetValue(archetype, out armedName) == true)
            {
                _activeFileName = armedName;
            }
            else
            {
                _activeFileName = "";
            }
            return;
        }

        _activeBlueprint = null;
        _activeFileName = "";
    }

    public void SelectArchetypeForCreate(BossArchetypeId archetype)
    {
        _selectedArchetype = archetype;
        _editActiveOnNextBuilderOpen = false;
    }

    public bool HasArmedCustomPreset(BossArchetypeId archetype)
    {
        BossBlueprintData armed;
        if (_armedBlueprintsByArchetype.TryGetValue(archetype, out armed) == true && armed != null)
        {
            return true;
        }

        return false;
    }

    public string GetArmedPresetDisplayName(BossArchetypeId archetype)
    {
        BossBlueprintData armed;
        if (_armedBlueprintsByArchetype.TryGetValue(archetype, out armed) == false || armed == null)
        {
            return "Default";
        }

        string fileName;
        if (_armedFileNamesByArchetype.TryGetValue(archetype, out fileName) == true && string.IsNullOrWhiteSpace(fileName) == false)
        {
            return fileName;
        }

        if (string.IsNullOrWhiteSpace(armed.blueprintName) == false)
        {
            return armed.blueprintName;
        }

        return "Custom Preset";
    }

    public BossArchetypeId ResolveActiveArchetype()
    {
        if (_activeBlueprint != null)
        {
            return _activeBlueprint.bossArchetype;
        }

        return _selectedArchetype;
    }

    public string ResolveActiveCombatSceneName()
    {
        return BossArchetypeCatalog.GetCombatSceneName(ResolveActiveArchetype());
    }

    public void ClearActiveBlueprint()
    {
        _armedBlueprintsByArchetype.Remove(_selectedArchetype);
        _armedFileNamesByArchetype.Remove(_selectedArchetype);
        _activeBlueprint = null;
        _activeFileName = "";
        _editActiveOnNextBuilderOpen = false;
        _skipNextEntranceCutscene = false;
    }

    public void SetTutorialMode(bool isTutorial)
    {
        _isTutorialMode = isTutorial;
    }

    public void SetMenuShowcaseMode(bool isShowcase)
    {
        _isMenuShowcaseMode = isShowcase;
    }

    public void RequestSkipNextEntranceCutscene()
    {
        _skipNextEntranceCutscene = true;
    }

    public bool ConsumeSkipNextEntranceCutscene()
    {
        if (_skipNextEntranceCutscene == false)
        {
            return false;
        }

        _skipNextEntranceCutscene = false;
        return true;
    }

    public void RequestEditActiveInBuilder()
    {
        if (_activeBlueprint != null)
        {
            _editActiveOnNextBuilderOpen = true;
        }
    }

    public BossBlueprintData ConsumePendingEditBlueprint()
    {
        if (_editActiveOnNextBuilderOpen == false)
        {
            return null;
        }

        _editActiveOnNextBuilderOpen = false;
        return CloneBlueprint(_activeBlueprint);
    }

    private BossBlueprintData CloneBlueprint(BossBlueprintData source)
    {
        if (source == null)
        {
            return null;
        }

        string json = JsonUtility.ToJson(source);
        return JsonUtility.FromJson<BossBlueprintData>(json);
    }
}
