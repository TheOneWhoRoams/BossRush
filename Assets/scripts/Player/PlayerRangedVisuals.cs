using UnityEngine;

public class PlayerRangedVisuals
{
    private Transform _chargeCubeRoot;
    private Transform _chargeCore;
    private Transform _chargeOuterRing;
    private Transform _chargeReadyHalo;

    private PlayerThrowingAxeVisualRefs _heldAxe;
    private Material[] _ownedFallbackMaterials;
    private MaterialPropertyBlock _edgeGlintBlock;
    private int _emissionColorPropId;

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

        _edgeGlintBlock = new MaterialPropertyBlock();
        _emissionColorPropId = Shader.PropertyToID("_EmissionColor");

        HideLegacyOrbVisuals();

        if (_chargeCubeRoot != null)
        {
            Transform playerRoot = _chargeCubeRoot.root;
            _heldAxe = PlayerThrowingAxeBuilder.BuildHeldAxeVisual(_chargeCubeRoot, playerRoot, out _ownedFallbackMaterials);
            if (_heldAxe.RootObject != null)
            {
                _heldAxe.RootObject.SetActive(false);
            }
        }
    }

    public void ResetChargeSpin()
    {
        if (_heldAxe.EdgeRenderer != null)
        {
            _heldAxe.EdgeRenderer.SetPropertyBlock(null);
        }
    }

    public void HandleRangedShotFired(
        Vector3 startPoint,
        Vector3 endPoint,
        float shotBeamDuration,
        float shotBeamThickness)
    {
        HideHeldAxe();
    }

    public void UpdateShotBeam(float dt, float shotBeamDuration, float shotBeamThickness)
    {
        // Projectile visuals are driven directly by PlayerThrowingAxePool during ballistic flight.
    }

    public void HideShotBeam()
    {
        HideHeldAxe();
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
            HideHeldAxe();
            return;
        }

        HideLegacyOrbVisuals();
        PositionHeldAxeAnchor(leftHandPivot, chargeHandOffset, progress);

        if (_heldAxe.RootObject != null && _heldAxe.RootObject.activeSelf == false)
        {
            _heldAxe.RootObject.SetActive(true);
        }

        if (_heldAxe.SpinPivot != null)
        {
            // Draw hatchet back into a cocked throwing pose as charge progresses
            float cockPitch = Mathf.Lerp(-8f, -52f, progress);
            float readyJitter = 0f;
            if (isCharged == true)
            {
                readyJitter = Mathf.Sin(idleTime * 34f) * 3.2f;
            }
            _heldAxe.SpinPivot.localRotation = Quaternion.Euler(cockPitch + readyJitter, 0f, -8f);
        }

        UpdateEdgeReadyGlint(idleTime, progress, isCharged, chargedReadyColor);
    }

    public void Dispose()
    {
        if (_heldAxe.RootObject != null)
        {
            Object.Destroy(_heldAxe.RootObject);
            _heldAxe.RootObject = null;
            _heldAxe.SpinPivot = null;
            _heldAxe.EdgeRenderer = null;
        }

        PlayerThrowingAxeBuilder.DisposeMaterialArray(ref _ownedFallbackMaterials);
    }

    private void HideHeldAxe()
    {
        if (_heldAxe.RootObject != null && _heldAxe.RootObject.activeSelf == true)
        {
            _heldAxe.RootObject.SetActive(false);
        }

        if (_heldAxe.EdgeRenderer != null)
        {
            _heldAxe.EdgeRenderer.SetPropertyBlock(null);
        }
    }

    private void HideLegacyOrbVisuals()
    {
        if (_chargeCore != null && _chargeCore.gameObject.activeSelf == true)
        {
            _chargeCore.gameObject.SetActive(false);
        }

        if (_chargeOuterRing != null && _chargeOuterRing.gameObject.activeSelf == true)
        {
            _chargeOuterRing.gameObject.SetActive(false);
        }

        if (_chargeReadyHalo != null && _chargeReadyHalo.gameObject.activeSelf == true)
        {
            _chargeReadyHalo.gameObject.SetActive(false);
        }

        if (_chargeCubeRoot != null)
        {
            Renderer rootRenderer = _chargeCubeRoot.GetComponent<Renderer>();
            if (rootRenderer != null && rootRenderer.enabled == true)
            {
                rootRenderer.enabled = false;
            }
        }
    }

    private void PositionHeldAxeAnchor(Transform leftHandPivot, Vector3 chargeHandOffset, float progress)
    {
        if (leftHandPivot != null)
        {
            Vector3 drawOffset = chargeHandOffset + new Vector3(-0.18f, 0.36f + (0.14f * progress), -0.02f - (0.12f * progress));
            Vector3 desiredWorldPos = leftHandPivot.TransformPoint(drawOffset);
            if (_chargeCubeRoot.parent != null)
            {
                _chargeCubeRoot.localPosition = _chargeCubeRoot.parent.InverseTransformPoint(desiredWorldPos);
                _chargeCubeRoot.localRotation = Quaternion.identity;
            }
            else
            {
                _chargeCubeRoot.position = desiredWorldPos;
                _chargeCubeRoot.rotation = leftHandPivot.rotation;
            }
        }
    }

    private void UpdateEdgeReadyGlint(float idleTime, float progress, bool isCharged, Color chargedReadyColor)
    {
        if (_heldAxe.EdgeRenderer == null || _edgeGlintBlock == null)
        {
            return;
        }

        if (isCharged == true)
        {
            float pulse = 0.5f + (0.5f * Mathf.Sin(idleTime * 18f));
            Color glint = Color.Lerp(new Color(0.85f, 0.92f, 1.0f, 1f), chargedReadyColor, 0.45f) * Mathf.Lerp(1.1f, 2.4f, pulse);
            _edgeGlintBlock.Clear();
            _edgeGlintBlock.SetColor(_emissionColorPropId, glint);
            _heldAxe.EdgeRenderer.SetPropertyBlock(_edgeGlintBlock);
        }
        else if (progress > 0.05f)
        {
            Color faintSheen = new Color(0.75f, 0.85f, 0.95f, 1f) * (progress * 0.45f);
            _edgeGlintBlock.Clear();
            _edgeGlintBlock.SetColor(_emissionColorPropId, faintSheen);
            _heldAxe.EdgeRenderer.SetPropertyBlock(_edgeGlintBlock);
        }
        else
        {
            _heldAxe.EdgeRenderer.SetPropertyBlock(null);
        }
    }
}
