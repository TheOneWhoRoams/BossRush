using System;
using System.Collections.Generic;
using UnityEngine;

public static class GameSettingsService
{
    public const float DefaultMasterVolume = 0.65f;
    public const float DefaultSfxVolume = 1.00f;
    public const float DefaultMusicVolume = 0.70f;
    public const float DefaultAmbienceVolume = 0.75f;
    public const float MinMouseSensitivity = 0.05f;
    public const float MaxMouseSensitivity = 0.40f;
    public const float DefaultMouseSensitivity = 0.15f;
    public const int DefaultDisplayModeIndex = 0;
    public const bool DefaultVSyncEnabled = true;
    public const bool DefaultCreateStartsWithDefaultMoveset = true;

    private const string KeyMasterVolume = "BossRush_MasterVolume";
    private const string KeySfxVolume = "BossRush_SfxVolume";
    private const string KeyMusicVolume = "BossRush_MusicVolume";
    private const string KeyAmbienceVolume = "BossRush_AmbienceVolume";
    private const string KeyMouseSensitivity = "BossRush_MouseSensitivity";
    private const string KeyVSync = "BossRush_VSync";
    private const string KeyCreateStartsWithDefault = "BossRush_CreateStartsWithDefault";
    private const string KeyDisplayMode = "BossRush_DisplayMode";
    private const string KeyResolutionWidth = "BossRush_ResWidth";
    private const string KeyResolutionHeight = "BossRush_ResHeight";
    private const string KeyHasCustomDisplay = "BossRush_HasCustomDisplay";

    public static event Action OnAudioVolumesChanged;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStaticEvents()
    {
        OnAudioVolumesChanged = null;
    }

    public static float GetMasterVolume()
    {
        float value = PlayerPrefs.GetFloat(KeyMasterVolume, DefaultMasterVolume);
        return Mathf.Clamp01(value);
    }

    public static void SetMasterVolume(float volume)
    {
        float clamped = Mathf.Clamp01(volume);
        PlayerPrefs.SetFloat(KeyMasterVolume, clamped);
        PlayerPrefs.Save();
        AudioListener.volume = clamped;
        NotifyAudioVolumesChanged();
    }

    public static float GetSfxVolume()
    {
        float value = PlayerPrefs.GetFloat(KeySfxVolume, DefaultSfxVolume);
        return Mathf.Clamp01(value);
    }

    public static void SetSfxVolume(float volume)
    {
        float clamped = Mathf.Clamp01(volume);
        PlayerPrefs.SetFloat(KeySfxVolume, clamped);
        PlayerPrefs.Save();
        NotifyAudioVolumesChanged();
    }

    public static float GetMusicVolume()
    {
        float value = PlayerPrefs.GetFloat(KeyMusicVolume, DefaultMusicVolume);
        return Mathf.Clamp01(value);
    }

    public static void SetMusicVolume(float volume)
    {
        float clamped = Mathf.Clamp01(volume);
        PlayerPrefs.SetFloat(KeyMusicVolume, clamped);
        PlayerPrefs.Save();
        NotifyAudioVolumesChanged();
    }

    public static float GetAmbienceVolume()
    {
        float value = PlayerPrefs.GetFloat(KeyAmbienceVolume, DefaultAmbienceVolume);
        return Mathf.Clamp01(value);
    }

    public static void SetAmbienceVolume(float volume)
    {
        float clamped = Mathf.Clamp01(volume);
        PlayerPrefs.SetFloat(KeyAmbienceVolume, clamped);
        PlayerPrefs.Save();
        NotifyAudioVolumesChanged();
    }

    private static void NotifyAudioVolumesChanged()
    {
        if (OnAudioVolumesChanged != null)
        {
            OnAudioVolumesChanged.Invoke();
        }
    }

    public static float GetMouseSensitivity()
    {
        float value = PlayerPrefs.GetFloat(KeyMouseSensitivity, DefaultMouseSensitivity);
        return Mathf.Clamp(value, MinMouseSensitivity, MaxMouseSensitivity);
    }

    public static void SetMouseSensitivity(float sensitivity, CameraHandler activeCamera)
    {
        float clamped = Mathf.Clamp(sensitivity, MinMouseSensitivity, MaxMouseSensitivity);
        PlayerPrefs.SetFloat(KeyMouseSensitivity, clamped);
        PlayerPrefs.Save();

        CameraHandler targetCamera = activeCamera;
        if (targetCamera == null)
        {
            targetCamera = UnityEngine.Object.FindAnyObjectByType<CameraHandler>();
        }
        if (targetCamera != null)
        {
            targetCamera.SetSensitivity(clamped);
        }
    }

    public static bool GetVSyncEnabled()
    {
        int defaultFlag = 0;
        if (DefaultVSyncEnabled == true)
        {
            defaultFlag = 1;
        }
        int saved = PlayerPrefs.GetInt(KeyVSync, defaultFlag);
        return saved != 0;
    }

    public static void SetVSyncEnabled(bool enabled)
    {
        int flag = 0;
        if (enabled == true)
        {
            flag = 1;
        }
        PlayerPrefs.SetInt(KeyVSync, flag);
        PlayerPrefs.Save();
        QualitySettings.vSyncCount = flag;
    }

    public static bool GetCreateStartsWithDefaultMoveset()
    {
        int defaultFlag = 0;
        if (DefaultCreateStartsWithDefaultMoveset == true)
        {
            defaultFlag = 1;
        }
        int saved = PlayerPrefs.GetInt(KeyCreateStartsWithDefault, defaultFlag);
        return saved != 0;
    }

    public static void SetCreateStartsWithDefaultMoveset(bool enabled)
    {
        int flag = 0;
        if (enabled == true)
        {
            flag = 1;
        }
        PlayerPrefs.SetInt(KeyCreateStartsWithDefault, flag);
        PlayerPrefs.Save();
    }

    public static int GetDisplayModeIndex()
    {
        int fallback = DefaultDisplayModeIndex;
        if (Screen.fullScreenMode == FullScreenMode.ExclusiveFullScreen)
        {
            fallback = 1;
        }
        else if (Screen.fullScreenMode == FullScreenMode.Windowed)
        {
            fallback = 2;
        }

        int saved = PlayerPrefs.GetInt(KeyDisplayMode, fallback);
        return Mathf.Clamp(saved, 0, 2);
    }

    public static FullScreenMode DisplayModeIndexToUnityMode(int modeIndex)
    {
        if (modeIndex == 1)
        {
            return FullScreenMode.ExclusiveFullScreen;
        }
        if (modeIndex == 2)
        {
            return FullScreenMode.Windowed;
        }
        return FullScreenMode.FullScreenWindow;
    }

    public static List<string> BuildDisplayModeLabels()
    {
        List<string> labels = new List<string>(3);
        labels.Add("Borderless Fullscreen");
        labels.Add("Exclusive Fullscreen");
        labels.Add("Windowed");
        return labels;
    }

    public static List<Vector2Int> BuildAvailableResolutions()
    {
        List<Vector2Int> results = new List<Vector2Int>();
        Resolution[] systemResolutions = Screen.resolutions;

        if (systemResolutions != null)
        {
            for (int i = 0; i < systemResolutions.Length; i++)
            {
                int w = systemResolutions[i].width;
                int h = systemResolutions[i].height;
                if (w < 800 || h < 600)
                {
                    continue;
                }

                AddUniqueResolution(results, w, h);
            }
        }

        if (Screen.width >= 800 && Screen.height >= 600)
        {
            AddUniqueResolution(results, Screen.width, Screen.height);
        }

        if (results.Count == 0)
        {
            AddUniqueResolution(results, 1920, 1080);
            AddUniqueResolution(results, 1600, 900);
            AddUniqueResolution(results, 1280, 720);
        }

        SortResolutionsDescending(results);
        return results;
    }

    public static int FindCurrentResolutionIndex(List<Vector2Int> resolutions)
    {
        if (resolutions == null || resolutions.Count == 0)
        {
            return 0;
        }

        int targetW = Screen.width;
        int targetH = Screen.height;

        if (PlayerPrefs.GetInt(KeyHasCustomDisplay, 0) != 0)
        {
            int savedW = PlayerPrefs.GetInt(KeyResolutionWidth, 0);
            int savedH = PlayerPrefs.GetInt(KeyResolutionHeight, 0);
            if (savedW >= 800 && savedH >= 600)
            {
                targetW = savedW;
                targetH = savedH;
            }
        }

        int bestIdx = 0;
        int bestDelta = int.MaxValue;
        for (int i = 0; i < resolutions.Count; i++)
        {
            int delta = Mathf.Abs(resolutions[i].x - targetW) + Mathf.Abs(resolutions[i].y - targetH);
            if (delta < bestDelta)
            {
                bestDelta = delta;
                bestIdx = i;
            }
        }

        return bestIdx;
    }

    public static void ApplyDisplaySettings(int width, int height, int displayModeIndex)
    {
        if (width < 800 || height < 600)
        {
            return;
        }

        int clampedMode = Mathf.Clamp(displayModeIndex, 0, 2);
        PlayerPrefs.SetInt(KeyResolutionWidth, width);
        PlayerPrefs.SetInt(KeyResolutionHeight, height);
        PlayerPrefs.SetInt(KeyDisplayMode, clampedMode);
        PlayerPrefs.SetInt(KeyHasCustomDisplay, 1);
        PlayerPrefs.Save();

        FullScreenMode unityMode = DisplayModeIndexToUnityMode(clampedMode);
        Screen.SetResolution(width, height, unityMode);
    }

    public static void ApplyAllSavedSettings(CameraHandler activeCamera)
    {
        AudioListener.volume = GetMasterVolume();
        NotifyAudioVolumesChanged();

        int vSyncCount = 0;
        if (GetVSyncEnabled() == true)
        {
            vSyncCount = 1;
        }
        QualitySettings.vSyncCount = vSyncCount;

        if (activeCamera != null)
        {
            activeCamera.SetSensitivity(GetMouseSensitivity());
        }

        if (Application.isEditor == false && PlayerPrefs.GetInt(KeyHasCustomDisplay, 0) != 0)
        {
            int savedW = PlayerPrefs.GetInt(KeyResolutionWidth, 0);
            int savedH = PlayerPrefs.GetInt(KeyResolutionHeight, 0);
            if (savedW >= 800 && savedH >= 600)
            {
                FullScreenMode unityMode = DisplayModeIndexToUnityMode(GetDisplayModeIndex());
                if (Screen.width != savedW || Screen.height != savedH || Screen.fullScreenMode != unityMode)
                {
                    Screen.SetResolution(savedW, savedH, unityMode);
                }
            }
        }
    }

    public static void ResetToDefaults(CameraHandler activeCamera)
    {
        SetMasterVolume(DefaultMasterVolume);
        SetSfxVolume(DefaultSfxVolume);
        SetMusicVolume(DefaultMusicVolume);
        SetAmbienceVolume(DefaultAmbienceVolume);
        SetMouseSensitivity(DefaultMouseSensitivity, activeCamera);
        SetVSyncEnabled(DefaultVSyncEnabled);
        SetCreateStartsWithDefaultMoveset(DefaultCreateStartsWithDefaultMoveset);

        PlayerPrefs.DeleteKey(KeyHasCustomDisplay);
        PlayerPrefs.DeleteKey(KeyResolutionWidth);
        PlayerPrefs.DeleteKey(KeyResolutionHeight);
        PlayerPrefs.SetInt(KeyDisplayMode, DefaultDisplayModeIndex);
        PlayerPrefs.Save();

        if (Application.isEditor == false)
        {
            Resolution nativeRes = Screen.currentResolution;
            int targetW = nativeRes.width;
            int targetH = nativeRes.height;
            if (targetW < 800 || targetH < 600)
            {
                targetW = 1920;
                targetH = 1080;
            }
            Screen.SetResolution(targetW, targetH, FullScreenMode.FullScreenWindow);
        }
    }

    private static void AddUniqueResolution(List<Vector2Int> list, int width, int height)
    {
        for (int i = 0; i < list.Count; i++)
        {
            if (list[i].x == width && list[i].y == height)
            {
                return;
            }
        }
        list.Add(new Vector2Int(width, height));
    }

    private static void SortResolutionsDescending(List<Vector2Int> list)
    {
        for (int i = 1; i < list.Count; i++)
        {
            Vector2Int current = list[i];
            int j = i - 1;
            while (j >= 0 && IsResolutionLarger(current, list[j]) == true)
            {
                list[j + 1] = list[j];
                j = j - 1;
            }
            list[j + 1] = current;
        }
    }

    private static bool IsResolutionLarger(Vector2Int a, Vector2Int b)
    {
        if (a.x != b.x)
        {
            return a.x > b.x;
        }
        return a.y > b.y;
    }
}
