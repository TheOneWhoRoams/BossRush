using UnityEngine;

public class BossDeath : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Resources targetResources;
    [SerializeField] private ShatterEffect shatterEffect;
    [SerializeField] private Transform boundsSource;
    [SerializeField] private GameObject[] objectsToHide;

    [Header("Timing")]
    [SerializeField] private float shatterDuration = 2.5f;

    private const float FallbackBoundsSize = 2f;

    private bool _hasDied;
    private BossDeathCutscene _deathCutscene;

    public BossDeathCutscene ActiveCutscene
    {
        get { return _deathCutscene; }
    }

    private void Awake()
    {
        if (targetResources == null)
        {
            targetResources = GetComponentInChildren<Resources>();
        }

        if (shatterEffect == null)
        {
            shatterEffect = GetComponent<ShatterEffect>();
        }

        EnsureDeathCutsceneComponent();
    }

    private void EnsureDeathCutsceneComponent()
    {
        if (_deathCutscene != null)
        {
            return;
        }

        BossTreeVisualController treeVisuals = GetComponent<BossTreeVisualController>();
        if (treeVisuals == null)
        {
            treeVisuals = GetComponentInParent<BossTreeVisualController>();
        }

        if (treeVisuals != null)
        {
            _deathCutscene = treeVisuals.GetComponent<BossDeathCutscene>();
            if (_deathCutscene == null)
            {
                _deathCutscene = treeVisuals.gameObject.AddComponent<BossDeathCutscene>();
            }
        }
    }

    private void OnEnable()
    {
        if (targetResources != null)
        {
            targetResources.OnDied += HandleDied;
        }
    }

    private void OnDisable()
    {
        if (targetResources != null)
        {
            targetResources.OnDied -= HandleDied;
        }
    }

    private void HandleDied()
    {
        if (_hasDied == true)
        {
            return;
        }

        _hasDied = true;

        BossTreeVisualController treeVisuals = GetComponent<BossTreeVisualController>();
        if (treeVisuals == null)
        {
            treeVisuals = GetComponentInParent<BossTreeVisualController>();
        }

        if (treeVisuals != null)
        {
            _deathCutscene = treeVisuals.GetComponent<BossDeathCutscene>();
            if (_deathCutscene == null)
            {
                _deathCutscene = treeVisuals.gameObject.AddComponent<BossDeathCutscene>();
            }
            _deathCutscene.PlayDeathCutscene();
            return;
        }

        Bounds explosionBounds = CalculateExplosionBounds();
        HideBossObjects();

        if (shatterEffect != null)
        {
            shatterEffect.PlayShatter(explosionBounds, shatterDuration);
        }
    }

    private Bounds CalculateExplosionBounds()
    {
        Transform source = boundsSource;

        if (source == null && targetResources != null)
        {
            source = targetResources.transform;
        }

        if (source == null)
        {
            source = transform;
        }

        Renderer[] renderers = source.GetComponentsInChildren<Renderer>(false);
        Bounds combinedBounds = new Bounds();
        bool hasBounds = false;

        for (int i = 0; i < renderers.Length; i++)
        {
            Renderer currentRenderer = renderers[i];
            if (currentRenderer == null)
            {
                continue;
            }

            if (hasBounds == false)
            {
                combinedBounds = currentRenderer.bounds;
                hasBounds = true;
            }
            else
            {
                combinedBounds.Encapsulate(currentRenderer.bounds);
            }
        }

        if (hasBounds == true)
        {
            return combinedBounds;
        }

        Vector3 fallbackSize = new Vector3(FallbackBoundsSize, FallbackBoundsSize, FallbackBoundsSize);
        return new Bounds(source.position, fallbackSize);
    }

    private void HideBossObjects()
    {
        if (objectsToHide == null)
        {
            return;
        }

        for (int i = 0; i < objectsToHide.Length; i++)
        {
            GameObject target = objectsToHide[i];
            if (target != null && target != gameObject)
            {
                target.SetActive(false);
            }
        }
    }
}
