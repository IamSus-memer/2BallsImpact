using System;
using UnityEngine;

namespace ShadowFight2D.Core
{
    public enum WeaponType
    {
        Unarmed = 0,
        Katana = 1,
        Spear = 2,
        Ranged = 3
    }

    public enum SkillId
    {
        ShadowStep = 0,
        DarkSurge = 1,
        CycloneSpin = 2,
        MeteorSlam = 3,
        ShadowCounter = 4,
        ExecutionLaser = 5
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
        Player2 = 2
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
        StoryModeSetup = 3
    }

    public enum SkinType
    {
        Classic = 0,
        Oni = 1,
        Taiji = 2,
        Cyber = 3,
        Celestial = 4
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
        CosmicGalaxy = 4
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
            "Tinh Tú"
        };

        public static readonly string[] ArenaShortNames = new string[]
        {
            "1. Cyber City",
            "2. Đền Cổ",
            "3. Thác Nước",
            "4. Núi Lửa",
            "5. Vũ Trụ"
        };

        public static readonly string[] ArenaTitles = new string[]
        {
            "Đô Thị Công Nghệ Cao (Cyber City)",
            "Cổ Đền Huyết Nguyệt (Ancient Sanctuary)",
            "Bích Thủy Thác (Mystic Waterfall)",
            "Cổ Nham Sơn Địa (Volcanic Canyon)",
            "Vũ Trụ Vô Tận (Cosmic Galaxy)"
        };

        public static readonly string[] ArenaDescriptions = new string[]
        {
            "Bục hợp kim Neon 4 tầng: Đệm nhảy phản trọng lực rộng giữa sân (+48% Lực nhảy, +16% Tốc độ & bật nảy khi rơi); 2 Ống phóng hai rìa (+28% Tốc độ, +38% Lực nhảy); Lõi Dữ Liệu đỉnh đài hồi +7.5 Mana/giây.",
            "Cầu gỗ đấu củng dưới trăng máu: Lồng Kết Giới Huyết Nguyệt trung tâm tăng +25% Sát thương, +12% Tốc độ, +8% Lực nhảy nhưng rút -2 HP/giây; Đài Thờ đỉnh sân hồi +6.5 Mana/giây.",
            "Tảng đá rêu phong bên thác nước: Đứng dưới dòng thác hồi +4 HP/giây, +5.5 Mana/giây & giảm 30% hồi chiêu Dash; 2 rìa thác tăng +22% Tốc độ.",
            "Bệ đá bazan nứt mạch nham thạch: Khu trung tâm tăng +12% Sát thương; 2 mạch phun nhiệt hai rìa đẩy bổng lên cao kèm +30% Tốc độ & +35% Lực nhảy.",
            "Thiên thạch pha lê trôi nổi bập bênh: Trọng lực nhẹ 0.65x kèm +15% Tốc độ & +18% Lực nhảy giúp không chiến; Lõi Tinh Tú hồi +8.5 Mana/giây."
        };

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
