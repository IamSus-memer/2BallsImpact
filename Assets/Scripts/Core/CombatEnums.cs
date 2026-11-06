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
        OfflineSetup = 2
    }

    public enum SkinType
    {
        Classic = 0,
        Oni = 1,
        Taiji = 2,
        Cyber = 3,
        Celestial = 4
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
            "[CLASSIC] Cổ Điển",
            "[ONI] Quỷ Oni",
            "[TAIJI] Thái Cực",
            "[CYBER] Cyber Giáp",
            "[ASTRAL] Tinh Tú"
        };

        public static readonly string[] ArenaShortNames = new string[]
        {
            "[MAP 1] Cyber City",
            "[MAP 2] Cổ Đền",
            "[MAP 3] Thác Nước",
            "[MAP 4] Núi Lửa",
            "[MAP 5] Vũ Trụ"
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
            "Bục hợp kim Neon 4 tầng: 2 Ống phóng phản trọng lực hai cánh & Lõi Dữ Liệu đỉnh đài hồi +7.5 Mana/giây.",
            "Xà gỗ đình tạ cổ kính dưới trăng máu: Đài Tế Nguyệt trung tâm tăng +15% sát thương đánh nhưng rút 2 HP/giây.",
            "Thềm đá rêu phong bậc thang bên dòng thác: Hơi nước trị liệu hồi +3 HP/giây & giảm 30% thời gian hồi Lướt (Dash).",
            "Cột đá bazan nứt mạch nham thạch: Khe nứt dung nham hai rìa phun khí nóng đẩy bổng chống bị dồn góc chết.",
            "Mảnh thiên thạch pha lê trôi nổi bập bênh: Trọng lực không gian nhẹ (0.65x) giúp nhảy cao & không chiến mãn nhãn."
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
