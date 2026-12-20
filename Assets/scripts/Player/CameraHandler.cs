using UnityEngine;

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

    private float _yaw;
    private float _pitch = 15f;
    private ReadInput _input;
    private PlayerStateMachine _stateMachine;

    private Vector3 _currentOffset;
    private float _currentDistance;

    private void Start()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        _currentOffset = cameraOffset;
        _currentDistance = distance;

        if (target != null)
        {
            _input = target.GetComponent<ReadInput>();
            _stateMachine = target.GetComponent<PlayerStateMachine>();
        }
    }

    private void LateUpdate()
    {
        if (target == null || _input == null) return;

        _yaw += _input.LookInput.x * sensitivity;
        _pitch -= _input.LookInput.y * sensitivity;
        _pitch = Mathf.Clamp(_pitch, -25f, 65f);

        bool shooting = _stateMachine != null && _stateMachine.IsShooting;
        _currentOffset = Vector3.Lerp(_currentOffset, shooting ? aimOffset : cameraOffset, aimLerpSpeed * Time.deltaTime);
        _currentDistance = Mathf.Lerp(_currentDistance, shooting ? aimDistance : distance, aimLerpSpeed * Time.deltaTime);

        Quaternion rotation = Quaternion.Euler(_pitch, _yaw, 0f);
        Quaternion yawOnly = Quaternion.Euler(0f, _yaw, 0f);
        Vector3 focusPoint = target.position + (yawOnly * _currentOffset);

        transform.position = focusPoint - (rotation * Vector3.forward * _currentDistance);
        transform.LookAt(focusPoint);
    }
}