using UnityEngine;

[CreateAssetMenu(fileName = "DefaultUiAudioBank", menuName = "BossRush/UI Audio Bank")]
public class UiAudioBank : ScriptableObject
{
    [Header("UI Feedback Clips")]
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
}
