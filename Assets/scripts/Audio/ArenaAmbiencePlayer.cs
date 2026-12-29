using UnityEngine;

public class ArenaAmbiencePlayer
{
    private UiAudioBank _bank;
    private AudioSource _caveSource;
    private AudioSource _eclipseSource;
    private float _lastEclipseProgress;
    private bool _isInitialized;
    private bool _isSubscribed;

    public bool IsPlayingCave
    {
        get { return _caveSource != null && _caveSource.isPlaying == true; }
    }

    public bool IsPlayingEclipse
    {
        get { return _eclipseSource != null && _eclipseSource.isPlaying == true; }
    }

    public float CaveVolume
    {
        get { if (_caveSource == null) { return 0f; } return _caveSource.volume; }
    }

    public float EclipseVolume
    {
        get { if (_eclipseSource == null) { return 0f; } return _eclipseSource.volume; }
    }

    public void Initialize(Transform parent)
    {
        if (_isInitialized == true || parent == null)
        {
            return;
        }

        _bank = UiAudioService.GetBank();
        if (_bank == null)
        {
            return;
        }

        if (_bank.CaveAmbienceClip != null)
        {
            _caveSource = CreateLoopSource(parent, "ArenaCaveAmbienceSource", _bank.CaveAmbienceClip);
        }

        if (_bank.EclipseAmbienceClip != null)
        {
            _eclipseSource = CreateLoopSource(parent, "ArenaEclipseAmbienceSource", _bank.EclipseAmbienceClip);
        }

        _isInitialized = true;
        ApplyVolumes(0f);
    }

    public void SetActive(bool active)
    {
        if (active == true)
        {
            if (_isSubscribed == false)
            {
                GameSettingsService.OnAudioVolumesChanged += HandleAudioVolumesChanged;
                _isSubscribed = true;
            }

            StartIfStopped(_caveSource);
            StartIfStopped(_eclipseSource);
            ApplyVolumes(_lastEclipseProgress);
        }
        else
        {
            if (_isSubscribed == true)
            {
                GameSettingsService.OnAudioVolumesChanged -= HandleAudioVolumesChanged;
                _isSubscribed = false;
            }

            StopIfPlaying(_caveSource);
            StopIfPlaying(_eclipseSource);
        }
    }

    public void Tick(float eclipseProgress)
    {
        if (_isInitialized == false)
        {
            return;
        }

        _lastEclipseProgress = Mathf.Clamp01(eclipseProgress);
        ApplyVolumes(_lastEclipseProgress);
    }

    public void Dispose()
    {
        SetActive(false);

        if (_caveSource != null)
        {
            Object.Destroy(_caveSource.gameObject);
            _caveSource = null;
        }

        if (_eclipseSource != null)
        {
            Object.Destroy(_eclipseSource.gameObject);
            _eclipseSource = null;
        }

        _bank = null;
        _isInitialized = false;
    }

    private void HandleAudioVolumesChanged()
    {
        ApplyVolumes(_lastEclipseProgress);
    }

    private void ApplyVolumes(float eclipseProgress)
    {
        if (_bank == null)
        {
            return;
        }

        float t = Mathf.Clamp01(eclipseProgress);
        float userScale = GameSettingsService.GetAmbienceVolume();
        float pauseScale = 1.0f;
        if (Time.timeScale <= 0.001f)
        {
            pauseScale = _bank.PausedAmbienceMultiplier;
        }

        float caveWeight = Mathf.Sqrt(1.0f - t);
        float eclipseWeight = Mathf.Sqrt(t);

        if (_caveSource != null)
        {
            _caveSource.volume = Mathf.Clamp01(_bank.CaveAmbienceVolume * caveWeight * userScale * pauseScale);
        }

        if (_eclipseSource != null)
        {
            _eclipseSource.volume = Mathf.Clamp01(_bank.EclipseAmbienceVolume * eclipseWeight * userScale * pauseScale);
        }
    }

    private AudioSource CreateLoopSource(Transform parent, string objectName, AudioClip clip)
    {
        GameObject childObj = new GameObject(objectName);
        childObj.transform.SetParent(parent, false);

        AudioSource source = childObj.AddComponent<AudioSource>();
        source.clip = clip;
        source.loop = true;
        source.playOnAwake = false;
        source.spatialBlend = 0f;
        source.volume = 0f;
        source.ignoreListenerPause = true;
        return source;
    }

    private void StartIfStopped(AudioSource source)
    {
        if (source != null && source.clip != null && source.isPlaying == false)
        {
            source.Play();
        }
    }

    private void StopIfPlaying(AudioSource source)
    {
        if (source != null && source.isPlaying == true)
        {
            source.Stop();
        }
    }
}
