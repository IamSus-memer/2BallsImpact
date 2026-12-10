using System.Collections.Generic;
using UnityEngine;
using ShadowFight2D.Core;
using ShadowFight2D.Weapons;
using ShadowFight2D.Skills;
using ShadowFight2D.Audio;
using ShadowFight2D.VFX;
using ShadowFight2D.Story;

namespace ShadowFight2D.UI
{
    public enum StoryModalType
    {
        None = 0,
        IntroDialogue = 1,
        VictoryDialogue = 2,
        DefeatTaunt = 3,
        PrologueCutscene = 4
    }

    public partial class FightHUD
    {
        // Story Mode public state (consumed by Step 5+ battle flow)
        public bool isStoryModeMatch = false;
        public StoryStageDef activeStoryStage = null;
        public int selectedStoryStageNumber = 1;

        // Story UI internal navigation state
        private int _selectedStoryChapterIndex = 1; // 1..6
        private Vector2 _storyChapterListScroll = Vector2.zero;
        private Vector2 _storyDetailScroll = Vector2.zero;
        private Vector2 _storyModalScroll = Vector2.zero;

        // Active modal state
        private StoryModalType _activeStoryModal = StoryModalType.None;
        private StoryStageDef _modalStoryStage = null;
        private StoryCompletionResult _modalCompletionResult;
        private int _modalDialogueLineIndex = 0;
        private string _modalDefeatTauntText = "";
        private bool _modalDefeatedInPhase2 = false;

        // Animated Story Prologue Cutscene runtime state
        private int _prologueSlideIndex = 0;
        private float _prologueSlideElapsed = 0f;
        private float _prologueTotalElapsed = 0f;
        private float _prologueFlashAlpha = 0f;
        private int _prologueRevealedChars = 0;
        private int _prologueLastTickChar = 0;

        public bool IsStoryPrologueActive => _activeStoryModal == StoryModalType.PrologueCutscene;

        public void OpenStoryPrologueCutscene()
        {
            _activeStoryModal = StoryModalType.PrologueCutscene;
            _prologueSlideIndex = 0;
            _prologueSlideElapsed = 0f;
            _prologueTotalElapsed = 0f;
            _prologueFlashAlpha = 0.45f;
            _prologueRevealedChars = 0;
            _prologueLastTickChar = 0;
            ProceduralAudio.Play(SoundType.KO_Gong, 0.72f, 0.82f);
        }

        private void AdvanceStoryPrologueSlide()
        {
            StoryPrologueSlide[] slides = StoryDatabase.GetPrologueSlides();
            if (slides == null || slides.Length == 0)
            {
                FinishStoryPrologueCutscene();
                return;
            }

            StoryPrologueSlide cur = slides[Mathf.Clamp(_prologueSlideIndex, 0, slides.Length - 1)];
            int totalChars = cur.bodyText != null ? cur.bodyText.Length : 0;

            // If still typing out current slide, first tap reveals the full slide cleanly
            if (_prologueRevealedChars < totalChars)
            {
                _prologueRevealedChars = totalChars;
                ProceduralAudio.Play(SoundType.MenuClick, 0.65f, 0.95f);
                return;
            }

            _prologueSlideIndex++;
            if (_prologueSlideIndex >= slides.Length)
            {
                FinishStoryPrologueCutscene();
                return;
            }

            _prologueSlideElapsed = 0f;
            _prologueRevealedChars = 0;
            _prologueLastTickChar = 0;

            // Signature dramatic audio + flash beat per slide
            if (_prologueSlideIndex == 1)
            {
                _prologueFlashAlpha = 0.82f;
                ProceduralAudio.Play(SoundType.BloodmoonPulse, 0.90f, 0.92f);
                ProceduralAudio.Play(SoundType.HitSlash, 0.80f, 0.78f);
            }
            else if (_prologueSlideIndex == 2)
            {
                _prologueFlashAlpha = 0.48f;
                ProceduralAudio.Play(SoundType.KO_Gong, 0.78f, 0.74f);
            }
            else if (_prologueSlideIndex == 3)
            {
                _prologueFlashAlpha = 0.55f;
                ProceduralAudio.Play(SoundType.WindCyclone, 0.70f, 1.05f);
                ProceduralAudio.Play(SoundType.FightBell, 0.65f, 0.92f);
            }
        }

        private void FinishStoryPrologueCutscene()
        {
            StoryProgressManager.MarkPrologueSeen();
            _activeStoryModal = StoryModalType.None;
            ProceduralAudio.Play(SoundType.FightBell, 0.72f, 1.0f);
        }

        private void UpdateStoryPrologueCutscene(float unscaledDt)
        {
            if (_activeStoryModal != StoryModalType.PrologueCutscene) return;

            StoryPrologueSlide[] slides = StoryDatabase.GetPrologueSlides();
            if (slides == null || slides.Length == 0)
            {
                FinishStoryPrologueCutscene();
                return;
            }

            _prologueSlideElapsed += unscaledDt;
            _prologueTotalElapsed += unscaledDt;
            if (_prologueFlashAlpha > 0f)
            {
                _prologueFlashAlpha = Mathf.Max(0f, _prologueFlashAlpha - unscaledDt * 1.45f);
            }

            StoryPrologueSlide cur = slides[Mathf.Clamp(_prologueSlideIndex, 0, slides.Length - 1)];
            int totalChars = cur.bodyText != null ? cur.bodyText.Length : 0;
            if (_prologueRevealedChars < totalChars)
            {
                int nextChars = Mathf.Min(totalChars, Mathf.FloorToInt(_prologueSlideElapsed * 42f));
                if (nextChars > _prologueRevealedChars)
                {
                    _prologueRevealedChars = nextChars;
                    if (_prologueRevealedChars - _prologueLastTickChar >= 4)
                    {
                        _prologueLastTickChar = _prologueRevealedChars;
                        ProceduralAudio.Play(SoundType.TypewriterTick, 0.35f, 1.0f);
                    }
                }
            }

            if (InputHelper.IsKeyDown(KeyCode.Space) || InputHelper.IsKeyDown(KeyCode.Return))
            {
                AdvanceStoryPrologueSlide();
            }
        }

        // Cinematic screen-edge flash for Final Boss heavy/ultimate impacts
        private Color _bossImpactFlashColor = Color.clear;
        private float _bossImpactFlashTimer = 0f;
        private float _bossImpactFlashDuration = 0.30f;

        // 2.8s Boss Phase Transition Cinematic Overlay (Letterbox + Dark Storm Wash + Fullscreen Flash)
        private float _phaseCinematicLetterboxTarget = 0f;
        private float _phaseCinematicLetterboxCurrent = 0f;
        private string _phaseCinematicTitle = "";
        private string _phaseCinematicSubtitle = "";
        private Color _phaseCinematicAccent = new Color(0.95f, 0.16f, 0.48f);
        private float _fullscreenFlashTimer = 0f;
        private float _fullscreenFlashDuration = 0.45f;
        private Color _fullscreenFlashColor = Color.white;

        // Sequential Visual Novel / RPG Dialogue typewriter & phase state (V2)
        private float _dialogueLineElapsed = 0f;
        private int _dialogueRevealedChars = 0;
        private int _dialogueLastTickChar = 0;
        private bool _victoryDialogueDoneShowingRewards = false;
        private Texture2D _vnDarkTranslucentTex;
        private Texture2D _vnNameplateTex;
        private Texture2D _bloodmoonCornerFogTex;
        private Texture2D _bloodmoonFullFogTex;

        public bool IsPhaseCinematicActive => _phaseCinematicLetterboxTarget > 0.01f || _phaseCinematicLetterboxCurrent > 0.01f;

        private void EnsureVisualNovelTextures()
        {
            if (_vnDarkTranslucentTex == null)
            {
                _vnDarkTranslucentTex = new Texture2D(1, 1);
                _vnDarkTranslucentTex.SetPixel(0, 0, new Color(0.03f, 0.045f, 0.085f, 0.90f));
                _vnDarkTranslucentTex.Apply();
            }
            if (_vnNameplateTex == null)
            {
                _vnNameplateTex = new Texture2D(1, 1);
                _vnNameplateTex.SetPixel(0, 0, new Color(0.06f, 0.085f, 0.15f, 0.96f));
                _vnNameplateTex.Apply();
            }
        }

        private static float SampleTileableNoise(float u, float v, float scale, float offsetX, float offsetY)
        {
            float a = Mathf.PerlinNoise(u * scale + offsetX, v * scale + offsetY);
            float b = Mathf.PerlinNoise((u - 1f) * scale + offsetX, v * scale + offsetY);
            float c = Mathf.PerlinNoise(u * scale + offsetX, (v - 1f) * scale + offsetY);
            float d = Mathf.PerlinNoise((u - 1f) * scale + offsetX, (v - 1f) * scale + offsetY);
            float ab = Mathf.Lerp(a, b, u);
            float cd = Mathf.Lerp(c, d, u);
            return Mathf.Lerp(ab, cd, v);
        }

        private void EnsureBloodmoonFogTextures()
        {
            if (_bloodmoonCornerFogTex == null)
            {
                const int size = 128;
                _bloodmoonCornerFogTex = new Texture2D(size, size, TextureFormat.RGBA32, false);
                _bloodmoonCornerFogTex.wrapMode = TextureWrapMode.Clamp;
                _bloodmoonCornerFogTex.filterMode = FilterMode.Bilinear;
                Color[] pixels = new Color[size * size];
                for (int y = 0; y < size; y++)
                {
                    float ny = 1f - (y / (float)(size - 1));
                    for (int x = 0; x < size; x++)
                    {
                        float nx = x / (float)(size - 1);
                        float dist = Mathf.Sqrt(nx * nx + ny * ny);
                        float falloff = Mathf.Pow(Mathf.Clamp01(1f - dist / 1.05f), 1.4f);
                        float n1 = Mathf.PerlinNoise(nx * 4.2f + 1.3f, ny * 4.2f + 2.7f);
                        float n2 = Mathf.PerlinNoise(nx * 9.5f + 5.1f, ny * 9.5f + 8.4f);
                        float wisp = Mathf.Lerp(0.55f, 1.15f, n1 * 0.68f + n2 * 0.32f);
                        float alpha = Mathf.Clamp01(falloff * wisp);
                        pixels[y * size + x] = new Color(
                            0.52f + 0.16f * n2,
                            0.14f + 0.12f * n2,
                            0.17f + 0.13f * n2,
                            alpha);
                    }
                }
                _bloodmoonCornerFogTex.SetPixels(pixels);
                _bloodmoonCornerFogTex.Apply();
            }

            if (_bloodmoonFullFogTex == null)
            {
                const int size = 128;
                _bloodmoonFullFogTex = new Texture2D(size, size, TextureFormat.RGBA32, false);
                _bloodmoonFullFogTex.wrapMode = TextureWrapMode.Repeat;
                _bloodmoonFullFogTex.filterMode = FilterMode.Bilinear;
                Color[] pixels = new Color[size * size];
                for (int y = 0; y < size; y++)
                {
                    float v = y / (float)size;
                    for (int x = 0; x < size; x++)
                    {
                        float u = x / (float)size;
                        float n1 = SampleTileableNoise(u, v, 4.0f, 1.7f, 3.1f);
                        float n2 = SampleTileableNoise(u, v, 8.0f, 7.3f, 5.9f);
                        float fog = Mathf.Clamp01(n1 * 0.65f + n2 * 0.35f);
                        pixels[y * size + x] = new Color(
                            0.48f + 0.24f * fog,
                            0.24f + 0.16f * fog,
                            0.28f + 0.18f * fog,
                            Mathf.Lerp(0.55f, 1.0f, fog));
                    }
                }
                _bloodmoonFullFogTex.SetPixels(pixels);
                _bloodmoonFullFogTex.Apply();
            }
        }

        private void DrawBloodmoonFogOverlay(float w, float h, BossMechanicController bmc)
        {
            if (bmc == null || !bmc.bloodmoonDomainActive)
                return;

            EnsureBloodmoonFogTextures();

            // Subtle Bloodmoon crimson atmospheric tint
            GUI.color = new Color(0.54f, 0.012f, 0.012f, 0.12f);
            GUI.DrawTexture(new Rect(0f, 0f, w, h), _whiteTex);

            // Persistent 4-corner drifting fog while Boss < 50% HP
            float t = Time.unscaledTime;
            float pulse = 0.88f + 0.12f * Mathf.Sin(t * 1.9f);
            float sway = Mathf.Sin(t * 1.3f) * w * 0.015f;
            float fogW = w * 0.36f + sway;
            float fogH = h * 0.40f + sway * 0.6f;

            GUI.color = new Color(1f, 1f, 1f, 0.92f * pulse);
            GUI.DrawTextureWithTexCoords(new Rect(0f, 0f, fogW, fogH), _bloodmoonCornerFogTex, new Rect(0f, 0f, 1f, 1f));
            GUI.DrawTextureWithTexCoords(new Rect(w - fogW, 0f, fogW, fogH), _bloodmoonCornerFogTex, new Rect(1f, 0f, -1f, 1f));
            GUI.DrawTextureWithTexCoords(new Rect(0f, h - fogH, fogW, fogH), _bloodmoonCornerFogTex, new Rect(0f, 1f, 1f, -1f));
            GUI.DrawTextureWithTexCoords(new Rect(w - fogW, h - fogH, fogW, fogH), _bloodmoonCornerFogTex, new Rect(1f, 1f, -1f, -1f));

            float innerW = fogW * 0.68f;
            float innerH = fogH * 0.68f;
            GUI.color = new Color(0.85f, 0.72f, 0.75f, 0.78f);
            GUI.DrawTextureWithTexCoords(new Rect(0f, 0f, innerW, innerH), _bloodmoonCornerFogTex, new Rect(0f, 0f, 1f, 1f));
            GUI.DrawTextureWithTexCoords(new Rect(w - innerW, 0f, innerW, innerH), _bloodmoonCornerFogTex, new Rect(1f, 0f, -1f, 1f));
            GUI.DrawTextureWithTexCoords(new Rect(0f, h - innerH, innerW, innerH), _bloodmoonCornerFogTex, new Rect(0f, 1f, 1f, -1f));
            GUI.DrawTextureWithTexCoords(new Rect(w - innerW, h - innerH, innerW, innerH), _bloodmoonCornerFogTex, new Rect(1f, 1f, -1f, -1f));

            // Periodic 1s full-screen dense fog causing complete blindness every ~5s
            if (bmc.isBloodmoonBlindFogActive && bmc.bloodmoonBlindFogAlpha > 0.005f)
            {
                float a = Mathf.Clamp01(bmc.bloodmoonBlindFogAlpha);
                Rect fullRect = new Rect(0f, 0f, w, h);

                GUI.color = new Color(0.26f, 0.12f, 0.14f, a);
                GUI.DrawTexture(fullRect, _whiteTex);

                GUI.color = new Color(0.88f, 0.76f, 0.78f, a * 0.85f);
                GUI.DrawTextureWithTexCoords(fullRect, _bloodmoonFullFogTex, new Rect(t * 0.16f, t * 0.07f, 1.6f, 1.0f));

                GUI.color = new Color(1f, 0.88f, 0.90f, a * 0.65f);
                GUI.DrawTextureWithTexCoords(fullRect, _bloodmoonFullFogTex, new Rect(-t * 0.11f + 0.35f, -t * 0.05f + 0.25f, 1.2f, 0.85f));
            }

            GUI.color = Color.white;
        }

        private Color ResolveEnemyDialogueAccentColor(StoryStageDef stage, StoryChapterInfo ch, bool isVictory)
        {
            if (stage == null) return ch != null ? ch.accentColor : new Color(1f, 0.65f, 0.25f);
            if (stage.isMultiPhaseBoss || stage.chapterIndex >= 6)
            {
                // Phase 1 Intro: Imperial Gold; Phase 2 Victory: Void Crimson-Magenta (Zero-Spoiler!)
                return isVictory ? new Color(0.96f, 0.16f, 0.48f) : new Color(1.00f, 0.84f, 0.24f);
            }
            if (stage.useCustomThemeColor)
            {
                return stage.enemyThemeColor;
            }
            switch (stage.chapterIndex)
            {
                case 1: return new Color(0.31f, 0.89f, 0.93f); // Jade Waterfall
                case 2: return new Color(0.94f, 0.14f, 0.22f); // Bloodmoon Crimson
                case 3: return new Color(1.00f, 0.42f, 0.10f); // Volcanic Forge Orange
                case 4: return new Color(0.00f, 0.90f, 1.00f); // Cyber Neon Cyan
                case 5: return new Color(0.65f, 0.51f, 1.00f); // Astral Violet-Starlight
                default: return ch != null ? ch.accentColor : new Color(1f, 0.82f, 0.28f);
            }
        }

        private string ResolveDialoguePortraitKey(StoryStageDef stage, bool isPlayerSpeaker, string speakerName = "", bool forcePhase2 = false)
        {
            if (isPlayerSpeaker) return "portrait_hero";
            if (stage == null) return "portrait_creep_ch1";
            if (stage.kind == StoryStageKind.Creep)
            {
                return $"portrait_creep_ch{Mathf.Clamp(stage.chapterIndex, 1, 5)}";
            }
            if (stage.kind == StoryStageKind.FinalBoss || stage.chapterIndex >= 6)
            {
                bool p2 = forcePhase2 || (!string.IsNullOrEmpty(speakerName) && speakerName.Contains("Hỗn Mang"));
                return p2 ? "portrait_boss_p2" : "portrait_boss_p1";
            }
            switch (stage.chapterIndex)
            {
                case 1: return "portrait_elite1";
                case 2: return "portrait_elite2";
                case 3: return "portrait_elite3";
                case 4: return "portrait_elite4";
                default: return "portrait_elite5";
            }
        }

        private void AdvanceSequentialDialogue(bool isVictory)
        {
            StoryStageDef stage = _modalStoryStage;
            if (stage == null) return;
            StoryDialogueLine[] lines = isVictory ? stage.victoryDialogue : stage.introDialogue;
            int totalLines = lines != null ? lines.Length : 0;

            if (totalLines > 0 && _modalDialogueLineIndex < totalLines)
            {
                string fullText = lines[_modalDialogueLineIndex].text ?? "";
                if (_dialogueRevealedChars < fullText.Length)
                {
                    _dialogueRevealedChars = fullText.Length;
                    ProceduralAudio.Play(SoundType.MenuClick, 0.55f, 1.0f);
                    return;
                }
            }

            if (_modalDialogueLineIndex < totalLines - 1)
            {
                _modalDialogueLineIndex++;
                _dialogueLineElapsed = 0f;
                _dialogueRevealedChars = 0;
                _dialogueLastTickChar = 0;
                ProceduralAudio.Play(SoundType.MenuClick, 0.65f, 1.05f);
            }
            else
            {
                ProceduralAudio.Play(SoundType.MenuClick, 0.85f, 1.0f);
                if (!isVictory)
                {
                    LaunchStoryStageBattle(stage);
                }
                else
                {
                    _victoryDialogueDoneShowingRewards = true;
                }
            }
        }

        private void UpdateSequentialDialogueTypewriter(float unscaledDt)
        {
            if (_modalStoryStage == null) return;
            bool isIntro = _activeStoryModal == StoryModalType.IntroDialogue;
            bool isVictoryDialog = _activeStoryModal == StoryModalType.VictoryDialogue && !_victoryDialogueDoneShowingRewards;
            if (!isIntro && !isVictoryDialog) return;

            StoryDialogueLine[] lines = isVictoryDialog ? _modalStoryStage.victoryDialogue : _modalStoryStage.introDialogue;
            int totalLines = lines != null ? lines.Length : 0;

            if (totalLines > 0)
            {
                int idx = Mathf.Clamp(_modalDialogueLineIndex, 0, totalLines - 1);
                string fullText = lines[idx].text ?? "";
                _dialogueLineElapsed += unscaledDt;
                if (_dialogueRevealedChars < fullText.Length)
                {
                    int nextChars = Mathf.Min(fullText.Length, Mathf.FloorToInt(_dialogueLineElapsed * 52f));
                    if (nextChars > _dialogueRevealedChars)
                    {
                        _dialogueRevealedChars = nextChars;
                        if (_dialogueRevealedChars - _dialogueLastTickChar >= 4)
                        {
                            _dialogueLastTickChar = _dialogueRevealedChars;
                            ProceduralAudio.Play(SoundType.TypewriterTick, 0.30f, 1.05f);
                        }
                    }
                }
            }

            if (InputHelper.IsKeyDown(KeyCode.Space) || InputHelper.IsKeyDown(KeyCode.Return))
            {
                AdvanceSequentialDialogue(isVictoryDialog);
            }
            else if (InputHelper.IsKeyDown(KeyCode.Escape) && isVictoryDialog)
            {
                ProceduralAudio.Play(SoundType.MenuClick, 0.75f);
                _victoryDialogueDoneShowingRewards = true;
            }
        }

        public void SetPhaseCinematicOverlay(bool active, string title = "", string subtitle = "", Color? accent = null)
        {
            _phaseCinematicLetterboxTarget = active ? 1f : 0f;
            if (active)
            {
                _phaseCinematicTitle = title ?? "";
                _phaseCinematicSubtitle = subtitle ?? "";
                if (accent.HasValue) _phaseCinematicAccent = accent.Value;
            }
        }

        public void TriggerFullscreenCinematicFlash(Color color, float duration = 0.48f)
        {
            _fullscreenFlashColor = color;
            _fullscreenFlashDuration = Mathf.Max(0.12f, duration);
            _fullscreenFlashTimer = _fullscreenFlashDuration;
        }

        public void TriggerBossImpactFlash(Color color, float duration = 0.30f)
        {
            _bossImpactFlashColor = color;
            _bossImpactFlashDuration = Mathf.Max(0.10f, duration);
            _bossImpactFlashTimer = _bossImpactFlashDuration;
        }

        private void UpdateBossImpactFlash(float dt)
        {
            if (_bossImpactFlashTimer > 0f)
            {
                _bossImpactFlashTimer = Mathf.Max(0f, _bossImpactFlashTimer - dt);
            }
            if (_fullscreenFlashTimer > 0f)
            {
                _fullscreenFlashTimer = Mathf.Max(0f, _fullscreenFlashTimer - dt);
            }
            float letterboxSpeed = _phaseCinematicLetterboxTarget > _phaseCinematicLetterboxCurrent ? 4.8f : 3.2f;
            _phaseCinematicLetterboxCurrent = Mathf.MoveTowards(_phaseCinematicLetterboxCurrent, _phaseCinematicLetterboxTarget, dt * letterboxSpeed);
            UpdateSequentialDialogueTypewriter(dt);
        }

        public bool HasActiveStoryModal => _activeStoryModal != StoryModalType.None;

        /// <summary>
        /// <summary>
        /// Shared top header for the Offline hub (3 Tabs: Free Battle/Bot/Training | Story Mode 21 Stages | Boss Raid Solo 1P).
        /// </summary>
        private void DrawOfflineHubHeader(bool isStoryTab)
        {
            DrawOfflineHubHeader(isStoryTab ? 1 : 0);
        }

        private void DrawOfflineHubHeader(int activeOfflineTab)
        {
            float w = Screen.width;
            float headerY = 6f;
            float backBtnW = Mathf.Clamp(w * 0.105f, 122f, 146f);
            bool isStoryTab = (activeOfflineTab == 1);

            GUI.backgroundColor = new Color(0.3f, 0.35f, 0.45f);
            if (GUI.Button(new Rect(14f, headerY + 4f, backBtnW, 34f), new GUIContent("  MENU CHÍNH", CustomGameIcons.BackIcon), new GUIStyle(_buttonStyle) { fontSize = 12, fontStyle = FontStyle.Bold }))
            {
                ProceduralAudio.Play(SoundType.MenuClick, 0.7f);
                if (activeOfflineTab == 2)
                {
                    LeaveBossRaidLobbyToMainMenu();
                }
                else
                {
                    currentMenuMode = GameMenuMode.MainMenu;
                }
            }
            GUI.backgroundColor = Color.white;

            // Center 3-Tab Switcher inside Offline Mode: Free Battle/Bot/Training | Story 21 Stages | Boss Raid Solo 1P
            float rightReserve = isStoryTab ? (Mathf.Clamp(w * 0.135f, 152f, 185f) + 22f) : 22f;
            float leftReserve = backBtnW + 22f;
            float availW = Mathf.Max(540f, w - leftReserve - rightReserve);
            float tabGap = 8f;
            float tabW = Mathf.Clamp((availW - tabGap * 2f) / 3f, 174f, 285f);
            float totalTabsW = tabW * 3f + tabGap * 2f;
            float tabStartX = Mathf.Clamp((w - totalTabsW) * 0.5f, leftReserve, w - rightReserve - totalTabsW);
            int tabFont = w < 1380f ? 11 : 12;

            // Tab 0: Free Battle / Bot / Training
            Rect freeTabRect = new Rect(tabStartX, headerY + 3f, tabW, 36f);
            GUI.backgroundColor = (activeOfflineTab == 0) ? new Color(1f, 0.48f, 0.20f) : new Color(0.16f, 0.19f, 0.26f);
            GUIStyle tabStyle0 = new GUIStyle(_buttonStyle)
            {
                fontSize = tabFont,
                fontStyle = (activeOfflineTab == 0) ? FontStyle.Bold : FontStyle.Normal
            };
            if (GUI.Button(freeTabRect, new GUIContent("  ĐẤU TỰ DO / BOT / TRAINING", CustomGameIcons.OfflineLogo), tabStyle0))
            {
                if (activeOfflineTab != 0)
                {
                    ProceduralAudio.Play(SoundType.MenuClick, 0.75f);
                    if (_raidPreviewDummy3 != null) _raidPreviewDummy3.gameObject.SetActive(false);
                    currentMenuMode = GameMenuMode.OfflineSetup;
                    RestoreStandardFighterDefaults();
                    SanitizePvPLoadouts();
                    if (Arena.ArenaBuilder.Instance != null && FighterCustomization.IsStoryOnlyArena(Arena.ArenaBuilder.Instance.currentArenaType))
                    {
                        Arena.ArenaBuilder.Instance.RebuildArena(activeMatchArena);
                    }
                    ApplyPreviewToFighters(false);
                }
            }
            if (activeOfflineTab == 0) DrawNeonBorder(freeTabRect, new Color(1f, 0.65f, 0.28f), 2f);

            // Tab 1: Story Mode (21 Stages)
            Rect storyTabRect = new Rect(tabStartX + tabW + tabGap, headerY + 3f, tabW, 36f);
            GUI.backgroundColor = (activeOfflineTab == 1) ? new Color(0.95f, 0.75f, 0.18f) : new Color(0.16f, 0.19f, 0.26f);
            GUIStyle tabStyle1 = new GUIStyle(_buttonStyle)
            {
                fontSize = tabFont,
                fontStyle = (activeOfflineTab == 1) ? FontStyle.Bold : FontStyle.Normal
            };
            string storyTabText = StoryDatabase.IsFinalBossSealed ? "  CỐT TRUYỆN (20 MÀN)" : "  CỐT TRUYỆN (21 MÀN)";
            if (GUI.Button(storyTabRect, new GUIContent(storyTabText, CustomGameIcons.CrownIcon), tabStyle1))
            {
                if (activeOfflineTab != 1)
                {
                    ProceduralAudio.Play(SoundType.MenuClick, 0.75f);
                    if (_raidPreviewDummy3 != null) _raidPreviewDummy3.gameObject.SetActive(false);
                    currentMenuMode = GameMenuMode.StoryModeSetup;
                    EnsureValidStorySelection();
                    SanitizeStoryPlayerLoadout();
                    ApplyPreviewToFighters(false);
                    if (!StoryProgressManager.HasSeenPrologue)
                    {
                        OpenStoryPrologueCutscene();
                    }
                }
            }
            if (activeOfflineTab == 1) DrawNeonBorder(storyTabRect, new Color(1f, 0.88f, 0.34f), 2f);

            // Tab 2: Boss Raid Solo (1P)
            Rect raidTabRect = new Rect(tabStartX + (tabW + tabGap) * 2f, headerY + 3f, tabW, 36f);
            GUI.backgroundColor = (activeOfflineTab == 2) ? new Color(0.94f, 0.32f, 0.24f) : new Color(0.16f, 0.19f, 0.26f);
            GUIStyle tabStyle2 = new GUIStyle(_buttonStyle)
            {
                fontSize = tabFont,
                fontStyle = (activeOfflineTab == 2) ? FontStyle.Bold : FontStyle.Normal
            };
            if (GUI.Button(raidTabRect, new GUIContent("  BOSS RAID SOLO (1P)", CustomGameIcons.FightIcon), tabStyle2))
            {
                if (activeOfflineTab != 2)
                {
                    ProceduralAudio.Play(SoundType.MenuClick, 0.8f);
                    EnterBossRaidLobbyScreen(fromOnlineHub: false);
                }
            }
            if (activeOfflineTab == 2) DrawNeonBorder(raidTabRect, new Color(1f, 0.56f, 0.34f), 2f);
            GUI.backgroundColor = Color.white;

            // Top-right Demo Unlock button on Story tab (hidden in official public release)
            if (isStoryTab && DemoMod.DemoModConfig.IsDemoModeEnabled)
            {
                float demoW = Mathf.Clamp(w * 0.135f, 152f, 185f);
                Rect demoRect = new Rect(w - demoW - 14f, headerY + 4f, demoW, 34f);
                bool demoOn = StoryProgressManager.DemoUnlockAll;
                GUI.backgroundColor = demoOn ? new Color(0.18f, 0.78f, 0.42f) : new Color(0.45f, 0.26f, 0.68f);
                string demoText = demoOn ? "✓ DEMO: ĐÃ MỞ HẾT" : "🔓 MỞ KHÓA DEMO";
                if (GUI.Button(demoRect, demoText, new GUIStyle(_buttonStyle) { fontSize = 11, fontStyle = FontStyle.Bold }))
                {
                    StoryProgressManager.DemoUnlockAll = !StoryProgressManager.DemoUnlockAll;
                    ProceduralAudio.Play(SoundType.MenuClick, 0.8f);
                    EnsureValidStorySelection();
                    SanitizeStoryPlayerLoadout();
                    ShowBanner(
                        StoryProgressManager.DemoUnlockAll
                            ? (StoryDatabase.IsFinalBossSealed
                                ? "ĐÃ BẬT CHẾ ĐỘ DEMO: MỞ 20 MÀN & 5 BỘ ELITE (BOSS CUỐI ĐANG PHONG ẤN)!"
                                : "ĐÃ BẬT CHẾ ĐỘ DEMO: MỞ TOÀN BỘ 21 MÀN, CỐT TRUYỆN & 5 BỘ ELITE!")
                            : "ĐÃ TẮT CHẾ ĐỘ DEMO: QUAY VỀ TIẾN ĐỘ LƯU THỰC TẾ",
                        2.5f
                    );
                }
                DrawNeonBorder(demoRect, demoOn ? new Color(0.45f, 1f, 0.65f) : new Color(0.78f, 0.52f, 1f), 1.5f);
                GUI.backgroundColor = Color.white;
            }
        }

        private void EnsureValidStorySelection()
        {
            _selectedStoryChapterIndex = Mathf.Clamp(_selectedStoryChapterIndex, 1, StoryDatabase.TOTAL_CHAPTERS);
            if (!StoryProgressManager.IsChapterVisible(_selectedStoryChapterIndex))
            {
                _selectedStoryChapterIndex = 1;
            }

            StoryStageDef curStage = StoryDatabase.GetStage(selectedStoryStageNumber);
            if (curStage == null || curStage.chapterIndex != _selectedStoryChapterIndex || !StoryProgressManager.IsStageUnlocked(curStage.stageNumber))
            {
                List<StoryStageDef> chapterStages = StoryDatabase.GetStagesForChapter(_selectedStoryChapterIndex);
                selectedStoryStageNumber = chapterStages.Count > 0 ? chapterStages[0].stageNumber : 1;
                for (int i = chapterStages.Count - 1; i >= 0; i--)
                {
                    if (StoryProgressManager.IsStageUnlocked(chapterStages[i].stageNumber))
                    {
                        selectedStoryStageNumber = chapterStages[i].stageNumber;
                        break;
                    }
                }
            }
        }

        private void DrawStoryModeSetupScreen()
        {
            float w = Screen.width;
            float h = Screen.height;

            GUI.DrawTexture(new Rect(0, 0, w, h), _darkTex);
            DrawOfflineHubHeader(isStoryTab: true);

            EnsureValidStorySelection();

            // Progress subtitle strip
            int cleared = StoryProgressManager.HighestClearedStage;
            int totalPlayableStages = StoryDatabase.EffectivePlayableStages;
            string progressLine = StoryProgressManager.DemoUnlockAll
                ? (StoryDatabase.IsFinalBossSealed
                    ? $"TIẾN ĐỘ: {cleared}/{totalPlayableStages} MÀN  •  [CHẾ ĐỘ DEMO ĐANG BẬT — TỰ DO TRẢI NGHIỆM 20 MÀN & 5 BỘ ELITE • CHƯƠNG CUỐI ĐANG PHONG ẤN]"
                    : $"TIẾN ĐỘ: {cleared}/{StoryDatabase.TOTAL_STAGES} MÀN  •  [CHẾ ĐỘ DEMO ĐANG BẬT — TỰ DO TRẢI NGHIỆM 21 MÀN & 5 BỘ ELITE]")
                : $"TIẾN ĐỘ HÀNH TRÌNH: {cleared}/{totalPlayableStages} MÀN ĐÃ VƯỢT  •  MÀN MỚI NHẤT: MÀN {StoryProgressManager.HighestUnlockedStage}  •  ĐÁNH BẠI ELITE ĐỂ MỞ KHÓA VŨ KHÍ & TUYỆT KỸ!";
            GUIStyle progStyle = new GUIStyle(_subStyle)
            {
                fontSize = 12,
                fontStyle = FontStyle.Bold,
                normal = { textColor = StoryProgressManager.DemoUnlockAll ? new Color(0.45f, 1f, 0.65f) : new Color(1f, 0.88f, 0.42f) }
            };
            GUI.Label(new Rect(14f, 44f, w - 28f, 20f), progressLine, progStyle);

            // 3-Column responsive layout: Left = Chapters, Middle = Lore + 4 Stages + Briefing, Right = P1 Story Loadout
            float gap = 10f;
            float topY = 66f;
            float bottomBarH = 58f;
            float contentH = h - topY - bottomBarH - 8f;

            float leftW = Mathf.Clamp(w * 0.25f, 260f, 345f);
            float rightW = Mathf.Clamp(w * 0.34f, 360f, 490f);
            float midW = w - leftW - rightW - gap * 4f;
            if (midW < 340f)
            {
                float deficit = 340f - midW;
                leftW = Mathf.Max(230f, leftW - deficit * 0.45f);
                rightW = Mathf.Max(320f, rightW - deficit * 0.55f);
                midW = w - leftW - rightW - gap * 4f;
            }

            Rect leftRect = new Rect(gap, topY, leftW, contentH);
            Rect midRect = new Rect(leftRect.xMax + gap, topY, midW, contentH);
            Rect rightRect = new Rect(midRect.xMax + gap, topY, rightW, contentH);

            DrawStoryChapterListPanel(leftRect);
            DrawStoryChapterDetailPanel(midRect);
            DrawStoryPlayerLoadoutPanel(rightRect);

            DrawStoryBottomActionBar(w, h);
        }

        private void DrawStoryChapterListPanel(Rect rect)
        {
            GUI.DrawTexture(rect, _p1PanelBgTex);
            DrawNeonBorder(rect, new Color(1f, 0.82f, 0.28f, 0.65f), 1.5f);

            Rect inner = new Rect(rect.x + 10f, rect.y + 8f, rect.width - 20f, rect.height - 14f);
            float contentW = inner.width - 24f;

            GUILayout.BeginArea(inner);
            DrawSectionHeader("CÁC CHƯƠNG CỐT TRUYỆN", new Color(1f, 0.85f, 0.30f), contentW);
            GUILayout.Space(4);

            _storyChapterListScroll = BeginVerticalOnlyScrollView(_storyChapterListScroll);

            StoryChapterInfo[] chapters = StoryDatabase.GetAllChapters();
            for (int i = 0; i < chapters.Length; i++)
            {
                StoryChapterInfo ch = chapters[i];
                bool visible = StoryProgressManager.IsChapterVisible(ch.chapterIndex);
                bool loreUnlocked = StoryProgressManager.IsChapterLoreUnlocked(ch.chapterIndex);
                bool isSelected = visible && (_selectedStoryChapterIndex == ch.chapterIndex);

                // Count cleared stages in this chapter
                int totalInCh = ch.endStage - ch.startStage + 1;
                int clearedInCh = 0;
                for (int s = ch.startStage; s <= ch.endStage; s++)
                {
                    if (StoryProgressManager.IsStageCleared(s)) clearedInCh++;
                }

                GUIStyle titleStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 15,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.UpperLeft,
                    wordWrap = true,
                    normal = { textColor = !visible ? new Color(0.55f, 0.58f, 0.65f) : (isSelected ? ch.accentColor : Color.white) }
                };
                GUIStyle subStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 13,
                    alignment = TextAnchor.UpperLeft,
                    wordWrap = true,
                    normal = { textColor = !visible ? new Color(0.45f, 0.48f, 0.55f) : new Color(0.80f, 0.87f, 0.95f) }
                };

                bool isSealedFinal = StoryDatabase.IsFinalBossChapterSealed(ch.chapterIndex);
                string hiddenName = ch.chapterIndex == 6 ? "CHUNG KẾT: ???" : $"CHƯƠNG {ch.chapterIndex}: ???";
                string sealedHint = isSealedFinal ? "Đang phong ấn tạm thời — Mở khóa tại ngày thuyết trình!" : ch.lockedHint;

                float titleAvailW = !visible ? (contentW - 20f) : Mathf.Max(80f, contentW - 118f);
                float subAvailW = Mathf.Max(80f, contentW - 20f);
                float dynTitleH = !visible
                    ? Mathf.Max(26f, titleStyle.CalcHeight(new GUIContent("🔒 " + hiddenName), titleAvailW))
                    : Mathf.Max(26f, titleStyle.CalcHeight(new GUIContent(ch.chapterTitle), titleAvailW));
                float dynSubH = !visible
                    ? Mathf.Max(30f, subStyle.CalcHeight(new GUIContent(sealedHint), subAvailW))
                    : Mathf.Max(24f, subStyle.CalcHeight(new GUIContent(ch.chapterSubtitle), subAvailW));
                float cardH = Mathf.Max(92f, 8f + dynTitleH + 6f + dynSubH + 10f);
                Rect cRect = GUILayoutUtility.GetRect(contentW, cardH);

                if (!visible)
                {
                    GUI.backgroundColor = new Color(0.11f, 0.12f, 0.16f, 0.85f);
                }
                else if (isSelected)
                {
                    GUI.backgroundColor = Color.Lerp(ch.accentColor, Color.black, 0.42f);
                }
                else
                {
                    GUI.backgroundColor = new Color(0.15f, 0.18f, 0.25f, 0.92f);
                }

                if (GUI.Button(cRect, "", _buttonStyle))
                {
                    if (visible)
                    {
                        _selectedStoryChapterIndex = ch.chapterIndex;
                        EnsureValidStorySelection();
                        ProceduralAudio.Play(SoundType.MenuClick, 0.7f);
                    }
                    else
                    {
                        string lockBanner = StoryDatabase.IsFinalBossChapterSealed(ch.chapterIndex)
                            ? "🔒 CHƯƠNG CUỐI ĐANG PHONG ẤN TẠM THỜI — HẸN GẶP TẠI NGÀY THUYẾT TRÌNH!"
                            : $"🔒 {ch.lockedHint}";
                        ShowBanner(lockBanner, 2.5f);
                        ProceduralAudio.Play(SoundType.MenuClick, 0.4f);
                    }
                }
                GUI.backgroundColor = Color.white;

                if (isSelected)
                {
                    DrawNeonBorder(cRect, ch.accentColor, 2f);
                }
                else if (visible)
                {
                    DrawNeonBorder(cRect, new Color(ch.accentColor.r, ch.accentColor.g, ch.accentColor.b, 0.25f), 1f);
                }

                if (!visible)
                {
                    GUI.Label(new Rect(cRect.x + 10f, cRect.y + 8f, titleAvailW, dynTitleH + 2f), "🔒 " + hiddenName, titleStyle);
                    GUI.Label(new Rect(cRect.x + 10f, cRect.y + 8f + dynTitleH + 4f, subAvailW, dynSubH + 4f), sealedHint, subStyle);
                }
                else
                {
                    string statusTag = loreUnlocked ? "✓ HOÀN TẤT" : $"{clearedInCh}/{totalInCh}";
                    Color statusCol = loreUnlocked ? new Color(0.35f, 1f, 0.55f) : new Color(1f, 0.86f, 0.35f);

                    GUI.Label(new Rect(cRect.x + 10f, cRect.y + 8f, titleAvailW, dynTitleH + 2f), ch.chapterTitle, titleStyle);
                    GUI.Label(
                        new Rect(cRect.xMax - 110f, cRect.y + 8f, 102f, 24f),
                        statusTag,
                        new GUIStyle(GUI.skin.label) { fontSize = 13, fontStyle = FontStyle.Bold, alignment = TextAnchor.UpperRight, wordWrap = false, clipping = TextClipping.Overflow, normal = { textColor = statusCol } }
                    );
                    GUI.Label(new Rect(cRect.x + 10f, cRect.y + 8f + dynTitleH + 4f, subAvailW, dynSubH + 4f), ch.chapterSubtitle, subStyle);
                }

                GUILayout.Space(5);
            }

            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        private void DrawStoryChapterDetailPanel(Rect rect)
        {
            StoryChapterInfo ch = StoryDatabase.GetChapter(_selectedStoryChapterIndex);
            List<StoryStageDef> stages = StoryDatabase.GetStagesForChapter(_selectedStoryChapterIndex);
            StoryStageDef selectedStage = StoryDatabase.GetStage(selectedStoryStageNumber);

            GUI.DrawTexture(rect, _p2PanelBgTex);
            DrawNeonBorder(rect, ch.accentColor, 1.8f);

            Rect inner = new Rect(rect.x + 12f, rect.y + 10f, rect.width - 24f, rect.height - 16f);
            float contentW = inner.width - 26f;

            GUILayout.BeginArea(inner);
            _storyDetailScroll = BeginVerticalOnlyScrollView(_storyDetailScroll);

            // Chapter Header
            GUIStyle chTitleStyle = new GUIStyle(_titleStyle)
            {
                fontSize = 23,
                fontStyle = FontStyle.BoldAndItalic,
                alignment = TextAnchor.MiddleLeft,
                wordWrap = true,
                normal = { textColor = ch.accentColor }
            };
            GUILayout.Label(ch.chapterTitle, chTitleStyle, GUILayout.Width(contentW));
            GUILayout.Label(ch.chapterSubtitle, new GUIStyle(_subStyle) { fontSize = 14, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft, wordWrap = true, normal = { textColor = new Color(1f, 0.88f, 0.45f) } }, GUILayout.Width(contentW));
            GUILayout.Space(6);

            // Sealed vs Unlocked Chapter Summary
            bool loreUnlocked = StoryProgressManager.IsChapterLoreUnlocked(ch.chapterIndex);
            if (loreUnlocked)
            {
                DrawSubInfoCard("📖 TÓM TẮT CỐT TRUYỆN CHƯƠNG (ĐÃ GIẢI MÃ)", ch.fullStorySummary, ch.accentColor, contentW);
            }
            else
            {
                DrawSubInfoCard("🔒 TÓM TẮT CỐT TRUYỆN ĐANG PHONG ẤN", ch.sealedLoreNotice, new Color(0.65f, 0.68f, 0.78f), contentW);
            }

            GUILayout.Space(8);
            DrawSectionHeader($"CHỌN MÀN CHIẾN ĐẤU ({stages.Count} MÀN)", ch.accentColor, contentW);
            GUILayout.Space(4);

            // Stage Cards (4 stages for Ch 1..5, 1 stage for Ch 6 Final Boss)
            for (int i = 0; i < stages.Count; i++)
            {
                StoryStageDef st = stages[i];
                bool unlocked = StoryProgressManager.IsStageUnlocked(st.stageNumber);
                bool cleared = StoryProgressManager.IsStageCleared(st.stageNumber);
                bool isSel = unlocked && (selectedStoryStageNumber == st.stageNumber);

                Color kindCol = st.kind == StoryStageKind.FinalBoss
                    ? new Color(1f, 0.82f, 0.22f)
                    : (st.kind == StoryStageKind.Elite ? new Color(1f, 0.44f, 0.25f) : new Color(0.45f, 0.88f, 1f));

                string badge = st.kind == StoryStageKind.FinalBoss ? "[BOSS CUỐI]" : (st.kind == StoryStageKind.Elite ? "[ELITE]" : "[CREEP]");
                string statusText = !unlocked ? "🔒 KHÓA" : (cleared ? "✓ ĐÃ QUA" : "▶ MỚI");
                Color statusColor = !unlocked ? new Color(0.55f, 0.58f, 0.65f) : (cleared ? new Color(0.35f, 1f, 0.55f) : new Color(1f, 0.88f, 0.32f));

                GUIStyle rewardStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 13,
                    fontStyle = FontStyle.Bold,
                    wordWrap = true,
                    normal = { textColor = st.hasUnlockReward ? new Color(1f, 0.86f, 0.36f) : new Color(1f, 0.72f, 0.32f) }
                };
                string extraLine = st.hasUnlockReward
                    ? $"🎁 Thưởng mở khóa: {GetWeaponShortName(st.unlockWeapon)} + {GetSkillShortName(st.unlockSkill)}"
                    : (st.kind == StoryStageKind.FinalBoss ? "⚔️ Trận Quyết Chiến Tối Thượng — Giải mã toàn bộ bí mật Thái Cổ Môn" : null);
                float extraH = !string.IsNullOrEmpty(extraLine)
                    ? Mathf.Max(22f, rewardStyle.CalcHeight(new GUIContent(extraLine), Mathf.Max(120f, contentW - 20f)))
                    : 0f;

                float sCardH = !string.IsNullOrEmpty(extraLine) ? (60f + extraH + 8f) : 64f;
                Rect sRect = GUILayoutUtility.GetRect(contentW, sCardH);

                if (!unlocked)
                    GUI.backgroundColor = new Color(0.11f, 0.12f, 0.16f, 0.82f);
                else if (isSel)
                    GUI.backgroundColor = Color.Lerp(kindCol, Color.black, 0.42f);
                else
                    GUI.backgroundColor = new Color(0.16f, 0.19f, 0.26f, 0.92f);

                if (GUI.Button(sRect, "", _buttonStyle))
                {
                    if (unlocked)
                    {
                        selectedStoryStageNumber = st.stageNumber;
                        ProceduralAudio.Play(SoundType.MenuClick, 0.7f);
                    }
                    else
                    {
                        ShowBanner($"🔒 Hãy vượt qua Màn {st.stageNumber - 1} để mở khóa {st.stageTitle}!", 2.2f);
                        ProceduralAudio.Play(SoundType.MenuClick, 0.4f);
                    }
                }
                GUI.backgroundColor = Color.white;

                if (isSel) DrawNeonBorder(sRect, kindCol, 2f);
                else if (unlocked) DrawNeonBorder(sRect, new Color(kindCol.r, kindCol.g, kindCol.b, 0.3f), 1f);

                string stageTitleFull = $"{badge} {st.stageTitle}";
                GUIStyle stTitleStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 15,
                    fontStyle = FontStyle.Bold,
                    wordWrap = false,
                    normal = { textColor = !unlocked ? new Color(0.56f, 0.60f, 0.66f) : Color.white }
                };
                FitSingleLineFont(stTitleStyle, stageTitleFull, Mathf.Max(120f, sRect.width - 102f), 11);

                string hpStr = $"{st.enemyMaxHp} HP";
                string stageSubFull = $"Đối thủ: {st.enemyName}  •  {hpStr}  •  {FighterCustomization.GetArenaShortName(st.arenaType)}";
                GUIStyle stSubStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 13,
                    wordWrap = false,
                    normal = { textColor = !unlocked ? new Color(0.45f, 0.48f, 0.54f) : new Color(0.84f, 0.90f, 0.96f) }
                };
                FitSingleLineFont(stSubStyle, stageSubFull, Mathf.Max(120f, sRect.width - 20f), 10);

                GUI.Label(new Rect(sRect.x + 10f, sRect.y + 6f, sRect.width - 100f, 24f), stageTitleFull, stTitleStyle);
                GUI.Label(
                    new Rect(sRect.xMax - 92f, sRect.y + 6f, 84f, 22f),
                    statusText,
                    new GUIStyle(GUI.skin.label) { fontSize = 13, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleRight, normal = { textColor = statusColor } }
                );
                GUI.Label(new Rect(sRect.x + 10f, sRect.y + 32f, sRect.width - 20f, 22f), stageSubFull, stSubStyle);

                if (!string.IsNullOrEmpty(extraLine))
                {
                    GUI.Label(new Rect(sRect.x + 10f, sRect.y + 56f, sRect.width - 20f, extraH + 4f), extraLine, rewardStyle);
                }

                GUILayout.Space(4);
            }

            // Selected Stage Briefing Card
            if (selectedStage != null)
            {
                GUILayout.Space(6);
                DrawSectionHeader("HỒ SƠ ĐỐI THỦ ĐANG CHỌN", new Color(1f, 0.55f, 0.32f), contentW);
                GUILayout.Space(3);

                string diffLabel = selectedStage.aiDifficulty == ControlType.AI_Easy ? "Dễ"
                    : (selectedStage.aiDifficulty == ControlType.AI_Medium ? "Vừa" : "Khó");
                // Zero-spoiler: never reveal Phase 2 HP or skills in Stage 21 pre-battle briefing
                string hpInfo = $"Sinh lực: {selectedStage.enemyMaxHp} HP";
                string healRule = selectedStage.IsBossOrElite
                    ? "Hồi máu chủ động: BẬT (Parry +25 HP, Phá cơ chế +40 HP, Ngọc Sinh Khí +75 HP mỗi 450 DMG)"
                    : "Thể thức: Đấu 1 hiệp thắng luôn — Hạ gục để thu thập manh mối cốt truyện";

                string skillSummary = (selectedStage.enemySkill2 != selectedStage.enemySkill1)
                    ? $"{GetSkillShortName(selectedStage.enemySkill1)} + {GetSkillShortName(selectedStage.enemySkill2)}"
                    : GetSkillShortName(selectedStage.enemySkill1);

                string briefingBody =
                    $"Danh hiệu: {selectedStage.enemyTitle}\n" +
                    $"Chiến trường: {FighterCustomization.GetArenaTitle(selectedStage.arenaType)}\n" +
                    $"{hpInfo}   •   Độ khó AI: {diffLabel}\n" +
                    $"Trang bị địch: {GetWeaponShortName(selectedStage.enemyWeapon)}  |  {skillSummary}\n" +
                    $"{healRule}";

                DrawSubInfoCard($"MÀN {selectedStage.stageNumber}: {selectedStage.enemyName}", briefingBody, ch.accentColor, contentW);
            }

            GUILayout.Space(8);
            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        private void DrawStoryBottomActionBar(float w, float h)
        {
            StoryStageDef selectedStage = StoryDatabase.GetStage(selectedStoryStageNumber);
            bool canStart = selectedStage != null && StoryProgressManager.IsStageUnlocked(selectedStage.stageNumber);

            float bottomY = h - 52f;
            float btnGap = 10f;
            float backW = Mathf.Clamp(w * 0.135f, 152f, 185f);
            float prologueW = Mathf.Clamp(w * 0.16f, 182f, 220f);
            float guideW = Mathf.Clamp(w * 0.145f, 168f, 200f);
            float startW = Mathf.Clamp(w * 0.36f, 380f, 480f);
            float totalW = backW + prologueW + guideW + startW + btnGap * 3f;
            float startX = (w - totalW) * 0.5f;

            GUIStyle backStyle = new GUIStyle(_buttonStyle) { fontSize = 14 };
            FitSingleLineFont(backStyle, "MENU CHÍNH", backW - 34f, 11);
            GUI.backgroundColor = new Color(0.28f, 0.32f, 0.42f);
            if (GUI.Button(new Rect(startX, bottomY, backW, 44f), new GUIContent("  MENU CHÍNH", CustomGameIcons.BackIcon), backStyle))
            {
                ProceduralAudio.Play(SoundType.MenuClick, 0.7f);
                currentMenuMode = GameMenuMode.MainMenu;
            }

            GUIStyle proStyle = new GUIStyle(_buttonStyle) { fontSize = 14, fontStyle = FontStyle.Bold };
            FitSingleLineFont(proStyle, "🎬 XEM LẠI MỞ ĐẦU", prologueW - 14f, 11);
            GUI.backgroundColor = new Color(0.62f, 0.24f, 0.46f);
            if (GUI.Button(new Rect(startX + backW + btnGap, bottomY, prologueW, 44f), "🎬 XEM LẠI MỞ ĐẦU", proStyle))
            {
                ProceduralAudio.Play(SoundType.MenuClick, 0.8f);
                OpenStoryPrologueCutscene();
            }

            GUIStyle gdStyle = new GUIStyle(_buttonStyle) { fontSize = 14 };
            FitSingleLineFont(gdStyle, "SỔ TAY [F1]", guideW - 34f, 11);
            GUI.backgroundColor = showGuidebook ? new Color(1f, 0.82f, 0.2f) : new Color(0.22f, 0.62f, 0.95f);
            if (GUI.Button(new Rect(startX + backW + prologueW + btnGap * 2f, bottomY, guideW, 44f), new GUIContent("  SỔ TAY [F1]", CustomGameIcons.GuideLogo), gdStyle))
            {
                ProceduralAudio.Play(SoundType.MenuClick, 0.8f);
                showGuidebook = !showGuidebook;
            }

            Rect fightRect = new Rect(startX + backW + prologueW + guideW + btnGap * 3f, bottomY, startW, 44f);
            GUI.backgroundColor = canStart ? new Color(0.96f, 0.72f, 0.16f) : new Color(0.3f, 0.3f, 0.34f);
            string ctaText = selectedStage != null
                ? $"  VÀO MÀN {selectedStage.stageNumber}: {selectedStage.enemyName.ToUpper()}"
                : "  BẮT ĐẦU MÀN CỐT TRUYỆN";
            GUIStyle ctaStyle = new GUIStyle(_buttonStyle) { fontSize = 16, fontStyle = FontStyle.BoldAndItalic };
            FitSingleLineFont(ctaStyle, ctaText, startW - 38f, 12);
            if (GUI.Button(fightRect, new GUIContent(ctaText, CustomGameIcons.FightIcon), ctaStyle))
            {
                if (canStart)
                {
                    ProceduralAudio.Play(SoundType.MenuClick, 0.85f);
                    showGuidebook = false;
                    OpenStoryIntroModal(selectedStage);
                }
                else
                {
                    ShowBanner("🔒 Màn chơi này chưa được mở khóa!", 2f);
                }
            }
            if (canStart) DrawNeonBorder(fightRect, new Color(1f, 0.90f, 0.38f), 2f);
            GUI.backgroundColor = Color.white;
        }

        // ============================================================
        // STORY MODALS (INTRO DIALOGUE, VICTORY + UNLOCK, DEFEAT TAUNT)
        // ============================================================

        public void OpenStoryIntroModal(StoryStageDef stage)
        {
            if (stage == null) return;
            _modalStoryStage = stage;
            _modalDialogueLineIndex = 0;
            _dialogueLineElapsed = 0f;
            _dialogueRevealedChars = 0;
            _dialogueLastTickChar = 0;
            _victoryDialogueDoneShowingRewards = false;
            _storyModalScroll = Vector2.zero;
            _activeStoryModal = StoryModalType.IntroDialogue;
        }

        public void OpenStoryVictoryModal(StoryStageDef stage, StoryCompletionResult completion)
        {
            if (stage == null) return;
            _modalStoryStage = stage;
            _modalCompletionResult = completion;
            _modalDialogueLineIndex = 0;
            _dialogueLineElapsed = 0f;
            _dialogueRevealedChars = 0;
            _dialogueLastTickChar = 0;
            _victoryDialogueDoneShowingRewards = (stage.victoryDialogue == null || stage.victoryDialogue.Length == 0);
            _storyModalScroll = Vector2.zero;
            _activeStoryModal = StoryModalType.VictoryDialogue;
        }

        public void OpenStoryDefeatModal(StoryStageDef stage, bool defeatedInPhase2 = false)
        {
            if (stage == null) return;
            _modalStoryStage = stage;
            _modalDefeatedInPhase2 = defeatedInPhase2;
            _modalDefeatTauntText = stage.GetRandomDefeatTaunt(defeatedInPhase2);
            _storyModalScroll = Vector2.zero;
            _activeStoryModal = StoryModalType.DefeatTaunt;
        }

        public void CloseStoryModal()
        {
            if (_activeStoryModal == StoryModalType.PrologueCutscene)
            {
                StoryProgressManager.MarkPrologueSeen();
            }
            _activeStoryModal = StoryModalType.None;
        }

        /// <summary>
        /// Restores both fighters back to standard 1v1 PvP / Training defaults so Story Mode
        /// stats (HP, scale, move speed, damage multiplier, boss name) never leak into PvP or Steam.
        /// </summary>
        public void RestoreStandardFighterDefaults()
        {
            ClearActiveStoryHazards();
            if (p1 != null)
            {
                p1.fighterName = "Shadow Cyan";
                p1.maxHealth = 1000;
                p1.maxHpCapOverride = -1;
                p1.maxMana = 100f;
                p1.manaRegenRate = 4.5f;
                p1.maxStamina = 100f;
                p1.staminaRegenRate = 24f;
                p1.baseDamageMultiplier = 1f;
                p1.storySlowMultiplier = 1f;
                p1.isStoryGravityLocked = false;
                p1.moveSpeed = 8.5f;
                p1.jumpForce = 15.5f;
                p1.transform.localScale = Vector3.one;
                if (p1.bossMechanic != null) p1.bossMechanic.Deactivate();
            }
            if (p2 != null)
            {
                p2.fighterName = "Shadow Crimson";
                p2.maxHealth = 1000;
                p2.maxHpCapOverride = -1;
                p2.maxMana = 100f;
                p2.manaRegenRate = 4.5f;
                p2.maxStamina = 100f;
                p2.staminaRegenRate = 24f;
                p2.baseDamageMultiplier = 1f;
                p2.storySlowMultiplier = 1f;
                p2.isStoryGravityLocked = false;
                p2.moveSpeed = 8.5f;
                p2.jumpForce = 15.5f;
                p2.transform.localScale = Vector3.one;
                if (p2.bossMechanic != null) p2.bossMechanic.Deactivate();
                var p2Ai = p2.GetComponent<AI.FighterAI>();
                if (p2Ai != null) p2Ai.enabled = true;
                if (p1 != null)
                {
                    p1.opponent = p2;
                    p2.opponent = p1;
                }
            }
        }

        /// <summary>
        /// Entry point called when the player finishes/skips Intro Dialogue or presses Retry in Defeat Modal.
        /// Configures the Story Arena (including StoryPath chapter palette), applies StoryStageDef to player2,
        /// and starts the 1-round Story battle without touching PvP/Steam state.
        /// </summary>
        private void ClearActiveStoryHazards()
        {
            StoryHealOrb.ClearAllOrbs();
            Fighters.StoryTargetRegistry.ClearAllElite5Entities();
            Fighters.StoryTargetRegistry.ClearAllFinalBossEntities();
            Fighters.ForgeLavaZone.ClearAllZones();
            Fighters.BloodmoonHomingSword.ClearAllSwords();
            Fighters.CyberWaveProjectile.ClearAll();
            Fighters.CyberVanguardController.ClearAll();
            ClearStrayProjectiles();
        }

        public void LaunchStoryStageBattle(StoryStageDef stage)
        {
            if (stage == null) return;
            if (StoryDatabase.IsFinalBossStageSealed(stage.stageNumber))
            {
                ShowBanner("🔒 BOSS CUỐI ĐANG ĐƯỢC PHONG ẤN TẠM THỜI — HẸN GẶP TẠI NGÀY THUYẾT TRÌNH!", 2.8f);
                return;
            }
            if (Network.ShadowNetworkManager.Instance != null && Network.ShadowNetworkManager.Instance.IsNetworkActive)
            {
                Network.ShadowNetworkManager.Instance.StopMatch(leaveSteamLobby: true);
            }
            if (Raid.BossRaidManager.IsRaidActiveGlobal)
            {
                Raid.BossRaidManager.Instance.CleanupRaid(restorePvpDefaults: false);
            }
            ClearActiveStoryHazards();

            if (GameManager.Instance != null && GameManager.Instance.IsPaused)
            {
                GameManager.Instance.ResumeGame();
            }

            if (_countdownCoroutine != null)
            {
                StopCoroutine(_countdownCoroutine);
                _countdownCoroutine = null;
            }

            CloseStoryModal();
            isTrainingMode = false;
            isStoryModeMatch = true;
            activeStoryStage = stage;
            selectedStoryStageNumber = stage.stageNumber;
            _selectedStoryChapterIndex = stage.chapterIndex;

            SanitizeStoryPlayerLoadout();

            currentRound = 1;
            p1RoundWins = 0;
            p2RoundWins = 0;
            matchTimer = stage.kind == StoryStageKind.FinalBoss ? 240f : (stage.IsBossOrElite ? 150f : 99f);
            _bannerText = "";
            _bannerTimer = 0f;
            ClearStrayProjectiles();
            StoryHealOrb.ClearAllOrbs();

            // Build target Story Arena (with chapter tint for StoryPath or intact Phase 1 for ChaosThrone)
            activeMatchArena = stage.arenaType;
            mapVoteSummaryText = $"MÀN {stage.stageNumber}: {stage.stageTitle} — {stage.enemyName}";

            if (Arena.ArenaBuilder.Instance != null)
            {
                if (stage.arenaType == ArenaType.StoryPath)
                {
                    Arena.ArenaBuilder.Instance.RebuildStoryPathArena(stage.creepTintIndex);
                }
                else
                {
                    Arena.ArenaBuilder.Instance.RebuildArena(stage.arenaType);
                    if (stage.arenaType == ArenaType.ChaosThrone)
                    {
                        Arena.ArenaBuilder.Instance.ResetChaosThroneToPhase1();
                    }
                }
            }

            if (GameManager.Instance != null && GameManager.Instance.gameCamera != null)
            {
                GameManager.Instance.gameCamera.ResetCamera();
            }

            float spawnOffsetX = stage.arenaType == ArenaType.ChaosThrone ? 7.5f : 5.5f;
            Vector3 p1Spawn = new Vector3(-spawnOffsetX, -3.35f, 0f);
            Vector3 p2Spawn = new Vector3(spawnOffsetX, -3.35f, 0f);

            // Configure Player 1 (Story Hero)
            if (p1 != null)
            {
                p1.controlType = ControlType.Human;
                p1.fighterName = "Đệ Tử Thái Cổ Môn";
                p1.maxHealth = 1000;
                p1.maxMana = 100f;
                p1.manaRegenRate = 4.5f;
                p1.maxStamina = 100f;
                p1.staminaRegenRate = 24f;
                p1.baseDamageMultiplier = 1f;
                p1.storySlowMultiplier = 1f;
                p1.isStoryGravityLocked = false;
                p1.moveSpeed = 8.5f;
                p1.jumpForce = 15.5f;
                p1.transform.localScale = Vector3.one;

                Color c1 = FighterCustomization.GetColor(p1ColorIndex);
                p1.ApplyCustomization(c1, p1SelectedSkin, p1ColorIndex);
                p1.ApplyLoadout(p1SelectedWeapon, p1SelectedSkill1, p1SelectedSkill2);
                p1.ResetMatchStats();
                p1.ResetForRound(p1Spawn);
                p1.SetFacing(1);
                _p1GhostHp = p1.maxHealth;
            }

            // Configure Player 2 (Story Enemy / Elite / Final Boss)
            if (p2 != null)
            {
                p2.controlType = stage.aiDifficulty;
                p2.fighterName = stage.enemyName;
                p2.maxHealth = Mathf.Max(200, stage.enemyMaxHp);
                p2.maxMana = 100f;
                p2.manaRegenRate = 4.5f;
                p2.maxStamina = 100f;
                p2.staminaRegenRate = 24f;
                p2.baseDamageMultiplier = Mathf.Max(0.25f, stage.enemyDamageMultiplier);
                p2.storySlowMultiplier = 1f;
                p2.isStoryGravityLocked = false;
                p2.moveSpeed = Mathf.Max(4.5f, stage.enemyMoveSpeed);
                p2.jumpForce = Mathf.Max(10f, stage.enemyJumpForce);
                p2.transform.localScale = Vector3.one * Mathf.Clamp(stage.enemyScale, 0.8f, 2.2f);

                int enemyColIdx = stage.enemyColorIndex;
                Color enemyColor;
                if (stage.useCustomThemeColor)
                {
                    enemyColor = stage.enemyThemeColor;
                }
                else
                {
                    if (enemyColIdx == p1ColorIndex)
                    {
                        enemyColIdx = FighterCustomization.GetNonDuplicateColorIndex(enemyColIdx, p1ColorIndex);
                    }
                    enemyColor = FighterCustomization.GetColor(enemyColIdx);
                }

                p2.ApplyCustomization(enemyColor, stage.enemySkin, enemyColIdx);
                p2.ApplyLoadout(stage.enemyWeapon, stage.enemySkill1, stage.enemySkill2);
                p2.ResetMatchStats();
                p2.ResetForRound(p2Spawn);
                p2.SetFacing(-1);
                _p2GhostHp = p2.maxHealth;

                var ai = p2.GetComponent<AI.FighterAI>() ?? p2.gameObject.AddComponent<AI.FighterAI>();
                ai.enabled = true;
                ai.difficulty = stage.aiDifficulty;
                ai.ConfigureDifficulty();
                ai.ResetAIState();
                if (p1 != null)
                {
                    p1.opponent = p2;
                    p2.opponent = p1;
                }

                // Configure BossMechanicController & Active Healing for Elite/Boss stages
                BossMechanicController bmc = p2.GetComponent<BossMechanicController>();
                if (stage.IsBossOrElite)
                {
                    if (bmc == null) bmc = p2.gameObject.AddComponent<BossMechanicController>();
                    p2.bossMechanic = bmc;
                    bmc.ConfigureForStage(stage, p2, p1);
                }
                else if (bmc != null)
                {
                    bmc.Deactivate();
                    p2.bossMechanic = bmc;
                }
            }

            _countdownCoroutine = StartCoroutine(RoundIntroCountdownRoutine());
        }

        /// <summary>
        /// Called by GameManager after the 1-round Story K.O. slow-motion completes.
        /// Saves unlocks & progress on victory, then opens the appropriate Story modal.
        /// </summary>
        public void HandleStoryStageResult(bool playerWon, bool defeatedInPhase2 = false)
        {
            StoryStageDef stage = activeStoryStage;
            if (stage == null)
            {
                ReturnToStorySelectionAfterMatch();
                return;
            }

            matchState = MatchState.RoundOver;

            if (playerWon)
            {
                StoryCompletionResult completion = StoryProgressManager.CompleteStage(stage);
                OpenStoryVictoryModal(stage, completion);
            }
            else
            {
                OpenStoryDefeatModal(stage, defeatedInPhase2);
            }
        }

        private void DrawStoryStageBadge(float barX, float y, float barWidth, bool alignRight, Color themeColor)
        {
            if (activeStoryStage == null) return;

            float badgeW = 250f;
            float badgeH = 25f;
            float x = alignRight ? (barX + barWidth - badgeW) : barX;

            GUI.DrawTexture(new Rect(x, y, badgeW, badgeH), _darkTex);
            DrawNeonBorder(new Rect(x, y, badgeW, badgeH), new Color(themeColor.r, themeColor.g, themeColor.b, 0.55f), 1f);

            string badgeText;
            if (!alignRight)
            {
                badgeText = activeStoryStage.IsBossOrElite ? "⚔️ 1 HIỆP • HỒI MÁU CHỦ ĐỘNG" : "⚔️ CỐT TRUYỆN • 1 HIỆP";
            }
            else
            {
                badgeText = activeStoryStage.kind == StoryStageKind.FinalBoss
                    ? "👑 BOSS CUỐI — HOÀNG ĐẾ"
                    : (activeStoryStage.kind == StoryStageKind.Elite ? "🔥 BOSS ELITE CHƯƠNG " + activeStoryStage.chapterIndex : $"MÀN {activeStoryStage.stageNumber}/21 • CHƯƠNG {activeStoryStage.chapterIndex}");
            }

            GUIStyle textStyle = new GUIStyle(EditorBoldLabel())
            {
                fontSize = 13,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = new Color(1f, 0.90f, 0.48f) }
            };
            FitSingleLineFont(textStyle, badgeText, badgeW - 10f, 10);
            GUI.Label(new Rect(x + 4f, y, badgeW - 8f, badgeH), badgeText, textStyle);
        }

        private void DrawActiveStoryModal()
        {
            if (_activeStoryModal == StoryModalType.None) return;

            if (_activeStoryModal == StoryModalType.PrologueCutscene)
            {
                DrawStoryPrologueCutsceneOverlay();
                return;
            }

            if (_modalStoryStage == null) return;

            switch (_activeStoryModal)
            {
                case StoryModalType.IntroDialogue:
                    DrawStoryDialogueModal(isVictory: false);
                    break;
                case StoryModalType.VictoryDialogue:
                    DrawStoryDialogueModal(isVictory: true);
                    break;
                case StoryModalType.DefeatTaunt:
                    DrawStoryDefeatTauntModal();
                    break;
            }
        }

        private void DrawStoryPrologueCutsceneOverlay()
        {
            StoryPrologueSlide[] slides = StoryDatabase.GetPrologueSlides();
            if (slides == null || slides.Length == 0)
            {
                FinishStoryPrologueCutscene();
                return;
            }

            int idx = Mathf.Clamp(_prologueSlideIndex, 0, slides.Length - 1);
            StoryPrologueSlide slide = slides[idx];
            float w = Screen.width;
            float h = Screen.height;
            float t = _prologueTotalElapsed;
            float fadeIn = Mathf.Clamp01(_prologueSlideElapsed / 0.55f);

            // 1. Deep Atmospheric Full-Screen Canvas
            Color bgTint = idx == 0 ? new Color(0.03f, 0.06f, 0.12f, 0.98f)
                         : (idx == 1 ? new Color(0.11f, 0.015f, 0.03f, 0.98f)
                         : (idx == 2 ? new Color(0.09f, 0.04f, 0.02f, 0.98f)
                                     : new Color(0.04f, 0.05f, 0.09f, 0.98f)));
            GUI.color = bgTint;
            GUI.DrawTexture(new Rect(0f, 0f, w, h), _whiteTex);
            GUI.color = Color.white;

            // 2. High-Resolution 16:9 Cutscene Artwork with Ken Burns Cinematic Zoom/Pan (V2 PNG Art!)
            Texture2D circleTex = ProceduralSprites.GetCircle(64).texture;
            Texture2D glowTex = ProceduralSprites.GetGlowHalo(64).texture;
            Texture2D starTex = ProceduralSprites.GetDiamondStar(64).texture;
            Texture2D slashTex = ProceduralSprites.GetSlashCrescent(64).texture;

            float cx = w * 0.5f;
            Texture2D cutsceneArt = ArtAssetLoader.LoadCutsceneTexture($"cutscene_prologue_{idx + 1}");
            if (cutsceneArt != null)
            {
                float kbProgress = Mathf.Clamp01(_prologueSlideElapsed / 9.5f);
                float zoom = Mathf.Lerp(1.00f, 1.09f, kbProgress);
                float panDir = (idx % 2 == 0) ? 1f : -1f;
                float panX = Mathf.Lerp(-w * 0.022f, w * 0.022f, kbProgress) * panDir;
                float drawW = w * zoom;
                float drawH = h * zoom;
                Rect artRect = new Rect((w - drawW) * 0.5f + panX, (h - drawH) * 0.5f - h * 0.03f, drawW, drawH);

                GUI.color = new Color(1f, 1f, 1f, fadeIn);
                GUI.DrawTexture(artRect, cutsceneArt, ScaleMode.ScaleAndCrop, true);

                // Cinema gradient dark vignette over lower half so narrative text stays 100% crisp
                GUI.color = new Color(0.015f, 0.02f, 0.045f, 0.56f);
                GUI.DrawTexture(new Rect(0f, h * 0.44f, w, h * 0.56f), _whiteTex);
                GUI.color = new Color(0.01f, 0.01f, 0.03f, 0.30f);
                GUI.DrawTexture(new Rect(0f, 0f, w, h * 0.14f), _whiteTex);
                GUI.color = Color.white;
            }
            else
            {
            float visualCenterY = h * 0.27f;

            // Soft horizon nebula / mist band
            GUI.color = new Color(slide.accentColor.r, slide.accentColor.g, slide.accentColor.b, 0.12f * fadeIn);
            GUI.DrawTexture(new Rect(cx - w * 0.42f, visualCenterY - h * 0.22f, w * 0.84f, h * 0.44f), glowTex);

            if (slide.visualSceneIndex == 0)
            {
                // Scene 0: Thái Cổ Môn Mountain Peaks + Silver Moon + Floating Rotating Ảnh Tâm Ngọc
                float moonSize = Mathf.Clamp(h * 0.22f, 110f, 170f);
                GUI.color = new Color(0.86f, 0.95f, 1.0f, 0.22f * fadeIn);
                GUI.DrawTexture(new Rect(cx - moonSize * 0.85f, visualCenterY - moonSize * 0.70f, moonSize * 1.7f, moonSize * 1.7f), glowTex);
                GUI.color = new Color(0.92f, 0.97f, 1.0f, 0.88f * fadeIn);
                GUI.DrawTexture(new Rect(cx - moonSize * 0.5f, visualCenterY - moonSize * 0.42f, moonSize, moonSize), circleTex);

                // Floating Ảnh Tâm Ngọc crystal bobbing gently in front of the moon
                float gemBob = Mathf.Sin(t * 2.4f) * 8f;
                float gemSize = 46f + Mathf.Sin(t * 3.8f) * 4f;
                GUI.color = new Color(0.68f, 0.34f, 1.0f, 0.55f * fadeIn);
                GUI.DrawTexture(new Rect(cx - gemSize * 1.35f, visualCenterY + gemBob - gemSize * 1.35f, gemSize * 2.7f, gemSize * 2.7f), glowTex);
                GUI.color = new Color(0.42f, 0.95f, 1.0f, 0.96f * fadeIn);
                GUI.DrawTexture(new Rect(cx - gemSize * 0.5f, visualCenterY + gemBob - gemSize * 0.5f, gemSize, gemSize), starTex);

                // 3 Subtle Silhouette Spheres (Master + 2 Brothers) below
                float baseSilY = visualCenterY + moonSize * 0.56f;
                GUI.color = new Color(0.06f, 0.12f, 0.18f, 0.90f * fadeIn);
                GUI.DrawTexture(new Rect(cx - 22f, baseSilY - 26f, 44f, 44f), circleTex);
                GUI.DrawTexture(new Rect(cx - 96f, baseSilY - 12f, 34f, 34f), circleTex);
                GUI.DrawTexture(new Rect(cx + 62f, baseSilY - 12f, 34f, 34f), circleTex);
            }
            else if (slide.visualSceneIndex == 1)
            {
                // Scene 1: Đêm Trăng Máu — Giant Crimson Blood Moon + Diagonal Evil Crimson Slash
                float moonSize = Mathf.Clamp(h * 0.25f, 125f, 195f);
                float pulse = 1.0f + 0.05f * Mathf.Sin(t * 4.5f);
                GUI.color = new Color(0.88f, 0.05f, 0.10f, 0.40f * fadeIn);
                GUI.DrawTexture(new Rect(cx - moonSize * 0.95f * pulse, visualCenterY - moonSize * 0.80f * pulse, moonSize * 1.9f * pulse, moonSize * 1.9f * pulse), glowTex);
                GUI.color = new Color(0.62f, 0.03f, 0.06f, 0.95f * fadeIn);
                GUI.DrawTexture(new Rect(cx - moonSize * 0.5f, visualCenterY - moonSize * 0.45f, moonSize, moonSize), circleTex);

                // Diagonal Crimson Slash Streak across the Blood Moon
                float slashGrow = Mathf.Clamp01(_prologueSlideElapsed / 0.35f);
                Matrix4x4 savedMat = GUI.matrix;
                GUIUtility.RotateAroundPivot(-28f, new Vector2(cx, visualCenterY));
                GUI.color = new Color(1.0f, 0.18f, 0.24f, (0.75f + 0.2f * Mathf.Sin(t * 10f)) * fadeIn);
                GUI.DrawTexture(new Rect(cx - 210f * slashGrow, visualCenterY - 14f, 420f * slashGrow, 28f), slashTex);
                GUI.color = new Color(1.0f, 0.90f, 0.92f, 0.92f * fadeIn);
                GUI.DrawTexture(new Rect(cx - 180f * slashGrow, visualCenterY - 4f, 360f * slashGrow, 8f), _whiteTex);
                GUI.matrix = savedMat;
            }
            else if (slide.visualSceneIndex == 2)
            {
                // Scene 2: Encircled Exile — Amber-Crimson Hunt Blades Pointing at Lone Silhouette
                float ringR = Mathf.Clamp(h * 0.15f, 75f, 115f);
                GUI.color = new Color(0.95f, 0.48f, 0.14f, 0.28f * fadeIn);
                GUI.DrawTexture(new Rect(cx - ringR * 1.6f, visualCenterY - ringR * 1.2f, ringR * 3.2f, ringR * 2.4f), glowTex);

                // Lone exiled silhouette in the center
                GUI.color = new Color(0.05f, 0.05f, 0.08f, 0.95f * fadeIn);
                GUI.DrawTexture(new Rect(cx - 24f, visualCenterY - 24f, 48f, 48f), circleTex);
                GUI.color = new Color(0.32f, 0.88f, 1.0f, 0.72f * fadeIn);
                GUI.DrawTexture(new Rect(cx - 32f, visualCenterY - 32f, 64f, 64f), glowTex);

                // 6 Encircling spear/sword beams closing in around the exile
                for (int k = 0; k < 6; k++)
                {
                    float angDeg = k * 60f + Mathf.Sin(t * 1.6f + k) * 5f;
                    float rad = angDeg * Mathf.Deg2Rad;
                    float dist = ringR * (0.95f + 0.08f * Mathf.Sin(t * 3.2f + k));
                    Vector2 p = new Vector2(cx + Mathf.Cos(rad) * dist, visualCenterY + Mathf.Sin(rad) * dist * 0.55f);
                    Matrix4x4 sm = GUI.matrix;
                    GUIUtility.RotateAroundPivot(angDeg + 180f, p);
                    GUI.color = new Color(1.0f, 0.62f, 0.25f, 0.78f * fadeIn);
                    GUI.DrawTexture(new Rect(p.x - 42f, p.y - 3f, 84f, 6f), _whiteTex);
                    GUI.matrix = sm;
                }
            }
            else
            {
                // Scene 3: Return to Thái Cổ Môn — Rising Golden-Jade Spirit Aura
                float auraSize = Mathf.Clamp(h * 0.24f, 120f, 185f);
                float breathe = 1.0f + 0.08f * Mathf.Sin(t * 3.0f);
                GUI.color = new Color(1.0f, 0.82f, 0.26f, 0.30f * fadeIn);
                GUI.DrawTexture(new Rect(cx - auraSize * breathe, visualCenterY - auraSize * 0.85f * breathe, auraSize * 2f * breathe, auraSize * 1.7f * breathe), glowTex);
                GUI.color = new Color(0.28f, 0.90f, 0.96f, 0.42f * fadeIn);
                GUI.DrawTexture(new Rect(cx - 56f, visualCenterY - 56f, 112f, 112f), glowTex);
                GUI.color = new Color(0.06f, 0.08f, 0.14f, 0.96f * fadeIn);
                GUI.DrawTexture(new Rect(cx - 26f, visualCenterY - 26f, 52f, 52f), circleTex);
                GUI.color = new Color(1.0f, 0.90f, 0.45f, 0.95f * fadeIn);
                GUI.DrawTexture(new Rect(cx - 9f, visualCenterY - 9f, 18f, 18f), starTex);
            }
            } // end fallback procedural backdrop

            // Drifting ambient embers / wind petals across the whole frame
            for (int p = 0; p < 14; p++)
            {
                float seed = p * 73.13f;
                float px = ((seed * 19.7f + t * (28f + (p % 4) * 14f)) % (w + 60f)) - 30f;
                float py = h * 0.12f + ((seed * 31.3f - t * (16f + (p % 3) * 11f)) % (h * 0.76f) + h * 0.76f) % (h * 0.76f);
                float sz = 4f + (p % 3) * 3f;
                GUI.color = new Color(slide.accentColor.r, slide.accentColor.g, slide.accentColor.b, 0.42f * fadeIn);
                GUI.DrawTexture(new Rect(px, py, sz, sz), (p % 2 == 0) ? starTex : circleTex);
            }

            // 3. Cinema Letterbox Bars (Top & Bottom)
            float letterboxH = Mathf.Clamp(h * 0.095f, 48f, 76f);
            GUI.color = new Color(0.01f, 0.01f, 0.02f, 0.98f);
            GUI.DrawTexture(new Rect(0f, 0f, w, letterboxH), _whiteTex);
            GUI.DrawTexture(new Rect(0f, h - letterboxH, w, letterboxH), _whiteTex);
            GUI.color = new Color(slide.accentColor.r, slide.accentColor.g, slide.accentColor.b, 0.65f);
            GUI.DrawTexture(new Rect(0f, letterboxH - 2f, w, 2f), _whiteTex);
            GUI.DrawTexture(new Rect(0f, h - letterboxH, w, 2f), _whiteTex);
            GUI.color = Color.white;

            // Top letterbox label
            GUI.Label(
                new Rect(24f, 0f, w - 48f, letterboxH),
                $"MỞ ĐẦU CỐT TRUYỆN  •  SHADOW FIGHT: DUEL OF SPHERES  ({idx + 1}/{slides.Length})",
                new GUIStyle(_subStyle) { fontSize = 12, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft, normal = { textColor = new Color(0.85f, 0.88f, 0.95f) } }
            );

            // 4. Prominent Centered Story Frame (Khung Chữ Nổi Bật Giữa Màn Hình — Responsive on all viewport heights)
            float cardW = Mathf.Clamp(w * 0.72f, Mathf.Min(560f, w - 40f), 880f);
            float availableMidH = Mathf.Max(200f, h - letterboxH * 2f);
            float maxCardH = Mathf.Max(185f, availableMidH - 86f);
            float cardH = Mathf.Clamp(h * 0.42f, Mathf.Min(230f, maxCardH), Mathf.Min(345f, maxCardH));
            float cardY = Mathf.Clamp(h * 0.45f, letterboxH + 64f, h - letterboxH - cardH - 10f);
            Rect cardRect = new Rect((w - cardW) * 0.5f, cardY, cardW, cardH);

            GUI.color = new Color(0.04f, 0.05f, 0.09f, 0.90f * fadeIn);
            GUI.DrawTexture(cardRect, _whiteTex);
            GUI.color = Color.white;
            DrawNeonBorder(cardRect, new Color(slide.accentColor.r, slide.accentColor.g, slide.accentColor.b, 0.92f * fadeIn), 2.6f);

            // Allow clicking directly inside the story frame to reveal full text / advance slide
            if (Event.current != null && Event.current.type == EventType.MouseDown && Event.current.button == 0 && cardRect.Contains(Event.current.mousePosition))
            {
                AdvanceStoryPrologueSlide();
                Event.current.Use();
            }

            // Tag + Headline
            GUI.Label(
                new Rect(cardRect.x + 24f, cardRect.y + 14f, cardRect.width - 48f, 26f),
                slide.chapterTag,
                new GUIStyle(_subStyle) { fontSize = 15, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, normal = { textColor = slide.accentColor } }
            );
            GUI.Label(
                new Rect(cardRect.x + 24f, cardRect.y + 40f, cardRect.width - 48f, 40f),
                slide.headline,
                new GUIStyle(_titleStyle) { fontSize = 27, fontStyle = FontStyle.BoldAndItalic, alignment = TextAnchor.MiddleCenter, normal = { textColor = new Color(1f, 0.97f, 0.90f) } }
            );

            // Decorative center divider
            GUI.color = new Color(slide.accentColor.r, slide.accentColor.g, slide.accentColor.b, 0.55f);
            GUI.DrawTexture(new Rect(cardRect.x + cardRect.width * 0.25f, cardRect.y + 82f, cardRect.width * 0.50f, 1.5f), _whiteTex);
            GUI.color = Color.white;

            // Typewriter Story Narrative Text (Centered & Prominent)
            string fullBody = slide.bodyText ?? "";
            int showLen = Mathf.Clamp(_prologueRevealedChars, 0, fullBody.Length);
            string shownText = fullBody.Substring(0, showLen);
            if (showLen < fullBody.Length && ((int)(t * 6f) % 2 == 0))
            {
                shownText += "▍";
            }

            GUIStyle bodyStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = w < 1280f ? 19 : 22,
                fontStyle = FontStyle.Normal,
                wordWrap = true,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = new Color(0.95f, 0.96f, 0.98f) }
            };
            GUI.Label(new Rect(cardRect.x + 34f, cardRect.y + 92f, cardRect.width - 68f, cardRect.height - 134f), shownText, bodyStyle);

            // Slide Progress Dots
            float dotSpacing = 18f;
            float dotsTotalW = (slides.Length - 1) * dotSpacing;
            float dotY = cardRect.yMax - 26f;
            for (int d = 0; d < slides.Length; d++)
            {
                float dx = cx - dotsTotalW * 0.5f + d * dotSpacing;
                GUI.color = d == idx ? slide.accentColor : new Color(0.45f, 0.50f, 0.60f, 0.55f);
                float dsz = d == idx ? 10f : 7f;
                GUI.DrawTexture(new Rect(dx - dsz * 0.5f, dotY - dsz * 0.5f, dsz, dsz), circleTex);
            }
            GUI.color = Color.white;

            // 5. Bottom Letterbox Controls: Hint + Next / Start + Skip
            float ctrlY = h - letterboxH + (letterboxH - 36f) * 0.5f;
            GUI.Label(
                new Rect(24f, ctrlY, Mathf.Max(220f, w - 410f), 36f),
                "Nhấn [Space] / [Enter] hoặc nhấp khung chữ để tiếp tục  •  [ESC] để bỏ qua",
                new GUIStyle(_subStyle) { fontSize = 12, alignment = TextAnchor.MiddleLeft, normal = { textColor = new Color(0.75f, 0.80f, 0.88f) } }
            );

            bool isFinishedTyping = showLen >= fullBody.Length;
            bool isLastSlide = idx >= slides.Length - 1;
            string nextBtnText = !isFinishedTyping
                ? "HIỆN TOÀN BỘ ▸"
                : (isLastSlide ? "⚔️ BẮT ĐẦU HÀNH TRÌNH" : "CẢNH TIẾP THEO ▸");

            GUI.backgroundColor = isLastSlide && isFinishedTyping
                ? new Color(0.96f, 0.72f, 0.16f)
                : new Color(0.18f, 0.72f, 0.92f);
            if (GUI.Button(new Rect(w - 372f, ctrlY, 210f, 36f), nextBtnText, new GUIStyle(_buttonStyle) { fontSize = 13, fontStyle = FontStyle.Bold }))
            {
                AdvanceStoryPrologueSlide();
            }

            GUI.backgroundColor = new Color(0.32f, 0.36f, 0.44f);
            if (GUI.Button(new Rect(w - 150f, ctrlY, 126f, 36f), "BỎ QUA >>", new GUIStyle(_buttonStyle) { fontSize = 12 }))
            {
                FinishStoryPrologueCutscene();
            }
            GUI.backgroundColor = Color.white;

            // 6. Dramatic Entry Flash Overlay
            if (_prologueFlashAlpha > 0.01f)
            {
                GUI.color = new Color(slide.accentColor.r, slide.accentColor.g, slide.accentColor.b, _prologueFlashAlpha * 0.55f);
                GUI.DrawTexture(new Rect(0f, 0f, w, h), _whiteTex);
                GUI.color = Color.white;
            }
        }

        private void DrawPortraitFrame(Rect rect, Texture2D portraitTex, string fallbackInitials, Color accentColor)
        {
            EnsureVisualNovelTextures();
            GUI.DrawTexture(rect, _vnNameplateTex);

            Rect inner = new Rect(rect.x + 3f, rect.y + 3f, rect.width - 6f, rect.height - 6f);
            if (portraitTex != null)
            {
                GUI.DrawTexture(inner, portraitTex, ScaleMode.ScaleAndCrop, true);
            }
            else
            {
                // Clean glowing silhouette fallback if PNG portrait is not generated yet
                Texture2D glow = ProceduralSprites.GetGlowHalo(64).texture;
                GUI.color = new Color(accentColor.r, accentColor.g, accentColor.b, 0.35f);
                GUI.DrawTexture(inner, glow);
                GUI.color = Color.white;
                GUI.Label(inner, fallbackInitials, new GUIStyle(_titleStyle)
                {
                    fontSize = Mathf.Clamp(Mathf.RoundToInt(rect.height * 0.28f), 26, 44),
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleCenter,
                    normal = { textColor = accentColor }
                });
            }

            // Subtle bottom vignette inside portrait frame + glowing neon border
            GUI.color = new Color(0.02f, 0.03f, 0.06f, 0.45f);
            GUI.DrawTexture(new Rect(inner.x, inner.yMax - 22f, inner.width, 22f), _whiteTex);
            GUI.color = Color.white;
            DrawNeonBorder(rect, accentColor, 2.4f);
        }

        private void DrawStoryDialogueModal(bool isVictory)
        {
            EnsureVisualNovelTextures();
            StoryStageDef stage = _modalStoryStage;
            StoryChapterInfo ch = StoryDatabase.GetChapter(stage.chapterIndex);
            StoryDialogueLine[] lines = isVictory ? stage.victoryDialogue : stage.introDialogue;
            int totalLines = lines != null ? lines.Length : 0;

            float w = Screen.width;
            float h = Screen.height;

            // After all Victory dialogue lines finish (or user skips), present the clean Victory Rewards & Ending Screen
            if (isVictory && _victoryDialogueDoneShowingRewards)
            {
                DrawStoryVictoryRewardsModal(stage, ch);
                return;
            }

            // Subtle atmospheric backdrop dim so arena/world remains visible behind the floating dialogue bar
            GUI.color = new Color(0.01f, 0.015f, 0.035f, 0.48f);
            GUI.DrawTexture(new Rect(0f, 0f, w, h), _whiteTex);
            GUI.color = Color.white;

            int idx = totalLines > 0 ? Mathf.Clamp(_modalDialogueLineIndex, 0, totalLines - 1) : 0;
            StoryDialogueLine curLine = totalLines > 0
                ? lines[idx]
                : new StoryDialogueLine(stage.enemyName, "Hai đấu thủ bước vào thế giao chiến!", false);

            Color playerCyan = new Color(0.28f, 0.92f, 1.00f);
            Color enemyAccent = ResolveEnemyDialogueAccentColor(stage, ch, isVictory);
            Color speakerAccent = curLine.isPlayer ? playerCyan : enemyAccent;

            // 1. Sleek Top Context Pill (Stage title + dialogue step dots)
            float topW = Mathf.Clamp(w * 0.54f, 440f, 680f);
            Rect topPill = new Rect((w - topW) * 0.5f, 22f, topW, 42f);
            GUI.DrawTexture(topPill, _vnDarkTranslucentTex);
            DrawNeonBorder(topPill, new Color(speakerAccent.r, speakerAccent.g, speakerAccent.b, 0.65f), 1.4f);

            string topText = isVictory
                ? $"🏆 CHIẾN THẮNG MÀN {stage.stageNumber}: {stage.stageTitle.ToUpper()}  •  {idx + 1}/{Mathf.Max(1, totalLines)}"
                : $"⚔️ MÀN {stage.stageNumber}: {stage.stageTitle.ToUpper()}  •  {ch.chapterTitle}  •  {idx + 1}/{Mathf.Max(1, totalLines)}";
            GUI.Label(topPill, topText, new GUIStyle(_subStyle)
            {
                fontSize = 15,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = new Color(0.92f, 0.95f, 1f) }
            });

            // 2. Floating Dark Translucent Sequential Dialogue Bar (Lower-Center — per user reference design!)
            float boxW = Mathf.Clamp(w * 0.78f, 680f, 1040f);
            float boxH = Mathf.Clamp(h * 0.25f, 174f, 214f);
            float boxX = (w - boxW) * 0.5f;
            float boxY = h - boxH - Mathf.Clamp(h * 0.065f, 34f, 64f);
            Rect boxRect = new Rect(boxX, boxY, boxW, boxH);

            // Portrait breaks dynamically out of the left edge (Hero) or right edge (Boss/Elite)
            float pSize = Mathf.Clamp(boxH * 0.98f, 162f, 200f);
            float pOverhangTop = 26f;
            Rect portraitRect = curLine.isPlayer
                ? new Rect(boxRect.x - 14f, boxRect.y - pOverhangTop, pSize, pSize)
                : new Rect(boxRect.xMax - pSize + 14f, boxRect.y - pOverhangTop, pSize, pSize);

            // Draw dark translucent dialogue box
            GUI.DrawTexture(boxRect, _vnDarkTranslucentTex);
            // Subtle top inner accent glow bar
            GUI.color = new Color(speakerAccent.r, speakerAccent.g, speakerAccent.b, 0.22f);
            GUI.DrawTexture(new Rect(boxRect.x + 2f, boxRect.y + 2f, boxRect.width - 4f, 4f), _whiteTex);
            GUI.color = Color.white;
            DrawNeonBorder(boxRect, speakerAccent, 2.2f);

            // Draw character portrait on left or right edge
            string portraitKey = ResolveDialoguePortraitKey(stage, curLine.isPlayer, curLine.speaker, isVictory && stage.isMultiPhaseBoss);
            Texture2D portraitTex = ArtAssetLoader.LoadPortraitTexture(portraitKey);
            string initials = curLine.isPlayer ? "NVC" : (stage.kind == StoryStageKind.Creep ? "LÍNH" : (stage.kind == StoryStageKind.Elite ? "ELITE" : "BOSS"));
            DrawPortraitFrame(portraitRect, portraitTex, initials, speakerAccent);

            // Speaker Nameplate perched cleanly on top edge next to portrait
            float textLeft = curLine.isPlayer ? (portraitRect.xMax + 22f) : (boxRect.x + 28f);
            float textRight = curLine.isPlayer ? (boxRect.xMax - 28f) : (portraitRect.x - 22f);
            float textWidth = Mathf.Max(260f, textRight - textLeft);

            float nameW = Mathf.Clamp(textWidth * 0.74f, 280f, 460f);
            float nameX = curLine.isPlayer ? textLeft : (textRight - nameW);
            Rect nameRect = new Rect(nameX, boxRect.y - 22f, nameW, 36f);
            GUI.DrawTexture(nameRect, _vnNameplateTex);
            DrawNeonBorder(nameRect, speakerAccent, 1.8f);

            string speakerDisplay = curLine.isPlayer
                ? $"◈ {curLine.speaker}  •  NHÂN VẬT CHÍNH"
                : $"◈ {curLine.speaker}";
            GUIStyle namePlateStyle = new GUIStyle(_titleStyle)
            {
                fontSize = 18,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = speakerAccent }
            };
            FitSingleLineFont(namePlateStyle, speakerDisplay, nameW - 16f, 13);
            GUI.Label(nameRect, speakerDisplay, namePlateStyle);

            // 3. Single Sequential Typewriter Line (click anywhere inside box to advance!)
            string fullBody = curLine.text ?? "";
            int showLen = Mathf.Clamp(_dialogueRevealedChars, 0, fullBody.Length);
            bool lineDone = showLen >= fullBody.Length;
            bool isLastLine = totalLines == 0 || idx >= totalLines - 1;
            string visibleBody = showLen < fullBody.Length ? (fullBody.Substring(0, showLen) + "▌") : fullBody;

            Rect textRect = new Rect(textLeft, boxRect.y + 24f, textWidth, boxRect.height - 64f);
            if (GUI.Button(textRect, "", GUIStyle.none))
            {
                AdvanceSequentialDialogue(isVictory);
            }
            GUI.Label(textRect, $"« {visibleBody} »", new GUIStyle(GUI.skin.label)
            {
                fontSize = Mathf.Clamp(Mathf.RoundToInt(h * 0.029f), 20, 26),
                fontStyle = FontStyle.Normal,
                alignment = TextAnchor.UpperLeft,
                wordWrap = true,
                normal = { textColor = new Color(0.95f, 0.96f, 0.99f) }
            });

            // 4. Progress Dots (bottom-left of text region) & Pulsing "Tiếp tục ▸" CTA (bottom-right of text region)
            Texture2D circleTex = ProceduralSprites.GetCircle(32).texture;
            float dotY = boxRect.yMax - 22f;
            for (int d = 0; d < totalLines; d++)
            {
                float dx = textLeft + d * 16f;
                GUI.color = d == idx ? speakerAccent : (d < idx ? new Color(speakerAccent.r, speakerAccent.g, speakerAccent.b, 0.45f) : new Color(0.45f, 0.50f, 0.62f, 0.45f));
                float dsz = d == idx ? 9f : 6f;
                GUI.DrawTexture(new Rect(dx, dotY - dsz * 0.5f, dsz, dsz), circleTex);
            }
            GUI.color = Color.white;

            float pulseAlpha = 0.68f + 0.32f * Mathf.Sin(Time.unscaledTime * 5.2f);
            string ctaLabel = !lineDone
                ? "HIỆN TOÀN BỘ ▸"
                : (isLastLine ? (isVictory ? "🏆 XEM PHẦN THƯỞNG ▸" : "⚔️ VÀO TRẬN NGAY! ▸") : "Tiếp tục ▸");

            float ctaW = isLastLine && lineDone ? 240f : 168f;
            Rect ctaRect = new Rect(textRight - ctaW, boxRect.yMax - 40f, ctaW, 34f);
            GUI.backgroundColor = isLastLine && lineDone
                ? (isVictory ? new Color(0.18f, 0.86f, 0.48f) : new Color(0.96f, 0.72f, 0.16f))
                : new Color(speakerAccent.r * 0.35f, speakerAccent.g * 0.35f, speakerAccent.b * 0.35f, 0.90f);
            GUIStyle diagCtaStyle = new GUIStyle(_buttonStyle)
            {
                fontSize = 15,
                fontStyle = FontStyle.Bold,
                normal = { textColor = new Color(1f, 1f, 1f, lineDone ? pulseAlpha : 0.95f) }
            };
            FitSingleLineFont(diagCtaStyle, ctaLabel, ctaW - 14f, 12);
            if (GUI.Button(ctaRect, ctaLabel, diagCtaStyle))
            {
                AdvanceSequentialDialogue(isVictory);
            }
            GUI.backgroundColor = Color.white;

            // 5. Sleek Corner Controls (Back / Skip [ESC]) floating just above the right corner of the box
            float ctrlY = boxRect.y - 44f;
            float skipW = 168f;
            float skipX = curLine.isPlayer ? (boxRect.xMax - skipW) : (boxRect.x);

            GUI.backgroundColor = new Color(0.24f, 0.28f, 0.38f, 0.92f);
            if (GUI.Button(new Rect(skipX, ctrlY, skipW, 34f), isVictory ? "BỎ QUA [ESC] >>" : "CHIẾN LUÔN [ESC]", new GUIStyle(_buttonStyle) { fontSize = 13, fontStyle = FontStyle.Bold }))
            {
                ProceduralAudio.Play(SoundType.MenuClick, 0.78f);
                if (!isVictory) LaunchStoryStageBattle(stage);
                else _victoryDialogueDoneShowingRewards = true;
            }

            if (!isVictory)
            {
                float backW = 122f;
                float backX = curLine.isPlayer ? (skipX - backW - 8f) : (skipX + skipW + 8f);
                GUI.backgroundColor = new Color(0.20f, 0.22f, 0.28f, 0.90f);
                if (GUI.Button(new Rect(backX, ctrlY, backW, 34f), "◀ QUAY LẠI", new GUIStyle(_buttonStyle) { fontSize = 13 }))
                {
                    ProceduralAudio.Play(SoundType.MenuClick, 0.7f);
                    CloseStoryModal();
                }
            }
            GUI.backgroundColor = Color.white;

            // Keyboard hint below box
            GUI.Label(
                new Rect(boxRect.x, boxRect.yMax + 6f, boxRect.width, 24f),
                "Nhấp khung thoại hoặc nhấn [Space] / [Enter] để sang câu tiếp theo  •  [ESC] để bỏ qua",
                new GUIStyle(_subStyle) { fontSize = 14, alignment = TextAnchor.MiddleCenter, normal = { textColor = new Color(0.78f, 0.84f, 0.94f, 0.92f) } }
            );
        }

        private void DrawStoryVictoryRewardsModal(StoryStageDef stage, StoryChapterInfo ch)
        {
            float w = Screen.width;
            float h = Screen.height;
            float modalW = Mathf.Clamp(w * 0.70f, 620f, 840f);
            float modalH = Mathf.Clamp(h * 0.74f, 440f, 600f);
            Rect mRect = new Rect((w - modalW) * 0.5f, (h - modalH) * 0.5f, modalW, modalH);

            Color victoryGreen = new Color(0.28f, 0.96f, 0.55f);
            GUI.DrawTexture(mRect, _guideBgTex);
            DrawNeonBorder(mRect, victoryGreen, 2.6f);

            GUI.Label(
                new Rect(mRect.x + 22f, mRect.y + 16f, mRect.width - 44f, 34f),
                $"🏆 CHIẾN THẮNG MÀN {stage.stageNumber} — {stage.stageTitle.ToUpper()}",
                new GUIStyle(_titleStyle) { fontSize = 21, fontStyle = FontStyle.BoldAndItalic, alignment = TextAnchor.MiddleLeft, normal = { textColor = victoryGreen } }
            );
            string defeatedEnemyDisplay = stage.isMultiPhaseBoss
                ? "Chúa Tể Hỗn Mang (BOSS CUỐI — NGAI VÀNG HỖN MANG)"
                : $"{stage.enemyName} ({stage.enemyTitle})";
            GUI.Label(
                new Rect(mRect.x + 22f, mRect.y + 50f, mRect.width - 44f, 20f),
                $"{ch.chapterTitle}  •  Đã hạ gục: {defeatedEnemyDisplay}",
                new GUIStyle(_subStyle) { fontSize = 12, alignment = TextAnchor.MiddleLeft, normal = { textColor = new Color(0.84f, 0.90f, 0.96f) } }
            );

            GUI.color = new Color(victoryGreen.r, victoryGreen.g, victoryGreen.b, 0.55f);
            GUI.DrawTexture(new Rect(mRect.x + 22f, mRect.y + 74f, mRect.width - 44f, 2f), _whiteTex);
            GUI.color = Color.white;

            float footerH = 68f;
            Rect bodyRect = new Rect(mRect.x + 22f, mRect.y + 84f, mRect.width - 44f, mRect.height - 84f - footerH - 8f);
            GUILayout.BeginArea(bodyRect);
            _storyModalScroll = BeginVerticalOnlyScrollView(_storyModalScroll);
            float innerW = bodyRect.width - 26f;

            // Optional Ending Art Painting banner when completing Final Stage 21
            if (_modalCompletionResult.completedEntireStory)
            {
                Texture2D endArt = ArtAssetLoader.LoadCutsceneTexture("cutscene_ending");
                if (endArt != null)
                {
                    Rect artRect = GUILayoutUtility.GetRect(innerW, Mathf.Clamp(innerW * 0.34f, 150f, 230f));
                    GUI.DrawTexture(artRect, endArt, ScaleMode.ScaleAndCrop, true);
                    DrawNeonBorder(artRect, new Color(1f, 0.86f, 0.28f), 2f);
                    GUILayout.Space(8);
                }
            }

            DrawVictoryRewardsSection(innerW);

            if (!_modalCompletionResult.unlockedWeapon && !_modalCompletionResult.unlockedSkill && !_modalCompletionResult.unlockedChapterLore && !_modalCompletionResult.completedEntireStory)
            {
                DrawSubInfoCard(
                    "⚔️ VƯỢT ẢI THÀNH CÔNG!",
                    $"Bạn đã đánh bại {stage.enemyName} và mở đường tiến vào thử thách tiếp theo trên hành trình minh oan!",
                    victoryGreen,
                    innerW
                );
            }

            GUILayout.EndScrollView();
            GUILayout.EndArea();

            float btnY = mRect.yMax - 54f;
            float btnH = 42f;

            GUI.backgroundColor = new Color(0.30f, 0.36f, 0.48f);
            if (GUI.Button(new Rect(mRect.x + 22f, btnY, 224f, btnH), "VỀ BẢN ĐỒ CỐT TRUYỆN", new GUIStyle(_buttonStyle) { fontSize = 13 }))
            {
                ProceduralAudio.Play(SoundType.MenuClick, 0.75f);
                CloseStoryModal();
                ReturnToStorySelectionAfterMatch();
            }

            if (stage.stageNumber < StoryDatabase.EffectivePlayableStages)
            {
                StoryStageDef nextStage = StoryDatabase.GetStage(stage.stageNumber + 1);
                GUI.backgroundColor = new Color(0.95f, 0.74f, 0.16f);
                if (GUI.Button(new Rect(mRect.xMax - 270f - 22f, btnY, 270f, btnH), $"MÀN TIẾP THEO (MÀN {nextStage.stageNumber}) ▶", new GUIStyle(_buttonStyle) { fontSize = 14, fontStyle = FontStyle.Bold }))
                {
                    ProceduralAudio.Play(SoundType.MenuClick, 0.85f);
                    _selectedStoryChapterIndex = nextStage.chapterIndex;
                    selectedStoryStageNumber = nextStage.stageNumber;
                    ReturnToStorySelectionAfterMatch();
                    OpenStoryIntroModal(nextStage);
                }
            }
            else if (StoryDatabase.IsFinalBossSealed && stage.stageNumber == 20)
            {
                Rect sealedTag = new Rect(mRect.xMax - 300f - 22f, btnY, 300f, btnH);
                GUI.DrawTexture(sealedTag, _darkTex);
                DrawNeonBorder(sealedTag, new Color(0.95f, 0.74f, 0.22f, 0.65f), 1.4f);
                GUIStyle sealedSt = new GUIStyle(EditorBoldLabel())
                {
                    fontSize = 11,
                    alignment = TextAnchor.MiddleCenter,
                    normal = { textColor = new Color(1f, 0.86f, 0.36f) }
                };
                GUI.Label(sealedTag, "🔒 CHƯƠNG CUỐI ĐANG PHONG ẤN (NGÀY THUYẾT TRÌNH)", sealedSt);
            }
            GUI.backgroundColor = Color.white;
        }

        private void DrawVictoryRewardsSection(float width)
        {
            StoryCompletionResult res = _modalCompletionResult;

            if (res.unlockedWeapon || res.unlockedSkill)
            {
                string rewardTitle = "🎁 PHẦN THƯỞNG HẠ GỤC ELITE — MỞ KHÓA TRANG BỊ MỚI!";
                List<string> lines = new List<string>();
                if (res.unlockedWeapon)
                {
                    WeaponData wd = WeaponData.GetDefault(res.rewardWeapon);
                    lines.Add($"• VŨ KHÍ MỚI: {wd.vietnameseTitle} ({GetWeaponShortName(res.rewardWeapon)}) — {wd.description}");
                }
                if (res.unlockedSkill)
                {
                    SkillData sd = SkillData.GetDefault(res.rewardSkill);
                    lines.Add($"• TUYỆT KỸ MỚI: {sd.vietnameseTitle} ({sd.damage} DMG | {sd.manaCost} MP | {sd.cooldown}s) — {sd.description}");
                }
                lines.Add("Bạn có thể trang bị ngay ở khung Trang Bị Nhân Vật Chính bên phải màn hình Cốt Truyện!");
                DrawSubInfoCard(rewardTitle, string.Join("\n", lines), new Color(1f, 0.84f, 0.25f), width);
                GUILayout.Space(5);
            }

            if (res.unlockedChapterLore)
            {
                DrawSubInfoCard(
                    "📖 ĐÃ GIẢI MÃ TÓM TẮT CỐT TRUYỆN CHƯƠNG!",
                    $"Tóm tắt cốt truyện Chương {res.completedChapterIndex} đã được mở khóa hoàn toàn trong bảng chọn chương.",
                    new Color(0.35f, 0.92f, 1f),
                    width
                );
                GUILayout.Space(5);
            }

            if (res.completedEntireStory)
            {
                DrawSubInfoCard(
                    "👑 HOÀN THÀNH CHẾ ĐỘ CỐT TRUYỆN — HÀNH TRÌNH MINH OAN KẾT THÚC!",
                    "Bạn đã đánh bại Vị Vua Hắc Hóa tại Ngai Vàng Hỗn Mang, thu hồi Ảnh Tâm Ngọc và rửa sạch nỗi oan cho Thái Cổ Môn!\n" +
                    "Toàn bộ 6 chương cốt truyện đã được mở khóa. (Sức mạnh cấm kỵ của Boss Cuối đã bị phong ấn vĩnh viễn cùng Ảnh Tâm Ngọc.)",
                    new Color(1f, 0.86f, 0.28f),
                    width
                );
            }
        }

        private void DrawStoryDefeatTauntModal()
        {
            StoryStageDef stage = _modalStoryStage;
            float w = Screen.width;
            float h = Screen.height;
            float modalW = Mathf.Clamp(w * 0.62f, 540f, 700f);
            float modalH = Mathf.Clamp(h * 0.56f, 340f, 430f);
            Rect mRect = new Rect((w - modalW) * 0.5f, (h - modalH) * 0.5f, modalW, modalH);

            Color crimson = new Color(0.95f, 0.22f, 0.28f);
            GUI.DrawTexture(mRect, _guideBgTex);
            DrawNeonBorder(mRect, crimson, 2.8f);

            string phaseTag = (stage.isMultiPhaseBoss && _modalDefeatedInPhase2) ? " (PHASE 2 — CHÚA TỂ HỖN MANG)" : "";
            GUI.Label(
                new Rect(mRect.x + 20f, mRect.y + 18f, mRect.width - 40f, 34f),
                "💀 THẤT BẠI — ĐỐI THỦ CHẾ NHẠO",
                new GUIStyle(_titleStyle) { fontSize = 23, fontStyle = FontStyle.BoldAndItalic, normal = { textColor = crimson } }
            );
            GUI.Label(
                new Rect(mRect.x + 20f, mRect.y + 52f, mRect.width - 40f, 22f),
                $"Màn {stage.stageNumber}: {stage.enemyName} — {stage.enemyTitle}{phaseTag}",
                new GUIStyle(_subStyle) { fontSize = 13, fontStyle = FontStyle.Bold, normal = { textColor = new Color(1f, 0.82f, 0.45f) } }
            );

            // Dramatic Taunt Quote Box with Opponent Portrait (V2)
            Rect quoteRect = new Rect(mRect.x + 28f, mRect.y + 88f, mRect.width - 56f, modalH - 178f);
            GUI.DrawTexture(quoteRect, _p2PanelBgTex);
            DrawNeonBorder(quoteRect, new Color(1f, 0.36f, 0.32f, 0.85f), 1.8f);

            float pSz = Mathf.Clamp(quoteRect.height - 20f, 108f, 148f);
            Rect enemyPortRect = new Rect(quoteRect.x + 12f, quoteRect.y + (quoteRect.height - pSz) * 0.5f, pSz, pSz);
            string tauntSpeakerName = (stage.isMultiPhaseBoss && _modalDefeatedInPhase2) ? "Chúa Tể Hỗn Mang" : stage.enemyName;
            string tauntPortKey = ResolveDialoguePortraitKey(stage, false, tauntSpeakerName, _modalDefeatedInPhase2);
            string tauntFallback = stage.kind == StoryStageKind.Creep ? "LÍNH" : (stage.kind == StoryStageKind.Elite ? "ELITE" : "BOSS");
            DrawPortraitFrame(enemyPortRect, ArtAssetLoader.LoadPortraitTexture(tauntPortKey), tauntFallback, crimson);

            float qTextX = enemyPortRect.xMax + 18f;
            float qTextW = Mathf.Max(200f, quoteRect.xMax - qTextX - 16f);

            GUIStyle speakerStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 16,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.UpperLeft,
                normal = { textColor = new Color(1f, 0.62f, 0.45f) }
            };
            GUI.Label(new Rect(qTextX, quoteRect.y + 12f, qTextW, 26f), $"🔴 {tauntSpeakerName} nói:", speakerStyle);

            GUIStyle tauntStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 20,
                fontStyle = FontStyle.Italic,
                wordWrap = true,
                alignment = TextAnchor.MiddleLeft,
                normal = { textColor = new Color(0.98f, 0.94f, 0.92f) }
            };
            GUI.Label(new Rect(qTextX, quoteRect.y + 40f, qTextW, quoteRect.height - 54f), $"« {_modalDefeatTauntText} »", tauntStyle);

            // Footer buttons
            float btnY = mRect.yMax - 62f;
            float btnH = 44f;
            float gap = 10f;
            float btnW = (mRect.width - 56f - gap * 2f) / 3f;
            float bx = mRect.x + 28f;

            GUI.backgroundColor = new Color(0.30f, 0.35f, 0.44f);
            if (GUI.Button(new Rect(bx, btnY, btnW, btnH), "VỀ CHỌN MÀN", new GUIStyle(_buttonStyle) { fontSize = 13 }))
            {
                ProceduralAudio.Play(SoundType.MenuClick, 0.7f);
                CloseStoryModal();
                ReturnToStorySelectionAfterMatch();
            }

            GUI.backgroundColor = new Color(0.24f, 0.56f, 0.88f);
            if (GUI.Button(new Rect(bx + btnW + gap, btnY, btnW, btnH), "ĐỔI TRANG BỊ", new GUIStyle(_buttonStyle) { fontSize = 13 }))
            {
                ProceduralAudio.Play(SoundType.MenuClick, 0.75f);
                CloseStoryModal();
                ReturnToStorySelectionAfterMatch();
            }

            GUI.backgroundColor = new Color(0.94f, 0.34f, 0.24f);
            if (GUI.Button(new Rect(bx + (btnW + gap) * 2f, btnY, btnW, btnH), "⚔️ THỬ LẠI NGAY", new GUIStyle(_buttonStyle) { fontSize = 14, fontStyle = FontStyle.Bold }))
            {
                ProceduralAudio.Play(SoundType.MenuClick, 0.85f);
                LaunchStoryStageBattle(stage);
            }
            GUI.backgroundColor = Color.white;
        }

        public void DrawStoryBossOverlays()
        {
            float w = Screen.width;
            float h = Screen.height;

            // Phase Transition Cinema Letterbox + Dark Storm Wash + Fullscreen Flash (works in BOTH Story Mode & Boss Raid!)
            if (_phaseCinematicLetterboxCurrent > 0.005f)
            {
                float t = Mathf.Clamp01(_phaseCinematicLetterboxCurrent);
                float barH = Mathf.Round(h * 0.125f * t);

                // Atmospheric dark wash over battlefield so Boss glow & lightning pop dramatically
                GUI.color = new Color(0.04f, 0.01f, 0.07f, 0.30f * t);
                GUI.DrawTexture(new Rect(0f, barH, w, h - barH * 2f), _whiteTex);

                // Top & bottom cinema black letterbox bars
                GUI.color = new Color(0.02f, 0.01f, 0.04f, 0.96f);
                GUI.DrawTexture(new Rect(0f, 0f, w, barH), _whiteTex);
                GUI.DrawTexture(new Rect(0f, h - barH, w, barH), _whiteTex);

                // Glowing crimson-gold cinema hairline accent borders
                GUI.color = new Color(_phaseCinematicAccent.r, _phaseCinematicAccent.g, _phaseCinematicAccent.b, 0.92f * t);
                GUI.DrawTexture(new Rect(0f, barH - 2f, w, 2.5f), _whiteTex);
                GUI.DrawTexture(new Rect(0f, h - barH, w, 2.5f), _whiteTex);
                GUI.color = Color.white;

                if (t > 0.45f && (!string.IsNullOrEmpty(_phaseCinematicTitle) || !string.IsNullOrEmpty(_phaseCinematicSubtitle)))
                {
                    float textAlpha = Mathf.Clamp01((t - 0.45f) / 0.55f);
                    GUI.color = new Color(1f, 1f, 1f, textAlpha);
                    if (!string.IsNullOrEmpty(_phaseCinematicTitle))
                    {
                        Rect titleR = new Rect(0f, h - barH + 6f, w, Mathf.Max(26f, barH * 0.44f));
                        GUI.Label(titleR, _phaseCinematicTitle, new GUIStyle(EditorBoldLabel())
                        {
                            fontSize = Mathf.Clamp(Mathf.RoundToInt(h * 0.024f), 16, 26),
                            alignment = TextAnchor.MiddleCenter,
                            normal = { textColor = _phaseCinematicAccent }
                        });
                    }
                    if (!string.IsNullOrEmpty(_phaseCinematicSubtitle))
                    {
                        Rect subR = new Rect(w * 0.08f, h - barH * 0.50f, w * 0.84f, Mathf.Max(22f, barH * 0.42f));
                        GUI.Label(subR, _phaseCinematicSubtitle, new GUIStyle(EditorBoldLabel())
                        {
                            fontSize = Mathf.Clamp(Mathf.RoundToInt(h * 0.018f), 13, 19),
                            fontStyle = FontStyle.Italic,
                            alignment = TextAnchor.MiddleCenter,
                            wordWrap = true,
                            normal = { textColor = new Color(0.95f, 0.92f, 0.98f) }
                        });
                    }
                    GUI.color = Color.white;
                }
            }

            if (_fullscreenFlashTimer > 0f)
            {
                float ratio = Mathf.Clamp01(_fullscreenFlashTimer / _fullscreenFlashDuration);
                float alpha = Mathf.Pow(ratio, 1.35f) * 0.88f;
                GUI.color = new Color(_fullscreenFlashColor.r, _fullscreenFlashColor.g, _fullscreenFlashColor.b, alpha);
                GUI.DrawTexture(new Rect(0f, 0f, w, h), _whiteTex);
                GUI.color = Color.white;
            }

            bool isRaid = Raid.BossRaidManager.IsRaidActiveGlobal;
            Fighters.FighterController activeBoss = isRaid ? Raid.BossRaidManager.Instance.RaidBoss : (isStoryModeMatch ? p2 : null);
            if (activeBoss == null || activeBoss.bossMechanic == null || !activeBoss.bossMechanic.isActive)
                return;

            BossMechanicController bmc = activeBoss.bossMechanic;

            // Cinematic impact edge flash for Final Boss / Elite heavy & ultimate slams (timer decremented once/frame in Update)
            if (_bossImpactFlashTimer > 0f)
            {
                float a = Mathf.Clamp01(_bossImpactFlashTimer / _bossImpactFlashDuration) * 0.28f;
                GUI.color = new Color(_bossImpactFlashColor.r, _bossImpactFlashColor.g, _bossImpactFlashColor.b, a);
                float rim = 38f;
                GUI.DrawTexture(new Rect(0f, 0f, w, rim), _whiteTex);
                GUI.DrawTexture(new Rect(0f, h - rim, w, rim), _whiteTex);
                GUI.DrawTexture(new Rect(0f, rim, rim, h - rim * 2f), _whiteTex);
                GUI.DrawTexture(new Rect(w - rim, rim, rim, h - rim * 2f), _whiteTex);
                GUI.color = Color.white;
            }

            // Elite 2: Permanent Bloodmoon Domain 4-corner fog + periodic 1s full-screen blind fog
            DrawBloodmoonFogOverlay(w, h, bmc);

            // Final Boss 2-Phase Grand Header Banner (Story Mode only — Raid uses its own top Boss Raid HUD bar)
            if (!isRaid && bmc.mechanicId == BossMechanicId.FinalBoss_TwoPhaseSovereign && (matchState == MatchState.Fighting || matchState == MatchState.RoundIntro))
            {
                bool isP2 = bmc.currentBossPhase >= 2;
                Color phaseCol = isP2 ? new Color(0.95f, 0.16f, 0.48f) : new Color(1.00f, 0.84f, 0.24f);
                string phaseLabel = isP2
                    ? "👑 CHÚA TỂ HỖN MANG — NGAI VÀNG ĐỔ VỠ"
                    : "👑 HOÀNG ĐẾ PHÁN QUYẾT — ĐẠI ĐIỆN HOÀNG KIM";

                float hdrW = Mathf.Clamp(w * 0.46f, 430f, 580f);
                Rect hdrRect = new Rect((w - hdrW) * 0.5f, h - 108f, hdrW, 28f);
                GUI.DrawTexture(hdrRect, _darkTex);
                DrawNeonBorder(hdrRect, phaseCol, 1.8f);
                GUI.Label(
                    hdrRect,
                    phaseLabel,
                    new GUIStyle(EditorBoldLabel()) { fontSize = 14, alignment = TextAnchor.MiddleCenter, normal = { textColor = phaseCol } }
                );
            }

            // Active Boss Mechanic Status Banner (placed cleanly below Arena label yMax=130)
            if (!string.IsNullOrEmpty(bmc.activeMechanicStatusText) && matchState == MatchState.Fighting)
            {
                float bW = Mathf.Clamp(w * 0.42f, 420f, 560f);
                float bH = 26f;
                Rect bRect = new Rect((w - bW) * 0.5f, 136f, bW, bH);
                GUI.DrawTexture(bRect, _darkTex);
                DrawNeonBorder(bRect, bmc.activeMechanicStatusColor, 1.4f);
                GUIStyle mechStyle = new GUIStyle(EditorBoldLabel()) { fontSize = 14, alignment = TextAnchor.MiddleCenter, normal = { textColor = bmc.activeMechanicStatusColor } };
                FitSingleLineFont(mechStyle, bmc.activeMechanicStatusText, bW - 14f, 11);
                GUI.Label(bRect, bmc.activeMechanicStatusText, mechStyle);
            }

            // Virtual Armor Shield Bar (Elite 4 Cyber Titan Morph 200 Shield)
            if (bmc.virtualShieldMaxHp > 0 && bmc.virtualShieldHp > 0 && matchState == MatchState.Fighting)
            {
                float sW = 310f;
                float sH = 24f;
                Rect sBg = new Rect((w - sW) * 0.5f, 166f, sW, sH);
                GUI.DrawTexture(sBg, _darkTex);
                float ratio = Mathf.Clamp01((float)bmc.virtualShieldHp / bmc.virtualShieldMaxHp);
                GUI.color = new Color(0.42f, 0.72f, 1.00f);
                GUI.DrawTexture(new Rect(sBg.x, sBg.y, sBg.width * ratio, sBg.height), _whiteTex);
                GUI.color = Color.white;
                DrawNeonBorder(sBg, new Color(0.00f, 0.90f, 1.00f), 1.4f);
                GUI.Label(
                    sBg,
                    $"GIÁP ẢO TITAN: {bmc.virtualShieldHp} / {bmc.virtualShieldMaxHp}",
                    new GUIStyle(EditorBoldLabel()) { fontSize = 13, alignment = TextAnchor.MiddleCenter, normal = { textColor = Color.white } }
                );
            }

            // Elite 5: Astral Twin HP Bar & Space Shatter Crack Progress Bar
            if (bmc.mechanicId == BossMechanicId.Elite5_AstralAnomaly && matchState == MatchState.Fighting)
            {
                if (bmc.isSpaceShatterRitualActive)
                {
                    float cW = 460f;
                    float cH = 26f;
                    Rect cBg = new Rect((w - cW) * 0.5f, 166f, cW, cH);
                    GUI.DrawTexture(cBg, _darkTex);
                    float ratio = Mathf.Clamp01(bmc.spaceShatterCrackPercent / 100f);
                    GUI.color = Color.Lerp(new Color(0.60f, 0.85f, 1.00f), new Color(1.00f, 0.20f, 0.35f), ratio);
                    GUI.DrawTexture(new Rect(cBg.x, cBg.y, cBg.width * ratio, cBg.height), _whiteTex);
                    GUI.color = Color.white;
                    DrawNeonBorder(cBg, new Color(0.96f, 0.72f, 0.25f), 1.5f);
                    string crackTxt = $"VẾT NỨT KHÔNG GIAN: {Mathf.RoundToInt(bmc.spaceShatterCrackPercent)}%  •  CÒN {bmc.remainingAstralPillars}/4 CỘT ĐÁ CỔ!";
                    GUIStyle crackSt = new GUIStyle(EditorBoldLabel()) { fontSize = 14, alignment = TextAnchor.MiddleCenter, normal = { textColor = Color.white } };
                    FitSingleLineFont(crackSt, crackTxt, cW - 14f, 11);
                    GUI.Label(cBg, crackTxt, crackSt);
                }
                else if (bmc.ActiveAstralTwin != null && !bmc.ActiveAstralTwin.isIncapacitated)
                {
                    float tW = 300f;
                    float tH = 22f;
                    Rect tBg = new Rect((w - tW) * 0.5f, 166f, tW, tH);
                    GUI.DrawTexture(tBg, _darkTex);
                    float ratio = Mathf.Clamp01((float)bmc.ActiveAstralTwin.currentHp / Mathf.Max(1, bmc.ActiveAstralTwin.maxHp));
                    GUI.color = new Color(0.62f, 0.86f, 1.00f);
                    GUI.DrawTexture(new Rect(tBg.x, tBg.y, tBg.width * ratio, tBg.height), _whiteTex);
                    GUI.color = Color.white;
                    DrawNeonBorder(tBg, new Color(0.96f, 0.72f, 0.25f), 1.4f);
                    GUI.Label(
                        tBg,
                        $"SONG THỂ TINH TÚ: {bmc.ActiveAstralTwin.currentHp} / {bmc.ActiveAstralTwin.maxHp}",
                        new GUIStyle(EditorBoldLabel()) { fontSize = 13, alignment = TextAnchor.MiddleCenter, normal = { textColor = Color.white } }
                    );
                }

                if (p1 != null && p1.sealedSkillSlot > 0 && p1.sealedSkillTimer > 0f)
                {
                    Rect sealRect = new Rect(14f, h - 110f, 290f, 26f);
                    GUI.DrawTexture(sealRect, _darkTex);
                    DrawNeonBorder(sealRect, new Color(0.96f, 0.72f, 0.25f), 1.4f);
                    string sealText = p1.sealedSkillSlot == 3
                        ? $"🔒 PHONG ẤN CẢ 2 CHIÊU: {p1.sealedSkillTimer:F1}s"
                        : $"🔒 PHONG ẤN CHIÊU {p1.sealedSkillSlot}: {p1.sealedSkillTimer:F1}s";
                    GUI.Label(
                        sealRect,
                        sealText,
                        new GUIStyle(EditorBoldLabel()) { fontSize = 13, alignment = TextAnchor.MiddleCenter, normal = { textColor = new Color(1f, 0.82f, 0.32f) } }
                    );
                }
            }

            // Elite 2: Bloodmoon Domain Cutscene Pause Overlay (Time.timeScale == 0f)
            if (bmc.isBloodmoonCutsceneActive)
            {
                GUI.color = new Color(0.06f, 0.0f, 0.01f, 0.72f);
                GUI.DrawTexture(new Rect(0f, 0f, w, h), _whiteTex);
                GUI.color = Color.white;

                float boxW = Mathf.Clamp(w * 0.62f, 520f, 760f);
                float boxH = 190f;
                Rect boxRect = new Rect((w - boxW) * 0.5f, h * 0.56f, boxW, boxH);
                GUI.DrawTexture(boxRect, _p2PanelBgTex);
                DrawNeonBorder(boxRect, new Color(0.92f, 0.12f, 0.18f), 2.6f);

                GUI.Label(
                    new Rect(boxRect.x + 20f, boxRect.y + 16f, boxRect.width - 40f, 28f),
                    "🔴 THỦ LĨNH HUYẾT NGUYỆT — KÍCH HOẠT KẾT GIỚI",
                    new GUIStyle(_titleStyle) { fontSize = 17, fontStyle = FontStyle.BoldAndItalic, alignment = TextAnchor.MiddleLeft, normal = { textColor = new Color(1f, 0.28f, 0.30f) } }
                );

                GUI.Label(
                    new Rect(boxRect.x + 24f, boxRect.y + 58f, boxRect.width - 48f, 76f),
                    $"\"{bmc.CurrentBloodmoonCutsceneLine}\"",
                    new GUIStyle(GUI.skin.label) { fontSize = 22, fontStyle = FontStyle.BoldAndItalic, wordWrap = true, alignment = TextAnchor.MiddleCenter, normal = { textColor = Color.white } }
                );

                GUI.Label(
                    new Rect(boxRect.x + 20f, boxRect.yMax - 34f, boxRect.width - 40f, 22f),
                    $"({bmc.CurrentBloodmoonCutsceneLineNumber}/{bmc.TotalBloodmoonCutsceneLines})  •  Nhấn [Space] / [Enter] hoặc nhấp chuột để tiếp tục",
                    new GUIStyle(_subStyle) { fontSize = 11, alignment = TextAnchor.MiddleRight, normal = { textColor = new Color(1f, 0.74f, 0.72f) } }
                );
            }
        }

        private void ReturnToStorySelectionAfterMatch()
        {
            isStoryModeMatch = false;
            activeStoryStage = null;
            if (matchState != MatchState.Selection)
            {
                currentMenuMode = GameMenuMode.StoryModeSetup;
                ReturnToSelection();
            }
            else
            {
                RestoreStandardFighterDefaults();
                currentMenuMode = GameMenuMode.StoryModeSetup;
                ApplyPreviewToFighters(false);
            }
            EnsureValidStorySelection();
            SanitizeStoryPlayerLoadout();
        }
    }
}
