using UnityEngine;

public class WardenPlateMotionController
{
    private const float SignificantMoveThreshold = 0.24f;
    private const float MinVelocitySqr = 0.0001f;

    private WardenPlateRuntime[] _plates;
    private Transform _coreTransform;
    private Light _coreLight;

    private WardenFormId _currentForm = WardenFormId.Sentinel;
    private WardenPlatePose[] _targetPoseBuffer;

    private Vector3 _coreStartPos;
    private Vector3 _coreStartScale;
    private Vector3 _coreTargetPos;
    private Vector3 _coreTargetScale;

    private float _morphElapsed;
    private float _morphTotalWindow;
    private bool _isMorphing;
    private float _idleTime;
    private int _detachedCount;

    public WardenFormId CurrentForm { get { return _currentForm; } }
    public bool IsMorphing { get { return _isMorphing; } }
    public int DetachedPlateCount { get { return _detachedCount; } }

    public void Initialize(WardenPlateRuntime[] plates, Transform coreTransform, Light coreLight)
    {
        _plates = plates;
        _coreTransform = coreTransform;
        _coreLight = coreLight;
        _targetPoseBuffer = new WardenPlatePose[WardenPoseLibrary.PlateCount];
        ApplyFormImmediate(WardenFormId.Sentinel);
    }

    public void ApplyFormImmediate(WardenFormId formId)
    {
        if (_plates == null)
        {
            return;
        }

        _currentForm = formId;
        _isMorphing = false;
        _morphElapsed = 0f;
        _morphTotalWindow = 0f;

        Vector3 corePos;
        Vector3 coreScale;
        WardenPoseLibrary.PopulateFormPoses(formId, _targetPoseBuffer, out corePos, out coreScale);

        _coreTargetPos = corePos;
        _coreTargetScale = coreScale;
        _coreStartPos = corePos;
        _coreStartScale = coreScale;

        if (_coreTransform != null)
        {
            _coreTransform.localPosition = corePos;
            _coreTransform.localScale = coreScale;
        }

        _detachedCount = 0;

        for (int i = 0; i < _plates.Length; i++)
        {
            WardenPlateRuntime slot = _plates[i];
            WardenPlatePose pose = _targetPoseBuffer[i];
            Quaternion targetRot = Quaternion.Euler(pose.LocalEuler);

            slot.StartPosition = pose.LocalPosition;
            slot.StartRotation = targetRot;
            slot.StartScale = pose.LocalScale;

            slot.TargetPosition = pose.LocalPosition;
            slot.TargetRotation = targetRot;
            slot.TargetScale = pose.LocalScale;
            slot.ControlPoint = pose.LocalPosition;
            slot.IsDetachedInTarget = pose.IsDetached;
            slot.MovesSignificantly = false;
            slot.Delay = 0f;
            slot.Duration = 0.01f;

            if (pose.IsDetached == true)
            {
                _detachedCount = _detachedCount + 1;
            }

            if (slot.RootTransform != null)
            {
                slot.RootTransform.localPosition = pose.LocalPosition;
                slot.RootTransform.localRotation = targetRot;
            }

            if (slot.VisualTransform != null)
            {
                slot.VisualTransform.localScale = pose.LocalScale;
            }

            if (slot.Trail != null)
            {
                slot.Trail.emitting = false;
                slot.Trail.Clear();
            }
        }
    }

    public void BeginMorph(
        WardenFormId targetForm,
        float morphDuration,
        float arcCurveStrength,
        float staggerSpread,
        bool enableFlightTrails)
    {
        if (_plates == null)
        {
            return;
        }

        _currentForm = targetForm;
        _morphElapsed = 0f;
        _isMorphing = true;

        float safeDuration = Mathf.Max(0.08f, morphDuration);
        float safeStagger = Mathf.Max(0f, staggerSpread);
        float maxWindow = safeDuration;

        Vector3 corePos;
        Vector3 coreScale;
        WardenPoseLibrary.PopulateFormPoses(targetForm, _targetPoseBuffer, out corePos, out coreScale);

        if (_coreTransform != null)
        {
            _coreStartPos = _coreTransform.localPosition;
            _coreStartScale = _coreTransform.localScale;
        }
        else
        {
            _coreStartPos = corePos;
            _coreStartScale = coreScale;
        }

        _coreTargetPos = corePos;
        _coreTargetScale = coreScale;

        _detachedCount = 0;

        for (int i = 0; i < _plates.Length; i++)
        {
            WardenPlateRuntime slot = _plates[i];
            WardenPlatePose pose = _targetPoseBuffer[i];

            slot.StartPosition = slot.RootTransform.localPosition;
            slot.StartRotation = slot.RootTransform.localRotation;
            slot.StartScale = slot.VisualTransform.localScale;

            slot.TargetPosition = pose.LocalPosition;
            slot.TargetRotation = Quaternion.Euler(pose.LocalEuler);
            slot.TargetScale = pose.LocalScale;
            slot.IsDetachedInTarget = pose.IsDetached;

            if (pose.IsDetached == true)
            {
                _detachedCount = _detachedCount + 1;
            }

            Vector3 delta = slot.TargetPosition - slot.StartPosition;
            float dist = delta.magnitude;
            slot.MovesSignificantly = dist >= SignificantMoveThreshold;

            slot.ControlPoint = WardenIdleMotionHelper.ComputeCurvedControlPoint(
                slot.StartPosition,
                slot.TargetPosition,
                delta,
                dist,
                pose.ArcBias,
                arcCurveStrength,
                slot.MovesSignificantly
            );

            slot.Delay = pose.PeelOrder * safeStagger;
            slot.Duration = safeDuration;

            float endWindow = slot.Delay + slot.Duration;
            if (endWindow > maxWindow)
            {
                maxWindow = endWindow;
            }

            if (slot.Trail != null)
            {
                slot.Trail.Clear();
                if (enableFlightTrails == true && slot.MovesSignificantly == true)
                {
                    slot.Trail.emitting = true;
                }
                else
                {
                    slot.Trail.emitting = false;
                }
            }
        }

        _morphTotalWindow = maxWindow;
    }

    public void Tick(float deltaTime, float velocityStretchAmount, bool enableFlightTrails)
    {
        if (_plates == null)
        {
            return;
        }

        _idleTime = _idleTime + deltaTime;

        if (_isMorphing == true)
        {
            TickMorph(deltaTime, velocityStretchAmount, enableFlightTrails);
        }
        else
        {
            WardenIdleMotionHelper.TickIdle(
                _currentForm,
                _idleTime,
                _plates,
                _coreTransform,
                _coreLight,
                _coreTargetPos,
                _coreTargetScale
            );
        }
    }

    private void TickMorph(float deltaTime, float velocityStretchAmount, bool enableFlightTrails)
    {
        _morphElapsed = _morphElapsed + deltaTime;

        float coreT = Mathf.Clamp01(_morphElapsed / Mathf.Max(0.08f, _morphTotalWindow * 0.72f));
        float coreEased = WardenIdleMotionHelper.SmoothWhipEase(coreT);
        if (_coreTransform != null)
        {
            _coreTransform.localPosition = Vector3.Lerp(_coreStartPos, _coreTargetPos, coreEased);
            _coreTransform.localScale = Vector3.Lerp(_coreStartScale, _coreTargetScale, coreEased);
            _coreTransform.localRotation = Quaternion.Euler(_idleTime * 90f, _idleTime * 145f, 0f);
        }

        bool anyActive = false;

        for (int i = 0; i < _plates.Length; i++)
        {
            WardenPlateRuntime slot = _plates[i];
            float localTime = _morphElapsed - slot.Delay;

            if (localTime <= 0f)
            {
                anyActive = true;
                continue;
            }

            float rawT = Mathf.Clamp01(localTime / slot.Duration);
            if (rawT < 1f)
            {
                anyActive = true;
            }

            float u = WardenIdleMotionHelper.SmoothWhipEase(rawT);
            Vector3 curvedPos = WardenIdleMotionHelper.EvaluateQuadraticBezier(slot.StartPosition, slot.ControlPoint, slot.TargetPosition, u);
            Vector3 tangent = WardenIdleMotionHelper.EvaluateQuadraticBezierTangent(slot.StartPosition, slot.ControlPoint, slot.TargetPosition, u);

            slot.RootTransform.localPosition = curvedPos;

            Quaternion baseRot = Quaternion.Slerp(slot.StartRotation, slot.TargetRotation, u);
            Vector3 baseScale = Vector3.Lerp(slot.StartScale, slot.TargetScale, u);

            if (slot.MovesSignificantly == true && rawT < 1f)
            {
                ApplyVelocitySmear(slot, rawT, tangent, baseRot, baseScale, velocityStretchAmount);
            }
            else
            {
                slot.RootTransform.localRotation = baseRot;
                slot.VisualTransform.localScale = baseScale;
            }

            if (slot.Trail != null)
            {
                bool shouldEmit = enableFlightTrails == true && slot.MovesSignificantly == true && rawT > 0.02f && rawT < 0.94f;
                slot.Trail.emitting = shouldEmit;
            }
        }

        if (anyActive == false && _morphElapsed >= _morphTotalWindow)
        {
            _isMorphing = false;
            for (int i = 0; i < _plates.Length; i++)
            {
                if (_plates[i].Trail != null)
                {
                    _plates[i].Trail.emitting = false;
                }
            }
        }
    }

    private void ApplyVelocitySmear(
        WardenPlateRuntime slot,
        float rawT,
        Vector3 tangent,
        Quaternion baseRot,
        Vector3 baseScale,
        float velocityStretchAmount)
    {
        float dist = Vector3.Distance(slot.StartPosition, slot.TargetPosition);
        float distFactor = Mathf.Clamp01(dist * 0.42f);

        // Strong mid-arc "smooshy" streak that snaps into a brief elastic crystal settle on arrival
        float arcBell = Mathf.Sin(rawT * Mathf.PI);
        float streakEnvelope = Mathf.Pow(Mathf.Max(0f, arcBell), 0.72f);

        if (tangent.sqrMagnitude > MinVelocitySqr)
        {
            Quaternion flightRot = Quaternion.FromToRotation(Vector3.up, tangent.normalized);
            float alignWeight = Mathf.Clamp01(arcBell * 1.18f) * distFactor;
            slot.RootTransform.localRotation = Quaternion.Slerp(baseRot, flightRot, alignWeight);
        }
        else
        {
            slot.RootTransform.localRotation = baseRot;
        }

        float stretchY = 1f + (velocityStretchAmount * streakEnvelope * distFactor);
        float squashXZ = 1f / Mathf.Sqrt(Mathf.Max(1f, stretchY));

        // Crisp elastic overshoot pop during final 20% snap-in
        if (rawT > 0.80f)
        {
            float settleT = (rawT - 0.80f) / 0.20f;
            float snapPulse = Mathf.Sin(settleT * Mathf.PI) * 0.14f * distFactor;
            stretchY = Mathf.Max(0.75f, stretchY - snapPulse);
            squashXZ = squashXZ + (snapPulse * 0.85f);
        }

        slot.VisualTransform.localScale = new Vector3(
            baseScale.x * squashXZ,
            baseScale.y * stretchY,
            baseScale.z * squashXZ
        );
    }
}
