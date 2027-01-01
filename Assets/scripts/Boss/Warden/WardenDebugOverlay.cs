using UnityEngine;

public class WardenDebugOverlay
{
    private const float PanelWidth = 286f;
    private const float PanelMargin = 12f;
    private const float PanelHeight = 336f;

    private readonly string[] _formLabels;
    private readonly WardenFormId[] _formIds;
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
        GUILayout.Label("Warden Debug (Hold Alt / Keys 1-7, R)");

        DrawStatus(controller);
        DrawFormGrid(controller);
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
