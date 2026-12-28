using System;
using UnityEngine;

public enum CombatAudioCategory
{
    Player = 0,
    Boss = 1,
    Ui = 2
}

public enum CombatAudioCueId
{
    None = 0,

    // Player cues
    PlayerLightSwing = 1,
    PlayerHeavySwing = 2,
    PlayerMeleeHit = 3,
    PlayerRangedChargeLoop = 4,
    PlayerRangedChargeReady = 5,
    PlayerRangedShot = 6,
    PlayerRollLeap = 7,
    PlayerRollSkid = 8,
    PlayerJump = 9,
    PlayerFlaskDrink = 10,
    PlayerHurt = 11,
    PlayerDeath = 12,

    // Boss core, stagger & phase cues
    BossCoreCrit = 13,
    BossBarkRetract = 14,
    BossStaggerCollapse = 15,
    BossCoreBounce = 16,
    BossPhase2Roar = 17,
    BossDeath = 18,

    // Boss attack cues
    BossVineCoilTelegraph = 19,
    BossVineWhip = 20,
    BossTrunkSlamImpact = 21,
    BossRootSweepWindup = 22,
    BossRootSweepWhoosh = 23,
    BossFocusChargeLoop = 24,
    BossFocusLockSnap = 25,
    BossFocusBeamFire = 26,
    BossFocusChasingLoop = 27,
    BossBloomCastAlert = 28,
    BossBloomEmerge = 29,
    BossVolatileArmBeep = 30,
    BossVolatileExplode = 31,
    BossRuneChargeLoop = 32,
    BossCoreShockwaveBoom = 33,
    BossOuterRingBurst = 34,

    // UI outcome cues
    UiVictory = 35,
    UiDefeat = 36,

    Count = 37
}

[Serializable]
public class SoundCueSlot
{
    [SerializeField] private AudioClip[] clips = new AudioClip[0];
    [SerializeField] [Range(0f, 1.5f)] private float volume = 0.85f;
    [SerializeField] [Range(0.5f, 1.5f)] private float minPitch = 0.95f;
    [SerializeField] [Range(0.5f, 1.5f)] private float maxPitch = 1.05f;
    [SerializeField] private bool is3D = false;
    [SerializeField] private float minDistance = 4f;
    [SerializeField] private float maxDistance = 55f;
    [SerializeField] private float minCooldown = 0.02f;

    public AudioClip[] Clips
    {
        get { return clips; }
        set { clips = value; }
    }

    public float Volume
    {
        get { return volume; }
        set { volume = value; }
    }

    public float MinPitch
    {
        get { return minPitch; }
        set { minPitch = value; }
    }

    public float MaxPitch
    {
        get { return maxPitch; }
        set { maxPitch = value; }
    }

    public bool Is3D
    {
        get { return is3D; }
        set { is3D = value; }
    }

    public float MinDistance
    {
        get { return minDistance; }
        set { minDistance = value; }
    }

    public float MaxDistance
    {
        get { return maxDistance; }
        set { maxDistance = value; }
    }

    public float MinCooldown
    {
        get { return minCooldown; }
        set { minCooldown = value; }
    }

    public SoundCueSlot()
    {
    }

    public SoundCueSlot(
        float defaultVolume,
        float defaultMinPitch,
        float defaultMaxPitch,
        bool defaultIs3D,
        float defaultMinDistance,
        float defaultMaxDistance,
        float defaultMinCooldown)
    {
        volume = defaultVolume;
        minPitch = defaultMinPitch;
        maxPitch = defaultMaxPitch;
        is3D = defaultIs3D;
        minDistance = defaultMinDistance;
        maxDistance = defaultMaxDistance;
        minCooldown = defaultMinCooldown;
    }

    public bool HasAnyValidClip()
    {
        if (clips == null || clips.Length == 0)
        {
            return false;
        }

        for (int i = 0; i < clips.Length; i++)
        {
            if (clips[i] != null)
            {
                return true;
            }
        }

        return false;
    }

    public AudioClip PickRandomClip(int lastIndex, out int pickedIndex)
    {
        pickedIndex = -1;

        if (clips == null || clips.Length == 0)
        {
            return null;
        }

        int validCount = 0;
        int singleValidIndex = -1;
        for (int i = 0; i < clips.Length; i++)
        {
            if (clips[i] != null)
            {
                validCount = validCount + 1;
                singleValidIndex = i;
            }
        }

        if (validCount == 0)
        {
            return null;
        }

        if (validCount == 1)
        {
            pickedIndex = singleValidIndex;
            return clips[singleValidIndex];
        }

        int attempts = 0;
        while (attempts < 8)
        {
            int candidate = UnityEngine.Random.Range(0, clips.Length);
            if (clips[candidate] != null && candidate != lastIndex)
            {
                pickedIndex = candidate;
                return clips[candidate];
            }
            attempts = attempts + 1;
        }

        for (int i = 0; i < clips.Length; i++)
        {
            if (clips[i] != null)
            {
                pickedIndex = i;
                return clips[i];
            }
        }

        return null;
    }

    public float PickRandomPitch()
    {
        float low = minPitch;
        float high = maxPitch;
        if (high < low)
        {
            float swap = low;
            low = high;
            high = swap;
        }

        if (Mathf.Abs(high - low) < 0.001f)
        {
            return low;
        }

        return UnityEngine.Random.Range(low, high);
    }
}
