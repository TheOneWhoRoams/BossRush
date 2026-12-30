using UnityEngine;

public class BossTreeBarkOrbitRig
{
    private const float TwoPi = Mathf.PI * 2f;

    private static readonly float[] BarkOrbitRadiusOffsets = new float[] { -0.10f, 0.14f, -0.05f, 0.18f, -0.12f, 0.08f, 0.02f };
    private static readonly float[] BarkOrbitPitchOffsets = new float[] { -8f, 12f, -14f, 9f, 16f, -11f, 6f };
    private static readonly float[] BarkOrbitYawOffsets = new float[] { 11f, -16f, 8f, -12f, 18f, -9f, 14f };
    private static readonly float[] BarkOrbitRollOffsets = new float[] { -15f, 19f, -9f, 22f, -18f, 13f, -21f };

    private readonly BossTreeBarkScatterHelper _scatter = new BossTreeBarkScatterHelper();

    private Transform _orbitingBarkRing;
    private Transform[] _orbitingBarkSlabs;
    private Vector3 _barkRingRestWorldPos;

    private Vector3[] _barkSlabBaseDirs;
    private float[] _barkSlabBaseHeights;
    private Renderer[] _barkGlowRenderers;

    private float _barkOrbitAngle;
    private float _currentBarkRadius;
    private float _currentBarkTilt;

    public Renderer[] BarkGlowRenderers
    {
        get { return _barkGlowRenderers; }
    }

    public void Initialize(Transform orbitingBarkRing, Transform[] orbitingBarkSlabs, float shieldedRadius)
    {
        _orbitingBarkRing = orbitingBarkRing;
        _orbitingBarkSlabs = orbitingBarkSlabs;

        if (_orbitingBarkRing != null)
        {
            _barkRingRestWorldPos = _orbitingBarkRing.position;
        }

        _currentBarkRadius = shieldedRadius;
        _currentBarkTilt = -14f;

        int count = 0;
        if (_orbitingBarkSlabs != null)
        {
            count = _orbitingBarkSlabs.Length;
        }

        _barkSlabBaseDirs = new Vector3[count];
        _barkSlabBaseHeights = new float[count];
        _barkGlowRenderers = new Renderer[count];
        _scatter.Allocate(count);

        for (int i = 0; i < count; i++)
        {
            float angle = (TwoPi / Mathf.Max(1, count)) * i;
            _barkSlabBaseDirs[i] = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));

            float heightOffset = 0f;
            Transform slab = _orbitingBarkSlabs[i];
            if (slab != null)
            {
                heightOffset = slab.localPosition.y;
                Transform glowChild = slab.Find("InnerArcaneGlow");
                if (glowChild != null)
                {
                    _barkGlowRenderers[i] = glowChild.GetComponent<Renderer>();
                }
            }

            _barkSlabBaseHeights[i] = heightOffset;
        }
    }

    public void UpdateIdleOrbit(
        float dt,
        float elapsedIdleTime,
        float phase2Blend,
        float pulseArc,
        bool isCoreExposed,
        float orbitSpeedPhase1,
        float orbitSpeedPhase2,
        float minPhase2OrbitSpeed,
        float shieldedRadius,
        float exposedRadius,
        float phase2RadiusBonus,
        float phase2BurstRadius,
        float phase2WaveAmplitude,
        float transitionSpeed)
    {
        if (_orbitingBarkRing == null || _orbitingBarkSlabs == null)
        {
            return;
        }

        _scatter.InvalidateGroundedCache();

        float p2Speed = Mathf.Max(orbitSpeedPhase2, minPhase2OrbitSpeed);
        float targetOrbitSpeed = Mathf.Lerp(orbitSpeedPhase1, p2Speed, phase2Blend);

        float targetRadius = shieldedRadius + (phase2Blend * phase2RadiusBonus);
        float targetTilt = Mathf.Lerp(-14f, 6f, phase2Blend);

        if (isCoreExposed == true)
        {
            targetRadius = exposedRadius + (phase2Blend * 0.2f);
            targetTilt = 52f;
            targetOrbitSpeed = targetOrbitSpeed * 0.72f;
        }

        targetRadius = targetRadius + (pulseArc * phase2BurstRadius);
        targetTilt = targetTilt + (pulseArc * 38f);

        float blend = Mathf.Clamp01(transitionSpeed * dt);
        _currentBarkRadius = Mathf.Lerp(_currentBarkRadius, targetRadius, blend);
        _currentBarkTilt = Mathf.Lerp(_currentBarkTilt, targetTilt, blend);
        _orbitingBarkRing.position = Vector3.Lerp(_orbitingBarkRing.position, _barkRingRestWorldPos, blend);

        _barkOrbitAngle = _barkOrbitAngle + (targetOrbitSpeed * dt);
        if (_barkOrbitAngle > 360f)
        {
            _barkOrbitAngle = _barkOrbitAngle - 360f;
        }

        _orbitingBarkRing.rotation = Quaternion.Euler(0f, _barkOrbitAngle, 0f);

        float waveFreq = Mathf.Lerp(2.2f, 6.8f, phase2Blend);
        float waveAmp = Mathf.Lerp(0.08f, phase2WaveAmplitude, phase2Blend);

        for (int i = 0; i < _orbitingBarkSlabs.Length; i++)
        {
            Transform slab = _orbitingBarkSlabs[i];
            if (slab == null)
            {
                continue;
            }

            int idx = i % BarkOrbitRadiusOffsets.Length;
            Vector3 dir = _barkSlabBaseDirs[i];
            float phaseOffset = i * 1.15f;
            float wave = Mathf.Sin((elapsedIdleTime * waveFreq) + phaseOffset) * waveAmp;
            float tiltJitter = Mathf.Cos((elapsedIdleTime * waveFreq * 0.8f) + phaseOffset) * (13f * phase2Blend);
            float radialJitter = Mathf.Sin((elapsedIdleTime * waveFreq * 1.3f) + phaseOffset) * (0.14f * phase2Blend);
            float baseH = _barkSlabBaseHeights[i];

            float slabRadius = _currentBarkRadius + BarkOrbitRadiusOffsets[idx] + radialJitter;
            slab.localPosition = new Vector3(
                dir.x * slabRadius,
                baseH + wave,
                dir.z * slabRadius
            );

            Quaternion outwardFacing = Quaternion.LookRotation(dir, Vector3.up);
            Quaternion organicAttitude = Quaternion.Euler(
                _currentBarkTilt + BarkOrbitPitchOffsets[idx] + tiltJitter,
                BarkOrbitYawOffsets[idx],
                BarkOrbitRollOffsets[idx]
            );
            slab.localRotation = outwardFacing * organicAttitude;
        }
    }

    public void ComputeScatterTargets(Vector3 coreRestWorldPos, Vector3 bounceDirXZ, float coreDropRadius, float floorY)
    {
        _scatter.ComputeScatterTargets(_orbitingBarkSlabs, _barkSlabBaseDirs, coreRestWorldPos, bounceDirXZ, coreDropRadius, floorY);
    }

    public void UpdateStaggerFall(float elapsed)
    {
        _scatter.UpdateStaggerFall(_orbitingBarkSlabs, elapsed);
    }

    public void KeepGrounded()
    {
        _scatter.KeepGrounded(_orbitingBarkSlabs);
    }

    public void CaptureSettledTransforms()
    {
        _scatter.CaptureSettledTransforms(_orbitingBarkSlabs);
    }

    public void UpdateStaggerRecovery(
        float dt,
        float recoveryElapsed,
        float staggerRecoveryDuration,
        float phase2Blend,
        float orbitSpeedPhase1,
        float orbitSpeedPhase2,
        float minPhase2OrbitSpeed,
        float shieldedRadius,
        float phase2RadiusBonus)
    {
        if (_orbitingBarkRing == null || _orbitingBarkSlabs == null)
        {
            return;
        }

        float p2Speed = Mathf.Max(orbitSpeedPhase2, minPhase2OrbitSpeed);
        float orbitSpeed = Mathf.Lerp(orbitSpeedPhase1, p2Speed, phase2Blend);
        _barkOrbitAngle = _barkOrbitAngle + (orbitSpeed * dt);
        if (_barkOrbitAngle > 360f)
        {
            _barkOrbitAngle = _barkOrbitAngle - 360f;
        }

        _orbitingBarkRing.position = _barkRingRestWorldPos;
        _orbitingBarkRing.rotation = Quaternion.Euler(0f, _barkOrbitAngle, 0f);

        float duration = Mathf.Max(0.15f, staggerRecoveryDuration);
        float targetRadius = shieldedRadius + (phase2Blend * phase2RadiusBonus);
        float targetTilt = Mathf.Lerp(-14f, 6f, phase2Blend);

        _scatter.LerpSlabsToOrbit(
            _orbitingBarkSlabs,
            _orbitingBarkRing,
            _barkSlabBaseDirs,
            _barkSlabBaseHeights,
            BarkOrbitRadiusOffsets,
            BarkOrbitPitchOffsets,
            BarkOrbitYawOffsets,
            BarkOrbitRollOffsets,
            recoveryElapsed,
            duration,
            targetRadius,
            targetTilt
        );

        _currentBarkRadius = targetRadius;
        _currentBarkTilt = targetTilt;
    }

    public void ResetToRestImmediate(float shieldedRadius)
    {
        if (_orbitingBarkRing == null || _orbitingBarkSlabs == null)
        {
            return;
        }

        _scatter.InvalidateGroundedCache();
        _currentBarkRadius = shieldedRadius;
        _currentBarkTilt = -14f;
        _orbitingBarkRing.position = _barkRingRestWorldPos;
        _orbitingBarkRing.rotation = Quaternion.Euler(0f, _barkOrbitAngle, 0f);

        for (int i = 0; i < _orbitingBarkSlabs.Length; i++)
        {
            Transform slab = _orbitingBarkSlabs[i];
            if (slab == null)
            {
                continue;
            }

            int idx = i % BarkOrbitRadiusOffsets.Length;
            Vector3 dir = _barkSlabBaseDirs[i];
            float slabRadius = _currentBarkRadius + BarkOrbitRadiusOffsets[idx];
            slab.localPosition = new Vector3(
                dir.x * slabRadius,
                _barkSlabBaseHeights[i],
                dir.z * slabRadius
            );

            Quaternion outwardFacing = Quaternion.LookRotation(dir, Vector3.up);
            Quaternion organicAttitude = Quaternion.Euler(
                _currentBarkTilt + BarkOrbitPitchOffsets[idx],
                BarkOrbitYawOffsets[idx],
                BarkOrbitRollOffsets[idx]
            );
            slab.localRotation = outwardFacing * organicAttitude;
        }
    }
}
