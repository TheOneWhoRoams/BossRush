using UnityEngine;

public class UiAudioService : MonoBehaviour
{
    private const string DefaultBankResourcePath = "DefaultUiAudioBank";
    private const float MinCueGapSeconds = 0.03f;
    private const float MinHoverGapSeconds = 0.045f;

    private static UiAudioService _instance;

    private UiAudioBank _bank;
    private AudioSource _source;
    private float _lastPlayTime = -10f;
    private float _lastHoverTime = -10f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStaticState()
    {
        _instance = null;
    }

    public static UiAudioBank GetBank()
    {
        UiAudioService service = GetOrCreate();
        if (service == null)
        {
            return null;
        }
        return service._bank;
    }

    public static void PlayHover()
    {
        UiAudioService service = GetOrCreate();
        if (service == null || service._bank == null) { return; }
        service.PlayHoverInternal(service._bank.HoverClip, service._bank.HoverVolume, 0.96f, 1.05f);
    }

    public static void PlayClick()
    {
        UiAudioService service = GetOrCreate();
        if (service == null || service._bank == null) { return; }
        service.PlayClipInternal(service._bank.ClickClip, service._bank.ClickVolume, 0.97f, 1.04f);
    }

    public static void PlayConfirm()
    {
        UiAudioService service = GetOrCreate();
        if (service == null || service._bank == null) { return; }
        service.PlayClipInternal(service._bank.ConfirmClip, service._bank.ConfirmVolume, 0.96f, 1.03f);
    }

    public static void PlayWireSnap()
    {
        UiAudioService service = GetOrCreate();
        if (service == null || service._bank == null) { return; }
        service.PlayClipInternal(service._bank.WireSnapClip, service._bank.WireSnapVolume, 1.12f, 1.22f);
    }

    public static void PlayError()
    {
        UiAudioService service = GetOrCreate();
        if (service == null || service._bank == null) { return; }
        service.PlayClipInternal(service._bank.ErrorClip, service._bank.ErrorVolume, 0.94f, 1.02f);
    }

    public static void PlaySave()
    {
        UiAudioService service = GetOrCreate();
        if (service == null || service._bank == null) { return; }
        service.PlayClipInternal(service._bank.SaveChimeClip, service._bank.SaveChimeVolume, 0.98f, 1.02f);
    }

    private static UiAudioService GetOrCreate()
    {
        if (Application.isPlaying == false)
        {
            return null;
        }

        if (_instance != null)
        {
            return _instance;
        }

        UiAudioService existing = FindAnyObjectByType<UiAudioService>();
        if (existing != null)
        {
            _instance = existing;
            _instance.EnsureInitialized();
            return _instance;
        }

        GameObject hostObject = new GameObject("UiAudioService");
        _instance = hostObject.AddComponent<UiAudioService>();
        DontDestroyOnLoad(hostObject);
        _instance.EnsureInitialized();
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
        EnsureInitialized();
    }

    private void OnDestroy()
    {
        if (_instance == this)
        {
            _instance = null;
        }
    }

    private void EnsureInitialized()
    {
        if (_bank == null)
        {
            _bank = UnityEngine.Resources.Load<UiAudioBank>(DefaultBankResourcePath);
        }

        if (_source == null)
        {
            _source = gameObject.GetComponent<AudioSource>();
            if (_source == null)
            {
                _source = gameObject.AddComponent<AudioSource>();
            }
            _source.playOnAwake = false;
            _source.loop = false;
            _source.spatialBlend = 0f;
            _source.ignoreListenerPause = true;
        }
    }

    private void PlayClipInternal(AudioClip clip, float baseVolume, float minPitch, float maxPitch)
    {
        EnsureInitialized();
        if (clip == null || _source == null)
        {
            return;
        }

        float now = Time.unscaledTime;
        if ((now - _lastPlayTime) < MinCueGapSeconds)
        {
            return;
        }

        float sfxScale = GameSettingsService.GetSfxVolume();
        float finalVolume = Mathf.Clamp01(baseVolume * sfxScale);
        if (finalVolume <= 0.001f)
        {
            return;
        }

        _lastPlayTime = now;
        _source.pitch = Random.Range(minPitch, maxPitch);
        _source.PlayOneShot(clip, finalVolume);
    }

    private void PlayHoverInternal(AudioClip clip, float baseVolume, float minPitch, float maxPitch)
    {
        EnsureInitialized();
        if (clip == null || _source == null)
        {
            return;
        }

        float now = Time.unscaledTime;
        if ((now - _lastHoverTime) < MinHoverGapSeconds)
        {
            return;
        }

        float sfxScale = GameSettingsService.GetSfxVolume();
        float finalVolume = Mathf.Clamp01(baseVolume * sfxScale);
        if (finalVolume <= 0.001f)
        {
            return;
        }

        _lastHoverTime = now;
        _source.pitch = Random.Range(minPitch, maxPitch);
        _source.PlayOneShot(clip, finalVolume);
    }
}
