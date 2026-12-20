using UnityEngine;
using System.Collections;

[RequireComponent(typeof(CharacterController))]
[RequireComponent(typeof(ReadInput))]
[RequireComponent(typeof(PlayerStateMachine))]
public class PlayerMotor : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform cameraTransform;
    [SerializeField] private Transform visualModel;

    [Header("Roll")]
    [SerializeField] private float rollSpeed = 10f;
    [SerializeField] private float rollDuration = 0.45f;
    [SerializeField] private float iFrameDuration = 0.3f;
    [SerializeField] private float rollStaminaCost = 25f;

    [Header("Movement")]
    [SerializeField] private float shootMoveSpeed = 2.5f;
    [SerializeField] private float moveSpeed = 6f;
    [SerializeField] private float rotationSpeed = 12f;

    [Header("Jump & Gravity")]
    [SerializeField] private float jumpHeight = 1.5f;
    [SerializeField] private float horizontalJumpForce = 7f;
    [SerializeField] private float gravity = -20f;

    private Resources _resources;
    private CharacterController _controller;
    private ReadInput _input;
    private PlayerStateMachine _stateMachine;

    private Vector3 _airVelocity;
    private float _verticalVelocity;

    private void Awake()
    {
        _resources = GetComponent<Resources>();
        _controller = GetComponent<CharacterController>();
        _input = GetComponent<ReadInput>();
        _stateMachine = GetComponent<PlayerStateMachine>();

        if (cameraTransform == null && Camera.main != null)
            cameraTransform = Camera.main.transform;
    }

    private void OnEnable()
    {
        _input.OnJumpPressed += HandleJump;
        _input.OnRollPressed += HandleRoll;
    }

    private void OnDisable()
    {
        _input.OnJumpPressed -= HandleJump;
        _input.OnRollPressed -= HandleRoll;
    }

    private void Update()
    {
        HandleGravity();

        if (_stateMachine.CurrentState == PlayerState.Airborne)
        {
            Vector3 finalVelocity = _airVelocity;
            finalVelocity.y = _verticalVelocity;
            _controller.Move(finalVelocity * Time.deltaTime);

            if (_controller.isGrounded && _verticalVelocity <= 0f)
            {
                _airVelocity = Vector3.zero;
                _stateMachine.SetState(PlayerState.Idle);
            }
            return;
        }
        if (_stateMachine.IsShooting)
        {
            Vector3 moveDir = GetCameraRelativeMoveDir();

            Vector3 camForward = cameraTransform.forward;
            camForward.y = 0f;
            if (camForward.sqrMagnitude > 0.01f)
            {
                Quaternion targetRot = Quaternion.LookRotation(camForward);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, rotationSpeed * Time.deltaTime);
            }

            Vector3 finalVelocity = moveDir * shootMoveSpeed;
            finalVelocity.y = _verticalVelocity;
            _controller.Move(finalVelocity * Time.deltaTime);
            return;
        }
        if (_stateMachine.CanMoveXZ)
            HandleGroundMovement();
    }
    private void HandleRoll()
    {
        if (!_stateMachine.CanRoll || !_controller.isGrounded || !_resources.HasStamina()) return;

        Vector3 rollDir = GetCameraRelativeMoveDir();
        if (rollDir.sqrMagnitude < 0.01f)
            rollDir = transform.forward; // Roll forward if no WASD input

        transform.rotation = Quaternion.LookRotation(rollDir);
        StartCoroutine(RollRoutine(rollDir.normalized));
    }

    private IEnumerator RollRoutine(Vector3 rollDir)
    {
        _stateMachine.SetState(PlayerState.Rolling);
        _resources.SpendStamina(rollStaminaCost);
        _resources.IsInvulnerable = true;

        float elapsed = 0f;
        while (elapsed < rollDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / rollDuration);

            if (elapsed >= iFrameDuration)
                _resources.IsInvulnerable = false;

            Vector3 velocity = rollDir * rollSpeed;
            velocity.y = _verticalVelocity;
            _controller.Move(velocity * Time.deltaTime);

            if (visualModel != null)
                visualModel.localRotation = Quaternion.Euler(360f * t, 0f, 0f);

            yield return null;
        }

        _resources.IsInvulnerable = false;
        if (visualModel != null)
            visualModel.localRotation = Quaternion.identity;

        _stateMachine.SetState(PlayerState.Idle);
    }
    private void HandleGroundMovement()
    {
        Vector3 moveDir = GetCameraRelativeMoveDir();

        if (moveDir.sqrMagnitude > 0.01f)
        {
            _stateMachine.SetState(PlayerState.Moving);
            Quaternion targetRot = Quaternion.LookRotation(moveDir);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, rotationSpeed * Time.deltaTime);
        }
        else
        {
            _stateMachine.SetState(PlayerState.Idle);
        }

        Vector3 finalVelocity = moveDir * moveSpeed;
        finalVelocity.y = _verticalVelocity;
        _controller.Move(finalVelocity * Time.deltaTime);
    }

    private void HandleGravity()
    {
        if (_controller.isGrounded && _verticalVelocity < 0f)
            _verticalVelocity = -2f;

        _verticalVelocity += gravity * Time.deltaTime;
    }

    private void HandleJump()
    {
        if (!_stateMachine.CanJump || !_controller.isGrounded) return;

        Vector3 moveDir = GetCameraRelativeMoveDir();
        _airVelocity = moveDir * horizontalJumpForce;
        _verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);

        _stateMachine.SetState(PlayerState.Airborne);
    }

    private Vector3 GetCameraRelativeMoveDir()
    {
        Vector2 moveInput = _input.MoveInput;
        Vector3 camForward = cameraTransform.forward;
        Vector3 camRight = cameraTransform.right;
        camForward.y = 0f;
        camRight.y = 0f;

        Vector3 dir = camForward.normalized * moveInput.y + camRight.normalized * moveInput.x;
        return Vector3.ClampMagnitude(dir, 1f);
    }
}