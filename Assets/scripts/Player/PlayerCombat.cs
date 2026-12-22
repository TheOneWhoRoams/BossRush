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
    [SerializeField] private LayerMask targetLayers = ~0;

    [Header("Light Attack")]
    [SerializeField] private float damage = 20f;
    [SerializeField] private float staminaCost = 20f;
    [SerializeField] private float windupTime = 0.12f;
    [SerializeField] private float activeTime = 0.18f;
    [SerializeField] private float recoveryTime = 0.15f;
    [SerializeField] private float swingAngle = 75f;

    [Header("Heavy Attack")]
    [SerializeField] private float heavyDamage = 45f;
    [SerializeField] private float heavyStaminaCost = 40f;
    [SerializeField] private float heavyWindup = 0.4f;
    [SerializeField] private float heavyActive = 0.2f;
    [SerializeField] private float heavyRecovery = 0.35f;

    [Header("Ranged Attack")]
    [SerializeField] private Transform chargeCube;
    [SerializeField] private float rangedDamage = 30f;
    [SerializeField] private float rangedStaminaCost = 25f;
    [SerializeField] private float chargeTime = 0.8f;
    [SerializeField] private float rangedRange = 50f;
    [SerializeField] private float cubeSpinSpeed = 360f;

    private ReadInput _input;
    private PlayerStateMachine _stateMachine;
    private Resources _resources;

    private bool _swingRight = true;
    private readonly HashSet<IDamageable> _hitTargets = new();

    private float _chargeTimer;
    private bool _isCharged;
    private Vector3 _cubeBaseScale;

    private void Awake()
    {
        _input = GetComponent<ReadInput>();
        _stateMachine = GetComponent<PlayerStateMachine>();
        _resources = GetComponent<Resources>();

        if (blade != null)
            blade.gameObject.SetActive(false);

        if (chargeCube != null)
        {
            _cubeBaseScale = chargeCube.localScale;
            chargeCube.gameObject.SetActive(false);
        }
    }

    private void OnEnable()
    {
        _input.OnLightAttackPressed += HandleLightAttack;
        _input.OnHeavyAttackPressed += HandleHeavyAttack;
        _input.OnShootPressed += HandleShootPressed;
        _input.OnShootReleased += HandleShootReleased;
    }

    private void OnDisable()
    {
        _input.OnLightAttackPressed -= HandleLightAttack;
        _input.OnHeavyAttackPressed -= HandleHeavyAttack;
        _input.OnShootPressed -= HandleShootPressed;
        _input.OnShootReleased -= HandleShootReleased;
    }

    private void Update()
    {
        if (!_stateMachine.IsShooting) return;

        if (!_isCharged)
        {
            _chargeTimer += Time.deltaTime;
            if (chargeCube != null)
                chargeCube.Rotate(Vector3.up * cubeSpinSpeed * Time.deltaTime, Space.Self);

            if (_chargeTimer >= chargeTime)
            {
                _isCharged = true;
                if (chargeCube != null)
                    chargeCube.localScale = _cubeBaseScale * 1.4f;
            }
        }
    }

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

        weaponPivot.localRotation = startRot;
        blade.gameObject.SetActive(true);
        yield return new WaitForSeconds(windupTime);

        float elapsed = 0f;
        while (elapsed < activeTime)
        {
            elapsed += Time.deltaTime;
            weaponPivot.localRotation = Quaternion.Slerp(startRot, endRot, Mathf.Clamp01(elapsed / activeTime));
            CheckHitbox(damage);
            yield return null;
        }

        blade.gameObject.SetActive(false);
        yield return new WaitForSeconds(recoveryTime);
        _stateMachine.SetState(PlayerState.Idle);
    }

    private void HandleHeavyAttack()
    {
        if (!_stateMachine.CanAttack || !_resources.HasStamina()) return;
        StartCoroutine(HeavyAttackRoutine());
    }

    private IEnumerator HeavyAttackRoutine()
    {
        _stateMachine.SetState(PlayerState.Attacking);
        _resources.SpendStamina(heavyStaminaCost);
        _hitTargets.Clear();

        Quaternion startRot = Quaternion.Euler(-80f, 0f, 0f);
        Quaternion endRot = Quaternion.Euler(45f, 0f, 0f);

        weaponPivot.localRotation = startRot;
        blade.gameObject.SetActive(true);
        yield return new WaitForSeconds(heavyWindup);

        float elapsed = 0f;
        while (elapsed < heavyActive)
        {
            elapsed += Time.deltaTime;
            weaponPivot.localRotation = Quaternion.Slerp(startRot, endRot, Mathf.Clamp01(elapsed / heavyActive));
            CheckHitbox(heavyDamage);
            yield return null;
        }

        blade.gameObject.SetActive(false);
        yield return new WaitForSeconds(heavyRecovery);
        _stateMachine.SetState(PlayerState.Idle);
    }

    private void HandleShootPressed()
    {
        if (!_stateMachine.CanAttack || !_resources.HasStamina()) return;

        _stateMachine.SetState(PlayerState.Shooting);
        _chargeTimer = 0f;
        _isCharged = false;

        if (chargeCube != null)
        {
            chargeCube.localScale = _cubeBaseScale;
            chargeCube.gameObject.SetActive(true);
        }
    }

    private void HandleShootReleased()
    {
        if (!_stateMachine.IsShooting) return;

        if (chargeCube != null)
            chargeCube.gameObject.SetActive(false);

        if (_isCharged)
        {
            _resources.SpendStamina(rangedStaminaCost);
            FireRaycast();
        }

        _stateMachine.SetState(PlayerState.Idle);
    }

    private void FireRaycast()
    {
        Ray ray = Camera.main.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
        if (Physics.Raycast(ray, out RaycastHit hit, rangedRange, targetLayers))
        {
            IDamageable target = hit.collider.GetComponentInParent<IDamageable>();
            if (target != null)
                target.TakeDamage(rangedDamage);
           
        }
    }

    private void CheckHitbox(float dmg)
    {
        Vector3 halfExtents = blade.lossyScale * 0.5f;
        Collider[] hits = Physics.OverlapBox(blade.position, halfExtents, blade.rotation, targetLayers);

        foreach (Collider col in hits)
        {
            if (col.transform.root == transform) continue;

            IDamageable target = col.GetComponentInParent<IDamageable>();
            if (target != null && _hitTargets.Add(target))
                target.TakeDamage(dmg);
        }
    }

    private void OnGUI()
    {
        if (!_stateMachine.IsShooting) return;
        GUI.Box(new Rect(Screen.width * 0.5f - 3f, Screen.height * 0.5f - 3f, 6f, 6f), GUIContent.none);
    }
}