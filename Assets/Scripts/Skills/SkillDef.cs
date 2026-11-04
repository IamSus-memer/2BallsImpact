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
    }
}
