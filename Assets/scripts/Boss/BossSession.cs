using UnityEngine;

public class BossSession : MonoBehaviour
{
    private static BossSession _instance;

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
    }

    public void ClearActiveBlueprint()
    {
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
