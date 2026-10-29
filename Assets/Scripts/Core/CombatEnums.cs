using System;
using UnityEngine;

namespace ShadowFight2D.Core
{
    public enum WeaponType
    {
        Unarmed = 0,    // Cận thân: Gauntlets / Brawling
        Katana = 1,     // Cận chiến: Melee Blade / Katana
        Spear = 2,      // Vũ khí cán dài: Polearm / Spear / Staff
        Ranged = 3      // Tầm xa: Shadow Bow / Shuriken / Kunai
    }

    public enum SkillId
    {
        ShadowStep = 0,     // Dịch chuyển tức thời ra sau lưng chém bất ngờ
        DarkSurge = 1,      // Bắn luồng khí công bóng tối tầm xa xuyên phá
        CycloneSpin = 2,    // Xoay tròn tạo lốc xoáy bóng tối hút và chém liên hoàn
        MeteorSlam = 3,     // Vọt lên không rồi giáng sấm chấn động xuống mặt đất
        ShadowCounter = 4,  // Thế thủ bóng ma: né đòn & phản công sấm sét
        ExecutionLaser = 5  // Tụ mana bắn chùm tia hủy diệt cực mạnh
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
}
