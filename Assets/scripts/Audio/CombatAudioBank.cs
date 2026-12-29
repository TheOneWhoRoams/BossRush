using UnityEngine;

[CreateAssetMenu(fileName = "CombatAudioBank", menuName = "BossRush/Combat Audio Bank")]
public class CombatAudioBank : ScriptableObject
{
    [Header("Player — Combat")]
    [SerializeField] private SoundCueSlot playerLightSwing = new SoundCueSlot(0.80f, 0.94f, 1.08f, false, 4f, 45f, 0.04f);
    [SerializeField] private SoundCueSlot playerHeavySwing = new SoundCueSlot(0.90f, 0.92f, 1.04f, false, 4f, 45f, 0.06f);
    [SerializeField] private SoundCueSlot playerMeleeHit = new SoundCueSlot(0.90f, 0.92f, 1.08f, true, 6f, 45f, 0.04f);
    [SerializeField] private SoundCueSlot playerRangedChargeLoop = new SoundCueSlot(0.65f, 1.00f, 1.00f, false, 4f, 45f, 0.00f);
    [SerializeField] private SoundCueSlot playerRangedChargeReady = new SoundCueSlot(0.80f, 0.98f, 1.03f, false, 4f, 45f, 0.05f);
    [SerializeField] private SoundCueSlot playerRangedShot = new SoundCueSlot(0.92f, 0.95f, 1.05f, false, 4f, 45f, 0.05f);

    [Header("Player — Movement & Survival")]
    [SerializeField] private SoundCueSlot playerRollLeap = new SoundCueSlot(0.72f, 0.95f, 1.06f, false, 4f, 45f, 0.05f);
    [SerializeField] private SoundCueSlot playerRollSkid = new SoundCueSlot(0.68f, 0.94f, 1.06f, false, 4f, 45f, 0.05f);
    [SerializeField] private SoundCueSlot playerJump = new SoundCueSlot(0.65f, 0.95f, 1.06f, false, 4f, 45f, 0.05f);
    [SerializeField] private SoundCueSlot playerFlaskDrink = new SoundCueSlot(0.85f, 0.97f, 1.03f, false, 4f, 45f, 0.10f);
    [SerializeField] private SoundCueSlot playerHurt = new SoundCueSlot(0.92f, 0.92f, 1.08f, false, 4f, 45f, 0.12f);
    [SerializeField] private SoundCueSlot playerDeath = new SoundCueSlot(0.95f, 0.96f, 1.02f, false, 4f, 45f, 0.25f);

    [Header("Boss — Core, Stagger & Phase 2")]
    [SerializeField] private SoundCueSlot bossCoreCrit = new SoundCueSlot(0.95f, 0.97f, 1.05f, false, 6f, 60f, 0.05f);
    [SerializeField] private SoundCueSlot bossBarkRetract = new SoundCueSlot(0.88f, 0.94f, 1.06f, true, 8f, 55f, 0.10f);
    [SerializeField] private SoundCueSlot bossStaggerCollapse = new SoundCueSlot(1.00f, 0.95f, 1.03f, true, 12f, 65f, 0.20f);
    [SerializeField] private SoundCueSlot bossCoreBounce = new SoundCueSlot(0.92f, 0.95f, 1.08f, true, 8f, 55f, 0.05f);
    [SerializeField] private SoundCueSlot bossPhase2Roar = new SoundCueSlot(1.00f, 0.96f, 1.02f, false, 12f, 70f, 0.50f);
    [SerializeField] private SoundCueSlot bossDeath = new SoundCueSlot(1.00f, 0.96f, 1.02f, false, 12f, 70f, 0.50f);

    [Header("Boss — Vine Lash & Root Sweep")]
    [SerializeField] private SoundCueSlot bossVineCoilTelegraph = new SoundCueSlot(0.88f, 0.95f, 1.05f, true, 10f, 55f, 0.06f);
    [SerializeField] private SoundCueSlot bossVineWhip = new SoundCueSlot(0.95f, 0.92f, 1.08f, true, 10f, 55f, 0.05f);
    [SerializeField] private SoundCueSlot bossTrunkSlamImpact = new SoundCueSlot(1.00f, 0.94f, 1.04f, true, 12f, 65f, 0.10f);
    [SerializeField] private SoundCueSlot bossRootSweepWindup = new SoundCueSlot(0.85f, 0.95f, 1.05f, true, 12f, 60f, 0.10f);
    [SerializeField] private SoundCueSlot bossRootSweepWhoosh = new SoundCueSlot(0.92f, 0.94f, 1.06f, true, 12f, 60f, 0.10f);

    [Header("Boss — Focus Lens")]
    [SerializeField] private SoundCueSlot bossFocusChargeLoop = new SoundCueSlot(0.75f, 1.00f, 1.00f, true, 12f, 65f, 0.00f);
    [SerializeField] private SoundCueSlot bossFocusLockSnap = new SoundCueSlot(0.95f, 0.98f, 1.03f, false, 10f, 65f, 0.05f);
    [SerializeField] private SoundCueSlot bossFocusBeamFire = new SoundCueSlot(1.00f, 0.95f, 1.05f, true, 14f, 70f, 0.06f);
    [SerializeField] private SoundCueSlot bossFocusChasingLoop = new SoundCueSlot(0.85f, 1.00f, 1.00f, true, 14f, 70f, 0.00f);

    [Header("Boss — Bloom & Volatiles (Offscreen Alert Included)")]
    [SerializeField] private SoundCueSlot bossBloomCastAlert = new SoundCueSlot(0.95f, 0.96f, 1.04f, false, 12f, 70f, 0.20f);
    [SerializeField] private SoundCueSlot bossBloomEmerge = new SoundCueSlot(0.82f, 0.92f, 1.08f, true, 10f, 55f, 0.08f);
    [SerializeField] private SoundCueSlot bossVolatileArmBeep = new SoundCueSlot(0.90f, 0.96f, 1.08f, true, 8f, 45f, 0.06f);
    [SerializeField] private SoundCueSlot bossVolatileExplode = new SoundCueSlot(0.92f, 0.92f, 1.08f, true, 10f, 50f, 0.06f);

    [Header("Boss — Glyph Rupture & Shockwave")]
    [SerializeField] private SoundCueSlot bossRuneChargeLoop = new SoundCueSlot(0.80f, 1.00f, 1.00f, true, 14f, 65f, 0.00f);
    [SerializeField] private SoundCueSlot bossCoreShockwaveBoom = new SoundCueSlot(1.00f, 0.95f, 1.04f, false, 14f, 70f, 0.15f);
    [SerializeField] private SoundCueSlot bossOuterRingBurst = new SoundCueSlot(0.95f, 0.94f, 1.05f, true, 16f, 70f, 0.12f);

    [Header("UI — Encounter Outcomes")]
    [SerializeField] private SoundCueSlot uiVictory = new SoundCueSlot(0.90f, 1.00f, 1.00f, false, 4f, 45f, 0.25f);
    [SerializeField] private SoundCueSlot uiDefeat = new SoundCueSlot(0.90f, 1.00f, 1.00f, false, 4f, 45f, 0.25f);

    public void PopulateLookup(SoundCueSlot[] slots, CombatAudioCategory[] categories)
    {
        if (slots == null || categories == null)
        {
            return;
        }

        int expected = (int)CombatAudioCueId.Count;
        if (slots.Length < expected || categories.Length < expected)
        {
            return;
        }

        for (int i = 0; i < expected; i++)
        {
            slots[i] = null;
            categories[i] = CombatAudioCategory.Boss;
        }

        Register(slots, categories, CombatAudioCueId.PlayerLightSwing, playerLightSwing, CombatAudioCategory.Player);
        Register(slots, categories, CombatAudioCueId.PlayerHeavySwing, playerHeavySwing, CombatAudioCategory.Player);
        Register(slots, categories, CombatAudioCueId.PlayerMeleeHit, playerMeleeHit, CombatAudioCategory.Player);
        Register(slots, categories, CombatAudioCueId.PlayerRangedChargeLoop, playerRangedChargeLoop, CombatAudioCategory.Player);
        Register(slots, categories, CombatAudioCueId.PlayerRangedChargeReady, playerRangedChargeReady, CombatAudioCategory.Player);
        Register(slots, categories, CombatAudioCueId.PlayerRangedShot, playerRangedShot, CombatAudioCategory.Player);
        Register(slots, categories, CombatAudioCueId.PlayerRollLeap, playerRollLeap, CombatAudioCategory.Player);
        Register(slots, categories, CombatAudioCueId.PlayerRollSkid, playerRollSkid, CombatAudioCategory.Player);
        Register(slots, categories, CombatAudioCueId.PlayerJump, playerJump, CombatAudioCategory.Player);
        Register(slots, categories, CombatAudioCueId.PlayerFlaskDrink, playerFlaskDrink, CombatAudioCategory.Player);
        Register(slots, categories, CombatAudioCueId.PlayerHurt, playerHurt, CombatAudioCategory.Player);
        Register(slots, categories, CombatAudioCueId.PlayerDeath, playerDeath, CombatAudioCategory.Player);

        Register(slots, categories, CombatAudioCueId.BossCoreCrit, bossCoreCrit, CombatAudioCategory.Boss);
        Register(slots, categories, CombatAudioCueId.BossBarkRetract, bossBarkRetract, CombatAudioCategory.Boss);
        Register(slots, categories, CombatAudioCueId.BossStaggerCollapse, bossStaggerCollapse, CombatAudioCategory.Boss);
        Register(slots, categories, CombatAudioCueId.BossCoreBounce, bossCoreBounce, CombatAudioCategory.Boss);
        Register(slots, categories, CombatAudioCueId.BossPhase2Roar, bossPhase2Roar, CombatAudioCategory.Boss);
        Register(slots, categories, CombatAudioCueId.BossDeath, bossDeath, CombatAudioCategory.Boss);

        Register(slots, categories, CombatAudioCueId.BossVineCoilTelegraph, bossVineCoilTelegraph, CombatAudioCategory.Boss);
        Register(slots, categories, CombatAudioCueId.BossVineWhip, bossVineWhip, CombatAudioCategory.Boss);
        Register(slots, categories, CombatAudioCueId.BossTrunkSlamImpact, bossTrunkSlamImpact, CombatAudioCategory.Boss);
        Register(slots, categories, CombatAudioCueId.BossRootSweepWindup, bossRootSweepWindup, CombatAudioCategory.Boss);
        Register(slots, categories, CombatAudioCueId.BossRootSweepWhoosh, bossRootSweepWhoosh, CombatAudioCategory.Boss);
        Register(slots, categories, CombatAudioCueId.BossFocusChargeLoop, bossFocusChargeLoop, CombatAudioCategory.Boss);
        Register(slots, categories, CombatAudioCueId.BossFocusLockSnap, bossFocusLockSnap, CombatAudioCategory.Boss);
        Register(slots, categories, CombatAudioCueId.BossFocusBeamFire, bossFocusBeamFire, CombatAudioCategory.Boss);
        Register(slots, categories, CombatAudioCueId.BossFocusChasingLoop, bossFocusChasingLoop, CombatAudioCategory.Boss);
        Register(slots, categories, CombatAudioCueId.BossBloomCastAlert, bossBloomCastAlert, CombatAudioCategory.Boss);
        Register(slots, categories, CombatAudioCueId.BossBloomEmerge, bossBloomEmerge, CombatAudioCategory.Boss);
        Register(slots, categories, CombatAudioCueId.BossVolatileArmBeep, bossVolatileArmBeep, CombatAudioCategory.Boss);
        Register(slots, categories, CombatAudioCueId.BossVolatileExplode, bossVolatileExplode, CombatAudioCategory.Boss);
        Register(slots, categories, CombatAudioCueId.BossRuneChargeLoop, bossRuneChargeLoop, CombatAudioCategory.Boss);
        Register(slots, categories, CombatAudioCueId.BossCoreShockwaveBoom, bossCoreShockwaveBoom, CombatAudioCategory.Boss);
        Register(slots, categories, CombatAudioCueId.BossOuterRingBurst, bossOuterRingBurst, CombatAudioCategory.Boss);

        Register(slots, categories, CombatAudioCueId.UiVictory, uiVictory, CombatAudioCategory.Ui);
        Register(slots, categories, CombatAudioCueId.UiDefeat, uiDefeat, CombatAudioCategory.Ui);
    }

    public SoundCueSlot GetSlot(CombatAudioCueId cueId)
    {
        if (cueId == CombatAudioCueId.PlayerLightSwing) { return playerLightSwing; }
        if (cueId == CombatAudioCueId.PlayerHeavySwing) { return playerHeavySwing; }
        if (cueId == CombatAudioCueId.PlayerMeleeHit) { return playerMeleeHit; }
        if (cueId == CombatAudioCueId.PlayerRangedChargeLoop) { return playerRangedChargeLoop; }
        if (cueId == CombatAudioCueId.PlayerRangedChargeReady) { return playerRangedChargeReady; }
        if (cueId == CombatAudioCueId.PlayerRangedShot) { return playerRangedShot; }
        if (cueId == CombatAudioCueId.PlayerRollLeap) { return playerRollLeap; }
        if (cueId == CombatAudioCueId.PlayerRollSkid) { return playerRollSkid; }
        if (cueId == CombatAudioCueId.PlayerJump) { return playerJump; }
        if (cueId == CombatAudioCueId.PlayerFlaskDrink) { return playerFlaskDrink; }
        if (cueId == CombatAudioCueId.PlayerHurt) { return playerHurt; }
        if (cueId == CombatAudioCueId.PlayerDeath) { return playerDeath; }

        if (cueId == CombatAudioCueId.BossCoreCrit) { return bossCoreCrit; }
        if (cueId == CombatAudioCueId.BossBarkRetract) { return bossBarkRetract; }
        if (cueId == CombatAudioCueId.BossStaggerCollapse) { return bossStaggerCollapse; }
        if (cueId == CombatAudioCueId.BossCoreBounce) { return bossCoreBounce; }
        if (cueId == CombatAudioCueId.BossPhase2Roar) { return bossPhase2Roar; }
        if (cueId == CombatAudioCueId.BossDeath) { return bossDeath; }

        if (cueId == CombatAudioCueId.BossVineCoilTelegraph) { return bossVineCoilTelegraph; }
        if (cueId == CombatAudioCueId.BossVineWhip) { return bossVineWhip; }
        if (cueId == CombatAudioCueId.BossTrunkSlamImpact) { return bossTrunkSlamImpact; }
        if (cueId == CombatAudioCueId.BossRootSweepWindup) { return bossRootSweepWindup; }
        if (cueId == CombatAudioCueId.BossRootSweepWhoosh) { return bossRootSweepWhoosh; }
        if (cueId == CombatAudioCueId.BossFocusChargeLoop) { return bossFocusChargeLoop; }
        if (cueId == CombatAudioCueId.BossFocusLockSnap) { return bossFocusLockSnap; }
        if (cueId == CombatAudioCueId.BossFocusBeamFire) { return bossFocusBeamFire; }
        if (cueId == CombatAudioCueId.BossFocusChasingLoop) { return bossFocusChasingLoop; }
        if (cueId == CombatAudioCueId.BossBloomCastAlert) { return bossBloomCastAlert; }
        if (cueId == CombatAudioCueId.BossBloomEmerge) { return bossBloomEmerge; }
        if (cueId == CombatAudioCueId.BossVolatileArmBeep) { return bossVolatileArmBeep; }
        if (cueId == CombatAudioCueId.BossVolatileExplode) { return bossVolatileExplode; }
        if (cueId == CombatAudioCueId.BossRuneChargeLoop) { return bossRuneChargeLoop; }
        if (cueId == CombatAudioCueId.BossCoreShockwaveBoom) { return bossCoreShockwaveBoom; }
        if (cueId == CombatAudioCueId.BossOuterRingBurst) { return bossOuterRingBurst; }

        if (cueId == CombatAudioCueId.UiVictory) { return uiVictory; }
        if (cueId == CombatAudioCueId.UiDefeat) { return uiDefeat; }

        return null;
    }

    private void Register(
        SoundCueSlot[] slots,
        CombatAudioCategory[] categories,
        CombatAudioCueId cueId,
        SoundCueSlot slot,
        CombatAudioCategory category)
    {
        int index = (int)cueId;
        slots[index] = slot;
        categories[index] = category;
    }
}
