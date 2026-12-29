using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class TutorialGauntletController : MonoBehaviour
{
    private const int TotalSteps = 8;
    private const float MaxArenaSafeRadius = 17.5f;
    private const float WaveWidth = 16.0f;
    private const float WaveDepth = 0.72f;
    private const float LowWaveHeight = 0.72f;
    private const float HighWaveHeight = 3.40f;

    private static readonly Color CyanAccent = new Color(0.32f, 0.84f, 0.98f, 1f);
    private static readonly Color GoldAccent = new Color(0.98f, 0.78f, 0.28f, 1f);
    private static readonly Color CrimsonAccent = new Color(0.95f, 0.30f, 0.34f, 1f);
    private static readonly Color EmeraldAccent = new Color(0.32f, 0.88f, 0.56f, 1f);

    private Transform _playerTransform;
    private CharacterController _playerController;
    private PlayerStateMachine _playerStateMachine;
    private PlayerMotor _playerMotor;
    private PlayerCombat _playerCombat;
    private PlayerHealing _playerHealing;
    private Resources _playerResources;
    private CameraHandler _cameraHandler;
    private CombatAudioController _audioController;

    private TutorialGauntletUi _ui;
    private Vector3 _arenaCenter;
    private float _floorY;

    private GameObject _activeMarker;
    private Material _activeMarkerMat;
    private GameObject _activeWave;
    private Material _activeWaveMat;
    private TutorialTargetCrystal _activeCrystal;

    private bool _crystalLightHit;
    private bool _crystalChargedHeavyHit;
    private bool _crystalRangedHit;
    private bool _playerStartedHeal;
    private bool _lastWaveFailed;

    public void BeginGauntlet(GameObject bossRootToHide)
    {
        ResolveReferences(bossRootToHide);

        if (bossRootToHide != null)
        {
            bossRootToHide.SetActive(false);
        }

        _ui = new TutorialGauntletUi();
        _ui.Build(transform);

        if (_playerHealing != null)
        {
            _playerHealing.OnHealStarted += HandleHealStarted;
        }

        StartCoroutine(RunGauntletRoutine());
    }

    private void OnDestroy()
    {
        if (_playerHealing != null)
        {
            _playerHealing.OnHealStarted -= HandleHealStarted;
        }

        ClearMarker();
        ClearWave();
        ClearCrystal();

        if (_ui != null)
        {
            _ui.Dispose();
            _ui = null;
        }
    }

    private IEnumerator RunGauntletRoutine()
    {
        yield return null;

        if (_playerTransform == null || _playerResources == null)
        {
            yield break;
        }

        _playerResources.ResetResources();
        if (_playerHealing != null)
        {
            _playerHealing.ResetFlasks();
        }

        Vector3 forwardDir = GetFlatDirectionToCenter(_playerTransform.position);
        OrientPlayerAndCameraToward(_arenaCenter);

        // STEP 1: Walk into a visible trigger
        yield return StartCoroutine(RunWalkTriggerStep(forwardDir));

        // STEP 2: Jump into an airborne trigger
        yield return StartCoroutine(RunJumpTriggerStep(forwardDir));

        // STEP 3: Movement-locked slow red wave (pseudo-cutscene)
        yield return StartCoroutine(RunForcedHitStep());

        // STEP 4: Drink healing flask (Tab)
        yield return StartCoroutine(RunHealStep());

        // STEP 5: Jump over the low red wave
        yield return StartCoroutine(RunJumpOverWaveStep());

        // STEP 6: Roll through the tall red wall (Tap Shift)
        yield return StartCoroutine(RunRollThroughHighWaveStep());

        // STEP 7: Practice Light, Charged Heavy, and Ranged attacks on Crystal
        yield return StartCoroutine(RunCombatCrystalStep());

        // STEP 8: Sprint to the golden exit beacon (Hold Shift)
        yield return StartCoroutine(RunSprintToFinishStep());

        // Complete -> Return to Main Menu
        _ui.SetStep(TotalSteps, TotalSteps, "Tutorial Complete!", "You are ready to face the Corrupted Tree. Returning to the Main Menu...", EmeraldAccent);
        PlayCue(CombatAudioCueId.UiVictory);

        yield return new WaitForSeconds(1.8f);

        if (BossSession.Instance != null)
        {
            BossSession.Instance.SetTutorialMode(false);
        }

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        SceneManager.LoadScene("MainMenu");
    }

    private IEnumerator RunWalkTriggerStep(Vector3 forwardDir)
    {
        Vector3 markerPos = ClampToArena(_playerTransform.position + (forwardDir * 6.5f));
        markerPos.y = _floorY;
        SpawnBeaconMarker(markerPos, 1.55f, 0.25f, CyanAccent, false);

        _ui.SetStep(
            1,
            TotalSteps,
            "Basic Movement",
            "Use W, A, S, D to move and your Mouse to look around. Walk into the glowing blue ring ahead.",
            CyanAccent
        );

        while (true)
        {
            if (GetHorizontalDistance(_playerTransform.position, markerPos) <= 1.75f)
            {
                break;
            }
            yield return null;
        }

        PlayCue(CombatAudioCueId.PlayerRangedChargeReady);
        ClearMarker();
        _ui.SetFeedback("Good! Now let's try jumping.", EmeraldAccent);
        yield return new WaitForSeconds(0.65f);
    }

    private IEnumerator RunJumpTriggerStep(Vector3 forwardDir)
    {
        Vector3 markerPos = ClampToArena(_playerTransform.position + (forwardDir * 6.0f));
        markerPos.y = _floorY + 2.20f;
        SpawnBeaconMarker(markerPos, 1.25f, 1.25f, GoldAccent, true);

        _ui.SetStep(
            2,
            TotalSteps,
            "Jumping",
            "Press Space to jump and reach the floating golden ring in the air.",
            GoldAccent
        );

        while (true)
        {
            float xzDist = GetHorizontalDistance(_playerTransform.position, markerPos);
            float playerTopY = GetPlayerFeetY() + 1.85f;
            if (xzDist <= 1.65f && playerTopY >= (markerPos.y - 0.55f) && GetPlayerFeetY() >= (_floorY + 0.35f))
            {
                break;
            }
            yield return null;
        }

        PlayCue(CombatAudioCueId.PlayerRangedChargeReady);
        ClearMarker();
        _ui.SetFeedback("Nice jump!", EmeraldAccent);
        yield return new WaitForSeconds(0.65f);
    }

    private IEnumerator RunForcedHitStep()
    {
        SetPlayerControlEnabled(false);

        Vector3 waveDir = GetFlatDirectionFromPlayerToOpenSpace();
        Vector3 waveStart = ClampToArena(_playerTransform.position + (waveDir * 10.5f));
        Vector3 sweepDir = (_playerTransform.position - waveStart);
        sweepDir.y = 0f;
        if (sweepDir.sqrMagnitude < 0.001f)
        {
            sweepDir = -waveDir;
        }
        else
        {
            sweepDir.Normalize();
        }

        _ui.SetStep(
            3,
            TotalSteps,
            "Incoming Danger!",
            "Movement locked — watch the slow red attack wave approaching. Red attacks deal heavy damage if they touch you.",
            CrimsonAccent
        );

        OrientPlayerAndCameraToward(waveStart);
        SpawnWaveBar(waveStart, sweepDir, LowWaveHeight, CrimsonAccent);
        PlayCue(CombatAudioCueId.BossRootSweepWindup);

        float speed = 3.4f;
        bool hasHit = false;

        while (hasHit == false)
        {
            Vector3 currentPos = _activeWave.transform.position;
            currentPos = currentPos + (sweepDir * speed * Time.deltaTime);
            currentPos.y = _floorY + (LowWaveHeight * 0.5f);
            _activeWave.transform.position = currentPos;

            Vector3 toPlayer = _playerTransform.position - currentPos;
            toPlayer.y = 0f;
            float forwardDist = Vector3.Dot(toPlayer, sweepDir);
            if (forwardDist <= 0.45f)
            {
                hasHit = true;
                _playerResources.IsInvulnerable = false;
                _playerResources.TakeDamage(35f);
                PlayCue(CombatAudioCueId.PlayerHurt);
            }

            yield return null;
        }

        ClearWave();
        _ui.SetFeedback("Ouch! Look at your Health bar in the top-left corner.", CrimsonAccent);
        yield return new WaitForSeconds(1.1f);
        SetPlayerControlEnabled(true);
    }

    private IEnumerator RunHealStep()
    {
        _playerStartedHeal = false;
        float startHp = _playerResources.CurrentHealth;

        _ui.SetStep(
            4,
            TotalSteps,
            "Healing Flask",
            "You are hurt! Press Tab to drink a Healing Flask. Be careful — drinking takes time and slows your movement!",
            EmeraldAccent
        );

        while (true)
        {
            if (_playerStartedHeal == true && _playerStateMachine.IsHealing == false)
            {
                break;
            }
            if (_playerResources.CurrentHealth > startHp + 1f && _playerStateMachine.IsHealing == false)
            {
                break;
            }
            yield return null;
        }

        PlayCue(CombatAudioCueId.PlayerRangedChargeReady);
        _ui.SetFeedback("Healed! Always wait for a safe opening before using a flask.", EmeraldAccent);
        yield return new WaitForSeconds(1.0f);
    }

    private IEnumerator RunJumpOverWaveStep()
    {
        _ui.SetStep(
            5,
            TotalSteps,
            "Jump Over Low Attacks",
            "The low red wave is coming again! Press Space right before it reaches you to jump over it without taking damage.",
            GoldAccent
        );

        bool succeeded = false;
        while (succeeded == false)
        {
            KeepPlayerHealthyForPractice();
            yield return new WaitForSeconds(0.85f);

            yield return StartCoroutine(SweepWaveAndEvaluate(LowWaveHeight, 6.2f));

            if (_lastWaveFailed == false)
            {
                succeeded = true;
                PlayCue(CombatAudioCueId.PlayerRangedChargeReady);
                _ui.SetFeedback("Well done! You cleared the low attack cleanly.", EmeraldAccent);
                yield return new WaitForSeconds(1.15f);
            }
            else
            {
                _ui.SetFeedback("You got hit! Press Space slightly earlier to leap over the red wave — trying again!", CrimsonAccent);
                yield return new WaitForSeconds(1.25f);
            }
        }
    }

    private IEnumerator RunRollThroughHighWaveStep()
    {
        _ui.SetStep(
            6,
            TotalSteps,
            "Dodge Roll Through Tall Attacks",
            "The next red wall is too tall to jump over! Tap Shift right before impact to roll straight through it without taking damage.",
            CrimsonAccent
        );

        bool succeeded = false;
        while (succeeded == false)
        {
            KeepPlayerHealthyForPractice();
            yield return new WaitForSeconds(0.95f);

            yield return StartCoroutine(SweepWaveAndEvaluate(HighWaveHeight, 6.8f));

            if (_lastWaveFailed == false)
            {
                succeeded = true;
                PlayCue(CombatAudioCueId.PlayerRangedChargeReady);
                _ui.SetFeedback("Clean dodge! Rolling makes you briefly invincible during the leap.", EmeraldAccent);
                yield return new WaitForSeconds(1.25f);
            }
            else
            {
                _ui.SetFeedback("Too tall to jump! Tap Shift (do not hold) just before the red wall touches you — trying again!", CrimsonAccent);
                yield return new WaitForSeconds(1.35f);
            }
        }
    }

    private IEnumerator RunCombatCrystalStep()
    {
        KeepPlayerHealthyForPractice();
        _crystalLightHit = false;
        _crystalChargedHeavyHit = false;
        _crystalRangedHit = false;

        Vector3 frontDir = GetFlatDirectionFromPlayerToOpenSpace();
        Vector3 meleePos = ClampToArena(_playerTransform.position + (frontDir * 5.2f));
        meleePos.y = _floorY + 1.35f;

        GameObject crystalObj = new GameObject("TutorialPracticeCrystal");
        _activeCrystal = crystalObj.AddComponent<TutorialTargetCrystal>();
        _activeCrystal.Initialize(_playerCombat, _playerTransform, meleePos, CyanAccent);
        _activeCrystal.OnCrystalHit += HandleCrystalHit;

        // 7a: Light Attack
        _ui.SetStep(
            7,
            TotalSteps,
            "Combat — Light, Charged Heavy & Ranged",
            "Step up to the glowing crystal and strike it with a Light Attack (Left Click).",
            CyanAccent
        );

        while (_crystalLightHit == false)
        {
            yield return null;
        }

        PlayCue(CombatAudioCueId.PlayerMeleeHit);
        _ui.SetStep(
            7,
            TotalSteps,
            "Combat — Charged Heavy Slam",
            "Now hold Right Click until your axe glows gold, then release to land a Charged Heavy slam on the crystal!",
            GoldAccent
        );
        _activeCrystal.SetTargetPosition(meleePos, GoldAccent);

        while (_crystalChargedHeavyHit == false)
        {
            yield return null;
        }

        PlayCue(CombatAudioCueId.BossCoreCrit);
        _ui.SetFeedback("Massive hit! Charged Heavy attacks break boss poise.", GoldAccent);
        yield return new WaitForSeconds(0.95f);

        // 7b: Ranged Shot
        Vector3 rangedPos = ClampToArena(_playerTransform.position + (frontDir * 12.5f));
        if (GetHorizontalDistance(_playerTransform.position, rangedPos) < 8.5f)
        {
            rangedPos = ClampToArena(_arenaCenter + (Vector3.back * 6f));
        }
        rangedPos.y = _floorY + 3.2f;
        _activeCrystal.SetTargetPosition(rangedPos, new Color(0.56f, 0.88f, 1.0f, 1f));

        _ui.SetStep(
            7,
            TotalSteps,
            "Combat — Ranged Shot",
            "The crystal floated out of reach! Hold R to charge a Ranged Shot, aim at the crystal, and release to shatter it.",
            CyanAccent
        );

        while (_crystalRangedHit == false)
        {
            yield return null;
        }

        PlayCue(CombatAudioCueId.BossCoreShockwaveBoom);
        _activeCrystal.TriggerShatter();
        _ui.SetFeedback("Crystal shattered! One last step.", EmeraldAccent);
        yield return new WaitForSeconds(1.1f);
        ClearCrystal();
    }

    private IEnumerator RunSprintToFinishStep()
    {
        KeepPlayerHealthyForPractice();

        Vector3 exitDir = GetFlatDirectionFromPlayerToOpenSpace();
        Vector3 exitPos = ClampToArena(_playerTransform.position + (exitDir * 15.0f));
        if (GetHorizontalDistance(_playerTransform.position, exitPos) < 10f)
        {
            exitPos = ClampToArena(_arenaCenter - (exitDir * 12.0f));
        }
        exitPos.y = _floorY;

        SpawnBeaconMarker(exitPos, 2.0f, 4.5f, GoldAccent, false);

        _ui.SetStep(
            8,
            TotalSteps,
            "Sprint to the Finish!",
            "Hold Shift while moving to Sprint! Race into the golden exit pillar to complete the tutorial and return to the Main Menu.",
            GoldAccent
        );

        float sprintedTime = 0f;
        while (true)
        {
            if (_playerStateMachine != null && _playerStateMachine.CurrentState == PlayerState.Sprinting)
            {
                sprintedTime = sprintedTime + Time.deltaTime;
            }

            if (GetHorizontalDistance(_playerTransform.position, exitPos) <= 2.15f)
            {
                if (sprintedTime >= 0.30f)
                {
                    break;
                }
                _ui.SetFeedback("Hold Shift while moving so you Sprint into the golden pillar!", GoldAccent);
            }

            yield return null;
        }

        ClearMarker();
    }

    private IEnumerator SweepWaveAndEvaluate(float waveHeight, float speed)
    {
        _lastWaveFailed = false;
        Vector3 waveDir = GetFlatDirectionFromPlayerToOpenSpace();
        Vector3 waveStart = ClampToArena(_playerTransform.position + (waveDir * 12.5f));
        Vector3 sweepDir = _playerTransform.position - waveStart;
        sweepDir.y = 0f;
        if (sweepDir.sqrMagnitude < 0.001f)
        {
            sweepDir = -waveDir;
        }
        else
        {
            sweepDir.Normalize();
        }

        SpawnWaveBar(waveStart, sweepDir, waveHeight, CrimsonAccent);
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
            float along = Vector3.Dot(new Vector3(rel.x, 0f, rel.z), sweepDir);
            Vector3 rightAxis = new Vector3(-sweepDir.z, 0f, sweepDir.x);
            float lateral = Mathf.Abs(Vector3.Dot(new Vector3(rel.x, 0f, rel.z), rightAxis));

            if (Mathf.Abs(along) <= (WaveDepth * 0.5f + 0.42f) && lateral <= (WaveWidth * 0.5f + 0.35f))
            {
                float feetY = GetPlayerFeetY();
                float waveTopY = _floorY + waveHeight;
                bool verticallyOverlapping = feetY < (waveTopY - 0.08f);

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

    private void HandleHealStarted()
    {
        _playerStartedHeal = true;
    }

    private void HandleCrystalHit(bool isLight, bool isChargedHeavy, bool isRanged)
    {
        if (isLight == true)
        {
            _crystalLightHit = true;
        }
        if (isChargedHeavy == true)
        {
            _crystalChargedHeavyHit = true;
        }
        if (isRanged == true)
        {
            _crystalRangedHit = true;
        }
    }

    private void KeepPlayerHealthyForPractice()
    {
        if (_playerResources != null && _playerResources.CurrentHealth < _playerResources.MaxHealth * 0.75f)
        {
            _playerResources.Heal(_playerResources.MaxHealth);
        }
        if (_playerHealing != null && _playerHealing.CurrentFlasks < 2)
        {
            _playerHealing.ResetFlasks();
        }
    }

    private void SetPlayerControlEnabled(bool enabled)
    {
        if (_playerMotor != null)
        {
            _playerMotor.enabled = enabled;
        }
        if (_playerCombat != null)
        {
            _playerCombat.enabled = enabled;
        }
        if (_playerHealing != null)
        {
            _playerHealing.enabled = enabled;
        }
        if (enabled == false && _playerStateMachine != null)
        {
            _playerStateMachine.SetState(PlayerState.Idle);
        }
    }

    private void SpawnBeaconMarker(Vector3 pos, float diameter, float height, Color color, bool isFloatingOrb)
    {
        ClearMarker();

        _activeMarker = new GameObject("TutorialBeacon");
        _activeMarkerMat = CreateUnlitMaterial(color);

        if (isFloatingOrb == true)
        {
            _activeMarker.transform.position = pos;
            GameObject orb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            orb.transform.SetParent(_activeMarker.transform, false);
            orb.transform.localScale = new Vector3(diameter, diameter, diameter);
            Destroy(orb.GetComponent<Collider>());
            Renderer orbRend = orb.GetComponent<Renderer>();
            orbRend.sharedMaterial = _activeMarkerMat;
            orbRend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        else
        {
            _activeMarker.transform.position = pos;

            GameObject basePad = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            basePad.transform.SetParent(_activeMarker.transform, false);
            basePad.transform.localPosition = new Vector3(0f, 0.14f, 0f);
            basePad.transform.localScale = new Vector3(diameter * 2f, 0.14f, diameter * 2f);
            Destroy(basePad.GetComponent<Collider>());
            Renderer padRend = basePad.GetComponent<Renderer>();
            padRend.sharedMaterial = _activeMarkerMat;
            padRend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            float pillarH = Mathf.Max(2.4f, height);
            GameObject beam = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            beam.transform.SetParent(_activeMarker.transform, false);
            beam.transform.localPosition = new Vector3(0f, pillarH * 0.5f, 0f);
            beam.transform.localScale = new Vector3(0.42f, pillarH * 0.5f, 0.42f);
            Destroy(beam.GetComponent<Collider>());
            Renderer beamRend = beam.GetComponent<Renderer>();
            beamRend.sharedMaterial = _activeMarkerMat;
            beamRend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
    }

    private void OrientPlayerAndCameraToward(Vector3 worldTarget)
    {
        if (_playerTransform == null)
        {
            return;
        }

        Vector3 flatDir = worldTarget - _playerTransform.position;
        flatDir.y = 0f;
        if (flatDir.sqrMagnitude < 0.001f)
        {
            return;
        }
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

    private void SpawnWaveBar(Vector3 startPos, Vector3 sweepDir, float height, Color color)
    {
        ClearWave();

        _activeWave = GameObject.CreatePrimitive(PrimitiveType.Cube);
        _activeWave.name = "TutorialHazardWave";
        Destroy(_activeWave.GetComponent<Collider>());

        _activeWave.transform.position = new Vector3(startPos.x, _floorY + (height * 0.5f), startPos.z);
        _activeWave.transform.rotation = Quaternion.LookRotation(sweepDir, Vector3.up);
        _activeWave.transform.localScale = new Vector3(WaveWidth, height, WaveDepth);

        _activeWaveMat = CreateUnlitMaterial(color);
        Renderer rend = _activeWave.GetComponent<Renderer>();
        rend.sharedMaterial = _activeWaveMat;
        rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    private Material CreateUnlitMaterial(Color color)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
        if (shader == null)
        {
            shader = Shader.Find("Unlit/Color");
        }
        Material mat = new Material(shader);
        mat.color = color;
        return mat;
    }

    private void ClearMarker()
    {
        if (_activeMarker != null)
        {
            Destroy(_activeMarker);
            _activeMarker = null;
        }
        if (_activeMarkerMat != null)
        {
            Destroy(_activeMarkerMat);
            _activeMarkerMat = null;
        }
    }

    private void ClearWave()
    {
        if (_activeWave != null)
        {
            Destroy(_activeWave);
            _activeWave = null;
        }
        if (_activeWaveMat != null)
        {
            Destroy(_activeWaveMat);
            _activeWaveMat = null;
        }
    }

    private void ClearCrystal()
    {
        if (_activeCrystal != null)
        {
            _activeCrystal.OnCrystalHit -= HandleCrystalHit;
            Destroy(_activeCrystal.gameObject);
            _activeCrystal = null;
        }
    }

    private Vector3 GetFlatDirectionToCenter(Vector3 fromPos)
    {
        Vector3 dir = _arenaCenter - fromPos;
        dir.y = 0f;
        if (dir.sqrMagnitude < 0.01f)
        {
            return Vector3.forward;
        }
        return dir.normalized;
    }

    private Vector3 GetFlatDirectionFromPlayerToOpenSpace()
    {
        if (Camera.main != null)
        {
            Vector3 camFwd = Camera.main.transform.forward;
            camFwd.y = 0f;
            if (camFwd.sqrMagnitude > 0.01f)
            {
                camFwd.Normalize();
                Vector3 probe = _playerTransform.position + (camFwd * 11.5f);
                Vector3 probeOffset = probe - _arenaCenter;
                probeOffset.y = 0f;
                if (probeOffset.magnitude <= MaxArenaSafeRadius)
                {
                    return camFwd;
                }
            }
        }

        Vector3 toCenter = _arenaCenter - _playerTransform.position;
        toCenter.y = 0f;
        if (toCenter.magnitude >= 3.5f)
        {
            return toCenter.normalized;
        }
        return Vector3.forward;
    }

    private Vector3 ClampToArena(Vector3 candidate)
    {
        Vector3 offset = candidate - _arenaCenter;
        offset.y = 0f;
        if (offset.magnitude > MaxArenaSafeRadius)
        {
            offset = offset.normalized * MaxArenaSafeRadius;
        }
        return new Vector3(_arenaCenter.x + offset.x, candidate.y, _arenaCenter.z + offset.z);
    }

    private float GetHorizontalDistance(Vector3 a, Vector3 b)
    {
        float dx = a.x - b.x;
        float dz = a.z - b.z;
        return Mathf.Sqrt((dx * dx) + (dz * dz));
    }

    private float GetPlayerFeetY()
    {
        if (_playerController != null)
        {
            return _playerController.bounds.min.y;
        }
        return _playerTransform.position.y - 0.9f;
    }

    private void PlayCue(CombatAudioCueId cueId)
    {
        if (_audioController != null)
        {
            _audioController.PlayCue(cueId);
        }
    }

    private void ResolveReferences(GameObject bossRoot)
    {
        _playerStateMachine = FindAnyObjectByType<PlayerStateMachine>();
        if (_playerStateMachine != null)
        {
            _playerTransform = _playerStateMachine.transform;
            _playerController = _playerStateMachine.GetComponent<CharacterController>();
            _playerMotor = _playerStateMachine.GetComponent<PlayerMotor>();
            _playerCombat = _playerStateMachine.GetComponent<PlayerCombat>();
            _playerHealing = _playerStateMachine.GetComponent<PlayerHealing>();
            _playerResources = _playerStateMachine.GetComponent<Resources>();
        }

        _cameraHandler = FindAnyObjectByType<CameraHandler>();
        _audioController = FindAnyObjectByType<CombatAudioController>();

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
