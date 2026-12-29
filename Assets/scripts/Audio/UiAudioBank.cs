using UnityEngine;

[CreateAssetMenu(fileName = "DefaultUiAudioBank", menuName = "BossRush/UI Audio Bank")]
public class UiAudioBank : ScriptableObject
{
    [Header("UI Feedback Clips")]
    [SerializeField] private AudioClip hoverClip;
    [SerializeField] [Range(0f, 1.5f)] private float hoverVolume = 0.34f;

    [SerializeField] private AudioClip clickClip;
    [SerializeField] [Range(0f, 1.5f)] private float clickVolume = 0.55f;

    [SerializeField] private AudioClip confirmClip;
    [SerializeField] [Range(0f, 1.5f)] private float confirmVolume = 0.62f;

    [SerializeField] private AudioClip wireSnapClip;
    [SerializeField] [Range(0f, 1.5f)] private float wireSnapVolume = 0.56f;

    [SerializeField] private AudioClip errorClip;
    [SerializeField] [Range(0f, 1.5f)] private float errorVolume = 0.58f;

    [SerializeField] private AudioClip saveChimeClip;
    [SerializeField] [Range(0f, 1.5f)] private float saveChimeVolume = 0.66f;

    [Header("Arena Ambience Loops")]
    [SerializeField] private AudioClip caveAmbienceClip;
    [SerializeField] [Range(0f, 1.5f)] private float caveAmbienceVolume = 0.30f;

    [SerializeField] private AudioClip eclipseAmbienceClip;
    [SerializeField] [Range(0f, 1.5f)] private float eclipseAmbienceVolume = 0.40f;

    [SerializeField] [Range(0f, 1f)] private float pausedAmbienceMultiplier = 0.38f;

    [Header("Music Tracks (Optional — Drop In Free Tracks)")]
    [SerializeField] private AudioClip menuMusicClip;
    [SerializeField] [Range(0f, 1.5f)] private float menuMusicVolume = 0.42f;

    [SerializeField] private AudioClip bossMusicClip;
    [SerializeField] [Range(0f, 1.5f)] private float bossMusicVolume = 0.48f;

    [SerializeField] private AudioClip bossPhase2MusicClip;
    [SerializeField] [Range(0f, 1.5f)] private float bossPhase2MusicVolume = 0.54f;

    [SerializeField] [Range(0f, 1f)] private float pausedMusicMultiplier = 0.35f;
    [SerializeField] [Range(0.1f, 4f)] private float musicFadeSeconds = 1.15f;

    public AudioClip HoverClip { get { return hoverClip; } }
    public float HoverVolume { get { return hoverVolume; } }

    public AudioClip ClickClip { get { return clickClip; } }
    public float ClickVolume { get { return clickVolume; } }

    public AudioClip ConfirmClip { get { return confirmClip; } }
    public float ConfirmVolume { get { return confirmVolume; } }

    public AudioClip WireSnapClip { get { return wireSnapClip; } }
    public float WireSnapVolume { get { return wireSnapVolume; } }

    public AudioClip ErrorClip { get { return errorClip; } }
    public float ErrorVolume { get { return errorVolume; } }

    public AudioClip SaveChimeClip { get { return saveChimeClip; } }
    public float SaveChimeVolume { get { return saveChimeVolume; } }

    public AudioClip CaveAmbienceClip { get { return caveAmbienceClip; } }
    public float CaveAmbienceVolume { get { return caveAmbienceVolume; } }

    public AudioClip EclipseAmbienceClip { get { return eclipseAmbienceClip; } }
    public float EclipseAmbienceVolume { get { return eclipseAmbienceVolume; } }

    public float PausedAmbienceMultiplier { get { return pausedAmbienceMultiplier; } }

    public AudioClip MenuMusicClip { get { return menuMusicClip; } }
    public float MenuMusicVolume { get { return menuMusicVolume; } }

    public AudioClip BossMusicClip { get { return bossMusicClip; } }
    public float BossMusicVolume { get { return bossMusicVolume; } }

    public AudioClip BossPhase2MusicClip { get { return bossPhase2MusicClip; } }
    public float BossPhase2MusicVolume { get { return bossPhase2MusicVolume; } }

    public float PausedMusicMultiplier { get { return pausedMusicMultiplier; } }
    public float MusicFadeSeconds { get { return musicFadeSeconds; } }
}
