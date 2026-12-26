using System;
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

    private const float HeavyStartAngleX = -80f;
    private const float HeavyEndAngleX = 45f;
    private const float ChargedCubeScaleMultiplier = 1.4f;
    private const float CrosshairSize = 6f;

    private ReadInput _input;
    private PlayerStateMachine _stateMachine;
    private Resources _resources;

    private bool _swingRight = true;
    private readonly HashSet<IDamageable> _hitTargets = new HashSet<IDamageable>();
    private readonly Collider[] _hitboxResults = new Collider[16];

    private float _chargeTimer;
    private bool _isCharged;
    private Vector3 _cubeBaseScale;

    public float RangedChargeProgress
    {
        get
        {
            if (_stateMachine == null || _stateMachine.IsShooting == false)
            {
                return 0f;
            }

            if (chargeTime <= 0f)
            {
                return 1f;
            }

            return Mathf.Clamp01(_chargeTimer / chargeTime);
        }
    }

    public bool IsRangedCharged
    {
        get { return _isCharged; }
    }

    public float RangedRange
    {
        get { return rangedRange; }
    }

    public Transform WeaponPivot
    {
        get { return weaponPivot; }
    }

    public Transform BladeTransform
    {
        get { return blade; }
    }

    public Transform ChargeCubeTransform
    {
        get { return chargeCube; }
    }

    public event Action<Vector3, Vector3> OnRangedShotFired;

    private void Awake()
    {
        _input = GetComponent<ReadInput>();
        _stateMachine = GetComponent<PlayerStateMachine>();
        _resources = GetComponent<Resources>();

        if (blade != null)
        {
            blade.gameObject.SetActive(false);
        }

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
        _resources.OnDied += HandleDied;
        _stateMachine.OnStateChanged += HandleStateChanged;
    }

    private void OnDisable()
    {
        _input.OnLightAttackPressed -= HandleLightAttack;
        _input.OnHeavyAttackPressed -= HandleHeavyAttack;
        _input.OnShootPressed -= HandleShootPressed;
        _input.OnShootReleased -= HandleShootReleased;
        _resources.OnDied -= HandleDied;
        _stateMachine.OnStateChanged -= HandleStateChanged;
    }

    private void Update()
    {
        UpdateRangedCharge();
    }

    private void HandleStateChanged(PlayerState previousState, PlayerState newState)
    {
        if (newState == PlayerState.Staggered)
        {
            InterruptCombatActions();
        }
    }

    private void HandleDied()
    {
        InterruptCombatActions();
    }

    private void InterruptCombatActions()
    {
        StopAllCoroutines();
        _hitTargets.Clear();
        _chargeTimer = 0f;
        _isCharged = false;

        if (blade != null)
        {
            blade.gameObject.SetActive(false);
        }

        if (chargeCube != null)
        {
            chargeCube.gameObject.SetActive(false);
        }
    }

    private bool CanStartAttack()
    {
        if (_stateMachine.CanAttack == false)
        {
            return false;
        }

        if (_resources.HasStamina() == false)
        {
            return false;
        }

        return true;
    }

    private void HandleLightAttack()
    {
        if (CanStartAttack() == false)
        {
            return;
        }

        float startAngleY;
        float endAngleY;

        if (_swingRight == true)
        {
            startAngleY = -swingAngle;
            endAngleY = swingAngle;
            _swingRight = false;
        }
        else
        {
            startAngleY = swingAngle;
            endAngleY = -swingAngle;
            _swingRight = true;
        }

        Quaternion startRotation = Quaternion.Euler(0f, startAngleY, 0f);
        Quaternion endRotation = Quaternion.Euler(0f, endAngleY, 0f);

        StartCoroutine(MeleeSwingRoutine(
            damage,
            staminaCost,
            windupTime,
            activeTime,
            recoveryTime,
            startRotation,
            endRotation
        ));
    }

    private void HandleHeavyAttack()
    {
        if (CanStartAttack() == false)
        {
            return;
        }

        Quaternion startRotation = Quaternion.Euler(HeavyStartAngleX, 0f, 0f);
        Quaternion endRotation = Quaternion.Euler(HeavyEndAngleX, 0f, 0f);

        StartCoroutine(MeleeSwingRoutine(
            heavyDamage,
            heavyStaminaCost,
            heavyWindup,
            heavyActive,
            heavyRecovery,
            startRotation,
            endRotation
        ));
    }

    private IEnumerator MeleeSwingRoutine(
        float attackDamage,
        float attackStaminaCost,
        float windupDuration,
        float activeDuration,
        float recoveryDuration,
        Quaternion startRotation,
        Quaternion endRotation)
    {
        _stateMachine.SetState(PlayerState.Attacking);
        _resources.SpendStamina(attackStaminaCost);
        _hitTargets.Clear();

        weaponPivot.localRotation = startRotation;
        blade.gameObject.SetActive(true);

        yield return new WaitForSeconds(windupDuration);

        float elapsed = 0f;
        while (elapsed < activeDuration)
        {
            elapsed += Time.deltaTime;
            float progress = Mathf.Clamp01(elapsed / activeDuration);

            weaponPivot.localRotation = Quaternion.Slerp(startRotation, endRotation, progress);
            CheckHitbox(attackDamage);

            yield return null;
        }

        blade.gameObject.SetActive(false);

        yield return new WaitForSeconds(recoveryDuration);
        _stateMachine.SetState(PlayerState.Idle);
    }

    private void HandleShootPressed()
    {
        if (CanStartAttack() == false)
        {
            return;
        }

        _stateMachine.SetState(PlayerState.Shooting);
        _chargeTimer = 0f;
        _isCharged = false;

        if (chargeCube != null)
        {
            chargeCube.localScale = _cubeBaseScale;
            chargeCube.gameObject.SetActive(true);
        }
    }

    private void UpdateRangedCharge()
    {
        if (_stateMachine.IsShooting == false)
        {
            return;
        }

        if (_isCharged == true)
        {
            return;
        }

        _chargeTimer += Time.deltaTime;

        if (chargeCube != null)
        {
            float spinAmount = cubeSpinSpeed * Time.deltaTime;
            chargeCube.Rotate(Vector3.up * spinAmount, Space.Self);
        }

        if (_chargeTimer >= chargeTime)
        {
            _isCharged = true;

            if (chargeCube != null)
            {
                chargeCube.localScale = _cubeBaseScale * ChargedCubeScaleMultiplier;
            }
        }
    }

    private void HandleShootReleased()
    {
        if (_stateMachine.IsShooting == false)
        {
            return;
        }

        if (chargeCube != null)
        {
            chargeCube.gameObject.SetActive(false);
        }

        if (_isCharged == true)
        {
            _resources.SpendStamina(rangedStaminaCost);
            FireRaycast();
        }

        _stateMachine.SetState(PlayerState.Idle);
    }

    private void FireRaycast()
    {
        if (Camera.main == null)
        {
            return;
        }

        Vector3 screenCenter = new Vector3(0.5f, 0.5f, 0f);
        Ray ray = Camera.main.ViewportPointToRay(screenCenter);

        RaycastHit hit;
        bool hitSomething = Physics.Raycast(ray, out hit, rangedRange, targetLayers);

        Vector3 shotStart = transform.position + (Vector3.up * 0.25f);
        if (chargeCube != null)
        {
            shotStart = chargeCube.position;
        }

        Vector3 shotEnd = ray.origin + (ray.direction * rangedRange);
        if (hitSomething == true)
        {
            shotEnd = hit.point;
        }

        if (OnRangedShotFired != null)
        {
            OnRangedShotFired.Invoke(shotStart, shotEnd);
        }

        if (hitSomething == false)
        {
            return;
        }

        IDamageable target = hit.collider.GetComponentInParent<IDamageable>();

        if (target != null)
        {
            target.TakeDamage(rangedDamage);
        }
    }

    private void CheckHitbox(float attackDamage)
    {
        Vector3 halfExtents = blade.lossyScale * 0.5f;

        // Reuses _hitboxResults instead of creating a new array every frame; hitCount tells us how many slots are valid this frame
        int hitCount = Physics.OverlapBoxNonAlloc(blade.position, halfExtents, _hitboxResults, blade.rotation, targetLayers);

        for (int i = 0; i < hitCount; i++)
        {
            Collider col = _hitboxResults[i];

            bool isSelf = col.transform.root == transform;
            if (isSelf == false)
            {
                IDamageable target = col.GetComponentInParent<IDamageable>();

                if (target != null)
                {
                    bool alreadyHitThisSwing = _hitTargets.Contains(target);

                    if (alreadyHitThisSwing == false)
                    {
                        _hitTargets.Add(target);
                        target.TakeDamage(attackDamage);
                    }
                }
            }
        }
    }

    private void OnGUI()
    {
        if (_stateMachine.IsShooting == false)
        {
            return;
        }

        float halfSize = CrosshairSize * 0.5f;
        float posX = (Screen.width * 0.5f) - halfSize;
        float posY = (Screen.height * 0.5f) - halfSize;

        Rect crosshairRect = new Rect(posX, posY, CrosshairSize, CrosshairSize);
        GUI.Box(crosshairRect, GUIContent.none);
    }
}