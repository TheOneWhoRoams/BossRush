using System;
using UnityEngine;

public class TutorialTargetCrystal : MonoBehaviour, IDamageable
{
    private const float SpinSpeedDeg = 55f;
    private const float BobAmplitude = 0.16f;
    private const float BobFrequency = 2.4f;
    private const float FlashDuration = 0.22f;

    private PlayerCombat _playerCombat;
    private Transform _playerTransform;
    private Transform _visualRoot;
    private Material _crystalMaterial;
    private Color _baseColor;
    private Color _flashColor = Color.white;
    private Vector3 _anchorPosition;
    private float _flashTimer;
    private bool _isFlashing;
    private float _age;
    private bool _isShattered;
    private LockOnTarget _lockOnTarget;

    public event Action<bool, bool, bool> OnCrystalHit;

    public void Initialize(PlayerCombat playerCombat, Transform playerTransform, Vector3 startPos, Color baseColor)
    {
        _playerCombat = playerCombat;
        _playerTransform = playerTransform;
        _anchorPosition = startPos;
        _baseColor = baseColor;
        transform.position = startPos;

        BuildVisuals();

        _lockOnTarget = GetComponent<LockOnTarget>();
        if (_lockOnTarget == null)
        {
            _lockOnTarget = gameObject.AddComponent<LockOnTarget>();
        }
        _lockOnTarget.ConfigureSimple(transform, Vector3.zero, null);
    }

    public void SetTargetPosition(Vector3 newPos, Color newColor)
    {
        _anchorPosition = newPos;
        _baseColor = newColor;
        if (_crystalMaterial != null && _isFlashing == false)
        {
            _crystalMaterial.color = newColor;
        }
    }

    public void TriggerShatter()
    {
        _isShattered = true;
        if (_lockOnTarget != null)
        {
            _lockOnTarget.SetForceInvalid(true);
        }
        Collider col = GetComponent<Collider>();
        if (col != null)
        {
            col.enabled = false;
        }
    }

    public void TakeDamage(float amount)
    {
        if (_isShattered == true)
        {
            return;
        }

        bool isLight = false;
        bool isChargedHeavy = false;
        bool isRanged = false;

        if (_playerCombat != null && _playerCombat.ActiveMeleePhase != PlayerMeleePhase.None)
        {
            if (_playerCombat.ActiveAttackKind == PlayerAttackKind.Light)
            {
                isLight = true;
            }
            else if (_playerCombat.ActiveAttackKind == PlayerAttackKind.OverheadHeavy)
            {
                if (_playerCombat.HeavyChargeProgress >= 0.40f)
                {
                    isChargedHeavy = true;
                }
            }
        }
        else
        {
            float dist = 10f;
            if (_playerTransform != null)
            {
                dist = Vector3.Distance(_playerTransform.position, transform.position);
            }
            if (dist >= 3.2f)
            {
                isRanged = true;
            }
            else
            {
                isLight = true;
            }
        }

        _flashTimer = FlashDuration;
        _isFlashing = true;
        if (isChargedHeavy == true)
        {
            _flashColor = new Color(1.0f, 0.86f, 0.30f, 1f);
        }
        else
        {
            _flashColor = Color.white;
        }

        if (OnCrystalHit != null)
        {
            OnCrystalHit.Invoke(isLight, isChargedHeavy, isRanged);
        }
    }

    private void Update()
    {
        float dt = Time.deltaTime;
        _age = _age + dt;

        if (_isShattered == true)
        {
            transform.localScale = Vector3.Lerp(transform.localScale, Vector3.zero, dt * 10f);
            if (_visualRoot != null)
            {
                _visualRoot.Rotate(Vector3.up, SpinSpeedDeg * 6f * dt, Space.World);
            }
            return;
        }

        transform.position = Vector3.Lerp(transform.position, _anchorPosition, dt * 5f);

        if (_visualRoot != null)
        {
            float bob = Mathf.Sin(_age * BobFrequency) * BobAmplitude;
            _visualRoot.localPosition = new Vector3(0f, bob, 0f);
            _visualRoot.Rotate(Vector3.up, SpinSpeedDeg * dt, Space.World);
        }

        if (_crystalMaterial != null && _isFlashing == true)
        {
            if (_flashTimer > 0f)
            {
                _flashTimer = _flashTimer - dt;
                float t = Mathf.Clamp01(_flashTimer / FlashDuration);
                _crystalMaterial.color = Color.Lerp(_baseColor, _flashColor, t);
            }
            else
            {
                _isFlashing = false;
                _crystalMaterial.color = _baseColor;
            }
        }
    }

    private void OnDestroy()
    {
        if (_crystalMaterial != null)
        {
            Destroy(_crystalMaterial);
            _crystalMaterial = null;
        }
    }

    private void BuildVisuals()
    {
        int enemyLayer = LayerMask.NameToLayer("enemy");
        if (enemyLayer < 0)
        {
            enemyLayer = 6;
        }
        gameObject.layer = enemyLayer;

        SphereCollider hitSphere = gameObject.AddComponent<SphereCollider>();
        hitSphere.radius = 1.25f;
        hitSphere.isTrigger = false;

        GameObject visualObj = new GameObject("CrystalMesh");
        visualObj.layer = enemyLayer;
        visualObj.transform.SetParent(transform, false);
        _visualRoot = visualObj.transform;

        Shader unlitShader = Shader.Find("Universal Render Pipeline/Unlit");
        if (unlitShader == null)
        {
            unlitShader = Shader.Find("Unlit/Color");
        }
        _crystalMaterial = new Material(unlitShader);
        _crystalMaterial.color = _baseColor;

        CreateCrystalPart(
            "CrystalCore",
            PrimitiveType.Cube,
            enemyLayer,
            new Vector3(0.82f, 1.45f, 0.82f),
            Quaternion.Euler(24f, 45f, 24f)
        );

        CreateCrystalPart(
            "CrystalHalo",
            PrimitiveType.Cylinder,
            enemyLayer,
            new Vector3(1.45f, 0.05f, 1.45f),
            Quaternion.Euler(18f, 0f, 12f)
        );
    }

    private void CreateCrystalPart(
        string partName,
        PrimitiveType primitiveType,
        int targetLayer,
        Vector3 localScale,
        Quaternion localRotation)
    {
        GameObject part = GameObject.CreatePrimitive(primitiveType);
        part.name = partName;
        part.layer = targetLayer;
        part.transform.SetParent(_visualRoot, false);
        part.transform.localScale = localScale;
        part.transform.localRotation = localRotation;
        Destroy(part.GetComponent<Collider>());

        Renderer partRenderer = part.GetComponent<Renderer>();
        partRenderer.sharedMaterial = _crystalMaterial;
        partRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }
}
