using System;
using System.Collections.Generic;
using UnityEngine;
using ShadowFight2D.Core;

namespace ShadowFight2D.Skills
{
    [Serializable]
    public class SkillData
    {
        public SkillId id;
        public string skillName;
        public string vietnameseTitle;
        public string description;
        public int manaCost;
        public float cooldown;
        public int damage;
        public float castTime;

        public static SkillData GetDefault(SkillId id)
        {
            switch (id)
            {
                case SkillId.ShadowStep:
                    return new SkillData
                    {
                        id = SkillId.ShadowStep,
                        skillName = "Shadow Blink",
                        vietnameseTitle = "Bóng Ma Đoạt Mệnh (Shadow Step)",
                        description = "Tan biến vào bóng tối, tức thì dịch chuyển ra sau lưng kẻ địch và tung nhát chém chí mạng gây choáng.",
                        manaCost = 35,
                        cooldown = 4.5f,
                        damage = 135,
                        castTime = 0.2f
                    };

                case SkillId.DarkSurge:
                    return new SkillData
                    {
                        id = SkillId.DarkSurge,
                        skillName = "Hadoken Blast",
                        vietnameseTitle = "Khí Công Bóng Tối (Dark Surge)",
                        description = "Tụ luồng hắc năng lượng cực lớn bắn chưởng xuyên đấu trường, đẩy lùi và hất văng đối thủ.",
                        manaCost = 40,
                        cooldown = 4.0f,
                        damage = 150,
                        castTime = 0.35f
                    };

                case SkillId.CycloneSpin:
                    return new SkillData
                    {
                        id = SkillId.CycloneSpin,
                        skillName = "Dark Cyclone",
                        vietnameseTitle = "Cuồng Phong Lốc Xoáy (Cyclone Spin)",
                        description = "Xoay người tạo lốc xoáy bóng tối hung bạo, hút đối thủ lại gần và chém liên tiếp 6 nhát.",
                        manaCost = 45,
                        cooldown = 5.5f,
                        damage = 160,
                        castTime = 0.8f
                    };

                case SkillId.MeteorSlam:
                    return new SkillData
                    {
                        id = SkillId.MeteorSlam,
                        skillName = "Meteor Hellfall",
                        vietnameseTitle = "Thiên Thạch Giáng Thế (Meteor Slam)",
                        description = "Phóng vút lên tầng không rồi lao xuống nện sấm chấn động mặt đất, hất tung đối thủ trong vùng ảnh hưởng.",
                        manaCost = 50,
                        cooldown = 6.5f,
                        damage = 180,
                        castTime = 0.65f
                    };

                case SkillId.ShadowCounter:
                    return new SkillData
                    {
                        id = SkillId.ShadowCounter,
                        skillName = "Mirage Counter",
                        vietnameseTitle = "Phản Đòn Ảo Ảnh (Shadow Counter)",
                        description = "Bật thế thủ phản đòn ảo ảnh. Nếu bị đánh trúng sẽ né hoàn toàn sát thương và phản công sấm sét cực mạnh.",
                        manaCost = 30,
                        cooldown = 5.0f,
                        damage = 150,
                        castTime = 0.05f
                    };

                case SkillId.ExecutionLaser:
                    return new SkillData
                    {
                        id = SkillId.ExecutionLaser,
                        skillName = "Execution Beam",
                        vietnameseTitle = "Tia Hủy Diệt (Execution Beam)",
                        description = "Tập trung toàn bộ hắc khí phóng chùm tia năng lượng hủy diệt xuyên qua toàn bộ đấu trường.",
                        manaCost = 55,
                        cooldown = 7.5f,
                        damage = 210,
                        castTime = 0.7f
                    };

                // --- 5 ELITE UNLOCKABLE SKILLS ---
                case SkillId.TempestWindCombo:
                    return new SkillData
                    {
                        id = SkillId.TempestWindCombo,
                        skillName = "Emerald Waterfall Tempest",
                        vietnameseTitle = "Bích Thủy Cuồng Phong",
                        description = "Liên hoàn 3 nhịp hệ Gió: lướt phóng Thủy Phong Trảm, tung lốc Nghịch Lưu hất tung, nếu trúng sẽ dịch chuyển không trung chém 3 nhát rồi dập mạnh xuống đất.",
                        manaCost = 45,
                        cooldown = 6.5f,
                        damage = 145,
                        castTime = 1.0f
                    };

                case SkillId.BloodmoonSwords:
                    return new SkillData
                    {
                        id = SkillId.BloodmoonSwords,
                        skillName = "Bloodmoon Four Swords",
                        vietnameseTitle = "Huyết Nguyệt Tứ Kiếm",
                        description = "Phóng 4 thanh huyết kiếm sau lưng khóa vị trí mục tiêu và lao tới tốc độ cao không đổi hướng (nghỉ 0.15s giữa mỗi lần, tối đa 4 nhịp) rồi thu hồi về lưng.",
                        manaCost = 45,
                        cooldown = 15.0f,
                        damage = 140,
                        castTime = 0.35f
                    };

                case SkillId.ForgeQuake:
                    return new SkillData
                    {
                        id = SkillId.ForgeQuake,
                        skillName = "Volcanic Canyon Rupture",
                        vietnameseTitle = "Cổ Nham Liệt Địa",
                        description = "Nện búa tạo sóng chấn động lửa đẩy lùi (95 ST) và mở vũng dung nham tồn tại 2.5s đốt cháy liên tục kèm làm chậm 15%.",
                        manaCost = 50,
                        cooldown = 7.0f,
                        damage = 155,
                        castTime = 0.38f
                    };

                case SkillId.CyberVanguard:
                    return new SkillData
                    {
                        id = SkillId.CyberVanguard,
                        skillName = "Photon Vanguard",
                        vietnameseTitle = "Cận Vệ Quang Tử",
                        description = "Trong tầm 9m, triệu hồi 2 Drone Quang Ảnh khóa mục tiêu hai bên sườn, lao gọng kìm áp sát rồi kích nổ lưới laser đồng bộ.",
                        manaCost = 50,
                        cooldown = 7.5f,
                        damage = 165,
                        castTime = 0.45f
                    };

                case SkillId.WormholeShift:
                    return new SkillData
                    {
                        id = SkillId.WormholeShift,
                        skillName = "Cosmic Wormhole",
                        vietnameseTitle = "Tinh Không Lỗ Sâu",
                        description = "Mở cặp lỗ sâu tồn tại 7 giây và dịch chuyển tức thì ra bên cạnh mục tiêu gây xung chấn; cả hai phe đều có thể đi xuyên qua lỗ sâu (nghỉ 3 giây mỗi cặp sau khi dịch chuyển).",
                        manaCost = 35,
                        cooldown = 10.0f,
                        damage = 105,
                        castTime = 0.25f
                    };

                // --- FINAL BOSS EXCLUSIVE SKILLS (NOT UNLOCKABLE FOR PLAYERS) ---
                case SkillId.ImperialSwordArray:
                    return new SkillData
                    {
                        id = SkillId.ImperialSwordArray,
                        skillName = "Imperial Sword Array",
                        vietnameseTitle = "Thiên Kiếm Hoàng Quyền",
                        description = "Độc quyền Hoàng Đế Phase 1: Triệu hồi 5 thanh Kiếm Ánh Sáng Hoàng Kim từ đỉnh điện lao xiên cắm xuống sàn tạo hàng rào năng lượng trong 2 giây.",
                        manaCost = 35,
                        cooldown = 4.5f,
                        damage = 148,
                        castTime = 0.48f
                    };

                case SkillId.SovereignJudgmentBeam:
                    return new SkillData
                    {
                        id = SkillId.SovereignJudgmentBeam,
                        skillName = "Sovereign Judgment Beam",
                        vietnameseTitle = "Long Uy Phán Quyết",
                        description = "Độc quyền Hoàng Đế Phase 1: Cắm Vương Trượng chiếu tia ngắm vàng-đỏ ngang hành lang 0.50s rồi bắn luồng Quang Trụ Long Uy kèm 3 cột chấn động nứt sàn cẩm thạch.",
                        manaCost = 40,
                        cooldown = 5.8f,
                        damage = 145,
                        castTime = 0.50f
                    };

                case SkillId.VoidEclipseDomain:
                    return new SkillData
                    {
                        id = SkillId.VoidEclipseDomain,
                        skillName = "Void Eclipse Domain",
                        vietnameseTitle = "Hỗn Mang Nhật Thực",
                        description = "Độc quyền Chúa Tể Hỗn Mang Phase 2: Combo 3 nhịp tự động — Phong Ấn Thái Cổ hút góc, Nhật Thực Tam Giới xả 5 thiên thạch + 2 laser Cyber, và bổ Đại Liêm chấn động sàn đấu.",
                        manaCost = 45,
                        cooldown = 5.2f,
                        damage = 236,
                        castTime = 0.45f
                    };

                case SkillId.ChaosRiftCataclysm:
                    return new SkillData
                    {
                        id = SkillId.ChaosRiftCataclysm,
                        skillName = "Chaos Rift Cataclysm",
                        vietnameseTitle = "Hư Không Đoạn Giới",
                        description = "Độc quyền Chúa Tể Hỗn Mang Phase 2: Dịch chuyển chớp nhoáng 3 nhịp xé tam giác khe nứt không gian quanh mục tiêu rồi đồng loạt kích nổ chấn động, văng đống đổ nát hỗn mang.",
                        manaCost = 45,
                        cooldown = 5.8f,
                        damage = 195,
                        castTime = 0.40f
                    };

                default:
                    return GetDefault(SkillId.ShadowStep);
            }
        }

        public static List<SkillData> GetAllSkills()
        {
            var list = new List<SkillData>();
            foreach (SkillId s in Enum.GetValues(typeof(SkillId)))
            {
                list.Add(GetDefault(s));
            }
            return list;
        }

        public static List<SkillData> GetPlayablePvPSkills()
        {
            var list = new List<SkillData>();
            foreach (SkillId s in FighterCustomization.GetPlayablePvPSkills())
            {
                list.Add(GetDefault(s));
            }
            return list;
        }
    }
}
