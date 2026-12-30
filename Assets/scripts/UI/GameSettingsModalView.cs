using System;
using System.Collections.Generic;
using UnityEngine;

public class GameSettingsModalView
{
    private readonly ProceduralUiFactory _ui;
    private readonly ProceduralUiDropdownBuilder _dropdownBuilder;

    private CameraHandler _cameraHandler;
    private GameSettingsModalRefs _refs;
    private List<Vector2Int> _resolutions = new List<Vector2Int>();
    private bool _vSyncEnabled = true;
    private bool _createStartsWithDefault = true;
    private bool _isSuppressingCallbacks;

    public bool IsOpen
    {
        get { return _refs != null && _refs.RootObject != null && _refs.RootObject.activeSelf == true; }
    }

    public RectTransform CardRect
    {
        get { if (_refs == null) { return null; } return _refs.CardRect; }
    }

    public UnityEngine.UI.Slider VolumeSlider
    {
        get { if (_refs == null) { return null; } return _refs.VolumeSlider; }
    }

    public UnityEngine.UI.Slider SfxVolumeSlider
    {
        get { if (_refs == null) { return null; } return _refs.SfxVolumeSlider; }
    }

    public UnityEngine.UI.Slider MusicVolumeSlider
    {
        get { if (_refs == null) { return null; } return _refs.MusicVolumeSlider; }
    }

    public UnityEngine.UI.Slider AmbienceVolumeSlider
    {
        get { if (_refs == null) { return null; } return _refs.AmbienceVolumeSlider; }
    }

    public UnityEngine.UI.Slider SensitivitySlider
    {
        get { if (_refs == null) { return null; } return _refs.SensitivitySlider; }
    }

    public UnityEngine.UI.Dropdown ResolutionDropdown
    {
        get { if (_refs == null) { return null; } return _refs.ResolutionDropdown; }
    }

    public UnityEngine.UI.Dropdown DisplayModeDropdown
    {
        get { if (_refs == null) { return null; } return _refs.DisplayModeDropdown; }
    }

    public UnityEngine.UI.Button VSyncButton
    {
        get { if (_refs == null) { return null; } return _refs.VSyncButton; }
    }

    public UnityEngine.UI.Button CreateTemplateButton
    {
        get { if (_refs == null) { return null; } return _refs.CreateTemplateButton; }
    }

    public event Action OnClosed;

    public GameSettingsModalView(ProceduralUiFactory ui, CameraHandler cameraHandler)
    {
        _ui = ui;
        _dropdownBuilder = new ProceduralUiDropdownBuilder(ui.UiFont, ui.WhiteSprite);
        _cameraHandler = cameraHandler;
    }

    public void SetCameraHandler(CameraHandler cameraHandler)
    {
        _cameraHandler = cameraHandler;
    }

    public void Build(Transform canvasTransform)
    {
        _refs = GameSettingsModalBuilder.Build(canvasTransform, _ui, _dropdownBuilder);
        BindListeners();
    }

    public void Open()
    {
        if (_refs == null || _refs.RootObject == null)
        {
            return;
        }

        _refs.RootObject.transform.SetAsLastSibling();
        RefreshControlsFromSaved();
        _refs.RootObject.SetActive(true);
        SetStatus("Changes save and apply immediately.");
    }

    public void Close()
    {
        if (_refs == null || _refs.RootObject == null || _refs.RootObject.activeSelf == false)
        {
            return;
        }

        _refs.RootObject.SetActive(false);
        if (OnClosed != null)
        {
            OnClosed.Invoke();
        }
    }

    public void Dispose()
    {
        if (_refs != null && _refs.RootObject != null)
        {
            UnityEngine.Object.Destroy(_refs.RootObject);
            _refs.RootObject = null;
        }
        _refs = null;
    }

    private void RefreshControlsFromSaved()
    {
        if (_refs == null)
        {
            return;
        }

        _isSuppressingCallbacks = true;

        float volume = GameSettingsService.GetMasterVolume();
        if (_refs.VolumeSlider != null) { _refs.VolumeSlider.SetValueWithoutNotify(volume); }
        UpdatePercentText(_refs.VolumeValueText, volume);

        float sfxVolume = GameSettingsService.GetSfxVolume();
        if (_refs.SfxVolumeSlider != null) { _refs.SfxVolumeSlider.SetValueWithoutNotify(sfxVolume); }
        UpdatePercentText(_refs.SfxVolumeValueText, sfxVolume);

        float musicVolume = GameSettingsService.GetMusicVolume();
        if (_refs.MusicVolumeSlider != null) { _refs.MusicVolumeSlider.SetValueWithoutNotify(musicVolume); }
        UpdatePercentText(_refs.MusicVolumeValueText, musicVolume);

        float ambienceVolume = GameSettingsService.GetAmbienceVolume();
        if (_refs.AmbienceVolumeSlider != null) { _refs.AmbienceVolumeSlider.SetValueWithoutNotify(ambienceVolume); }
        UpdatePercentText(_refs.AmbienceVolumeValueText, ambienceVolume);

        float sensitivity = GameSettingsService.GetMouseSensitivity();
        if (_refs.SensitivitySlider != null) { _refs.SensitivitySlider.SetValueWithoutNotify(sensitivity); }
        UpdateSensitivityText(sensitivity);

        _resolutions = GameSettingsService.BuildAvailableResolutions();
        if (_refs.ResolutionDropdown != null)
        {
            List<string> resLabels = new List<string>(_resolutions.Count);
            for (int i = 0; i < _resolutions.Count; i++)
            {
                resLabels.Add(_resolutions[i].x.ToString() + " x " + _resolutions[i].y.ToString());
            }

            _refs.ResolutionDropdown.ClearOptions();
            _refs.ResolutionDropdown.AddOptions(resLabels);
            int currentResIdx = GameSettingsService.FindCurrentResolutionIndex(_resolutions);
            _refs.ResolutionDropdown.SetValueWithoutNotify(currentResIdx);
            _refs.ResolutionDropdown.RefreshShownValue();
        }

        if (_refs.DisplayModeDropdown != null)
        {
            int modeIdx = GameSettingsService.GetDisplayModeIndex();
            _refs.DisplayModeDropdown.SetValueWithoutNotify(modeIdx);
            _refs.DisplayModeDropdown.RefreshShownValue();
        }

        _vSyncEnabled = GameSettingsService.GetVSyncEnabled();
        RefreshVSyncButtonVisual();

        _createStartsWithDefault = GameSettingsService.GetCreateStartsWithDefaultMoveset();
        RefreshCreateTemplateButtonVisual();

        _isSuppressingCallbacks = false;
    }

    private void BindListeners()
    {
        if (_refs == null) { return; }

        if (_refs.VolumeSlider != null) { _refs.VolumeSlider.onValueChanged.AddListener(HandleVolumeChanged); }
        if (_refs.SfxVolumeSlider != null) { _refs.SfxVolumeSlider.onValueChanged.AddListener(HandleSfxVolumeChanged); }
        if (_refs.MusicVolumeSlider != null) { _refs.MusicVolumeSlider.onValueChanged.AddListener(HandleMusicVolumeChanged); }
        if (_refs.AmbienceVolumeSlider != null) { _refs.AmbienceVolumeSlider.onValueChanged.AddListener(HandleAmbienceVolumeChanged); }
        if (_refs.SensitivitySlider != null) { _refs.SensitivitySlider.onValueChanged.AddListener(HandleSensitivityChanged); }
        if (_refs.ResolutionDropdown != null) { _refs.ResolutionDropdown.onValueChanged.AddListener(HandleResolutionChanged); }
        if (_refs.DisplayModeDropdown != null) { _refs.DisplayModeDropdown.onValueChanged.AddListener(HandleDisplayModeChanged); }
        if (_refs.VSyncButton != null) { _refs.VSyncButton.onClick.AddListener(HandleVSyncClicked); }
        if (_refs.CreateTemplateButton != null) { _refs.CreateTemplateButton.onClick.AddListener(HandleCreateTemplateClicked); }
        if (_refs.ResetButton != null) { _refs.ResetButton.onClick.AddListener(HandleResetClicked); }
        if (_refs.CloseButton != null) { _refs.CloseButton.onClick.AddListener(HandleCloseClicked); }
    }

    private void HandleVolumeChanged(float newValue)
    {
        if (_isSuppressingCallbacks == true) { return; }
        GameSettingsService.SetMasterVolume(newValue);
        UpdatePercentText(_refs.VolumeValueText, newValue);
        SetStatus("Master Volume set to " + Mathf.RoundToInt(newValue * 100f).ToString() + "%.");
    }

    private void HandleSfxVolumeChanged(float newValue)
    {
        if (_isSuppressingCallbacks == true) { return; }
        GameSettingsService.SetSfxVolume(newValue);
        UpdatePercentText(_refs.SfxVolumeValueText, newValue);
        SetStatus("SFX Volume set to " + Mathf.RoundToInt(newValue * 100f).ToString() + "%.");
    }

    private void HandleMusicVolumeChanged(float newValue)
    {
        if (_isSuppressingCallbacks == true) { return; }
        GameSettingsService.SetMusicVolume(newValue);
        UpdatePercentText(_refs.MusicVolumeValueText, newValue);
        SetStatus("Music Volume set to " + Mathf.RoundToInt(newValue * 100f).ToString() + "%.");
    }

    private void HandleAmbienceVolumeChanged(float newValue)
    {
        if (_isSuppressingCallbacks == true) { return; }
        GameSettingsService.SetAmbienceVolume(newValue);
        UpdatePercentText(_refs.AmbienceVolumeValueText, newValue);
        SetStatus("Ambience Volume set to " + Mathf.RoundToInt(newValue * 100f).ToString() + "%.");
    }

    private void HandleSensitivityChanged(float newValue)
    {
        if (_isSuppressingCallbacks == true) { return; }
        GameSettingsService.SetMouseSensitivity(newValue, _cameraHandler);
        UpdateSensitivityText(newValue);
        SetStatus("Mouse Sensitivity set to " + newValue.ToString("0.00") + ".");
    }

    private void HandleResolutionChanged(int index)
    {
        if (_isSuppressingCallbacks == true) { return; }
        ApplyCurrentResolutionAndDisplayMode();
    }

    private void HandleDisplayModeChanged(int index)
    {
        if (_isSuppressingCallbacks == true) { return; }
        ApplyCurrentResolutionAndDisplayMode();
    }

    private void ApplyCurrentResolutionAndDisplayMode()
    {
        if (_refs == null || _resolutions == null || _resolutions.Count == 0) { return; }
        if (_refs.ResolutionDropdown == null || _refs.DisplayModeDropdown == null) { return; }

        int resIdx = Mathf.Clamp(_refs.ResolutionDropdown.value, 0, _resolutions.Count - 1);
        Vector2Int selected = _resolutions[resIdx];
        int modeIdx = Mathf.Clamp(_refs.DisplayModeDropdown.value, 0, 2);
        GameSettingsService.ApplyDisplaySettings(selected.x, selected.y, modeIdx);
        UiAudioService.PlayClick();
        SetStatus("Display updated: " + selected.x.ToString() + " x " + selected.y.ToString() + ".");
    }

    private void HandleVSyncClicked()
    {
        _vSyncEnabled = _vSyncEnabled == false;
        GameSettingsService.SetVSyncEnabled(_vSyncEnabled);
        RefreshVSyncButtonVisual();
        UiAudioService.PlayClick();
        if (_vSyncEnabled == true) { SetStatus("VSync enabled."); }
        else { SetStatus("VSync disabled."); }
    }

    private void HandleCreateTemplateClicked()
    {
        _createStartsWithDefault = _createStartsWithDefault == false;
        GameSettingsService.SetCreateStartsWithDefaultMoveset(_createStartsWithDefault);
        RefreshCreateTemplateButtonVisual();
        UiAudioService.PlayClick();
        if (_createStartsWithDefault == true) { SetStatus("New bosses in Create start with the default moveset."); }
        else { SetStatus("New bosses in Create start with a blank workspace."); }
    }

    private void HandleResetClicked()
    {
        GameSettingsService.ResetToDefaults(_cameraHandler);
        RefreshControlsFromSaved();
        UiAudioService.PlayConfirm();
        SetStatus("Restored default settings.");
    }

    private void HandleCloseClicked()
    {
        UiAudioService.PlayClick();
        Close();
    }

    private void UpdatePercentText(UnityEngine.UI.Text targetText, float volume)
    {
        if (targetText != null)
        {
            targetText.text = Mathf.RoundToInt(Mathf.Clamp01(volume) * 100f).ToString() + "%";
        }
    }

    private void UpdateSensitivityText(float sensitivity)
    {
        if (_refs != null && _refs.SensitivityValueText != null)
        {
            _refs.SensitivityValueText.text = sensitivity.ToString("0.00");
        }
    }

    private void RefreshVSyncButtonVisual()
    {
        if (_refs == null || _refs.VSyncButton == null || _refs.VSyncButtonLabel == null)
        {
            return;
        }

        if (_vSyncEnabled == true)
        {
            _refs.VSyncButtonLabel.text = "On";
            _refs.VSyncButtonLabel.color = new Color(0.56f, 0.94f, 0.62f, 1f);
            if (_refs.VSyncButton.targetGraphic != null)
            {
                _refs.VSyncButton.targetGraphic.color = Color.white;
            }
        }
        else
        {
            _refs.VSyncButtonLabel.text = "Off";
            _refs.VSyncButtonLabel.color = UiSkinService.MutedAshText;
            if (_refs.VSyncButton.targetGraphic != null)
            {
                _refs.VSyncButton.targetGraphic.color = new Color(0.76f, 0.72f, 0.70f, 1f);
            }
        }
    }

    private void RefreshCreateTemplateButtonVisual()
    {
        if (_refs == null || _refs.CreateTemplateButton == null || _refs.CreateTemplateButtonLabel == null)
        {
            return;
        }

        if (_createStartsWithDefault == true)
        {
            _refs.CreateTemplateButtonLabel.text = "Default Moveset";
            _refs.CreateTemplateButtonLabel.color = new Color(0.56f, 0.94f, 0.62f, 1f);
            if (_refs.CreateTemplateButton.targetGraphic != null)
            {
                _refs.CreateTemplateButton.targetGraphic.color = Color.white;
            }
        }
        else
        {
            _refs.CreateTemplateButtonLabel.text = "Blank Canvas";
            _refs.CreateTemplateButtonLabel.color = UiSkinService.MutedAshText;
            if (_refs.CreateTemplateButton.targetGraphic != null)
            {
                _refs.CreateTemplateButton.targetGraphic.color = new Color(0.76f, 0.72f, 0.70f, 1f);
            }
        }
    }

    private void SetStatus(string message)
    {
        if (_refs != null && _refs.StatusText != null && _refs.StatusText.text != message)
        {
            _refs.StatusText.text = message;
        }
    }
}
