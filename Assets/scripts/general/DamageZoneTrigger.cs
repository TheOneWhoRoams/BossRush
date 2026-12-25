
using UnityEngine;

[RequireComponent(typeof(Collider))]
public class DamageZoneTrigger : MonoBehaviour
{
    [Header("Damage Settings")]
    [SerializeField] private float damageAmount = 15f;
    [SerializeField] private float damageInterval = 3f;
    [SerializeField] private bool damageOnEnter = true;

    [Header("Target Filter")]
    [SerializeField] private string playerTag = "Player";

    private Collider _triggerCollider;
    private Collider _trackedCollider;
    private IDamageable _trackedTarget;
    private float _damageTimer;

    private void Awake()
    {
        _triggerCollider = GetComponent<Collider>();

        if (_triggerCollider != null)
        {
            _triggerCollider.isTrigger = true;
        }
    }

    private void OnDisable()
    {
        ClearTrackedTarget();
    }

    private void Update()
    {
        UpdateDamageTimer();
    }

    private void OnTriggerEnter(Collider other)
    {
        if (IsValidPlayerCollider(other) == false)
        {
            return;
        }

        if (other == _trackedCollider)
        {
            return;
        }

        IDamageable damageable = other.GetComponentInParent<IDamageable>();

        if (damageable == null)
        {
            return;
        }

        _trackedCollider = other;
        _trackedTarget = damageable;
        _damageTimer = 0f;

        if (damageOnEnter == true)
        {
            ApplyDamage();
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other != _trackedCollider)
        {
            return;
        }

        ClearTrackedTarget();
    }

    private bool IsValidPlayerCollider(Collider other)
    {
        if (other == null)
        {
            return false;
        }

        if (other.CompareTag(playerTag) == false)
        {
            return false;
        }

        return true;
    }

    private void UpdateDamageTimer()
    {
        if (_trackedTarget == null)
        {
            return;
        }

        if (damageInterval <= 0f)
        {
            return;
        }

        if (_trackedCollider == null)
        {
            ClearTrackedTarget();
            return;
        }

        if (_trackedCollider.enabled == false)
        {
            ClearTrackedTarget();
            return;
        }

        if (_trackedCollider.gameObject.activeInHierarchy == false)
        {
            ClearTrackedTarget();
            return;
        }

        _damageTimer = _damageTimer + Time.deltaTime;

        if (_damageTimer >= damageInterval)
        {
            _damageTimer = _damageTimer - damageInterval;
            ApplyDamage();
        }
    }

    private void ApplyDamage()
    {
        if (_trackedTarget == null)
        {
            return;
        }

        _trackedTarget.TakeDamage(damageAmount);
    }

    private void ClearTrackedTarget()
    {
        _trackedCollider = null;
        _trackedTarget = null;
        _damageTimer = 0f;
    }
}
