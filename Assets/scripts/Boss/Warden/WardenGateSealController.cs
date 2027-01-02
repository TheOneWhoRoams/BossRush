using UnityEngine;

public class WardenGateSealController : MonoBehaviour
{
    private const int BladeCount = 8;

    public enum SealState
    {
        SealedOnGate = 0,
        ChargingShatter = 1,
        FlyingToWarden = 2,
        AbsorbedHalo = 3
    }

    [Header("References")]
    [SerializeField] private WardenVisualController targetWarden;
    [SerializeField] private Texture2D outerBaguaTexture;
    [SerializeField] private Texture2D innerFuluTexture;
    [SerializeField] private Texture2D taijiCoreTexture;

    [Header("Gate & Halo Placement")]
    [SerializeField] private float gateSealDiameter = 8.8f;
    [SerializeField] private float haloDiameter = 5.2f;
    [SerializeField] private Vector3 haloLocalOffset = new Vector3(0.0f, 4.78f, -0.95f);

    [Header("Colors (Cinnabar Crimson-Gold Daoist Seal)")]
    [SerializeField] private Color sealedCrimsonColor = new Color(1.00f, 0.16f, 0.08f, 0.96f);
    [SerializeField] private Color sealedGoldColor = new Color(1.00f, 0.78f, 0.28f, 0.94f);
    [SerializeField] private Color enragedCrimsonColor = new Color(1.00f, 0.28f, 0.08f, 1.00f);
    [SerializeField] private Color enragedGoldColor = new Color(1.00f, 0.88f, 0.36f, 1.00f);

    [Header("Timing & Motion")]
    [SerializeField] private float spinSpeed = 14f;
    [SerializeField] private float chargeDuration = 0.42f;
    [SerializeField] private float absorbFlightDuration = 0.72f;
    [SerializeField] private float flightArcSpread = 4.2f;

    private SealState _state = SealState.SealedOnGate;
    private float _stateTimer;
    private float _spinAngle;
    private float _absorbFlashTimer;
    private bool _isBuilt;

    private WardenGateSealVisuals _vis;
    private Vector3[] _bladeStartPos;
    private Vector3[] _bladeCtrlPos;
    private Quaternion[] _bladeStartRot;

    private Vector3 _ringsStartPos;
    private Quaternion _ringsStartRot;
    private Vector3 _ringsStartScale;

    public SealState CurrentState { get { return _state; } }

    private void Awake()
    {
        EnsureBuilt();
    }

    private void OnDestroy()
    {
        if (_vis != null)
        {
            _vis.Dispose();
            _vis = null;
        }
    }

    private void Update()
    {
        EnsureBuilt();
        if (_vis == null || _vis.SealRoot == null) { return; }
        float dt = Mathf.Min(Time.deltaTime, 0.05f);

        if (_state == SealState.SealedOnGate) { TickSealedOnGate(dt); }
        else if (_state == SealState.ChargingShatter) { TickChargingShatter(dt); }
        else if (_state == SealState.FlyingToWarden) { TickFlyingToWarden(dt); }
        else { TickAbsorbedHalo(dt); }
    }

    public void SetEnrageAbsorbed(bool absorbed, WardenVisualController warden)
    {
        if (warden != null) { targetWarden = warden; }
        EnsureBuilt();

        if (absorbed == true)
        {
            if (_state == SealState.SealedOnGate)
            {
                _state = SealState.ChargingShatter;
                _stateTimer = 0f;
            }
        }
        else
        {
            ResetToGateImmediate();
        }
    }

    public void ApplyAbsorbedImmediate(WardenVisualController warden)
    {
        if (warden != null) { targetWarden = warden; }
        EnsureBuilt();
        _state = SealState.AbsorbedHalo;
        _stateTimer = 0f;
        _absorbFlashTimer = 0f;
        _vis.SetBladeTrails(false);
        if (_vis.FrameRingRoot != null) { _vis.FrameRingRoot.gameObject.SetActive(true); }
        if (_vis.SealLight != null) { _vis.SealLight.intensity = 2.8f; }
        _vis.SetRingColors(enragedCrimsonColor, enragedGoldColor, 1.55f);
        TickAbsorbedHalo(0.016f);
    }

    public void ResetToGateImmediate()
    {
        EnsureBuilt();
        _state = SealState.SealedOnGate;
        _stateTimer = 0f;
        _vis.SetBladeTrails(false);
        _vis.SetRingColors(sealedCrimsonColor, sealedGoldColor, 1.15f);

        _vis.SealRoot.position = transform.position;
        _vis.SealRoot.rotation = transform.rotation;
        _vis.SealRoot.localScale = Vector3.one;
        if (_vis.FrameRingRoot != null) { _vis.FrameRingRoot.gameObject.SetActive(true); }
        PositionBladesOnRing(transform.position, transform.rotation, gateSealDiameter * 0.54f, 1.0f, 0f);
    }

    public void EnsureBuilt()
    {
        if (_isBuilt == true && _vis != null && _vis.SealRoot != null) { return; }

        if (targetWarden == null)
        {
            targetWarden = Object.FindAnyObjectByType<WardenVisualController>();
        }

        _vis = WardenGateSealBuilder.Build(
            transform,
            BladeCount,
            gateSealDiameter,
            outerBaguaTexture,
            innerFuluTexture,
            taijiCoreTexture,
            sealedCrimsonColor,
            enragedCrimsonColor,
            enragedGoldColor
        );

        _bladeStartPos = new Vector3[BladeCount];
        _bladeCtrlPos = new Vector3[BladeCount];
        _bladeStartRot = new Quaternion[BladeCount];

        _vis.SetRingColors(sealedCrimsonColor, sealedGoldColor, 1.15f);
        PositionBladesOnRing(transform.position, transform.rotation, gateSealDiameter * 0.54f, 1.0f, 0f);
        _isBuilt = true;
    }

    private void BeginFlightToWarden()
    {
        _state = SealState.FlyingToWarden;
        _stateTimer = 0f;

        if (_vis.FrameRingRoot != null) { _vis.FrameRingRoot.gameObject.SetActive(false); }
        if (_vis.SealLight != null) { _vis.SealLight.intensity = 0.0f; }

        _ringsStartPos = _vis.SealRoot.position;
        _ringsStartRot = _vis.SealRoot.rotation;
        _ringsStartScale = _vis.SealRoot.localScale;

        Vector3 targetCenter = GetHaloWorldPosition();
        for (int i = 0; i < BladeCount; i++)
        {
            _bladeStartPos[i] = _vis.Blades[i].position;
            _bladeStartRot[i] = _vis.Blades[i].rotation;

            float angleRad = (6.2831853f * i) / BladeCount;
            Vector3 outward = (transform.right * Mathf.Cos(angleRad)) + (transform.up * Mathf.Sin(angleRad));
            Vector3 mid = Vector3.Lerp(_bladeStartPos[i], targetCenter, 0.48f);
            _bladeCtrlPos[i] = mid + (outward * flightArcSpread) + (Vector3.up * 1.4f);
        }

        _vis.SetBladeTrails(true);
    }

    private void TickSealedOnGate(float dt)
    {
        _spinAngle = _spinAngle + (spinSpeed * dt);
        float hoverY = Mathf.Sin(Time.time * 1.4f) * 0.16f;
        _vis.SealRoot.position = transform.position + new Vector3(0f, hoverY, 0f);
        _vis.SealRoot.rotation = transform.rotation;
        _vis.SealRoot.localScale = Vector3.one;

        _vis.RotateRuneLayers(_spinAngle);
        PositionBladesOnRing(_vis.SealRoot.position, _vis.SealRoot.rotation, gateSealDiameter * 0.54f, 1.0f, _spinAngle * 0.45f);

        if (_vis.SealLight != null)
        {
            _vis.SealLight.color = sealedCrimsonColor;
            _vis.SealLight.intensity = 5.5f + (Mathf.Sin(Time.time * 2.6f) * 0.9f);
        }
    }

    private void TickChargingShatter(float dt)
    {
        _stateTimer = _stateTimer + dt;
        float t = Mathf.Clamp01(_stateTimer / Mathf.Max(0.10f, chargeDuration));
        float rampSpeed = Mathf.Lerp(1.5f, 8.5f, t * t);
        _spinAngle = _spinAngle + (spinSpeed * rampSpeed * dt);

        float jitter = ((1f - t) * 0.08f) + (t * 0.16f);
        Vector3 shake = new Vector3(Mathf.Sin(Time.time * 74f) * jitter, Mathf.Cos(Time.time * 68f) * jitter, 0f);
        _vis.SealRoot.position = transform.position + shake;
        _vis.SealRoot.localScale = Vector3.one * (1f + (t * 0.12f));

        _vis.RotateRuneLayers(_spinAngle);
        _vis.SetRingColors(enragedCrimsonColor, enragedGoldColor, Mathf.Lerp(1.25f, 2.35f, t));

        float expandRadius = (gateSealDiameter * 0.54f) + (t * 1.35f);
        PositionBladesOnRing(_vis.SealRoot.position, _vis.SealRoot.rotation, expandRadius, 1.0f, _spinAngle * 0.8f);

        if (_vis.SealLight != null)
        {
            _vis.SealLight.color = enragedCrimsonColor;
            _vis.SealLight.intensity = Mathf.Lerp(6.5f, 16.0f, t);
        }

        if (t >= 1f) { BeginFlightToWarden(); }
    }

    private void TickFlyingToWarden(float dt)
    {
        _stateTimer = _stateTimer + dt;
        float rawT = Mathf.Clamp01(_stateTimer / Mathf.Max(0.15f, absorbFlightDuration));
        float u = WardenIdleMotionHelper.SmoothWhipEase(rawT);
        _spinAngle = _spinAngle + (spinSpeed * 6.5f * dt);

        Vector3 targetPos = GetHaloWorldPosition();
        Quaternion targetRot = GetHaloWorldRotation();
        float haloScaleRatio = haloDiameter / Mathf.Max(0.5f, gateSealDiameter);

        Vector3 ringCtrl = Vector3.Lerp(_ringsStartPos, targetPos, 0.5f) + (Vector3.up * 2.8f);
        _vis.SealRoot.position = WardenIdleMotionHelper.EvaluateQuadraticBezier(_ringsStartPos, ringCtrl, targetPos, u);
        _vis.SealRoot.rotation = Quaternion.Slerp(_ringsStartRot, targetRot, u);
        _vis.SealRoot.localScale = Vector3.Lerp(_ringsStartScale, Vector3.one * haloScaleRatio, u);
        _vis.RotateRuneLayers(_spinAngle);

        float haloBladeRadius = haloDiameter * 0.56f;
        for (int i = 0; i < BladeCount; i++)
        {
            float stagger = i * 0.032f;
            float bt = Mathf.Clamp01((rawT - stagger) / Mathf.Max(0.15f, 1f - (BladeCount * 0.032f)));
            float bu = WardenIdleMotionHelper.SmoothWhipEase(bt);

            Vector3 dstPos;
            Quaternion dstRot;
            ComputeBladeSlotPose(targetPos, targetRot, haloBladeRadius, i, _spinAngle * 0.65f, out dstPos, out dstRot);

            Vector3 pos = WardenIdleMotionHelper.EvaluateQuadraticBezier(_bladeStartPos[i], _bladeCtrlPos[i], dstPos, bu);
            Vector3 tan = WardenIdleMotionHelper.EvaluateQuadraticBezierTangent(_bladeStartPos[i], _bladeCtrlPos[i], dstPos, bu);
            _vis.Blades[i].position = pos;

            float arcStretch = Mathf.Sin(bt * Mathf.PI);
            if (arcStretch > 0.08f && tan.sqrMagnitude > 0.01f)
            {
                Quaternion velRot = Quaternion.LookRotation(tan.normalized, Vector3.up) * Quaternion.Euler(90f, 0f, 0f);
                _vis.Blades[i].rotation = Quaternion.Slerp(dstRot, velRot, arcStretch * 0.85f);
                _vis.Blades[i].localScale = new Vector3(0.55f, 0.65f + (arcStretch * 1.45f), 0.55f);
            }
            else
            {
                _vis.Blades[i].rotation = Quaternion.Slerp(_bladeStartRot[i], dstRot, bu);
                _vis.Blades[i].localScale = Vector3.one * Mathf.Lerp(1.0f, 0.62f, bu);
            }
        }

        if (rawT >= 1f)
        {
            _state = SealState.AbsorbedHalo;
            _absorbFlashTimer = 0.45f;
            _vis.SetBladeTrails(false);
            if (_vis.FrameRingRoot != null) { _vis.FrameRingRoot.gameObject.SetActive(true); }
            _vis.SetRingColors(enragedCrimsonColor, enragedGoldColor, 2.25f);
        }
    }

    private void TickAbsorbedHalo(float dt)
    {
        _spinAngle = _spinAngle + (spinSpeed * 1.9f * dt);
        float haloScaleRatio = haloDiameter / Mathf.Max(0.5f, gateSealDiameter);

        Vector3 haloPos = GetHaloWorldPosition();
        Quaternion haloRot = GetHaloWorldRotation();

        _vis.SealRoot.position = haloPos;
        _vis.SealRoot.rotation = haloRot;
        _vis.SealRoot.localScale = Vector3.one * haloScaleRatio;
        _vis.RotateRuneLayers(_spinAngle);

        float flashBoost = 0f;
        if (_absorbFlashTimer > 0f)
        {
            _absorbFlashTimer = Mathf.Max(0f, _absorbFlashTimer - dt);
            flashBoost = (_absorbFlashTimer / 0.45f) * 1.15f;
        }

        float pulse = 1.45f + (Mathf.Sin(Time.time * 3.4f) * 0.22f) + flashBoost;
        _vis.SetRingColors(enragedCrimsonColor, enragedGoldColor, pulse);
        PositionBladesOnRing(haloPos, haloRot, haloDiameter * 0.54f, 0.58f, _spinAngle * 0.7f);

        if (_vis.SealLight != null)
        {
            _vis.SealLight.color = enragedCrimsonColor;
            _vis.SealLight.intensity = 2.6f + (flashBoost * 9.0f);
        }
    }

    private void PositionBladesOnRing(Vector3 center, Quaternion rot, float radius, float bladeScale, float spinDeg)
    {
        if (_vis == null || _vis.Blades == null) { return; }
        for (int i = 0; i < BladeCount; i++)
        {
            Vector3 p;
            Quaternion q;
            ComputeBladeSlotPose(center, rot, radius, i, spinDeg, out p, out q);
            _vis.Blades[i].position = p;
            _vis.Blades[i].rotation = q;
            _vis.Blades[i].localScale = Vector3.one * bladeScale;
        }
    }

    private void ComputeBladeSlotPose(Vector3 center, Quaternion rot, float radius, int index, float spinDeg, out Vector3 worldPos, out Quaternion worldRot)
    {
        float deg = ((360f / BladeCount) * index) + spinDeg;
        float rad = deg * Mathf.Deg2Rad;
        Vector3 localDir = new Vector3(Mathf.Cos(rad), Mathf.Sin(rad), 0f);
        worldPos = center + (rot * (localDir * radius));
        worldRot = rot * Quaternion.Euler(0f, 0f, deg - 90f);
    }

    private Vector3 GetHaloWorldPosition()
    {
        if (targetWarden == null) { return transform.position; }
        if (targetWarden.CurrentModelArchetype == WardenModelArchetype.SwordArray)
        {
            return targetWarden.transform.TransformPoint(new Vector3(0.0f, 3.62f, -1.48f));
        }
        return targetWarden.transform.TransformPoint(haloLocalOffset);
    }

    private Quaternion GetHaloWorldRotation()
    {
        if (targetWarden == null) { return transform.rotation; }
        return targetWarden.transform.rotation;
    }
}
