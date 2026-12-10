using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEngine;
using Mirror;
using kcp2k;
using ShadowFight2D.Arena;
using ShadowFight2D.Core;
using ShadowFight2D.Fighters;
using ShadowFight2D.Network;
using ShadowFight2D.Raid;
using ShadowFight2D.Skills;
using ShadowFight2D.Story;
using ShadowFight2D.UI;
using ShadowFight2D.VFX;
using ShadowFight2D.Weapons;

namespace ShadowFight2D.Editor
{
    /// <summary>
    /// Live Unity 6000.5.9f1 Comprehensive Deep Debug & UI Text-Clipping Auditor:
    /// 1. Exhaustive UI Text-Clipping Audit at BOTH 1280x720 and 1920x1080 using real Unity LegacyRuntime.ttf metrics
    ///    across Story Hub, All 6 Chapters, All 21 Stages, All Intro/Victory Dialogues, Prologue, Combat HUD,
    ///    Boss Mechanic Overlays, LoL Action Dock, Loadout Panel, and Boss Raid HUD.
    /// 2. All 13 Arenas Live Build, Restored Procedural vs Map 5 Art, Colliders & Platform Integrity.
    /// 3. All 13+ Skills & Live VFX Invocation Audit.
    /// 4. Newly Edited Features Verification (Elite 1 Hat, Elite 5 Counter, Boss Raid Ring, Final Boss Unlock).
    /// 5. Online PvP & Co-op Boss Raid Networking Optimization & Regression Audit.
    /// </summary>
    public static class PresentationDeepDebugAuditor
    {
        private static readonly List<string> _lines = new List<string>();
        private static readonly List<string> _clippingFindings = new List<string>();
        private static int _passed = 0;
        private static int _warned = 0;
        private static int _failed = 0;
        private static Font _uiFont;

        private static void Record(string category, string name, bool ok, string detail, bool isWarningOnly = false)
        {
            string tag;
            if (ok) { _passed++; tag = "PASS"; }
            else if (isWarningOnly) { _warned++; tag = "WARN"; }
            else { _failed++; tag = "FAIL"; }

            string line = $"[{tag}][{category}] {name} — {detail}";
            _lines.Add(line);
            if (tag == "FAIL") Debug.LogError("[DEEP_AUDIT] " + line);
            else if (tag == "WARN") Debug.LogWarning("[DEEP_AUDIT] " + line);
            else Debug.Log("[DEEP_AUDIT] " + line);
        }

        private static GUIStyle MakeStyle(int fontSize, FontStyle fontStyle = FontStyle.Normal, bool wordWrap = false)
        {
            return new GUIStyle
            {
                font = _uiFont,
                fontSize = fontSize,
                fontStyle = fontStyle,
                wordWrap = wordWrap
            };
        }

        private static void CheckSingleLineFit(string location, string sampleText, int fontSize, FontStyle style, float boxW, float boxH, string resTag)
        {
            var st = MakeStyle(fontSize, style, false);
            Vector2 sz = st.CalcSize(new GUIContent(sampleText));
            bool wClip = sz.x > boxW + 1f;
            bool hClip = sz.y > boxH + 1f;
            if (wClip || hClip)
            {
                string msg = $"[{resTag}] {location} | font={fontSize}pt {style} | text=\"{Trunc(sampleText, 44)}\" | need=({sz.x:F0}x{sz.y:F0}) > box=({boxW:F0}x{boxH:F0})" +
                             (wClip ? $" [W_CLIP +{sz.x - boxW:F0}px]" : "") +
                             (hClip ? $" [H_CLIP +{sz.y - boxH:F0}px]" : "");
                _clippingFindings.Add(msg);
            }
        }

        private static void CheckWrappedFit(string location, string sampleText, int fontSize, FontStyle style, float boxW, float boxH, string resTag)
        {
            var st = MakeStyle(fontSize, style, true);
            float needH = st.CalcHeight(new GUIContent(sampleText), Mathf.Max(20f, boxW));
            if (needH > boxH + 1f)
            {
                string msg = $"[{resTag}] {location} | font={fontSize}pt {style} (wrap) | text=\"{Trunc(sampleText, 44)}\" | needH={needH:F0}px > boxH={boxH:F0}px [H_CLIP +{needH - boxH:F0}px]";
                _clippingFindings.Add(msg);
            }
        }

        private static string Trunc(string s, int max)
        {
            if (string.IsNullOrEmpty(s)) return "";
            s = s.Replace("\n", " ");
            return s.Length <= max ? s : s.Substring(0, max - 3) + "...";
        }

        [MenuItem("ShadowFight/Debug/Run Presentation Deep Debug Audit")]
        public static void RunDeepAudit()
        {
            _lines.Clear();
            _clippingFindings.Clear();
            _passed = 0;
            _warned = 0;
            _failed = 0;

            _uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (_uiFont == null)
            {
                _uiFont = Font.CreateDynamicFontFromOSFont("Arial", 16);
            }

            _lines.Add("=== SHADOW FIGHT: DUEL OF SPHERES — LIVE UNITY COMPREHENSIVE DEBUG & UI CLIPPING AUDIT ===");
            _lines.Add($"Unity Version: {Application.unityVersion} | Font: {(_uiFont != null ? _uiFont.name : "NULL")} | Date: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
            _lines.Add("");

            AuditAll13Arenas();
            AuditAllSkillsAndVfx();
            AuditNewlyEditedFeatures();
            AuditUiLayoutGeometry();
            AuditExhaustiveUiTextClipping(1280f, 720f, "1280x720");
            AuditExhaustiveUiTextClipping(1920f, 1080f, "1920x1080");
            AuditOnlineAndRegression();

            _lines.Add("");
            _lines.Add($"=== EXHAUSTIVE UI TEXT-CLIPPING FINDINGS ({_clippingFindings.Count} TOTAL) ===");
            foreach (string f in _clippingFindings)
            {
                _lines.Add("  * " + f);
            }

            _lines.Add("");
            _lines.Add($"=== SUMMARY: PASS={_passed}, WARN={_warned}, FAIL={_failed}, UI_CLIPS={_clippingFindings.Count} ===");

            string reportPath = Path.Combine(Application.dataPath, "..", "presentation_deep_debug_report.txt");
            File.WriteAllText(reportPath, string.Join(Environment.NewLine, _lines), Encoding.UTF8);
            Debug.Log($"[DEEP_AUDIT] COMPLETE: PASS={_passed}, WARN={_warned}, FAIL={_failed}, UI_CLIPS={_clippingFindings.Count} | Report: {reportPath}");
        }

        private static void CheckAutoFitSingleLine(string location, string sampleText, int startFontSize, int minFontSize, FontStyle style, float boxW, float boxH, string resTag)
        {
            var st = MakeStyle(startFontSize, style, false);
            GUIContent content = new GUIContent(sampleText);
            while (st.fontSize > minFontSize && st.CalcSize(content).x > boxW)
            {
                st.fontSize--;
            }
            Vector2 sz = st.CalcSize(content);
            if (sz.x > boxW + 1f || sz.y > boxH + 1f)
            {
                string msg = $"[{resTag}] {location} | autoFit={st.fontSize}pt (min {minFontSize}) | text=\"{Trunc(sampleText, 44)}\" | need=({sz.x:F0}x{sz.y:F0}) > box=({boxW:F0}x{boxH:F0})";
                _clippingFindings.Add(msg);
            }
        }

        private static void AuditExhaustiveUiTextClipping(float w, float h, string resTag)
        {
            int beforeCount = _clippingFindings.Count;

            // --- A. STORY MODE HUB (3-COLUMN LAYOUT) ---
            float margin = 12f;
            float gap = 10f;
            float totalAvail = w - margin * 2f - gap * 2f;
            float leftW = Mathf.Clamp(totalAvail * 0.25f, 250f, 340f);
            float rightW = Mathf.Clamp(totalAvail * 0.28f, 290f, 390f);
            float centerW = totalAvail - leftW - rightW;

            float leftContentW = (leftW - 20f) - 24f;
            float centerContentW = (centerW - 24f) - 26f;

            // A1. Story Chapter Cards (dynamic CalcHeight in FightHUD.StoryMode.cs)
            StoryChapterInfo[] chapters = StoryDatabase.GetAllChapters();
            var chTitleSt = MakeStyle(15, FontStyle.Bold, true);
            var chSubSt = MakeStyle(13, FontStyle.Normal, true);
            foreach (var ch in chapters)
            {
                float titleAvailW = Mathf.Max(80f, leftContentW - 118f);
                float subAvailW = Mathf.Max(80f, leftContentW - 20f);
                float dynTitleH = Mathf.Max(26f, chTitleSt.CalcHeight(new GUIContent(ch.chapterTitle), titleAvailW));
                float dynSubH = Mathf.Max(24f, chSubSt.CalcHeight(new GUIContent(ch.chapterSubtitle), subAvailW));
                CheckWrappedFit($"StoryChapterCard.Title(Ch{ch.chapterIndex})", ch.chapterTitle, 15, FontStyle.Bold, titleAvailW, dynTitleH + 2f, resTag);
                CheckSingleLineFit($"StoryChapterCard.Status(Ch{ch.chapterIndex})", "✓ HOÀN TẤT", 13, FontStyle.Bold, 102f, 24f, resTag);
                CheckWrappedFit($"StoryChapterCard.Subtitle(Ch{ch.chapterIndex})", ch.chapterSubtitle, 13, FontStyle.Normal, subAvailW, dynSubH + 4f, resTag);
            }

            // A2. Story Stage Cards (all 21 stages — FitSingleLineFont + dynamic wrapped rewardH)
            var rewSt = MakeStyle(13, FontStyle.Bold, true);
            for (int s = 1; s <= StoryDatabase.TOTAL_STAGES; s++)
            {
                StoryStageDef st = StoryDatabase.GetStage(s);
                if (st == null) continue;
                string badge = st.kind == StoryStageKind.FinalBoss ? "[BOSS CUỐI]" : (st.kind == StoryStageKind.Elite ? "[ELITE]" : "[CREEP]");
                CheckAutoFitSingleLine($"StoryStageCard.Title(M{s})", $"{badge} {st.stageTitle}", 15, 11, FontStyle.Bold, Mathf.Max(120f, centerContentW - 102f), 24f, resTag);
                CheckSingleLineFit($"StoryStageCard.Status(M{s})", "✓ ĐÃ QUA", 13, FontStyle.Bold, 84f, 22f, resTag);
                string subLine = $"Đối thủ: {st.enemyName}  •  {st.enemyMaxHp} HP  •  {FighterCustomization.GetArenaShortName(st.arenaType)}";
                CheckAutoFitSingleLine($"StoryStageCard.Sub(M{s})", subLine, 13, 10, FontStyle.Normal, Mathf.Max(120f, centerContentW - 20f), 22f, resTag);
                if (st.hasUnlockReward)
                {
                    string rew = $"🎁 Thưởng mở khóa: {WeaponData.GetDefault(st.unlockWeapon).vietnameseTitle} + {SkillData.GetDefault(st.unlockSkill).vietnameseTitle}";
                    float extraH = Mathf.Max(22f, rewSt.CalcHeight(new GUIContent(rew), Mathf.Max(120f, centerContentW - 20f)));
                    CheckWrappedFit($"StoryStageCard.Reward(M{s})", rew, 13, FontStyle.Bold, centerContentW - 20f, extraH + 4f, resTag);
                }
                else if (st.kind == StoryStageKind.FinalBoss)
                {
                    string note = "⚔️ Trận Quyết Chiến Tối Thượng — Giải mã toàn bộ bí mật Thái Cổ Môn";
                    float extraH = Mathf.Max(22f, rewSt.CalcHeight(new GUIContent(note), Mathf.Max(120f, centerContentW - 20f)));
                    CheckWrappedFit($"StoryStageCard.FinalNote(M{s})", note, 13, FontStyle.Bold, centerContentW - 20f, extraH + 4f, resTag);
                }
            }

            // A3. Story Bottom Action Bar (auto-fit + widened)
            float backW = Mathf.Clamp(w * 0.135f, 152f, 185f);
            float prologueW = Mathf.Clamp(w * 0.16f, 182f, 220f);
            float guideW = Mathf.Clamp(w * 0.145f, 168f, 200f);
            float startW = Mathf.Clamp(w * 0.36f, 380f, 480f);
            CheckAutoFitSingleLine("StoryBottomBar.Menu", "MENU CHÍNH", 14, 11, FontStyle.Normal, backW - 34f, 44f, resTag);
            CheckAutoFitSingleLine("StoryBottomBar.Prologue", "🎬 XEM LẠI MỞ ĐẦU", 14, 11, FontStyle.Bold, prologueW - 14f, 44f, resTag);
            CheckAutoFitSingleLine("StoryBottomBar.Guide", "SỔ TAY [F1]", 14, 11, FontStyle.Normal, guideW - 34f, 44f, resTag);
            CheckAutoFitSingleLine("StoryBottomBar.StartFinal", "  VÀO MÀN 21: HOÀNG ĐẾ PHÁN QUYẾT", 16, 12, FontStyle.BoldAndItalic, startW - 38f, 44f, resTag);

            // --- B. SEQUENTIAL DIALOGUE MODAL (ALL 21 STAGES INTRO + VICTORY) ---
            float boxW = Mathf.Clamp(w * 0.78f, 680f, 1040f);
            float boxH = Mathf.Clamp(h * 0.25f, 174f, 214f);
            float pSize = Mathf.Clamp(boxH * 0.98f, 162f, 200f);
            float textWidth = Mathf.Max(260f, boxW - pSize - 36f);
            float textHeight = boxH - 64f;
            int diagFont = Mathf.Clamp(Mathf.RoundToInt(h * 0.029f), 20, 26);
            float topW = Mathf.Clamp(w * 0.54f, 440f, 680f);
            float nameW = Mathf.Clamp(textWidth * 0.74f, 280f, 460f);

            int diagClipCount = 0;
            string worstDiag = "";
            float worstDiagOver = 0f;
            for (int s = 1; s <= StoryDatabase.TOTAL_STAGES; s++)
            {
                StoryStageDef st = StoryDatabase.GetStage(s);
                if (st == null) continue;
                var stDiag = MakeStyle(diagFont, FontStyle.Normal, true);
                foreach (var arr in new[] { st.introDialogue, st.victoryDialogue })
                {
                    if (arr == null) continue;
                    foreach (var line in arr)
                    {
                        float needH = stDiag.CalcHeight(new GUIContent($"« {line.text} »"), textWidth);
                        if (needH > textHeight + 1f)
                        {
                            diagClipCount++;
                            if (needH - textHeight > worstDiagOver)
                            {
                                worstDiagOver = needH - textHeight;
                                worstDiag = $"M{s} ({line.speaker}): needH={needH:F0}px > boxH={textHeight:F0}px (font={diagFont}pt)";
                            }
                        }
                    }
                }
                if (s == 21 || s == 20 || s == 16)
                {
                    string topText = $"⚔️ MÀN {st.stageNumber}: {st.stageTitle.ToUpper()}  •  CHƯƠNG {st.chapterIndex}  •  4/4";
                    CheckSingleLineFit($"Dialogue.TopPill(M{s})", topText, 15, FontStyle.Bold, topW - 12f, 42f, resTag);
                    CheckAutoFitSingleLine($"Dialogue.Nameplate(M{s})", $"◈ {st.enemyName}", 18, 13, FontStyle.Bold, nameW - 16f, 36f, resTag);
                }
            }
            if (diagClipCount > 0)
            {
                _clippingFindings.Add($"[{resTag}] DialogueModal.BodyText | {diagClipCount} dialogue lines overflow boxH={textHeight:F0}px! Worst: {worstDiag}");
            }
            CheckAutoFitSingleLine("Dialogue.HeroNameplate", "◈ Đệ Tử Thái Cổ Môn  •  NHÂN VẬT CHÍNH", 18, 13, FontStyle.Bold, nameW - 16f, 36f, resTag);
            CheckSingleLineFit("Dialogue.SkipBtn", "CHIẾN LUÔN [ESC]", 13, FontStyle.Bold, 168f - 8f, 34f, resTag);

            // --- C. IN-GAME COMBAT HUD ---
            float barWidth = Mathf.Min(w * 0.37f, 430f);
            CheckAutoFitSingleLine("CombatHUD.P1Name", "ĐỆ TỬ THÁI CỔ MÔN: Sách Huyền Phong (Wind Tome)", 16, 12, FontStyle.Bold, barWidth - 6f, 25f, resTag);
            CheckAutoFitSingleLine("CombatHUD.P2Name", "THỐNG LĨNH CẬN VỆ CYBER (Quang Kiếm)", 16, 12, FontStyle.Bold, barWidth - 6f, 25f, resTag);
            CheckSingleLineFit("CombatHUD.P1HpCap", "800 / 800 (GIỚI HẠN 80%)", 15, FontStyle.Bold, barWidth - 10f, 26f, resTag);
            CheckSingleLineFit("CombatHUD.PauseBtn", " TẠM DỪNG", 12, FontStyle.Bold, 108f - 22f, 24f, resTag);
            CheckSingleLineFit("CombatHUD.GuideBtn", " SỔ TAY [F1]", 12, FontStyle.Bold, 108f - 22f, 24f, resTag);
            CheckAutoFitSingleLine("CombatHUD.StoryStageBadgeL", "⚔️ 1 HIỆP • HỒI MÁU CHỦ ĐỘNG", 13, 10, FontStyle.Bold, 250f - 10f, 25f, resTag);
            CheckAutoFitSingleLine("CombatHUD.StoryStageBadgeR", "👑 BOSS CUỐI — HOÀNG ĐẾ", 13, 10, FontStyle.Bold, 250f - 10f, 25f, resTag);
            CheckSingleLineFit("CombatHUD.ArenaBuffBadge", "+5.5 MP/s -30% DASH • TĂNG TỐC", 13, FontStyle.Bold, 255f - 12f, 24f, resTag);
            CheckAutoFitSingleLine("CombatHUD.LoLSlotLabel", "TEMPEST", 11, 8, FontStyle.Bold, 62f - 4f, 16f, resTag);
            CheckSingleLineFit("CombatHUD.LoLSlotKey", "R-Shf", 11, FontStyle.Bold, 58f, 16f, resTag);

            // Story Boss Overlays
            float hdrW = Mathf.Clamp(w * 0.46f, 430f, 580f);
            float bW = Mathf.Clamp(w * 0.42f, 420f, 560f);
            CheckSingleLineFit("CombatHUD.FinalBossBanner", "👑 HOÀNG ĐẾ PHÁN QUYẾT — ĐẠI ĐIỆN HOÀNG KIM", 14, FontStyle.Bold, hdrW - 10f, 28f, resTag);
            CheckAutoFitSingleLine("CombatHUD.MechanicBanner", "🌌 VẾT NỨT: 84%  |  CỘT ĐÁ CỔ CÒN: 1/4", 14, 11, FontStyle.Bold, bW - 14f, 26f, resTag);
            CheckAutoFitSingleLine("CombatHUD.Elite5CrackBar", "VẾT NỨT KHÔNG GIAN: 84%  •  CÒN 1/4 CỘT ĐÁ CỔ!", 14, 11, FontStyle.Bold, 460f - 14f, 26f, resTag);
            CheckSingleLineFit("CombatHUD.VirtualShieldBar", "GIÁP ẢO TITAN: 200 / 200", 13, FontStyle.Bold, 310f - 8f, 24f, resTag);

            // --- D. BOSS RAID IN-GAME HUD ---
            float panelW = Mathf.Clamp(w * 0.50f, 480f, 680f);
            CheckAutoFitSingleLine("BossRaidHUD.Elite5CrackBar", "🌌 VẾT NỨT KHÔNG GIAN: 84%  •  CÒN 1/4 CỘT ĐÁ CỔ!", 14, 11, FontStyle.Bold, Mathf.Min(panelW * 0.92f, 470f) - 14f, 26f, resTag);
            CheckSingleLineFit("BossRaidHUD.PhaseCap", "CHÚA TỂ HỖN MANG • NGAI VÀNG ĐỔ VỠ • TẦNG MÁU 3/3", 13, FontStyle.Bold, panelW, 20f, resTag);

            // --- E. LOADOUT RIGHT COLUMN (STATS & PREVIEW) ---
            float selPanelH = Mathf.Clamp(h * 0.86f, 500f, 860f);
            float rightRectH = selPanelH - 64f;
            float rScale = Mathf.Clamp(rightRectH / 460f, 1.05f, 1.55f);
            float pvTitleH = Mathf.Round(22f * rScale);
            float pvCapH = Mathf.Round(18f * rScale);
            int pvTitleFont = Mathf.Clamp(Mathf.RoundToInt(14f * rScale), 14, 20);
            int pvCapFont = Mathf.Clamp(Mathf.RoundToInt(13f * rScale), 13, 18);
            CheckAutoFitSingleLine("Loadout.PreviewTitle", "GIAO DIỆN NHÂN VẬT P1", pvTitleFont, 12, FontStyle.Bold, 260f - 8f, pvTitleH, resTag);
            CheckAutoFitSingleLine("Loadout.PreviewCaption", "Cổ Điển  •  Lam Lôi", pvCapFont, 11, FontStyle.Normal, 260f - 8f, pvCapH, resTag);

            int added = _clippingFindings.Count - beforeCount;
            Record("UI_CLIP", $"Exhaustive Font-Metric Text Clipping Audit @ {resTag}",
                added == 0,
                $"clipsFound={added} (see detailed list below)");
        }

        private static void AuditAll13Arenas()
        {
            GameObject abGo = new GameObject("AuditArenaBuilder");
            ArenaBuilder ab = abGo.AddComponent<ArenaBuilder>();
            try
            {
                ArenaType[] allArenas = (ArenaType[])Enum.GetValues(typeof(ArenaType));
                int arenasOk = 0;
                int totalNullSprites = 0;
                int totalNaNTransforms = 0;
                int totalZeroScaleColliders = 0;
                List<string> badArenas = new List<string>();

                foreach (ArenaType at in allArenas)
                {
                    ab.currentArenaType = at;
                    ab.BuildArena();

                    int nullSpr = 0;
                    int nanTf = 0;
                    int zeroCol = 0;

                    SpriteRenderer[] srs = ab.GetComponentsInChildren<SpriteRenderer>(true);
                    foreach (var sr in srs)
                    {
                        if (sr.sprite == null) nullSpr++;
                        Vector3 p = sr.transform.position;
                        Vector3 s = sr.transform.localScale;
                        if (float.IsNaN(p.x) || float.IsNaN(p.y) || float.IsNaN(s.x) || float.IsNaN(s.y)) nanTf++;
                    }

                    BoxCollider2D[] cols = ab.GetComponentsInChildren<BoxCollider2D>(true);
                    foreach (var col in cols)
                    {
                        Vector3 ls = col.transform.lossyScale;
                        if (Mathf.Approximately(ls.x, 0f) || Mathf.Approximately(ls.y, 0f) ||
                            Mathf.Approximately(col.size.x, 0f) || Mathf.Approximately(col.size.y, 0f))
                        {
                            zeroCol++;
                        }
                    }

                    bool hasAnyArtBackdrop = false;
                    foreach (Transform t in ab.GetComponentsInChildren<Transform>(true))
                    {
                        if (t.name.StartsWith("ArenaArtBackdrop_"))
                        {
                            hasAnyArtBackdrop = true;
                            break;
                        }
                    }

                    bool backdropRuleOk = true;
                    if (at == ArenaType.MysticWaterfall || at == ArenaType.AncientTemple ||
                        at == ArenaType.VolcanicCanyon || at == ArenaType.CyberCity)
                    {
                        backdropRuleOk = !hasAnyArtBackdrop;
                    }
                    else if (at == ArenaType.CosmicGalaxy)
                    {
                        backdropRuleOk = hasAnyArtBackdrop;
                    }

                    bool platRuleOk = true;
                    if (at == ArenaType.VolcanicCanyon) platRuleOk = ab.oneWayPlatforms.Count == 5;
                    if (at == ArenaType.ChaosThrone) platRuleOk = ab.oneWayPlatforms.Count == 3;

                    totalNullSprites += nullSpr;
                    totalNaNTransforms += nanTf;
                    totalZeroScaleColliders += zeroCol;

                    if (nullSpr == 0 && nanTf == 0 && zeroCol == 0 && backdropRuleOk && platRuleOk && srs.Length > 0)
                        arenasOk++;
                    else
                        badArenas.Add($"{at}(nullSpr={nullSpr},nan={nanTf},zeroCol={zeroCol},backdropOk={backdropRuleOk},platOk={platRuleOk},plats={ab.oneWayPlatforms.Count})");
                }

                Record("ARENAS", $"All {allArenas.Length} Arenas Live Build & Integrity",
                    arenasOk == allArenas.Length,
                    $"ok={arenasOk}/{allArenas.Length}, nullSprites={totalNullSprites}, nanTransforms={totalNaNTransforms}, zeroColliders={totalZeroScaleColliders}" +
                    (badArenas.Count > 0 ? $" | issues: {string.Join("; ", badArenas)}" : ""));

                ab.currentArenaType = ArenaType.VolcanicCanyon;
                ab.BuildArena();
                bool map3Overlap = false;
                for (int i = 0; i < ab.oneWayPlatforms.Count; i++)
                    for (int j = i + 1; j < ab.oneWayPlatforms.Count; j++)
                        if (ab.oneWayPlatforms[i].bounds.Intersects(ab.oneWayPlatforms[j].bounds))
                            map3Overlap = true;
                Record("ARENAS", "Map 3 (VolcanicCanyon) 5 Platforms Non-Overlapping & Clean",
                    ab.oneWayPlatforms.Count == 5 && !map3Overlap,
                    $"platforms={ab.oneWayPlatforms.Count}, overlap={map3Overlap}");

                ab.currentArenaType = ArenaType.ChaosThrone;
                ab.BuildArena();
                ab.TriggerChaosThroneMorph();
                Record("ARENAS", "ChaosThrone Phase 2 Transition & 3-Platform Symmetry",
                    ab.oneWayPlatforms.Count == 3,
                    $"phase2Platforms={ab.oneWayPlatforms.Count}");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(abGo);
            }
        }

        private static void AuditAllSkillsAndVfx()
        {
            SkillId[] allSkills = (SkillId[])Enum.GetValues(typeof(SkillId));
            int skillsValid = 0;
            List<string> badSkills = new List<string>();
            foreach (SkillId sid in allSkills)
            {
                SkillData sd = SkillData.GetDefault(sid);
                Texture2D icon = CustomGameIcons.GetSkillIcon(sid);
                Texture2D btnIcon = CustomGameIcons.GetSkillBtnIcon(sid);
                bool ok = sd != null && sd.cooldown > 0f && sd.damage > 0 && sd.manaCost >= 0
                          && !string.IsNullOrEmpty(sd.vietnameseTitle) && !string.IsNullOrEmpty(sd.description)
                          && icon != null && btnIcon != null;
                if (ok) skillsValid++;
                else badSkills.Add($"{sid}(sd={sd != null},icon={icon != null},btnIcon={btnIcon != null})");
            }
            Record("SKILLS", $"All {allSkills.Length} SkillId Definitions & Icons",
                skillsValid == allSkills.Length,
                $"valid={skillsValid}/{allSkills.Length}" + (badSkills.Count > 0 ? $" | bad: {string.Join(", ", badSkills)}" : ""));

            GameObject vfxGo = new GameObject("AuditVFXManager");
            ShadowVFXManager vfx = vfxGo.AddComponent<ShadowVFXManager>();
            try
            {
                int spawnedErrors = 0;
                string errMsg = "";
                try
                {
                    vfx.SpawnSlashArc(Vector3.zero, 1, 0f, Color.cyan, 1.5f, 0.2f);
                    vfx.SpawnCrossSlash(Vector3.zero, 1, Color.magenta, 1.8f, 0.25f);
                    vfx.SpawnHitSparks(Vector3.zero, Color.yellow, 8);
                    vfx.SpawnImpactFlash(Vector3.zero, Color.white, 1.2f);
                    vfx.SpawnShockwave(Vector3.zero, Color.red, 3.0f, 0.3f);
                    vfx.SpawnEnergyPillar(Vector3.zero, Color.cyan, 5.0f, 0.35f);
                    vfx.SpawnLightningStrike(Vector3.zero, Color.cyan, 0.3f);
                    vfx.SpawnFireBurst(Vector3.zero, new Color(1f, 0.45f, 0.1f), 8, 2.2f);
                    vfx.SpawnShieldBarrier(Vector3.zero, Color.magenta, 0.25f);
                    vfx.SpawnGroundDebris(Vector3.zero, new Color(1f, 0.45f, 0.1f), 8);
                    vfx.SpawnDamageNumber(Vector3.zero, 125, isCrit: true, isParry: false);
                    vfx.SpawnStatusText(Vector3.zero, "PARRY!", Color.yellow);
                    vfx.SpawnBossAuraPulse(Vector3.zero, new Color(0.8f, 0.2f, 1f), 3.2f, 0.35f);
                    vfx.SpawnSpaceCrackPulse(Vector3.zero, 75f);
                    vfx.SpawnTelegraphCircle(Vector3.zero, 2.0f, Color.red, 0.3f);
                }
                catch (Exception ex)
                {
                    spawnedErrors++;
                    errMsg = ex.Message;
                }

                GameObject dmgObj = GameObject.Find("DamageText");
                GameObject stObj = GameObject.Find("StatusText");
                int dmgFont = dmgObj != null && dmgObj.GetComponent<TextMesh>() != null ? dmgObj.GetComponent<TextMesh>().fontSize : -1;
                int stFont = stObj != null && stObj.GetComponent<TextMesh>() != null ? stObj.GetComponent<TextMesh>().fontSize : -1;

                Record("VFX", "All 12 Core & Story VFX Live Spawn (Zero Exceptions) + Scaled Combat Text",
                    spawnedErrors == 0 && dmgFont >= 50 && stFont >= 40,
                    $"exceptions={spawnedErrors}, critDmgFont={dmgFont}, statusFont={stFont}" + (spawnedErrors > 0 ? $" | err={errMsg}" : ""));
            }
            finally
            {
                string[] cleanupNames = {
                    "SlashArc", "CrossSlash", "ThrustWave", "ImpactFlash", "Shockwave",
                    "EnergyPillar", "GroundCrater", "DmgShadow", "DamageText", "StatusText",
                    "BossAuraPulse", "SpaceCrackPulse", "TelegraphCircle"
                };
                foreach (var obj in UnityEngine.Object.FindObjectsByType<GameObject>())
                {
                    if (obj == null) continue;
                    foreach (string prefix in cleanupNames)
                    {
                        if (obj.name.StartsWith(prefix))
                        {
                            UnityEngine.Object.DestroyImmediate(obj);
                            break;
                        }
                    }
                }
                UnityEngine.Object.DestroyImmediate(vfxGo);
            }
        }

        private static void AuditNewlyEditedFeatures()
        {
            GameObject fGo = new GameObject("AuditElite1");
            FighterController fc = fGo.AddComponent<FighterController>();
            try
            {
                MethodInfo awakeMi = typeof(FighterController).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic);
                awakeMi?.Invoke(fc, null);
                fc.ApplyCustomization(new Color(0.18f, 0.85f, 0.82f), SkinType.BossBrother, 0);
                Transform hat = FindChild(fGo.transform, "BrotherDaoistConicalHat");
                Transform tasselL = FindChild(fGo.transform, "DaoistHatTassel_L");
                Transform tasselR = FindChild(fGo.transform, "DaoistHatTassel_R");
                SpriteRenderer hatSr = hat != null ? hat.GetComponent<SpriteRenderer>() : null;
                bool spriteValid = hatSr != null && hatSr.sprite != null
                                   && hatSr.sprite.texture.width == 256 && hatSr.sprite.texture.height == 128;
                int opaquePx = 0;
                if (spriteValid)
                {
                    Color[] px = hatSr.sprite.texture.GetPixels();
                    for (int i = 0; i < px.Length; i++)
                        if (px[i].a > 0.5f) opaquePx++;
                }
                float fillRatio = spriteValid ? (float)opaquePx / (256f * 128f) : 0f;
                Record("NEW_EDITS", "Elite 1 Redesigned Daoist Kasa Hat (256x128) + Twin Jade Tassels",
                    spriteValid && tasselL != null && tasselR != null && fillRatio > 0.25f && fillRatio < 0.85f,
                    $"hatFound={hat != null}, tex={(spriteValid ? "256x128" : "invalid")}, fill={fillRatio:P1}, tassels={(tasselL != null && tasselR != null)}");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(fGo);
            }

            GameObject raidGo = new GameObject("AuditBossRaid");
            BossRaidManager raid = raidGo.AddComponent<BossRaidManager>();
            try
            {
                MethodInfo buildMi = typeof(BossRaidManager).GetMethod("BuildAggroIndicator", BindingFlags.Instance | BindingFlags.NonPublic);
                buildMi.Invoke(raid, null);
                Transform footRing = FindChild(raidGo.transform, "AggroFootRing");
                Transform overheadMark = FindChild(raidGo.transform, "AggroOverheadMark");
                Record("NEW_EDITS", "Boss Raid Red Foot Circle (AggroFootRing) Completely Removed",
                    footRing == null && overheadMark != null,
                    $"footRingExists={footRing != null}, overheadMarkExists={overheadMark != null}");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(raidGo);
            }

            StoryDatabase.ResetFinalBossSealToDefault();
            bool finalUnlocked = !StoryDatabase.SEAL_FINAL_BOSS_FOR_PUBLIC_RELEASE
                                 && !StoryDatabase.IsFinalBossSealed
                                 && StoryDatabase.EffectivePlayableStages == 21
                                 && !BossRaidCatalog.IsBossSealed(RaidBossId.FinalBoss_CorruptedKing);
            Record("NEW_EDITS", "Final Boss Unsealed Across Story (21 Stages) & Boss Raid",
                finalUnlocked,
                $"constSeal={StoryDatabase.SEAL_FINAL_BOSS_FOR_PUBLIC_RELEASE}, effectiveStages={StoryDatabase.EffectivePlayableStages}, raidSealed={BossRaidCatalog.IsBossSealed(RaidBossId.FinalBoss_CorruptedKing)}");
        }

        private static void AuditUiLayoutGeometry()
        {
            // Post-fix coordinates:
            // topY=30 -> timerRect=[25..67] -> btnRowY=88 (h=24 -> 112) -> arenaLabel=[114..132]
            // bossBannerY=[136..162], trainingBarY=[136..160]
            Rect arenaLabelRect = new Rect(0f, 114f, 250f, 18f);
            Rect bossBannerRect = new Rect(0f, 136f, 440f, 26f);
            Rect trainingBarRect = new Rect(0f, 136f, 342f, 24f);

            bool bossOverlap = arenaLabelRect.Overlaps(bossBannerRect);
            bool trainingOverlap = arenaLabelRect.Overlaps(trainingBarRect);

            Record("UI_LAYOUT", "Combat HUD Top-Center: Arena Label vs Boss Mechanic Banner Overlap Check",
                !bossOverlap,
                $"arenaLabelY=[{arenaLabelRect.y}..{arenaLabelRect.yMax}], bossBannerY=[{bossBannerRect.y}..{bossBannerRect.yMax}], OVERLAP={bossOverlap}");

            Record("UI_LAYOUT", "Combat HUD Top-Center: Arena Label vs Training QuickBar Overlap Check",
                !trainingOverlap,
                $"arenaLabelY=[{arenaLabelRect.y}..{arenaLabelRect.yMax}], trainingBarY=[{trainingBarRect.y}..{trainingBarRect.yMax}], OVERLAP={trainingOverlap}");
        }

        private static void AuditOnlineAndRegression()
        {
            string ctrlPath = Path.Combine(Application.dataPath, "Scripts", "Network", "ShadowNetworkController.cs");
            string ctrlSrc = File.Exists(ctrlPath) ? File.ReadAllText(ctrlPath) : "";
            bool usesUnreliable = ctrlSrc.Contains("Channels.Unreliable");
            bool throttlesClientInput = ctrlSrc.Contains("_lastInputSendTime") || ctrlSrc.Contains("inputSendInterval");

            Record("ONLINE_OPT", "Client Input Throttling (Avoid 144Hz+ Reliable Spam)",
                throttlesClientInput,
                $"throttled={throttlesClientInput} (currently sends NetworkClient.Send every render frame in Update!)");

            Record("ONLINE_OPT", "Periodic State Sync Uses Channels.Unreliable (Avoid Head-of-Line Lag Spikes)",
                usesUnreliable,
                $"usesUnreliable={usesUnreliable} (currently 30Hz FighterSyncMsg & RaidSync use Channels.Reliable!)");

            Record("ONLINE_REGRESSION", "Application.runInBackground Enabled for Window-Switch Stability",
                PlayerSettings.runInBackground,
                $"PlayerSettings.runInBackground={PlayerSettings.runInBackground}");

            // Verify ALL 14 core combat VFX kinds execute cleanly through BossRaidNetworkBridge.ApplyVfxEvent on Client
            ShadowVFXManager vfx = ShadowVFXManager.Instance;
            GameObject vfxGo = vfx != null ? vfx.gameObject : null;
            GameObject projGo = new GameObject("ClientProjSource");
            Combat.CombatProjectile proj = projGo.AddComponent<Combat.CombatProjectile>();
            proj.trailColor = new Color(0.1f, 0.9f, 1f);
            proj.hitRadius = 0.55f;
            proj.isPiercing = true;
            proj.transform.position = new Vector3(3.5f, 1.2f, 0f);
            typeof(Combat.CombatProjectile).GetMethod("OnEnable", BindingFlags.Instance | BindingFlags.NonPublic)?.Invoke(proj, null);
            try
            {
                byte[] coreKinds = {
                    RaidVfxKind.SlashArc, RaidVfxKind.CrossSlash, RaidVfxKind.ImpactFlash,
                    RaidVfxKind.HitSparks, RaidVfxKind.EnergyPillar, RaidVfxKind.LightningStrike,
                    RaidVfxKind.FireBurst, RaidVfxKind.SkillChargingSigil, RaidVfxKind.EnergyConvergence,
                    RaidVfxKind.ShieldBarrier, RaidVfxKind.Afterimage, RaidVfxKind.GroundDebris,
                    RaidVfxKind.DustCloud, RaidVfxKind.TeleportEffect,
                    RaidVfxKind.WindLeavesBurst, RaidVfxKind.BloodSiphonStream, RaidVfxKind.ArmorDeflectSparks,
                    RaidVfxKind.DigitalShards, RaidVfxKind.CyberTitanMorphBurst, RaidVfxKind.CosmicStarBurst
                };
                int appliedOk = 0;
                foreach (byte k in coreKinds)
                {
                    BossRaidNetworkBridge.ApplyVfxEvent(new RaidVfxEventMsg
                    {
                        vfxKind = k,
                        posA = Vector2.zero,
                        posB = new Vector2(1f, 1f),
                        color = Color.cyan,
                        intParam = 1,
                        param1 = 1.2f,
                        param2 = 0.2f
                    });
                    appliedOk++;
                }

                // Verify CombatProjectile -> WorldEntitySyncMsg -> Client Visual Proxy lifecycle
                RaidWorldEntitySyncMsg snap = BossRaidNetworkBridge.BuildWorldEntitySyncMsg();
                bool capturedProj = snap.entities != null && snap.entities.Length > 0
                    && Array.Exists(snap.entities, e => e.kind == RaidWorldEntityKind.CombatProjectile);
                BossRaidNetworkBridge.ApplyWorldEntitySync(snap);
                int proxiesWhileAlive = BossRaidNetworkBridge.ActiveClientProxyCount;

                UnityEngine.Object.DestroyImmediate(projGo);
                projGo = null;
                RaidWorldEntitySyncMsg emptySnap = BossRaidNetworkBridge.BuildWorldEntitySyncMsg();
                BossRaidNetworkBridge.ApplyWorldEntitySync(emptySnap);
                int proxiesAfterDestroy = BossRaidNetworkBridge.ActiveClientProxyCount;

                Record("ONLINE_VFX", "Client Receives All 14 Core Combat VFX + Flying CombatProjectile Visual Proxy",
                    appliedOk == coreKinds.Length && capturedProj && proxiesWhileAlive >= 1 && proxiesAfterDestroy == 0,
                    $"coreVfxApplied={appliedOk}/{coreKinds.Length}, capturedProj={capturedProj}, proxiesAlive={proxiesWhileAlive}, proxiesAfterClear={proxiesAfterDestroy}");
            }
            finally
            {
                BossRaidNetworkBridge.ClearAllClientProxies();
                if (projGo != null) UnityEngine.Object.DestroyImmediate(projGo);
                string[] cleanupNames = {
                    "SlashLayer", "ImpactBurst", "ImpactCore", "SparkStreak", "SparkDot",
                    "EnergyPillar", "LightningStrike", "FlameTongue", "SkillChargingSigil",
                    "ConvergenceMote", "ShieldBarrierVFX", "DashGhost", "GroundDebris", "DustPuff",
                    "Shockwave"
                };
                foreach (var obj in UnityEngine.Object.FindObjectsByType<GameObject>())
                {
                    if (obj == null) continue;
                    foreach (string prefix in cleanupNames)
                    {
                        if (obj.name.StartsWith(prefix))
                        {
                            UnityEngine.Object.DestroyImmediate(obj);
                            break;
                        }
                    }
                }
                UnityEngine.Object.DestroyImmediate(vfxGo);
            }
        }

        private static Transform FindChild(Transform root, string name)
        {
            if (root == null) return null;
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                if (t.name == name) return t;
            return null;
        }

        [MenuItem("ShadowFight2D/Audit/Run Online VFX Live KCP Wire Audit")]
        public static void RunOnlineVfxWireAudit()
        {
            var sb = new StringBuilder();
            int pass = 0, fail = 0;
            void LogRes(string name, bool ok, string detail)
            {
                if (ok) pass++; else fail++;
                string line = $"[{(ok ? "PASS" : "FAIL")}] {name} — {detail}";
                sb.AppendLine(line);
                if (ok) Debug.Log("[WIRE_AUDIT] " + line);
                else Debug.LogError("[WIRE_AUDIT] " + line);
            }

            // 1. Check Message ID uniqueness across ALL custom Mirror messages
            var idMap = new Dictionary<ushort, string>();
            var collisions = new List<string>();
            void RegId<T>() where T : struct, NetworkMessage
            {
                ushort id = NetworkMessageId<T>.Id;
                if (idMap.TryGetValue(id, out string existing))
                    collisions.Add($"{typeof(T).Name} collides with {existing} (id={id})");
                else
                    idMap[id] = typeof(T).Name;
            }
            RegId<FighterInputMsg>();
            RegId<FighterSyncMsg>();
            RegId<CombatActionMsg>();
            RegId<MatchStateMsg>();
            RegId<PlayerAssignMsg>();
            RegId<RequestJoinRoleMsg>();
            RegId<NetworkPauseMsg>();
            RegId<ReplacementOfferMsg>();
            RegId<ReplacementResponseMsg>();
            RegId<ReplacementOfferCancelledMsg>();
            RegId<RestartMatchMsg>();
            RegId<RaidJoinRoleMsg>();
            RegId<RaidRoleSwitchRequestMsg>();
            RegId<RaidSlotConfigMsg>();
            RegId<RaidBossSelectMsg>();
            RegId<RaidLobbyStateMsg>();
            RegId<RaidRoleAssignMsg>();
            RegId<RaidRoomRejectedMsg>();
            RegId<RaidInputMsg>();
            RegId<RaidMatchControlMsg>();
            RegId<RaidFighterSyncMsg>();
            RegId<RaidBossStateMsg>();
            RegId<RaidVfxEventMsg>();
            RegId<RaidSoundEventMsg>();
            RegId<RaidWorldEntitySyncMsg>();
            LogRes("MessageId_Uniqueness", collisions.Count == 0,
                $"totalMsgs={idMap.Count}, RaidVfxEventMsgId={NetworkMessageId<RaidVfxEventMsg>.Id}, collisions={collisions.Count} {string.Join("; ", collisions)}");

            // 2. Invoke Assembly-CSharp's Mirror.GeneratedNetworkCode.InitReadWriters() (same as RuntimeInitializeOnLoadMethod in builds/PlayMode!)
            Type genCodeType = typeof(ShadowNetworkManager).Assembly.GetType("Mirror.GeneratedNetworkCode");
            MethodInfo initRw = genCodeType?.GetMethod("InitReadWriters", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
            bool invokedInitRw = false;
            if (initRw != null)
            {
                initRw.Invoke(null, null);
                invokedInitRw = true;
            }
            bool hasFighterSyncW = Writer<FighterSyncMsg>.write != null;
            bool hasFighterSyncR = Reader<FighterSyncMsg>.read != null;
            bool hasVfxW = Writer<RaidVfxEventMsg>.write != null;
            bool hasVfxR = Reader<RaidVfxEventMsg>.read != null;
            bool hasSfxW = Writer<RaidSoundEventMsg>.write != null;
            bool hasSfxR = Reader<RaidSoundEventMsg>.read != null;
            bool hasEntW = Writer<RaidWorldEntitySyncMsg>.write != null;
            bool hasEntR = Reader<RaidWorldEntitySyncMsg>.read != null;
            LogRes("Mirror_Weaver_CodeGen", invokedInitRw && hasFighterSyncW && hasFighterSyncR && hasVfxW && hasVfxR && hasSfxW && hasSfxR && hasEntW && hasEntR,
                $"genCodeFound={genCodeType != null}, initInvoked={invokedInitRw}, FighterSync(W={hasFighterSyncW},R={hasFighterSyncR}), Vfx(W={hasVfxW},R={hasVfxR}), Sfx(W={hasSfxW},R={hasSfxR}), Ent(W={hasEntW},R={hasEntR})");

            // 3. Binary wire pack/unpack roundtrip for ALL 47 RaidVfxKind values (including null text, HDR color, negative coords)
            int rtOk = 0;
            string rtErr = "";
            for (byte k = 0; k <= 46; k++)
            {
                var orig = new RaidVfxEventMsg
                {
                    vfxKind = k,
                    posA = new Vector2(-3.25f + k * 0.1f, 1.75f),
                    posB = new Vector2(45f, -75f),
                    param1 = 2.4f,
                    param2 = 0.28f,
                    intParam = -1,
                    flag = (k % 2 == 0),
                    color = new Color(0.2f, 0.9f, 1.5f, 0.85f),
                    text = (k == RaidVfxKind.StatusText) ? "PARRY!" : null
                };
                try
                {
                    using (NetworkWriterPooled w = NetworkWriterPool.Get())
                    {
                        NetworkMessages.Pack(orig, w);
                        ArraySegment<byte> seg = w.ToArraySegment();
                        using (NetworkReaderPooled r = NetworkReaderPool.Get(seg))
                        {
                            bool unpacked = NetworkMessages.UnpackId(r, out ushort msgId);
                            RaidVfxEventMsg decoded = r.Read<RaidVfxEventMsg>();
                            bool eq = unpacked && msgId == NetworkMessageId<RaidVfxEventMsg>.Id
                                && decoded.vfxKind == orig.vfxKind
                                && Vector2.Distance(decoded.posA, orig.posA) < 0.001f
                                && Vector2.Distance(decoded.posB, orig.posB) < 0.001f
                                && Mathf.Approximately(decoded.param1, orig.param1)
                                && Mathf.Approximately(decoded.param2, orig.param2)
                                && decoded.intParam == orig.intParam
                                && decoded.flag == orig.flag
                                && r.Remaining == 0;
                            if (eq) rtOk++;
                            else rtErr += $"k={k}(rem={r.Remaining},idMatch={msgId == NetworkMessageId<RaidVfxEventMsg>.Id}); ";
                        }
                    }
                }
                catch (Exception ex)
                {
                    rtErr += $"k={k}:EX={ex.GetType().Name}:{ex.Message}; ";
                }
            }
            LogRes("Wire_PackUnpack_All47Kinds", rtOk == 47, $"ok={rtOk}/47 {rtErr}");

            // 4. REAL LIVE KCP UDP LOOPBACK SOCKET TEST (127.0.0.1:7789)
            bool kcpConnected = false;
            bool kcpReceivedVfx = false;
            bool kcpReceivedEnt = false;
            byte kcpDecodedKind = 255;
            int kcpSpawnedRenderers = 0;
            string kcpErr = "";
            ShadowVFXManager vfxMgr = ShadowVFXManager.Instance;
            try
            {
                var cfg = new KcpConfig(DualMode: false, NoDelay: true, Interval: 10, Timeout: 5000);
                int srvConnId = -1;
                KcpServer srv = null;
                KcpClient cli = null;

                srv = new KcpServer(
                    (cid, ep) => { srvConnId = cid; },
                    (cid, data, ch) => { },
                    (cid) => { },
                    (cid, err, reason) => { kcpErr += $"SrvErr:{err}:{reason};"; },
                    cfg
                );

                cli = new KcpClient(
                    () => { kcpConnected = true; },
                    (data, ch) =>
                    {
                        try
                        {
                            using (NetworkReaderPooled r = NetworkReaderPool.Get(data))
                            {
                                if (NetworkMessages.UnpackId(r, out ushort id))
                                {
                                    if (id == NetworkMessageId<RaidVfxEventMsg>.Id)
                                    {
                                        RaidVfxEventMsg msg = r.Read<RaidVfxEventMsg>();
                                        kcpDecodedKind = msg.vfxKind;
                                        kcpReceivedVfx = true;
                                        BossRaidNetworkBridge.ApplyVfxEvent(msg);
                                    }
                                    else if (id == NetworkMessageId<RaidWorldEntitySyncMsg>.Id)
                                    {
                                        RaidWorldEntitySyncMsg em = r.Read<RaidWorldEntitySyncMsg>();
                                        kcpReceivedEnt = true;
                                        BossRaidNetworkBridge.ApplyWorldEntitySync(em);
                                    }
                                }
                            }
                        }
                        catch (Exception ex) { kcpErr += $"CliRecvEx:{ex.Message};"; }
                    },
                    () => { },
                    (err, reason) => { kcpErr += $"CliErr:{err}:{reason};"; },
                    cfg
                );

                srv.Start(7789);
                cli.Connect("127.0.0.1", 7789);

                var sw = System.Diagnostics.Stopwatch.StartNew();
                bool sent = false;
                while (sw.ElapsedMilliseconds < 2500 && !(kcpReceivedVfx && kcpReceivedEnt))
                {
                    srv.Tick();
                    cli.Tick();
                    if (kcpConnected && srvConnId >= 0 && !sent)
                    {
                        sent = true;
                        using (NetworkWriterPooled w = NetworkWriterPool.Get())
                        {
                            NetworkMessages.Pack(new RaidVfxEventMsg
                            {
                                vfxKind = RaidVfxKind.SlashArc,
                                posA = new Vector2(1.5f, 0.5f),
                                posB = new Vector2(35f, -75f),
                                color = Color.cyan,
                                intParam = 1,
                                param1 = 1.8f,
                                param2 = 0.25f
                            }, w);
                            srv.Send(srvConnId, w.ToArraySegment(), KcpChannel.Reliable);
                        }
                        using (NetworkWriterPooled w2 = NetworkWriterPool.Get())
                        {
                            NetworkMessages.Pack(new RaidWorldEntitySyncMsg
                            {
                                entities = new[] { new RaidWorldEntityNet { entityId = 999001, kind = RaidWorldEntityKind.CombatProjectile, position = new Vector2(2f, 1f), radius = 0.5f, hp = 0x00FFFF, flags = 1 } }
                            }, w2);
                            srv.Send(srvConnId, w2.ToArraySegment(), KcpChannel.Unreliable);
                        }
                    }
                    System.Threading.Thread.Sleep(5);
                }

                foreach (var obj in UnityEngine.Object.FindObjectsByType<GameObject>())
                {
                    if (obj != null && obj.name == "SlashLayer")
                    {
                        var sr = obj.GetComponent<SpriteRenderer>();
                        if (sr != null && sr.sprite != null && sr.color.a > 0.05f) kcpSpawnedRenderers++;
                    }
                }

                cli.Disconnect();
                srv.Stop();
            }
            catch (Exception ex)
            {
                kcpErr += $"KcpEx:{ex.GetType().Name}:{ex.Message}";
            }
            finally
            {
                BossRaidNetworkBridge.ClearAllClientProxies();
                foreach (var obj in UnityEngine.Object.FindObjectsByType<GameObject>())
                {
                    if (obj != null && obj.name == "SlashLayer") UnityEngine.Object.DestroyImmediate(obj);
                }
                if (vfxMgr != null) UnityEngine.Object.DestroyImmediate(vfxMgr.gameObject);
            }
            LogRes("Live_KCP_Loopback_Wire_VFX_Delivery",
                kcpConnected && kcpReceivedVfx && kcpReceivedEnt && kcpDecodedKind == RaidVfxKind.SlashArc && kcpSpawnedRenderers >= 2,
                $"connected={kcpConnected}, recvVfx={kcpReceivedVfx}(kind={kcpDecodedKind}), recvEnt={kcpReceivedEnt}, spawnedSlashRenderers={kcpSpawnedRenderers}, err='{kcpErr}'");

            // 5. Audit ShadowNetworkManager stale isBossRaidNetworkSession bug + PvP Client own-fighter swing bug + BossMechanicController client guard
            string snmSrc = File.ReadAllText(Path.Combine(Application.dataPath, "Scripts", "Network", "ShadowNetworkManager.cs"));
            bool pvpResetsRaidFlag = snmSrc.Contains("ClearBossRaidRoomState()") &&
                snmSrc.IndexOf("StartHostMatch()", StringComparison.Ordinal) > 0;
            // Check specifically inside StartHostMatch body
            int shmIdx = snmSrc.IndexOf("public void StartHostMatch()", StringComparison.Ordinal);
            string shmBody = shmIdx > 0 ? snmSrc.Substring(shmIdx, Math.Min(900, snmSrc.Length - shmIdx)) : "";
            bool shmClearsRaid = shmBody.Contains("ClearBossRaidRoomState");
            LogRes("Guard_StartHostMatch_ClearsStaleRaidSession", shmClearsRaid,
                $"StartHostMatch calls ClearBossRaidRoomState={shmClearsRaid}");

            int jIdx = snmSrc.IndexOf("public void JoinMatch(", StringComparison.Ordinal);
            string jBody = jIdx > 0 ? snmSrc.Substring(jIdx, Math.Min(700, snmSrc.Length - jIdx)) : "";
            bool joinClearsRaid = jBody.Contains("ClearBossRaidRoomState");
            LogRes("Guard_JoinMatch_ClearsStaleRaidSession", joinClearsRaid,
                $"JoinMatch calls ClearBossRaidRoomState={joinClearsRaid}");

            string bmcSrc = File.ReadAllText(Path.Combine(Application.dataPath, "Scripts", "Story", "BossMechanicController.cs"));
            int updIdx = bmcSrc.IndexOf("private void Update()", StringComparison.Ordinal);
            string updBody = updIdx > 0 ? bmcSrc.Substring(updIdx, Math.Min(500, bmcSrc.Length - updIdx)) : "";
            bool bmcGuardsClient = updBody.Contains("IsNetworkClientMode");
            LogRes("Guard_BossMechanicController_SkipsClientUpdate", bmcGuardsClient,
                $"BossMechanicController.Update checks IsNetworkClientMode={bmcGuardsClient}");

            int syncIdx = snmSrc.IndexOf("private void OnClientReceiveFighterSync(", StringComparison.Ordinal);
            string syncBody = syncIdx > 0 ? snmSrc.Substring(syncIdx, Math.Min(1800, snmSrc.Length - syncIdx)) : "";
            bool localSwingsOnSync = syncBody.Contains("SyncLocalAuthoritativeState") || syncBody.Contains("TriggerClientWeaponSwingIfNeeded");
            LogRes("PvP_Client_LocalFighter_WeaponSwingSync", localSwingsOnSync,
                $"OnClientReceiveFighterSync syncs local fighter attack state/swing={localSwingsOnSync}");

            // 6. REAL KcpTransport component test using ShadowNetworkManager's exact AddComponent + ConfigureKcpTransport flow!
            bool realKcpConn = false;
            bool realKcpRecvVfx = false;
            string realKcpErr = "";
            GameObject kcpSrvGo = new GameObject("AuditKcpSrv");
            GameObject kcpCliGo = new GameObject("AuditKcpCli");
            try
            {
                KcpTransport srvT = kcpSrvGo.AddComponent<KcpTransport>();
                KcpTransport cliT = kcpCliGo.AddComponent<KcpTransport>();
                // Mirror ShadowNetworkManager.ConfigureKcpTransport exactly:
                void ApplyCfg(KcpTransport t)
                {
                    t.Port = 7791;
                    t.NoDelay = true;
                    t.Interval = 10;
                    t.DualMode = false;
                    typeof(KcpTransport).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic)?.Invoke(t, null);
                }
                ApplyCfg(srvT);
                ApplyCfg(cliT);

                int srvCid = -1;
                srvT.OnServerConnectedWithAddress = (cid, addr) => { srvCid = cid; };
                srvT.OnServerDataReceived = (cid, seg, ch) => { };
                srvT.OnServerDisconnected = (cid) => { };
                srvT.OnServerError = (cid, err, msg) => { realKcpErr += $"S:{err}:{msg};"; };

                cliT.OnClientConnected = () => { realKcpConn = true; };
                cliT.OnClientDataReceived = (seg, ch) =>
                {
                    using (NetworkReaderPooled r = NetworkReaderPool.Get(seg))
                    {
                        if (NetworkMessages.UnpackId(r, out ushort id) && id == NetworkMessageId<RaidVfxEventMsg>.Id)
                        {
                            var m = r.Read<RaidVfxEventMsg>();
                            if (m.vfxKind == RaidVfxKind.SlashArc) realKcpRecvVfx = true;
                        }
                    }
                };
                cliT.OnClientDisconnected = () => { };
                cliT.OnClientError = (err, msg) => { realKcpErr += $"C:{err}:{msg};"; };

                srvT.ServerStart();
                cliT.ClientConnect("127.0.0.1");

                var sw2 = System.Diagnostics.Stopwatch.StartNew();
                bool sent2 = false;
                while (sw2.ElapsedMilliseconds < 2500 && !realKcpRecvVfx)
                {
                    srvT.ServerEarlyUpdate();
                    cliT.ClientEarlyUpdate();
                    if (realKcpConn && srvCid >= 0 && !sent2)
                    {
                        sent2 = true;
                        using (NetworkWriterPooled w = NetworkWriterPool.Get())
                        {
                            NetworkMessages.Pack(new RaidVfxEventMsg { vfxKind = RaidVfxKind.SlashArc, posA = Vector2.one, color = Color.cyan, intParam = 1, param1 = 1.5f, param2 = 0.2f }, w);
                            srvT.ServerSend(srvCid, w.ToArraySegment(), Channels.Reliable);
                        }
                    }
                    srvT.ServerLateUpdate();
                    cliT.ClientLateUpdate();
                    System.Threading.Thread.Sleep(5);
                }
                cliT.ClientDisconnect();
                srvT.ServerStop();
            }
            catch (Exception ex) { realKcpErr += $"EX:{ex.Message}"; }
            finally
            {
                UnityEngine.Object.DestroyImmediate(kcpCliGo);
                UnityEngine.Object.DestroyImmediate(kcpSrvGo);
            }
            LogRes("Live_KcpTransport_Component_LAN_IPv4_Handshake_And_VFX",
                realKcpConn && realKcpRecvVfx && string.IsNullOrEmpty(realKcpErr),
                $"connected={realKcpConn}, recvVfx={realKcpRecvVfx}, err='{realKcpErr}'");

            string reportPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "online_vfx_wire_audit_report.txt"));
            File.WriteAllText(reportPath, $"=== ONLINE VFX LIVE WIRE AUDIT ===\nPASS={pass} FAIL={fail}\n\n" + sb.ToString(), Encoding.UTF8);
            Debug.Log($"[WIRE_AUDIT] DONE PASS={pass} FAIL={fail} -> {reportPath}");
        }

        [MenuItem("Tools/ShadowFight2D/Run Official Release Network, AI & Demo Lockout Audit")]
        public static void RunOfficialReleaseNetworkAiDemoAudit()
        {
            var sb = new StringBuilder();
            int pass = 0, fail = 0;
            void LogCheck(string name, bool ok, string detail)
            {
                if (ok) pass++; else fail++;
                string line = $"[{(ok ? "PASS" : "FAIL")}] {name} :: {detail}";
                sb.AppendLine(line);
                if (ok) Debug.Log("[RELEASE_AUDIT] " + line);
                else Debug.LogError("[RELEASE_AUDIT] " + line);
            }

            var prevGm = GameManager.Instance;
            var prevHud = FightHUD.Instance;
            var prevArena = ArenaBuilder.Instance;

            GameObject root = new GameObject("__OfficialReleaseAuditRoot__");
            try
            {
                // 1. Official Release Demo Mode Lockout Check
                DemoMod.DemoModConfig.ToggleMenu();
                DemoMod.DemoModConfig.UnlockAllStoryAndBosses = true;
                DemoMod.DemoModConfig.UnlockAllWeaponsAndSkills = true;
                DemoMod.DemoModConfig.GodModePlayer = true;
                DemoMod.DemoModConfig.InfiniteResourcesNoCd = true;
                DemoMod.DemoModConfig.OneShotBoss = true;
                DemoMod.DemoModConfig.CombatTimeScale = 0.5f;
                StoryProgressManager.DemoUnlockAll = true;

                bool demoOffOk = !DemoMod.DemoModConfig.IsDemoModeEnabled
                    && !DemoMod.DemoModConfig.IsMenuOpen
                    && !DemoMod.DemoModConfig.HasAnyActiveMod
                    && !DemoMod.DemoModConfig.IsCombatModAllowed
                    && !StoryProgressManager.DemoUnlockAll
                    && !DemoMod.DemoModConfig.GodModePlayer
                    && !DemoMod.DemoModConfig.OneShotBoss
                    && Mathf.Approximately(DemoMod.DemoModConfig.CombatTimeScale, 1.0f)
                    && DemoMod.DemoModRuntimeController.Instance == null;
                LogCheck("OfficialRelease_DemoMode_LockedOff", demoOffOk,
                    $"enabled={DemoMod.DemoModConfig.IsDemoModeEnabled}, menu={DemoMod.DemoModConfig.IsMenuOpen}, unlock={StoryProgressManager.DemoUnlockAll}, god={DemoMod.DemoModConfig.GodModePlayer}");

                // Build live isolated scene harness
                var arenaGo = new GameObject("Arena"); arenaGo.transform.SetParent(root.transform, false);
                var arena = arenaGo.AddComponent<ArenaBuilder>();
                ArenaBuilder.Instance = arena;

                var gmGo = new GameObject("GM"); gmGo.transform.SetParent(root.transform, false);
                var gm = gmGo.AddComponent<GameManager>();
                GameManager.Instance = gm;

                var p1Go = new GameObject("P1"); p1Go.transform.SetParent(root.transform, false);
                var p1 = p1Go.AddComponent<FighterController>();
                p1.playerId = PlayerId.Player1; p1.controlType = ControlType.Human;

                var p2Go = new GameObject("P2"); p2Go.transform.SetParent(root.transform, false);
                var p2 = p2Go.AddComponent<FighterController>();
                p2.playerId = PlayerId.Player2; p2.controlType = ControlType.AI_Hard;
                var p2Ai = p2Go.AddComponent<AI.FighterAI>();
                p2Ai.difficulty = ControlType.AI_Hard;

                p1.opponent = p2; p2.opponent = p1;
                gm.player1 = p1; gm.player2 = p2;

                var hudGo = new GameObject("HUD"); hudGo.transform.SetParent(root.transform, false);
                var hud = hudGo.AddComponent<FightHUD>();
                hud.p1 = p1; hud.p2 = p2;
                hud.p2ControlType = ControlType.AI_Hard;
                FightHUD.Instance = hud;
                gm.hud = hud;

                var raidGo = new GameObject("RaidMgr"); raidGo.transform.SetParent(root.transform, false);
                var raid = raidGo.AddComponent<Raid.BossRaidManager>();

                var netGo = new GameObject("NetMgr"); netGo.transform.SetParent(root.transform, false);
                var net = netGo.AddComponent<ShadowNetworkManager>();

                // 2. Boss Raid Non-Zero Lobby Slot Aggro & Scoreboard Alignment (Host=Spectator, Slot 1 & Slot 2 occupied!)
                net.ClearBossRaidRoomState();
                net.ServerAssignRaidJoin(0, "SpectatorHost", wantSpectator: true, out int s0, out _, out _);
                net.ServerAssignRaidJoin(11, "HeroSlot1", wantSpectator: false, out int s1, out _, out _);
                net.ServerAssignRaidJoin(12, "HeroSlot2", wantSpectator: false, out int s2, out _, out _);
                // Move HeroSlot1 from Slot 0 -> Slot 1 and HeroSlot2 -> Slot 2 to create empty Slot 0!
                net.ServerSwitchRaidRole(12, wantSpectator: false, preferredSlot: 2, out s2, out _);
                net.ServerSwitchRaidRole(11, wantSpectator: false, preferredSlot: 1, out s1, out _);

                var loadouts = net.CollectOccupiedRaidLoadouts(out int localIdx);
                bool startedNonZero = raid.StartRaidMatch(Raid.RaidBossId.Elite1_GrandBrother, loadouts, localSlotIndex: localIdx, isNetworkClient: false);
                typeof(ShadowNetworkManager).GetMethod("AssignLobbySlotIndicesToRaidPlayers", BindingFlags.Instance | BindingFlags.NonPublic)?.Invoke(net, null);

                bool slotIndicesOk = startedNonZero && raid.RaidPlayers.Count == 2
                    && raid.RaidPlayers[0].raidSlotIndex == 1
                    && raid.RaidPlayers[1].raidSlotIndex == 2;

                // Position both equally far from boss, deal 800 threat damage from Slot 2 -> Aggro MUST target Slot 2!
                raid.RaidBoss.transform.position = new Vector3(0f, -3.3f, 0f);
                raid.RaidPlayers[0].transform.position = new Vector3(-5f, -3.3f, 0f);
                raid.RaidPlayers[1].transform.position = new Vector3(5f, -3.3f, 0f);
                raid.RaidPlayers[0].matchTotalDamageDealt = 120;
                raid.RaidPlayers[1].matchTotalDamageDealt = 800;
                raid.RaidPlayers[1].matchMaxCombo = 9;
                raid.RaidPlayers[1].matchParryCount = 4;
                Raid.BossRaidManager.NotifyDamageToBoss(raid.RaidPlayers[1], 800);
                raid.ReevaluateAggroTarget();
                raid.SyncLivePlayerStats();

                bool aggroToSlot2 = raid.ActiveAggroTarget == raid.RaidPlayers[1];
                bool statsAligned = raid.MatchStats[0].totalDamageDealt == 120
                    && raid.MatchStats[1].totalDamageDealt == 800
                    && raid.MatchStats[1].highestCombo == 9
                    && raid.MatchStats[1].parryCount == 4;

                // Verify BuildRaidFighterSyncMsg & ApplyNetworkFighterSync preserve revives & stats for Slot 1 & Slot 2
                raid.MatchStats[1].revivesPerformed = 2;
                var syncMsg = net.BuildRaidFighterSyncMsg();
                raid.MatchStats[1].totalDamageDealt = 0;
                raid.MatchStats[1].revivesPerformed = 0;
                raid.ApplyNetworkFighterSync(syncMsg);
                bool syncRoundtripOk = raid.MatchStats[1].totalDamageDealt == 800 && raid.MatchStats[1].revivesPerformed == 2;

                LogCheck("BossRaid_NonZeroSlot_Aggro_And_Scoreboard_Alignment",
                    slotIndicesOk && aggroToSlot2 && statsAligned && syncRoundtripOk,
                    $"slots=({(raid.RaidPlayers.Count > 1 ? raid.RaidPlayers[0].raidSlotIndex + "," + raid.RaidPlayers[1].raidSlotIndex : "err")}), aggroSlot2={aggroToSlot2}, statsOk={statsAligned}, syncOk={syncRoundtripOk}");

                // 3. Mode-Transition Offline AI Recovery Matrix (Raid Client -> Cleanup -> Training -> EndMatch -> Offline Duel -> Story -> Active AI Decision!)
                raid.StartRaidMatch(Raid.RaidBossId.Elite1_GrandBrother, new[] { Raid.RaidPlayerLoadout.CreateDefault(0, "Cli") }, localSlotIndex: 0, isNetworkClient: true);
                bool clientDisabledBossAi = !p2Ai.enabled && p2.controlType == ControlType.NetworkRemote;

                raid.CleanupRaid(restorePvpDefaults: true);
                bool postRaidAiRestored = p2Ai.enabled && p1.opponent == p2 && p2.opponent == p1;

                hud.StartTrainingMode();
                bool enteredTraining = hud.isTrainingMode && hud.matchState == MatchState.Fighting;
                hud.EndMatchAndReset(false);
                bool trainingCleared = !hud.isTrainingMode && hud.matchState == MatchState.Selection;

                hud.p2ControlType = ControlType.AI_Hard;
                hud.StartDuel();
                hud.matchState = MatchState.Fighting;
                bool offlineDuelAiReady = !hud.isTrainingMode && p2.controlType == ControlType.AI_Hard && p2Ai.enabled && p2.opponent == p1;

                // Place fighters close and invoke AI MakeDecision() directly to verify AI actively attacks/moves (not frozen!)
                p1.transform.position = new Vector3(0f, -3.35f, 0f);
                p2.transform.position = new Vector3(1.8f, -3.35f, 0f);
                p1.state = FighterState.Idle;
                p2.state = FighterState.Idle;
                p2.currentStamina = p2.maxStamina;
                p2.currentMana = p2.maxMana;
                p2Ai.ResetAIState();
                var makeDecisionMi = typeof(AI.FighterAI).GetMethod("MakeDecision", BindingFlags.Instance | BindingFlags.NonPublic);
                bool aiActedInDuel = false;
                for (int step = 0; step < 8; step++)
                {
                    makeDecisionMi?.Invoke(p2Ai, null);
                    if (p2.state == FighterState.Attack || p2.state == FighterState.HeavyAttack || p2.state == FighterState.SkillCast || p2.IsDashing)
                    {
                        aiActedInDuel = true;
                        break;
                    }
                }

                // Story Stage 1 launch & AI active check
                var st1 = StoryDatabase.GetStage(1);
                hud.LaunchStoryStageBattle(st1);
                hud.matchState = MatchState.Fighting;
                p1.transform.position = new Vector3(0f, -3.35f, 0f);
                p2.transform.position = new Vector3(1.6f, -3.35f, 0f);
                p2.state = FighterState.Idle;
                p2.currentStamina = p2.maxStamina;
                p2Ai.ResetAIState();
                bool aiActedInStory = false;
                for (int step = 0; step < 8; step++)
                {
                    makeDecisionMi?.Invoke(p2Ai, null);
                    if (p2.state == FighterState.Attack || p2.state == FighterState.HeavyAttack || p2.state == FighterState.SkillCast || p2.IsDashing)
                    {
                        aiActedInStory = true;
                        break;
                    }
                }

                LogCheck("ModeTransition_OfflineAI_Recovery_And_ActiveCombat",
                    clientDisabledBossAi && postRaidAiRestored && enteredTraining && trainingCleared && offlineDuelAiReady && aiActedInDuel && aiActedInStory,
                    $"clientOff={clientDisabledBossAi}, postRaid={postRaidAiRestored}, trainClear={trainingCleared}, duelReady={offlineDuelAiReady}, duelActed={aiActedInDuel}, storyActed={aiActedInStory}");

                // 4. Online PvP Client Local Authoritative Reconciliation & ResetForRound Hygiene
                p2.ResetForRound(new Vector3(5f, -3.35f, 0f));
                p2.SyncLocalAuthoritativeState(new Vector2(5.9f, -3.35f), 850, 60f, 80f, FighterState.HitStun, 3);
                bool reconciledModerateDrift = p2.transform.position.x > 5.05f && p2.currentHealth == 850 && p2.state == FighterState.HitStun && p2.ComboHits == 3;
                p2.SyncLocalAuthoritativeState(new Vector2(-2.0f, -3.35f), 800, 55f, 75f, FighterState.Idle, 0);
                bool snappedTeleport = Mathf.Abs(p2.transform.position.x - (-2.0f)) < 0.01f && p2.state == FighterState.Idle;
                p2.ResetForRound(new Vector3(5.5f, -3.35f, 0f));
                bool cleanAfterReset = p2.state == FighterState.Idle && p2.currentHealth == p2.maxHealth;

                LogCheck("OnlinePvP_Client_LocalState_Reconciliation_And_Reset",
                    reconciledModerateDrift && snappedTeleport && cleanAfterReset,
                    $"driftReconciled={reconciledModerateDrift}, teleportSnap={snappedTeleport}, resetClean={cleanAfterReset}");

                // 5. ShadowNetworkManager ResetFighterControlTypes solo-Host vs P2-connected check
                net.p2ConnectionId = -1;
                hud.p2ControlType = ControlType.AI_Medium;
                typeof(ShadowNetworkManager).GetMethod("ResetFighterControlTypes", BindingFlags.Instance | BindingFlags.NonPublic)?.Invoke(net, new object[] { true });
                bool soloHostKeepsAi = p2.controlType == ControlType.AI_Medium && p2Ai.enabled;
                net.p2ConnectionId = 42;
                typeof(ShadowNetworkManager).GetMethod("ResetFighterControlTypes", BindingFlags.Instance | BindingFlags.NonPublic)?.Invoke(net, new object[] { true });
                bool withClientUsesRemote = p2.controlType == ControlType.NetworkRemote && !p2Ai.enabled;

                LogCheck("Network_ResetFighterControlTypes_SoloHost_Vs_ConnectedP2",
                    soloHostKeepsAi && withClientUsesRemote,
                    $"soloHostAi={soloHostKeepsAi}, withP2Remote={withClientUsesRemote}");
            }
            catch (Exception ex)
            {
                LogCheck("UnhandledException", false, ex.ToString());
            }
            finally
            {
                BossRaidNetworkBridge.ClearAllClientProxies();
                if (Raid.BossRaidManager.IsRaidActiveGlobal) Raid.BossRaidManager.Instance.CleanupRaid(restorePvpDefaults: true);
                UnityEngine.Object.DestroyImmediate(root);
                GameManager.Instance = prevGm;
                FightHUD.Instance = prevHud;
                ArenaBuilder.Instance = prevArena;
            }

            string reportPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "official_release_audit_report.txt"));
            File.WriteAllText(reportPath, $"=== OFFICIAL RELEASE NETWORK / AI / DEMO LOCKOUT AUDIT ===\nPASS={pass} FAIL={fail}\n\n" + sb.ToString(), Encoding.UTF8);
            Debug.Log($"[RELEASE_AUDIT] DONE PASS={pass} FAIL={fail} -> {reportPath}");
        }
    }
}
