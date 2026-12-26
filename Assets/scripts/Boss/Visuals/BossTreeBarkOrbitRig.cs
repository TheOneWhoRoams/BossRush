using UnityEngine;

public class BossTreeBarkOrbitRig
{
    private const float BarkClatterDuration = 0.22f;
    private const float BarkCoreClearance = 1.45f;
    private const float TwoPi = Mathf.PI * 2f;

    private static readonly float[] BarkDropRadii = new float[] { 2.25f, 3.65f, 2.75f, 3.90f, 2.15f, 3.40f, 2.95f };
    private static readonly float[] BarkAngleJitters = new float[] { -19f, 22f, -13f, 17f, -24f, 15f, -9f };
    private static readonly float[] BarkDropDelays = new float[] { 0.00f, 0.09f, 0.03f, 0.13f, 0.05f, 0.11f, 0.02f };
    private static readonly float[] BarkFallDurations = new float[] { 0.38f, 0.52f, 0.43f, 0.56f, 0.40f, 0.49f, 0.45f };
    private static readonly float[] BarkClatterHeights = new float[] { 0.28f, 0.16f, 0.34f, 0.20f, 0.25f, 0.14f, 0.30f };
    private static readonly float[] BarkRestPitches = new float[] { 88f, -86f, 75f, -82f, 85f, -89f, 72f };
    private static readonly float[] BarkRestRolls = new float[] { 14f, -22f, 31f, -15f, 27f, -11f, 19f };
    private static readonly float[] BarkRestYawOffsets = new float[] { 24f, -38f, 52f, -19f, 41f, -55f, 12f };
    private static readonly float[] BarkRestGroundOffsets = new float[] { 0.14f, 0.13f, 0.21f, 0.15f, 0.14f, 0.12f, 0.23f };
    private static readonly float[] BarkOrbitRadiusOffsets = new float[] { -0.10f, 0.14f, -0.05f, 0.18f, -0.12f, 0.08f, 0.02f };
    private static readonly float[] BarkOrbitPitchOffsets = new float[] { -8f, 12f, -14f, 9f, 16f, -11f, 6f };
    private static readonly float[] BarkOrbitYawOffsets = new float[] { 11f, -16f, 8f, -12f, 18f, -9f, 14f };
    private static readonly float[] BarkOrbitRollOffsets = new float[] { -15f, 19f, -9f, 22f, -18f, 13f, -21f };

    private Transform _orbitingBarkRing;
    private Transform[] _orbitingBarkSlabs;
    private Vector3 _barkRingRestWorldPos;

    private Vector3[] _barkSlabBaseDirs;
    private float[] _barkSlabBaseHeights;
    private Renderer[] _barkGlowRenderers;

    private Vector3[] _barkStartWorldPos;
    private Quaternion[] _barkStartWorldRot;
    private Vector3[] _barkTargetWorldPos;
    private Quaternion[] _barkTargetWorldRot;
    private Vector3[] _barkSettledWorldPos;
    private Quaternion[] _barkSettledWorldRot;
    private float[] _barkSlabDelays;
    private float[] _barkSlabFallDurations;
    private float[] _barkSlabClatterHeights;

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
        _barkStartWorldPos = new Vector3[count];
        _barkStartWorldRot = new Quaternion[count];
        _barkTargetWorldPos = new Vector3[count];
        _barkTargetWorldRot = new Quaternion[count];
        _barkSettledWorldPos = new Vector3[count];
        _barkSettledWorldRot = new Quaternion[count];
        _barkSlabDelays = new float[count];
        _barkSlabFallDurations = new float[count];
        _barkSlabClatterHeights = new float[count];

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
        if (_orbitingBarkSlabs == null)
        {
            return;
        }

        Vector3 centerXZ = new Vector3(coreRestWorldPos.x, 0f, coreRestWorldPos.z);
        Vector3 coreLandingXZ = centerXZ + (bounceDirXZ * coreDropRadius);

        for (int i = 0; i < _orbitingBarkSlabs.Length; i++)
        {
            Transform slab = _orbitingBarkSlabs[i];
            if (slab == null)
            {
                continue;
            }

            _barkStartWorldPos[i] = slab.position;
            _barkStartWorldRot[i] = slab.rotation;

            int idx = i % BarkDropRadii.Length;
            float targetRadius = BarkDropRadii[idx];
            float angleJitter = BarkAngleJitters[idx];

            Vector3 currentOutward = new Vector3(slab.position.x - centerXZ.x, 0f, slab.position.z - centerXZ.z);
            if (currentOutward.sqrMagnitude < 0.001f)
            {
                currentOutward = _barkSlabBaseDirs[i];
            }
            currentOutward.Normalize();

            Vector3 scatterDir = (Quaternion.AngleAxis(angleJitter, Vector3.up) * currentOutward).normalized;
            Vector3 candidateXZ = centerXZ + (scatterDir * targetRadius);

            // Keep scattered bark clear of the Core's exact landing spot
            float distToCore = Vector3.Distance(candidateXZ, coreLandingXZ);
            if (distToCore < BarkCoreClearance)
            {
                scatterDir = (Quaternion.AngleAxis(42f, Vector3.up) * scatterDir).normalized;
                candidateXZ = centerXZ + (scatterDir * targetRadius);
            }

            _barkTargetWorldPos[i] = new Vector3(
                candidateXZ.x,
                floorY + BarkRestGroundOffsets[idx],
                candidateXZ.z
            );

            Quaternion facing = Quaternion.LookRotation(scatterDir, Vector3.up);
            Quaternion yawJitter = Quaternion.Euler(0f, BarkRestYawOffsets[idx], 0f);
            Quaternion restTilt = Quaternion.Euler(BarkRestPitches[idx], 0f, BarkRestRolls[idx]);
            _barkTargetWorldRot[i] = facing * yawJitter * restTilt;

            _barkSlabDelays[i] = BarkDropDelays[idx];
            _barkSlabFallDurations[i] = BarkFallDurations[idx];
            _barkSlabClatterHeights[i] = BarkClatterHeights[idx];
        }
    }

    public void UpdateStaggerFall(float elapsed)
    {
        if (_orbitingBarkSlabs == null)
        {
            return;
        }

        for (int i = 0; i < _orbitingBarkSlabs.Length; i++)
        {
            Transform slab = _orbitingBarkSlabs[i];
            if (slab == null)
            {
                continue;
            }

            float delay = _barkSlabDelays[i];
            float fallDur = _barkSlabFallDurations[i];
            float clatterHeight = _barkSlabClatterHeights[i];
            float localElapsed = elapsed - delay;

            Vector3 startPos = _barkStartWorldPos[i];
            Vector3 targetPos = _barkTargetWorldPos[i];
            Quaternion startRot = _barkStartWorldRot[i];
            Quaternion targetRot = _barkTargetWorldRot[i];

            if (localElapsed <= 0f)
            {
                slab.position = startPos;
                slab.rotation = startRot;
            }
            else if (localElapsed < fallDur)
            {
                float u = Mathf.Clamp01(localElapsed / Mathf.Max(0.01f, fallDur));
                float horizU = u * 0.80f;
                float posX = Mathf.Lerp(startPos.x, targetPos.x, horizU);
                float posZ = Mathf.Lerp(startPos.z, targetPos.z, horizU);
                float posY = Mathf.Lerp(startPos.y, targetPos.y, u * u);

                slab.position = new Vector3(posX, posY, posZ);
                slab.rotation = Quaternion.Slerp(startRot, targetRot, u * 0.85f);
            }
            else if (localElapsed < fallDur + BarkClatterDuration)
            {
                float u = Mathf.Clamp01((localElapsed - fallDur) / BarkClatterDuration);
                float horizU = Mathf.Lerp(0.80f, 1.0f, u);
                float posX = Mathf.Lerp(startPos.x, targetPos.x, horizU);
                float posZ = Mathf.Lerp(startPos.z, targetPos.z, horizU);
                float posY = targetPos.y + (4f * clatterHeight * u * (1f - u));

                slab.position = new Vector3(posX, posY, posZ);
                slab.rotation = Quaternion.Slerp(startRot, targetRot, Mathf.Lerp(0.85f, 1.0f, u));
            }
            else
            {
                slab.position = targetPos;
                slab.rotation = targetRot;
            }
        }
    }

    public void KeepGrounded()
    {
        if (_orbitingBarkSlabs == null)
        {
            return;
        }

        for (int i = 0; i < _orbitingBarkSlabs.Length; i++)
        {
            Transform slab = _orbitingBarkSlabs[i];
            if (slab != null)
            {
                slab.position = _barkTargetWorldPos[i];
                slab.rotation = _barkTargetWorldRot[i];
            }
        }
    }

    public void CaptureSettledTransforms()
    {
        if (_orbitingBarkSlabs == null)
        {
            return;
        }

        for (int i = 0; i < _orbitingBarkSlabs.Length; i++)
        {
            Transform slab = _orbitingBarkSlabs[i];
            if (slab != null)
            {
                _barkSettledWorldPos[i] = slab.position;
                _barkSettledWorldRot[i] = slab.rotation;
            }
        }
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

        for (int i = 0; i < _orbitingBarkSlabs.Length; i++)
        {
            Transform slab = _orbitingBarkSlabs[i];
            if (slab == null)
            {
                continue;
            }

            float slabDelay = _barkSlabDelays[i] * 0.85f;
            float effectiveDur = Mathf.Max(0.15f, duration - slabDelay);
            float u = Mathf.Clamp01((recoveryElapsed - slabDelay) / effectiveDur);
            float smooth = u * u * (3f - (2f * u));

            int idx = i % BarkOrbitRadiusOffsets.Length;
            Vector3 dir = _barkSlabBaseDirs[i];
            float slabRadius = targetRadius + BarkOrbitRadiusOffsets[idx];
            Vector3 orbitLocalPos = new Vector3(dir.x * slabRadius, _barkSlabBaseHeights[i], dir.z * slabRadius);
            Vector3 orbitWorldPos = _orbitingBarkRing.TransformPoint(orbitLocalPos);
            Quaternion organicAttitude = Quaternion.Euler(
                targetTilt + BarkOrbitPitchOffsets[idx],
                BarkOrbitYawOffsets[idx],
                BarkOrbitRollOffsets[idx]
            );
            Quaternion orbitWorldRot = _orbitingBarkRing.rotation * Quaternion.LookRotation(dir, Vector3.up) * organicAttitude;

            Vector3 pos = Vector3.Lerp(_barkSettledWorldPos[i], orbitWorldPos, smooth);
            pos.y = pos.y + (Mathf.Sin(smooth * Mathf.PI) * 0.55f);

            slab.position = pos;
            slab.rotation = Quaternion.Slerp(_barkSettledWorldRot[i], orbitWorldRot, smooth);
        }

        _currentBarkRadius = targetRadius;
        _currentBarkTilt = targetTilt;
    }
}
