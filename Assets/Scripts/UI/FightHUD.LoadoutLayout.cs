using System;
using System.Collections.Generic;
using UnityEngine;
using ShadowFight2D.Core;
using ShadowFight2D.Weapons;
using ShadowFight2D.Skills;
using ShadowFight2D.Audio;
using ShadowFight2D.VFX;
using ShadowFight2D.Network;
using ShadowFight2D.Story;

namespace ShadowFight2D.UI
{
    public partial class FightHUD
    {
        private Vector2 _storyLoadoutScrollPos = Vector2.zero;

        /// <summary>
        /// Ensures PvP / Offline Free Battle selections never contain Boss-exclusive weapons,
        /// Boss-exclusive skills, Boss/Elite skins, or Story-only arenas.
        /// </summary>
        public void SanitizePvPLoadouts()
        {
            if (!FighterCustomization.IsPlayablePlayerSkin(p1SelectedSkin)) p1SelectedSkin = SkinType.Classic;
            if (!FighterCustomization.IsPlayablePlayerSkin(p2SelectedSkin)) p2SelectedSkin = SkinType.Oni;

            if (!FighterCustomization.IsPlayablePvPWeapon(p1SelectedWeapon)) p1SelectedWeapon = WeaponType.Katana;
            if (!FighterCustomization.IsPlayablePvPWeapon(p2SelectedWeapon)) p2SelectedWeapon = WeaponType.Spear;

            if (!FighterCustomization.IsPlayablePvPSkill(p1SelectedSkill1)) p1SelectedSkill1 = SkillId.ShadowStep;
            if (!FighterCustomization.IsPlayablePvPSkill(p1SelectedSkill2)) p1SelectedSkill2 = SkillId.DarkSurge;
            if (!FighterCustomization.IsPlayablePvPSkill(p2SelectedSkill1)) p2SelectedSkill1 = SkillId.CycloneSpin;
            if (!FighterCustomization.IsPlayablePvPSkill(p2SelectedSkill2)) p2SelectedSkill2 = SkillId.MeteorSlam;

            if (!FighterCustomization.IsPlayablePvPArena(p1SelectedArena)) p1SelectedArena = ArenaType.CyberCity;
            if (!FighterCustomization.IsPlayablePvPArena(p2SelectedArena)) p2SelectedArena = ArenaType.CyberCity;
            if (!FighterCustomization.IsPlayablePvPArena(activeMatchArena)) activeMatchArena = p1SelectedArena;
        }

        /// <summary>
        /// Ensures Player 1's Story Mode loadout only equips items currently unlocked in StoryProgressManager.
        /// </summary>
        public void SanitizeStoryPlayerLoadout()
        {
            if (!FighterCustomization.IsPlayablePlayerSkin(p1SelectedSkin))
                p1SelectedSkin = SkinType.Classic;

            if (!StoryProgressManager.IsWeaponUnlockedInStory(p1SelectedWeapon))
                p1SelectedWeapon = WeaponType.Katana;

            if (!StoryProgressManager.IsSkillUnlockedInStory(p1SelectedSkill1))
                p1SelectedSkill1 = SkillId.ShadowStep;

            if (!StoryProgressManager.IsSkillUnlockedInStory(p1SelectedSkill2))
                p1SelectedSkill2 = SkillId.DarkSurge;
        }

        private void DrawPlayableSkinsGrid(int playerNum, SkinType curSkin, Color pColor, float contentWidth)
        {
            SkinType[] playableSkins = FighterCustomization.GetPlayablePlayerSkins();

            // Row 1: 3 skins
            float row1W = (contentWidth - 12f) / 3f;
            GUILayout.BeginHorizontal();
            for (int i = 0; i < 3 && i < playableSkins.Length; i++)
            {
                DrawSingleSkinButton(playerNum, playableSkins[i], curSkin, pColor, row1W);
            }
            GUILayout.EndHorizontal();
            GUILayout.Space(2);

            // Row 2: remaining 2 skins
            if (playableSkins.Length > 3)
            {
                int rem = playableSkins.Length - 3;
                float row2W = (contentWidth - (rem - 1) * 4f - 4f) / rem;
                GUILayout.BeginHorizontal();
                for (int i = 3; i < playableSkins.Length; i++)
                {
                    DrawSingleSkinButton(playerNum, playableSkins[i], curSkin, pColor, row2W);
                }
                GUILayout.EndHorizontal();
            }
            GUI.backgroundColor = Color.white;
        }

        private void DrawPlayableArenasGrid(int playerNum, ArenaType curMap, Color pColor, float contentWidth)
        {
            ArenaType[] playableArenas = FighterCustomization.GetPlayablePvPArenas();

            float mapRow1W = (contentWidth - 12f) / 3f;
            GUILayout.BeginHorizontal();
            for (int i = 0; i < 3 && i < playableArenas.Length; i++)
            {
                DrawSingleArenaButton(playerNum, playableArenas[i], curMap, pColor, mapRow1W);
            }
            GUILayout.EndHorizontal();
            GUILayout.Space(2);

            if (playableArenas.Length > 3)
            {
                int rem = playableArenas.Length - 3;
                float mapRow2W = (contentWidth - (rem - 1) * 4f - 4f) / rem;
                GUILayout.BeginHorizontal();
                for (int i = 3; i < playableArenas.Length; i++)
                {
                    DrawSingleArenaButton(playerNum, playableArenas[i], curMap, pColor, mapRow2W);
                }
                GUILayout.EndHorizontal();
            }
            GUI.backgroundColor = Color.white;
        }

        /// <summary>
        /// Multi-row grouped weapon grid cleanly supporting 4 Default + 5 Elite weapons (9 total).
        /// Boss-exclusive weapons are never displayed.
        /// </summary>
        private void DrawWeaponButtonsGrid(int playerNum, WeaponType curWeapon, Color pColor, float contentWidth, bool enforceStoryUnlock)
        {
            WeaponType[] defaultWeapons = FighterCustomization.GetDefaultWeapons();
            WeaponType[] allPlayable = FighterCustomization.GetPlayablePvPWeapons();
            List<WeaponType> eliteWeapons = new List<WeaponType>();
            for (int i = 0; i < allPlayable.Length; i++)
            {
                if (FighterCustomization.IsEliteUnlockWeapon(allPlayable[i]))
                    eliteWeapons.Add(allPlayable[i]);
            }

            // Group 1: Default 4 weapons (1 row x 4 cols, or 2x2 if narrow)
            DrawLoadoutSubGroupTag("MẶC ĐỊNH (4)", new Color(0.75f, 0.86f, 0.96f), contentWidth);
            int defCols = contentWidth < 360f ? 2 : 4;
            DrawWeaponRows(playerNum, defaultWeapons, curWeapon, pColor, contentWidth, defCols, enforceStoryUnlock);

            GUILayout.Space(3);

            // Group 2: Elite 5 weapons (3 + 2 cols, or 2 + 2 + 1 if narrow)
            string eliteHeader = enforceStoryUnlock ? "DI SẢN ELITE — MỞ KHÓA KHI HẠ ELITE (5)" : "DI SẢN ELITE (5)";
            DrawLoadoutSubGroupTag(eliteHeader, new Color(1f, 0.82f, 0.34f), contentWidth);
            int eliteCols = contentWidth < 360f ? 2 : 3;
            DrawWeaponRows(playerNum, eliteWeapons.ToArray(), curWeapon, pColor, contentWidth, eliteCols, enforceStoryUnlock);

            GUI.backgroundColor = Color.white;
        }

        private void DrawWeaponRows(int playerNum, WeaponType[] list, WeaponType curWeapon, Color pColor, float contentWidth, int cols, bool enforceStoryUnlock)
        {
            if (list == null || list.Length == 0) return;

            for (int start = 0; start < list.Length; start += cols)
            {
                int countInRow = Mathf.Min(cols, list.Length - start);
                float btnW = (contentWidth - (countInRow - 1) * 4f - 6f) / countInRow;

                GUILayout.BeginHorizontal();
                for (int c = 0; c < countInRow; c++)
                {
                    WeaponType wt = list[start + c];
                    bool unlocked = !enforceStoryUnlock || StoryProgressManager.IsWeaponUnlockedInStory(wt);
                    bool isSelected = unlocked && curWeapon == wt;

                    if (!unlocked)
                    {
                        GUI.backgroundColor = new Color(0.14f, 0.14f, 0.18f, 0.72f);
                    }
                    else if (isSelected)
                    {
                        GUI.backgroundColor = Color.Lerp(pColor, Color.white, 0.14f);
                    }
                    else if (FighterCustomization.IsEliteUnlockWeapon(wt))
                    {
                        GUI.backgroundColor = new Color(0.28f, 0.22f, 0.16f);
                    }
                    else
                    {
                        GUI.backgroundColor = new Color(0.19f, 0.22f, 0.28f);
                    }

                    string shortName = GetWeaponShortName(wt);
                    string label = !unlocked ? $"🔒 {shortName}" : (isSelected ? $"✓ {shortName}" : shortName);

                    GUIStyle btnStyle = new GUIStyle(GUI.skin.button)
                    {
                        fontSize = contentWidth < 400f ? 11 : 12,
                        fontStyle = isSelected ? FontStyle.Bold : FontStyle.Normal
                    };
                    if (!unlocked)
                    {
                        btnStyle.normal.textColor = new Color(0.58f, 0.62f, 0.68f);
                    }

                    GUIContent content = unlocked
                        ? new GUIContent(" " + label, CustomGameIcons.GetWeaponBtnIcon(wt))
                        : new GUIContent(label);

                    if (GUILayout.Button(content, btnStyle, GUILayout.Width(btnW), GUILayout.Height(30)))
                    {
                        if (unlocked)
                        {
                            if (playerNum == 1) p1SelectedWeapon = wt;
                            else p2SelectedWeapon = wt;
                            ApplyPreviewToFighters(!enforceStoryUnlock);
                            ProceduralAudio.Play(SoundType.MenuClick, 0.6f);
                        }
                        else
                        {
                            ShowBanner(GetEliteWeaponUnlockHint(wt), 2.4f);
                            ProceduralAudio.Play(SoundType.MenuClick, 0.4f);
                        }
                    }
                }
                GUILayout.EndHorizontal();
                GUILayout.Space(2);
            }
        }

        /// <summary>
        /// Multi-row grouped skill grid cleanly supporting 6 Default + 5 Elite skills (11 total).
        /// Boss-exclusive skills are never displayed.
        /// </summary>
        private void DrawSkillButtonsGridGrouped(int playerNum, int slot, SkillId current, Color highlight, float contentWidth, bool enforceStoryUnlock)
        {
            SkillId[] defaultSkills = FighterCustomization.GetDefaultSkills();
            SkillId[] allPlayable = FighterCustomization.GetPlayablePvPSkills();
            List<SkillId> eliteSkills = new List<SkillId>();
            for (int i = 0; i < allPlayable.Length; i++)
            {
                if (FighterCustomization.IsEliteUnlockSkill(allPlayable[i]))
                    eliteSkills.Add(allPlayable[i]);
            }

            int cols = contentWidth < 360f ? 2 : 3;

            DrawLoadoutSubGroupTag("MẶC ĐỊNH (6)", new Color(0.56f, 0.88f, 1f), contentWidth);
            DrawSkillRows(playerNum, slot, defaultSkills, current, highlight, contentWidth, cols, enforceStoryUnlock);

            GUILayout.Space(2);

            string eliteHeader = enforceStoryUnlock ? "DI SẢN ELITE — MỞ KHÓA KHI HẠ ELITE (5)" : "DI SẢN ELITE (5)";
            DrawLoadoutSubGroupTag(eliteHeader, new Color(1f, 0.80f, 0.34f), contentWidth);
            DrawSkillRows(playerNum, slot, eliteSkills.ToArray(), current, highlight, contentWidth, cols, enforceStoryUnlock);

            GUI.backgroundColor = Color.white;
        }

        private void DrawSkillRows(int playerNum, int slot, SkillId[] list, SkillId current, Color highlight, float contentWidth, int cols, bool enforceStoryUnlock)
        {
            if (list == null || list.Length == 0) return;

            for (int start = 0; start < list.Length; start += cols)
            {
                int countInRow = Mathf.Min(cols, list.Length - start);
                float btnW = (contentWidth - (countInRow - 1) * 4f - 6f) / countInRow;

                GUILayout.BeginHorizontal();
                for (int c = 0; c < countInRow; c++)
                {
                    SkillId s = list[start + c];
                    bool unlocked = !enforceStoryUnlock || StoryProgressManager.IsSkillUnlockedInStory(s);
                    bool isSel = unlocked && current == s;

                    if (!unlocked)
                    {
                        GUI.backgroundColor = new Color(0.14f, 0.14f, 0.18f, 0.72f);
                    }
                    else if (isSel)
                    {
                        GUI.backgroundColor = Color.Lerp(highlight, Color.white, 0.14f);
                    }
                    else if (FighterCustomization.IsEliteUnlockSkill(s))
                    {
                        GUI.backgroundColor = new Color(0.28f, 0.21f, 0.16f);
                    }
                    else
                    {
                        GUI.backgroundColor = new Color(0.19f, 0.22f, 0.28f);
                    }

                    string sName = GetSkillShortName(s);
                    string label = !unlocked ? $"🔒 {sName}" : (isSel ? $"✓ {sName}" : sName);

                    GUIStyle btnStyle = new GUIStyle(GUI.skin.button)
                    {
                        fontSize = contentWidth < 400f ? 10 : 11,
                        fontStyle = isSel ? FontStyle.Bold : FontStyle.Normal
                    };
                    if (!unlocked)
                    {
                        btnStyle.normal.textColor = new Color(0.58f, 0.62f, 0.68f);
                    }

                    GUIContent content = unlocked
                        ? new GUIContent(" " + label, CustomGameIcons.GetSkillBtnIcon(s))
                        : new GUIContent(label);

                    if (GUILayout.Button(content, btnStyle, GUILayout.Width(btnW), GUILayout.Height(28)))
                    {
                        if (unlocked)
                        {
                            if (playerNum == 1)
                            {
                                if (slot == 1) p1SelectedSkill1 = s;
                                else p1SelectedSkill2 = s;
                            }
                            else
                            {
                                if (slot == 1) p2SelectedSkill1 = s;
                                else p2SelectedSkill2 = s;
                            }
                            ApplyPreviewToFighters(!enforceStoryUnlock);
                            ProceduralAudio.Play(SoundType.MenuClick, 0.6f);
                        }
                        else
                        {
                            ShowBanner(GetEliteSkillUnlockHint(s), 2.4f);
                            ProceduralAudio.Play(SoundType.MenuClick, 0.4f);
                        }
                    }
                }
                GUILayout.EndHorizontal();
                GUILayout.Space(2);
            }
        }

        private void DrawLoadoutSubGroupTag(string text, Color accentColor, float width)
        {
            Rect r = GUILayoutUtility.GetRect(width, 16f);
            GUIStyle tagStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 10,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleLeft,
                normal = { textColor = accentColor }
            };
            GUI.Label(new Rect(r.x + 2f, r.y, r.width - 4f, r.height), "▸ " + text, tagStyle);
        }

        /// <summary>
        /// Compact P1 loadout panel rendered inside Story Mode so the player can equip
        /// unlocked Elite weapons/skills right before entering a Story stage.
        /// </summary>
        private void DrawStoryPlayerLoadoutPanel(Rect rect)
        {
            SanitizeStoryPlayerLoadout();

            Color pColor = FighterCustomization.GetColor(p1ColorIndex);
            GUI.DrawTexture(rect, _p1PanelBgTex);
            DrawNeonBorder(rect, new Color(pColor.r, pColor.g, pColor.b, 0.55f), 1.5f);

            Rect inner = new Rect(rect.x + 10f, rect.y + 8f, rect.width - 20f, rect.height - 14f);
            float contentW = inner.width - 20f;

            GUILayout.BeginArea(inner);
            _storyLoadoutScrollPos = GUILayout.BeginScrollView(_storyLoadoutScrollPos, false, false);

            DrawSectionHeader("TRANG BỊ NHÂN VẬT CHÍNH (CỐT TRUYỆN)", pColor, contentW);
            GUILayout.Space(4);

            // Compact live preview card at top of Story loadout
            DrawCharacterPreviewCardInPanel(1, contentW);
            GUILayout.Space(6);

            // Color swatches (2 rows x 4)
            DrawSectionHeader("MÀU SẮC", pColor, contentW);
            GUILayout.Space(2);
            float colBtnW = (contentW - 16f) / 4f;
            for (int row = 0; row < 2; row++)
            {
                GUILayout.BeginHorizontal();
                for (int col = 0; col < 4; col++)
                {
                    int i = row * 4 + col;
                    if (i >= FighterCustomization.ColorPalette.Length) break;

                    bool isMine = (p1ColorIndex == i);
                    Color sw = FighterCustomization.ColorPalette[i];
                    GUI.backgroundColor = isMine ? Color.Lerp(sw, Color.white, 0.22f) : sw * 0.72f;
                    string cLabel = isMine ? $"✓ {FighterCustomization.ColorNames[i]}" : FighterCustomization.ColorNames[i];
                    GUIStyle cStyle = new GUIStyle(GUI.skin.button) { fontSize = 11, fontStyle = isMine ? FontStyle.Bold : FontStyle.Normal };
                    if (GUILayout.Button(cLabel, cStyle, GUILayout.Width(colBtnW), GUILayout.Height(24)))
                    {
                        p1ColorIndex = i;
                        ApplyPreviewToFighters(false);
                        ProceduralAudio.Play(SoundType.MenuClick, 0.6f);
                    }
                }
                GUILayout.EndHorizontal();
                GUILayout.Space(2);
            }
            GUI.backgroundColor = Color.white;
            GUILayout.Space(5);

            // Skins (5 playable skins only)
            DrawSectionHeader("NGOẠI TRANG (5 BỘ)", pColor, contentW);
            GUILayout.Space(2);
            DrawPlayableSkinsGrid(1, p1SelectedSkin, pColor, contentW);
            GUILayout.Space(6);

            // Weapons (4 default + 5 Elite unlockable)
            DrawSectionHeader("VŨ KHÍ (MỞ KHÓA QUA ELITE)", new Color(1f, 0.82f, 0.36f), contentW);
            GUILayout.Space(2);
            DrawWeaponButtonsGrid(1, p1SelectedWeapon, pColor, contentW, enforceStoryUnlock: true);
            WeaponData wd = WeaponData.GetDefault(p1SelectedWeapon);
            DrawSubInfoCard(wd.vietnameseTitle, wd.description, pColor, contentW);
            GUILayout.Space(6);

            // Skill 1
            DrawSectionHeader("CHIÊU THỨC 1 (PHÍM U)", new Color(0.32f, 0.90f, 1f), contentW);
            GUILayout.Space(2);
            DrawSkillButtonsGridGrouped(1, 1, p1SelectedSkill1, pColor, contentW, enforceStoryUnlock: true);
            SkillData s1 = SkillData.GetDefault(p1SelectedSkill1);
            DrawSubInfoCard($"{s1.vietnameseTitle}  •  {s1.damage} DMG | {s1.manaCost} MP | {s1.cooldown}s", "", new Color(1f, 0.88f, 0.42f), contentW, true);
            GUILayout.Space(5);

            // Skill 2
            DrawSectionHeader("CHIÊU THỨC 2 (PHÍM I)", new Color(0.32f, 0.90f, 1f), contentW);
            GUILayout.Space(2);
            DrawSkillButtonsGridGrouped(1, 2, p1SelectedSkill2, pColor, contentW, enforceStoryUnlock: true);
            SkillData s2 = SkillData.GetDefault(p1SelectedSkill2);
            DrawSubInfoCard($"{s2.vietnameseTitle}  •  {s2.damage} DMG | {s2.manaCost} MP | {s2.cooldown}s", "", new Color(1f, 0.88f, 0.42f), contentW, true);

            GUILayout.Space(6);
            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        private string GetEliteWeaponUnlockHint(WeaponType wt)
        {
            switch (wt)
            {
                case WeaponType.WindTome:        return "🔒 Đánh bại Elite 1 — Đại Sư Huynh (Màn 4) để mở khóa Sách Huyền Phong!";
                case WeaponType.BloodmoonKatana: return "🔒 Đánh bại Elite 2 — Thủ Lĩnh Huyết Nguyệt (Màn 8) để mở khóa Tứ Kiếm & Huyết Katana!";
                case WeaponType.ForgeHammer:     return "🔒 Đánh bại Elite 3 — Tổng Quản Lò Rèn (Màn 12) để mở khóa Cổ Chùy Dung Nham!";
                case WeaponType.CyberLightblade: return "🔒 Đánh bại Elite 4 — Thống Lĩnh Cận Vệ Cyber (Màn 16) để mở khóa Quang Kiếm Cơ Giới!";
                case WeaponType.CelestialRing:   return "🔒 Đánh bại Elite 5 — Hộ Vệ Tinh Tú (Màn 20) để mở khóa Thiên Luân!";
                default:                         return "🔒 Trang bị này chưa được mở khóa!";
            }
        }

        private string GetEliteSkillUnlockHint(SkillId sid)
        {
            switch (sid)
            {
                case SkillId.TempestWindCombo: return "🔒 Đánh bại Elite 1 — Đại Sư Huynh (Màn 4) để mở khóa Bích Thủy Cuồng Phong!";
                case SkillId.BloodmoonSwords:  return "🔒 Đánh bại Elite 2 — Thủ Lĩnh Huyết Nguyệt (Màn 8) để mở khóa Huyết Nguyệt Tứ Kiếm!";
                case SkillId.ForgeQuake:       return "🔒 Đánh bại Elite 3 — Tổng Quản Lò Rèn (Màn 12) để mở khóa Cổ Nham Liệt Địa!";
                case SkillId.CyberVanguard:    return "🔒 Đánh bại Elite 4 — Thống Lĩnh Cận Vệ Cyber (Màn 16) để mở khóa Cận Vệ Quang Tử!";
                case SkillId.WormholeShift:    return "🔒 Đánh bại Elite 5 — Hộ Vệ Tinh Tú (Màn 20) để mở khóa Tinh Không Lỗ Sâu!";
                default:                       return "🔒 Tuyệt kỹ này chưa được mở khóa!";
            }
        }
    }
}
