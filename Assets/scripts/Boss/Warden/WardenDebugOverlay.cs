using UnityEngine;
using UnityEngine.InputSystem;

public class WardenDebugOverlay
{
    private const float PanelWidth = 286f;
    private const float PanelMargin = 12f;
    private const float PanelHeight = 504f;

    private readonly string[] _formLabels;
    private readonly WardenFormId[] _formIds;
    private readonly WardenMaterialPresetId[] _presetIds;
    private bool _isSlowMo;

    public WardenDebugOverlay()
    {
        _formLabels = new string[]
        {
            "[1] Sentinel",
            "[2] Spear Rush",
            "[3] Javelin",
            "[4] Cavalry",
            "[5] Shard Orb",
            "[6] Ascension",
            "[7] Final Meas."
        };

        _formIds = new WardenFormId[]
        {
            WardenFormId.Sentinel,
            WardenFormId.SpearRush,
            WardenFormId.JavelinThrow,
            WardenFormId.Cavalry,
            WardenFormId.ShardAssault,
            WardenFormId.Ascension,
            WardenFormId.FinalMeasure
        };

        _presetIds = new WardenMaterialPresetId[]
        {
            WardenMaterialPresetId.LegacyCyan,
            WardenMaterialPresetId.ImperialJade,
            WardenMaterialPresetId.SmokedWhiteJade,
            WardenMaterialPresetId.StylizedMatCapJade,
            WardenMaterialPresetId.KintsugiObsidian
        };
    }

    public void HandleHotkeys(WardenVisualController controller, bool isEnabled)
    {
        if (isEnabled == false || controller == null)
        {
            return;
        }

        Keyboard kb = Keyboard.current;
        if (kb == null)
        {
            return;
        }

        if (kb.digit1Key.wasPressedThisFrame == true) { controller.TransitionToForm(WardenFormId.Sentinel); }
        else if (kb.digit2Key.wasPressedThisFrame == true) { controller.TransitionToForm(WardenFormId.SpearRush); }
        else if (kb.digit3Key.wasPressedThisFrame == true) { controller.TransitionToForm(WardenFormId.JavelinThrow); }
        else if (kb.digit4Key.wasPressedThisFrame == true) { controller.TransitionToForm(WardenFormId.Cavalry); }
        else if (kb.digit5Key.wasPressedThisFrame == true) { controller.TransitionToForm(WardenFormId.ShardAssault); }
        else if (kb.digit6Key.wasPressedThisFrame == true) { controller.TransitionToForm(WardenFormId.Ascension); }
        else if (kb.digit7Key.wasPressedThisFrame == true) { controller.TransitionToForm(WardenFormId.FinalMeasure); }
        else if (kb.rKey.wasPressedThisFrame == true) { controller.ReplayCurrentFromSentinel(); }
        else if (kb.mKey.wasPressedThisFrame == true) { controller.CycleMaterialPreset(); }
        else if (kb.gKey.wasPressedThisFrame == true) { controller.ToggleModelArchetype(); }
        else if (kb.wKey.wasPressedThisFrame == true) { controller.SetWalkTestActive(controller.IsWalkTestActive == false); }
    }

    public static TrailRenderer ConfigureTrail(GameObject host, Material trailMaterial, float width)
    {
        TrailRenderer trail = host.AddComponent<TrailRenderer>();
        trail.sharedMaterial = trailMaterial;
        trail.time = 0.12f;
        trail.minVertexDistance = 0.08f;
        trail.startWidth = width;
        trail.endWidth = 0.01f;
        trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        trail.receiveShadows = false;
        trail.emitting = false;

        Gradient grad = new Gradient();
        grad.SetKeys(
            new GradientColorKey[]
            {
                new GradientColorKey(new Color(0.95f, 0.98f, 0.96f), 0.0f),
                new GradientColorKey(new Color(0.62f, 0.92f, 0.78f), 0.55f),
                new GradientColorKey(new Color(0.95f, 0.55f, 0.25f), 1.0f)
            },
            new GradientAlphaKey[]
            {
                new GradientAlphaKey(0.85f, 0.0f),
                new GradientAlphaKey(0.45f, 0.55f),
                new GradientAlphaKey(0.0f, 1.0f)
            }
        );
        trail.colorGradient = grad;
        return trail;
    }

    public void ResetTimeScaleIfNeeded()
    {
        if (_isSlowMo == true)
        {
            _isSlowMo = false;
            Time.timeScale = 1f;
        }
    }

    public void Draw(WardenVisualController controller)
    {
        if (controller == null)
        {
            return;
        }

        Rect panelRect = new Rect(Screen.width - PanelWidth - PanelMargin, PanelMargin, PanelWidth, PanelHeight);
        GUILayout.BeginArea(panelRect, GUI.skin.box);
        GUILayout.Label("Warden Debug (1-7, R, M, G, W)");

        DrawStatus(controller);
        DrawModelArchetypeToggle(controller);
        DrawFormGrid(controller);
        DrawMaterialPresets(controller);
        DrawInspectionTools(controller);

        GUILayout.EndArea();
    }

    private void DrawStatus(WardenVisualController controller)
    {
        string morphState = "SETTLED";
        if (controller.IsMorphing == true)
        {
            morphState = "MORPHING";
        }

        GUILayout.Label("Form: " + controller.CurrentForm.ToString() + " (" + morphState + ")");
        GUILayout.Label("Detached: " + controller.DetachedPlateCount.ToString() + "/" + WardenPoseLibrary.PlateCount.ToString() + " | Morph: " + controller.MorphDuration.ToString("0.00") + "s");
    }

    private void DrawModelArchetypeToggle(WardenVisualController controller)
    {
        string label = "[G] Model: Jade Golem (Switch to Legacy)";
        if (controller.CurrentModelArchetype == WardenModelArchetype.LegacySpire)
        {
            label = "[G] Model: Legacy Spire (Switch to Golem)";
        }

        if (GUILayout.Button(label) == true)
        {
            controller.ToggleModelArchetype();
        }
    }

    private void DrawFormGrid(WardenVisualController controller)
    {
        GUILayout.Label("--- Transformations ---");

        int index = 0;
        while (index < _formIds.Length)
        {
            GUILayout.BeginHorizontal();
            DrawFormButton(controller, index);

            int secondIndex = index + 1;
            if (secondIndex < _formIds.Length)
            {
                DrawFormButton(controller, secondIndex);
            }

            GUILayout.EndHorizontal();
            index = index + 2;
        }
    }

    private void DrawFormButton(WardenVisualController controller, int index)
    {
        string label = _formLabels[index];
        if (controller.CurrentForm == _formIds[index])
        {
            label = "> " + label + " <";
        }

        if (GUILayout.Button(label) == true)
        {
            controller.TransitionToForm(_formIds[index]);
        }
    }

    private void DrawMaterialPresets(WardenVisualController controller)
    {
        GUILayout.Label("--- Material Concepts ([M] Cycle) ---");

        int index = 0;
        while (index < _presetIds.Length)
        {
            GUILayout.BeginHorizontal();
            DrawPresetButton(controller, _presetIds[index]);

            int secondIndex = index + 1;
            if (secondIndex < _presetIds.Length)
            {
                DrawPresetButton(controller, _presetIds[secondIndex]);
            }

            GUILayout.EndHorizontal();
            index = index + 2;
        }
    }

    private void DrawPresetButton(WardenVisualController controller, WardenMaterialPresetId preset)
    {
        string label = WardenMaterialPresets.GetDisplayName(preset);
        if (controller.CurrentMaterialPreset == preset)
        {
            label = "> " + label + " <";
        }

        if (GUILayout.Button(label) == true)
        {
            controller.SetMaterialPreset(preset);
        }
    }

    private void DrawInspectionTools(WardenVisualController controller)
    {
        GUILayout.Label("--- Inspection Controls ---");

        if (GUILayout.Button("[R] Replay Morph From Sentinel") == true)
        {
            controller.ReplayCurrentFromSentinel();
        }

        string slowMoLabel = "Time Scale: 1.0x (Slow-Mo 0.25x)";
        if (_isSlowMo == true)
        {
            slowMoLabel = "Time Scale: 0.25x (Reset 1.0x)";
        }

        if (GUILayout.Button(slowMoLabel) == true)
        {
            _isSlowMo = _isSlowMo == false;
            if (_isSlowMo == true)
            {
                Time.timeScale = 0.25f;
            }
            else
            {
                Time.timeScale = 1f;
            }
        }

        GUILayout.BeginHorizontal();

        string faceLabel = "Face Player: OFF";
        if (controller.AutoFacePlayer == true)
        {
            faceLabel = "Face Player: ON";
        }

        if (GUILayout.Button(faceLabel) == true)
        {
            controller.SetAutoFacePlayer(controller.AutoFacePlayer == false);
        }

        string trailsLabel = "Trails: OFF";
        if (controller.EnableFlightTrails == true)
        {
            trailsLabel = "Trails: ON";
        }

        if (GUILayout.Button(trailsLabel) == true)
        {
            controller.SetEnableFlightTrails(controller.EnableFlightTrails == false);
        }

        GUILayout.EndHorizontal();

        string walkLabel = "[W] Walk Test: OFF";
        if (controller.IsWalkTestActive == true)
        {
            walkLabel = "[W] Walk Test: ON (Orbiting Plaza)";
        }

        if (GUILayout.Button(walkLabel) == true)
        {
            controller.SetWalkTestActive(controller.IsWalkTestActive == false);
        }

        string enrageLabel = "Enrage Crystal Glow: OFF";
        if (controller.IsEnrageGlowPreview == true)
        {
            enrageLabel = "Enrage Crystal Glow: ON";
        }

        if (GUILayout.Button(enrageLabel) == true)
        {
            controller.SetEnrageGlowPreview(controller.IsEnrageGlowPreview == false);
        }
    }
}
