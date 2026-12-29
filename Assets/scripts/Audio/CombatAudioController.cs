using UnityEngine;

public class CombatAudioController : MonoBehaviour
{
    [Header("Audio Bank")]
    [SerializeField] private CombatAudioBank audioBank;

    [Header("Volume Mix")]
    [SerializeField] [Range(0f, 1.5f)] private float masterVolume = 1.0f;
    [SerializeField] [Range(0f, 1.5f)] private float playerVolume = 1.0f;
    [SerializeField] [Range(0f, 1.5f)] private float bossVolume = 1.0f;
    [SerializeField] [Range(0f, 1.5f)] private float uiVolume = 1.0f;

    [Header("Pool")]
    [SerializeField] private int oneShotPoolSize = 16;

    private readonly CombatAudioChannelPool _channelPool = new CombatAudioChannelPool();

    private SoundCueSlot[] _cueSlots;
    private CombatAudioCategory[] _cueCategories;
    private float[] _lastPlayedTimes;
    private int[] _lastClipIndices;

    private CombatAudioCueId _activePlayerLoopCue = CombatAudioCueId.None;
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

    private void OnEnable()
    {
        GameSettingsService.OnAudioVolumesChanged += HandleAudioVolumesChanged;
        _channelPool.RefreshLiveLoopVolumes();
    }

    private void OnDisable()
    {
        GameSettingsService.OnAudioVolumesChanged -= HandleAudioVolumesChanged;
        StopAllCombatLoops();
    }

    private void HandleAudioVolumesChanged()
    {
        _channelPool.RefreshLiveLoopVolumes();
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
        StartPlayerChannelCue(cueId, true);
    }

    public void PlayPlayerInterruptibleCue(CombatAudioCueId cueId)
    {
        StartPlayerChannelCue(cueId, false);
    }

    public void StopPlayerLoop()
    {
        _activePlayerLoopCue = CombatAudioCueId.None;
        StopLoopSource(_channelPool.PlayerLoopSource);
    }

    public void StartBossLoop(CombatAudioCueId cueId, Vector3 worldPosition)
    {
        InitializeAudioSystem();

        AudioSource loopSource = _channelPool.BossLoopSource;
        if (loopSource == null)
        {
            return;
        }

        if (_activeBossLoopCue == cueId && loopSource.isPlaying == true)
        {
            loopSource.transform.position = worldPosition;
            return;
        }

        StopBossLoop();

        if (StartLoopOnSource(loopSource, cueId, worldPosition, true) == true)
        {
            _activeBossLoopCue = cueId;
        }
    }

    public void UpdateBossLoopPosition(Vector3 worldPosition)
    {
        AudioSource loopSource = _channelPool.BossLoopSource;
        if (loopSource != null && _activeBossLoopCue != CombatAudioCueId.None)
        {
            loopSource.transform.position = worldPosition;
        }
    }

    public void UpdateBossLoopPitch(float pitch)
    {
        AudioSource loopSource = _channelPool.BossLoopSource;
        if (loopSource != null && _activeBossLoopCue != CombatAudioCueId.None)
        {
            loopSource.pitch = Mathf.Clamp(pitch, 0.5f, 2.5f);
        }
    }

    public void StopBossLoop()
    {
        _activeBossLoopCue = CombatAudioCueId.None;
        StopLoopSource(_channelPool.BossLoopSource);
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
        _channelPool.SetCombatAudioPaused(_isCombatPaused, _activePlayerLoopCue, _activeBossLoopCue);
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
        _channelPool.Initialize(transform, oneShotPoolSize);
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
        if (slot.MinCooldown > 0f && (now - _lastPlayedTimes[cueIndex]) < slot.MinCooldown)
        {
            return;
        }

        int pickedIndex;
        AudioClip clip = slot.PickRandomClip(_lastClipIndices[cueIndex], out pickedIndex);
        if (clip == null)
        {
            return;
        }

        CombatAudioCategory category = _cueCategories[cueIndex];
        AudioSource source = _channelPool.AcquireOneShotChannel(category);
        if (source == null)
        {
            return;
        }

        _lastPlayedTimes[cueIndex] = now;
        _lastClipIndices[cueIndex] = pickedIndex;

        _channelPool.ConfigureAudioSource(
            source,
            slot,
            GetCategoryVolume(category),
            masterVolume,
            worldPosition,
            hasWorldPosition,
            volumeScale
        );

        source.loop = false;
        source.clip = clip;
        source.Play();
    }

    private void StartPlayerChannelCue(CombatAudioCueId cueId, bool shouldLoop)
    {
        InitializeAudioSystem();

        AudioSource loopSource = _channelPool.PlayerLoopSource;
        if (loopSource == null)
        {
            return;
        }

        if (shouldLoop == true && _activePlayerLoopCue == cueId && loopSource.isPlaying == true)
        {
            return;
        }

        StopPlayerLoop();

        if (StartCueOnDedicatedSource(loopSource, cueId, transform.position, false, shouldLoop) == true)
        {
            _activePlayerLoopCue = cueId;
        }
    }

    private bool StartLoopOnSource(
        AudioSource loopSource,
        CombatAudioCueId cueId,
        Vector3 worldPosition,
        bool hasWorldPosition)
    {
        return StartCueOnDedicatedSource(loopSource, cueId, worldPosition, hasWorldPosition, true);
    }

    private bool StartCueOnDedicatedSource(
        AudioSource loopSource,
        CombatAudioCueId cueId,
        Vector3 worldPosition,
        bool hasWorldPosition,
        bool shouldLoop)
    {
        int cueIndex = (int)cueId;
        if (IsValidCueIndex(cueIndex) == false)
        {
            return false;
        }

        SoundCueSlot slot = _cueSlots[cueIndex];
        if (slot == null)
        {
            return false;
        }

        int pickedIndex;
        AudioClip clip = slot.PickRandomClip(_lastClipIndices[cueIndex], out pickedIndex);
        if (clip == null)
        {
            return false;
        }

        _lastClipIndices[cueIndex] = pickedIndex;
        _channelPool.ConfigureAudioSource(
            loopSource,
            slot,
            GetCategoryVolume(_cueCategories[cueIndex]),
            masterVolume,
            worldPosition,
            hasWorldPosition,
            1.0f
        );

        loopSource.clip = clip;
        loopSource.loop = shouldLoop;

        if (_isCombatPaused == false)
        {
            loopSource.Play();
        }

        return true;
    }

    private void StopLoopSource(AudioSource loopSource)
    {
        if (loopSource != null)
        {
            loopSource.Stop();
            loopSource.clip = null;
        }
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
