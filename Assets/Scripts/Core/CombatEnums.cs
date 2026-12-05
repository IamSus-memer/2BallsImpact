using System;
using UnityEngine;

namespace ShadowFight2D.Core
{
    public enum WeaponType
    {
        Unarmed = 0,
        Katana = 1,
        Spear = 2,
        Ranged = 3,
        // 5 Elite Unlockable Weapons (Story Mode & PvP)
        WindTome = 4,
        BloodmoonKatana = 5,
        ForgeHammer = 6,
        CyberLightblade = 7,
        CelestialRing = 8,
        // Final Boss Exclusive Weapons (Not unlockable for players)
        BossScepterBlade = 9,
        BossVoidScythe = 10
    }

    public enum SkillId
    {
        ShadowStep = 0,
        DarkSurge = 1,
        CycloneSpin = 2,
        MeteorSlam = 3,
        ShadowCounter = 4,
        ExecutionLaser = 5,
        // 5 Elite Unlockable Skills (Story Mode & PvP)
        TempestWindCombo = 6,
        BloodmoonSwords = 7,
        ForgeQuake = 8,
        CyberVanguard = 9,
        WormholeShift = 10,
        // Final Boss Exclusive Skills (Not unlockable for players)
        ImperialSwordArray = 11,
        VoidEclipseDomain = 12,
        SovereignJudgmentBeam = 13,
        ChaosRiftCataclysm = 14
    }

    public enum FighterState
    {
        Idle,
        Move,
        Jump,
        Fall,
        Dash,
        Attack,
        HeavyAttack,
        SkillCast,
        Block,
        HitStun,
        KnockedDown,
        Dead
    }

    public enum PlayerId
    {
        Player1 = 1,
        Player2 = 2,
        Player3 = 3,
        BossRaidTarget = 4
    }

    public enum ControlType
    {
        Human = 0,
        AI_Easy = 1,
        AI_Medium = 2,
        AI_Hard = 3,
        NetworkRemote = 4
    }

    public enum MatchState
    {
        Selection,
        RoundIntro,
        Fighting,
        RoundOver,
        MatchOver,
        Paused
    }

    public enum GameMenuMode
    {
        MainMenu = 0,
        OnlineSetup = 1,
        OfflineSetup = 2,
        StoryModeSetup = 3,
        BossRaidSetup = 4
    }

    public enum SkinType
    {
        Classic = 0,
        Oni = 1,
        Taiji = 2,
        Cyber = 3,
        Celestial = 4,
        // Boss & Elite Exclusive Skins (Locked from player customization)
        BossBrother = 5,
        BossBloodLeader = 6,
        BossForgeMaster = 7,
        BossCyberCommander = 8,
        BossAstralGuardian = 9,
        BossEmperor = 10,
        BossVoidSovereign = 11
    }

    public enum TrainingBotMode
    {
        Dummy = 0,
        AutoBlock = 1,
        ActiveAI = 2
    }

    public enum ArenaType
    {
        CyberCity = 0,
        AncientTemple = 1,
        MysticWaterfall = 2,
        VolcanicCanyon = 3,
        CosmicGalaxy = 4,
        // Story-only & Boss Raid Hidden Arenas
        StoryPath = 5,
        ChaosThrone = 6,
        RaidArena = 7
    }

    public static class FighterCustomization
    {
        public static readonly Color[] ColorPalette = new Color[]
        {
            new Color(0.0f, 0.92f, 1.0f),
            new Color(1.0f, 0.2f, 0.35f),
            new Color(0.15f, 1.0f, 0.45f),
            new Color(1.0f, 0.85f, 0.15f),
            new Color(0.75f, 0.25f, 1.0f),
            new Color(0.85f, 0.95f, 1.0f),
            new Color(1.0f, 0.48f, 0.1f),
            new Color(1.0f, 0.2f, 0.78f)
        };

        public static readonly string[] ColorNames = new string[]
        {
            "Lam Lôi",
            "Huyết Nguyệt",
            "Lục Độc",
            "Hoàng Kim",
            "Tử Ám",
            "Băng Tuyết",
            "Hỏa Ngục",
            "Hồng Tâm"
        };

        public static readonly string[] SkinNames = new string[]
        {
            "Cổ Điển",
            "Quỷ Oni",
            "Thái Cực",
            "Cyber Giáp",
            "Tinh Tú",
            "Đại Sư Huynh (Boss)",
            "Huyết Nguyệt Vương (Boss)",
            "Tổng Quản Lò Rèn (Boss)",
            "Cận Vệ Titan (Boss)",
            "Hộ Vệ Tinh Tú (Boss)",
            "Hoàng Đế Phán Quyết (Boss)",
            "Chúa Tể Hỗn Mang (Boss)"
        };

        public static readonly string[] ArenaShortNames = new string[]
        {
            "1. Cyber City",
            "2. Đền Cổ",
            "3. Thác Nước",
            "4. Núi Lửa",
            "5. Vũ Trụ",
            "Ẩn 1. Đường Truy Sát",
            "Ẩn 2. Ngai Vàng",
            "Ẩn 3. Đấu Trường Raid"
        };

        public static readonly string[] ArenaTitles = new string[]
        {
            "Đô Thị Công Nghệ Cao (Cyber City)",
            "Cổ Đền Huyết Nguyệt (Ancient Sanctuary)",
            "Bích Thủy Thác (Mystic Waterfall)",
            "Cổ Nham Sơn Địa (Volcanic Canyon)",
            "Vũ Trụ Vô Tận (Cosmic Galaxy)",
            "Đường Huyết Chiến (Biên Ải Hoang Tàn)",
            "Ngai Vàng Hỗn Mang (Hoàng Điện Đổ Vỡ)",
            "Đấu Trường Boss Raid (Đại Chiến 50m)"
        };

        public static readonly string[] ArenaDescriptions = new string[]
        {
            "Bục hợp kim Neon 4 tầng: Đệm nhảy phản trọng lực rộng giữa sân (+48% Lực nhảy, +16% Tốc độ & bật nảy khi rơi); 2 Ống phóng hai rìa (+28% Tốc độ, +38% Lực nhảy); Lõi Dữ Liệu đỉnh đài hồi +7.5 Mana/giây.",
            "Cầu gỗ đấu củng dưới trăng máu: Lồng Kết Giới Huyết Nguyệt trung tâm tăng +25% Sát thương, +12% Tốc độ, +8% Lực nhảy nhưng rút -2 HP/giây; Đài Thờ đỉnh sân hồi +6.5 Mana/giây.",
            "Tảng đá rêu phong bên thác nước: Đứng dưới dòng thác hồi +4 HP/giây, +5.5 Mana/giây & giảm 30% hồi chiêu Dash; 2 rìa thác tăng +22% Tốc độ.",
            "Bệ đá bazan nứt mạch nham thạch: Khu trung tâm tăng +12% Sát thương; 2 mạch phun nhiệt hai rìa đẩy bổng lên cao kèm +30% Tốc độ & +35% Lực nhảy.",
            "Thiên thạch pha lê trôi nổi bập bênh: Trọng lực nhẹ 0.65x kèm +15% Tốc độ & +18% Lực nhảy giúp không chiến; Lõi Tinh Tú hồi +8.5 Mana/giây.",
            "Đấu trường ẩn dành riêng cho 15 màn Creep trong Story Mode, tự động chuyển đổi 5 tông màu khí quyển theo từng Chương hành trình.",
            "Đấu trường ẩn rộng 50m dành riêng cho Màn 21 Boss Cuối: Cung Điện Hoàng Gia Sa Hoa ở Phase 1 tự động sụp đổ thành Ngai Vàng Đổ Vỡ Hỗn Mang ở Phase 2.",
            "Đấu trường mở rộng 50m thiết kế riêng cho Co-op Boss Raid (1–3 người chơi), tự động biến đổi theo 5 tông màu chủ đề của 5 Elite kèm 4 bệ nhảy đối xứng thoáng đãng."
        };

        private static readonly WeaponType[] _defaultWeapons = new WeaponType[]
        {
            WeaponType.Unarmed,
            WeaponType.Katana,
            WeaponType.Spear,
            WeaponType.Ranged
        };

        private static readonly WeaponType[] _playablePvPWeapons = new WeaponType[]
        {
            WeaponType.Unarmed,
            WeaponType.Katana,
            WeaponType.Spear,
            WeaponType.Ranged,
            WeaponType.WindTome,
            WeaponType.BloodmoonKatana,
            WeaponType.ForgeHammer,
            WeaponType.CyberLightblade,
            WeaponType.CelestialRing
        };

        private static readonly SkillId[] _defaultSkills = new SkillId[]
        {
            SkillId.ShadowStep,
            SkillId.DarkSurge,
            SkillId.CycloneSpin,
            SkillId.MeteorSlam,
            SkillId.ShadowCounter,
            SkillId.ExecutionLaser
        };

        private static readonly SkillId[] _playablePvPSkills = new SkillId[]
        {
            SkillId.ShadowStep,
            SkillId.DarkSurge,
            SkillId.CycloneSpin,
            SkillId.MeteorSlam,
            SkillId.ShadowCounter,
            SkillId.ExecutionLaser,
            SkillId.TempestWindCombo,
            SkillId.BloodmoonSwords,
            SkillId.ForgeQuake,
            SkillId.CyberVanguard,
            SkillId.WormholeShift
        };

        private static readonly SkinType[] _playablePlayerSkins = new SkinType[]
        {
            SkinType.Classic,
            SkinType.Oni,
            SkinType.Taiji,
            SkinType.Cyber,
            SkinType.Celestial
        };

        private static readonly ArenaType[] _playablePvPArenas = new ArenaType[]
        {
            ArenaType.CyberCity,
            ArenaType.AncientTemple,
            ArenaType.MysticWaterfall,
            ArenaType.VolcanicCanyon,
            ArenaType.CosmicGalaxy
        };

        public static bool IsDefaultWeapon(WeaponType w)
        {
            return (int)w >= 0 && (int)w <= 3;
        }

        public static bool IsEliteUnlockWeapon(WeaponType w)
        {
            return (int)w >= (int)WeaponType.WindTome && (int)w <= (int)WeaponType.CelestialRing;
        }

        public static bool IsBossExclusiveWeapon(WeaponType w)
        {
            return w == WeaponType.BossScepterBlade || w == WeaponType.BossVoidScythe;
        }

        public static bool IsPlayablePvPWeapon(WeaponType w)
        {
            return IsDefaultWeapon(w) || IsEliteUnlockWeapon(w);
        }

        public static bool IsDefaultSkill(SkillId s)
        {
            return (int)s >= 0 && (int)s <= 5;
        }

        public static bool IsEliteUnlockSkill(SkillId s)
        {
            return (int)s >= (int)SkillId.TempestWindCombo && (int)s <= (int)SkillId.WormholeShift;
        }

        public static bool IsBossExclusiveSkill(SkillId s)
        {
            return s == SkillId.ImperialSwordArray
                || s == SkillId.VoidEclipseDomain
                || s == SkillId.SovereignJudgmentBeam
                || s == SkillId.ChaosRiftCataclysm;
        }

        public static bool IsPlayablePvPSkill(SkillId s)
        {
            return IsDefaultSkill(s) || IsEliteUnlockSkill(s);
        }

        public static bool IsBossExclusiveSkin(SkinType s)
        {
            return (int)s >= (int)SkinType.BossBrother;
        }

        public static bool IsPlayablePlayerSkin(SkinType s)
        {
            return !IsBossExclusiveSkin(s);
        }

        public static bool IsStoryOnlyArena(ArenaType a)
        {
            return a == ArenaType.StoryPath || a == ArenaType.ChaosThrone || a == ArenaType.RaidArena;
        }

        public static bool IsPlayablePvPArena(ArenaType a)
        {
            return !IsStoryOnlyArena(a);
        }

        public static bool IsBossRaidAllowedWeapon(WeaponType w)
        {
            return IsPlayablePvPWeapon(w) && !IsBossExclusiveWeapon(w);
        }

        public static bool IsBossRaidAllowedSkill(SkillId s)
        {
            return IsPlayablePvPSkill(s) && !IsBossExclusiveSkill(s);
        }

        public static WeaponType SanitizeRaidWeapon(WeaponType w)
        {
            return IsBossRaidAllowedWeapon(w) ? w : WeaponType.Katana;
        }

        public static SkillId SanitizeRaidSkill(SkillId s, SkillId fallback = SkillId.ShadowStep)
        {
            if (IsBossRaidAllowedSkill(s)) return s;
            return IsBossRaidAllowedSkill(fallback) ? fallback : SkillId.ShadowStep;
        }

        public static SkinType SanitizeRaidSkin(SkinType s)
        {
            return IsPlayablePlayerSkin(s) ? s : SkinType.Classic;
        }

        public static WeaponType[] GetDefaultWeapons() => _defaultWeapons;
        public static WeaponType[] GetPlayablePvPWeapons() => _playablePvPWeapons;
        public static SkillId[] GetDefaultSkills() => _defaultSkills;
        public static SkillId[] GetPlayablePvPSkills() => _playablePvPSkills;
        public static SkinType[] GetPlayablePlayerSkins() => _playablePlayerSkins;
        public static ArenaType[] GetPlayablePvPArenas() => _playablePvPArenas;

        public static string GetSkinName(SkinType s)
        {
            int idx = (int)s;
            return (idx >= 0 && idx < SkinNames.Length) ? SkinNames[idx] : SkinNames[0];
        }

        public static string GetArenaShortName(ArenaType a)
        {
            int idx = (int)a;
            return (idx >= 0 && idx < ArenaShortNames.Length) ? ArenaShortNames[idx] : ArenaShortNames[0];
        }

        public static string GetArenaTitle(ArenaType a)
        {
            int idx = (int)a;
            return (idx >= 0 && idx < ArenaTitles.Length) ? ArenaTitles[idx] : ArenaTitles[0];
        }

        public static string GetArenaDescription(ArenaType a)
        {
            int idx = (int)a;
            return (idx >= 0 && idx < ArenaDescriptions.Length) ? ArenaDescriptions[idx] : ArenaDescriptions[0];
        }

        public static Color GetColor(int index)
        {
            if (ColorPalette.Length == 0) return Color.cyan;
            int safeIdx = ((index % ColorPalette.Length) + ColorPalette.Length) % ColorPalette.Length;
            return ColorPalette[safeIdx];
        }

        public static int GetNonDuplicateColorIndex(int desiredIndex, int forbiddenIndex)
        {
            int count = ColorPalette.Length;
            int safeIdx = ((desiredIndex % count) + count) % count;
            if (safeIdx == forbiddenIndex)
            {
                safeIdx = (safeIdx + 1) % count;
            }
            return safeIdx;
        }
    }
}
