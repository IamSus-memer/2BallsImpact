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

        // Stats
        public float attackRange;
        public float attackSpeed; // combo hit delay
        public int comboHits;
        public int[] comboDamage;
        public int heavyDamage;
        public int manaGainOnHit;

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
                        description = "Tốc độ ra đòn cực nhanh, áp sát dồn dập, đòn nặng hất tung đối thủ lên không trung.",
                        attackRange = 1.35f,
                        attackSpeed = 0.16f,
                        comboHits = 3,
                        comboDamage = new int[] { 28, 36, 56 },
                        heavyDamage = 85,
                        manaGainOnHit = 16
                    };

                case WeaponType.Katana:
                    return new WeaponData
                    {
                        type = WeaponType.Katana,
                        weaponName = "Muramasa Blade",
                        vietnameseTitle = "Cận Chiến: Hắc Kiếm Katana",
                        description = "Vũ khí cân bằng hoàn hảo, nhát chém hình bán nguyệt sắc bén, đòn nặng lướt chém xuyên thấu (Iai Slash).",
                        attackRange = 2.4f,
                        attackSpeed = 0.22f,
                        comboHits = 3,
                        comboDamage = new int[] { 40, 52, 80 },
                        heavyDamage = 115,
                        manaGainOnHit = 14
                    };

                case WeaponType.Spear:
                    return new WeaponData
                    {
                        type = WeaponType.Spear,
                        weaponName = "Dragon Polearm",
                        vietnameseTitle = "Cán Dài: Long Thương / Thiết Bổng",
                        description = "Tầm đánh xa nhất cận chiến, kiểm soát khoảng cách tuyệt đối, đòn nặng xoay tròn liên hoàn đẩy lùi kẻ địch.",
                        attackRange = 3.6f,
                        attackSpeed = 0.28f,
                        comboHits = 2,
                        comboDamage = new int[] { 55, 75 },
                        heavyDamage = 120,
                        manaGainOnHit = 12
                    };

                case WeaponType.Ranged:
                    return new WeaponData
                    {
                        type = WeaponType.Ranged,
                        weaponName = "Shadow Kunai & Bow",
                        vietnameseTitle = "Tầm Xa: Phi Tiêu & Hắc Cung",
                        description = "Tấn công tầm xa liên tục bằng phi tiêu bóng tối, đòn nặng tụ lực bắn tên xuyên giáp kích nổ.",
                        attackRange = 10f,
                        attackSpeed = 0.25f,
                        comboHits = 2,
                        comboDamage = new int[] { 35, 45 },
                        heavyDamage = 105,
                        manaGainOnHit = 10
                    };

                default:
                    return GetDefault(WeaponType.Katana);
            }
        }
    }
}
