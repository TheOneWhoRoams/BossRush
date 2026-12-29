using System.Collections;
using UnityEngine;

public class TutorialGauntletHazards
{
    private const float MaxArenaSafeRadius = 17.5f;
    private const float WaveWidth = 16.0f;
    private const float WaveDepth = 0.72f;
    public const float LowWaveHeight = 0.72f;
    public const float HighWaveHeight = 3.40f;

    private readonly Transform _playerTransform;
    private readonly CharacterController _playerController;
    private readonly PlayerMotor _playerMotor;
    private readonly Resources _playerResources;
    private readonly CameraHandler _cameraHandler;
    private readonly CombatAudioController _audioController;

    private Vector3 _arenaCenter;
    private float _floorY;
    private GameObject _activeMarker;
    private Material _activeMarkerMat;
    private GameObject _activeWave;
    private Material _activeWaveMat;
    private bool _lastWaveFailed;

    public Vector3 ArenaCenter { get { return _arenaCenter; } }
    public float FloorY { get { return _floorY; } }
    public bool LastWaveFailed { get { return _lastWaveFailed; } }

    public TutorialGauntletHazards(
        Transform playerTransform,
        CharacterController playerController,
        PlayerMotor playerMotor,
        Resources playerResources,
        CameraHandler cameraHandler,
        CombatAudioController audioController,
        GameObject bossRoot)
    {
        _playerTransform = playerTransform;
        _playerController = playerController;
        _playerMotor = playerMotor;
        _playerResources = playerResources;
        _cameraHandler = cameraHandler;
        _audioController = audioController;
        ResolveArenaBounds(bossRoot);
    }

    public static IEnumerator WaitSeconds(float duration)
    {
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed = elapsed + Time.deltaTime;
            yield return null;
        }
    }

    public void PlayCue(CombatAudioCueId cueId)
    {
        if (_audioController != null) { _audioController.PlayCue(cueId); }
    }

    public void OrientPlayerAndCameraToward(Vector3 worldTarget)
    {
        if (_playerTransform == null) { return; }

        Vector3 flatDir = worldTarget - _playerTransform.position;
        flatDir.y = 0f;
        if (flatDir.sqrMagnitude < 0.001f) { return; }
        flatDir.Normalize();
        _playerTransform.rotation = Quaternion.LookRotation(flatDir, Vector3.up);

        Camera cam = Camera.main;
        if (cam != null && _cameraHandler != null)
        {
            Vector3 lookOrigin = _playerTransform.position + _cameraHandler.DefaultOffset - (flatDir * _cameraHandler.DefaultDistance);
            Vector3 lookFocus = _playerTransform.position + _cameraHandler.DefaultOffset + (flatDir * 8f);
            cam.transform.position = lookOrigin;
            cam.transform.LookAt(lookFocus);
            _cameraHandler.SnapAnglesToTransform(cam.transform);
        }
    }

    public IEnumerator RunForcedWaveHitRoutine(Color waveColor)
    {
        Vector3 waveDir = GetFlatDirectionFromPlayerToOpenSpace();
        Vector3 waveStart = ClampToArena(_playerTransform.position + (waveDir * 10.5f));
        Vector3 sweepDir = ResolveSweepDirection(waveStart, waveDir);

        OrientPlayerAndCameraToward(waveStart);
        SpawnWaveBar(waveStart, sweepDir, LowWaveHeight, waveColor);
        PlayCue(CombatAudioCueId.BossRootSweepWindup);

        float speed = 3.4f;
        bool hasHit = false;
        while (hasHit == false)
        {
            Vector3 currentPos = _activeWave.transform.position + (sweepDir * speed * Time.deltaTime);
            currentPos.y = _floorY + (LowWaveHeight * 0.5f);
            _activeWave.transform.position = currentPos;

            Vector3 toPlayer = _playerTransform.position - currentPos;
            toPlayer.y = 0f;
            if (Vector3.Dot(toPlayer, sweepDir) <= 0.45f)
            {
                hasHit = true;
                _playerResources.IsInvulnerable = false;
                _playerResources.TakeDamage(35f);
                PlayCue(CombatAudioCueId.PlayerHurt);
            }
            yield return null;
        }

        ClearWave();
    }

    public IEnumerator SweepWaveAndEvaluateRoutine(float waveHeight, float speed, Color waveColor)
    {
        _lastWaveFailed = false;
        Vector3 waveDir = GetFlatDirectionFromPlayerToOpenSpace();
        Vector3 waveStart = ClampToArena(_playerTransform.position + (waveDir * 12.5f));
        Vector3 sweepDir = ResolveSweepDirection(waveStart, waveDir);

        SpawnWaveBar(waveStart, sweepDir, waveHeight, waveColor);
        PlayCue(CombatAudioCueId.BossRootSweepWhoosh);

        bool playerWasHit = false;
        bool passedPlayer = false;
        float travelDistance = 0f;

        while (travelDistance < 21.0f)
        {
            float step = speed * Time.deltaTime;
            travelDistance = travelDistance + step;

            Vector3 wavePos = _activeWave.transform.position + (sweepDir * step);
            wavePos.y = _floorY + (waveHeight * 0.5f);
            _activeWave.transform.position = wavePos;

            Vector3 rel = _playerTransform.position - wavePos;
            Vector3 flatRel = new Vector3(rel.x, 0f, rel.z);
            float along = Vector3.Dot(flatRel, sweepDir);
            Vector3 rightAxis = new Vector3(-sweepDir.z, 0f, sweepDir.x);
            float lateral = Mathf.Abs(Vector3.Dot(flatRel, rightAxis));

            if (Mathf.Abs(along) <= (WaveDepth * 0.5f + 0.42f) && lateral <= (WaveWidth * 0.5f + 0.35f))
            {
                bool verticallyOverlapping = GetPlayerFeetY() < (_floorY + waveHeight - 0.08f);
                if (verticallyOverlapping == true && playerWasHit == false)
                {
                    bool isDodgingSafely = _playerResources.CanTakeDamage() == false
                        || (_playerMotor != null && _playerMotor.IsInRollIFrames == true);

                    if (isDodgingSafely == false)
                    {
                        playerWasHit = true;
                        _playerResources.TakeDamage(20f);
                        PlayCue(CombatAudioCueId.PlayerHurt);
                    }
                }
            }

            if (along < -2.2f)
            {
                passedPlayer = true;
                break;
            }
            yield return null;
        }

        ClearWave();
        _lastWaveFailed = playerWasHit == true || passedPlayer == false;
    }

    public void SpawnBeaconMarker(Vector3 pos, float diameter, float height, Color color, bool isFloatingOrb)
    {
        ClearMarker();

        _activeMarker = new GameObject("TutorialBeacon");
        _activeMarker.transform.position = pos;
        _activeMarkerMat = CreateUnlitMaterial(color);

        if (isFloatingOrb == true)
        {
            CreateUnlitPrimitive(PrimitiveType.Sphere, _activeMarker.transform, Vector3.zero, new Vector3(diameter, diameter, diameter), _activeMarkerMat);
        }
        else
        {
            CreateUnlitPrimitive(PrimitiveType.Cylinder, _activeMarker.transform, new Vector3(0f, 0.14f, 0f), new Vector3(diameter * 2f, 0.14f, diameter * 2f), _activeMarkerMat);
            float pillarH = Mathf.Max(2.4f, height);
            CreateUnlitPrimitive(PrimitiveType.Cylinder, _activeMarker.transform, new Vector3(0f, pillarH * 0.5f, 0f), new Vector3(0.42f, pillarH * 0.5f, 0.42f), _activeMarkerMat);
        }
    }

    public void SpawnWaveBar(Vector3 startPos, Vector3 sweepDir, float height, Color color)
    {
        ClearWave();

        _activeWave = GameObject.CreatePrimitive(PrimitiveType.Cube);
        _activeWave.name = "TutorialHazardWave";
        Object.Destroy(_activeWave.GetComponent<Collider>());
        _activeWave.transform.position = new Vector3(startPos.x, _floorY + (height * 0.5f), startPos.z);
        _activeWave.transform.rotation = Quaternion.LookRotation(sweepDir, Vector3.up);
        _activeWave.transform.localScale = new Vector3(WaveWidth, height, WaveDepth);

        _activeWaveMat = CreateUnlitMaterial(color);
        Renderer rend = _activeWave.GetComponent<Renderer>();
        rend.sharedMaterial = _activeWaveMat;
        rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    public void ClearMarker() { DestroyVisualPair(ref _activeMarker, ref _activeMarkerMat); }
    public void ClearWave() { DestroyVisualPair(ref _activeWave, ref _activeWaveMat); }
    public void ClearAll() { ClearMarker(); ClearWave(); }

    public Vector3 GetFlatDirectionToCenter(Vector3 fromPos)
    {
        Vector3 dir = _arenaCenter - fromPos;
        dir.y = 0f;
        if (dir.sqrMagnitude < 0.01f) { return Vector3.forward; }
        return dir.normalized;
    }

    public Vector3 GetFlatDirectionFromPlayerToOpenSpace()
    {
        if (Camera.main != null)
        {
            Vector3 camFwd = Camera.main.transform.forward;
            camFwd.y = 0f;
            if (camFwd.sqrMagnitude > 0.01f)
            {
                camFwd.Normalize();
                Vector3 probeOffset = (_playerTransform.position + (camFwd * 11.5f)) - _arenaCenter;
                probeOffset.y = 0f;
                if (probeOffset.magnitude <= MaxArenaSafeRadius)
                {
                    return camFwd;
                }
            }
        }

        Vector3 toCenter = _arenaCenter - _playerTransform.position;
        toCenter.y = 0f;
        if (toCenter.magnitude >= 3.5f) { return toCenter.normalized; }
        return Vector3.forward;
    }

    public Vector3 ClampToArena(Vector3 candidate)
    {
        Vector3 offset = candidate - _arenaCenter;
        offset.y = 0f;
        if (offset.magnitude > MaxArenaSafeRadius)
        {
            offset = offset.normalized * MaxArenaSafeRadius;
        }
        return new Vector3(_arenaCenter.x + offset.x, candidate.y, _arenaCenter.z + offset.z);
    }

    public float GetHorizontalDistance(Vector3 a, Vector3 b)
    {
        float dx = a.x - b.x;
        float dz = a.z - b.z;
        return Mathf.Sqrt((dx * dx) + (dz * dz));
    }

    public float GetPlayerFeetY()
    {
        if (_playerController != null) { return _playerController.bounds.min.y; }
        return _playerTransform.position.y - 0.9f;
    }

    private Vector3 ResolveSweepDirection(Vector3 waveStart, Vector3 fallbackWaveDir)
    {
        Vector3 sweepDir = _playerTransform.position - waveStart;
        sweepDir.y = 0f;
        if (sweepDir.sqrMagnitude < 0.001f) { return -fallbackWaveDir; }
        return sweepDir.normalized;
    }

    private void CreateUnlitPrimitive(PrimitiveType primitiveType, Transform parent, Vector3 localPosition, Vector3 localScale, Material material)
    {
        GameObject part = GameObject.CreatePrimitive(primitiveType);
        part.transform.SetParent(parent, false);
        part.transform.localPosition = localPosition;
        part.transform.localScale = localScale;
        Object.Destroy(part.GetComponent<Collider>());
        Renderer renderer = part.GetComponent<Renderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    private Material CreateUnlitMaterial(Color color)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
        if (shader == null) { shader = Shader.Find("Unlit/Color"); }
        Material mat = new Material(shader);
        mat.color = color;
        return mat;
    }

    private void DestroyVisualPair(ref GameObject targetObj, ref Material targetMat)
    {
        if (targetObj != null) { Object.Destroy(targetObj); targetObj = null; }
        if (targetMat != null) { Object.Destroy(targetMat); targetMat = null; }
    }

    private void ResolveArenaBounds(GameObject bossRoot)
    {
        if (bossRoot != null)
        {
            _arenaCenter = bossRoot.transform.position;
            BossTreeVisualController visuals = bossRoot.GetComponent<BossTreeVisualController>();
            if (visuals != null)
            {
                _floorY = visuals.FloorY;
                if (visuals.TrunkAnchor != null)
                {
                    _arenaCenter = new Vector3(visuals.TrunkAnchor.position.x, _floorY, visuals.TrunkAnchor.position.z);
                }
            }
            else
            {
                _floorY = bossRoot.transform.position.y;
            }
        }
        else if (_playerTransform != null)
        {
            _floorY = GetPlayerFeetY();
            _arenaCenter = new Vector3(0f, _floorY, 0f);
        }
    }
}
