using UnityEngine;
using UnityEngine.SceneManagement;

public class GameMusicService : MonoBehaviour
{
    private enum MusicTrackRole
    {
        None = 0,
        Menu = 1,
        BossPhase1 = 2,
        BossPhase2 = 3
    }

    private const string MainMenuSceneName = "MainMenu";
    private const string BuilderSceneName = "BossBuilder";
    private const string CombatSceneName = "SampleScene";

    private static GameMusicService _instance;

    private UiAudioBank _bank;
    private AudioSource _deckA;
    private AudioSource _deckB;
    private bool _usingDeckA = true;

    private AudioClip _activeClip;
    private float _activeBaseVolume;
    private AudioClip _fadingOutClip;
    private float _fadingOutBaseVolume;
    private float _fadeProgress = 1f;
    private float _fadeDuration = 1.15f;

    private MusicTrackRole _currentRole = MusicTrackRole.None;
    private bool _isBossPhase2;
    private bool _isOutcomeMuted;
    private float _currentDuckScale = 1f;

    public bool IsPlayingMusic
    {
        get
        {
            bool aPlaying = _deckA != null && _deckA.isPlaying == true && _deckA.volume > 0.001f;
            bool bPlaying = _deckB != null && _deckB.isPlaying == true && _deckB.volume > 0.001f;
            return aPlaying || bPlaying;
        }
    }

    public string ActiveClipName
    {
        get
        {
            if (_activeClip == null) { return ""; }
            return _activeClip.name;
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStaticState()
    {
        _instance = null;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void BootstrapAfterSceneLoad()
    {
        GetOrCreate();
    }

    public static GameMusicService GetOrCreate()
    {
        if (Application.isPlaying == false)
        {
            return null;
        }

        if (_instance != null)
        {
            return _instance;
        }

        GameMusicService existing = FindAnyObjectByType<GameMusicService>();
        if (existing != null)
        {
            _instance = existing;
            _instance.EnsureInitialized();
            return _instance;
        }

        GameObject hostObj = new GameObject("GameMusicService");
        _instance = hostObj.AddComponent<GameMusicService>();
        DontDestroyOnLoad(hostObj);
        _instance.EnsureInitialized();
        return _instance;
    }

    public static void SetBossPhase2Active(bool isPhase2)
    {
        if (BossSession.IsMenuShowcaseActive == true) { return; }

        GameMusicService service = GetOrCreate();
        if (service == null) { return; }

        if (service._isBossPhase2 == isPhase2) { return; }
        service._isBossPhase2 = isPhase2;
        service.EvaluateDesiredTrack(SceneManager.GetActiveScene().name);
    }

    public static void FadeOutForOutcome()
    {
        GameMusicService service = GetOrCreate();
        if (service == null) { return; }

        service._isOutcomeMuted = true;
        service.CrossfadeToClip(null, 0f, 0.9f);
    }

    public static void ResetEncounterOutcomeFade()
    {
        GameMusicService service = GetOrCreate();
        if (service == null) { return; }

        service._isOutcomeMuted = false;
        service._isBossPhase2 = false;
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
        EnsureInitialized();
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += HandleSceneLoaded;
        GameSettingsService.OnAudioVolumesChanged += HandleVolumesChanged;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= HandleSceneLoaded;
        GameSettingsService.OnAudioVolumesChanged -= HandleVolumesChanged;
    }

    private void OnDestroy()
    {
        if (_instance == this)
        {
            _instance = null;
        }
    }

    private void Update()
    {
        if (_deckA == null || _deckB == null)
        {
            return;
        }

        float dt = Time.unscaledDeltaTime;
        bool hasAnyRunning = (_deckA.isPlaying == true || _deckB.isPlaying == true);
        if (hasAnyRunning == false && _fadeProgress >= 1f)
        {
            return;
        }

        if (_fadeProgress < 1f)
        {
            float safeDur = Mathf.Max(0.05f, _fadeDuration);
            _fadeProgress = Mathf.Clamp01(_fadeProgress + (dt / safeDur));
            if (_fadeProgress >= 1f)
            {
                AudioSource outgoing = GetOutgoingDeck();
                if (outgoing != null && outgoing.isPlaying == true)
                {
                    outgoing.Stop();
                    outgoing.clip = null;
                }
                _fadingOutClip = null;
                _fadingOutBaseVolume = 0f;
            }
        }

        float targetDuck = 1.0f;
        if (Time.timeScale <= 0.001f && _bank != null)
        {
            targetDuck = _bank.PausedMusicMultiplier;
        }

        _currentDuckScale = Mathf.MoveTowards(_currentDuckScale, targetDuck, dt * 4.5f);
        ApplyDeckVolumes();
    }

    private void EnsureInitialized()
    {
        if (_bank == null)
        {
            _bank = UiAudioService.GetBank();
        }

        if (_deckA == null)
        {
            _deckA = CreateMusicDeck("MusicDeckA");
        }
        if (_deckB == null)
        {
            _deckB = CreateMusicDeck("MusicDeckB");
        }

        if (_bank != null)
        {
            _fadeDuration = Mathf.Max(0.1f, _bank.MusicFadeSeconds);
        }

        EvaluateDesiredTrack(SceneManager.GetActiveScene().name);
    }

    private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (mode == LoadSceneMode.Additive) { return; }

        _isBossPhase2 = false;
        _isOutcomeMuted = false;
        if (_bank == null)
        {
            _bank = UiAudioService.GetBank();
        }
        EvaluateDesiredTrack(scene.name);
    }

    private void HandleVolumesChanged()
    {
        ApplyDeckVolumes();
    }

    private void EvaluateDesiredTrack(string sceneName)
    {
        if (_bank == null || _isOutcomeMuted == true)
        {
            return;
        }

        MusicTrackRole desiredRole = ResolveTrackRole(sceneName);
        AudioClip desiredClip = null;
        float desiredBaseVol = 0f;

        if (desiredRole == MusicTrackRole.Menu)
        {
            desiredClip = _bank.MenuMusicClip;
            desiredBaseVol = _bank.MenuMusicVolume;
        }
        else if (desiredRole == MusicTrackRole.BossPhase2 && _bank.BossPhase2MusicClip != null)
        {
            desiredClip = _bank.BossPhase2MusicClip;
            desiredBaseVol = _bank.BossPhase2MusicVolume;
        }
        else if (desiredRole == MusicTrackRole.BossPhase1 || desiredRole == MusicTrackRole.BossPhase2)
        {
            desiredClip = _bank.BossMusicClip;
            desiredBaseVol = _bank.BossMusicVolume;
        }

        _currentRole = desiredRole;
        float fadeSec = Mathf.Max(0.1f, _bank.MusicFadeSeconds);
        CrossfadeToClip(desiredClip, desiredBaseVol, fadeSec);
    }

    private MusicTrackRole ResolveTrackRole(string sceneName)
    {
        if (BossSession.IsMenuShowcaseActive == true) { return MusicTrackRole.Menu; }

        if (sceneName == MainMenuSceneName || sceneName == BuilderSceneName)
        {
            return MusicTrackRole.Menu;
        }

        if (sceneName == CombatSceneName)
        {
            if (BossSession.Instance != null && BossSession.Instance.IsTutorialMode == true)
            {
                return MusicTrackRole.None;
            }
            if (_isBossPhase2 == true)
            {
                return MusicTrackRole.BossPhase2;
            }
            return MusicTrackRole.BossPhase1;
        }

        return MusicTrackRole.None;
    }

    private void CrossfadeToClip(AudioClip nextClip, float nextBaseVolume, float fadeSec)
    {
        AudioSource activeDeck = GetActiveDeck();
        if (nextClip == _activeClip && activeDeck != null)
        {
            _activeBaseVolume = nextBaseVolume;
            if (nextClip != null && activeDeck.isPlaying == false)
            {
                activeDeck.clip = nextClip;
                activeDeck.Play();
            }
            ApplyDeckVolumes();
            return;
        }

        _fadingOutClip = _activeClip;
        _fadingOutBaseVolume = _activeBaseVolume;
        _usingDeckA = _usingDeckA == false;

        _activeClip = nextClip;
        _activeBaseVolume = nextBaseVolume;
        _fadeDuration = Mathf.Max(0.1f, fadeSec);
        _fadeProgress = 0f;

        AudioSource incoming = GetActiveDeck();
        if (incoming != null)
        {
            incoming.Stop();
            incoming.clip = nextClip;
            incoming.volume = 0f;
            if (nextClip != null)
            {
                incoming.Play();
            }
        }

        ApplyDeckVolumes();
    }

    private void ApplyDeckVolumes()
    {
        float musicScale = GameSettingsService.GetMusicVolume() * _currentDuckScale;
        float t = Mathf.Clamp01(_fadeProgress);
        float inWeight = Mathf.Sqrt(t);
        float outWeight = Mathf.Sqrt(1.0f - t);

        AudioSource incoming = GetActiveDeck();
        AudioSource outgoing = GetOutgoingDeck();

        if (incoming != null)
        {
            if (_activeClip != null)
            {
                incoming.volume = Mathf.Clamp01(_activeBaseVolume * inWeight * musicScale);
            }
            else
            {
                incoming.volume = 0f;
            }
        }

        if (outgoing != null)
        {
            if (_fadingOutClip != null && t < 1f)
            {
                outgoing.volume = Mathf.Clamp01(_fadingOutBaseVolume * outWeight * musicScale);
            }
            else
            {
                outgoing.volume = 0f;
            }
        }
    }

    private AudioSource GetActiveDeck()
    {
        if (_usingDeckA == true) { return _deckA; }
        return _deckB;
    }

    private AudioSource GetOutgoingDeck()
    {
        if (_usingDeckA == true) { return _deckB; }
        return _deckA;
    }

    private AudioSource CreateMusicDeck(string deckName)
    {
        GameObject child = new GameObject(deckName);
        child.transform.SetParent(transform, false);

        AudioSource source = child.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.loop = true;
        source.spatialBlend = 0f;
        source.volume = 0f;
        source.ignoreListenerPause = true;
        return source;
    }
}
