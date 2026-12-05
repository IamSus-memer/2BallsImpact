using System;
using UnityEngine;
using ShadowFight2D.Core;

namespace ShadowFight2D.Weapons
{
    [Serializable]
    public class WeaponData
    {
        public WeaponType type;
        public string weaponName;
        public string vietnameseTitle;
        public string description;

        public float attackRange;
        public float attackSpeed;
        public int comboHits;
        public int[] comboDamage;
        public int heavyDamage;
        public float heavyCooldown = 0.3f;
        public int manaGainOnHit;
        public float normalStaminaCost;
        public float heavyStaminaCost;

        // Optional per-hit range overrides (e.g. CyberLightblade 4-hit morph)
        public float[] perHitRanges;

        // Optional thermal stack & burn stats (e.g. ForgeHammer)
        public int maxHeatStacks = 0;
        public float heatDecayDuration = 0f;
        public int overdriveBonusDamage = 0;
        public float burnDps = 0f;
        public float burnDuration = 0f;

        // Optional delayed echo slash passive (e.g. BossVoidScythe)
        public bool hasDelayedShadowEcho = false;
        public float shadowEchoDelay = 0.45f;
        public float shadowEchoDamageRatio = 0.35f;

        public float GetRangeForHit(int hitIndex)
        {
            if (perHitRanges != null && perHitRanges.Length > 0)
            {
                return perHitRanges[Mathf.Clamp(hitIndex, 0, perHitRanges.Length - 1)];
            }
            return attackRange;
        }

        public static WeaponData GetDefault(WeaponType type)
        {
            switch (type)
            {
                case WeaponType.Unarmed:
                    return new WeaponData
                    {
                        type = WeaponType.Unarmed,
                        weaponName = "Shadow Gauntlets",
                        vietnameseTitle = "Cận Thân: Quyền Giáp Bóng Tối",
                        description = "Tốc độ ra đòn cực nhanh, tốn ít thể lực nhất, áp sát dồn dập, đòn nặng hất tung đối thủ.",
                        attackRange = 1.5f,
                        attackSpeed = 0.11f,
                        comboHits = 3,
                        comboDamage = new int[] { 28, 36, 56 },
                        heavyDamage = 85,
                        heavyCooldown = 0.3f,
                        manaGainOnHit = 16,
                        normalStaminaCost = 8f,
                        heavyStaminaCost = 18f
                    };

                case WeaponType.Katana:
                    return new WeaponData
                    {
                        type = WeaponType.Katana,
                        weaponName = "Muramasa Blade",
                        vietnameseTitle = "Cận Chiến: Hắc Kiếm Katana",
                        description = "Vũ khí cân bằng công thủ, tiêu hao thể lực vừa phải, đòn nặng lướt chém xuyên thấu (Iai Slash).",
                        attackRange = 3.2f,
                        attackSpeed = 0.22f,
                        comboHits = 3,
                        comboDamage = new int[] { 32, 42, 66 },
                        heavyDamage = 95,
                        heavyCooldown = 0.3f,
                        manaGainOnHit = 14,
                        normalStaminaCost = 13f,
                        heavyStaminaCost = 26f
                    };

                case WeaponType.Spear:
                    return new WeaponData
                    {
                        type = WeaponType.Spear,
                        weaponName = "Dragon Polearm",
                        vietnameseTitle = "Cán Dài: Long Thương / Thiết Bổng",
                        description = "Tầm đánh xa nhất cận chiến nhưng tiêu hao nhiều thể lực, cần giữ nhịp đánh chiến thuật.",
                        attackRange = 4.8f,
                        attackSpeed = 0.5f,
                        comboHits = 2,
                        comboDamage = new int[] { 42, 58 },
                        heavyDamage = 98,
                        heavyCooldown = 0.3f,
                        manaGainOnHit = 12,
                        normalStaminaCost = 20f,
                        heavyStaminaCost = 34f
                    };

                case WeaponType.Ranged:
                    return new WeaponData
                    {
                        type = WeaponType.Ranged,
                        weaponName = "Shadow Kunai & Bow",
                        vietnameseTitle = "Tầm Xa: Phi Tiêu & Hắc Cung",
                        description = "Tấn công tầm xa bằng phi tiêu bóng tối, đòn nặng tụ lực bắn tên xuyên giáp kích nổ.",
                        attackRange = 10f,
                        attackSpeed = 0.2f,
                        comboHits = 2,
                        comboDamage = new int[] { 15, 20 },
                        heavyDamage = 40,
                        heavyCooldown = 0.3f,
                        manaGainOnHit = 10,
                        normalStaminaCost = 12f,
                        heavyStaminaCost = 25f
                    };

                // --- 5 ELITE UNLOCKABLE WEAPONS ---
                case WeaponType.WindTome:
                    return new WeaponData
                    {
                        type = WeaponType.WindTome,
                        weaponName = "Mystic Wind Tome",
                        vietnameseTitle = "Hệ Gió: Sách Huyền Phong",
                        description = "Sách cổ lơ lửng tự lật trang bắn lưỡi gió trăng khuyết tầm trung-xa; đòn nặng bắn luồng gió xoáy xuyên thẳng.",
                        attackRange = 6.5f,
                        attackSpeed = 0.25f,
                        comboHits = 3,
                        comboDamage = new int[] { 24, 30, 42 },
                        heavyDamage = 74,
                        heavyCooldown = 0.45f,
                        manaGainOnHit = 15,
                        normalStaminaCost = 11f,
                        heavyStaminaCost = 24f
                    };

                case WeaponType.BloodmoonKatana:
                    return new WeaponData
                    {
                        type = WeaponType.BloodmoonKatana,
                        weaponName = "Bloodmoon Katana & Floating Blades",
                        vietnameseTitle = "Huyết Nguyệt: Tứ Kiếm & Huyết Katana",
                        description = "Bốn thanh huyết kiếm lơ lửng sau lưng trợ chiến kỹ năng; tay cầm Huyết Katana cân bằng công thủ với tốc độ và tầm chém chuẩn mực.",
                        attackRange = 3.2f,
                        attackSpeed = 0.22f,
                        comboHits = 3,
                        comboDamage = new int[] { 28, 36, 52 },
                        heavyDamage = 84,
                        heavyCooldown = 0.3f,
                        manaGainOnHit = 14,
                        normalStaminaCost = 13f,
                        heavyStaminaCost = 26f
                    };

                case WeaponType.ForgeHammer:
                    return new WeaponData
                    {
                        type = WeaponType.ForgeHammer,
                        weaponName = "Ancient Molten Forgehammer",
                        vietnameseTitle = "Lò Rèn: Cổ Chùy Dung Nham",
                        description = "Búa rèn trọng lượng lớn tích tối đa 3 tầng Nhiệt Luyện; đủ 3 tầng kích nổ Lava Burst (+32 ST) và thiêu đốt mục tiêu trong 3 giây.",
                        attackRange = 3.6f,
                        attackSpeed = 0.28f,
                        comboHits = 3,
                        comboDamage = new int[] { 30, 38, 54 },
                        heavyDamage = 86,
                        heavyCooldown = 0.45f,
                        manaGainOnHit = 14,
                        normalStaminaCost = 16f,
                        heavyStaminaCost = 30f,
                        maxHeatStacks = 3,
                        heatDecayDuration = 4.0f,
                        overdriveBonusDamage = 32,
                        burnDps = 10f,
                        burnDuration = 3.0f
                    };

                case WeaponType.CyberLightblade:
                    return new WeaponData
                    {
                        type = WeaponType.CyberLightblade,
                        weaponName = "Photon Modular Sabre",
                        vietnameseTitle = "Công Nghệ: Quang Kiếm Cơ Giới",
                        description = "Chuôi cơ giới phóng lưỡi kiếm ánh sáng biến hình 4 nhịp tầm linh hoạt; đòn nặng bắn sóng quang trảm phát nổ trễ tầm trung.",
                        attackRange = 3.8f,
                        perHitRanges = new float[] { 3.0f, 3.2f, 3.8f, 4.4f },
                        attackSpeed = 0.16f,
                        comboHits = 4,
                        comboDamage = new int[] { 22, 26, 32, 46 },
                        heavyDamage = 88,
                        heavyCooldown = 0.40f,
                        manaGainOnHit = 13,
                        normalStaminaCost = 10f,
                        heavyStaminaCost = 28f
                    };

                case WeaponType.CelestialRing:
                    return new WeaponData
                    {
                        type = WeaponType.CelestialRing,
                        weaponName = "Astral Celestial Ring",
                        vietnameseTitle = "Tinh Tú: Thiên Luân",
                        description = "Vòng tròn đa lớp đồng tâm xoay ngược chiều mang cổ ngữ phát sáng; tấn công tầm trung bằng sóng xoay và phóng vòng cắt không gian.",
                        attackRange = 4.2f,
                        attackSpeed = 0.24f,
                        comboHits = 3,
                        comboDamage = new int[] { 28, 36, 52 },
                        heavyDamage = 88,
                        heavyCooldown = 0.38f,
                        manaGainOnHit = 15,
                        normalStaminaCost = 14f,
                        heavyStaminaCost = 28f
                    };

                // --- FINAL BOSS EXCLUSIVE WEAPONS (NOT UNLOCKABLE FOR PLAYERS) ---
                case WeaponType.BossScepterBlade:
                    return new WeaponData
                    {
                        type = WeaponType.BossScepterBlade,
                        weaponName = "Sovereign Scepter-Blade",
                        vietnameseTitle = "Hoàng Quyền: Vương Trượng Nhật Nguyệt",
                        description = "Độc quyền Hoàng Đế Phase 1: Kích trượng lưỡi trăng khuyết mạ vàng tách lưỡi quét rộng ở đòn 3; đòn nặng nện đất phóng cột sóng sáng 4.8m.",
                        attackRange = 3.8f,
                        attackSpeed = 0.24f,
                        comboHits = 3,
                        comboDamage = new int[] { 34, 44, 62 },
                        heavyDamage = 96,
                        heavyCooldown = 0.40f,
                        manaGainOnHit = 16,
                        normalStaminaCost = 12f,
                        heavyStaminaCost = 24f
                    };

                case WeaponType.BossVoidScythe:
                    return new WeaponData
                    {
                        type = WeaponType.BossVoidScythe,
                        weaponName = "Chaos Astral Scythe",
                        vietnameseTitle = "Hỗn Mang: Đại Liêm Hư Không",
                        description = "Độc quyền Chúa Tể Hỗn Mang Phase 2: Lưỡi hái khổng lồ 4 nhịp tốc độ cao kèm Dư Ảnh Chém Trễ tự cắt lại sau 0.45s (+40% ST); đòn nặng kéo giật kích nổ.",
                        attackRange = 4.8f,
                        attackSpeed = 0.18f,
                        comboHits = 4,
                        comboDamage = new int[] { 38, 46, 56, 74 },
                        heavyDamage = 112,
                        heavyCooldown = 0.35f,
                        manaGainOnHit = 18,
                        normalStaminaCost = 10f,
                        heavyStaminaCost = 22f,
                        hasDelayedShadowEcho = true,
                        shadowEchoDelay = 0.45f,
                        shadowEchoDamageRatio = 0.40f
                    };

                default:
                    return GetDefault(WeaponType.Katana);
            }
        }
    }
}
