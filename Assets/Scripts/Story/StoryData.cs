using System;
using UnityEngine;
using ShadowFight2D.Core;

namespace ShadowFight2D.Story
{
    public enum StoryStageKind
    {
        Creep = 0,
        Elite = 1,
        FinalBoss = 2
    }

    public enum BossMechanicId
    {
        None = 0,
        Elite1_WindFlight = 1,
        Elite2_BloodmoonDomain = 2,
        Elite3_TemperedArmor = 3,
        Elite4_CyberMimicTitan = 4,
        Elite5_AstralAnomaly = 5,
        FinalBoss_TwoPhaseSovereign = 6
    }

    [Serializable]
    public class StoryDialogueLine
    {
        public string speaker;
        public string text;
        public bool isPlayer;

        public StoryDialogueLine(string speaker, string text, bool isPlayer = false)
        {
            this.speaker = speaker;
            this.text = text;
            this.isPlayer = isPlayer;
        }
    }

    [Serializable]
    public class StoryChapterInfo
    {
        public int chapterIndex;          // 1..6 (6 = Chung kết Màn 21)
        public string chapterTitle;
        public string chapterSubtitle;
        public string lockedHint;
        public string sealedLoreNotice;
        public string fullStorySummary;
        public Color accentColor;
        public int startStage;
        public int endStage;
        public ArenaType eliteArena;
    }

    [Serializable]
    public class StoryStageDef
    {
        public int stageNumber;           // 1..21
        public int chapterIndex;          // 1..6
        public int stageInChapter;        // 1..4 (1 for stage 21)
        public string stageTitle;
        public string stageSubtitle;
        public StoryStageKind kind;

        public ArenaType arenaType;
        public int creepTintIndex;        // 1..5 when arenaType == ArenaType.StoryPath

        // Enemy configuration
        public string enemyName;
        public string enemyTitle;
        public SkinType enemySkin;
        public int enemyColorIndex;
        public bool useCustomThemeColor;
        public Color enemyThemeColor;
        public WeaponType enemyWeapon;
        public SkillId enemySkill1;
        public SkillId enemySkill2;
        public int enemyMaxHp;
        public int phase2MaxHp;
        public float enemyDamageMultiplier = 1.0f;
        public float enemyScale = 1.0f;
        public float phase2Scale = 1.0f;
        public float enemyMoveSpeed = 8.5f;
        public float enemyJumpForce = 15.5f;
        public ControlType aiDifficulty = ControlType.AI_Medium;
        public BossMechanicId bossMechanicId = BossMechanicId.None;
        public bool isMultiPhaseBoss;

        // Unlock reward (5 Elites only; Final Boss does not unlock boss kit)
        public bool hasUnlockReward;
        public WeaponType unlockWeapon;
        public SkillId unlockSkill;

        // Story dialogues & defeat taunts
        public StoryDialogueLine[] introDialogue;
        public StoryDialogueLine[] victoryDialogue;
        public string[] defeatTaunts;
        public string[] defeatTauntsPhase2;

        public bool IsBossOrElite => kind == StoryStageKind.Elite || kind == StoryStageKind.FinalBoss;

        public string GetRandomDefeatTaunt(bool defeatedInPhase2 = false)
        {
            string[] pool = (defeatedInPhase2 && defeatTauntsPhase2 != null && defeatTauntsPhase2.Length > 0)
                ? defeatTauntsPhase2
                : defeatTaunts;

            if (pool == null || pool.Length == 0)
            {
                return "Ngươi vẫn chưa đủ bản lĩnh để bước tiếp con đường này.";
            }

            int idx = UnityEngine.Random.Range(0, pool.Length);
            return pool[idx];
        }
    }

    public struct StoryCompletionResult
    {
        public int completedStage;
        public bool isFirstClear;
        public bool unlockedNewStage;
        public int nextUnlockedStage;
        public bool unlockedChapterLore;
        public int completedChapterIndex;
        public bool unlockedWeapon;
        public WeaponType rewardWeapon;
        public bool unlockedSkill;
        public SkillId rewardSkill;
        public bool completedEntireStory;
    }
}
