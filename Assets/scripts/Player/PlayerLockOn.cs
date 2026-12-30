using System;
using UnityEngine;

[RequireComponent(typeof(ReadInput))]
[RequireComponent(typeof(PlayerStateMachine))]
public class PlayerLockOn : MonoBehaviour
{
    [Header("Targeting")]
    [SerializeField] private float maxLockDistance = 42f;
    [SerializeField] private float maxBreakDistance = 50f;
    [SerializeField] private float screenCenterBiasWeight = 2.4f;
    [SerializeField] private bool playLockAudio = true;

    private ReadInput _input;
    private PlayerStateMachine _stateMachine;
    private CameraHandler _cameraHandler;
    private Camera _cachedCamera;
    private LockOnTarget _currentTarget;
    private float _lockAcquireTime;

    public bool IsLockedOn
    {
        get
        {
            if (_currentTarget == null)
            {
                return false;
            }

            return _currentTarget.IsTargetValid();
        }
    }

    public LockOnTarget CurrentTarget
    {
        get { return _currentTarget; }
    }

    public float LockAcquireTime
    {
        get { return _lockAcquireTime; }
    }

    public event Action<LockOnTarget> OnLockOnChanged;

    private void Awake()
    {
        _input = GetComponent<ReadInput>();
        _stateMachine = GetComponent<PlayerStateMachine>();
    }

    private void Start()
    {
        if (BossSession.IsMenuShowcaseActive == true)
        {
            enabled = false;
            return;
        }

        ResolveCameraReferences();
    }

    private void OnEnable()
    {
        if (_input != null)
        {
            _input.OnLockOnPressed += HandleLockOnPressed;
        }
    }

    private void OnDisable()
    {
        if (_input != null)
        {
            _input.OnLockOnPressed -= HandleLockOnPressed;
        }

        ClearLockOn(false);
    }

    private void Update()
    {
        if (_currentTarget == null)
        {
            return;
        }

        if (ShouldBreakActiveLock() == true)
        {
            ClearLockOn(false);
        }
    }

    public bool TryAcquireLockOn()
    {
        if (CanToggleLockNow() == false)
        {
            return false;
        }

        LockOnTarget bestTarget = FindBestTarget();
        if (bestTarget == null)
        {
            return false;
        }

        SetLockedTarget(bestTarget, playLockAudio);
        return true;
    }

    public void ClearLockOn(bool playSound)
    {
        if (_currentTarget == null)
        {
            return;
        }

        _currentTarget = null;
        if (playSound == true && playLockAudio == true)
        {
            UiAudioService.PlayClick();
        }

        if (OnLockOnChanged != null)
        {
            OnLockOnChanged.Invoke(null);
        }
    }

    public bool TryGetLockWorldPosition(out Vector3 worldPosition)
    {
        if (IsLockedOn == false)
        {
            worldPosition = Vector3.zero;
            return false;
        }

        worldPosition = _currentTarget.GetLockWorldPosition();
        return true;
    }

    public bool TryGetHorizontalDirectionToTarget(Vector3 fromPosition, out Vector3 flatDirection)
    {
        Vector3 targetWorldPos;
        if (TryGetLockWorldPosition(out targetWorldPos) == false)
        {
            flatDirection = Vector3.zero;
            return false;
        }

        Vector3 toTarget = targetWorldPos - fromPosition;
        toTarget.y = 0f;
        if (toTarget.sqrMagnitude < 0.0004f)
        {
            flatDirection = Vector3.zero;
            return false;
        }

        flatDirection = toTarget.normalized;
        return true;
    }

    private void HandleLockOnPressed()
    {
        if (CanToggleLockNow() == false)
        {
            return;
        }

        if (IsLockedOn == true)
        {
            ClearLockOn(true);
            return;
        }

        TryAcquireLockOn();
    }

    private bool CanToggleLockNow()
    {
        if (BossSession.IsMenuShowcaseActive == true)
        {
            return false;
        }

        if (Time.timeScale <= 0.001f)
        {
            return false;
        }

        if (_stateMachine != null && _stateMachine.IsDead == true)
        {
            return false;
        }

        ResolveCameraReferences();
        if (_cameraHandler != null && _cameraHandler.IsCutsceneOverride == true)
        {
            return false;
        }

        return true;
    }

    private bool ShouldBreakActiveLock()
    {
        if (_currentTarget == null || _currentTarget.IsTargetValid() == false)
        {
            return true;
        }

        if (_stateMachine != null && _stateMachine.IsDead == true)
        {
            return true;
        }

        if (_cameraHandler != null && _cameraHandler.IsCutsceneOverride == true)
        {
            return true;
        }

        Vector3 targetPos = _currentTarget.GetLockWorldPosition();
        float maxBreakSqr = maxBreakDistance * maxBreakDistance;
        Vector3 delta = targetPos - transform.position;
        if (delta.sqrMagnitude > maxBreakSqr)
        {
            return true;
        }

        return false;
    }

    private LockOnTarget FindBestTarget()
    {
        ResolveCameraReferences();

        int count = LockOnTarget.GetActiveTargetCount();
        if (count <= 0)
        {
            return null;
        }

        float maxDist = Mathf.Max(1f, maxLockDistance);
        float maxDistSqr = maxDist * maxDist;

        LockOnTarget bestOnScreen = null;
        float bestOnScreenScore = float.MaxValue;

        LockOnTarget bestFallback = null;
        float bestFallbackDistSqr = float.MaxValue;

        for (int i = 0; i < count; i++)
        {
            LockOnTarget candidate = LockOnTarget.GetActiveTargetAt(i);
            if (candidate == null || candidate.IsTargetValid() == false)
            {
                continue;
            }

            Vector3 targetPos = candidate.GetLockWorldPosition();
            float distSqr = (targetPos - transform.position).sqrMagnitude;
            if (distSqr > maxDistSqr)
            {
                continue;
            }

            if (distSqr < bestFallbackDistSqr)
            {
                bestFallbackDistSqr = distSqr;
                bestFallback = candidate;
            }

            if (_cachedCamera != null)
            {
                Vector3 viewport = _cachedCamera.WorldToViewportPoint(targetPos);
                bool inFront = viewport.z > 0.25f;
                bool insideView = viewport.x >= 0.02f && viewport.x <= 0.98f
                    && viewport.y >= 0.02f && viewport.y <= 0.98f;

                if (inFront == true && insideView == true)
                {
                    float dx = viewport.x - 0.5f;
                    float dy = viewport.y - 0.5f;
                    float centerDist = Mathf.Sqrt((dx * dx) + (dy * dy));
                    float distNorm = Mathf.Sqrt(distSqr) / maxDist;
                    float score = (centerDist * screenCenterBiasWeight) + distNorm;

                    if (score < bestOnScreenScore)
                    {
                        bestOnScreenScore = score;
                        bestOnScreen = candidate;
                    }
                }
            }
        }

        if (bestOnScreen != null)
        {
            return bestOnScreen;
        }

        return bestFallback;
    }

    private void SetLockedTarget(LockOnTarget target, bool playSound)
    {
        _currentTarget = target;
        _lockAcquireTime = Time.unscaledTime;

        if (playSound == true)
        {
            UiAudioService.PlayWireSnap();
        }

        if (OnLockOnChanged != null)
        {
            OnLockOnChanged.Invoke(_currentTarget);
        }
    }

    private void ResolveCameraReferences()
    {
        if (_cameraHandler == null)
        {
            _cameraHandler = FindAnyObjectByType<CameraHandler>();
        }

        if (_cachedCamera == null)
        {
            if (_cameraHandler != null)
            {
                _cachedCamera = _cameraHandler.GetComponent<Camera>();
            }

            if (_cachedCamera == null)
            {
                _cachedCamera = Camera.main;
            }
        }
    }
}
