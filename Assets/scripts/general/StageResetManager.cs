using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class StageResetManager : MonoBehaviour
{
    [Header("Watched Entities")]
    [SerializeField] private Resources playerResources;
    [SerializeField] private Resources bossResources;
    [SerializeField] private BossBrain bossBrain;

    [Header("Reset Timing")]
    [SerializeField] private float resetDelay = 2.5f;

    private bool _isResetting;

    private void OnEnable()
    {
        if (playerResources != null)
        {
            playerResources.OnDied += HandleEntityDied;
        }

        if (bossResources != null)
        {
            bossResources.OnDied += HandleEntityDied;
        }
    }

    private void OnDisable()
    {
        if (playerResources != null)
        {
            playerResources.OnDied -= HandleEntityDied;
        }

        if (bossResources != null)
        {
            bossResources.OnDied -= HandleEntityDied;
        }
    }

    private void HandleEntityDied()
    {
        if (bossBrain != null)
        {
            bossBrain.StopAndReset();
        }

        // CombatHudController + BossDeathCutscene own Victory/Defeat overlays and scene reload when present
        if (FindAnyObjectByType<CombatHudController>() != null)
        {
            return;
        }

        if (_isResetting == true)
        {
            return;
        }

        _isResetting = true;
        StartCoroutine(ResetStageRoutine());
    }

    private IEnumerator ResetStageRoutine()
    {
        float elapsed = 0f;
        while (elapsed < resetDelay)
        {
            elapsed = elapsed + Time.deltaTime;
            yield return null;
        }

        ReloadActiveScene();
    }

    private void ReloadActiveScene()
    {
        Scene activeScene = SceneManager.GetActiveScene();

        if (activeScene.buildIndex >= 0)
        {
            SceneManager.LoadScene(activeScene.buildIndex);
        }
        else
        {
            SceneManager.LoadScene(activeScene.name);
        }
    }
}
