using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

public static class CombatAudioPackGenerator
{
    private const string ClipsRelativeFolder = "Assets/Audio/Clips";
    private const string BankAssetPath = "Assets/Audio/DefaultCombatAudioBank.asset";

    [MenuItem("Tools/BossRush/Generate Combat SFX Pack")]
    public static void GenerateFromMenu()
    {
        string summary = GenerateAllClipsAndWireBank();
        Debug.Log("[BossRush Audio] " + summary);
    }

    public static string GenerateAllClipsAndWireBank()
    {
        EnsureFoldersExist();

        string projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
        List<string> generatedAssetPaths = new List<string>();

        // Player — Combat
        string[] lightSwings = new string[]
        {
            WriteClip(projectRoot, "player_light_swing_01.wav", CombatAudioSynthPlayer.BuildLightSwing(0), generatedAssetPaths),
            WriteClip(projectRoot, "player_light_swing_02.wav", CombatAudioSynthPlayer.BuildLightSwing(1), generatedAssetPaths),
            WriteClip(projectRoot, "player_light_swing_03.wav", CombatAudioSynthPlayer.BuildLightSwing(2), generatedAssetPaths)
        };
        string[] heavySwings = new string[]
        {
            WriteClip(projectRoot, "player_heavy_swing_01.wav", CombatAudioSynthPlayer.BuildHeavySwing(0), generatedAssetPaths),
            WriteClip(projectRoot, "player_heavy_swing_02.wav", CombatAudioSynthPlayer.BuildHeavySwing(1), generatedAssetPaths)
        };
        string[] meleeHits = new string[]
        {
            WriteClip(projectRoot, "player_melee_hit_01.wav", CombatAudioSynthPlayer.BuildMeleeHit(0), generatedAssetPaths),
            WriteClip(projectRoot, "player_melee_hit_02.wav", CombatAudioSynthPlayer.BuildMeleeHit(1), generatedAssetPaths),
            WriteClip(projectRoot, "player_melee_hit_03.wav", CombatAudioSynthPlayer.BuildMeleeHit(2), generatedAssetPaths)
        };
        string[] rangedChargeLoop = new string[] { WriteClip(projectRoot, "player_ranged_charge_loop.wav", CombatAudioSynthPlayer.BuildRangedChargeLoop(), generatedAssetPaths) };
        string[] rangedChargeReady = new string[] { WriteClip(projectRoot, "player_ranged_charge_ready.wav", CombatAudioSynthPlayer.BuildRangedChargeReady(), generatedAssetPaths) };
        string[] rangedShots = new string[]
        {
            WriteClip(projectRoot, "player_ranged_shot_01.wav", CombatAudioSynthPlayer.BuildRangedShot(0), generatedAssetPaths),
            WriteClip(projectRoot, "player_ranged_shot_02.wav", CombatAudioSynthPlayer.BuildRangedShot(1), generatedAssetPaths)
        };

        // Player — Movement & Survival
        string[] rollLeap = new string[] { WriteClip(projectRoot, "player_roll_leap.wav", CombatAudioSynthPlayer.BuildRollLeap(), generatedAssetPaths) };
        string[] rollSkid = new string[] { WriteClip(projectRoot, "player_roll_skid.wav", CombatAudioSynthPlayer.BuildRollSkid(), generatedAssetPaths) };
        string[] jump = new string[] { WriteClip(projectRoot, "player_jump.wav", CombatAudioSynthPlayer.BuildJump(), generatedAssetPaths) };
        string[] flaskDrink = new string[] { WriteClip(projectRoot, "player_flask_drink.wav", CombatAudioSynthPlayer.BuildFlaskDrink(), generatedAssetPaths) };
        string[] playerHurt = new string[]
        {
            WriteClip(projectRoot, "player_hurt_01.wav", CombatAudioSynthPlayer.BuildPlayerHurt(0), generatedAssetPaths),
            WriteClip(projectRoot, "player_hurt_02.wav", CombatAudioSynthPlayer.BuildPlayerHurt(1), generatedAssetPaths)
        };
        string[] playerDeath = new string[] { WriteClip(projectRoot, "player_death.wav", CombatAudioSynthPlayer.BuildPlayerDeath(), generatedAssetPaths) };

        // Boss — Core, Stagger & Phase 2
        string[] coreCrit = new string[]
        {
            WriteClip(projectRoot, "boss_core_crit_01.wav", CombatAudioSynthBossCore.BuildCoreCrit(0), generatedAssetPaths),
            WriteClip(projectRoot, "boss_core_crit_02.wav", CombatAudioSynthBossCore.BuildCoreCrit(1), generatedAssetPaths)
        };
        string[] barkRetract = new string[] { WriteClip(projectRoot, "boss_bark_retract.wav", CombatAudioSynthBossCore.BuildBarkRetract(), generatedAssetPaths) };
        string[] staggerCollapse = new string[] { WriteClip(projectRoot, "boss_stagger_collapse.wav", CombatAudioSynthBossCore.BuildStaggerCollapse(), generatedAssetPaths) };
        string[] coreBounce = new string[]
        {
            WriteClip(projectRoot, "boss_core_bounce_01.wav", CombatAudioSynthBossCore.BuildCoreBounce(0), generatedAssetPaths),
            WriteClip(projectRoot, "boss_core_bounce_02.wav", CombatAudioSynthBossCore.BuildCoreBounce(1), generatedAssetPaths),
            WriteClip(projectRoot, "boss_core_bounce_03.wav", CombatAudioSynthBossCore.BuildCoreBounce(2), generatedAssetPaths)
        };
        string[] phase2Roar = new string[] { WriteClip(projectRoot, "boss_phase2_roar.wav", CombatAudioSynthBossCore.BuildPhase2Roar(), generatedAssetPaths) };
        string[] bossDeath = new string[] { WriteClip(projectRoot, "boss_death.wav", CombatAudioSynthBossCore.BuildBossDeath(), generatedAssetPaths) };

        // Boss — Vine Lash & Root Sweep
        string[] vineCoil = new string[]
        {
            WriteClip(projectRoot, "boss_vine_coil_01.wav", CombatAudioSynthBossCore.BuildVineCoilTelegraph(0), generatedAssetPaths),
            WriteClip(projectRoot, "boss_vine_coil_02.wav", CombatAudioSynthBossCore.BuildVineCoilTelegraph(1), generatedAssetPaths)
        };
        string[] vineWhip = new string[]
        {
            WriteClip(projectRoot, "boss_vine_whip_01.wav", CombatAudioSynthBossCore.BuildVineWhip(0), generatedAssetPaths),
            WriteClip(projectRoot, "boss_vine_whip_02.wav", CombatAudioSynthBossCore.BuildVineWhip(1), generatedAssetPaths),
            WriteClip(projectRoot, "boss_vine_whip_03.wav", CombatAudioSynthBossCore.BuildVineWhip(2), generatedAssetPaths)
        };
        string[] trunkSlam = new string[] { WriteClip(projectRoot, "boss_trunk_slam.wav", CombatAudioSynthBossCore.BuildTrunkSlamImpact(), generatedAssetPaths) };
        string[] rootWindup = new string[] { WriteClip(projectRoot, "boss_root_sweep_windup.wav", CombatAudioSynthBossCore.BuildRootSweepWindup(), generatedAssetPaths) };
        string[] rootWhoosh = new string[] { WriteClip(projectRoot, "boss_root_sweep_whoosh.wav", CombatAudioSynthBossCore.BuildRootSweepWhoosh(), generatedAssetPaths) };

        // Boss — Focus Lens
        string[] focusChargeLoop = new string[] { WriteClip(projectRoot, "boss_focus_charge_loop.wav", CombatAudioSynthBossMagic.BuildFocusChargeLoop(), generatedAssetPaths) };
        string[] focusLockSnap = new string[] { WriteClip(projectRoot, "boss_focus_lock_snap.wav", CombatAudioSynthBossMagic.BuildFocusLockSnap(), generatedAssetPaths) };
        string[] focusBeamFire = new string[]
        {
            WriteClip(projectRoot, "boss_focus_beam_fire_01.wav", CombatAudioSynthBossMagic.BuildFocusBeamFire(0), generatedAssetPaths),
            WriteClip(projectRoot, "boss_focus_beam_fire_02.wav", CombatAudioSynthBossMagic.BuildFocusBeamFire(1), generatedAssetPaths)
        };
        string[] focusChasingLoop = new string[] { WriteClip(projectRoot, "boss_focus_chasing_loop.wav", CombatAudioSynthBossMagic.BuildFocusChasingLoop(), generatedAssetPaths) };

        // Boss — Bloom & Volatiles
        string[] bloomCastAlert = new string[] { WriteClip(projectRoot, "boss_bloom_cast_alert.wav", CombatAudioSynthBossMagic.BuildBloomCastAlert(), generatedAssetPaths) };
        string[] bloomEmerge = new string[]
        {
            WriteClip(projectRoot, "boss_bloom_emerge_01.wav", CombatAudioSynthBossMagic.BuildBloomEmerge(0), generatedAssetPaths),
            WriteClip(projectRoot, "boss_bloom_emerge_02.wav", CombatAudioSynthBossMagic.BuildBloomEmerge(1), generatedAssetPaths)
        };
        string[] volatileArmBeep = new string[]
        {
            WriteClip(projectRoot, "boss_volatile_arm_beep_01.wav", CombatAudioSynthBossMagic.BuildVolatileArmBeep(0), generatedAssetPaths),
            WriteClip(projectRoot, "boss_volatile_arm_beep_02.wav", CombatAudioSynthBossMagic.BuildVolatileArmBeep(1), generatedAssetPaths)
        };
        string[] volatileExplode = new string[]
        {
            WriteClip(projectRoot, "boss_volatile_explode_01.wav", CombatAudioSynthBossMagic.BuildVolatileExplode(0), generatedAssetPaths),
            WriteClip(projectRoot, "boss_volatile_explode_02.wav", CombatAudioSynthBossMagic.BuildVolatileExplode(1), generatedAssetPaths),
            WriteClip(projectRoot, "boss_volatile_explode_03.wav", CombatAudioSynthBossMagic.BuildVolatileExplode(2), generatedAssetPaths)
        };

        // Boss — Glyph Rupture & Shockwave
        string[] runeChargeLoop = new string[] { WriteClip(projectRoot, "boss_rune_charge_loop.wav", CombatAudioSynthBossMagic.BuildRuneChargeLoop(), generatedAssetPaths) };
        string[] coreShockwaveBoom = new string[] { WriteClip(projectRoot, "boss_core_shockwave_boom.wav", CombatAudioSynthBossMagic.BuildCoreShockwaveBoom(), generatedAssetPaths) };
        string[] outerRingBurst = new string[] { WriteClip(projectRoot, "boss_outer_ring_burst.wav", CombatAudioSynthBossMagic.BuildOuterRingBurst(), generatedAssetPaths) };

        // UI — Outcomes
        string[] uiVictory = new string[] { WriteClip(projectRoot, "ui_victory.wav", CombatAudioSynthPlayer.BuildUiVictory(), generatedAssetPaths) };
        string[] uiDefeat = new string[] { WriteClip(projectRoot, "ui_defeat.wav", CombatAudioSynthPlayer.BuildUiDefeat(), generatedAssetPaths) };

        AssetDatabase.Refresh();

        int configuredImporters = ConfigureAudioImporters(generatedAssetPaths);

        CombatAudioBank bank = LoadOrCreateAudioBank();
        SerializedObject bankSo = new SerializedObject(bank);

        AssignSlotClips(bankSo, "playerLightSwing", lightSwings);
        AssignSlotClips(bankSo, "playerHeavySwing", heavySwings);
        AssignSlotClips(bankSo, "playerMeleeHit", meleeHits);
        AssignSlotClips(bankSo, "playerRangedChargeLoop", rangedChargeLoop);
        AssignSlotClips(bankSo, "playerRangedChargeReady", rangedChargeReady);
        AssignSlotClips(bankSo, "playerRangedShot", rangedShots);
        AssignSlotClips(bankSo, "playerRollLeap", rollLeap);
        AssignSlotClips(bankSo, "playerRollSkid", rollSkid);
        AssignSlotClips(bankSo, "playerJump", jump);
        AssignSlotClips(bankSo, "playerFlaskDrink", flaskDrink);
        AssignSlotClips(bankSo, "playerHurt", playerHurt);
        AssignSlotClips(bankSo, "playerDeath", playerDeath);

        AssignSlotClips(bankSo, "bossCoreCrit", coreCrit);
        AssignSlotClips(bankSo, "bossBarkRetract", barkRetract);
        AssignSlotClips(bankSo, "bossStaggerCollapse", staggerCollapse);
        AssignSlotClips(bankSo, "bossCoreBounce", coreBounce);
        AssignSlotClips(bankSo, "bossPhase2Roar", phase2Roar);
        AssignSlotClips(bankSo, "bossDeath", bossDeath);

        AssignSlotClips(bankSo, "bossVineCoilTelegraph", vineCoil);
        AssignSlotClips(bankSo, "bossVineWhip", vineWhip);
        AssignSlotClips(bankSo, "bossTrunkSlamImpact", trunkSlam);
        AssignSlotClips(bankSo, "bossRootSweepWindup", rootWindup);
        AssignSlotClips(bankSo, "bossRootSweepWhoosh", rootWhoosh);

        AssignSlotClips(bankSo, "bossFocusChargeLoop", focusChargeLoop);
        AssignSlotClips(bankSo, "bossFocusLockSnap", focusLockSnap);
        AssignSlotClips(bankSo, "bossFocusBeamFire", focusBeamFire);
        AssignSlotClips(bankSo, "bossFocusChasingLoop", focusChasingLoop);

        AssignSlotClips(bankSo, "bossBloomCastAlert", bloomCastAlert);
        AssignSlotClips(bankSo, "bossBloomEmerge", bloomEmerge);
        AssignSlotClips(bankSo, "bossVolatileArmBeep", volatileArmBeep);
        AssignSlotClips(bankSo, "bossVolatileExplode", volatileExplode);

        AssignSlotClips(bankSo, "bossRuneChargeLoop", runeChargeLoop);
        AssignSlotClips(bankSo, "bossCoreShockwaveBoom", coreShockwaveBoom);
        AssignSlotClips(bankSo, "bossOuterRingBurst", outerRingBurst);

        AssignSlotClips(bankSo, "uiVictory", uiVictory);
        AssignSlotClips(bankSo, "uiDefeat", uiDefeat);

        bankSo.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(bank);
        AssetDatabase.SaveAssets();

        return "Generated " + generatedAssetPaths.Count.ToString()
            + " WAV clips | ConfiguredImporters=" + configuredImporters.ToString()
            + " | WiredBank=" + BankAssetPath;
    }

    private static string WriteClip(
        string projectRoot,
        string fileName,
        float[] samples,
        List<string> assetPaths)
    {
        string assetPath = ClipsRelativeFolder + "/" + fileName;
        string fullPath = Path.Combine(projectRoot, assetPath.Replace('/', Path.DirectorySeparatorChar));
        CombatAudioWavWriter.WriteMonoWav16(fullPath, samples);
        assetPaths.Add(assetPath);
        return assetPath;
    }

    private static int ConfigureAudioImporters(List<string> assetPaths)
    {
        int configured = 0;

        for (int i = 0; i < assetPaths.Count; i++)
        {
            AudioImporter importer = AssetImporter.GetAtPath(assetPaths[i]) as AudioImporter;
            if (importer == null)
            {
                continue;
            }

            AudioImporterSampleSettings settings = importer.defaultSampleSettings;
            bool changed = false;

            if (importer.forceToMono == false)
            {
                importer.forceToMono = true;
                changed = true;
            }

            if (importer.loadInBackground == true)
            {
                importer.loadInBackground = false;
                changed = true;
            }

            if (settings.preloadAudioData == false)
            {
                settings.preloadAudioData = true;
                changed = true;
            }

            if (settings.loadType != AudioClipLoadType.DecompressOnLoad)
            {
                settings.loadType = AudioClipLoadType.DecompressOnLoad;
                changed = true;
            }

            if (settings.compressionFormat != AudioCompressionFormat.Vorbis)
            {
                settings.compressionFormat = AudioCompressionFormat.Vorbis;
                changed = true;
            }

            if (Mathf.Abs(settings.quality - 0.75f) > 0.01f)
            {
                settings.quality = 0.75f;
                changed = true;
            }

            if (changed == true)
            {
                importer.defaultSampleSettings = settings;
                importer.SaveAndReimport();
            }

            configured = configured + 1;
        }

        return configured;
    }

    private static void AssignSlotClips(SerializedObject bankSo, string slotFieldName, string[] clipAssetPaths)
    {
        SerializedProperty slotProp = bankSo.FindProperty(slotFieldName);
        if (slotProp == null)
        {
            return;
        }

        SerializedProperty clipsProp = slotProp.FindPropertyRelative("clips");
        if (clipsProp == null)
        {
            return;
        }

        clipsProp.arraySize = clipAssetPaths.Length;
        for (int i = 0; i < clipAssetPaths.Length; i++)
        {
            AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(clipAssetPaths[i]);
            clipsProp.GetArrayElementAtIndex(i).objectReferenceValue = clip;
        }
    }

    private static CombatAudioBank LoadOrCreateAudioBank()
    {
        CombatAudioBank bank = AssetDatabase.LoadAssetAtPath<CombatAudioBank>(BankAssetPath);
        if (bank == null)
        {
            bank = ScriptableObject.CreateInstance<CombatAudioBank>();
            AssetDatabase.CreateAsset(bank, BankAssetPath);
        }
        return bank;
    }

    private static void EnsureFoldersExist()
    {
        if (AssetDatabase.IsValidFolder("Assets/Audio") == false)
        {
            AssetDatabase.CreateFolder("Assets", "Audio");
        }

        if (AssetDatabase.IsValidFolder(ClipsRelativeFolder) == false)
        {
            AssetDatabase.CreateFolder("Assets/Audio", "Clips");
        }
    }
}
