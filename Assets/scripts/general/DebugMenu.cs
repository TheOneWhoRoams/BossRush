using UnityEngine;

public class DebugMenu : MonoBehaviour
{
    [SerializeField] private Resources playerResources;
    [SerializeField] private PlayerStateMachine stateMachine;
    [SerializeField] private Resources targetResources; 

    private void Awake()
    {
        if (playerResources == null) playerResources = GetComponent<Resources>();
        if (stateMachine == null) stateMachine = GetComponent<PlayerStateMachine>();
    }

    private void OnGUI()
    {
        GUILayout.BeginArea(new Rect(15, 15, 240, 140), GUI.skin.box);

        if (stateMachine != null)
            GUILayout.Label($"State: {stateMachine.CurrentState}");

        if (playerResources != null)
        {
            GUILayout.Label($"Player HP: {playerResources.CurrentHealth:F0}");
            GUILayout.Label($"Player Stamina: {playerResources.CurrentStamina:F1}");
        }

        if (targetResources != null)
        {
            GUILayout.Space(8);
            GUILayout.Label($"{targetResources.name} HP: {targetResources.CurrentHealth:F0}");
        }

        GUILayout.EndArea();
    }
}