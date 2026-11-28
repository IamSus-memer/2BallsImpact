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

                default:
                    return GetDefault(WeaponType.Katana);
            }
        }
    }
}
