using System.Collections.Generic;
using UnityEngine;
using ShadowFight2D.Core;

namespace ShadowFight2D.Story
{
    public static class StoryProgressManager
    {
        private const string KEY_HIGHEST_UNLOCKED_STAGE = "SF2D_Story_HighestUnlockedStage";
        private const string KEY_HIGHEST_CLEARED_STAGE = "SF2D_Story_HighestClearedStage";
        private const string KEY_COMPLETED_CHAPTERS_MASK = "SF2D_Story_CompletedChaptersMask";
        private const string KEY_UNLOCKED_WEAPONS_MASK = "SF2D_Story_UnlockedWeaponsMask";
        private const string KEY_UNLOCKED_SKILLS_MASK = "SF2D_Story_UnlockedSkillsMask";
        private const string KEY_HAS_SEEN_PROLOGUE = "SF2D_Story_HasSeenPrologue";

        private static bool _loaded = false;
        private static int _highestUnlockedStage = 1;
        private static int _highestClearedStage = 0;
        private static int _completedChaptersMask = 0;
        private static int _unlockedWeaponsMask = 0;
        private static int _unlockedSkillsMask = 0;
        private static bool _hasSeenPrologue = false;

        public static bool HasSeenPrologue
        {
            get
            {
                EnsureLoaded();
                return _hasSeenPrologue;
            }
        }

        public static void MarkPrologueSeen()
        {
            EnsureLoaded();
            if (!_hasSeenPrologue)
            {
                _hasSeenPrologue = true;
                Save();
            }
        }

        private static bool _demoUnlockAll = false;

        /// <summary>
        /// Runtime toggle for Demo / Presentation: reveals all 6 chapters, 21 stages,
        /// all chapter summaries, and all 5 Elite unlocks without overwriting saved PlayerPrefs.
        /// Strictly locked OFF when DemoModConfig.IsDemoModeEnabled is false (Official Public Release).
        /// </summary>
        public static bool DemoUnlockAll
        {
            get => DemoMod.DemoModConfig.IsDemoModeEnabled && _demoUnlockAll;
            set => _demoUnlockAll = DemoMod.DemoModConfig.IsDemoModeEnabled && value;
        }

        public static int HighestUnlockedStage
        {
            get
            {
                EnsureLoaded();
                int cap = StoryDatabase.EffectivePlayableStages;
                if (DemoUnlockAll) return cap;
                int effectiveUnlocked = _highestUnlockedStage;
                // Auto-unlock Stage 21 for players who already beat Stage 20 once the Final Boss seal is lifted!
                if (!StoryDatabase.IsFinalBossSealed && _highestClearedStage >= 20 && effectiveUnlocked < StoryDatabase.TOTAL_STAGES)
                {
                    effectiveUnlocked = StoryDatabase.TOTAL_STAGES;
                }
                return Mathf.Min(effectiveUnlocked, cap);
            }
        }

        public static int HighestClearedStage
        {
            get
            {
                EnsureLoaded();
                int cap = StoryDatabase.EffectivePlayableStages;
                return DemoUnlockAll ? cap : Mathf.Min(_highestClearedStage, cap);
            }
        }

        public static bool IsStoryCompleted
        {
            get
            {
                EnsureLoaded();
                if (StoryDatabase.IsFinalBossSealed) return false;
                return DemoUnlockAll || _highestClearedStage >= StoryDatabase.TOTAL_STAGES;
            }
        }

        private static void EnsureLoaded()
        {
            if (_loaded) return;
            _loaded = true;

            _highestUnlockedStage = Mathf.Clamp(PlayerPrefs.GetInt(KEY_HIGHEST_UNLOCKED_STAGE, 1), 1, StoryDatabase.TOTAL_STAGES);
            _highestClearedStage = Mathf.Clamp(PlayerPrefs.GetInt(KEY_HIGHEST_CLEARED_STAGE, 0), 0, StoryDatabase.TOTAL_STAGES);
            _completedChaptersMask = PlayerPrefs.GetInt(KEY_COMPLETED_CHAPTERS_MASK, 0);
            _unlockedWeaponsMask = PlayerPrefs.GetInt(KEY_UNLOCKED_WEAPONS_MASK, 0);
            _unlockedSkillsMask = PlayerPrefs.GetInt(KEY_UNLOCKED_SKILLS_MASK, 0);
            _hasSeenPrologue = PlayerPrefs.GetInt(KEY_HAS_SEEN_PROLOGUE, 0) == 1;
        }

        public static void Save()
        {
            EnsureLoaded();
            PlayerPrefs.SetInt(KEY_HIGHEST_UNLOCKED_STAGE, _highestUnlockedStage);
            PlayerPrefs.SetInt(KEY_HIGHEST_CLEARED_STAGE, _highestClearedStage);
            PlayerPrefs.SetInt(KEY_COMPLETED_CHAPTERS_MASK, _completedChaptersMask);
            PlayerPrefs.SetInt(KEY_UNLOCKED_WEAPONS_MASK, _unlockedWeaponsMask);
            PlayerPrefs.SetInt(KEY_UNLOCKED_SKILLS_MASK, _unlockedSkillsMask);
            PlayerPrefs.SetInt(KEY_HAS_SEEN_PROLOGUE, _hasSeenPrologue ? 1 : 0);
            PlayerPrefs.Save();
        }

        public static void ResetProgress()
        {
            _loaded = true;
            DemoUnlockAll = false;
            _highestUnlockedStage = 1;
            _highestClearedStage = 0;
            _completedChaptersMask = 0;
            _unlockedWeaponsMask = 0;
            _unlockedSkillsMask = 0;
            _hasSeenPrologue = false;
            Save();
        }

        public static bool IsStageUnlocked(int stageNumber)
        {
            EnsureLoaded();
            if (StoryDatabase.IsFinalBossStageSealed(stageNumber)) return false;
            if (DemoUnlockAll) return stageNumber >= 1 && stageNumber <= StoryDatabase.EffectivePlayableStages;
            return stageNumber >= 1 && stageNumber <= HighestUnlockedStage;
        }

        public static bool IsStageCleared(int stageNumber)
        {
            EnsureLoaded();
            if (StoryDatabase.IsFinalBossStageSealed(stageNumber)) return false;
            if (DemoUnlockAll) return stageNumber >= 1 && stageNumber <= StoryDatabase.EffectivePlayableStages;
            return stageNumber >= 1 && stageNumber <= _highestClearedStage;
        }

        /// <summary>
        /// Chapter 1 is always visible. Chapters 2..6 stay hidden ("???") until the player
        /// unlocks at least the first stage of that chapter (or enables DemoUnlockAll).
        /// Chapter 6 stays sealed while StoryDatabase.IsFinalBossSealed is true.
        /// </summary>
        public static bool IsChapterVisible(int chapterIndex)
        {
            EnsureLoaded();
            if (StoryDatabase.IsFinalBossChapterSealed(chapterIndex)) return false;
            if (DemoUnlockAll || chapterIndex <= 1) return true;
            StoryChapterInfo chapter = StoryDatabase.GetChapter(chapterIndex);
            return chapter != null && HighestUnlockedStage >= chapter.startStage;
        }

        /// <summary>
        /// Full chapter story summary stays sealed until the chapter's Elite (or Final Boss) is defeated.
        /// </summary>
        public static bool IsChapterLoreUnlocked(int chapterIndex)
        {
            EnsureLoaded();
            if (StoryDatabase.IsFinalBossChapterSealed(chapterIndex)) return false;
            if (DemoUnlockAll) return true;
            int bit = 1 << Mathf.Clamp(chapterIndex, 0, 30);
            return (_completedChaptersMask & bit) != 0;
        }

        public static bool IsWeaponUnlockedInStory(WeaponType weapon)
        {
            EnsureLoaded();
            if (FighterCustomization.IsDefaultWeapon(weapon)) return true;
            if (FighterCustomization.IsBossExclusiveWeapon(weapon)) return false;
            if ((DemoUnlockAll || DemoMod.DemoModConfig.ShouldUnlockAllKitInStory) && FighterCustomization.IsEliteUnlockWeapon(weapon)) return true;

            int bit = 1 << (int)weapon;
            return (_unlockedWeaponsMask & bit) != 0;
        }

        public static bool IsSkillUnlockedInStory(SkillId skill)
        {
            EnsureLoaded();
            if (FighterCustomization.IsDefaultSkill(skill)) return true;
            if (FighterCustomization.IsBossExclusiveSkill(skill)) return false;
            if ((DemoUnlockAll || DemoMod.DemoModConfig.ShouldUnlockAllKitInStory) && FighterCustomization.IsEliteUnlockSkill(skill)) return true;

            int bit = 1 << (int)skill;
            return (_unlockedSkillsMask & bit) != 0;
        }

        /// <summary>
        /// Enforces the 3-mode weapon loadout rules:
        /// - Co-op Boss Raid: all 9 playable weapons unlocked (4 default + 5 Elite; Final Boss weapons strictly locked).
        /// - Story Mode: 4 default + unlocked Elite weapons (Boss exclusive weapons remain locked).
        /// - Offline Free Battle / Online PvP / Training: all 9 playable weapons (4 default + 5 Elite).
        /// </summary>
        public static List<WeaponType> GetAvailableWeapons(bool isStoryMode, bool isCoopBoss)
        {
            EnsureLoaded();
            var result = new List<WeaponType>();

            if (isCoopBoss)
            {
                WeaponType[] raidPlayable = FighterCustomization.GetPlayablePvPWeapons();
                for (int i = 0; i < raidPlayable.Length; i++)
                {
                    if (FighterCustomization.IsBossRaidAllowedWeapon(raidPlayable[i]))
                    {
                        result.Add(raidPlayable[i]);
                    }
                }
                return result;
            }

            WeaponType[] allPlayable = FighterCustomization.GetPlayablePvPWeapons();
            for (int i = 0; i < allPlayable.Length; i++)
            {
                WeaponType w = allPlayable[i];
                if (!isStoryMode || IsWeaponUnlockedInStory(w))
                {
                    result.Add(w);
                }
            }
            return result;
        }

        /// <summary>
        /// Enforces the 3-mode skill loadout rules:
        /// - Co-op Boss Raid: all 11 playable skills unlocked (6 default + 5 Elite; Final Boss skills strictly locked).
        /// - Story Mode: 6 default + unlocked Elite skills (Boss exclusive skills remain locked).
        /// - Offline Free Battle / Online PvP / Training: all 11 playable skills (6 default + 5 Elite).
        /// </summary>
        public static List<SkillId> GetAvailableSkills(bool isStoryMode, bool isCoopBoss)
        {
            EnsureLoaded();
            var result = new List<SkillId>();

            if (isCoopBoss)
            {
                SkillId[] raidPlayable = FighterCustomization.GetPlayablePvPSkills();
                for (int i = 0; i < raidPlayable.Length; i++)
                {
                    if (FighterCustomization.IsBossRaidAllowedSkill(raidPlayable[i]))
                    {
                        result.Add(raidPlayable[i]);
                    }
                }
                return result;
            }

            SkillId[] allPlayable = FighterCustomization.GetPlayablePvPSkills();
            for (int i = 0; i < allPlayable.Length; i++)
            {
                SkillId s = allPlayable[i];
                if (!isStoryMode || IsSkillUnlockedInStory(s))
                {
                    result.Add(s);
                }
            }
            return result;
        }

        /// <summary>
        /// Records a Story stage victory, unlocks the next stage, chapter summary (if Elite/Boss),
        /// and Elite weapon/skill reward (Final Boss Stage 21 intentionally unlocks story completion only).
        /// </summary>
        public static StoryCompletionResult CompleteStage(StoryStageDef stage)
        {
            EnsureLoaded();
            var result = new StoryCompletionResult
            {
                completedStage = stage != null ? stage.stageNumber : 0,
                nextUnlockedStage = _highestUnlockedStage
            };
            if (stage == null) return result;

            if (DemoMod.DemoModConfig.ShouldSkipRealSavePersistence())
            {
                // Return realistic StoryCompletionResult so post-battle Cutscenes & Ending play 100%,
                // while leaving PlayerPrefs / real player progression completely untouched!
                result.isFirstClear = stage.stageNumber > _highestClearedStage;
                result.nextUnlockedStage = Mathf.Min(StoryDatabase.EffectivePlayableStages, stage.stageNumber + 1);
                StoryChapterInfo demoCh = StoryDatabase.GetChapter(stage.chapterIndex);
                if (demoCh != null && stage.stageNumber >= demoCh.endStage)
                {
                    result.unlockedChapterLore = true;
                    result.completedChapterIndex = stage.chapterIndex;
                }
                if (!StoryDatabase.IsFinalBossSealed && stage.stageNumber >= StoryDatabase.TOTAL_STAGES)
                {
                    result.completedEntireStory = true;
                }
                return result;
            }

            result.isFirstClear = stage.stageNumber > _highestClearedStage;
            if (stage.stageNumber > _highestClearedStage)
            {
                _highestClearedStage = stage.stageNumber;
            }

            int nextStage = Mathf.Min(StoryDatabase.EffectivePlayableStages, stage.stageNumber + 1);
            if (nextStage > _highestUnlockedStage)
            {
                _highestUnlockedStage = nextStage;
                result.unlockedNewStage = true;
                result.nextUnlockedStage = _highestUnlockedStage;
            }

            // Mark chapter completed (unlocks full chapter summary) when clearing Elite or Final Boss
            StoryChapterInfo chapter = StoryDatabase.GetChapter(stage.chapterIndex);
            if (chapter != null && stage.stageNumber >= chapter.endStage)
            {
                int chBit = 1 << Mathf.Clamp(stage.chapterIndex, 0, 30);
                if ((_completedChaptersMask & chBit) == 0)
                {
                    _completedChaptersMask |= chBit;
                    result.unlockedChapterLore = true;
                    result.completedChapterIndex = stage.chapterIndex;
                }
            }

            // Unlock Elite weapon & skill (never unlock Final Boss exclusive kit)
            if (stage.hasUnlockReward && stage.kind == StoryStageKind.Elite)
            {
                if (FighterCustomization.IsEliteUnlockWeapon(stage.unlockWeapon))
                {
                    int wBit = 1 << (int)stage.unlockWeapon;
                    if ((_unlockedWeaponsMask & wBit) == 0)
                    {
                        _unlockedWeaponsMask |= wBit;
                        result.unlockedWeapon = true;
                        result.rewardWeapon = stage.unlockWeapon;
                    }
                }

                if (FighterCustomization.IsEliteUnlockSkill(stage.unlockSkill))
                {
                    int sBit = 1 << (int)stage.unlockSkill;
                    if ((_unlockedSkillsMask & sBit) == 0)
                    {
                        _unlockedSkillsMask |= sBit;
                        result.unlockedSkill = true;
                        result.rewardSkill = stage.unlockSkill;
                    }
                }
            }

            if (stage.stageNumber >= StoryDatabase.TOTAL_STAGES)
            {
                result.completedEntireStory = true;
            }

            Save();
            return result;
        }

        public static string GetUnlockRequirementText(WeaponType weapon)
        {
            switch (weapon)
            {
                case WeaponType.WindTome: return "Đánh bại Elite 1 (Màn 4 — Đại Sư Huynh) để mở khóa";
                case WeaponType.BloodmoonKatana: return "Đánh bại Elite 2 (Màn 8 — Thủ Lĩnh Huyết Nguyệt) để mở khóa";
                case WeaponType.ForgeHammer: return "Đánh bại Elite 3 (Màn 12 — Tổng Quản Lò Rèn) để mở khóa";
                case WeaponType.CyberLightblade: return "Đánh bại Elite 4 (Màn 16 — Thống Lĩnh Cận Vệ Cyber) để mở khóa";
                case WeaponType.CelestialRing: return "Đánh bại Elite 5 (Màn 20 — Hộ Vệ Tinh Tú) để mở khóa";
                default: return "Vũ khí mặc định";
            }
        }

        public static string GetUnlockRequirementText(SkillId skill)
        {
            switch (skill)
            {
                case SkillId.TempestWindCombo: return "Đánh bại Elite 1 (Màn 4 — Đại Sư Huynh) để mở khóa";
                case SkillId.BloodmoonSwords: return "Đánh bại Elite 2 (Màn 8 — Thủ Lĩnh Huyết Nguyệt) để mở khóa";
                case SkillId.ForgeQuake: return "Đánh bại Elite 3 (Màn 12 — Tổng Quản Lò Rèn) để mở khóa";
                case SkillId.CyberVanguard: return "Đánh bại Elite 4 (Màn 16 — Thống Lĩnh Cận Vệ Cyber) để mở khóa";
                case SkillId.WormholeShift: return "Đánh bại Elite 5 (Màn 20 — Hộ Vệ Tinh Tú) để mở khóa";
                default: return "Kỹ năng mặc định";
            }
        }
    }
}
