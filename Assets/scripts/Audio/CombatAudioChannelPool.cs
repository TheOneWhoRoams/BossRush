using UnityEngine;

public class CombatAudioChannelPool
{
    private const int MinPoolSize = 4;
    private const int MaxPoolSize = 32;

    private AudioSource[] _oneShotSources;
    private CombatAudioCategory[] _oneShotCategories;
    private int _nextPoolCursor;

    private AudioSource _playerLoopSource;
    private AudioSource _bossLoopSource;
    private float _playerLoopBaseVolume;
    private float _bossLoopBaseVolume;
    private bool _playerLoopPausedByMenu;
    private bool _bossLoopPausedByMenu;

    public AudioSource PlayerLoopSource
    {
        get { return _playerLoopSource; }
    }

    public AudioSource BossLoopSource
    {
        get { return _bossLoopSource; }
    }

    public void Initialize(Transform ownerTransform, int requestedPoolSize)
    {
        int clampedPool = Mathf.Clamp(requestedPoolSize, MinPoolSize, MaxPoolSize);
        _oneShotSources = new AudioSource[clampedPool];
        _oneShotCategories = new CombatAudioCategory[clampedPool];

        for (int i = 0; i < clampedPool; i++)
        {
            _oneShotSources[i] = CreateChildAudioSource(ownerTransform, "OneShotChannel_" + i.ToString());
            _oneShotCategories[i] = CombatAudioCategory.Boss;
        }

        _playerLoopSource = CreateChildAudioSource(ownerTransform, "PlayerLoopChannel");
        _bossLoopSource = CreateChildAudioSource(ownerTransform, "BossLoopChannel");
        _nextPoolCursor = 0;
    }

    public AudioSource AcquireOneShotChannel(CombatAudioCategory category)
    {
        if (_oneShotSources == null || _oneShotSources.Length == 0)
        {
            return null;
        }

        int count = _oneShotSources.Length;
        for (int i = 0; i < count; i++)
        {
            int idx = (_nextPoolCursor + i) % count;
            AudioSource candidate = _oneShotSources[idx];
            if (candidate != null && candidate.isPlaying == false)
            {
                _nextPoolCursor = (idx + 1) % count;
                _oneShotCategories[idx] = category;
                return candidate;
            }
        }

        int stealIdx = _nextPoolCursor;
        _nextPoolCursor = (_nextPoolCursor + 1) % count;
        _oneShotCategories[stealIdx] = category;
        return _oneShotSources[stealIdx];
    }

    public void ConfigureAudioSource(
        AudioSource source,
        SoundCueSlot slot,
        float categoryVolume,
        float masterVolume,
        Vector3 worldPosition,
        bool hasWorldPosition,
        float volumeScale)
    {
        if (source == null || slot == null)
        {
            return;
        }

        if (slot.Is3D == true && hasWorldPosition == true)
        {
            source.transform.position = worldPosition;
            source.spatialBlend = 1.0f;
            source.rolloffMode = AudioRolloffMode.Logarithmic;
            source.minDistance = Mathf.Max(0.5f, slot.MinDistance);
            source.maxDistance = Mathf.Max(source.minDistance + 1f, slot.MaxDistance);
        }
        else
        {
            source.spatialBlend = 0.0f;
        }

        float baseVolume = Mathf.Clamp(slot.Volume * volumeScale * categoryVolume * masterVolume, 0f, 1.5f);
        if (source == _playerLoopSource)
        {
            _playerLoopBaseVolume = baseVolume;
        }
        else if (source == _bossLoopSource)
        {
            _bossLoopBaseVolume = baseVolume;
        }

        source.volume = Mathf.Clamp(baseVolume * GameSettingsService.GetSfxVolume(), 0f, 1.5f);
        source.pitch = slot.PickRandomPitch();
    }

    public void RefreshLiveLoopVolumes()
    {
        float sfxScale = GameSettingsService.GetSfxVolume();
        if (_playerLoopSource != null)
        {
            _playerLoopSource.volume = Mathf.Clamp(_playerLoopBaseVolume * sfxScale, 0f, 1.5f);
        }
        if (_bossLoopSource != null)
        {
            _bossLoopSource.volume = Mathf.Clamp(_bossLoopBaseVolume * sfxScale, 0f, 1.5f);
        }
    }

    public void SetCombatAudioPaused(
        bool paused,
        CombatAudioCueId activePlayerLoopCue,
        CombatAudioCueId activeBossLoopCue)
    {
        if (_oneShotSources != null)
        {
            for (int i = 0; i < _oneShotSources.Length; i++)
            {
                AudioSource source = _oneShotSources[i];
                if (source == null)
                {
                    continue;
                }

                if (_oneShotCategories[i] == CombatAudioCategory.Ui)
                {
                    continue;
                }

                if (paused == true)
                {
                    if (source.isPlaying == true)
                    {
                        source.Pause();
                    }
                }
                else
                {
                    source.UnPause();
                }
            }
        }

        UpdateLoopPauseState(_playerLoopSource, activePlayerLoopCue, paused, ref _playerLoopPausedByMenu);
        UpdateLoopPauseState(_bossLoopSource, activeBossLoopCue, paused, ref _bossLoopPausedByMenu);
    }

    private void UpdateLoopPauseState(AudioSource loopSource, CombatAudioCueId activeCue, bool paused, ref bool wasPausedFlag)
    {
        if (loopSource == null || activeCue == CombatAudioCueId.None)
        {
            wasPausedFlag = false;
            return;
        }

        if (paused == true)
        {
            if (loopSource.isPlaying == true)
            {
                loopSource.Pause();
                wasPausedFlag = true;
            }
            else
            {
                wasPausedFlag = false;
            }
        }
        else
        {
            if (wasPausedFlag == true && loopSource.clip != null)
            {
                loopSource.UnPause();
            }
            wasPausedFlag = false;
        }
    }

    private AudioSource CreateChildAudioSource(Transform ownerTransform, string channelName)
    {
        GameObject child = new GameObject(channelName);
        child.transform.SetParent(ownerTransform, false);

        AudioSource source = child.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.loop = false;
        source.dopplerLevel = 0f;
        return source;
    }
}
