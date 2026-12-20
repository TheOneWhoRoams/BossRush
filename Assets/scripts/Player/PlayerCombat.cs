using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(ReadInput))]
[RequireComponent(typeof(PlayerStateMachine))]
[RequireComponent(typeof(Resources))]
public class PlayerCombat : MonoBehaviour
{
    [Header("Weapon Setup")]
    [SerializeField] private Transform weaponPivot;
    [SerializeField] private Transform blade;
    [SerializeField] private LayerMask targetLayers = ~0; // Everything by default

    [Header("Light Attack")]
    [SerializeField] private float damage = 20f;
    [SerializeField] private float staminaCost = 20f;
    [SerializeField] private float windupTime = 0.12f;
    [SerializeField] private float activeTime = 0.18f;
    [SerializeField] private float recoveryTime = 0.15f;
    [SerializeField] private float swingAngle = 75f;

    private ReadInput _input;
    private PlayerStateMachine _stateMachine;
    private Resources _resources;

    private bool _swingRight = true;
    private readonly HashSet<IDamageable> _hitTargets = new();

    private void Awake()
    {
        _input = GetComponent<ReadInput>();
        _stateMachine = GetComponent<PlayerStateMachine>();
        _resources = GetComponent<Resources>();

        if (blade != null)
            blade.gameObject.SetActive(false);
    }

    private void OnEnable() => _input.OnLightAttackPressed += HandleLightAttack;
    private void OnDisable() => _input.OnLightAttackPressed -= HandleLightAttack;

    private void HandleLightAttack()
    {
        if (!_stateMachine.CanAttack || !_resources.HasStamina()) return;

        StartCoroutine(LightAttackRoutine());
    }

    private IEnumerator LightAttackRoutine()
    {
        _stateMachine.SetState(PlayerState.Attacking);
        _resources.SpendStamina(staminaCost);
        _hitTargets.Clear();

        float startY = _swingRight ? -swingAngle : swingAngle;
        float endY = _swingRight ? swingAngle : -swingAngle;
        _swingRight = !_swingRight;

        Quaternion startRot = Quaternion.Euler(0f, startY, 0f);
        Quaternion endRot = Quaternion.Euler(0f, endY, 0f);

        // 1. Windup: snap blade to starting side so the player sees the telegraph
        weaponPivot.localRotation = startRot;
        blade.gameObject.SetActive(true);
        yield return new WaitForSeconds(windupTime);

        // 2. Active: sweep pivot and check hitbox every frame
        float elapsed = 0f;
        while (elapsed < activeTime)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / activeTime);
            weaponPivot.localRotation = Quaternion.Slerp(startRot, endRot, t);

            CheckHitbox();
            yield return null;
        }

        // 3. Recovery: hide blade, stay locked until recovery finishes
        blade.gameObject.SetActive(false);
        yield return new WaitForSeconds(recoveryTime);

        _stateMachine.SetState(PlayerState.Idle);
    }

    private void CheckHitbox()
    {
        Vector3 halfExtents = blade.lossyScale * 0.5f;
        Collider[] hits = Physics.OverlapBox(blade.position, halfExtents, blade.rotation, targetLayers);

        foreach (Collider col in hits)
        {
            if (col.transform.root == transform) continue; // Ignore self

            if (col.TryGetComponent(out IDamageable target) && _hitTargets.Add(target))
            {
                target.TakeDamage(damage);
            }
        }
    }
}