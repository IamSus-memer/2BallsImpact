using System.Collections.Generic;
using UnityEngine;
using ShadowFight2D.Audio;
using ShadowFight2D.Core;
using ShadowFight2D.UI;

namespace ShadowFight2D.DemoMod
{
    /// <summary>
    /// Completely self-contained, auto-bootstrapping Demo / Showcase Mod Controller & Standalone IMGUI Menu.
    /// Lives strictly inside Assets/Scripts/DemoMod/ with zero layout dependencies on FightHUD.
    ///
    /// Hotkeys:
    /// - [F2]  Toggle Mod Menu Modal (works in Menus AND live in-battle!)
    /// - [F3]  Quick-toggle One-Shot Boss during combat (watch all Boss VFX -> press F3 -> finish Boss for Story Cutscene!)
    /// - [F4]  Force Boss Next Phase / Break 1 Raid HP Bar (e.g. jump straight to Final Boss Phase 2 morph!)
    /// - [ESC] Close Mod Menu cleanly if open
    /// </summary>
    public class DemoModRuntimeController : MonoBehaviour
    {
        public static DemoModRuntimeController Instance { get; private set; }

        private Texture2D _backdropTex;
        private Texture2D _panelTex;
        private Texture2D _sectionTex;
        private Texture2D _whiteTex;
        private bool _appliedCustomTimeScale = false;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoBootstrap()
        {
            if (!DemoModConfig.IsDemoModeEnabled) return;
            if (Instance != null) return;
            GameObject go = new GameObject("ShadowFight_DemoModRuntime");
            DontDestroyOnLoad(go);
            Instance = go.AddComponent<DemoModRuntimeController>();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            EnsureTextures();
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                if (_appliedCustomTimeScale && Time.timeScale > 0f)
                {
                    Time.timeScale = 1.0f;
                }
                Instance = null;
            }
            DestroyTex(_backdropTex);
            DestroyTex(_panelTex);
            DestroyTex(_sectionTex);
            DestroyTex(_whiteTex);
        }

        private void EnsureTextures()
        {
            if (_backdropTex == null) _backdropTex = MakeTex(new Color(0.01f, 0.02f, 0.04f, 0.80f));
            if (_panelTex == null) _panelTex = MakeTex(new Color(0.06f, 0.07f, 0.11f, 0.97f));
            if (_sectionTex == null) _sectionTex = MakeTex(new Color(0.10f, 0.12f, 0.18f, 0.92f));
            if (_whiteTex == null) _whiteTex = MakeTex(Color.white);
        }

        private static Texture2D MakeTex(Color c)
        {
            var tex = new Texture2D(2, 2);
            Color[] pix = { c, c, c, c };
            tex.SetPixels(pix);
            tex.Apply();
            return tex;
        }

        private static void DestroyTex(Texture2D tex)
        {
            if (tex == null) return;
            if (Application.isPlaying) Destroy(tex);
            else DestroyImmediate(tex);
        }

        private void Update()
        {
            if (!DemoModConfig.IsDemoModeEnabled) return;
            bool inPrologue = FightHUD.Instance != null && FightHUD.Instance.IsStoryPrologueActive;

            // [F2]: Open / Close Mod Menu anywhere (except during Prologue cutscene)
            if (!inPrologue && InputHelper.IsKeyDown(KeyCode.F2))
            {
                DemoModConfig.ToggleMenu();
                ProceduralAudio.Play(SoundType.MenuClick, 0.75f);
            }

            // [ESC]: Close Mod Menu cleanly (consumes Escape for entire frame regardless of Update() order)
            if (DemoModConfig.IsMenuOpen && InputHelper.IsKeyDown(KeyCode.Escape))
            {
                DemoModConfig.CloseMenuFromEscape();
                ProceduralAudio.Play(SoundType.MenuClick, 0.7f);
            }

            bool inFight = FightHUD.Instance != null && FightHUD.Instance.matchState == MatchState.Fighting;

            // [F3]: Instant toggle One-Shot Boss mid-battle
            if (inFight && DemoModConfig.IsCombatModAllowed && InputHelper.IsKeyDown(KeyCode.F3))
            {
                DemoModConfig.OneShotBoss = !DemoModConfig.OneShotBoss;
                ProceduralAudio.Play(SoundType.MenuClick, 0.8f);
                FightHUD.Instance.ShowBanner(
                    DemoModConfig.OneShotBoss
                        ? "💀 MOD [F3]: ĐÃ BẬT ONE-SHOT BOSS! (Đánh 1 đòn để qua Phase / Kết liễu)"
                        : "MOD [F3]: ĐÃ TẮT ONE-SHOT BOSS",
                    2.6f
                );
            }

            // [F4]: Instant Force Next Phase / Break 1 Raid HP Bar
            if (inFight && DemoModConfig.IsCombatModAllowed && InputHelper.IsKeyDown(KeyCode.F4))
            {
                if (DemoModConfig.ForceBossNextPhaseOrBar())
                {
                    ProceduralAudio.Play(SoundType.MenuClick, 0.85f);
                    FightHUD.Instance.ShowBanner("⚡ MOD [F4]: ĐÃ KÍCH HOẠT CHUYỂN PHASE / HẠ 1 TẦNG MÁU BOSS!", 2.4f);
                }
            }

            // Continuous God Mode HP floor & Infinite Mana/Stamina/0s Cooldowns
            DemoModConfig.ApplyContinuousCombatMods();

            // Safe Combat TimeScale management (never overrides Pause=0f, HitStop, Boss Phase Transition / Bloodmoon Cutscene, or K.O. slow-mo)
            bool cinematicOwnsTime = Story.BossMechanicController.IsAnyBossOwningTimeScale()
                || (GameManager.Instance != null && GameManager.Instance.IsRoundEnding);
            bool wantCustomScale = inFight
                && !cinematicOwnsTime
                && DemoModConfig.IsCombatModAllowed
                && !Mathf.Approximately(DemoModConfig.CombatTimeScale, 1.0f);

            if (wantCustomScale)
            {
                if (Time.timeScale > 0.06f)
                {
                    Time.timeScale = DemoModConfig.CombatTimeScale;
                    _appliedCustomTimeScale = true;
                }
            }
            else if (_appliedCustomTimeScale && !cinematicOwnsTime)
            {
                if (Time.timeScale > 0.06f)
                {
                    Time.timeScale = 1.0f;
                }
                _appliedCustomTimeScale = false;
            }
        }

        private void OnGUI()
        {
            if (!DemoModConfig.IsDemoModeEnabled) return;
            EnsureTextures();
            GUI.depth = -60;

            if (DemoModConfig.IsMenuOpen)
            {
                DrawModMenuModal();
                Event evt = Event.current;
                if (evt != null && (evt.type == EventType.MouseDown || evt.type == EventType.MouseUp || evt.type == EventType.ScrollWheel))
                {
                    evt.Use();
                }
                return;
            }

            // Subtle floating pill in bottom-right corner whenever any Demo Mod is active
            if (DemoModConfig.HasAnyActiveMod)
            {
                DrawActiveModCornerPill();
            }
        }

        private void DrawActiveModCornerPill()
        {
            var tags = new List<string>(5);
            if (DemoModConfig.UnlockAllStoryAndBosses)
                tags.Add(Story.StoryDatabase.IsFinalBossSealed ? "MỞ 20 MÀN" : "MỞ 21 MÀN");
            if (DemoModConfig.UnlockAllWeaponsAndSkills) tags.Add("FULL VŨ KHÍ");
            if (DemoModConfig.IsCombatModAllowed)
            {
                if (DemoModConfig.GodModePlayer) tags.Add("BẤT TỬ");
                if (DemoModConfig.InfiniteResourcesNoCd) tags.Add("VÔ HẠN MANA/CD");
                if (DemoModConfig.OneShotBoss) tags.Add(DemoModConfig.OneShotSkipPhases ? "ONE-SHOT XUYÊN PHASE" : "ONE-SHOT [F3]");
                if (!Mathf.Approximately(DemoModConfig.CombatTimeScale, 1.0f)) tags.Add($"{DemoModConfig.CombatTimeScale:0.0}x");
            }
            if (tags.Count == 0) return;

            string label = $"⚙️ MOD DEMO: {string.Join(" • ", tags)}  [F2]";
            float w = Screen.width;
            float h = Screen.height;
            float pillW = Mathf.Clamp(label.Length * 7.2f + 22f, 220f, Mathf.Min(w * 0.45f, 520f));
            float pillH = 24f;
            Rect r = new Rect(w - pillW - 12f, h - pillH - 8f, pillW, pillH);

            GUI.DrawTexture(r, _panelTex);
            DrawBorder(r, new Color(0.88f, 0.46f, 1.00f, 0.92f), 1.5f);
            GUI.backgroundColor = new Color(0f, 0f, 0f, 0f);
            GUIStyle st = new GUIStyle(GUI.skin.label)
            {
                fontSize = 10,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = new Color(1f, 0.88f, 0.45f) }
            };
            if (GUI.Button(r, label, st))
            {
                DemoModConfig.ToggleMenu();
                ProceduralAudio.Play(SoundType.MenuClick, 0.7f);
            }
            GUI.backgroundColor = Color.white;
        }

        private void DrawModMenuModal()
        {
            float w = Screen.width;
            float h = Screen.height;

            GUI.DrawTexture(new Rect(0f, 0f, w, h), _backdropTex);

            float modalW = Mathf.Clamp(w * 0.56f, 540f, 680f);
            float modalH = Mathf.Min(h - 24f, 595f);
            Rect modal = new Rect((w - modalW) * 0.5f, (h - modalH) * 0.5f, modalW, modalH);

            GUI.DrawTexture(modal, _panelTex);
            DrawBorder(modal, new Color(0.86f, 0.42f, 1.00f, 0.96f), 2.5f);

            float pad = 18f;
            float innerW = modalW - pad * 2f;
            float curY = modal.y + 12f;

            // Header
            GUIStyle titleSt = new GUIStyle(GUI.skin.label)
            {
                fontSize = 19,
                fontStyle = FontStyle.BoldAndItalic,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = new Color(1f, 0.88f, 0.38f) }
            };
            GUI.Label(new Rect(modal.x + pad, curY, innerW, 28f), "⚙️ BẢNG TÙY CHỈNH / MOD DEMO SHOWCASE [F2]", titleSt);
            curY += 27f;

            GUIStyle subSt = new GUIStyle(GUI.skin.label)
            {
                fontSize = 11,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = new Color(0.76f, 0.86f, 0.96f) }
            };
            GUI.Label(new Rect(modal.x + pad, curY, innerW, 18f),
                "Module tách biệt dùng để Demo hiệu ứng Elite/Boss & xem nhanh Cốt Truyện — Tự khóa cứng trong Online PvP!", subSt);
            curY += 22f;

            bool combatAllowed = DemoModConfig.IsCombatModAllowed;
            if (!combatAllowed)
            {
                Rect lockBar = new Rect(modal.x + pad, curY, innerW, 24f);
                GUI.DrawTexture(lockBar, _sectionTex);
                DrawBorder(lockBar, new Color(1f, 0.32f, 0.30f, 0.92f), 1.4f);
                GUI.Label(lockBar, "🔒 ĐANG Ở CHẾ ĐỘ ONLINE — TOÀN BỘ MOD CHIẾN ĐẤU ĐÃ KHÓA AN TOÀN!",
                    new GUIStyle(subSt) { fontStyle = FontStyle.Bold, normal = { textColor = new Color(1f, 0.48f, 0.44f) } });
                curY += 30f;
            }

            // SECTION 1: UNLOCK & SAVE PROTECTION
            float sec1H = 122f;
            Rect sec1 = new Rect(modal.x + pad, curY, innerW, sec1H);
            GUI.DrawTexture(sec1, _sectionTex);
            DrawBorder(sec1, new Color(0.32f, 0.82f, 1f, 0.55f), 1.2f);

            float sy = sec1.y + 6f;
            DrawSectionTitle(new Rect(sec1.x + 10f, sy, sec1.width - 20f, 20f), "1. MỞ KHÓA DEMO & BẢO VỆ FILE SAVE", new Color(0.45f, 0.92f, 1f));
            sy += 24f;

            bool unlockStory = DemoModConfig.UnlockAllStoryAndBosses;
            string unlockLabel = Story.StoryDatabase.IsFinalBossSealed
                ? "🔓 Mở khóa 20 Màn (5 Chương & 5 Elite • Boss Cuối đang phong ấn)"
                : "🔓 Mở khóa toàn bộ 21 Màn, 5 Elite, Boss Cuối & Cốt Truyện 6 Chương";
            if (DrawModToggleRow(new Rect(sec1.x + 10f, sy, sec1.width - 20f, 26f),
                unlockLabel, unlockStory, true))
            {
                DemoModConfig.UnlockAllStoryAndBosses = !unlockStory;
            }
            sy += 30f;

            if (DrawModToggleRow(new Rect(sec1.x + 10f, sy, sec1.width - 20f, 26f),
                "🗡️ Mở khóa toàn bộ 9 Vũ khí & 11 Chiêu thức Elite (trong Story Mode)", DemoModConfig.UnlockAllWeaponsAndSkills, true))
            {
                DemoModConfig.UnlockAllWeaponsAndSkills = !DemoModConfig.UnlockAllWeaponsAndSkills;
            }
            sy += 30f;

            if (DrawModToggleRow(new Rect(sec1.x + 10f, sy, sec1.width - 20f, 26f),
                "🛡️ Bảo vệ File Save thật (Không ghi đè tiến trình Story khi đang bật Mod)", DemoModConfig.ProtectRealSaveWhenModActive, true))
            {
                DemoModConfig.ProtectRealSaveWhenModActive = !DemoModConfig.ProtectRealSaveWhenModActive;
            }

            curY = sec1.yMax + 10f;

            // SECTION 2: COMBAT SHOWCASE MODS
            float sec2H = 186f;
            Rect sec2 = new Rect(modal.x + pad, curY, innerW, sec2H);
            GUI.DrawTexture(sec2, _sectionTex);
            DrawBorder(sec2, new Color(1f, 0.62f, 0.24f, 0.62f), 1.2f);

            sy = sec2.y + 6f;
            DrawSectionTitle(new Rect(sec2.x + 10f, sy, sec2.width - 20f, 20f), "2. MOD CHIẾN ĐẤU SHOWCASE (CHỈ OFFLINE / STORY / SOLO RAID)", new Color(1f, 0.78f, 0.34f));
            sy += 24f;

            if (DrawModToggleRow(new Rect(sec2.x + 10f, sy, sec2.width - 20f, 26f),
                "✨ Người Chơi Bất Tử (God Mode — Giữ nguyên Parry & hiệu ứng chiêu Boss)", DemoModConfig.GodModePlayer, combatAllowed))
            {
                DemoModConfig.GodModePlayer = !DemoModConfig.GodModePlayer;
            }
            sy += 30f;

            if (DrawModToggleRow(new Rect(sec2.x + 10f, sy, sec2.width - 20f, 26f),
                "⚡ Vô Hạn Mana, Thể Lực & Hồi Chiêu 0s (No Cooldown)", DemoModConfig.InfiniteResourcesNoCd, combatAllowed))
            {
                DemoModConfig.InfiniteResourcesNoCd = !DemoModConfig.InfiniteResourcesNoCd;
            }
            sy += 30f;

            if (DrawModToggleRow(new Rect(sec2.x + 10f, sy, sec2.width - 20f, 26f),
                "💀 One-Shot Boss [F3] (Giữ trọn chuyển cảnh Phase 1 → Phase 2 Boss Cuối)", DemoModConfig.OneShotBoss, combatAllowed))
            {
                DemoModConfig.OneShotBoss = !DemoModConfig.OneShotBoss;
            }
            sy += 30f;

            if (DrawModToggleRow(new Rect(sec2.x + 10f, sy, sec2.width - 20f, 26f),
                "⏭️ One-Shot Xuyên Mọi Phase / Thanh Máu (Kết liễu ngay, bỏ qua Phase 2)", DemoModConfig.OneShotSkipPhases, combatAllowed))
            {
                DemoModConfig.OneShotSkipPhases = !DemoModConfig.OneShotSkipPhases;
            }
            sy += 32f;

            // Speed Selector Row (0.5x | 1.0x | 1.5x)
            GUI.enabled = combatAllowed;
            GUI.Label(new Rect(sec2.x + 12f, sy, 185f, 24f), "⏱️ Tốc Độ Trận Đấu:", new GUIStyle(GUI.skin.label) { fontSize = 12, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft, normal = { textColor = Color.white } });
            float spdBtnW = 104f;
            float spdStartX = sec2.xMax - 12f - (spdBtnW * 3f + 12f);
            DrawSpeedBtn(new Rect(spdStartX, sy, spdBtnW, 24f), "0.5x Chậm", 0.5f);
            DrawSpeedBtn(new Rect(spdStartX + spdBtnW + 6f, sy, spdBtnW, 24f), "1.0x Chuẩn", 1.0f);
            DrawSpeedBtn(new Rect(spdStartX + (spdBtnW + 6f) * 2f, sy, spdBtnW, 24f), "1.5x Nhanh", 1.5f);
            GUI.enabled = true;

            curY = sec2.yMax + 10f;

            // SECTION 3: LIVE IN-BATTLE SHOWCASE ACTIONS
            bool inFight = FightHUD.Instance != null && FightHUD.Instance.matchState == MatchState.Fighting;
            float sec3H = 74f;
            Rect sec3 = new Rect(modal.x + pad, curY, innerW, sec3H);
            GUI.DrawTexture(sec3, _sectionTex);
            DrawBorder(sec3, new Color(0.28f, 0.94f, 0.56f, 0.60f), 1.2f);

            DrawSectionTitle(new Rect(sec3.x + 10f, sec3.y + 6f, sec3.width - 20f, 20f), "3. THAO TÁC NHANH TRONG TRẬN (DEMO BOSS & XEM CỐT TRUYỆN)", new Color(0.42f, 1f, 0.66f));

            float actY = sec3.y + 32f;
            float actGap = 8f;
            float actW = (sec3.width - 20f - actGap * 2f) / 3f;
            GUI.enabled = combatAllowed && inFight;

            GUI.backgroundColor = new Color(0.18f, 0.78f, 0.46f);
            if (GUI.Button(new Rect(sec3.x + 10f, actY, actW, 32f), "❤️ Hồi Đầy 100%", new GUIStyle(GUI.skin.button) { fontSize = 11, fontStyle = FontStyle.Bold }))
            {
                ProceduralAudio.Play(SoundType.MenuClick, 0.75f);
                DemoModConfig.HealLocalPlayerFull();
                DemoModConfig.IsMenuOpen = false;
            }

            GUI.backgroundColor = new Color(0.90f, 0.54f, 0.16f);
            if (GUI.Button(new Rect(sec3.x + 10f + actW + actGap, actY, actW, 32f), "⚡ Sang Phase 2 [F4]", new GUIStyle(GUI.skin.button) { fontSize = 11, fontStyle = FontStyle.Bold }))
            {
                ProceduralAudio.Play(SoundType.MenuClick, 0.8f);
                DemoModConfig.ForceBossNextPhaseOrBar();
                DemoModConfig.IsMenuOpen = false;
            }

            GUI.backgroundColor = new Color(0.88f, 0.24f, 0.34f);
            if (GUI.Button(new Rect(sec3.x + 10f + (actW + actGap) * 2f, actY, actW, 32f), "🎬 Kết Liễu Xem Cốt Truyện", new GUIStyle(GUI.skin.button) { fontSize = 11, fontStyle = FontStyle.Bold }))
            {
                ProceduralAudio.Play(SoundType.MenuClick, 0.85f);
                DemoModConfig.InstantFinishBossForStory();
                DemoModConfig.IsMenuOpen = false;
            }
            GUI.enabled = true;
            GUI.backgroundColor = Color.white;

            // FOOTER BUTTONS
            float footY = modal.yMax - 48f;
            float footGap = 12f;
            float footBtnW = (innerW - footGap) * 0.5f;

            GUI.backgroundColor = new Color(0.55f, 0.26f, 0.30f);
            if (GUI.Button(new Rect(modal.x + pad, footY, footBtnW, 36f), "↺ TẮT TOÀN BỘ MOD (VỀ MẶC ĐỊNH)", new GUIStyle(GUI.skin.button) { fontSize = 12, fontStyle = FontStyle.Bold }))
            {
                ProceduralAudio.Play(SoundType.MenuClick, 0.75f);
                DemoModConfig.ResetAllMods();
                FightHUD.Instance?.ShowBanner("ĐÃ TẮT TOÀN BỘ MOD DEMO — QUAY VỀ CHẾ ĐỘ CHUẨN!", 2.4f);
            }

            GUI.backgroundColor = new Color(0.24f, 0.56f, 0.88f);
            if (GUI.Button(new Rect(modal.x + pad + footBtnW + footGap, footY, footBtnW, 36f), "✕ ĐÓNG BẢNG MOD [F2 / ESC]", new GUIStyle(GUI.skin.button) { fontSize = 12, fontStyle = FontStyle.Bold }))
            {
                ProceduralAudio.Play(SoundType.MenuClick, 0.75f);
                DemoModConfig.IsMenuOpen = false;
            }
            GUI.backgroundColor = Color.white;
        }

        private void DrawSectionTitle(Rect r, string text, Color col)
        {
            GUI.Label(r, text, new GUIStyle(GUI.skin.label)
            {
                fontSize = 11,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleLeft,
                normal = { textColor = col }
            });
        }

        private bool DrawModToggleRow(Rect r, string label, bool isOn, bool interactable)
        {
            float btnW = 92f;
            GUI.enabled = interactable;
            GUI.Label(
                new Rect(r.x + 2f, r.y, r.width - btnW - 10f, r.height),
                label,
                new GUIStyle(GUI.skin.label)
                {
                    fontSize = 12,
                    alignment = TextAnchor.MiddleLeft,
                    normal = { textColor = interactable ? Color.white : new Color(0.52f, 0.56f, 0.62f) }
                }
            );

            GUI.backgroundColor = isOn ? new Color(0.16f, 0.84f, 0.44f) : new Color(0.26f, 0.28f, 0.36f);
            bool clicked = GUI.Button(
                new Rect(r.xMax - btnW, r.y, btnW, r.height),
                isOn ? "● ĐANG BẬT" : "○ ĐANG TẮT",
                new GUIStyle(GUI.skin.button) { fontSize = 11, fontStyle = FontStyle.Bold }
            );
            GUI.backgroundColor = Color.white;
            GUI.enabled = true;

            if (clicked)
            {
                ProceduralAudio.Play(SoundType.MenuClick, 0.72f);
            }
            return clicked;
        }

        private void DrawSpeedBtn(Rect r, string label, float scale)
        {
            bool active = Mathf.Approximately(DemoModConfig.CombatTimeScale, scale);
            GUI.backgroundColor = active ? new Color(0.92f, 0.68f, 0.16f) : new Color(0.22f, 0.24f, 0.32f);
            if (GUI.Button(r, label, new GUIStyle(GUI.skin.button) { fontSize = 11, fontStyle = FontStyle.Bold }))
            {
                DemoModConfig.CombatTimeScale = scale;
                ProceduralAudio.Play(SoundType.MenuClick, 0.7f);
            }
            GUI.backgroundColor = Color.white;
        }

        private void DrawBorder(Rect r, Color col, float t)
        {
            GUI.color = col;
            GUI.DrawTexture(new Rect(r.x, r.y, r.width, t), _whiteTex);
            GUI.DrawTexture(new Rect(r.x, r.yMax - t, r.width, t), _whiteTex);
            GUI.DrawTexture(new Rect(r.x, r.y, t, r.height), _whiteTex);
            GUI.DrawTexture(new Rect(r.xMax - t, r.y, t, r.height), _whiteTex);
            GUI.color = Color.white;
        }
    }
}
