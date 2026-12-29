using UnityEngine;

public class DebugMenu : MonoBehaviour
{
    [SerializeField] private bool showMenu = true;
    [SerializeField] private Resources playerResources;
    [SerializeField] private PlayerStateMachine stateMachine;
    [SerializeField] private PlayerHealing playerHealing;
    [SerializeField] private Resources targetResources;

    private const float BoxPosX = 15f;
    private const float BoxPosY = 15f;
    private const float BoxWidth = 240f;
    private const float BoxHeight = 195f;
    private const float SectionSpacing = 8f;

    public bool IsVisible
    {
        get { return showMenu; }
    }

    public void SetVisible(bool visible)
    {
        showMenu = visible;
    }

    private void Awake()
    {
        if (playerResources == null)
        {
            playerResources = GetComponent<Resources>();
        }

        if (stateMachine == null)
        {
            stateMachine = GetComponent<PlayerStateMachine>();
        }

        if (playerHealing == null)
        {
            playerHealing = GetComponent<PlayerHealing>();
        }
    }

    private void OnGUI()
    {
        if (showMenu == false)
        {
            return;
        }

        Rect menuArea = new Rect(BoxPosX, BoxPosY, BoxWidth, BoxHeight);
        GUILayout.BeginArea(menuArea, GUI.skin.box);

        DrawPlayerState();
        DrawPlayerResources();
        DrawPlayerFlasks();
        DrawTargetResources();

        GUILayout.EndArea();
    }

    private void DrawPlayerState()
    {
        if (stateMachine == null)
        {
            return;
        }

        string stateText = "State: " + stateMachine.CurrentState.ToString();
        GUILayout.Label(stateText);
    }

    private void DrawPlayerResources()
    {
        if (playerResources == null)
        {
            return;
        }

        // "F0" formats a float with 0 decimal places; "F1" keeps 1 decimal place
        string healthText = playerResources.CurrentHealth.ToString("F0");
        string staminaText = playerResources.CurrentStamina.ToString("F1");
        string poiseText = playerResources.CurrentPoise.ToString("F0");

        GUILayout.Label("Player HP: " + healthText);
        GUILayout.Label("Player Stamina: " + staminaText);
        GUILayout.Label("Player Poise: " + poiseText);
    }

    private void DrawPlayerFlasks()
    {
        if (playerHealing == null)
        {
            return;
        }

        string flaskText = playerHealing.CurrentFlasks.ToString();
        GUILayout.Label("Player Flasks: " + flaskText);
    }

    private void DrawTargetResources()
    {
        if (targetResources == null)
        {
            return;
        }

        GUILayout.Space(SectionSpacing);

        string targetHealthText = targetResources.CurrentHealth.ToString("F0");
        GUILayout.Label(targetResources.name + " HP: " + targetHealthText);
    }
}