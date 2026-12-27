using UnityEngine;
using UnityEngine.Rendering;

public class PlayerRollVisuals
{
    private const float FullSpinDegrees = 360f;
    private const float LeapVisualHopHeight = 0.26f;
    private const float TouchdownCrouchDropY = -0.22f;
    private const int DustPoolCount = 4;
    private const float DustLifetime = 0.28f;

    private GameObject _dustRoot;
    private Material _dustMaterial;
    private readonly Transform[] _dustTransforms = new Transform[DustPoolCount];
    private readonly Vector3[] _dustVelocities = new Vector3[DustPoolCount];
    private readonly float[] _dustTimers = new float[DustPoolCount];
    private readonly bool[] _dustActive = new bool[DustPoolCount];

    private bool _wasInRoll;
    private bool _hasSpawnedTouchdownDust;

    public void Initialize(string ownerName)
    {
        Dispose();

        _dustRoot = new GameObject(ownerName + "_RollSkidDust");
        Shader litShader = Shader.Find("Universal Render Pipeline/Lit");
        if (litShader == null)
        {
            litShader = Shader.Find("Standard");
        }

        if (litShader != null)
        {
            _dustMaterial = new Material(litShader);
            Color dustColor = new Color(0.76f, 0.74f, 0.70f, 1f);
            if (_dustMaterial.HasProperty("_BaseColor") == true)
            {
                _dustMaterial.SetColor("_BaseColor", dustColor);
            }
            if (_dustMaterial.HasProperty("_Color") == true)
            {
                _dustMaterial.SetColor("_Color", dustColor);
            }
            if (_dustMaterial.HasProperty("_Smoothness") == true)
            {
                _dustMaterial.SetFloat("_Smoothness", 0.08f);
            }
        }

        for (int i = 0; i < DustPoolCount; i++)
        {
            GameObject puff = GameObject.CreatePrimitive(PrimitiveType.Cube);
            puff.name = "SkidDust_" + i.ToString();
            puff.transform.SetParent(_dustRoot.transform, false);

            Collider col = puff.GetComponent<Collider>();
            if (col != null)
            {
                Object.Destroy(col);
            }

            MeshRenderer rend = puff.GetComponent<MeshRenderer>();
            if (rend != null)
            {
                if (_dustMaterial != null)
                {
                    rend.sharedMaterial = _dustMaterial;
                }
                rend.shadowCastingMode = ShadowCastingMode.Off;
                rend.receiveShadows = false;
            }

            puff.SetActive(false);
            _dustTransforms[i] = puff.transform;
            _dustActive[i] = false;
            _dustTimers[i] = 0f;
        }
    }

    public void HideDust()
    {
        for (int i = 0; i < DustPoolCount; i++)
        {
            _dustActive[i] = false;
            _dustTimers[i] = 0f;
            if (_dustTransforms[i] != null)
            {
                _dustTransforms[i].gameObject.SetActive(false);
            }
        }
    }

    public void Dispose()
    {
        if (_dustRoot != null)
        {
            Object.Destroy(_dustRoot);
            _dustRoot = null;
        }

        if (_dustMaterial != null)
        {
            Object.Destroy(_dustMaterial);
            _dustMaterial = null;
        }

        for (int i = 0; i < DustPoolCount; i++)
        {
            _dustTransforms[i] = null;
            _dustActive[i] = false;
        }
    }

    public void TickDust(float dt)
    {
        if (dt <= 0f)
        {
            return;
        }

        for (int i = 0; i < DustPoolCount; i++)
        {
            if (_dustActive[i] == false || _dustTransforms[i] == null)
            {
                continue;
            }

            _dustTimers[i] = _dustTimers[i] + dt;
            if (_dustTimers[i] >= DustLifetime)
            {
                _dustActive[i] = false;
                _dustTransforms[i].gameObject.SetActive(false);
                continue;
            }

            float u = Mathf.Clamp01(_dustTimers[i] / DustLifetime);
            _dustVelocities[i] = Vector3.Lerp(_dustVelocities[i], Vector3.zero, Mathf.Clamp01(dt * 7.5f));
            _dustTransforms[i].position = _dustTransforms[i].position + (_dustVelocities[i] * dt);
            _dustTransforms[i].Rotate(new Vector3(140f, 190f, 110f) * dt, Space.Self);

            float scale;
            if (u < 0.28f)
            {
                scale = Mathf.Lerp(0.08f, 0.20f, u / 0.28f);
            }
            else
            {
                scale = Mathf.Lerp(0.20f, 0.01f, (u - 0.28f) / 0.72f);
            }

            _dustTransforms[i].localScale = new Vector3(scale, scale * 0.65f, scale);
        }
    }

    public void EnsureResetFromRoll(Transform visualRoot)
    {
        if (_wasInRoll == false)
        {
            return;
        }

        _wasInRoll = false;
        _hasSpawnedTouchdownDust = false;

        if (visualRoot != null)
        {
            visualRoot.localPosition = Vector3.zero;
            visualRoot.localRotation = Quaternion.identity;
            visualRoot.localScale = Vector3.one;
        }
    }

    public void Animate(
        float dt,
        PlayerMotor motor,
        Transform playerTransform,
        Transform visualRoot,
        Transform torsoPivot,
        Transform headPivot,
        Transform leftFootPivot,
        Transform rightFootPivot,
        Transform leftHandPivot,
        Transform rightHandPivot,
        Vector3 torsoRestPos,
        Vector3 headRestPos,
        Vector3 leftFootRestPos,
        Vector3 rightFootRestPos,
        Vector3 leftHandRestPos,
        Vector3 rightHandRestPos,
        Vector3 swordIdleEuler)
    {
        if (_wasInRoll == false)
        {
            _wasInRoll = true;
            _hasSpawnedTouchdownDust = false;
        }

        bool isInRecovery = false;
        float leapProgress = 0.5f;
        float recoveryProgress = 0f;

        if (motor != null)
        {
            isInRecovery = motor.IsInRollRecovery;
            leapProgress = motor.RollLeapProgress;
            recoveryProgress = motor.RollRecoveryProgress;
        }

        if (isInRecovery == false)
        {
            AnimateLeapPhase(
                dt,
                leapProgress,
                visualRoot,
                torsoPivot,
                headPivot,
                leftFootPivot,
                rightFootPivot,
                leftHandPivot,
                rightHandPivot,
                torsoRestPos,
                headRestPos,
                leftFootRestPos,
                rightFootRestPos,
                leftHandRestPos,
                rightHandRestPos
            );
        }
        else
        {
            if (_hasSpawnedTouchdownDust == false)
            {
                _hasSpawnedTouchdownDust = true;
                SpawnTouchdownDust(playerTransform, leftFootPivot, rightFootPivot);
            }

            AnimateRecoveryPhase(
                dt,
                recoveryProgress,
                visualRoot,
                torsoPivot,
                headPivot,
                leftFootPivot,
                rightFootPivot,
                leftHandPivot,
                rightHandPivot,
                torsoRestPos,
                headRestPos,
                leftFootRestPos,
                rightFootRestPos,
                leftHandRestPos,
                rightHandRestPos,
                swordIdleEuler
            );
        }
    }

    private void AnimateLeapPhase(
        float dt,
        float leapProgress,
        Transform visualRoot,
        Transform torsoPivot,
        Transform headPivot,
        Transform leftFootPivot,
        Transform rightFootPivot,
        Transform leftHandPivot,
        Transform rightHandPivot,
        Vector3 torsoRestPos,
        Vector3 headRestPos,
        Vector3 leftFootRestPos,
        Vector3 rightFootRestPos,
        Vector3 leftHandRestPos,
        Vector3 rightHandRestPos)
    {
        float t = Mathf.Clamp01(leapProgress);
        float oneMinusT = 1f - t;
        float easedSpin = 1f - ((oneMinusT * oneMinusT * oneMinusT * 0.55f) + (oneMinusT * 0.45f));
        float arcSin = Mathf.Sin(t * Mathf.PI);

        if (visualRoot != null)
        {
            visualRoot.localPosition = new Vector3(0f, arcSin * LeapVisualHopHeight, 0f);
            visualRoot.localRotation = Quaternion.Euler(FullSpinDegrees * easedSpin, 0f, 0f);
            visualRoot.localScale = new Vector3(
                1f - (0.08f * arcSin),
                1f - (0.06f * arcSin),
                1f + (0.14f * arcSin)
            );
        }

        // Tight Rayman cannonball tuck: unmistakable airborne invulnerability silhouette
        float blend = Mathf.Clamp01(28f * dt);
        SetPivot(torsoPivot, torsoRestPos + new Vector3(0f, 0.02f, 0f), Quaternion.Euler(26f, 0f, 0f), blend);
        SetPivot(headPivot, headRestPos + new Vector3(0f, -0.22f, 0.14f), Quaternion.Euler(34f, 0f, 0f), blend);
        SetPivot(leftFootPivot, leftFootRestPos + new Vector3(0.04f, 0.44f, -0.10f), Quaternion.Euler(-58f, 0f, 0f), blend);
        SetPivot(rightFootPivot, rightFootRestPos + new Vector3(-0.04f, 0.44f, -0.10f), Quaternion.Euler(-58f, 0f, 0f), blend);
        SetPivot(leftHandPivot, leftHandRestPos + new Vector3(0.24f, 0.04f, 0.24f), Quaternion.Euler(40f, 0f, 18f), blend);
        SetPivot(rightHandPivot, rightHandRestPos + new Vector3(-0.22f, 0.04f, 0.16f), Quaternion.Euler(-68f, 12f, -16f), blend);
    }

    private void AnimateRecoveryPhase(
        float dt,
        float recoveryProgress,
        Transform visualRoot,
        Transform torsoPivot,
        Transform headPivot,
        Transform leftFootPivot,
        Transform rightFootPivot,
        Transform leftHandPivot,
        Transform rightHandPivot,
        Vector3 torsoRestPos,
        Vector3 headRestPos,
        Vector3 leftFootRestPos,
        Vector3 rightFootRestPos,
        Vector3 leftHandRestPos,
        Vector3 rightHandRestPos,
        Vector3 swordIdleEuler)
    {
        float t = Mathf.Clamp01(recoveryProgress);
        float standUp = Mathf.SmoothStep(0f, 1f, t);
        float crouchWeight = 1f - standUp;
        float rootDropY = TouchdownCrouchDropY * crouchWeight;

        if (visualRoot != null)
        {
            visualRoot.localPosition = new Vector3(0f, rootDropY, 0f);
            visualRoot.localRotation = Quaternion.identity;

            float squashXZ = 1f + (0.18f * crouchWeight);
            float squashY = 1f - (0.22f * crouchWeight);
            visualRoot.localScale = new Vector3(squashXZ, squashY, squashXZ);
        }

        // 3-point grounded skid crouch rising smoothly back onto feet
        float blend = Mathf.Clamp01(30f * dt);

        SetPivot(
            torsoPivot,
            torsoRestPos + new Vector3(0f, -0.04f * crouchWeight, 0.06f * crouchWeight),
            Quaternion.Euler(28f * crouchWeight, -12f * crouchWeight, 0f),
            blend
        );

        SetPivot(
            headPivot,
            headRestPos + new Vector3(0f, -0.06f * crouchWeight, 0.12f * crouchWeight),
            Quaternion.Euler(-10f * crouchWeight, 10f * crouchWeight, 0f),
            blend
        );

        // Compensate boot Y by -rootDropY so boots plant flush on the floor during the skid
        SetPivot(
            leftFootPivot,
            leftFootRestPos + new Vector3(-0.04f * crouchWeight, (-rootDropY) + (0.04f * crouchWeight), 0.34f * crouchWeight),
            Quaternion.Euler(-26f * crouchWeight, 0f, 0f),
            blend
        );

        SetPivot(
            rightFootPivot,
            rightFootRestPos + new Vector3(0.06f * crouchWeight, -rootDropY, -0.26f * crouchWeight),
            Quaternion.Euler(22f * crouchWeight, 0f, 0f),
            blend
        );

        // Left hand braces low near the floor for 3-point stability
        SetPivot(
            leftHandPivot,
            leftHandRestPos + new Vector3(0.14f * crouchWeight, -0.44f * crouchWeight, 0.36f * crouchWeight),
            Quaternion.Euler(52f * crouchWeight, 0f, -14f * crouchWeight),
            blend
        );

        // Right sword hand sweeps low-back for counterbalance, recovering to vertical idle grip
        Quaternion swordIdleRot = Quaternion.Euler(swordIdleEuler);
        Quaternion swordSkidRot = Quaternion.Euler(swordIdleEuler.x + 28f, swordIdleEuler.y + 24f, swordIdleEuler.z + 18f);
        SetPivot(
            rightHandPivot,
            rightHandRestPos + new Vector3(0.18f * crouchWeight, -0.14f * crouchWeight, -0.26f * crouchWeight),
            Quaternion.Slerp(swordIdleRot, swordSkidRot, crouchWeight),
            blend
        );
    }

    private void SpawnTouchdownDust(Transform playerTransform, Transform leftFootPivot, Transform rightFootPivot)
    {
        if (playerTransform == null)
        {
            return;
        }

        // Spawn directly at grounded boot level (not the previous frame's mid-air tucked foot pivots)
        Vector3 spawnOrigin = new Vector3(
            playerTransform.position.x,
            playerTransform.position.y - 0.94f,
            playerTransform.position.z
        );

        Vector3 forward = playerTransform.forward;
        forward.y = 0f;
        if (forward.sqrMagnitude > 0.001f)
        {
            forward.Normalize();
        }
        else
        {
            forward = Vector3.forward;
        }

        Vector3 right = Vector3.Cross(Vector3.up, forward).normalized;

        for (int i = 0; i < DustPoolCount; i++)
        {
            Transform puff = _dustTransforms[i];
            if (puff == null)
            {
                continue;
            }

            float sideSign = -1f;
            if ((i % 2) == 1)
            {
                sideSign = 1f;
            }

            float spreadScale = 1.0f;
            if (i >= 2)
            {
                spreadScale = 1.55f;
            }

            Vector3 offset = (right * (sideSign * 0.22f * spreadScale)) + (forward * (0.12f - (0.14f * i)));
            puff.position = spawnOrigin + offset;
            puff.rotation = Quaternion.Euler(i * 35f, i * 65f, i * 25f);
            puff.localScale = new Vector3(0.08f, 0.06f, 0.08f);
            puff.gameObject.SetActive(true);

            _dustVelocities[i] = (right * (sideSign * (1.3f + (0.35f * spreadScale))))
                + (forward * (-1.3f - (0.25f * i)))
                + (Vector3.up * (0.48f + (0.18f * (i % 2))));
            _dustTimers[i] = 0f;
            _dustActive[i] = true;
        }
    }

    private void SetPivot(Transform pivot, Vector3 targetPos, Quaternion targetRot, float blend)
    {
        if (pivot == null)
        {
            return;
        }

        pivot.localPosition = Vector3.Lerp(pivot.localPosition, targetPos, blend);
        pivot.localRotation = Quaternion.Slerp(pivot.localRotation, targetRot, blend);
    }
}
