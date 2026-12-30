using UnityEngine;
using UnityEngine.InputSystem;

public class CameraHandler : MonoBehaviour
{
    [SerializeField] private Transform target;
    [SerializeField] private Vector3 cameraOffset = new Vector3(0f, 1.5f, 0f);
    [SerializeField] private float distance = 5f;
    [SerializeField] private float sensitivity = 0.15f;

    [Header("Aiming")]
    [SerializeField] private Vector3 aimOffset = new Vector3(0.75f, 1.5f, 0f);
    [SerializeField] private float aimDistance = 3f;
    [SerializeField] private float aimLerpSpeed = 10f;

    [Header("Lock-On")]
    [SerializeField] private Vector3 lockOffset = new Vector3(0f, 1.25f, 0f);
    [SerializeField] private float lockDistance = 5.6f;
    [SerializeField] private float lockYawFollowSpeed = 10.5f;
    [SerializeField] private float lockPitchFollowSpeed = 7.5f;
    [SerializeField] private float lockNearPitch = 15f;
    [SerializeField] private float lockFarPitch = 8f;
    [SerializeField] private float lockNearRange = 4f;
    [SerializeField] private float lockFarRange = 18f;

    [Header("Wall Collision")]
    [SerializeField] private LayerMask cameraCollisionLayers = ~0;
    [SerializeField] private float cameraCollisionRadius = 0.35f;
    [SerializeField] private float cameraWallPadding = 0.25f;
    [SerializeField] private float minCameraDistance = 1.25f;

    private const float MinPitch = -42f;
    private const float MaxPitch = 65f;

    private float _yaw;
    private float _pitch = 15f;

    private ReadInput _input;
    private PlayerStateMachine _stateMachine;
    private PlayerLockOn _lockOn;
    private readonly CameraLockOnHelper _lockOnHelper = new CameraLockOnHelper();

    private Vector3 _currentOffset;
    private float _currentDistance;
    private InputAction _cursorUnlockAction;
    private bool _isAltHeld;
    private bool _isForceCursorUnlocked;
    private bool _isCursorUnlocked;
    private bool _isCutsceneOverride;
    private readonly RaycastHit[] _wallHitBuffer = new RaycastHit[8];

    public Transform Target
    {
        get { return target; }
    }

    public Vector3 DefaultOffset
    {
        get { return cameraOffset; }
    }

    public float DefaultDistance
    {
        get { return distance; }
    }

    public bool IsCutsceneOverride
    {
        get { return _isCutsceneOverride; }
    }

    private void Awake()
    {
        _cursorUnlockAction = new InputAction("UnlockCursor", InputActionType.Button);
        _cursorUnlockAction.AddBinding("<Keyboard>/leftAlt");
        _cursorUnlockAction.AddBinding("<Keyboard>/rightAlt");
    }

    private void OnEnable()
    {
        if (_cursorUnlockAction != null)
        {
            _cursorUnlockAction.performed += HandleCursorUnlockPressed;
            _cursorUnlockAction.canceled += HandleCursorUnlockReleased;
            _cursorUnlockAction.Enable();
        }
    }

    private void OnDisable()
    {
        if (_cursorUnlockAction != null)
        {
            _cursorUnlockAction.performed -= HandleCursorUnlockPressed;
            _cursorUnlockAction.canceled -= HandleCursorUnlockReleased;
            _cursorUnlockAction.Disable();
        }

        _isAltHeld = false;
        _isForceCursorUnlocked = false;
        _isCursorUnlocked = false;
        _isCutsceneOverride = false;
    }

    private void OnDestroy()
    {
        if (_cursorUnlockAction != null)
        {
            _cursorUnlockAction.Dispose();
            _cursorUnlockAction = null;
        }
    }

    private void Start()
    {
        if (BossSession.IsMenuShowcaseActive == true)
        {
            enabled = false;
            return;
        }

        SetCursorLocked(true);

        _currentOffset = cameraOffset;
        _currentDistance = distance;

        if (target != null)
        {
            _input = target.GetComponent<ReadInput>();
            _stateMachine = target.GetComponent<PlayerStateMachine>();
            _lockOn = target.GetComponent<PlayerLockOn>();
        }

        GameSettingsService.ApplyAllSavedSettings(this);
    }

    private void LateUpdate()
    {
        if (_isCutsceneOverride == true)
        {
            return;
        }

        if (target == null || _input == null)
        {
            return;
        }

        if (_lockOn == null)
        {
            _lockOn = target.GetComponent<PlayerLockOn>();
        }

        bool isLockCameraActive = IsLockCameraActive();
        if (IsPlayerDead() == false && _isCursorUnlocked == false)
        {
            if (isLockCameraActive == true)
            {
                UpdateLockedCameraAngles();
            }
            else
            {
                UpdateCameraAngles();
            }
        }

        UpdateAimZoom(isLockCameraActive);
        UpdateCameraPosition();
    }

    public void SetSensitivity(float newSensitivity)
    {
        sensitivity = Mathf.Clamp(newSensitivity, GameSettingsService.MinMouseSensitivity, GameSettingsService.MaxMouseSensitivity);
    }

    public void SetCutsceneOverride(bool active)
    {
        _isCutsceneOverride = active;
    }

    public void SnapAnglesToTransform(Transform camTransform)
    {
        if (camTransform == null)
        {
            return;
        }

        Vector3 euler = camTransform.eulerAngles;
        float normalizedPitch = euler.x;
        if (normalizedPitch > 180f)
        {
            normalizedPitch = normalizedPitch - 360f;
        }

        _yaw = euler.y;
        _pitch = Mathf.Clamp(normalizedPitch, MinPitch, MaxPitch);
        _currentDistance = distance;
        _currentOffset = cameraOffset;
    }

    public void SetForceCursorUnlocked(bool forceUnlocked)
    {
        _isForceCursorUnlocked = forceUnlocked;
        ApplyCursorLockState();
    }

    private void HandleCursorUnlockPressed(InputAction.CallbackContext context)
    {
        _isAltHeld = true;
        ApplyCursorLockState();
    }

    private void HandleCursorUnlockReleased(InputAction.CallbackContext context)
    {
        _isAltHeld = false;
        ApplyCursorLockState();
    }

    private void ApplyCursorLockState()
    {
        bool shouldUnlock = _isAltHeld == true || _isForceCursorUnlocked == true;
        SetCursorLocked(shouldUnlock == false);
    }

    private void SetCursorLocked(bool isLocked)
    {
        if (isLocked == true)
        {
            _isCursorUnlocked = false;
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
        else
        {
            _isCursorUnlocked = true;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }

    private bool IsPlayerDead()
    {
        if (_stateMachine == null)
        {
            return false;
        }

        return _stateMachine.IsDead;
    }

    private bool IsAiming()
    {
        if (_stateMachine == null)
        {
            return false;
        }

        return _stateMachine.IsShooting;
    }

    private bool IsLockCameraActive()
    {
        if (_lockOn == null || _lockOn.IsLockedOn == false)
        {
            return false;
        }

        // Manual fine-aim override while holding R so player can snipe the exposed Core
        if (IsAiming() == true)
        {
            return false;
        }

        return true;
    }

    private void UpdateCameraAngles()
    {
        _yaw += _input.LookInput.x * sensitivity;
        _pitch -= _input.LookInput.y * sensitivity;
        _pitch = Mathf.Clamp(_pitch, MinPitch, MaxPitch);
    }

    private void UpdateLockedCameraAngles()
    {
        CameraLockOnConfig config = new CameraLockOnConfig(
            lockYawFollowSpeed, lockPitchFollowSpeed, lockNearPitch, lockFarPitch,
            lockNearRange, lockFarRange, MinPitch, MaxPitch
        );
        _lockOnHelper.StepLockedAngles(target, _currentOffset, _lockOn, config, Time.deltaTime, ref _yaw, ref _pitch);
    }

    private void UpdateAimZoom(bool isLockCameraActive)
    {
        Vector3 desiredOffset;
        float desiredDistance;

        if (IsAiming() == true)
        {
            desiredOffset = aimOffset;
            desiredDistance = aimDistance;
        }
        else if (isLockCameraActive == true)
        {
            desiredOffset = lockOffset;
            desiredDistance = lockDistance;
        }
        else
        {
            desiredOffset = cameraOffset;
            desiredDistance = distance;
        }

        float blendStep = aimLerpSpeed * Time.deltaTime;
        _currentOffset = Vector3.Lerp(_currentOffset, desiredOffset, blendStep);
        _currentDistance = Mathf.Lerp(_currentDistance, desiredDistance, blendStep);
    }

    private void UpdateCameraPosition()
    {
        // Horizontal rotation only, so the shoulder offset stays to the player's right when looking up/down
        Quaternion horizontalRotation = Quaternion.Euler(0f, _yaw, 0f);
        Vector3 rotatedOffset = horizontalRotation * _currentOffset;
        Vector3 focusPoint = target.position + rotatedOffset;

        // Full rotation gives the camera's look direction; stepping backwards places the camera behind the focus point
        Quaternion fullRotation = Quaternion.Euler(_pitch, _yaw, 0f);
        Vector3 lookDirection = fullRotation * Vector3.forward;
        float resolvedDistance = ResolveWallClippedDistance(focusPoint, -lookDirection, _currentDistance);

        transform.position = focusPoint - (lookDirection * resolvedDistance);
        transform.LookAt(focusPoint);
    }

    private float ResolveWallClippedDistance(Vector3 focusPoint, Vector3 backwardDirection, float desiredDistance)
    {
        if (desiredDistance <= minCameraDistance)
        {
            return desiredDistance;
        }

        int hitCount = Physics.SphereCastNonAlloc(
            focusPoint,
            cameraCollisionRadius,
            backwardDirection,
            _wallHitBuffer,
            desiredDistance,
            cameraCollisionLayers,
            QueryTriggerInteraction.Ignore
        );

        float closestDistance = desiredDistance;
        for (int i = 0; i < hitCount; i++)
        {
            RaycastHit hit = _wallHitBuffer[i];
            if (hit.collider == null)
            {
                continue;
            }

            if (target != null && hit.collider.transform.root == target.root)
            {
                continue;
            }

            if (hit.collider.GetComponentInParent<BossBrain>() != null)
            {
                continue;
            }

            float safeDistance = hit.distance - cameraWallPadding;
            if (safeDistance < closestDistance)
            {
                closestDistance = safeDistance;
            }
        }

        if (closestDistance < minCameraDistance)
        {
            closestDistance = minCameraDistance;
        }

        return closestDistance;
    }
}