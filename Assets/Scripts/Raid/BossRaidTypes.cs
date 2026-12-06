using System;
using UnityEngine;
using ShadowFight2D.Core;
using ShadowFight2D.Story;

namespace ShadowFight2D.Raid
{
    public enum RaidBossId
    {
        Elite1_GrandBrother = 0,
        Elite2_BloodmoonLeader = 1,
        Elite3_ForgeMaster = 2,
        Elite4_CyberCommander = 3,
        Elite5_AstralGuardian = 4,
        FinalBoss_CorruptedKing = 5
    }

    public enum RaidMemberRole
    {
        None = 0,
        Fighter = 1,
        Spectator = 2
    }

    [Serializable]
    public class RaidBossEntry
    {
        public RaidBossId bossId;
        public int storyStageNumber;
        public int chapterThemeIndex;
        public bool isFinalBoss;
        public ArenaType raidArenaType;
        public string raidDisplayName;
        public string raidTitle;
        public string arenaThemeLabel;
        public float storyOriginalScale;
        public float storyPhase2Scale;
        public int baseHpPerBar;
        public int phase2HpPerBar;
        public float baseDamageMultiplier;
        public Color accentColor;

        public StoryStageDef GetSourceStageDef()
        {
            return StoryDatabase.GetStage(storyStageNumber);
        }
    }

    [Serializable]
    public struct RaidBossScaling
    {
        public RaidBossId bossId;
        public bool isFinalBoss;
        public int activePlayerCount;

        public float bossScaleMultiplier;
        public float bossScaleCap;
        public float resolvedPhase1Scale;
        public float resolvedPhase2Scale;

        public int phase1HpBars;
        public int phase2HpBars;
        public int totalHpBars;
        public int hpPerBarPhase1;
        public int hpPerBarPhase2;
        public int totalEffectiveHp;

        public float damageMultiplier;
        public float effectiveDamageMultiplier;
        public float cooldownMultiplier;
        public int maxMultiTargetHits;
        public float stunImmunityDuration;
        public float matchTimeSeconds;

        public bool reviveEnabled;
        public int sharedRevives;
        public float reviveDurationSeconds;
        public float reviveHealPercent;
        public float enrageBurstPartyHeal;
        public float enrageBossSpeedBonusPerBar;
        public bool allowAllyBots;
    }

    [Serializable]
    public struct RaidPlayerLoadout
    {
        public int slotIndex; // 0..2
        public string playerName;
        public SkinType skin;
        public int colorIndex;
        public WeaponType weapon;
        public SkillId skill1;
        public SkillId skill2;
        public bool isReady;

        public static RaidPlayerLoadout CreateDefault(int slotIndex, string playerName = "")
        {
            int safeSlot = Mathf.Clamp(slotIndex, 0, BossRaidCatalog.MAX_ACTIVE_FIGHTERS - 1);
            int[] defaultColors = { 0, 2, 3 }; // Lam Lôi, Lục Độc, Hoàng Kim
            WeaponType[] defaultWeapons = { WeaponType.Katana, WeaponType.Spear, WeaponType.Ranged };

            return new RaidPlayerLoadout
            {
                slotIndex = safeSlot,
                playerName = string.IsNullOrEmpty(playerName) ? $"Chiến Binh {safeSlot + 1}" : playerName,
                skin = SkinType.Classic,
                colorIndex = defaultColors[safeSlot],
                weapon = defaultWeapons[safeSlot],
                skill1 = SkillId.ShadowStep,
                skill2 = SkillId.DarkSurge,
                isReady = false
            };
        }

        public void Sanitize()
        {
            slotIndex = Mathf.Clamp(slotIndex, 0, BossRaidCatalog.MAX_ACTIVE_FIGHTERS - 1);
            skin = FighterCustomization.SanitizeRaidSkin(skin);
            colorIndex = ((colorIndex % FighterCustomization.ColorPalette.Length) + FighterCustomization.ColorPalette.Length)
                % FighterCustomization.ColorPalette.Length;
            weapon = FighterCustomization.SanitizeRaidWeapon(weapon);
            skill1 = FighterCustomization.SanitizeRaidSkill(skill1, SkillId.ShadowStep);
            skill2 = FighterCustomization.SanitizeRaidSkill(skill2, SkillId.DarkSurge);
            if (skill2 == skill1)
            {
                skill2 = skill1 == SkillId.ShadowStep ? SkillId.DarkSurge : SkillId.ShadowStep;
            }
        }
    }

    [Serializable]
    public struct RaidPlayerMatchStats
    {
        public int slotIndex;
        public string playerName;
        public int totalDamageDealt;
        public int highestCombo;
        public int parryCount;
        public int revivesPerformed;
        public int timesDowned;
    }

    public static class BossRaidCatalog
    {
        public const int MAX_ROOM_PLAYERS = 4;
        public const int MAX_ACTIVE_FIGHTERS = 3;
        public const bool ALLOW_ALLY_BOTS = false;
        public const float REVIVE_DURATION_SECONDS = 3.0f;
        public const float REVIVE_HEAL_PERCENT = 0.45f;
        public const int SHARED_REVIVES_COOP = 3;
        public const float ENRAGE_BURST_PARTY_HEAL = 100f;
        public const float ENRAGE_BOSS_SPEED_BONUS = 0.08f;

        /// <summary>
        /// True when the Final Boss Raid is temporarily sealed via StoryDatabase.SEAL_FINAL_BOSS_FOR_PUBLIC_RELEASE.
        /// </summary>
        public static bool IsBossSealed(RaidBossId bossId)
        {
            return StoryDatabase.IsFinalBossSealed && bossId == RaidBossId.FinalBoss_CorruptedKing;
        }

        public static readonly RaidBossEntry[] Bosses = new RaidBossEntry[]
        {
            new RaidBossEntry
            {
                bossId = RaidBossId.Elite1_GrandBrother,
                storyStageNumber = 4,
                chapterThemeIndex = 1,
                isFinalBoss = false,
                raidArenaType = ArenaType.RaidArena,
                raidDisplayName = "Đại Sư Huynh",
                raidTitle = "ELITE 1 — TRUYỀN NHÂN THÁI CỔ MÔN",
                arenaThemeLabel = "Đấu Trường Raid 50m (Bích Thủy)",
                storyOriginalScale = 1.05f,
                storyPhase2Scale = 0f,
                baseHpPerBar = 1200,
                phase2HpPerBar = 0,
                baseDamageMultiplier = 0.90f,
                accentColor = new Color(0.31f, 0.89f, 0.93f)
            },
            new RaidBossEntry
            {
                bossId = RaidBossId.Elite2_BloodmoonLeader,
                storyStageNumber = 8,
                chapterThemeIndex = 2,
                isFinalBoss = false,
                raidArenaType = ArenaType.RaidArena,
                raidDisplayName = "Thủ Lĩnh Huyết Nguyệt",
                raidTitle = "ELITE 2 — CHỦ NHÂN CỔ ĐỀN",
                arenaThemeLabel = "Đấu Trường Raid 50m (Huyết Đền)",
                storyOriginalScale = 1.08f,
                storyPhase2Scale = 0f,
                baseHpPerBar = 1350,
                phase2HpPerBar = 0,
                baseDamageMultiplier = 0.90f,
                accentColor = new Color(0.88f, 0.14f, 0.22f)
            },
            new RaidBossEntry
            {
                bossId = RaidBossId.Elite3_ForgeMaster,
                storyStageNumber = 12,
                chapterThemeIndex = 3,
                isFinalBoss = false,
                raidArenaType = ArenaType.RaidArena,
                raidDisplayName = "Tổng Quản Lò Rèn",
                raidTitle = "ELITE 3 — ĐẠI SƯ XƯỞNG ĐÚC HOÀNG GIA",
                arenaThemeLabel = "Đấu Trường Raid 50m (Lò Rèn)",
                storyOriginalScale = 1.20f,
                storyPhase2Scale = 0f,
                baseHpPerBar = 1550,
                phase2HpPerBar = 0,
                baseDamageMultiplier = 0.90f,
                accentColor = new Color(1.0f, 0.42f, 0.12f)
            },
            new RaidBossEntry
            {
                bossId = RaidBossId.Elite4_CyberCommander,
                storyStageNumber = 16,
                chapterThemeIndex = 4,
                isFinalBoss = false,
                raidArenaType = ArenaType.RaidArena,
                raidDisplayName = "Thống Lĩnh Cận Vệ Cyber",
                raidTitle = "ELITE 4 — CHỈ HUY THÀNH TRÌ CÔNG NGHỆ",
                arenaThemeLabel = "Đấu Trường Raid 50m (Cyber)",
                storyOriginalScale = 1.12f,
                storyPhase2Scale = 0f,
                baseHpPerBar = 1650,
                phase2HpPerBar = 0,
                baseDamageMultiplier = 0.90f,
                accentColor = new Color(0.0f, 0.90f, 1.0f)
            },
            new RaidBossEntry
            {
                bossId = RaidBossId.Elite5_AstralGuardian,
                storyStageNumber = 20,
                chapterThemeIndex = 5,
                isFinalBoss = false,
                raidArenaType = ArenaType.RaidArena,
                raidDisplayName = "Hộ Vệ Tinh Tú",
                raidTitle = "ELITE 5 — KẺ CANH GIỮ NGƯỠNG CỬA THẦN GIỚI",
                arenaThemeLabel = "Đấu Trường Raid 50m (Tinh Không)",
                storyOriginalScale = 1.15f,
                storyPhase2Scale = 0f,
                baseHpPerBar = 1750,
                phase2HpPerBar = 0,
                baseDamageMultiplier = 0.90f,
                accentColor = new Color(0.60f, 0.85f, 1.0f)
            },
            new RaidBossEntry
            {
                bossId = RaidBossId.FinalBoss_CorruptedKing,
                storyStageNumber = 21,
                chapterThemeIndex = 6,
                isFinalBoss = true,
                raidArenaType = ArenaType.ChaosThrone,
                raidDisplayName = "Vị Vua Hắc Hóa",
                raidTitle = "BOSS CUỐI — HOÀNG ĐẾ PHÁN QUYẾT",
                arenaThemeLabel = "Đại Điện Hoàng Kim 50m",
                storyOriginalScale = 1.45f,
                storyPhase2Scale = 1.75f,
                baseHpPerBar = 1750,
                phase2HpPerBar = 2100,
                baseDamageMultiplier = 1.00f,
                accentColor = new Color(1.0f, 0.78f, 0.18f)
            }
        };

        public static RaidBossEntry GetBoss(RaidBossId id)
        {
            int idx = (int)id;
            if (idx >= 0 && idx < Bosses.Length) return Bosses[idx];
            return Bosses[0];
        }

        public static RaidBossEntry GetBossByIndex(int index)
        {
            if (index >= 0 && index < Bosses.Length) return Bosses[index];
            return Bosses[0];
        }

        /// <summary>
        /// Computes exact Boss Raid scaling for 1P Solo, 2P Co-op, or 3P Co-op.
        /// Guarantees 1P Solo matches 100% of Story Mode original boss scale (no downscaling, no cap clamping),
        /// and never spawns AI ally bots.
        /// </summary>
        public static RaidBossScaling ComputeScaling(RaidBossId bossId, int activePlayerCount)
        {
            RaidBossEntry entry = GetBoss(bossId);
            StoryStageDef src = entry.GetSourceStageDef();

            int players = Mathf.Clamp(activePlayerCount, 1, MAX_ACTIVE_FIGHTERS);
            float origP1Scale = src != null ? src.enemyScale : entry.storyOriginalScale;
            float origP2Scale = entry.isFinalBoss
                ? (src != null && src.phase2Scale > 0f ? src.phase2Scale : entry.storyPhase2Scale)
                : 0f;
            int hpP1 = src != null && src.enemyMaxHp > 0 ? src.enemyMaxHp : entry.baseHpPerBar;
            int hpP2 = entry.isFinalBoss
                ? (src != null && src.phase2MaxHp > 0 ? src.phase2MaxHp : entry.phase2HpPerBar)
                : 0;
            float baseDmg = src != null && src.enemyDamageMultiplier > 0f ? src.enemyDamageMultiplier : entry.baseDamageMultiplier;

            float scaleMult;
            float scaleCap;
            float dmgMult;
            float cdMult;
            int maxHits;
            float stunImmunity;
            int p1Bars;
            int p2Bars;
            float timeSec;

            if (players == 1)
            {
                // 1P Solo: 100% original Story scale (never shrunk or capped)
                scaleMult = 1.00f;
                scaleCap = 99f;
                dmgMult = 1.00f;
                cdMult = 1.00f;
                maxHits = 3;
                stunImmunity = 0f;
                p1Bars = 1;
                p2Bars = entry.isFinalBoss ? 1 : 0;
                timeSec = entry.isFinalBoss ? 240f : 150f;
            }
            else if (players == 2)
            {
                scaleMult = 1.10f;
                scaleCap = 1.92f;
                dmgMult = 1.12f;
                cdMult = 0.85f;
                maxHits = 5;
                stunImmunity = 3.0f;
                p1Bars = entry.isFinalBoss ? 1 : 2;
                p2Bars = entry.isFinalBoss ? 2 : 0;
                timeSec = entry.isFinalBoss ? 330f : 240f;
            }
            else
            {
                scaleMult = 1.18f;
                scaleCap = 2.02f;
                dmgMult = 1.22f;
                cdMult = 0.75f;
                maxHits = 5;
                stunImmunity = 3.8f;
                p1Bars = entry.isFinalBoss ? 2 : 3;
                p2Bars = entry.isFinalBoss ? 2 : 0;
                timeSec = entry.isFinalBoss ? 420f : 300f;
            }

            float resolvedP1 = players == 1 ? origP1Scale : Mathf.Min(origP1Scale * scaleMult, scaleCap);
            float resolvedP2 = entry.isFinalBoss
                ? (players == 1 ? origP2Scale : Mathf.Min(origP2Scale * scaleMult, scaleCap))
                : 0f;

            bool reviveOn = players >= 2;

            return new RaidBossScaling
            {
                bossId = entry.bossId,
                isFinalBoss = entry.isFinalBoss,
                activePlayerCount = players,

                bossScaleMultiplier = scaleMult,
                bossScaleCap = players == 1 ? Mathf.Max(origP1Scale, origP2Scale) : scaleCap,
                resolvedPhase1Scale = resolvedP1,
                resolvedPhase2Scale = resolvedP2,

                phase1HpBars = p1Bars,
                phase2HpBars = p2Bars,
                totalHpBars = p1Bars + p2Bars,
                hpPerBarPhase1 = hpP1,
                hpPerBarPhase2 = hpP2,
                totalEffectiveHp = (p1Bars * hpP1) + (p2Bars * hpP2),

                damageMultiplier = dmgMult,
                effectiveDamageMultiplier = baseDmg * dmgMult,
                cooldownMultiplier = cdMult,
                maxMultiTargetHits = maxHits,
                stunImmunityDuration = stunImmunity,
                matchTimeSeconds = timeSec,

                reviveEnabled = reviveOn,
                sharedRevives = reviveOn ? SHARED_REVIVES_COOP : 0,
                reviveDurationSeconds = REVIVE_DURATION_SECONDS,
                reviveHealPercent = REVIVE_HEAL_PERCENT,
                enrageBurstPartyHeal = ENRAGE_BURST_PARTY_HEAL,
                enrageBossSpeedBonusPerBar = ENRAGE_BOSS_SPEED_BONUS,
                allowAllyBots = ALLOW_ALLY_BOTS
            };
        }
    }
}
