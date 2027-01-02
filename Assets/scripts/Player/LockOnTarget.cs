using System.Collections.Generic;
using UnityEngine;

public class LockOnTarget : MonoBehaviour
{
    private static readonly List<LockOnTarget> ActiveTargets = new List<LockOnTarget>();

    [Header("Anchor Setup")]
    [SerializeField] private Transform customLockAnchor;
    [SerializeField] private Vector3 lockAnchorOffset = new Vector3(0f, 1.5f, 0f);
    [SerializeField] private Resources targetResources;
    [SerializeField] private BossTreeVisualController bossTreeVisuals;
    [SerializeField] private WardenCombatController wardenCombat;
    [SerializeField] private float treeStandingHeightOffset = 2.15f;
    [SerializeField] private float treeAnchorBlendSpeed = 10f;

    private bool _isForceInvalid;
    private bool _hasSmoothedPos;
    private Vector3 _smoothedWorldPos;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStaticRegistry()
    {
        ActiveTargets.Clear();
    }

    public static int GetActiveTargetCount()
    {
        return ActiveTargets.Count;
    }

    public static LockOnTarget GetActiveTargetAt(int index)
    {
        if (index < 0 || index >= ActiveTargets.Count)
        {
            return null;
        }

        return ActiveTargets[index];
    }

    public Transform TargetRoot
    {
        get { return transform; }
    }

    public bool IsBossPhase2
    {
        get
        {
            if (bossTreeVisuals != null)
            {
                return bossTreeVisuals.IsPhase2;
            }

            if (wardenCombat != null)
            {
                return wardenCombat.IsPhase2;
            }

            return false;
        }
    }

    public bool IsPriorityWeakpointActive
    {
        get
        {
            if (bossTreeVisuals != null)
            {
                if (bossTreeVisuals.IsStaggered == true || bossTreeVisuals.IsCoreExposed == true)
                {
                    return true;
                }
            }

            if (wardenCombat != null)
            {
                if (wardenCombat.IsStaggered == true)
                {
                    return true;
                }
            }

            return false;
        }
    }

    public bool IsStaggeredWeakpoint
    {
        get
        {
            if (bossTreeVisuals != null)
            {
                return bossTreeVisuals.IsStaggered;
            }

            if (wardenCombat != null)
            {
                return wardenCombat.IsStaggered;
            }

            return false;
        }
    }

    private void Awake()
    {
        ResolveFallbackReferences();
    }

    private void OnEnable()
    {
        if (ActiveTargets.Contains(this) == false)
        {
            ActiveTargets.Add(this);
        }

        _hasSmoothedPos = false;
    }

    private void OnDisable()
    {
        ActiveTargets.Remove(this);
        _hasSmoothedPos = false;
    }

    private void LateUpdate()
    {
        if (IsTargetValid() == false)
        {
            _hasSmoothedPos = false;
            return;
        }

        Vector3 desiredPos = ComputeRawAnchorWorldPosition();
        if (_hasSmoothedPos == false)
        {
            _smoothedWorldPos = desiredPos;
            _hasSmoothedPos = true;
            return;
        }

        float blendRate = Mathf.Max(1f, treeAnchorBlendSpeed);
        float factor = 1f - Mathf.Exp(-blendRate * Time.deltaTime);
        _smoothedWorldPos = Vector3.Lerp(_smoothedWorldPos, desiredPos, factor);
    }

    public void ConfigureForBossTree(Resources resources, BossTreeVisualController treeVisuals)
    {
        targetResources = resources;
        bossTreeVisuals = treeVisuals;
        wardenCombat = null;
        _isForceInvalid = false;
        _hasSmoothedPos = false;
    }

    public void ConfigureForWarden(Resources resources, WardenCombatController warden)
    {
        targetResources = resources;
        wardenCombat = warden;
        bossTreeVisuals = null;
        _isForceInvalid = false;
        _hasSmoothedPos = false;
    }

    public void ConfigureSimple(Transform anchor, Vector3 offset, Resources resources)
    {
        customLockAnchor = anchor;
        lockAnchorOffset = offset;
        targetResources = resources;
        bossTreeVisuals = null;
        wardenCombat = null;
        _isForceInvalid = false;
        _hasSmoothedPos = false;
    }

    public void SetForceInvalid(bool invalid)
    {
        _isForceInvalid = invalid;
    }

    public bool IsTargetValid()
    {
        if (_isForceInvalid == true)
        {
            return false;
        }

        if (isActiveAndEnabled == false || gameObject.activeInHierarchy == false)
        {
            return false;
        }

        if (targetResources != null && targetResources.IsDead() == true)
        {
            return false;
        }

        return true;
    }

    public Vector3 GetLockWorldPosition()
    {
        if (_hasSmoothedPos == true)
        {
            return _smoothedWorldPos;
        }

        return ComputeRawAnchorWorldPosition();
    }

    private Vector3 ComputeRawAnchorWorldPosition()
    {
        if (bossTreeVisuals != null)
        {
            if (bossTreeVisuals.IsStaggered == true && bossTreeVisuals.CorePivot != null)
            {
                return bossTreeVisuals.CorePivot.position;
            }

            if (bossTreeVisuals.TrunkAnchor != null)
            {
                return bossTreeVisuals.TrunkAnchor.position + (Vector3.up * treeStandingHeightOffset);
            }

            if (bossTreeVisuals.CorePivot != null)
            {
                return bossTreeVisuals.CorePivot.position;
            }
        }

        if (wardenCombat != null)
        {
            return wardenCombat.GetLockWorldPosition();
        }

        if (customLockAnchor != null)
        {
            return customLockAnchor.position + lockAnchorOffset;
        }

        return transform.position + lockAnchorOffset;
    }

    private void ResolveFallbackReferences()
    {
        if (targetResources == null)
        {
            targetResources = GetComponent<Resources>();
            if (targetResources == null)
            {
                targetResources = GetComponentInChildren<Resources>();
            }
        }

        if (bossTreeVisuals == null)
        {
            bossTreeVisuals = GetComponent<BossTreeVisualController>();
        }

        if (wardenCombat == null)
        {
            wardenCombat = GetComponent<WardenCombatController>();
        }
    }
}
