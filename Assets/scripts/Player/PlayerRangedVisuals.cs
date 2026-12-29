using UnityEngine;
using UnityEngine.Rendering;

public class PlayerRangedVisuals
{
    private Transform _chargeCubeRoot;
    private Transform _chargeCore;
    private Transform _chargeOuterRing;
    private Transform _chargeReadyHalo;

    private Renderer[] _chargeCoreRenderers;
    private Renderer[] _chargeRingRenderers;
    private MaterialPropertyBlock _chargePropertyBlock;
    private int _baseColorPropId;
    private int _emissionColorPropId;
    private int _legacyColorPropId;

    private float _chargeSpinAngle;

    private Transform _shotBeamTransform;
    private float _shotBeamTimer;
    private float _shotBeamLength;

    public void Initialize(
        string ownerName,
        Transform chargeCubeRoot,
        Transform chargeCore,
        Transform chargeOuterRing,
        Transform chargeReadyHalo,
        Material shotBeamMaterial)
    {
        _chargeCubeRoot = chargeCubeRoot;
        _chargeCore = chargeCore;
        _chargeOuterRing = chargeOuterRing;
        _chargeReadyHalo = chargeReadyHalo;

        InitializeChargeVisuals();
        InitializeShotBeam(ownerName, shotBeamMaterial);
    }

    public void ResetChargeSpin()
    {
        _chargeSpinAngle = 0f;
    }

    public void HandleRangedShotFired(
        Vector3 startPoint,
        Vector3 endPoint,
        float shotBeamDuration,
        float shotBeamThickness)
    {
        if (_shotBeamTransform == null)
        {
            return;
        }

        Vector3 delta = endPoint - startPoint;
        float distance = delta.magnitude;
        if (distance < 0.05f)
        {
            return;
        }

        _shotBeamLength = distance;
        _shotBeamTimer = shotBeamDuration;

        _shotBeamTransform.position = startPoint + (delta * 0.5f);
        _shotBeamTransform.rotation = Quaternion.LookRotation(delta / distance);
        _shotBeamTransform.localScale = new Vector3(shotBeamThickness, shotBeamThickness, _shotBeamLength);
        _shotBeamTransform.gameObject.SetActive(true);
    }

    public void UpdateShotBeam(float dt, float shotBeamDuration, float shotBeamThickness)
    {
        if (_shotBeamTransform == null)
        {
            return;
        }

        if (_shotBeamTimer <= 0f)
        {
            return;
        }

        _shotBeamTimer = _shotBeamTimer - dt;
        if (_shotBeamTimer <= 0f)
        {
            HideShotBeam();
            return;
        }

        float ratio = Mathf.Clamp01(_shotBeamTimer / shotBeamDuration);
        float currentWidth = shotBeamThickness * ratio;
        _shotBeamTransform.localScale = new Vector3(currentWidth, currentWidth, _shotBeamLength);
    }

    public void HideShotBeam()
    {
        _shotBeamTimer = 0f;
        if (_shotBeamTransform != null)
        {
            _shotBeamTransform.gameObject.SetActive(false);
        }
    }

    public void UpdateChargeVisuals(
        float dt,
        float idleTime,
        bool isShooting,
        float progress,
        bool isCharged,
        Transform leftHandPivot,
        Vector3 chargeHandOffset,
        Color chargingStartColor,
        Color chargingEndColor,
        Color chargedReadyColor)
    {
        if (_chargeCubeRoot == null)
        {
            return;
        }

        if (isShooting == false)
        {
            if (_chargeReadyHalo != null && _chargeReadyHalo.gameObject.activeSelf == true)
            {
                _chargeReadyHalo.gameObject.SetActive(false);
            }
            return;
        }

        PositionChargeCubeOnHand(leftHandPivot, chargeHandOffset);

        float spinRate = Mathf.Lerp(160f, 620f, progress);
        if (isCharged == true)
        {
            spinRate = 480f;
        }
        _chargeSpinAngle = _chargeSpinAngle + (spinRate * dt);

        Color activeColor;
        float emissionMultiplier;
        ComputeActiveColorAndEmission(
            idleTime,
            progress,
            isCharged,
            chargingStartColor,
            chargingEndColor,
            chargedReadyColor,
            out activeColor,
            out emissionMultiplier
        );

        UpdateChargeCore(idleTime, progress, isCharged, activeColor, emissionMultiplier);
        UpdateChargeRing(idleTime, progress, isCharged, activeColor, emissionMultiplier);
        UpdateChargeReadyHalo(idleTime, isCharged);
    }

    public void Dispose()
    {
        if (_shotBeamTransform != null)
        {
            Object.Destroy(_shotBeamTransform.gameObject);
            _shotBeamTransform = null;
        }
    }

    private void InitializeChargeVisuals()
    {
        _chargePropertyBlock = new MaterialPropertyBlock();
        _baseColorPropId = Shader.PropertyToID("_BaseColor");
        _emissionColorPropId = Shader.PropertyToID("_EmissionColor");
        _legacyColorPropId = Shader.PropertyToID("_Color");

        if (_chargeCore != null)
        {
            _chargeCoreRenderers = _chargeCore.GetComponentsInChildren<Renderer>(true);
        }
        else
        {
            _chargeCoreRenderers = new Renderer[0];
        }

        if (_chargeOuterRing != null)
        {
            _chargeRingRenderers = _chargeOuterRing.GetComponentsInChildren<Renderer>(true);
        }
        else
        {
            _chargeRingRenderers = new Renderer[0];
        }

        if (_chargeReadyHalo != null)
        {
            _chargeReadyHalo.gameObject.SetActive(false);
        }
    }

    private void InitializeShotBeam(string ownerName, Material shotBeamMaterial)
    {
        GameObject beamObj = GameObject.CreatePrimitive(PrimitiveType.Cube);
        beamObj.name = ownerName + "_RangedShotBeam";

        Collider beamCol = beamObj.GetComponent<Collider>();
        if (beamCol != null)
        {
            Object.Destroy(beamCol);
        }

        Renderer beamRenderer = beamObj.GetComponent<Renderer>();
        if (beamRenderer != null)
        {
            if (shotBeamMaterial != null)
            {
                beamRenderer.sharedMaterial = shotBeamMaterial;
            }

            beamRenderer.shadowCastingMode = ShadowCastingMode.Off;
            beamRenderer.receiveShadows = false;
        }

        beamObj.SetActive(false);
        _shotBeamTransform = beamObj.transform;
    }

    private void PositionChargeCubeOnHand(Transform leftHandPivot, Vector3 chargeHandOffset)
    {
        if (leftHandPivot != null)
        {
            Vector3 desiredWorldPos = leftHandPivot.TransformPoint(chargeHandOffset);
            if (_chargeCubeRoot.parent != null)
            {
                _chargeCubeRoot.localPosition = _chargeCubeRoot.parent.InverseTransformPoint(desiredWorldPos);
            }
            else
            {
                _chargeCubeRoot.position = desiredWorldPos;
            }
        }

        _chargeCubeRoot.localRotation = Quaternion.identity;
    }

    private void ComputeActiveColorAndEmission(
        float idleTime,
        float progress,
        bool isCharged,
        Color chargingStartColor,
        Color chargingEndColor,
        Color chargedReadyColor,
        out Color activeColor,
        out float emissionMultiplier)
    {
        if (isCharged == true)
        {
            float pulse = 0.5f + (0.5f * Mathf.Sin(idleTime * 22f));
            activeColor = Color.Lerp(chargedReadyColor, Color.white, pulse * 0.35f);
            emissionMultiplier = Mathf.Lerp(2.4f, 4.0f, pulse);
        }
        else
        {
            activeColor = Color.Lerp(chargingStartColor, chargingEndColor, progress);
            emissionMultiplier = Mathf.Lerp(0.8f, 2.0f, progress);
        }
    }

    private void UpdateChargeCore(float idleTime, float progress, bool isCharged, Color activeColor, float emissionMultiplier)
    {
        if (_chargeCore == null)
        {
            return;
        }

        float coreScale;
        if (isCharged == true)
        {
            float pulse = 0.5f + (0.5f * Mathf.Sin(idleTime * 22f));
            coreScale = Mathf.Lerp(1.15f, 1.38f, pulse);
        }
        else
        {
            coreScale = Mathf.Lerp(0.45f, 1.05f, progress);
        }

        _chargeCore.localScale = new Vector3(coreScale, coreScale, coreScale);
        _chargeCore.localRotation = Quaternion.Euler(_chargeSpinAngle * 0.6f, _chargeSpinAngle, _chargeSpinAngle * 0.35f);
        ApplyChargeColor(_chargeCoreRenderers, activeColor, emissionMultiplier);
    }

    private void UpdateChargeRing(float idleTime, float progress, bool isCharged, Color activeColor, float emissionMultiplier)
    {
        if (_chargeOuterRing == null)
        {
            return;
        }

        float ringScale;
        if (isCharged == true)
        {
            float pulse = 0.5f + (0.5f * Mathf.Sin(idleTime * 18f));
            ringScale = Mathf.Lerp(1.15f, 1.32f, pulse);
        }
        else
        {
            ringScale = Mathf.Lerp(2.15f, 0.92f, progress);
        }

        _chargeOuterRing.localScale = new Vector3(ringScale, ringScale, ringScale);
        _chargeOuterRing.localRotation = Quaternion.Euler(0f, 0f, -_chargeSpinAngle * 0.85f);
        ApplyChargeColor(_chargeRingRenderers, activeColor, emissionMultiplier * 0.9f);
    }

    private void UpdateChargeReadyHalo(float idleTime, bool isCharged)
    {
        if (_chargeReadyHalo == null)
        {
            return;
        }

        if (_chargeReadyHalo.gameObject.activeSelf != isCharged)
        {
            _chargeReadyHalo.gameObject.SetActive(isCharged);
        }

        if (isCharged == true)
        {
            float pulse = 0.5f + (0.5f * Mathf.Sin((idleTime * 18f) + 1.2f));
            float haloScale = Mathf.Lerp(1.25f, 1.50f, pulse);
            _chargeReadyHalo.localScale = new Vector3(haloScale, haloScale, haloScale);
            _chargeReadyHalo.localRotation = Quaternion.Euler(0f, 0f, (_chargeSpinAngle * 0.6f) + 45f);
        }
    }

    private void ApplyChargeColor(Renderer[] renderers, Color color, float emissionIntensity)
    {
        if (renderers == null || _chargePropertyBlock == null)
        {
            return;
        }

        Color emissive = color * emissionIntensity;

        _chargePropertyBlock.Clear();
        _chargePropertyBlock.SetColor(_baseColorPropId, color);
        _chargePropertyBlock.SetColor(_legacyColorPropId, color);
        _chargePropertyBlock.SetColor(_emissionColorPropId, emissive);

        for (int i = 0; i < renderers.Length; i++)
        {
            Renderer r = renderers[i];
            if (r != null)
            {
                r.SetPropertyBlock(_chargePropertyBlock);
            }
        }
    }
}
