using UnityEngine;

public class WardenMirrorManager
{
    public const int MaxCombatMirrors = 4;
    public const int FinalMeasureRingCount = 8;

    private const float ShieldHalfWidth = 1.85f;

    private WardenMirrorVisuals _visuals;
    private WardenFragileMirrorSet _fragileSet;
    private WardenMirrorVisualSlot[] _combatMirrors;
    private WardenMirrorVisualSlot[] _finalRingMirrors;

    private float _arenaFloorY;
    private float _plazaRadius = 18.5f;
    private Vector2 _plazaCenterXZ = new Vector2(0f, -1.5f);
    private int _activeCombatMirrorCount;
    private int _finalMeasureRingActiveCount;
    private int _spawnSequenceCounter;
    private bool _isInitialized;

    private readonly Vector3[] _scratchPersistentPositions = new Vector3[MaxCombatMirrors];

    public int ActiveCombatMirrorCount { get { return _activeCombatMirrorCount; } }
    public bool HasActiveCombatMirror { get { return _activeCombatMirrorCount > 0; } }
    public int FinalMeasureRingActiveCount { get { return _finalMeasureRingActiveCount; } }
    public WardenFragileMirrorSet FragileMirrors { get { return _fragileSet; } }

    public void Initialize(Transform ownerRoot, float arenaFloorY, float plazaRadius)
    {
        _arenaFloorY = arenaFloorY;
        _plazaRadius = Mathf.Max(6.0f, plazaRadius);
        if (_isInitialized == true) { return; }

        _visuals = new WardenMirrorVisuals();
        _visuals.Initialize(ownerRoot);

        _combatMirrors = new WardenMirrorVisualSlot[MaxCombatMirrors];
        for (int i = 0; i < MaxCombatMirrors; i++) { _combatMirrors[i] = _visuals.CreateMirrorSlot("CombatMirror_" + i.ToString(), true); }

        _finalRingMirrors = new WardenMirrorVisualSlot[FinalMeasureRingCount];
        for (int i = 0; i < FinalMeasureRingCount; i++) { _finalRingMirrors[i] = _visuals.CreateMirrorSlot("FinalMeasureMirror_" + i.ToString(), false); }

        _fragileSet = new WardenFragileMirrorSet();
        _fragileSet.Initialize(ownerRoot, _visuals, _arenaFloorY, _plazaCenterXZ, _plazaRadius);
        _isInitialized = true;
    }

    public void SetPlazaCenter(Vector2 plazaCenterXZ)
    {
        _plazaCenterXZ = plazaCenterXZ;
        if (_fragileSet != null) { _fragileSet.SetPlazaCenter(plazaCenterXZ); }
    }

    public void Tick(float deltaTime)
    {
        if (_isInitialized == false || _visuals == null) { return; }
        float safeDt = Mathf.Min(deltaTime, 0.05f);
        for (int i = 0; i < MaxCombatMirrors; i++) { _visuals.UpdateSlotVisuals(_combatMirrors[i], safeDt); }
        for (int i = 0; i < FinalMeasureRingCount; i++) { _visuals.UpdateSlotVisuals(_finalRingMirrors[i], safeDt); }
        _visuals.TickShatterBursts(safeDt);
    }

    public int SpawnCombatMirror(Vector3 worldPos, Vector3 faceTargetPos)
    {
        if (_isInitialized == false) { return -1; }
        Vector3 clampedPos = ClampMirrorPosition(worldPos);
        int slotIndex = FindFreeOrOldestCombatSlot();
        WardenMirrorVisualSlot slot = _combatMirrors[slotIndex];

        if (slot.IsActive == true)
        {
            _visuals.TriggerShatterBurst(slot.Position, slot.Root.rotation);
            _visuals.SetCoverWedgeState(slot, faceTargetPos, false);
        }
        else { _activeCombatMirrorCount = _activeCombatMirrorCount + 1; }

        Vector3 faceDir = faceTargetPos - clampedPos;
        faceDir.y = 0f;
        if (faceDir.sqrMagnitude < 0.001f)
        {
            faceDir = new Vector3(_plazaCenterXZ.x - clampedPos.x, 0f, _plazaCenterXZ.y - clampedPos.z);
            if (faceDir.sqrMagnitude < 0.001f) { faceDir = Vector3.forward; }
        }
        faceDir = faceDir.normalized;

        _spawnSequenceCounter = _spawnSequenceCounter + 1;
        ActivateMirrorSlot(slot, clampedPos, faceDir, _spawnSequenceCounter);
        return slotIndex;
    }

    public void SpawnMirrorNearFlank(Vector3 bossPos, Vector3 playerPos, float sideSign)
    {
        if (_isInitialized == false) { return; }
        float sign = 1f;
        if (sideSign < 0f) { sign = -1f; }

        Vector3 plazaCenter = new Vector3(_plazaCenterXZ.x, _arenaFloorY, _plazaCenterXZ.y);
        Vector3 toPlayer = playerPos - bossPos;
        toPlayer.y = 0f;
        if (toPlayer.sqrMagnitude < 0.01f) { toPlayer = Vector3.forward; }
        else { toPlayer = toPlayer.normalized; }

        Vector3 right = new Vector3(toPlayer.z, 0f, -toPlayer.x);
        // Project onto the outer plaza perimeter (~3m inside rim so the player has clean cover room behind the mirror!)
        float edgeRadius = Mathf.Clamp(_plazaRadius - 3.0f, 11.0f, _plazaRadius - 2.4f);
        Vector3 radialDir = (right * sign) + (toPlayer * 0.25f);
        radialDir.y = 0f;
        if (radialDir.sqrMagnitude < 0.001f) { radialDir = Vector3.right * sign; }
        else { radialDir = radialDir.normalized; }

        Vector3 candidate = ClampMirrorPosition(plazaCenter + (radialDir * edgeRadius));
        for (int attempt = 0; attempt < 8; attempt++)
        {
            if (IsTooCloseToOtherCombatMirror(candidate, 7.5f) == false) { break; }
            Quaternion rot = Quaternion.Euler(0f, sign * (38f * (attempt + 1)), 0f);
            candidate = ClampMirrorPosition(plazaCenter + (rot * (radialDir * edgeRadius)));
        }

        SpawnCombatMirror(candidate, plazaCenter);
    }

    public Vector3 GetCombatMirrorPosition(int index)
    {
        if (_combatMirrors == null || index < 0 || index >= MaxCombatMirrors) { return Vector3.zero; }
        return _combatMirrors[index].Position;
    }

    public Vector3 GetCombatMirrorNormal(int index)
    {
        if (_combatMirrors == null || index < 0 || index >= MaxCombatMirrors) { return Vector3.forward; }
        return _combatMirrors[index].Normal;
    }

    public void SetCoverShadowHighlight(Vector3 threatOrigin, bool enabled)
    {
        if (_isInitialized == false || _combatMirrors == null) { return; }
        for (int i = 0; i < MaxCombatMirrors; i++) { _visuals.SetCoverWedgeState(_combatMirrors[i], threatOrigin, enabled); }
    }

    public bool IsPointShieldedByMirror(Vector3 threatOrigin, Vector3 targetPoint)
    {
        if (_isInitialized == false || _combatMirrors == null || _activeCombatMirrorCount <= 0) { return false; }
        Vector2 threatXZ = new Vector2(threatOrigin.x, threatOrigin.z);
        Vector2 targetXZ = new Vector2(targetPoint.x, targetPoint.z);

        for (int i = 0; i < MaxCombatMirrors; i++)
        {
            WardenMirrorVisualSlot slot = _combatMirrors[i];
            if (slot.IsActive == false) { continue; }
            Vector2 mirrorCenter = new Vector2(slot.Position.x, slot.Position.z);
            Vector2 mirrorRight = new Vector2(slot.Normal.z, -slot.Normal.x);
            if (mirrorRight.sqrMagnitude < 0.0001f) { mirrorRight = Vector2.right; }
            else { mirrorRight = mirrorRight.normalized; }
            if (SegmentsIntersect2D(threatXZ, targetXZ, mirrorCenter - (mirrorRight * ShieldHalfWidth), mirrorCenter + (mirrorRight * ShieldHalfWidth)) == true) { return true; }
        }
        return false;
    }

    public void DamageAllCombatMirrors(float crackProgress01)
    {
        if (_isInitialized == false || _combatMirrors == null) { return; }
        for (int i = 0; i < MaxCombatMirrors; i++)
        {
            if (_combatMirrors[i].IsActive == true) { _visuals.ApplyCrackVisual(_combatMirrors[i], crackProgress01); }
        }
    }

    private void ClearMirrorSlots(WardenMirrorVisualSlot[] slots, bool shatter, bool hideWedge)
    {
        if (slots == null) { return; }
        for (int i = 0; i < slots.Length; i++)
        {
            WardenMirrorVisualSlot slot = slots[i];
            if (shatter == true && slot.IsActive == true && _visuals != null) { _visuals.TriggerShatterBurst(slot.Position, slot.Root.rotation); }
            if (hideWedge == true && _visuals != null) { _visuals.SetCoverWedgeState(slot, Vector3.zero, false); }
            slot.IsActive = false;
            slot.CrackLevel = 0f;
            if (slot.Root != null) { slot.Root.gameObject.SetActive(false); }
        }
    }

    public void ShatterAllCombatMirrors()
    {
        if (_isInitialized == false) { return; }
        ClearMirrorSlots(_combatMirrors, true, true);
        _activeCombatMirrorCount = 0;
    }

    public void SpawnFinalMeasureRing(Vector3 center, float radius)
    {
        if (_isInitialized == false || _finalRingMirrors == null) { return; }
        float safeRadius = Mathf.Clamp(radius, 4.0f, _plazaRadius - 1.5f);
        Vector3 floorCenter = new Vector3(center.x, _arenaFloorY, center.z);
        for (int i = 0; i < FinalMeasureRingCount; i++)
        {
            float angleRad = (((360f / FinalMeasureRingCount) * i) + 22.5f) * Mathf.Deg2Rad;
            Vector3 pos = floorCenter + new Vector3(Mathf.Sin(angleRad) * safeRadius, 0f, Mathf.Cos(angleRad) * safeRadius);
            ActivateMirrorSlot(_finalRingMirrors[i], pos, (floorCenter - pos).normalized, i);
        }
        _finalMeasureRingActiveCount = FinalMeasureRingCount;
    }

    public Vector3 GetFinalMeasureMirrorPosition(int index)
    {
        if (_finalRingMirrors == null || index < 0 || index >= FinalMeasureRingCount) { return Vector3.zero; }
        return _finalRingMirrors[index].Position;
    }

    public void ShatterFinalMeasureRing()
    {
        if (_isInitialized == false) { return; }
        ClearMirrorSlots(_finalRingMirrors, true, false);
        _finalMeasureRingActiveCount = 0;
    }

    public int BuildCombinedLaserWeb(
        Vector3 bossPos,
        Vector3 playerPos,
        float beamHeightY,
        float beamHitRadius,
        Vector3[] outPoints,
        out Vector3 guaranteedSafePos)
    {
        guaranteedSafePos = new Vector3(_plazaCenterXZ.x, _arenaFloorY, _plazaCenterXZ.y);
        if (_isInitialized == false || _fragileSet == null) { return 0; }

        int persistentCount = 0;
        if (_combatMirrors != null)
        {
            for (int i = 0; i < MaxCombatMirrors; i++)
            {
                if (_combatMirrors[i].IsActive == true)
                {
                    _scratchPersistentPositions[persistentCount] = _combatMirrors[i].Position;
                    persistentCount = persistentCount + 1;
                }
            }
        }

        return _fragileSet.BuildCombinedSafeStarWeb(
            bossPos,
            playerPos,
            beamHeightY,
            beamHitRadius,
            _scratchPersistentPositions,
            persistentCount,
            outPoints,
            out guaranteedSafePos
        );
    }

    public float GetNearestCoverDistanceXZ(Vector3 threatOrigin, Vector3 playerPos)
    {
        if (_isInitialized == false || _combatMirrors == null || _activeCombatMirrorCount <= 0) { return 0f; }
        if (IsPointShieldedByMirror(threatOrigin, playerPos) == true) { return 0f; }

        float bestDist = float.MaxValue;
        for (int i = 0; i < MaxCombatMirrors; i++)
        {
            WardenMirrorVisualSlot slot = _combatMirrors[i];
            if (slot == null || slot.IsActive == false) { continue; }
            Vector3 away = slot.Position - threatOrigin;
            away.y = 0f;
            if (away.sqrMagnitude < 0.001f) { away = -slot.Normal; away.y = 0f; }
            Vector3 coverPos = slot.Position + (away.normalized * 2.0f);
            float dist = Vector2.Distance(new Vector2(playerPos.x, playerPos.z), new Vector2(coverPos.x, coverPos.z));
            if (dist < bestDist) { bestDist = dist; }
        }
        if (bestDist == float.MaxValue) { return 0f; }
        return bestDist;
    }

    public Vector3 ComputeMirrorRepulsionXZ(Vector3 position, float clearanceRadius)
    {
        if (_isInitialized == false || _combatMirrors == null || clearanceRadius <= 0.01f)
        {
            return Vector3.zero;
        }

        Vector3 totalPush = Vector3.zero;
        float radiusSq = clearanceRadius * clearanceRadius;
        for (int i = 0; i < MaxCombatMirrors; i++)
        {
            WardenMirrorVisualSlot slot = _combatMirrors[i];
            if (slot == null || slot.IsActive == false)
            {
                continue;
            }

            Vector3 diff = position - slot.Position;
            diff.y = 0f;
            float distSq = diff.sqrMagnitude;
            if (distSq >= radiusSq)
            {
                continue;
            }

            float dist = Mathf.Sqrt(distSq);
            float strength = 1.0f - (dist / clearanceRadius);
            Vector3 away = Vector3.forward;
            if (dist > 0.001f)
            {
                away = diff / dist;
            }

            totalPush = totalPush + (away * strength);
        }

        totalPush.y = 0f;
        return totalPush;
    }

    public void ClearAllImmediate()
    {
        ClearMirrorSlots(_combatMirrors, false, true);
        ClearMirrorSlots(_finalRingMirrors, false, false);
        if (_fragileSet != null) { _fragileSet.ClearImmediate(); }
        if (_visuals != null) { _visuals.ClearBurstsImmediate(); }
        _activeCombatMirrorCount = 0;
        _finalMeasureRingActiveCount = 0;
    }

    public void Dispose()
    {
        ClearAllImmediate();
        if (_fragileSet != null) { _fragileSet.Dispose(); _fragileSet = null; }
        if (_visuals != null) { _visuals.Dispose(); _visuals = null; }
        _combatMirrors = null;
        _finalRingMirrors = null;
        _isInitialized = false;
    }

    private void ActivateMirrorSlot(WardenMirrorVisualSlot slot, Vector3 pos, Vector3 normal, int sequence)
    {
        slot.IsActive = true;
        slot.Position = pos;
        slot.Normal = normal;
        slot.SpawnAge = 0f;
        slot.CrackLevel = 0f;
        slot.SpawnSequence = sequence;
        slot.Root.position = pos;
        slot.Root.rotation = Quaternion.LookRotation(normal, Vector3.up);
        slot.Root.gameObject.SetActive(true);
        _visuals.ApplyCrackVisual(slot, 0f);
        _visuals.UpdateSlotVisuals(slot, 0.001f);
    }

    private int FindFreeOrOldestCombatSlot()
    {
        int oldestSlot = 0;
        int oldestSeq = int.MaxValue;
        for (int i = 0; i < MaxCombatMirrors; i++)
        {
            if (_combatMirrors[i].IsActive == false) { return i; }
            if (_combatMirrors[i].SpawnSequence < oldestSeq) { oldestSeq = _combatMirrors[i].SpawnSequence; oldestSlot = i; }
        }
        return oldestSlot;
    }

    private Vector3 ClampMirrorPosition(Vector3 worldPos)
    {
        float maxRadius = Mathf.Max(3.0f, _plazaRadius - 2.4f);
        Vector2 delta = new Vector2(worldPos.x - _plazaCenterXZ.x, worldPos.z - _plazaCenterXZ.y);
        float dist = delta.magnitude;
        if (dist > maxRadius && dist > 0.001f) { delta = (delta / dist) * maxRadius; }
        return new Vector3(_plazaCenterXZ.x + delta.x, _arenaFloorY, _plazaCenterXZ.y + delta.y);
    }

    private bool IsTooCloseToOtherCombatMirror(Vector3 candidate, float minSpacing)
    {
        float minSqr = minSpacing * minSpacing;
        for (int i = 0; i < MaxCombatMirrors; i++)
        {
            if (_combatMirrors[i].IsActive == false) { continue; }
            Vector3 diff = _combatMirrors[i].Position - candidate;
            diff.y = 0f;
            if (diff.sqrMagnitude < minSqr) { return true; }
        }
        return false;
    }

    private static bool SegmentsIntersect2D(Vector2 a1, Vector2 a2, Vector2 b1, Vector2 b2)
    {
        Vector2 r = a2 - a1;
        Vector2 s = b2 - b1;
        float rxs = (r.x * s.y) - (r.y * s.x);
        if (Mathf.Abs(rxs) < 0.0001f) { return false; }
        Vector2 qmp = b1 - a1;
        float t = ((qmp.x * s.y) - (qmp.y * s.x)) / rxs;
        float u = ((qmp.x * r.y) - (qmp.y * r.x)) / rxs;
        if (t > 0.02f && t <= 1.0f && u >= 0.0f && u <= 1.0f) { return true; }
        return false;
    }
}
