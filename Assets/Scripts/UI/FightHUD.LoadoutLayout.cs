using System;
using System.Collections.Generic;
using UnityEngine;
using ShadowFight2D.Core;
using ShadowFight2D.Fighters;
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
        // Hover tooltip state for weapon / skill / map selector boxes
        private bool _hoverTooltipActive = false;
        private Rect _hoverTooltipAnchorRect;
        private string _hoverTooltipTitle = "";
        private string _hoverTooltipStats = "";
        private string _hoverTooltipDesc = "";
        private Color _hoverTooltipAccent = Color.cyan;

        private static void FitSingleLineFont(GUIStyle style, string text, float maxWidth, int minFontSize = 9)
        {
            if (style == null || string.IsNullOrEmpty(text) || maxWidth <= 1f) return;
            GUIContent content = new GUIContent(text);
            while (style.fontSize > minFontSize && style.CalcSize(content).x > maxWidth)
            {
                style.fontSize--;
            }
        }

        private static void FitWrappedFont(GUIStyle style, string text, float width, float maxHeight, int minFontSize = 9)
        {
            if (style == null || string.IsNullOrEmpty(text) || width <= 1f || maxHeight <= 1f) return;
            GUIContent content = new GUIContent(text);
            while (style.fontSize > minFontSize && style.CalcHeight(content, width) > maxHeight)
            {
                style.fontSize--;
            }
        }

        private void ResetHoverTooltip()
        {
            _hoverTooltipActive = false;
        }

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

        // =========================================================================
        // 2-COLUMN ARROW SELECTOR LOADOUT PANEL (ONLINE & OFFLINE PVP)
        // Left:  << [ Value ] >> rows (Color, Skin, Weapon, Skill 1, Skill 2, Map, [P2 Control])
        //        Hovering Weapon / Skill 1 / Skill 2 / Map displays a floating stats tooltip.
        // Right: Top = Live Character Preview | Bottom = Character Stats & Active Skills
        // =========================================================================
        private void DrawPlayerSelectionPanel(Rect rect, int playerNum, bool isOnlineMode = false)
        {
            int myColorIdx = playerNum == 1 ? p1ColorIndex : p2ColorIndex;
            int otherColorIdx = playerNum == 1 ? p2ColorIndex : p1ColorIndex;
            Color pColor = FighterCustomization.GetColor(myColorIdx);
            string colorName = FighterCustomization.ColorNames[myColorIdx % FighterCustomization.ColorNames.Length];

            SkinType curSkin = playerNum == 1 ? p1SelectedSkin : p2SelectedSkin;
            WeaponType curW = playerNum == 1 ? p1SelectedWeapon : p2SelectedWeapon;
            SkillId curS1 = playerNum == 1 ? p1SelectedSkill1 : p2SelectedSkill1;
            SkillId curS2 = playerNum == 1 ? p1SelectedSkill2 : p2SelectedSkill2;
            ArenaType curMap = playerNum == 1 ? p1SelectedArena : p2SelectedArena;

            string skinTitle = FighterCustomization.GetSkinName(curSkin);
            WeaponData wData = WeaponData.GetDefault(curW);
            SkillData s1Data = SkillData.GetDefault(curS1);
            SkillData s2Data = SkillData.GetDefault(curS2);

            // Main outer frame
            GUI.DrawTexture(rect, playerNum == 1 ? _p1PanelBgTex : _p2PanelBgTex);
            DrawNeonBorder(rect, new Color(pColor.r, pColor.g, pColor.b, 0.65f), 2f);

            // Top accent bar
            GUI.color = pColor;
            GUI.DrawTexture(new Rect(rect.x, rect.y, rect.width, 4f), _whiteTex);
            GUI.color = Color.white;

            // Header bar inside frame
            float uiScale = Mathf.Clamp(rect.height / 540f, 0.92f, 1.45f);
            float headerH = Mathf.Round(34f * uiScale);
            Rect headerRect = new Rect(rect.x + 14f, rect.y + 6f, rect.width - 28f, headerH);
            GUIStyle headerStyle = new GUIStyle(_titleStyle)
            {
                fontSize = Mathf.RoundToInt((isOnlineMode ? 19f : 16f) * uiScale),
                fontStyle = FontStyle.BoldAndItalic,
                alignment = TextAnchor.MiddleLeft
            };
            headerStyle.normal.textColor = pColor;
            string headerTitle = isOnlineMode
                ? $"NHÂN VẬT CỦA BẠN (P{playerNum})  •  {colorName}  |  {skinTitle}"
                : $"NGƯỜI CHƠI {playerNum}  •  {colorName}  |  {skinTitle}";
            GUI.Label(headerRect, headerTitle, headerStyle);

            // Horizontal divider under header
            float bodyTopY = rect.y + headerH + 10f;
            GUI.color = new Color(pColor.r, pColor.g, pColor.b, 0.35f);
            GUI.DrawTexture(new Rect(rect.x + 2f, bodyTopY - 2f, rect.width - 4f, 1.5f), _whiteTex);
            GUI.color = Color.white;

            // Split body into 2 equal-height columns (59% left gives generous single-line room for all skill/weapon boxes)
            float pad = Mathf.Round(12f * uiScale);
            float bodyH = rect.yMax - bodyTopY - pad * 1.4f;
            float leftRatio = isOnlineMode ? 0.58f : 0.59f;
            float dividerX = rect.x + rect.width * leftRatio;

            // Vertical divider between left controls and right preview/stats
            GUI.color = new Color(pColor.r, pColor.g, pColor.b, 0.42f);
            GUI.DrawTexture(new Rect(dividerX, bodyTopY, 1.5f, rect.yMax - bodyTopY - 2f), _whiteTex);
            GUI.color = Color.white;

            float colTopY = bodyTopY + pad * 0.6f;
            Rect leftRect = new Rect(rect.x + pad, colTopY, (dividerX - rect.x) - pad * 2f, bodyH);
            Rect rightRect = new Rect(dividerX + pad, colTopY, (rect.xMax - dividerX) - pad * 2f, bodyH);

            // === LEFT COLUMN: ARROW SELECTOR ROWS (stretched top-to-bottom to align with right column) ===
            bool showControlRow = (!isOnlineMode && playerNum == 2);
            int rowCount = showControlRow ? 7 : 6;
            float hintH = Mathf.Round(30f * uiScale);
            float rowsAvailH = leftRect.height - hintH - 8f;
            float rowGap = Mathf.Clamp(rowsAvailH * 0.020f, 6f, 12f);
            float rowH = Mathf.Max(36f, (rowsAvailH - rowGap * (rowCount - 1)) / rowCount);
            float curY = leftRect.y;

            // 1. MÀU SẮC
            int colorCount = FighterCustomization.ColorPalette.Length;
            int colorDir = DrawArrowSelectorRow(
                new Rect(leftRect.x, curY, leftRect.width, rowH),
                "Màu sắc",
                "",
                colorName,
                $"{myColorIdx + 1}/{colorCount}",
                null,
                pColor,
                pColor,
                false, null, null, null,
                isOnlineMode);
            if (colorDir != 0)
            {
                int nextColor = CycleColorIndex(myColorIdx, colorDir, isOnlineMode ? -1 : otherColorIdx);
                if (playerNum == 1) p1ColorIndex = nextColor;
                else p2ColorIndex = nextColor;
                ApplyPreviewToFighters();
                ProceduralAudio.Play(SoundType.MenuClick, 0.65f);
            }
            curY += rowH + rowGap;

            // 2. NGOẠI TRANG (5 playable skins)
            SkinType[] playableSkins = FighterCustomization.GetPlayablePlayerSkins();
            int skinIdx = Array.IndexOf(playableSkins, curSkin);
            if (skinIdx < 0) skinIdx = 0;
            int skinDir = DrawArrowSelectorRow(
                new Rect(leftRect.x, curY, leftRect.width, rowH),
                "Ngoại trang",
                "Skin",
                skinTitle,
                $"{skinIdx + 1}/{playableSkins.Length}",
                CustomGameIcons.GetSkinBtnIcon(curSkin),
                null,
                pColor,
                false, null, null, null,
                isOnlineMode);
            if (skinDir != 0)
            {
                int nextIdx = (skinIdx + skinDir + playableSkins.Length) % playableSkins.Length;
                if (playerNum == 1) p1SelectedSkin = playableSkins[nextIdx];
                else p2SelectedSkin = playableSkins[nextIdx];
                ApplyPreviewToFighters();
                ProceduralAudio.Play(SoundType.MenuClick, 0.65f);
            }
            curY += rowH + rowGap;

            // 3. VŨ KHÍ (9 playable weapons: 4 default + 5 Elite)
            WeaponType[] playableWeapons = FighterCustomization.GetPlayablePvPWeapons();
            int weapIdx = Array.IndexOf(playableWeapons, curW);
            if (weapIdx < 0) weapIdx = 0;
            bool isEliteW = FighterCustomization.IsEliteUnlockWeapon(curW);
            Color weaponAccent = isEliteW ? new Color(1f, 0.72f, 0.22f) : new Color(1f, 0.86f, 0.42f);
            string weapDisplay = isEliteW ? $"★ {GetWeaponShortName(curW)}" : GetWeaponShortName(curW);
            int weapDir = DrawArrowSelectorRow(
                new Rect(leftRect.x, curY, leftRect.width, rowH),
                "Vũ khí",
                isEliteW ? "Di sản Elite" : "Mặc định",
                weapDisplay,
                $"{weapIdx + 1}/{playableWeapons.Length}",
                CustomGameIcons.GetWeaponBtnIcon(curW),
                null,
                weaponAccent,
                true,
                $"{wData.vietnameseTitle} ({wData.weaponName})",
                BuildWeaponTooltipStats(wData),
                wData.description,
                isOnlineMode);
            if (weapDir != 0)
            {
                int nextIdx = (weapIdx + weapDir + playableWeapons.Length) % playableWeapons.Length;
                if (playerNum == 1) p1SelectedWeapon = playableWeapons[nextIdx];
                else p2SelectedWeapon = playableWeapons[nextIdx];
                ApplyPreviewToFighters();
                ProceduralAudio.Play(SoundType.MenuClick, 0.65f);
            }
            curY += rowH + rowGap;

            // 4. CHIÊU 1 (11 playable skills: 6 default + 5 Elite)
            SkillId[] playableSkills = FighterCustomization.GetPlayablePvPSkills();
            int s1Idx = Array.IndexOf(playableSkills, curS1);
            if (s1Idx < 0) s1Idx = 0;
            string s1Key = playerNum == 1 ? "Phím U" : "H / Num4";
            bool isEliteS1 = FighterCustomization.IsEliteUnlockSkill(curS1);
            Color s1Accent = isEliteS1 ? new Color(1f, 0.78f, 0.30f) : new Color(0.32f, 0.92f, 1f);
            string s1Display = isEliteS1 ? $"★ {GetSkillShortName(curS1)}" : GetSkillShortName(curS1);
            int s1Dir = DrawArrowSelectorRow(
                new Rect(leftRect.x, curY, leftRect.width, rowH),
                "Chiêu 1",
                s1Key,
                s1Display,
                $"{s1Idx + 1}/{playableSkills.Length}",
                CustomGameIcons.GetSkillBtnIcon(curS1),
                null,
                s1Accent,
                true,
                $"{s1Data.vietnameseTitle}  [{s1Key}]",
                BuildSkillTooltipStats(s1Data),
                s1Data.description,
                isOnlineMode);
            if (s1Dir != 0)
            {
                int nextIdx = (s1Idx + s1Dir + playableSkills.Length) % playableSkills.Length;
                if (playerNum == 1) p1SelectedSkill1 = playableSkills[nextIdx];
                else p2SelectedSkill1 = playableSkills[nextIdx];
                ApplyPreviewToFighters();
                ProceduralAudio.Play(SoundType.MenuClick, 0.65f);
            }
            curY += rowH + rowGap;

            // 5. CHIÊU 2 (11 playable skills: 6 default + 5 Elite)
            int s2Idx = Array.IndexOf(playableSkills, curS2);
            if (s2Idx < 0) s2Idx = 0;
            string s2Key = playerNum == 1 ? "Phím I" : "Y / Num5";
            bool isEliteS2 = FighterCustomization.IsEliteUnlockSkill(curS2);
            Color s2Accent = isEliteS2 ? new Color(1f, 0.78f, 0.30f) : new Color(0.32f, 0.92f, 1f);
            string s2Display = isEliteS2 ? $"★ {GetSkillShortName(curS2)}" : GetSkillShortName(curS2);
            int s2Dir = DrawArrowSelectorRow(
                new Rect(leftRect.x, curY, leftRect.width, rowH),
                "Chiêu 2",
                s2Key,
                s2Display,
                $"{s2Idx + 1}/{playableSkills.Length}",
                CustomGameIcons.GetSkillBtnIcon(curS2),
                null,
                s2Accent,
                true,
                $"{s2Data.vietnameseTitle}  [{s2Key}]",
                BuildSkillTooltipStats(s2Data),
                s2Data.description,
                isOnlineMode);
            if (s2Dir != 0)
            {
                int nextIdx = (s2Idx + s2Dir + playableSkills.Length) % playableSkills.Length;
                if (playerNum == 1) p1SelectedSkill2 = playableSkills[nextIdx];
                else p2SelectedSkill2 = playableSkills[nextIdx];
                ApplyPreviewToFighters();
                ProceduralAudio.Play(SoundType.MenuClick, 0.65f);
            }
            curY += rowH + rowGap;

            // 6. BẢN ĐỒ / MAP (5 playable PvP arenas)
            ArenaType[] playableArenas = FighterCustomization.GetPlayablePvPArenas();
            int aIdx = Array.IndexOf(playableArenas, curMap);
            if (aIdx < 0) aIdx = 0;
            Color mapAccent = new Color(0.42f, 0.96f, 0.62f);
            string mapShort = FighterCustomization.GetArenaShortName(curMap);
            int mapDir = DrawArrowSelectorRow(
                new Rect(leftRect.x, curY, leftRect.width, rowH),
                "Map",
                "Đấu trường",
                mapShort,
                $"{aIdx + 1}/{playableArenas.Length}",
                CustomGameIcons.GetArenaBtnIcon(curMap),
                null,
                mapAccent,
                true,
                FighterCustomization.GetArenaTitle(curMap),
                "Cơ chế & Hiệu ứng đặc biệt của đấu trường (Khác nhau sẽ random 50/50)",
                FighterCustomization.GetArenaDescription(curMap),
                isOnlineMode);
            if (mapDir != 0)
            {
                int nextIdx = (aIdx + mapDir + playableArenas.Length) % playableArenas.Length;
                ArenaType nextArena = playableArenas[nextIdx];
                if (playerNum == 1) p1SelectedArena = nextArena;
                else p2SelectedArena = nextArena;

                activeMatchArena = nextArena;
                if (Arena.ArenaBuilder.Instance != null)
                {
                    Arena.ArenaBuilder.Instance.RebuildArena(nextArena);
                }
                if (ShadowNetworkManager.Instance != null && ShadowNetworkManager.Instance.IsNetworkActive)
                {
                    ShadowNetworkManager.Instance.SyncSelectionChange();
                }
                ProceduralAudio.Play(SoundType.MenuClick, 0.65f);
            }
            curY += rowH + rowGap;

            // 7. ĐIỀU KHIỂN P2 (Offline P2 only)
            if (showControlRow)
            {
                ControlType[] offlineCtrls = { ControlType.Human, ControlType.AI_Easy, ControlType.AI_Medium, ControlType.AI_Hard };
                int ctrlIdx = Array.IndexOf(offlineCtrls, p2ControlType);
                if (ctrlIdx < 0) ctrlIdx = 0;
                string ctrlLabel = p2ControlType == ControlType.Human
                    ? "Bàn Phím (P2)"
                    : (p2ControlType == ControlType.AI_Easy ? "Bot AI — Dễ" : (p2ControlType == ControlType.AI_Medium ? "Bot AI — Vừa" : "Bot AI — Khó"));
                Texture2D ctrlIcon = p2ControlType == ControlType.Human ? CustomGameIcons.HumanIcon : CustomGameIcons.BotIcon;
                int ctrlDir = DrawArrowSelectorRow(
                    new Rect(leftRect.x, curY, leftRect.width, rowH),
                    "Điều khiển",
                    "P2 / AI",
                    ctrlLabel,
                    $"{ctrlIdx + 1}/{offlineCtrls.Length}",
                    ctrlIcon,
                    null,
                    new Color(1f, 0.85f, 0.30f),
                    false, null, null, null,
                    isOnlineMode);
                if (ctrlDir != 0)
                {
                    int nextIdx = (ctrlIdx + ctrlDir + offlineCtrls.Length) % offlineCtrls.Length;
                    p2ControlType = offlineCtrls[nextIdx];
                    ProceduralAudio.Play(SoundType.MenuClick, 0.65f);
                }
            }

            // Bottom hover hint (tall 2-line safe area so text never clips on P2's 7-row panel!)
            GUIStyle leftHintStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = Mathf.Clamp(Mathf.RoundToInt(13f * uiScale), 12, 16),
                fontStyle = FontStyle.Italic,
                wordWrap = true,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = new Color(0.74f, 0.86f, 0.98f, 0.92f) }
            };
            GUI.Label(new Rect(leftRect.x, leftRect.yMax - hintH, leftRect.width, hintH),
                "Di chuột vào ô Vũ khí / Chiêu 1 / Chiêu 2 / Map để xem thông số chi tiết", leftHintStyle);

            // === RIGHT COLUMN: TOP = CHARACTER PREVIEW, BOTTOM = STATS & ACTIVE SKILLS ===
            DrawRightColumnPreviewAndStats(rightRect, playerNum, isOnlineMode, pColor, colorName, skinTitle, curW, wData, curS1, s1Data, curS2, s2Data);
        }

        // =========================================================================
        // STORY MODE P1 LOADOUT PANEL (ARROW SELECTORS + HOVER TOOLTIPS + PREVIEW/STATS)
        // =========================================================================
        private void DrawStoryPlayerLoadoutPanel(Rect rect)
        {
            SanitizeStoryPlayerLoadout();

            Color pColor = FighterCustomization.GetColor(p1ColorIndex);
            string colorName = FighterCustomization.ColorNames[p1ColorIndex % FighterCustomization.ColorNames.Length];
            string skinTitle = FighterCustomization.GetSkinName(p1SelectedSkin);
            WeaponData wData = WeaponData.GetDefault(p1SelectedWeapon);
            SkillData s1Data = SkillData.GetDefault(p1SelectedSkill1);
            SkillData s2Data = SkillData.GetDefault(p1SelectedSkill2);

            GUI.DrawTexture(rect, _p1PanelBgTex);
            DrawNeonBorder(rect, new Color(pColor.r, pColor.g, pColor.b, 0.6f), 1.8f);

            GUI.color = pColor;
            GUI.DrawTexture(new Rect(rect.x, rect.y, rect.width, 3f), _whiteTex);
            GUI.color = Color.white;

            float pad = 10f;
            float curY = rect.y + 8f;
            float innerW = rect.width - pad * 2f;

            // Header
            GUIStyle titleSt = new GUIStyle(EditorBoldLabel())
            {
                fontSize = 13,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = pColor }
            };
            GUI.Label(new Rect(rect.x + pad, curY, innerW, 20f), "TRANG BỊ NHÂN VẬT CHÍNH", titleSt);
            curY += 22f;

            // Top Preview + Compact Stats side-by-side
            float previewBandH = Mathf.Clamp(rect.height * 0.24f, 108f, 146f);
            float pvSize = Mathf.Min(previewBandH - 6f, innerW * 0.38f);
            Rect pvBox = new Rect(rect.x + pad, curY, pvSize, pvSize);
            GUI.DrawTexture(new Rect(pvBox.x - 2f, pvBox.y - 2f, pvBox.width + 4f, pvBox.height + 4f), _darkTex);
            if (_p1PreviewRT != null && _p1PreviewRT.IsCreated())
                GUI.DrawTexture(pvBox, _p1PreviewRT, ScaleMode.ScaleToFit);
            else
                GUI.DrawTexture(pvBox, _lolHudBgTex);
            DrawNeonBorder(pvBox, pColor, 1.5f);

            float stX = pvBox.xMax + 8f;
            float stW = rect.xMax - pad - stX;
            int maxHp = p1 != null ? p1.maxHealth : 1000;
            float maxMp = p1 != null ? p1.maxMana : 100f;
            float maxSt = p1 != null ? p1.maxStamina : 100f;

            float pGap = 4f;
            float pW = (stW - pGap * 2f) / 3f;
            DrawCompactStatPill(new Rect(stX, curY, pW, 24f), "HP", maxHp.ToString(), new Color(0.28f, 0.95f, 0.56f));
            DrawCompactStatPill(new Rect(stX + pW + pGap, curY, pW, 24f), "MP", $"{maxMp:0}", new Color(0.32f, 0.72f, 1f));
            DrawCompactStatPill(new Rect(stX + (pW + pGap) * 2f, curY, pW, 24f), "TL", $"{maxSt:0}", new Color(1f, 0.80f, 0.25f));

            Rect wMiniBox = new Rect(stX, curY + 28f, stW, pvSize - 28f);
            GUI.DrawTexture(wMiniBox, _darkTex);
            DrawNeonBorder(wMiniBox, new Color(1f, 0.84f, 0.34f, 0.4f), 1f);
            GUIStyle wMiniSt = new GUIStyle(GUI.skin.label)
            {
                fontSize = 11,
                wordWrap = true,
                richText = true,
                normal = { textColor = new Color(0.88f, 0.93f, 0.98f) }
            };
            string wMiniText = $"<b>{GetWeaponShortName(p1SelectedWeapon)}</b>\nCombo: {FormatComboDamage(wData.comboDamage)} | Nặng: {wData.heavyDamage}\nTầm: {wData.attackRange:0.#}m | Tốc: {wData.attackSpeed:0.##}s";
            FitWrappedFont(wMiniSt, wMiniText, Mathf.Max(40f, wMiniBox.width - 12f), Mathf.Max(20f, wMiniBox.height - 6f), 8);
            GUI.Label(new Rect(wMiniBox.x + 6f, wMiniBox.y + 3f, wMiniBox.width - 12f, wMiniBox.height - 6f), wMiniText, wMiniSt);

            curY += pvSize + 10f;

            // Arrow Selectors for Story Mode (5 rows: Color, Skin, Weapon, Skill 1, Skill 2)
            float bottomSkillsH = 92f;
            float hintH = 18f;
            float availRowsH = Mathf.Max(175f, rect.yMax - curY - bottomSkillsH - hintH - 14f);
            float rGap = 5f;
            float rH = Mathf.Clamp((availRowsH - rGap * 4f) / 5f, 30f, 44f);

            // 1. Màu sắc
            int colorCount = FighterCustomization.ColorPalette.Length;
            int colorDir = DrawArrowSelectorRow(
                new Rect(rect.x + pad, curY, innerW, rH),
                "Màu sắc", "", colorName, $"{p1ColorIndex + 1}/{colorCount}",
                null, pColor, pColor, false, null, null, null, false);
            if (colorDir != 0)
            {
                p1ColorIndex = CycleColorIndex(p1ColorIndex, colorDir, -1);
                ApplyPreviewToFighters(false);
                ProceduralAudio.Play(SoundType.MenuClick, 0.6f);
            }
            curY += rH + rGap;

            // 2. Ngoại trang
            SkinType[] playableSkins = FighterCustomization.GetPlayablePlayerSkins();
            int skIdx = Array.IndexOf(playableSkins, p1SelectedSkin);
            if (skIdx < 0) skIdx = 0;
            int skDir = DrawArrowSelectorRow(
                new Rect(rect.x + pad, curY, innerW, rH),
                "Ngoại trang", "", skinTitle, $"{skIdx + 1}/{playableSkins.Length}",
                CustomGameIcons.GetSkinBtnIcon(p1SelectedSkin), null, pColor, false, null, null, null, false);
            if (skDir != 0)
            {
                p1SelectedSkin = playableSkins[(skIdx + skDir + playableSkins.Length) % playableSkins.Length];
                ApplyPreviewToFighters(false);
                ProceduralAudio.Play(SoundType.MenuClick, 0.6f);
            }
            curY += rH + rGap;

            // 3. Vũ khí (only unlocked in Story Mode)
            WeaponType[] allStoryWeapons = FighterCustomization.GetPlayablePvPWeapons();
            List<WeaponType> unlockedWeapons = new List<WeaponType>();
            for (int i = 0; i < allStoryWeapons.Length; i++)
            {
                if (StoryProgressManager.IsWeaponUnlockedInStory(allStoryWeapons[i]))
                    unlockedWeapons.Add(allStoryWeapons[i]);
            }
            if (unlockedWeapons.Count == 0) unlockedWeapons.Add(WeaponType.Katana);
            int uWIdx = unlockedWeapons.IndexOf(p1SelectedWeapon);
            if (uWIdx < 0) uWIdx = 0;
            bool isEliteW = FighterCustomization.IsEliteUnlockWeapon(p1SelectedWeapon);
            Color wAcc = isEliteW ? new Color(1f, 0.72f, 0.22f) : new Color(1f, 0.86f, 0.42f);
            int wDir = DrawArrowSelectorRow(
                new Rect(rect.x + pad, curY, innerW, rH),
                "Vũ khí", $"Mở {unlockedWeapons.Count}/{allStoryWeapons.Length}",
                isEliteW ? $"★ {GetWeaponShortName(p1SelectedWeapon)}" : GetWeaponShortName(p1SelectedWeapon),
                $"{uWIdx + 1}/{unlockedWeapons.Count}",
                CustomGameIcons.GetWeaponBtnIcon(p1SelectedWeapon), null, wAcc,
                true,
                $"{wData.vietnameseTitle} ({wData.weaponName})",
                BuildWeaponTooltipStats(wData),
                wData.description,
                false);
            if (wDir != 0)
            {
                p1SelectedWeapon = unlockedWeapons[(uWIdx + wDir + unlockedWeapons.Count) % unlockedWeapons.Count];
                ApplyPreviewToFighters(false);
                ProceduralAudio.Play(SoundType.MenuClick, 0.6f);
            }
            curY += rH + rGap;

            // 4. Chiêu 1 (only unlocked in Story Mode)
            SkillId[] allStorySkills = FighterCustomization.GetPlayablePvPSkills();
            List<SkillId> unlockedSkills = new List<SkillId>();
            for (int i = 0; i < allStorySkills.Length; i++)
            {
                if (StoryProgressManager.IsSkillUnlockedInStory(allStorySkills[i]))
                    unlockedSkills.Add(allStorySkills[i]);
            }
            if (unlockedSkills.Count == 0) unlockedSkills.Add(SkillId.ShadowStep);
            int uS1Idx = unlockedSkills.IndexOf(p1SelectedSkill1);
            if (uS1Idx < 0) uS1Idx = 0;
            bool isEliteS1 = FighterCustomization.IsEliteUnlockSkill(p1SelectedSkill1);
            Color s1Acc = isEliteS1 ? new Color(1f, 0.78f, 0.30f) : new Color(0.32f, 0.92f, 1f);
            int s1Dir = DrawArrowSelectorRow(
                new Rect(rect.x + pad, curY, innerW, rH),
                "Chiêu 1", "Phím U",
                isEliteS1 ? $"★ {GetSkillShortName(p1SelectedSkill1)}" : GetSkillShortName(p1SelectedSkill1),
                $"{uS1Idx + 1}/{unlockedSkills.Count}",
                CustomGameIcons.GetSkillBtnIcon(p1SelectedSkill1), null, s1Acc,
                true,
                $"{s1Data.vietnameseTitle}  [Phím U]",
                BuildSkillTooltipStats(s1Data),
                s1Data.description,
                false);
            if (s1Dir != 0)
            {
                p1SelectedSkill1 = unlockedSkills[(uS1Idx + s1Dir + unlockedSkills.Count) % unlockedSkills.Count];
                ApplyPreviewToFighters(false);
                ProceduralAudio.Play(SoundType.MenuClick, 0.6f);
            }
            curY += rH + rGap;

            // 5. Chiêu 2 (only unlocked in Story Mode)
            int uS2Idx = unlockedSkills.IndexOf(p1SelectedSkill2);
            if (uS2Idx < 0) uS2Idx = 0;
            bool isEliteS2 = FighterCustomization.IsEliteUnlockSkill(p1SelectedSkill2);
            Color s2Acc = isEliteS2 ? new Color(1f, 0.78f, 0.30f) : new Color(0.32f, 0.92f, 1f);
            int s2Dir = DrawArrowSelectorRow(
                new Rect(rect.x + pad, curY, innerW, rH),
                "Chiêu 2", "Phím I",
                isEliteS2 ? $"★ {GetSkillShortName(p1SelectedSkill2)}" : GetSkillShortName(p1SelectedSkill2),
                $"{uS2Idx + 1}/{unlockedSkills.Count}",
                CustomGameIcons.GetSkillBtnIcon(p1SelectedSkill2), null, s2Acc,
                true,
                $"{s2Data.vietnameseTitle}  [Phím I]",
                BuildSkillTooltipStats(s2Data),
                s2Data.description,
                false);
            if (s2Dir != 0)
            {
                p1SelectedSkill2 = unlockedSkills[(uS2Idx + s2Dir + unlockedSkills.Count) % unlockedSkills.Count];
                ApplyPreviewToFighters(false);
                ProceduralAudio.Play(SoundType.MenuClick, 0.6f);
            }
            curY += rH + 8f;

            // Active skill summary cards at bottom
            float cardH = Mathf.Clamp((rect.yMax - curY - hintH - 12f) * 0.5f, 32f, 44f);
            DrawActiveSkillMiniCard(new Rect(rect.x + pad, curY, innerW, cardH), "U", p1SelectedSkill1, s1Data, s1Acc, false);
            curY += cardH + 4f;
            DrawActiveSkillMiniCard(new Rect(rect.x + pad, curY, innerW, cardH), "I", p1SelectedSkill2, s2Data, s2Acc, false);

            GUIStyle hintSt = new GUIStyle(GUI.skin.label)
            {
                fontSize = 10,
                fontStyle = FontStyle.Italic,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = new Color(0.68f, 0.82f, 0.95f, 0.85f) }
            };
            GUI.Label(new Rect(rect.x + pad, rect.yMax - hintH - 2f, innerW, hintH),
                "Hover vào Vũ khí / Chiêu thức để xem thông số • Hạ Elite để mở thêm", hintSt);
        }

        // =========================================================================
        // SHARED ARROW SELECTOR ROW, RIGHT COLUMN PREVIEW/STATS & HOVER TOOLTIP
        // =========================================================================
        private int DrawArrowSelectorRow(
            Rect rowRect,
            string labelText,
            string subLabel,
            string valueText,
            string counterText,
            Texture2D iconTex,
            Color? colorSwatch,
            Color accentColor,
            bool hasTooltip,
            string tooltipTitle,
            string tooltipStats,
            string tooltipDesc,
            bool isWideMode)
        {
            float labelW = Mathf.Clamp(rowRect.width * (isWideMode ? 0.19f : 0.21f), 74f, 136f);
            float arrowW = Mathf.Clamp(rowRect.width * (isWideMode ? 0.075f : 0.085f), 26f, 42f);
            float gap = 4f;

            int lblFont = Mathf.Clamp(Mathf.RoundToInt(rowRect.height * 0.25f), 11, 15);
            int subFont = Mathf.Clamp(Mathf.RoundToInt(rowRect.height * 0.17f), 9, 12);
            int valFont = Mathf.Clamp(Mathf.RoundToInt(rowRect.height * 0.25f), 12, 15);
            int arrowFont = Mathf.Clamp(Mathf.RoundToInt(rowRect.height * 0.27f), 12, 17);
            int metaFont = Mathf.Clamp(Mathf.RoundToInt(rowRect.height * 0.18f), 10, 12);

            // Left label (guaranteed single-line auto-fit so 'Ngoại trang' & 'Điều khiển' never clip!)
            Rect lblRect = new Rect(rowRect.x, rowRect.y, labelW, rowRect.height);
            bool hasSub = !string.IsNullOrEmpty(subLabel) && rowRect.height >= 36f;
            GUIStyle lblStyle = new GUIStyle(EditorBoldLabel())
            {
                fontSize = lblFont,
                wordWrap = false,
                alignment = hasSub ? TextAnchor.LowerLeft : TextAnchor.MiddleLeft,
                normal = { textColor = new Color(0.94f, 0.96f, 1f) }
            };
            FitSingleLineFont(lblStyle, labelText, lblRect.width - 2f, 9);
            if (hasSub)
            {
                GUI.Label(new Rect(lblRect.x, lblRect.y, lblRect.width, lblRect.height * 0.56f), labelText, lblStyle);
                GUIStyle subLblStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = subFont,
                    wordWrap = false,
                    alignment = TextAnchor.UpperLeft,
                    normal = { textColor = new Color(accentColor.r, accentColor.g, accentColor.b, 0.85f) }
                };
                FitSingleLineFont(subLblStyle, subLabel, lblRect.width - 2f, 8);
                GUI.Label(new Rect(lblRect.x, lblRect.y + lblRect.height * 0.55f, lblRect.width, lblRect.height * 0.44f), subLabel, subLblStyle);
            }
            else
            {
                GUI.Label(lblRect, labelText, lblStyle);
            }

            // Arrow buttons & central value box
            float ctrlX = lblRect.xMax + gap;
            float ctrlW = rowRect.xMax - ctrlX;
            Rect prevBtnRect = new Rect(ctrlX, rowRect.y + 2f, arrowW, rowRect.height - 4f);
            Rect nextBtnRect = new Rect(rowRect.xMax - arrowW, rowRect.y + 2f, arrowW, rowRect.height - 4f);
            Rect valueBoxRect = new Rect(prevBtnRect.xMax + gap, rowRect.y + 1f, Mathf.Max(40f, ctrlW - arrowW * 2f - gap * 2f), rowRect.height - 2f);

            int resultDir = 0;

            GUIStyle arrowStyle = new GUIStyle(_buttonStyle)
            {
                fontSize = arrowFont,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter
            };

            GUI.backgroundColor = new Color(0.18f, 0.23f, 0.32f, 0.95f);
            if (GUI.Button(prevBtnRect, "<<", arrowStyle))
            {
                resultDir = -1;
            }
            if (GUI.Button(nextBtnRect, ">>", arrowStyle))
            {
                resultDir = 1;
            }
            GUI.backgroundColor = Color.white;
            DrawNeonBorder(prevBtnRect, new Color(accentColor.r, accentColor.g, accentColor.b, 0.35f), 1f);
            DrawNeonBorder(nextBtnRect, new Color(accentColor.r, accentColor.g, accentColor.b, 0.35f), 1f);

            // Detect hover on the central value box
            Vector2 mousePos = Event.current != null ? Event.current.mousePosition : new Vector2(-9999f, -9999f);
            bool isHovered = valueBoxRect.Contains(mousePos);

            // Value box background & border
            GUI.DrawTexture(valueBoxRect, isHovered ? _pauseSnapBgTex : _lolSlotBgTex);
            DrawNeonBorder(valueBoxRect, isHovered ? accentColor : new Color(accentColor.r, accentColor.g, accentColor.b, 0.45f), isHovered ? 2f : 1.2f);

            // Left accent strip inside value box
            GUI.color = accentColor;
            GUI.DrawTexture(new Rect(valueBoxRect.x + 1f, valueBoxRect.y + 1f, 3.5f, valueBoxRect.height - 2f), _whiteTex);
            GUI.color = Color.white;

            float contentX = valueBoxRect.x + 8f;

            if (colorSwatch.HasValue)
            {
                float swSize = Mathf.Clamp(valueBoxRect.height * 0.46f, 15f, 24f);
                Rect swRect = new Rect(contentX, valueBoxRect.y + (valueBoxRect.height - swSize) * 0.5f, swSize, swSize);
                GUI.color = colorSwatch.Value;
                GUI.DrawTexture(swRect, _whiteTex);
                GUI.color = Color.white;
                DrawNeonBorder(swRect, Color.white, 1f);
                contentX = swRect.xMax + 7f;
            }
            else if (iconTex != null)
            {
                float icSize = Mathf.Clamp(valueBoxRect.height * 0.48f, 16f, 26f);
                Rect icRect = new Rect(contentX, valueBoxRect.y + (valueBoxRect.height - icSize) * 0.5f, icSize, icSize);
                GUI.DrawTexture(icRect, iconTex, ScaleMode.ScaleToFit);
                contentX = icRect.xMax + 7f;
            }

            GUIStyle metaStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = metaFont,
                wordWrap = false,
                alignment = TextAnchor.MiddleRight,
                normal = { textColor = isHovered ? accentColor : new Color(0.68f, 0.76f, 0.86f, 0.85f) }
            };
            string metaText = hasTooltip ? $"{counterText} [i]" : counterText;
            // Measure exact pixel width of counter/meta text so zero horizontal space is wasted!
            float metaW = Mathf.Ceil(metaStyle.CalcSize(new GUIContent(metaText)).x) + 4f;
            float availValW = Mathf.Max(36f, valueBoxRect.xMax - metaW - 8f - contentX);

            GUIStyle valStyle = new GUIStyle(EditorBoldLabel())
            {
                fontSize = valFont,
                wordWrap = false,
                alignment = TextAnchor.MiddleLeft,
                normal = { textColor = isHovered ? Color.white : Color.Lerp(accentColor, Color.white, 0.55f) }
            };
            // Dynamically auto-fit font onto ONE crisp line — mathematically eliminates mid-word breaks like 'Katan/a'!
            FitSingleLineFont(valStyle, valueText, availValW, 9);
            GUI.Label(new Rect(contentX, valueBoxRect.y, availValW, valueBoxRect.height), valueText, valStyle);

            GUI.Label(new Rect(valueBoxRect.xMax - metaW - 5f, valueBoxRect.y, metaW, valueBoxRect.height), metaText, metaStyle);

            if (hasTooltip && isHovered)
            {
                RegisterHoverTooltip(valueBoxRect, tooltipTitle, tooltipStats, tooltipDesc, accentColor);
            }

            return resultDir;
        }

        private void DrawRightColumnPreviewAndStats(
            Rect rightRect,
            int playerNum,
            bool isOnlineMode,
            Color pColor,
            string colorName,
            string skinTitle,
            WeaponType curW,
            WeaponData wData,
            SkillId curS1,
            SkillData s1Data,
            SkillId curS2,
            SkillData s2Data)
        {
            float rScale = Mathf.Clamp(rightRect.height / 460f, 1.05f, 1.55f);

            // TOP-RIGHT: Live Character Preview Viewport (40% so bottom stats & skills have generous non-clipped room!)
            float previewZoneH = rightRect.height * 0.40f;
            Rect previewZoneRect = new Rect(rightRect.x, rightRect.y, rightRect.width, previewZoneH);

            float previewTitleH = Mathf.Round(22f * rScale);
            GUIStyle pvTitleStyle = new GUIStyle(EditorBoldLabel())
            {
                fontSize = Mathf.Clamp(Mathf.RoundToInt(14f * rScale), 14, 20),
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = pColor }
            };
            string pvTitleTxt = $"GIAO DIỆN NHÂN VẬT P{playerNum}";
            FitSingleLineFont(pvTitleStyle, pvTitleTxt, previewZoneRect.width - 8f, 12);
            GUI.Label(new Rect(previewZoneRect.x, previewZoneRect.y, previewZoneRect.width, previewTitleH),
                pvTitleTxt, pvTitleStyle);

            float pvCaptionH = Mathf.Round(18f * rScale);
            float maxSquare = Mathf.Min(previewZoneRect.width - 12f, previewZoneRect.height - previewTitleH - pvCaptionH - 8f);
            float pvSize = Mathf.Max(80f, maxSquare);
            Rect pvBox = new Rect(
                previewZoneRect.x + (previewZoneRect.width - pvSize) * 0.5f,
                previewZoneRect.y + previewTitleH + 3f,
                pvSize,
                pvSize);

            GUI.DrawTexture(new Rect(pvBox.x - 2f, pvBox.y - 2f, pvBox.width + 4f, pvBox.height + 4f), _darkTex);
            RenderTexture rt = (playerNum == 1) ? _p1PreviewRT : _p2PreviewRT;
            if (rt != null && rt.IsCreated())
                GUI.DrawTexture(pvBox, rt, ScaleMode.ScaleToFit);
            else
                GUI.DrawTexture(pvBox, _lolHudBgTex);
            DrawNeonBorder(pvBox, pColor, 1.8f);

            GUIStyle pvCapStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = Mathf.Clamp(Mathf.RoundToInt(13f * rScale), 13, 18),
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = new Color(0.88f, 0.93f, 0.98f) }
            };
            string pvCapTxt = $"{skinTitle}  •  {colorName}";
            FitSingleLineFont(pvCapStyle, pvCapTxt, previewZoneRect.width - 8f, 11);
            GUI.Label(new Rect(previewZoneRect.x, pvBox.yMax + 2f, previewZoneRect.width, pvCaptionH),
                pvCapTxt, pvCapStyle);

            // Horizontal divider
            float divY = previewZoneRect.yMax + 4f;
            GUI.color = new Color(pColor.r, pColor.g, pColor.b, 0.42f);
            GUI.DrawTexture(new Rect(rightRect.x, divY, rightRect.width, 1.5f), _whiteTex);
            GUI.color = Color.white;

            // BOTTOM-RIGHT: Stats & Active Skills (fills remaining 56% evenly to align bottom with left column)
            float statsTopY = divY + 8f;
            Rect statsRect = new Rect(rightRect.x, statsTopY, rightRect.width, Mathf.Max(100f, rightRect.yMax - statsTopY));
            float curY = statsRect.y;

            float secH = Mathf.Round(22f * rScale);
            GUIStyle secStyle = new GUIStyle(EditorBoldLabel())
            {
                fontSize = Mathf.Clamp(Mathf.RoundToInt(14f * rScale), 14, 19),
                alignment = TextAnchor.MiddleLeft,
                normal = { textColor = new Color(1f, 0.88f, 0.36f) }
            };
            GUI.Label(new Rect(statsRect.x, curY, statsRect.width, secH), "CHỈ SỐ NHÂN VẬT", secStyle);
            curY += secH + 4f;

            FighterController f = (playerNum == 1) ? p1 : p2;
            int maxHp = f != null ? f.maxHealth : 1000;
            float maxMana = f != null ? f.maxMana : 100f;
            float maxStam = f != null ? f.maxStamina : 100f;
            float moveSpd = f != null ? f.moveSpeed : 8.5f;

            float pillGap = 6f;
            float pillW = (statsRect.width - pillGap * 2f) / 3f;
            float pillH = Mathf.Clamp(statsRect.height * 0.12f, 26f, 44f);
            DrawCompactStatPill(new Rect(statsRect.x, curY, pillW, pillH), "HP", maxHp.ToString(), new Color(0.28f, 0.95f, 0.56f));
            DrawCompactStatPill(new Rect(statsRect.x + pillW + pillGap, curY, pillW, pillH), "MP", $"{maxMana:0}", new Color(0.32f, 0.72f, 1f));
            DrawCompactStatPill(new Rect(statsRect.x + (pillW + pillGap) * 2f, curY, pillW, pillH), "TL", $"{maxStam:0}", new Color(1f, 0.80f, 0.25f));
            curY += pillH + 7f;

            // Weapon stats box (generous height with safe 2-line wrap so speed/range NEVER clip at bottom!)
            float weapBoxH = Mathf.Clamp(statsRect.height * 0.25f, 64f, 94f);
            Rect weapBox = new Rect(statsRect.x, curY, statsRect.width, weapBoxH);
            GUI.DrawTexture(weapBox, _darkTex);
            DrawNeonBorder(weapBox, new Color(1f, 0.84f, 0.34f, 0.45f), 1.2f);

            GUIStyle weapLine1 = new GUIStyle(EditorBoldLabel())
            {
                fontSize = Mathf.Clamp(Mathf.RoundToInt(11.5f * rScale), 11, 15),
                wordWrap = false,
                alignment = TextAnchor.MiddleLeft,
                normal = { textColor = new Color(1f, 0.88f, 0.45f) }
            };
            GUIStyle weapLine2 = new GUIStyle(GUI.skin.label)
            {
                fontSize = Mathf.Clamp(Mathf.RoundToInt(10.5f * rScale), 10, 13),
                wordWrap = true,
                alignment = TextAnchor.UpperLeft,
                normal = { textColor = new Color(0.86f, 0.92f, 0.98f) }
            };
            string comboStr = FormatComboDamage(wData.comboDamage);
            string wLine1Str = $"Vũ khí: {GetWeaponShortName(curW)}   •   Tốc chạy: {moveSpd:0.#}";
            string wLine2Str = $"Combo: {comboStr} | Nặng: {wData.heavyDamage} | Tầm: {wData.attackRange:0.#}m | Tốc: {wData.attackSpeed:0.##}s";
            float line1H = Mathf.Round(weapBox.height * 0.36f);
            float line2H = Mathf.Max(24f, weapBox.height - line1H - 8f);
            float wInnerW = Mathf.Max(40f, weapBox.width - 18f);
            FitSingleLineFont(weapLine1, wLine1Str, wInnerW, 9);
            FitWrappedFont(weapLine2, wLine2Str, wInnerW, line2H, 8);
            GUI.Label(new Rect(weapBox.x + 9f, weapBox.y + 4f, wInnerW, line1H), wLine1Str, weapLine1);
            GUI.Label(new Rect(weapBox.x + 9f, weapBox.y + 4f + line1H, wInnerW, line2H), wLine2Str, weapLine2);
            curY += weapBoxH + 8f;

            // Active Skills Header
            GUIStyle skillSecStyle = new GUIStyle(EditorBoldLabel())
            {
                fontSize = Mathf.Clamp(Mathf.RoundToInt(12f * rScale), 12, 16),
                alignment = TextAnchor.MiddleLeft,
                normal = { textColor = new Color(0.35f, 0.94f, 1f) }
            };
            GUI.Label(new Rect(statsRect.x, curY, statsRect.width, secH), "CHIÊU THỨC HIỆN TẠI", skillSecStyle);
            curY += secH + 4f;

            float netReserve = isOnlineMode ? Mathf.Round(34f * rScale) : 0f;
            float skillsAvailH = Mathf.Max(74f, statsRect.yMax - curY - netReserve);
            float skillCardGap = Mathf.Clamp(skillsAvailH * 0.08f, 6f, 12f);
            float skillCardH = Mathf.Max(36f, (skillsAvailH - skillCardGap) * 0.5f);

            string s1Key = playerNum == 1 ? "U" : "H";
            string s2Key = playerNum == 1 ? "I" : "Y";

            DrawActiveSkillMiniCard(
                new Rect(statsRect.x, curY, statsRect.width, skillCardH),
                s1Key, curS1, s1Data, new Color(0.32f, 0.92f, 1f), isOnlineMode);
            curY += skillCardH + skillCardGap;

            DrawActiveSkillMiniCard(
                new Rect(statsRect.x, curY, statsRect.width, skillCardH),
                s2Key, curS2, s2Data, new Color(0.65f, 0.68f, 1f), isOnlineMode);

            if (isOnlineMode)
            {
                var net = ShadowNetworkManager.Instance;
                string netStatus = "Chưa kết nối (Chờ tạo phòng hoặc vào phòng)";
                Color netStatusCol = new Color(1f, 0.86f, 0.32f);
                if (net != null && net.IsNetworkActive)
                {
                    if (net.CurrentRole == NetworkPlayRole.Host)
                    {
                        netStatus = net.ConnectedClientsCount > 1 ? "HOST P1 — Đối thủ đã vào phòng!" : "HOST P1 — Đang chờ P2 kết nối";
                        netStatusCol = Color.cyan;
                    }
                    else if (net.CurrentRole == NetworkPlayRole.Client)
                    {
                        netStatus = $"CLIENT P2 — Đã kết nối {net.networkAddress} ({net.RoundTripTime:F0}ms)";
                        netStatusCol = new Color(0.4f, 1f, 0.5f);
                    }
                    else if (net.CurrentRole == NetworkPlayRole.DedicatedServer)
                    {
                        netStatus = $"SERVER — Đang chạy ({net.ConnectedClientsCount} người)";
                        netStatusCol = new Color(1f, 0.85f, 0.3f);
                    }
                }

                float netH = Mathf.Round(28f * rScale);
                Rect netBoxRect = new Rect(statsRect.x, statsRect.yMax - netH, statsRect.width, netH);
                GUI.DrawTexture(netBoxRect, _netBarBgTex);
                DrawNeonBorder(netBoxRect, new Color(netStatusCol.r, netStatusCol.g, netStatusCol.b, 0.72f), 1.2f);
                GUIStyle netStatusStyle = new GUIStyle(EditorBoldLabel())
                {
                    fontSize = Mathf.Clamp(Mathf.RoundToInt(11f * rScale), 11, 14),
                    alignment = TextAnchor.MiddleCenter,
                    normal = { textColor = netStatusCol }
                };
                GUI.Label(netBoxRect, $"TRẠNG THÁI: {netStatus}", netStatusStyle);
            }
        }

        private void DrawCompactStatPill(Rect rect, string label, string val, Color accent)
        {
            GUI.DrawTexture(rect, _darkTex);
            DrawNeonBorder(rect, new Color(accent.r, accent.g, accent.b, 0.5f), 1f);
            GUIStyle pillStyle = new GUIStyle(EditorBoldLabel())
            {
                fontSize = Mathf.Clamp(Mathf.RoundToInt(rect.height * 0.42f), 11, 16),
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = accent }
            };
            GUI.Label(rect, $"{label}: {val}", pillStyle);
        }

        private void DrawActiveSkillMiniCard(Rect rect, string keyLabel, SkillId skillId, SkillData data, Color accent, bool isWideMode)
        {
            Vector2 mousePos = Event.current != null ? Event.current.mousePosition : new Vector2(-9999f, -9999f);
            bool hovered = rect.Contains(mousePos);

            GUI.DrawTexture(rect, hovered ? _pauseSnapBgTex : _darkTex);
            DrawNeonBorder(rect, hovered ? accent : new Color(accent.r, accent.g, accent.b, 0.42f), hovered ? 1.8f : 1f);

            float icSize = Mathf.Clamp(rect.height * 0.68f, 22f, 46f);
            Rect icRect = new Rect(rect.x + 8f, rect.y + (rect.height - icSize) * 0.5f, icSize, icSize);
            Texture2D icon = CustomGameIcons.GetSkillIcon(skillId);
            if (icon != null)
            {
                GUI.DrawTexture(icRect, icon, ScaleMode.ScaleToFit);
            }

            float txtX = icRect.xMax + 10f;
            float txtW = rect.xMax - txtX - 8f;

            GUIStyle titleSt = new GUIStyle(EditorBoldLabel())
            {
                fontSize = Mathf.Clamp(Mathf.RoundToInt(rect.height * 0.27f), 11, 16),
                wordWrap = false,
                alignment = TextAnchor.LowerLeft,
                normal = { textColor = Color.Lerp(accent, Color.white, 0.45f) }
            };
            GUIStyle statSt = new GUIStyle(GUI.skin.label)
            {
                fontSize = Mathf.Clamp(Mathf.RoundToInt(rect.height * 0.22f), 10, 13),
                wordWrap = false,
                alignment = TextAnchor.UpperLeft,
                normal = { textColor = new Color(0.84f, 0.90f, 0.96f) }
            };

            string skillTitleStr = $"[{keyLabel}] {GetSkillShortName(skillId)}";
            string skillStatStr = $"DMG: {data.damage}  |  MP: {data.manaCost}  |  Hồi: {data.cooldown:0.#}s";
            FitSingleLineFont(titleSt, skillTitleStr, Mathf.Max(40f, txtW), 9);
            FitSingleLineFont(statSt, skillStatStr, Mathf.Max(40f, txtW), 9);
            GUI.Label(new Rect(txtX, rect.y + 2f, txtW, rect.height * 0.48f), skillTitleStr, titleSt);
            GUI.Label(new Rect(txtX, rect.y + rect.height * 0.50f, txtW, rect.height * 0.46f), skillStatStr, statSt);

            if (hovered)
            {
                RegisterHoverTooltip(rect, $"{data.vietnameseTitle}  [Phím {keyLabel}]", BuildSkillTooltipStats(data), data.description, accent);
            }
        }

        private void RegisterHoverTooltip(Rect anchorRect, string title, string stats, string desc, Color accent)
        {
            _hoverTooltipActive = true;
            _hoverTooltipAnchorRect = anchorRect;
            _hoverTooltipTitle = title;
            _hoverTooltipStats = stats;
            _hoverTooltipDesc = desc;
            _hoverTooltipAccent = accent;
        }

        private void DrawHoverTooltipOverlay()
        {
            if (!_hoverTooltipActive) return;

            float tipW = Mathf.Clamp(Screen.width * 0.30f, 290f, 430f);
            float pad = 12f;
            float innerW = tipW - pad * 2f;

            GUIStyle titleStyle = new GUIStyle(EditorBoldLabel())
            {
                fontSize = 17,
                wordWrap = true,
                normal = { textColor = _hoverTooltipAccent }
            };
            GUIStyle statsStyle = new GUIStyle(EditorBoldLabel())
            {
                fontSize = 14,
                wordWrap = true,
                normal = { textColor = new Color(1f, 0.90f, 0.45f) }
            };
            GUIStyle descStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 15,
                wordWrap = true,
                normal = { textColor = new Color(0.94f, 0.96f, 1.00f) }
            };

            float titleH = titleStyle.CalcHeight(new GUIContent(_hoverTooltipTitle), innerW);
            float statsH = string.IsNullOrEmpty(_hoverTooltipStats) ? 0f : statsStyle.CalcHeight(new GUIContent(_hoverTooltipStats), innerW);
            float descH = string.IsNullOrEmpty(_hoverTooltipDesc) ? 0f : descStyle.CalcHeight(new GUIContent(_hoverTooltipDesc), innerW);

            float tipH = pad + titleH + (statsH > 0f ? 4f + statsH : 0f) + 8f + (descH > 0f ? descH : 0f) + pad;

            float arrowH = 9f;
            float tipX = Mathf.Clamp(_hoverTooltipAnchorRect.center.x - tipW * 0.5f, 10f, Screen.width - tipW - 10f);
            bool placeBelow = (_hoverTooltipAnchorRect.yMax + arrowH + tipH + 10f <= Screen.height);
            float tipY = placeBelow
                ? (_hoverTooltipAnchorRect.yMax + arrowH)
                : Mathf.Max(10f, _hoverTooltipAnchorRect.y - arrowH - tipH);

            Rect tipRect = new Rect(tipX, tipY, tipW, tipH);

            // Drop shadow
            GUI.color = new Color(0f, 0f, 0f, 0.65f);
            GUI.DrawTexture(new Rect(tipRect.x + 4f, tipRect.y + 4f, tipRect.width, tipRect.height), _whiteTex);
            GUI.color = Color.white;

            // Main tooltip background & border
            GUI.DrawTexture(tipRect, _guideBgTex);
            DrawNeonBorder(tipRect, _hoverTooltipAccent, 2f);

            // Speech-bubble pointer arrow pointing to hovered box
            float ptrCenterX = Mathf.Clamp(_hoverTooltipAnchorRect.center.x, tipRect.x + 18f, tipRect.xMax - 18f);
            int steps = 7;
            for (int i = 0; i < steps; i++)
            {
                float halfW = (i + 1) * 1.4f;
                float sliceY = placeBelow ? (tipRect.y - (steps - i)) : (tipRect.yMax + (steps - 1 - i));
                GUI.color = _hoverTooltipAccent;
                GUI.DrawTexture(new Rect(ptrCenterX - halfW - 1.5f, sliceY, (halfW + 1.5f) * 2f, 1.5f), _whiteTex);
                GUI.color = new Color(0.04f, 0.05f, 0.08f, 0.98f);
                if (i > 0)
                {
                    GUI.DrawTexture(new Rect(ptrCenterX - halfW + 0.5f, sliceY, Mathf.Max(1f, (halfW - 0.5f) * 2f), 1.5f), _whiteTex);
                }
            }
            GUI.color = Color.white;

            float y = tipRect.y + pad;
            GUI.Label(new Rect(tipRect.x + pad, y, innerW, titleH + 2f), _hoverTooltipTitle, titleStyle);
            y += titleH + 4f;

            if (statsH > 0f)
            {
                GUI.Label(new Rect(tipRect.x + pad, y, innerW, statsH + 2f), _hoverTooltipStats, statsStyle);
                y += statsH + 4f;
            }

            GUI.color = new Color(_hoverTooltipAccent.r, _hoverTooltipAccent.g, _hoverTooltipAccent.b, 0.35f);
            GUI.DrawTexture(new Rect(tipRect.x + pad, y, innerW, 1f), _whiteTex);
            GUI.color = Color.white;
            y += 5f;

            if (descH > 0f)
            {
                GUI.Label(new Rect(tipRect.x + pad, y, innerW, descH + 2f), _hoverTooltipDesc, descStyle);
            }
        }

        private int CycleColorIndex(int currentIdx, int dir, int forbiddenIdx)
        {
            int count = FighterCustomization.ColorPalette.Length;
            if (count <= 0) return 0;
            int next = ((currentIdx + dir) % count + count) % count;
            if (forbiddenIdx >= 0 && next == forbiddenIdx)
            {
                next = ((next + dir) % count + count) % count;
            }
            return next;
        }

        private string FormatComboDamage(int[] comboDamage)
        {
            if (comboDamage == null || comboDamage.Length == 0) return "-";
            return string.Join("/", comboDamage);
        }

        private string BuildWeaponTooltipStats(WeaponData w)
        {
            string comboStr = FormatComboDamage(w.comboDamage);
            return $"Combo ({w.comboHits} hit): {comboStr}  |  Đòn nặng: {w.heavyDamage}\n" +
                   $"Tầm đánh: {w.attackRange:0.#}m  |  Tốc đánh: {w.attackSpeed:0.##}s  |  Thể lực: {w.normalStaminaCost:0}/{w.heavyStaminaCost:0}  |  +{w.manaGainOnHit} MP";
        }

        private string BuildSkillTooltipStats(SkillData s)
        {
            return $"Sát thương: {s.damage}  |  Mana: {s.manaCost}  |  Hồi chiêu: {s.cooldown:0.#}s  |  Tung chiêu: {s.castTime:0.##}s";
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
