using UnityEngine;

public class BossDeathGlassAudio
{
    private const int SampleRate = 22050;
    private const int CrackVariantCount = 4;

    private AudioSource _audioSource;
    private AudioClip[] _crackClips;
    private AudioClip _shatterClip;

    public void Initialize(Transform hostTransform)
    {
        Dispose();

        if (hostTransform != null)
        {
            _audioSource = hostTransform.gameObject.AddComponent<AudioSource>();
            _audioSource.playOnAwake = false;
            _audioSource.loop = false;
            _audioSource.spatialBlend = 0f;
            _audioSource.ignoreListenerPause = false;
        }

        _crackClips = new AudioClip[CrackVariantCount];
        for (int i = 0; i < CrackVariantCount; i++)
        {
            _crackClips[i] = BuildGlassCrackClip(i);
        }

        _shatterClip = BuildGlassShatterClip();
    }

    public void PlayCrack(int stageIndex)
    {
        if (_audioSource == null || _crackClips == null || _crackClips.Length == 0)
        {
            return;
        }

        int safeIdx = Mathf.Clamp(stageIndex, 0, _crackClips.Length - 1);
        AudioClip clip = _crackClips[safeIdx];
        if (clip == null)
        {
            return;
        }

        float vol = ComputeSfxGain() * (0.72f + (safeIdx * 0.08f));
        _audioSource.PlayOneShot(clip, vol);
    }

    public void PlayShatter()
    {
        if (_audioSource == null || _shatterClip == null)
        {
            return;
        }

        float vol = ComputeSfxGain() * 0.96f;
        _audioSource.PlayOneShot(_shatterClip, vol);
    }

    public void Dispose()
    {
        if (_audioSource != null)
        {
            Object.Destroy(_audioSource);
            _audioSource = null;
        }

        if (_crackClips != null)
        {
            for (int i = 0; i < _crackClips.Length; i++)
            {
                if (_crackClips[i] != null)
                {
                    Object.Destroy(_crackClips[i]);
                    _crackClips[i] = null;
                }
            }
            _crackClips = null;
        }

        if (_shatterClip != null)
        {
            Object.Destroy(_shatterClip);
            _shatterClip = null;
        }
    }

    private float ComputeSfxGain()
    {
        return Mathf.Clamp01(GameSettingsService.GetMasterVolume() * GameSettingsService.GetSfxVolume());
    }

    private AudioClip BuildGlassCrackClip(int variant)
    {
        float duration = 0.28f + (variant * 0.04f);
        int sampleCount = Mathf.Max(256, Mathf.RoundToInt(duration * SampleRate));
        float[] data = new float[sampleCount];
        uint seed = (uint)(8101 + (variant * 271));

        // 2-3 rapid brittle fracture snaps + high inharmonic crystalline ping
        int snapCount = 2 + (variant / 2);
        for (int s = 0; s < snapCount; s++)
        {
            float snapTime = (s * 0.036f) + (NextUnit(ref seed) * 0.012f);
            float baseHz = 2150f + (variant * 310f) + (s * 420f);
            AddGlassSnap(data, snapTime, baseHz, 0.16f, 0.65f / (1f + (s * 0.25f)), ref seed);
        }

        NormalizePeak(data, 0.92f);

        AudioClip clip = AudioClip.Create("BossCoreGlassCrack_" + variant.ToString(), sampleCount, 1, SampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }

    private AudioClip BuildGlassShatterClip()
    {
        float duration = 1.65f;
        int sampleCount = Mathf.RoundToInt(duration * SampleRate);
        float[] data = new float[sampleCount];
        uint seed = 9413u;

        // Initial violent crystal burst
        AddGlassSnap(data, 0.00f, 1820f, 0.34f, 0.95f, ref seed);
        AddGlassSnap(data, 0.015f, 2940f, 0.32f, 0.85f, ref seed);
        AddGlassSnap(data, 0.032f, 4310f, 0.28f, 0.72f, ref seed);

        // Cascading sparkling crystal shards tinkling as they rain onto the stone floor
        for (int i = 0; i < 24; i++)
        {
            float u = (float)i / 24f;
            float t = 0.05f + (u * u * 1.15f) + (NextUnit(ref seed) * 0.04f);
            float hz = 2400f + (NextUnit(ref seed) * 4600f);
            float amp = Mathf.Lerp(0.46f, 0.12f, u);
            float len = Mathf.Lerp(0.22f, 0.11f, u);
            AddGlassSnap(data, t, hz, len, amp, ref seed);
        }

        NormalizePeak(data, 0.95f);

        AudioClip clip = AudioClip.Create("BossCoreGlassShatter", sampleCount, 1, SampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }

    private void AddGlassSnap(float[] buf, float startTime, float baseHz, float decaySec, float gain, ref uint seed)
    {
        int startIdx = Mathf.RoundToInt(startTime * SampleRate);
        int length = Mathf.RoundToInt(decaySec * SampleRate);
        if (startIdx < 0 || startIdx >= buf.Length)
        {
            return;
        }

        int endIdx = Mathf.Min(buf.Length, startIdx + length);
        float twoPi = Mathf.PI * 2f;
        float f1 = baseHz;
        float f2 = baseHz * 1.414f;
        float f3 = baseHz * 2.13f;
        float prevNoise = 0f;

        for (int i = startIdx; i < endIdx; i++)
        {
            float t = (float)(i - startIdx) / SampleRate;
            float u = t / Mathf.Max(0.01f, decaySec);

            // Sharp brittle impulse crack (first ~14ms high-passed noise burst)
            float rawNoise = (NextUnit(ref seed) * 2f) - 1f;
            float highPassed = rawNoise - prevNoise;
            prevNoise = rawNoise;
            float crackEnv = Mathf.Exp(-t * 145f);

            // Inharmonic crystalline glass partials
            float ringEnv = Mathf.Exp(-u * 6.5f);
            float ring = (Mathf.Sin(twoPi * f1 * t) * 0.52f)
                + (Mathf.Sin(twoPi * f2 * t) * 0.30f)
                + (Mathf.Sin(twoPi * f3 * t) * 0.18f);

            buf[i] = buf[i] + (((highPassed * crackEnv * 0.85f) + (ring * ringEnv * 0.65f)) * gain);
        }
    }

    private void NormalizePeak(float[] data, float targetPeak)
    {
        float peak = 0.0001f;
        for (int i = 0; i < data.Length; i++)
        {
            float absVal = Mathf.Abs(data[i]);
            if (absVal > peak)
            {
                peak = absVal;
            }
        }

        float scale = targetPeak / peak;
        for (int i = 0; i < data.Length; i++)
        {
            data[i] = Mathf.Clamp(data[i] * scale, -1f, 1f);
        }
    }

    private float NextUnit(ref uint state)
    {
        state = (state * 1664525u) + 1013904223u;
        return (float)(state & 0x00FFFFFFu) / 16777216f;
    }
}
