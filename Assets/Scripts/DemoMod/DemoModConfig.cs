using UnityEngine;
using ShadowFight2D.Core;
using ShadowFight2D.Fighters;
using ShadowFight2D.Network;
using ShadowFight2D.Raid;
using ShadowFight2D.Story;
using ShadowFight2D.UI;
using ShadowFight2D.VFX;

namespace ShadowFight2D.DemoMod
{
    /// <summary>
    /// Standalone, completely isolated Demo / Showcase Mod configuration & combat bridge.
    /// Lives strictly inside Assets/Scripts/DemoMod/ so it can be toggled off or removed cleanly
    /// without affecting core PvP, Story, Training, or Online Co-op game logic.
    ///
    /// SAFETY INVARIANTS:
    /// - Automatically locked OFF in Online PvP 1v1 and on Online Clients (zero desync / zero cheating).
    /// - Uses non-destructive StoryProgressManager.DemoUnlockAll + optional save protection so real player progress is never overwritten.
    /// - Smart One-Shot preserves Final Boss Phase 1 -> Phase 2 transformation & Post-Battle Story Cutscenes by default.
    /// </summary>
    public static class DemoModConfig
    {
        public static bool IsMenuOpen { get; set; } = false;
        private static int _lastEscapeConsumedFrame = -1;
        public static bool ShouldConsumeEscape => IsMenuOpen || Time.frameCount == _lastEscapeConsumedFrame;

        public static void CloseMenuFromEscape()
        {
            IsMenuOpen = false;
            _lastEscapeConsumedFrame = Time.frameCount;
        }

        // 1. Unlock Switches (Non-destructive RAM overrides)
        public static bool UnlockAllStoryAndBosses
        {
            get => StoryProgressManager.DemoUnlockAll;
            set => StoryProgressManager.DemoUnlockAll = value;
        }

        public static bool UnlockAllWeaponsAndSkills { get; set; } = false;

        // 2. Demo Combat Switches (Automatically disabled in Online PvP / Online Clients)
        public static bool GodModePlayer { get; set; } = false;
        public static bool InfiniteResourcesNoCd { get; set; } = false;
        public static bool OneShotBoss { get; set; } = false;
        public static bool OneShotSkipPhases { get; set; } = false;
        public static float CombatTimeScale { get; set; } = 1.0f; // 0.5f | 1.0f | 1.5f

        // 3. Real Save Protection (prevents Demo kills from overwriting actual PlayerPrefs Story progression)
        public static bool ProtectRealSaveWhenModActive { get; set; } = true;

        /// <summary>
        /// True ONLY in local offline modes (Story Mode, Offline Free Battle, Training, Solo 1P Boss Raid).
        /// Strictly FALSE whenever any Mirror/Steam/LAN online session is active (Online PvP 1v1 or Online Co-op).
        /// </summary>
        public static bool IsCombatModAllowed
        {
            get
            {
                if (ShadowNetworkManager.Instance != null && ShadowNetworkManager.Instance.IsNetworkActive)
                    return false;
                if (BossRaidManager.IsRaidActiveGlobal && BossRaidManager.Instance.IsNetworkClientMode)
                    return false;
                return true;
            }
        }

        public static bool HasAnyActiveCombatMod =>
            IsCombatModAllowed && (GodModePlayer || InfiniteResourcesNoCd || OneShotBoss || !Mathf.Approximately(CombatTimeScale, 1.0f));

        public static bool HasAnyActiveMod =>
            UnlockAllStoryAndBosses || UnlockAllWeaponsAndSkills || HasAnyActiveCombatMod;

        public static bool ShouldUnlockAllKitInStory =>
            UnlockAllStoryAndBosses || UnlockAllWeaponsAndSkills;

        public static bool ShouldSkipRealSavePersistence()
        {
            return ProtectRealSaveWhenModActive && HasAnyActiveMod;
        }

        public static void ToggleMenu()
        {
            IsMenuOpen = !IsMenuOpen;
        }

        public static void ResetAllMods()
        {
            UnlockAllStoryAndBosses = false;
            UnlockAllWeaponsAndSkills = false;
            GodModePlayer = false;
            InfiniteResourcesNoCd = false;
            OneShotBoss = false;
            OneShotSkipPhases = false;
            CombatTimeScale = 1.0f;
            if (Time.timeScale > 0f) Time.timeScale = 1.0f;
        }

        // =========================================================================
        // TARGET RESOLUTION HELPERS (OFFLINE / STORY / SOLO BOSS RAID)
        // =========================================================================

        public static FighterController GetDemoHumanPlayer()
        {
            if (BossRaidManager.IsRaidActiveGlobal)
            {
                return BossRaidManager.Instance.GetLocalControlledPlayer();
            }
            return GameManager.Instance != null ? GameManager.Instance.player1 : null;
        }

        public static FighterController GetDemoEnemyOrBoss()
        {
            if (BossRaidManager.IsRaidActiveGlobal)
            {
                return BossRaidManager.Instance.RaidBoss;
            }
            return GameManager.Instance != null ? GameManager.Instance.player2 : null;
        }

        public static bool IsProtectedGodMode(FighterController victim)
        {
            if (!IsCombatModAllowed || !GodModePlayer || victim == null) return false;
            FighterController localHero = GetDemoHumanPlayer();
            return localHero != null && victim == localHero;
        }

        public static bool IsOneShotTarget(FighterController victim, FighterController attacker)
        {
            if (!IsCombatModAllowed || !OneShotBoss || victim == null) return false;
            FighterController localHero = GetDemoHumanPlayer();
            if (localHero == null || victim == localHero) return false;
            if (attacker != null && attacker != localHero) return false;
            return true;
        }

        // =========================================================================
        // MINIMAL SURGICAL COMBAT HOOKS (CALLED VIA 1-LINE BRIDGES)
        // =========================================================================

        /// <summary>
        /// Single entry hook inside FighterController.TakeDamage:
        /// - God Mode clamps incoming damage on demo human player to 0 while keeping Parry/VFX intact.
        /// - Smart One-Shot breaks Virtual Shield and deals lethal damage to the current phase/bar
        ///   (preserving Final Boss Phase 1 -> Phase 2 morph unless OneShotSkipPhases is explicitly enabled).
        /// </summary>
        public static void EvaluateBeforeTakeDamage(FighterController victim, FighterController attacker, ref int rawDamage)
        {
            if (!IsCombatModAllowed || victim == null) return;

            if (IsProtectedGodMode(victim))
            {
                rawDamage = 0;
                return;
            }

            if (IsOneShotTarget(victim, attacker) && rawDamage > 0)
            {
                BossMechanicController bmc = victim.bossMechanic;
                if (bmc != null && bmc.isActive)
                {
                    // Pierce Elite 4 Virtual Armor Shield immediately on One-Shot
                    if (bmc.virtualShieldHp > 0)
                    {
                        bmc.virtualShieldHp = 0;
                    }

                    // Optional: skip remaining phases/bars completely when explicitly toggled
                    if (OneShotSkipPhases)
                    {
                        if (bmc.isRaidMode)
                        {
                            bmc.raidHpBarsRemaining = 1;
                            bmc.raidPhase2Bars = 0;
                        }
                        if (bmc.mechanicId == BossMechanicId.FinalBoss_TwoPhaseSovereign && bmc.currentBossPhase < 2)
                        {
                            bmc.currentBossPhase = 2;
                        }
                    }
                }

                // Scale rawDamage high enough to guarantee clean lethal drain even through block/armor modifiers
                int lethalFloor = Mathf.Max(victim.maxHealth, victim.currentHealth) * 4 + 9999;
                if (rawDamage < lethalFloor)
                {
                    rawDamage = lethalFloor;
                }
            }
        }

        /// <summary>
        /// Single entry hook inside AstralAncientPillar / AstralTwinEntity.ApplyStoryDamage
        /// so Elite 5's 4 Ancient Pillars & Astral Twin shatter in 1 hit when One-Shot is enabled.
        /// </summary>
        public static int ModifyWorldEntityDamage(int damage, FighterController attacker)
        {
            if (!IsCombatModAllowed || !OneShotBoss || damage <= 0) return damage;
            FighterController localHero = GetDemoHumanPlayer();
            if (attacker != null && localHero != null && attacker != localHero) return damage;
            return Mathf.Max(damage, 9999);
        }

        // =========================================================================
        // RUNTIME CONTINUOUS & INSTANT DEMO ACTIONS
        // =========================================================================

        public static void ApplyContinuousCombatMods()
        {
            if (!IsCombatModAllowed) return;
            if (FightHUD.Instance == null || FightHUD.Instance.matchState != MatchState.Fighting) return;

            FighterController hero = GetDemoHumanPlayer();
            if (hero == null || hero.IsDead) return;

            if (GodModePlayer)
            {
                int cap = hero.EffectiveMaxHealth;
                if (hero.currentHealth < cap)
                {
                    hero.currentHealth = cap;
                }
            }

            if (InfiniteResourcesNoCd)
            {
                hero.currentMana = hero.maxMana;
                hero.currentStamina = hero.maxStamina;
                hero.ResetAllCooldowns();
            }
        }

        public static void HealLocalPlayerFull()
        {
            if (!IsCombatModAllowed) return;
            FighterController hero = GetDemoHumanPlayer();
            if (hero == null || hero.IsDead) return;

            hero.currentHealth = hero.EffectiveMaxHealth;
            hero.currentMana = hero.maxMana;
            hero.currentStamina = hero.maxStamina;
            hero.ResetAllCooldowns();
            if (ShadowVFXManager.Instance != null)
            {
                ShadowVFXManager.Instance.SpawnHealBurst(hero.transform.position, new Color(0.28f, 0.96f, 0.56f), 1.6f);
                ShadowVFXManager.Instance.SpawnStatusText(hero.transform.position + Vector3.up * 0.9f, "MOD: HỒI ĐẦY 100%!", new Color(0.32f, 1f, 0.62f));
            }
        }

        /// <summary>
        /// Demo Showcase Helper ([F4]): Clears Boss invulnerable shield/pillars and triggers
        /// the next Boss Phase (e.g. Final Boss Phase 1 -> Phase 2 ChaosThrone morph) or breaks 1 Raid HP bar.
        /// </summary>
        public static bool ForceBossNextPhaseOrBar()
        {
            if (!IsCombatModAllowed) return false;
            if (FightHUD.Instance == null || FightHUD.Instance.matchState != MatchState.Fighting) return false;

            FighterController hero = GetDemoHumanPlayer();
            FighterController boss = GetDemoEnemyOrBoss();
            if (boss == null || boss.IsDead) return false;

            BossMechanicController bmc = boss.bossMechanic;
            if (bmc != null && bmc.isActive)
            {
                bmc.virtualShieldHp = 0;
                if (bmc.isSpaceShatterRitualActive)
                {
                    // Destroy remaining pillars cleanly so Elite 5 exits ritual without getting stuck
                    AstralAncientPillar.ClearAll();
                    bmc.remainingAstralPillars = 0;
                }
            }

            bool prevOneShot = OneShotBoss;
            bool prevSkip = OneShotSkipPhases;
            OneShotBoss = true;
            OneShotSkipPhases = false;
            try
            {
                boss.TakeDamage(boss.maxHealth * 4 + 9999, Vector2.zero, hero, canBeParried: false);
            }
            finally
            {
                OneShotBoss = prevOneShot;
                OneShotSkipPhases = prevSkip;
            }
            return true;
        }

        /// <summary>
        /// Demo Showcase Helper: Immediately finishes the active Boss/Enemy cleanly through TakeDamage -> Die()
        /// so Story Mode Post-Battle Cutscenes, Chapter Summaries & Ending trigger naturally!
        /// </summary>
        public static bool InstantFinishBossForStory()
        {
            if (!IsCombatModAllowed) return false;
            if (FightHUD.Instance == null || FightHUD.Instance.matchState != MatchState.Fighting) return false;

            FighterController hero = GetDemoHumanPlayer();
            FighterController boss = GetDemoEnemyOrBoss();
            if (boss == null || boss.IsDead) return false;

            BossMechanicController bmc = boss.bossMechanic;
            if (bmc != null && bmc.isActive)
            {
                bmc.virtualShieldHp = 0;
                bmc.isTransitioningPhase = false;
                bmc.isSpaceShatterRitualActive = false;
                AstralAncientPillar.ClearAll();
            }

            bool prevOneShot = OneShotBoss;
            bool prevSkip = OneShotSkipPhases;
            OneShotBoss = true;
            OneShotSkipPhases = true;
            try
            {
                boss.TakeDamage(boss.maxHealth * 4 + 9999, Vector2.zero, hero, canBeParried: false);
            }
            finally
            {
                OneShotBoss = prevOneShot;
                OneShotSkipPhases = prevSkip;
            }
            return true;
        }
    }
}
