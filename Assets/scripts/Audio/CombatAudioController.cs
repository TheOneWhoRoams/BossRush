using UnityEngine;

public class CombatAudioController : MonoBehaviour
{
    private const int MinPoolSize = 4;
    private const int MaxPoolSize = 32;

    [Header("Audio Bank")]
    [SerializeField] private CombatAudioBank audioBank;

    [Header("Volume Mix")]
    [SerializeField] [Range(0f, 1.5f)] private float masterVolume = 1.0f;
    [SerializeField] [Range(0f, 1.5f)] private float playerVolume = 1.0f;
    [SerializeField] [Range(0f, 1.5f)] private float bossVolume = 1.0f;
    [SerializeField] [Range(0f, 1.5f)] private float uiVolume = 1.0f;

    [Header("Pool")]
    [SerializeField] private int oneShotPoolSize = 16;

    private SoundCueSlot[] _cueSlots;
    private CombatAudioCategory[] _cueCategories;
    private float[] _lastPlayedTimes;
    private int[] _lastClipIndices;

    private AudioSource[] _oneShotSources;
    private CombatAudioCategory[] _oneShotCategories;
    private int _nextPoolCursor;

    private AudioSource _playerLoopSource;
    private CombatAudioCueId _activePlayerLoopCue = CombatAudioCueId.None;

    private AudioSource _bossLoopSource;
    private CombatAudioCueId _activeBossLoopCue = CombatAudioCueId.None;

    private bool _isCombatPaused;
    private bool _isInitialized;

    public CombatAudioBank AudioBank
    {
        get { return audioBank; }
    }

    public bool IsPlayerLoopActive
    {
        get { return _activePlayerLoopCue != CombatAudioCueId.None; }
    }

    public bool IsBossLoopActive
    {
        get { return _activeBossLoopCue != CombatAudioCueId.None; }
    }

    public CombatAudioCueId ActivePlayerLoopCue
    {
        get { return _activePlayerLoopCue; }
    }

    public CombatAudioCueId ActiveBossLoopCue
    {
        get { return _activeBossLoopCue; }
    }

    public bool IsCombatPaused
    {
        get { return _isCombatPaused; }
    }

    private void Awake()
    {
        InitializeAudioSystem();
    }

    private void OnDisable()
    {
        StopAllCombatLoops();
    }

    public void SetAudioBank(CombatAudioBank bank)
    {
        audioBank = bank;
        RefreshBankLookup();
    }

    public void PlayCue(CombatAudioCueId cueId)
    {
        PlayCueInternal(cueId, transform.position, false, 1.0f);
    }

    public void PlayCueAt(CombatAudioCueId cueId, Vector3 worldPosition)
    {
        PlayCueInternal(cueId, worldPosition, true, 1.0f);
    }

    public void PlayCueAtScaled(CombatAudioCueId cueId, Vector3 worldPosition, float volumeScale)
    {
        PlayCueInternal(cueId, worldPosition, true, volumeScale);
    }

    public void StartPlayerLoop(CombatAudioCueId cueId)
    {
        InitializeAudioSystem();

        if (_playerLoopSource == null)
        {
            return;
        }

        if (_activePlayerLoopCue == cueId && _playerLoopSource.isPlaying == true)
        {
            return;
        }

        StopPlayerLoop();

        int cueIndex = (int)cueId;
        if (IsValidCueIndex(cueIndex) == false)
        {
            return;
        }

        SoundCueSlot slot = _cueSlots[cueIndex];
        if (slot == null)
        {
            return;
        }

        int pickedIndex;
        AudioClip clip = slot.PickRandomClip(_lastClipIndices[cueIndex], out pickedIndex);
        if (clip == null)
        {
            return;
        }

        _lastClipIndices[cueIndex] = pickedIndex;
        ConfigureAudioSource(_playerLoopSource, slot, _cueCategories[cueIndex], transform.position, false, 1.0f);
        _playerLoopSource.clip = clip;
        _playerLoopSource.loop = true;
        _activePlayerLoopCue = cueId;

        if (_isCombatPaused == false)
        {
            _playerLoopSource.Play();
        }
    }

    public void StopPlayerLoop()
    {
        _activePlayerLoopCue = CombatAudioCueId.None;

        if (_playerLoopSource != null)
        {
            _playerLoopSource.Stop();
            _playerLoopSource.clip = null;
        }
    }

    public void StartBossLoop(CombatAudioCueId cueId, Vector3 worldPosition)
    {
        InitializeAudioSystem();

        if (_bossLoopSource == null)
        {
            return;
        }

        if (_activeBossLoopCue == cueId && _bossLoopSource.isPlaying == true)
        {
            _bossLoopSource.transform.position = worldPosition;
            return;
        }

        StopBossLoop();

        int cueIndex = (int)cueId;
        if (IsValidCueIndex(cueIndex) == false)
        {
            return;
        }

        SoundCueSlot slot = _cueSlots[cueIndex];
        if (slot == null)
        {
            return;
        }

        int pickedIndex;
        AudioClip clip = slot.PickRandomClip(_lastClipIndices[cueIndex], out pickedIndex);
        if (clip == null)
        {
            return;
        }

        _lastClipIndices[cueIndex] = pickedIndex;
        ConfigureAudioSource(_bossLoopSource, slot, _cueCategories[cueIndex], worldPosition, true, 1.0f);
        _bossLoopSource.clip = clip;
        _bossLoopSource.loop = true;
        _activeBossLoopCue = cueId;

        if (_isCombatPaused == false)
        {
            _bossLoopSource.Play();
        }
    }

    public void UpdateBossLoopPosition(Vector3 worldPosition)
    {
        if (_bossLoopSource != null && _activeBossLoopCue != CombatAudioCueId.None)
        {
            _bossLoopSource.transform.position = worldPosition;
        }
    }

    public void StopBossLoop()
    {
        _activeBossLoopCue = CombatAudioCueId.None;

        if (_bossLoopSource != null)
        {
            _bossLoopSource.Stop();
            _bossLoopSource.clip = null;
        }
    }

    public void StopAllCombatLoops()
    {
        StopPlayerLoop();
        StopBossLoop();
    }

    public void SetCombatAudioPaused(bool paused)
    {
        InitializeAudioSystem();

        if (_isCombatPaused == paused)
        {
            return;
        }

        _isCombatPaused = paused;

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

                if (_isCombatPaused == true)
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

        UpdateLoopPauseState(_playerLoopSource, _activePlayerLoopCue);
        UpdateLoopPauseState(_bossLoopSource, _activeBossLoopCue);
    }

    public void RefreshBankLookup()
    {
        int cueCount = (int)CombatAudioCueId.Count;
        if (_cueSlots == null || _cueSlots.Length != cueCount)
        {
            _cueSlots = new SoundCueSlot[cueCount];
            _cueCategories = new CombatAudioCategory[cueCount];
            _lastPlayedTimes = new float[cueCount];
            _lastClipIndices = new int[cueCount];
        }

        for (int i = 0; i < cueCount; i++)
        {
            _cueSlots[i] = null;
            _cueCategories[i] = CombatAudioCategory.Boss;
            _lastPlayedTimes[i] = -100f;
            _lastClipIndices[i] = -1;
        }

        if (audioBank != null)
        {
            audioBank.PopulateLookup(_cueSlots, _cueCategories);
        }
    }

    private void InitializeAudioSystem()
    {
        if (_isInitialized == true)
        {
            return;
        }

        RefreshBankLookup();

        int clampedPool = Mathf.Clamp(oneShotPoolSize, MinPoolSize, MaxPoolSize);
        _oneShotSources = new AudioSource[clampedPool];
        _oneShotCategories = new CombatAudioCategory[clampedPool];

        for (int i = 0; i < clampedPool; i++)
        {
            _oneShotSources[i] = CreateChildAudioSource("OneShotChannel_" + i.ToString());
            _oneShotCategories[i] = CombatAudioCategory.Boss;
        }

        _playerLoopSource = CreateChildAudioSource("PlayerLoopChannel");
        _bossLoopSource = CreateChildAudioSource("BossLoopChannel");

        _nextPoolCursor = 0;
        _isInitialized = true;
    }

    private void PlayCueInternal(
        CombatAudioCueId cueId,
        Vector3 worldPosition,
        bool hasWorldPosition,
        float volumeScale)
    {
        InitializeAudioSystem();

        int cueIndex = (int)cueId;
        if (IsValidCueIndex(cueIndex) == false)
        {
            return;
        }

        SoundCueSlot slot = _cueSlots[cueIndex];
        if (slot == null)
        {
            return;
        }

        float now = Time.unscaledTime;
        if (slot.MinCooldown > 0f)
        {
            if ((now - _lastPlayedTimes[cueIndex]) < slot.MinCooldown)
            {
                return;
            }
        }

        int pickedIndex;
        AudioClip clip = slot.PickRandomClip(_lastClipIndices[cueIndex], out pickedIndex);
        if (clip == null)
        {
            return;
        }

        int channelIndex = AcquireOneShotChannelIndex();
        if (channelIndex < 0)
        {
            return;
        }

        _lastPlayedTimes[cueIndex] = now;
        _lastClipIndices[cueIndex] = pickedIndex;

        CombatAudioCategory category = _cueCategories[cueIndex];
        AudioSource source = _oneShotSources[channelIndex];
        _oneShotCategories[channelIndex] = category;

        ConfigureAudioSource(source, slot, category, worldPosition, hasWorldPosition, volumeScale);
        source.loop = false;
        source.clip = clip;
        source.Play();
    }

    private void ConfigureAudioSource(
        AudioSource source,
        SoundCueSlot slot,
        CombatAudioCategory category,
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

        float categoryVolume = GetCategoryVolume(category);
        float finalVolume = Mathf.Clamp(slot.Volume * volumeScale * categoryVolume * masterVolume, 0f, 1.5f);
        source.volume = finalVolume;
        source.pitch = slot.PickRandomPitch();
    }

    private float GetCategoryVolume(CombatAudioCategory category)
    {
        if (category == CombatAudioCategory.Player)
        {
            return playerVolume;
        }

        if (category == CombatAudioCategory.Ui)
        {
            return uiVolume;
        }

        return bossVolume;
    }

    private int AcquireOneShotChannelIndex()
    {
        if (_oneShotSources == null || _oneShotSources.Length == 0)
        {
            return -1;
        }

        int count = _oneShotSources.Length;
        for (int i = 0; i < count; i++)
        {
            int idx = (_nextPoolCursor + i) % count;
            AudioSource candidate = _oneShotSources[idx];
            if (candidate != null && candidate.isPlaying == false)
            {
                _nextPoolCursor = (idx + 1) % count;
                return idx;
            }
        }

        int stealIdx = _nextPoolCursor;
        _nextPoolCursor = (_nextPoolCursor + 1) % count;
        return stealIdx;
    }

    private void UpdateLoopPauseState(AudioSource loopSource, CombatAudioCueId activeCue)
    {
        if (loopSource == null || activeCue == CombatAudioCueId.None)
        {
            return;
        }

        if (_isCombatPaused == true)
        {
            if (loopSource.isPlaying == true)
            {
                loopSource.Pause();
            }
        }
        else
        {
            if (loopSource.clip != null)
            {
                if (loopSource.time > 0f)
                {
                    loopSource.UnPause();
                }
                else
                {
                    loopSource.Play();
                }
            }
        }
    }

    private AudioSource CreateChildAudioSource(string channelName)
    {
        GameObject child = new GameObject(channelName);
        child.transform.SetParent(transform, false);

        AudioSource source = child.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.loop = false;
        source.dopplerLevel = 0f;
        return source;
    }

    private bool IsValidCueIndex(int cueIndex)
    {
        if (_cueSlots == null)
        {
            return false;
        }

        if (cueIndex <= 0 || cueIndex >= _cueSlots.Length)
        {
            return false;
        }

        return true;
    }
}
