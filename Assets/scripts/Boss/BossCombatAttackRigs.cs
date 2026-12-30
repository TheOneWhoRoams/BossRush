using UnityEngine;

public class BossCombatAttackRigs
{
    private GameObject _rigsRoot;
    private BossAttackRigMaterials _materials;
    private BossRootSweepRig _rootSweepRig;
    private BossVineLashRig _vineLashRig;
    private BossFocusLensRig _focusLensRig;
    private BossRoundRobinBeamRig _roundRobinRig;

    public void Initialize(Transform parentTransform, string ownerName)
    {
        Initialize(parentTransform, ownerName, null);
    }

    public void Initialize(Transform parentTransform, string ownerName, Texture sharedRuneTexture)
    {
        Dispose();

        _rigsRoot = new GameObject(ownerName + "_CombatAttackRigs");
        if (parentTransform != null)
        {
            _rigsRoot.transform.SetParent(parentTransform, true);
        }

        _materials = new BossAttackRigMaterials();
        _materials.Initialize();

        _rootSweepRig = new BossRootSweepRig();
        _rootSweepRig.Build(
            _rigsRoot.transform,
            _materials.BarkDarkMaterial,
            _materials.BarkRidgeMaterial,
            _materials.WarningGlowMaterial,
            sharedRuneTexture
        );

        _vineLashRig = new BossVineLashRig();
        _vineLashRig.Build(
            _rigsRoot.transform,
            _materials.BarkDarkMaterial,
            _materials.BarkRidgeMaterial,
            _materials.WarningGlowMaterial
        );

        _focusLensRig = new BossFocusLensRig();
        _focusLensRig.Build(
            _rigsRoot.transform,
            _materials.LaserTelegraphMaterial,
            _materials.LaserBeamMaterial,
            sharedRuneTexture
        );

        _roundRobinRig = new BossRoundRobinBeamRig();
        _roundRobinRig.Build(_rigsRoot.transform, sharedRuneTexture);

        HideAll();
    }

    public void HideAll()
    {
        SetRootSweepVisible(false);
        SetVineLashVisible(false);
        SetFocusTelegraphVisible(false);
        SetFocusBeamVisible(false);
        SetFocusSigilVisible(false);
        HideAllRoundRobinBeams();
    }

    public void SetRootSweepVisible(bool isVisible)
    {
        if (_rootSweepRig != null)
        {
            _rootSweepRig.SetVisible(isVisible);
        }
    }

    public void SetRootSweepHighAccent(bool isHighSweep)
    {
        if (_rootSweepRig != null)
        {
            _rootSweepRig.SetHighSweepAccent(isHighSweep);
        }
    }

    public void SetRootSweepHighBeamsVisible(bool isVisible)
    {
        if (_rootSweepRig != null)
        {
            _rootSweepRig.SetHighSweepBeamsVisible(isVisible);
        }
    }

    public void UpdateRootSweepHighBeams(
        Vector3 coreWorldPosition,
        Vector3 trunkCenterXZ,
        float beamWorldY,
        float yawDegrees,
        float innerRadius,
        float outerRadius,
        float beamOuterWidth,
        float prismScaleFactor,
        Color outerColor,
        Color coreColor)
    {
        if (_rootSweepRig != null)
        {
            _rootSweepRig.UpdateHighSweepBeams(
                coreWorldPosition,
                trunkCenterXZ,
                beamWorldY,
                yawDegrees,
                innerRadius,
                outerRadius,
                beamOuterWidth,
                prismScaleFactor,
                outerColor,
                coreColor
            );
        }
    }

    public void UpdateRootSweepVisual(
        Vector3 trunkCenterXZ,
        float armY,
        float yawDegrees,
        float innerRadius,
        float outerRadius,
        Color warningColor,
        float emissionIntensity,
        float writhePhase = 0f,
        float sweepBend = 0f)
    {
        if (_rootSweepRig != null)
        {
            _rootSweepRig.UpdateVisual(trunkCenterXZ, armY, yawDegrees, innerRadius, outerRadius, writhePhase, sweepBend);
        }

        if (_materials != null)
        {
            _materials.ApplyWarningGlowColor(warningColor, emissionIntensity);
        }
    }

    public void SetVineLashVisible(bool isVisible)
    {
        if (_vineLashRig != null)
        {
            _vineLashRig.SetVisible(isVisible);
        }
    }

    public void UpdateVineLashVisual(
        Vector3 trunkCenterXZ,
        float floorY,
        float yawDegrees,
        float reach,
        float extensionFactor,
        float whipBend,
        Color warningColor,
        float emissionIntensity)
    {
        if (_vineLashRig != null)
        {
            _vineLashRig.UpdateVisual(trunkCenterXZ, floorY, yawDegrees, reach, extensionFactor, whipBend);
        }

        if (_materials != null)
        {
            _materials.ApplyWarningGlowColor(warningColor, emissionIntensity);
        }
    }

    public void SetFocusTelegraphVisible(bool isVisible)
    {
        if (_focusLensRig != null)
        {
            _focusLensRig.SetTelegraphVisible(isVisible);
        }
    }

    public void UpdateFocusTelegraph(Vector3 startPoint, Vector3 endPoint, float width, Color color)
    {
        if (_focusLensRig == null)
        {
            return;
        }

        _focusLensRig.UpdateTelegraph(startPoint, endPoint, width, color);
        if (_materials != null)
        {
            _materials.ApplyTelegraphColor(color);
        }
    }

    public void SetFocusBeamVisible(bool isVisible)
    {
        if (_focusLensRig != null)
        {
            _focusLensRig.SetBeamVisible(isVisible);
        }
    }

    public void UpdateFocusBeam(Vector3 startPoint, Vector3 endPoint, float outerWidth, Color outerColor, Color coreColor)
    {
        if (_focusLensRig == null)
        {
            return;
        }

        _focusLensRig.UpdateBeam(startPoint, endPoint, outerWidth, outerColor, coreColor);
        if (_materials != null)
        {
            _materials.ApplyBeamColor(outerColor);
        }
    }

    public void SetFocusSigilVisible(bool isVisible)
    {
        if (_focusLensRig != null)
        {
            _focusLensRig.SetSigilVisible(isVisible);
        }
    }

    public void UpdateFocusSigil(
        Vector3 coreWorldPosition,
        Vector3 beamForward,
        float sigilRadius,
        float spinDegrees,
        float revealProgress,
        float fadeAlpha,
        float flashAmount)
    {
        if (_focusLensRig != null)
        {
            _focusLensRig.UpdateSigil(
                coreWorldPosition,
                beamForward,
                sigilRadius,
                spinDegrees,
                revealProgress,
                fadeAlpha,
                flashAmount
            );
        }
    }

    public void HideAllRoundRobinBeams()
    {
        if (_roundRobinRig != null)
        {
            _roundRobinRig.HideAll();
        }
    }

    public void HideRoundRobinSlot(int slotIndex)
    {
        if (_roundRobinRig != null)
        {
            _roundRobinRig.HideSlot(slotIndex);
        }
    }

    public void AdvanceRoundRobinSigilSpin(float dt)
    {
        if (_roundRobinRig != null)
        {
            _roundRobinRig.AdvanceSigilSpin(dt);
        }
    }

    public void SetRoundRobinSlotTelegraph(
        int slotIndex,
        Vector3 trunkCenterXZ,
        float beamWorldY,
        float yawDegrees,
        float innerRadius,
        float outerRadius,
        float width,
        float sigilReveal,
        float sigilAlpha,
        float sigilFlash,
        Color color)
    {
        if (_roundRobinRig != null)
        {
            _roundRobinRig.SetSlotTelegraph(
                slotIndex,
                trunkCenterXZ,
                beamWorldY,
                yawDegrees,
                innerRadius,
                outerRadius,
                width,
                sigilReveal,
                sigilAlpha,
                sigilFlash,
                color
            );
        }
    }

    public void SetRoundRobinSlotActiveBeam(
        int slotIndex,
        Vector3 trunkCenterXZ,
        float beamWorldY,
        float yawDegrees,
        float innerRadius,
        float outerRadius,
        float outerWidth,
        float sigilAlpha,
        float sigilFlash,
        Color outerColor,
        Color coreColor)
    {
        if (_roundRobinRig != null)
        {
            _roundRobinRig.SetSlotActiveBeam(
                slotIndex,
                trunkCenterXZ,
                beamWorldY,
                yawDegrees,
                innerRadius,
                outerRadius,
                outerWidth,
                sigilAlpha,
                sigilFlash,
                outerColor,
                coreColor
            );
        }
    }

    public void Dispose()
    {
        if (_roundRobinRig != null)
        {
            _roundRobinRig.Dispose();
            _roundRobinRig = null;
        }

        if (_rootSweepRig != null)
        {
            _rootSweepRig.Dispose();
            _rootSweepRig = null;
        }

        if (_focusLensRig != null)
        {
            _focusLensRig.Dispose();
            _focusLensRig = null;
        }

        if (_rigsRoot != null)
        {
            Object.Destroy(_rigsRoot);
            _rigsRoot = null;
        }

        if (_materials != null)
        {
            _materials.Dispose();
            _materials = null;
        }

        _vineLashRig = null;
    }
}
