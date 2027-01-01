using UnityEngine;

public class PlayerThrowingAxePool
{
    public const int PoolSize = 4;
    public const float LaunchSpeed = 32.0f;
    public const float Gravity = -16.0f;
    public const float TossLoftDegrees = 3.5f;
    public const float SpinSpeedDegrees = 1080.0f;
    public const float HitSphereRadius = 0.24f;
    public const float MaxFlightSeconds = 3.0f;
    public const float EmbedHoldSeconds = 0.65f;

    private struct ActiveAxeSlot
    {
        public PlayerThrowingAxeVisualRefs Visuals;
        public PlayerCombat Owner;
        public Transform OwnerRoot;
        public LayerMask TargetLayers;
        public Vector3 Position;
        public Vector3 Velocity;
        public float SpinAngle;
        public float Damage;
        public float PoiseDamage;
        public float Lifetime;
        public float EmbedTimer;
        public bool IsActive;
        public bool IsEmbedded;
    }

    private readonly ActiveAxeSlot[] _slots = new ActiveAxeSlot[PoolSize];
    private readonly RaycastHit[] _castBuffer = new RaycastHit[12];
    private GameObject _poolRoot;
    private Material _trailMaterial;
    private Material[] _ownedFallbackMaterials;
    private int _nextSlotIndex;
    private bool _isInitialized;

    public void Initialize(Transform playerRoot)
    {
        if (_isInitialized == true && _poolRoot != null)
        {
            return;
        }

        Dispose();

        _poolRoot = new GameObject("PlayerThrowingAxePool");
        _trailMaterial = PlayerThrowingAxeBuilder.CreateTrailMaterial();

        Material woodMat;
        Material leatherMat;
        Material bronzeMat;
        Material steelMat;
        Material edgeMat;
        PlayerThrowingAxeBuilder.ResolveAxeMaterials(
            playerRoot, out woodMat, out leatherMat, out bronzeMat, out steelMat, out edgeMat, out _ownedFallbackMaterials
        );

        for (int i = 0; i < PoolSize; i++)
        {
            PlayerThrowingAxeVisualRefs visuals = PlayerThrowingAxeBuilder.BuildAxeVisualHierarchy(
                _poolRoot.transform, "ThrownAxe_" + i.ToString(),
                woodMat, leatherMat, bronzeMat, steelMat, edgeMat, _trailMaterial, true
            );
            visuals.RootObject.SetActive(false);

            ActiveAxeSlot slot = new ActiveAxeSlot();
            slot.Visuals = visuals;
            _slots[i] = slot;
        }

        _nextSlotIndex = 0;
        _isInitialized = true;
    }

    public void Launch(
        PlayerCombat owner, Vector3 startPosition, Vector3 aimDirection,
        float damage, float poiseDamage, LayerMask targetLayers)
    {
        if (owner == null)
        {
            return;
        }

        if (_isInitialized == false || _poolRoot == null)
        {
            Initialize(owner.transform);
        }

        Vector3 dir = aimDirection;
        if (dir.sqrMagnitude < 0.0001f)
        {
            dir = owner.transform.forward;
        }
        dir.Normalize();

        Vector3 loftedDir = ApplyTossLoft(dir, TossLoftDegrees);

        int slotIndex = AcquireSlotIndex();
        ActiveAxeSlot slot = _slots[slotIndex];
        slot.Owner = owner;
        slot.OwnerRoot = owner.transform;
        slot.TargetLayers = targetLayers;
        slot.Position = startPosition;
        slot.Velocity = loftedDir * LaunchSpeed;
        slot.SpinAngle = -25f;
        slot.Damage = damage;
        slot.PoiseDamage = poiseDamage;
        slot.Lifetime = 0f;
        slot.EmbedTimer = 0f;
        slot.IsActive = true;
        slot.IsEmbedded = false;

        if (slot.Visuals.RootObject != null)
        {
            slot.Visuals.RootObject.transform.position = slot.Position;
            slot.Visuals.RootObject.transform.rotation = Quaternion.LookRotation(loftedDir, Vector3.up);
            if (slot.Visuals.SpinPivot != null)
            {
                slot.Visuals.SpinPivot.localRotation = Quaternion.Euler(slot.SpinAngle, 0f, 0f);
            }
            slot.Visuals.RootObject.SetActive(true);
        }

        if (slot.Visuals.Trail != null)
        {
            slot.Visuals.Trail.Clear();
            slot.Visuals.Trail.emitting = true;
        }

        _slots[slotIndex] = slot;
    }

    public void Tick(float dt)
    {
        if (_isInitialized == false || dt <= 0f)
        {
            return;
        }

        for (int i = 0; i < PoolSize; i++)
        {
            if (_slots[i].IsActive == false)
            {
                continue;
            }

            if (_slots[i].IsEmbedded == true)
            {
                TickEmbeddedSlot(i, dt);
            }
            else
            {
                TickFlyingSlot(i, dt);
            }
        }
    }

    public void HideAll()
    {
        if (_isInitialized == false)
        {
            return;
        }

        for (int i = 0; i < PoolSize; i++)
        {
            DeactivateSlot(i);
        }
    }

    public void Dispose()
    {
        if (_poolRoot != null)
        {
            Object.Destroy(_poolRoot);
            _poolRoot = null;
        }

        if (_trailMaterial != null)
        {
            Object.Destroy(_trailMaterial);
            _trailMaterial = null;
        }

        PlayerThrowingAxeBuilder.DisposeMaterialArray(ref _ownedFallbackMaterials);
        _isInitialized = false;
    }

    private void TickEmbeddedSlot(int slotIndex, float dt)
    {
        ActiveAxeSlot slot = _slots[slotIndex];
        slot.EmbedTimer = slot.EmbedTimer - dt;
        _slots[slotIndex] = slot;
        if (slot.EmbedTimer <= 0f) { DeactivateSlot(slotIndex); }
    }

    private void TickFlyingSlot(int slotIndex, float dt)
    {
        ActiveAxeSlot slot = _slots[slotIndex];
        slot.Lifetime = slot.Lifetime + dt;
        if (slot.Lifetime >= MaxFlightSeconds)
        {
            DeactivateSlot(slotIndex);
            return;
        }

        Vector3 prevPos = slot.Position;
        slot.Velocity = slot.Velocity + (Vector3.up * (Gravity * dt));
        Vector3 nextPos = prevPos + (slot.Velocity * dt);
        Vector3 stepDelta = nextPos - prevPos;
        float stepDist = stepDelta.magnitude;

        if (stepDist > 0.0001f)
        {
            Vector3 stepDir = stepDelta / stepDist;
            RaycastHit closestHit;
            bool hitValid = TrySphereCastClosest(prevPos, stepDir, stepDist, slot.TargetLayers, slot.OwnerRoot, out closestHit);
            if (hitValid == true)
            {
                HandleImpact(slotIndex, slot, closestHit, stepDir);
                return;
            }
        }

        slot.Position = nextPos;
        slot.SpinAngle = slot.SpinAngle + (SpinSpeedDegrees * dt);

        if (slot.Visuals.RootObject != null)
        {
            slot.Visuals.RootObject.transform.position = slot.Position;
            if (slot.Velocity.sqrMagnitude > 0.01f)
            {
                slot.Visuals.RootObject.transform.rotation = Quaternion.LookRotation(slot.Velocity.normalized, Vector3.up);
            }
            if (slot.Visuals.SpinPivot != null)
            {
                slot.Visuals.SpinPivot.localRotation = Quaternion.Euler(slot.SpinAngle, 0f, 0f);
            }
        }

        _slots[slotIndex] = slot;
    }

    private bool TrySphereCastClosest(
        Vector3 origin, Vector3 direction, float distance,
        LayerMask targetLayers, Transform ownerRoot, out RaycastHit closestHit)
    {
        closestHit = new RaycastHit();
        int queryMask = targetLayers.value | Physics.DefaultRaycastLayers;
        int hitCount = Physics.SphereCastNonAlloc(
            origin, HitSphereRadius, direction, _castBuffer, distance, queryMask, QueryTriggerInteraction.Collide
        );

        bool found = false;
        float bestDistance = float.MaxValue;

        for (int i = 0; i < hitCount; i++)
        {
            RaycastHit candidate = _castBuffer[i];
            Collider col = candidate.collider;
            if (col == null)
            {
                continue;
            }

            if (ownerRoot != null && col.transform.IsChildOf(ownerRoot) == true)
            {
                continue;
            }

            if (col.isTrigger == true)
            {
                bool isDamageTrigger = col.GetComponentInParent<BossHurtbox>() != null
                    || col.GetComponentInParent<IDamageable>() != null;
                if (isDamageTrigger == false)
                {
                    continue;
                }
            }

            if (candidate.distance < bestDistance)
            {
                bestDistance = candidate.distance;
                closestHit = candidate;
                found = true;
            }
        }

        return found;
    }

    private void HandleImpact(int slotIndex, ActiveAxeSlot slot, RaycastHit hit, Vector3 travelDir)
    {
        Collider hitCollider = hit.collider;
        BossHurtbox hurtbox = hitCollider.GetComponent<BossHurtbox>();
        if (hurtbox == null)
        {
            hurtbox = hitCollider.GetComponentInParent<BossHurtbox>();
        }

        if (hurtbox != null)
        {
            bool applied = hurtbox.ApplyHit(slot.Damage, slot.PoiseDamage, PlayerAttackKind.Ranged);
            if (applied == true && slot.Owner != null)
            {
                slot.Owner.NotifyMeleeHitLanded(hit.point);
            }
            DeactivateSlot(slotIndex);
            return;
        }

        IDamageable damageable = hitCollider.GetComponentInParent<IDamageable>();
        if (damageable != null)
        {
            damageable.TakeDamage(slot.Damage);
            Resources targetResources = hitCollider.GetComponentInParent<Resources>();
            if (targetResources != null && slot.PoiseDamage > 0f)
            {
                targetResources.TakePoiseDamage(slot.PoiseDamage);
            }
            if (slot.Owner != null)
            {
                slot.Owner.NotifyMeleeHitLanded(hit.point);
            }
            DeactivateSlot(slotIndex);
            return;
        }

        // Static surface hit: embed blade-first into cavern rock or floor briefly
        slot.IsEmbedded = true;
        slot.EmbedTimer = EmbedHoldSeconds;
        slot.Position = hit.point - (travelDir * 0.14f);

        if (slot.Visuals.RootObject != null)
        {
            slot.Visuals.RootObject.transform.position = slot.Position;
            slot.Visuals.RootObject.transform.rotation = Quaternion.LookRotation(travelDir, Vector3.up);
            if (slot.Visuals.SpinPivot != null)
            {
                slot.Visuals.SpinPivot.localRotation = Quaternion.Euler(36f, 0f, 0f);
            }
        }

        if (slot.Visuals.Trail != null)
        {
            slot.Visuals.Trail.emitting = false;
        }

        _slots[slotIndex] = slot;
    }

    private void DeactivateSlot(int slotIndex)
    {
        ActiveAxeSlot slot = _slots[slotIndex];
        slot.IsActive = false;
        slot.IsEmbedded = false;
        slot.EmbedTimer = 0f;
        slot.Lifetime = 0f;
        if (slot.Visuals.Trail != null) { slot.Visuals.Trail.emitting = false; slot.Visuals.Trail.Clear(); }
        if (slot.Visuals.RootObject != null) { slot.Visuals.RootObject.SetActive(false); }
        _slots[slotIndex] = slot;
    }

    private int AcquireSlotIndex()
    {
        for (int i = 0; i < PoolSize; i++)
        {
            if (_slots[i].IsActive == false) { return i; }
        }
        int fallbackIndex = _nextSlotIndex;
        _nextSlotIndex = (_nextSlotIndex + 1) % PoolSize;
        DeactivateSlot(fallbackIndex);
        return fallbackIndex;
    }

    private Vector3 ApplyTossLoft(Vector3 direction, float loftDegrees)
    {
        Vector3 rightAxis = Vector3.Cross(Vector3.up, direction);
        if (rightAxis.sqrMagnitude < 0.0001f) { return direction; }
        rightAxis.Normalize();
        Quaternion loftRot = Quaternion.AngleAxis(-loftDegrees, rightAxis);
        return (loftRot * direction).normalized;
    }
}
