using System;
using System.Collections;
using UnityEngine;
using ShadowFight2D.Core;
using ShadowFight2D.Fighters;
using ShadowFight2D.Weapons;
using ShadowFight2D.Skills;
using ShadowFight2D.Audio;
using ShadowFight2D.VFX;
using ShadowFight2D.Network;

namespace ShadowFight2D.UI
{
    public class FightHUD : MonoBehaviour
    {
        public static FightHUD Instance;

        public FighterController p1;
        public FighterController p2;

        public int p1RoundWins = 0;
        public int p2RoundWins = 0;
        public int currentRound = 1;
        public float matchTimer = 99f;
        public MatchState matchState = MatchState.Selection;

        // Selection variables
        public WeaponType p1SelectedWeapon = WeaponType.Katana;
        public SkillId p1SelectedSkill1 = SkillId.ShadowStep;
        public SkillId p1SelectedSkill2 = SkillId.DarkSurge;

        public WeaponType p2SelectedWeapon = WeaponType.Spear;
        public SkillId p2SelectedSkill1 = SkillId.CycloneSpin;
        public SkillId p2SelectedSkill2 = SkillId.MeteorSlam;
        public ControlType p2ControlType = ControlType.AI_Medium;

        // Mirror Network settings
        public string serverIpInput = "127.0.0.1";

        // Banner announcement
        private string _bannerText = "";
        private float _bannerTimer = 0f;

        // Round Intro Countdown
        public string introMainText = "";
        public string introSubText = "";
        public Color introTextColor = Color.yellow;
        private Coroutine _countdownCoroutine;

        // Smooth HP ghosting
        private float _p1GhostHp = 1000f;
        private float _p2GhostHp = 1000f;

        private GUIStyle _titleStyle;
        private GUIStyle _subStyle;
        private GUIStyle _barBgStyle;
        private GUIStyle _buttonStyle;
        private GUIStyle _comboStyle;

        private Texture2D _whiteTex;
        private Texture2D _darkTex;
        private Texture2D _p1BarTex;
        private Texture2D _p2BarTex;
        private Texture2D _manaBarTex;
        private Texture2D _ghostBarTex;

        private void Awake()
        {
            Instance = this;
            InitTextures();
        }

        private void InitTextures()
        {
            _whiteTex = MakeTex(2, 2, Color.white);
            _darkTex = MakeTex(2, 2, new Color(0.05f, 0.06f, 0.08f, 0.92f));
            _p1BarTex = MakeTex(2, 2, new Color(0.0f, 0.85f, 1f));
            _p2BarTex = MakeTex(2, 2, new Color(1f, 0.15f, 0.3f));
            _manaBarTex = MakeTex(2, 2, new Color(0.2f, 0.5f, 1f));
            _ghostBarTex = MakeTex(2, 2, new Color(1f, 0.9f, 0.4f, 0.8f));
        }

        private Texture2D MakeTex(int width, int height, Color col)
        {
            Color[] pix = new Color[width * height];
            for (int i = 0; i < pix.Length; ++i) pix[i] = col;
            Texture2D result = new Texture2D(width, height);
            result.SetPixels(pix);
            result.Apply();
            return result;
        }

        private void Update()
        {
            if (matchState == MatchState.Paused)
            {
                return;
            }

            if (p1 != null) _p1GhostHp = Mathf.MoveTowards(_p1GhostHp, p1.currentHealth, Time.deltaTime * 350f);
            if (p2 != null) _p2GhostHp = Mathf.MoveTowards(_p2GhostHp, p2.currentHealth, Time.deltaTime * 350f);

            if (_bannerTimer > 0)
            {
                _bannerTimer -= Time.deltaTime;
                if (_bannerTimer <= 0) _bannerText = "";
            }

            // Quick Restart key
            if (InputHelper.IsKeyDown(KeyCode.R))
            {
                RestartMatch();
            }

            // Tab to toggle Selection menu
            if (InputHelper.IsKeyDown(KeyCode.Tab))
            {
                if (matchState == MatchState.Selection)
                {
                    StartDuel();
                }
                else if (matchState != MatchState.Paused)
                {
                    ReturnToSelection();
                }
            }
        }

        public void ShowBanner(string text, float duration = 2.5f)
        {
            _bannerText = text;
            _bannerTimer = duration;
        }

        private void SetupStyles()
        {
            if (_titleStyle != null) return;

            _titleStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 28,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter
            };
            _titleStyle.normal.textColor = Color.white;

            _subStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 14,
                alignment = TextAnchor.MiddleCenter
            };
            _subStyle.normal.textColor = new Color(0.8f, 0.85f, 0.9f);

            _comboStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 26,
                fontStyle = FontStyle.BoldAndItalic,
                alignment = TextAnchor.MiddleCenter
            };
            _comboStyle.normal.textColor = new Color(1f, 0.85f, 0.2f);

            _buttonStyle = new GUIStyle(GUI.skin.button)
            {
                fontSize = 15,
                fontStyle = FontStyle.Bold
            };
        }

        private void OnGUI()
        {
            SetupStyles();

            if (matchState == MatchState.Selection)
            {
                DrawSelectionScreen();
            }
            else
            {
                DrawInGameHUD();
                DrawControlsOverlay();

                if (matchState == MatchState.RoundIntro)
                {
                    DrawRoundIntroOverlay();
                }
                else if (matchState == MatchState.Paused)
                {
                    DrawPauseMenu();
                }
            }

            if (!string.IsNullOrEmpty(_bannerText) && matchState != MatchState.RoundIntro && matchState != MatchState.Paused)
            {
                DrawBanner();
            }
        }

        // --- SELECTION SCREEN ---
        private void DrawSelectionScreen()
        {
            float w = Screen.width;
            float h = Screen.height;

            // Background
            GUI.DrawTexture(new Rect(0, 0, w, h), _darkTex);

            // Title
            GUIStyle bigTitle = new GUIStyle(_titleStyle) { fontSize = 36, fontStyle = FontStyle.BoldAndItalic };
            bigTitle.normal.textColor = Color.yellow;
            GUI.Label(new Rect(0, 10, w, 46), "⚔️ SHADOW FIGHT: DUEL OF SPHERES ⚔️", bigTitle);
            GUI.Label(new Rect(0, 54, w, 26), "CHọN VŨ KHÍ & CHIÊU THỨC RÒI VÀO TRẬN ĐẤU!", new GUIStyle(_subStyle) { fontSize = 16 });

            // Mirror Network Bar
            float netBarW = w * 0.98f;
            DrawMirrorNetworkBar(new Rect((w - netBarW) * 0.5f, 86f, netBarW, 52f));

            float gap = 8f;
            float panelWidth = w * 0.49f - gap;
            float panelHeight = h - 220f;
            float p1X = gap * 0.5f;
            float p2X = w * 0.5f + gap * 0.5f;
            float topY = 146f;


            // Player 1 Card (Cyan)
            DrawPlayerSelectionPanel(new Rect(p1X, topY, panelWidth, panelHeight), 1);

            // Player 2 Card (Crimson)
            DrawPlayerSelectionPanel(new Rect(p2X, topY, panelWidth, panelHeight), 2);

            // Center VS Badge
            float vsW = 72f;
            float vsH = 50f;
            Rect vsRect = new Rect((w - vsW) * 0.5f, topY + panelHeight * 0.42f, vsW, vsH);
            GUI.DrawTexture(vsRect, MakeTex(2, 2, new Color(0.15f, 0.1f, 0.05f, 0.98f)));
            GUI.Label(vsRect, "VS", new GUIStyle(_titleStyle) { fontSize = 30, normal = { textColor = Color.yellow } });

            // Bottom Start Duel Button
            float btnW = 480f;
            float btnH = 62f;
            Rect startRect = new Rect((w - btnW) * 0.5f, h - 78f, btnW, btnH);
            GUI.backgroundColor = new Color(0.12f, 0.88f, 0.38f);
            GUIStyle startStyle = new GUIStyle(_buttonStyle) { fontSize = 22, fontStyle = FontStyle.BoldAndItalic };
            if (GUI.Button(startRect, "⚔️ SẴN SÀNG - VÀO TRẬN ĐẤU (FIGHT!) ⚔️", startStyle))
            {
                ProceduralAudio.Play(SoundType.MenuClick, 0.8f);
                StartDuel();
            }
            GUI.backgroundColor = Color.white;
        }


        private void DrawMirrorNetworkBar(Rect rect)
        {
            GUI.DrawTexture(rect, MakeTex(2, 2, new Color(0.08f, 0.1f, 0.14f, 0.95f)));

            var net = ShadowNetworkManager.Instance;
            if (net == null) return;

            GUILayout.BeginArea(new Rect(rect.x + 12, rect.y + 6, rect.width - 24, rect.height - 12));
            GUILayout.BeginHorizontal();

            if (!net.IsNetworkActive)
            {
                GUI.color = new Color(0.85f, 0.85f, 0.85f);
                GUILayout.Label("🌐 MIRROR:", EditorBoldLabel(), GUILayout.Width(85));
                GUI.color = Color.white;

                // Host button
                GUI.backgroundColor = new Color(0.2f, 0.8f, 0.95f);
                if (GUILayout.Button("👑 HOST (P1)", GUILayout.Height(30), GUILayout.Width(115)))
                {
                    ProceduralAudio.Play(SoundType.MenuClick, 0.8f);
                    net.StartHostMatch();
                }

                // Dedicated Server button
                GUI.backgroundColor = new Color(0.95f, 0.75f, 0.2f);
                if (GUILayout.Button("🖥️ SERVER RIÊNG", GUILayout.Height(30), GUILayout.Width(135)))
                {
                    ProceduralAudio.Play(SoundType.MenuClick, 0.8f);
                    net.StartDedicatedServer();
                }

                GUILayout.Space(6);
                GUILayout.Label("IP:", EditorBoldLabel(), GUILayout.Width(25));
                serverIpInput = GUILayout.TextField(serverIpInput, GUILayout.Width(105), GUILayout.Height(28));

                // Join button
                GUI.backgroundColor = new Color(1f, 0.35f, 0.45f);
                if (GUILayout.Button("🔗 VÀO PHÒNG", GUILayout.Height(30), GUILayout.Width(125)))
                {
                    ProceduralAudio.Play(SoundType.MenuClick, 0.8f);
                    net.JoinMatch(serverIpInput);
                }
                GUI.backgroundColor = Color.white;
            }
            else if (net.CurrentRole == NetworkPlayRole.DedicatedServer)
            {
                GUI.color = new Color(1f, 0.85f, 0.3f);
                string p1Status = net.p1ConnectionId != -1 ? "P1: Đã Vào" : "P1: Chờ...";
                string p2Status = net.p2ConnectionId != -1 ? "P2: Đã Vào" : "P2: Chờ...";
                GUILayout.Label($"🖥️ DEDICATED SERVER | {p1Status} | {p2Status} | Khách: {net.ConnectedClientsCount}", EditorBoldLabel(), GUILayout.Width(rect.width - 180));
                GUI.color = Color.white;

                GUI.backgroundColor = new Color(0.9f, 0.25f, 0.25f);
                if (GUILayout.Button("⏹️ DỪNG SERVER", GUILayout.Height(30), GUILayout.Width(150)))
                {
                    ProceduralAudio.Play(SoundType.MenuClick, 0.8f);
                    net.StopMatch();
                }
                GUI.backgroundColor = Color.white;
            }
            else if (net.CurrentRole == NetworkPlayRole.Host)
            {
                GUI.color = Color.cyan;
                string statusText = net.ConnectedClientsCount > 0
                    ? $"👑 ĐANG HOST (PORT 7777) - ĐỐI THỦ ĐÃ VÀO ({net.ConnectedClientsCount}/1)"
                    : "👑 ĐANG HOST (PORT 7777) - ĐANG CHỜ ĐỐI THỦ VÀO...";
                GUILayout.Label(statusText, EditorBoldLabel(), GUILayout.Width(rect.width - 180));
                GUI.color = Color.white;

                GUI.backgroundColor = new Color(0.9f, 0.25f, 0.25f);
                if (GUILayout.Button("⏹️ HỦY PHÒNG", GUILayout.Height(30), GUILayout.Width(150)))
                {
                    ProceduralAudio.Play(SoundType.MenuClick, 0.8f);
                    net.StopMatch();
                }
                GUI.backgroundColor = Color.white;
            }
            else if (net.CurrentRole == NetworkPlayRole.Client)
            {
                GUI.color = new Color(1f, 0.4f, 0.5f);
                string roleText = net.assignedLocalPlayerId == 1 ? "PLAYER 1 (XANH)" : (net.assignedLocalPlayerId == 2 ? "PLAYER 2 (ĐỎ)" : "KHÁN GIẢ");
                GUILayout.Label($"🔗 ĐÃ VÀO PHÒNG ({net.networkAddress}) - VỊ TRÍ: {roleText} - PING: {net.RoundTripTime:F0}ms", EditorBoldLabel(), GUILayout.Width(rect.width - 180));
                GUI.color = Color.white;

                GUI.backgroundColor = new Color(0.9f, 0.25f, 0.25f);
                if (GUILayout.Button("⏹️ RỜI PHÒNG", GUILayout.Height(30), GUILayout.Width(150)))
                {
                    ProceduralAudio.Play(SoundType.MenuClick, 0.8f);
                    net.StopMatch();
                }
                GUI.backgroundColor = Color.white;
            }

            GUILayout.EndHorizontal();
            GUILayout.EndArea();
        }

        private void DrawPlayerSelectionPanel(Rect rect, int playerNum)
        {
            // Panel background with colored tint
            Color pColor = playerNum == 1 ? Color.cyan : new Color(1f, 0.3f, 0.4f);
            Color panelBg = playerNum == 1
                ? new Color(0.02f, 0.07f, 0.12f, 0.97f)
                : new Color(0.12f, 0.02f, 0.04f, 0.97f);
            GUI.DrawTexture(rect, MakeTex(2, 2, panelBg));

            // Colored top border
            GUI.color = pColor;
            GUI.DrawTexture(new Rect(rect.x, rect.y, rect.width, 5f), _whiteTex);
            GUI.color = Color.white;

            GUILayout.BeginArea(new Rect(rect.x + 18, rect.y + 16, rect.width - 36, rect.height - 32));

            // Player Header
            GUIStyle headerStyle = new GUIStyle(_titleStyle) { fontSize = 26, fontStyle = FontStyle.BoldAndItalic };
            headerStyle.normal.textColor = pColor;
            GUILayout.Label(playerNum == 1 ? "★ PLAYER 1  —  (XANH CYAN)" : "★ PLAYER 2  —  (ĐỎ CRIMSON)", headerStyle);

            GUILayout.Space(14);

            // ── WEAPON SELECTION ──
            GUIStyle sectionLabel = new GUIStyle(GUI.skin.label)
            {
                fontStyle = FontStyle.Bold,
                fontSize = 18,
                normal = { textColor = new Color(1f, 0.92f, 0.6f) }
            };
            GUILayout.Label("⛳ CHỌN VŨ KHÍ (WEAPON):", sectionLabel);
            GUILayout.Space(6);

            WeaponType curW = playerNum == 1 ? p1SelectedWeapon : p2SelectedWeapon;
            GUILayout.BeginHorizontal();
            foreach (WeaponType wt in Enum.GetValues(typeof(WeaponType)))
            {
                bool isSelected = curW == wt;
                GUI.backgroundColor = isSelected ? pColor : new Color(0.25f, 0.27f, 0.32f);
                string label = GetWeaponShortName(wt);
                GUIStyle btnStyle = new GUIStyle(GUI.skin.button)
                {
                    fontSize = isSelected ? 17 : 15,
                    fontStyle = isSelected ? FontStyle.BoldAndItalic : FontStyle.Bold
                };
                if (GUILayout.Button(label, btnStyle, GUILayout.Height(58)))
                {
                    if (playerNum == 1) p1SelectedWeapon = wt;
                    else p2SelectedWeapon = wt;
                    ProceduralAudio.Play(SoundType.MenuClick, 0.6f);
                }
            }
            GUILayout.EndHorizontal();
            GUI.backgroundColor = Color.white;

            WeaponData wData = WeaponData.GetDefault(playerNum == 1 ? p1SelectedWeapon : p2SelectedWeapon);
            GUIStyle weaponTitle = new GUIStyle(GUI.skin.label) { fontSize = 17, fontStyle = FontStyle.BoldAndItalic, normal = { textColor = pColor } };
            GUILayout.Label($"» {wData.vietnameseTitle}", weaponTitle);
            GUIStyle descStyle = new GUIStyle(GUI.skin.label) { fontSize = 14, wordWrap = true, normal = { textColor = new Color(0.85f, 0.9f, 0.95f) } };
            GUILayout.Label($"  {wData.description}", descStyle);

            GUILayout.Space(18);

            // ── SKILL 1 ──
            SkillId curS1 = playerNum == 1 ? p1SelectedSkill1 : p2SelectedSkill1;
            GUILayout.Label("⭐ CHIÊU THỨC 1 (SKILL 1):", sectionLabel);
            GUILayout.Space(6);
            GUILayout.BeginHorizontal();
            DrawSkillButtons(playerNum, 1, curS1, pColor);
            GUILayout.EndHorizontal();
            SkillData s1Data = SkillData.GetDefault(curS1);
            GUIStyle skillInfoStyle = new GUIStyle(GUI.skin.label) { fontSize = 15, fontStyle = FontStyle.Italic, normal = { textColor = new Color(1f, 0.92f, 0.45f) } };
            GUILayout.Label($"» {s1Data.vietnameseTitle}   |   Mana: {s1Data.manaCost}   |   Hồi: {s1Data.cooldown}s", skillInfoStyle);

            GUILayout.Space(16);

            // ── SKILL 2 ──
            SkillId curS2 = playerNum == 1 ? p1SelectedSkill2 : p2SelectedSkill2;
            GUILayout.Label("⭐ CHIÊU THỨC 2 (SKILL 2):", sectionLabel);
            GUILayout.Space(6);
            GUILayout.BeginHorizontal();
            DrawSkillButtons(playerNum, 2, curS2, pColor);
            GUILayout.EndHorizontal();
            SkillData s2Data = SkillData.GetDefault(curS2);
            GUILayout.Label($"» {s2Data.vietnameseTitle}   |   Mana: {s2Data.manaCost}   |   Hồi: {s2Data.cooldown}s", skillInfoStyle);

            // ── P2 CONTROL MODE ──
            if (playerNum == 2)
            {
                GUILayout.Space(18);
                GUILayout.Label("🎮 CHẾ ĐỘ ĐIỀU KHIỂN P2:", sectionLabel);
                GUILayout.Space(6);
                GUILayout.BeginHorizontal();
                foreach (ControlType ct in Enum.GetValues(typeof(ControlType)))
                {
                    bool isCur = p2ControlType == ct;
                    GUI.backgroundColor = isCur ? Color.yellow : new Color(0.25f, 0.27f, 0.32f);
                    string ctLabel = ct == ControlType.Human ? "👥 PvP (Phím)" : ct.ToString().Replace("AI_", "🤖 Bot ");
                    GUIStyle ctStyle = new GUIStyle(GUI.skin.button) { fontSize = isCur ? 16 : 14, fontStyle = isCur ? FontStyle.BoldAndItalic : FontStyle.Bold };
                    if (GUILayout.Button(ctLabel, ctStyle, GUILayout.Height(46)))
                    {
                        p2ControlType = ct;
                        ProceduralAudio.Play(SoundType.MenuClick, 0.6f);
                    }
                }
                GUILayout.EndHorizontal();
                GUI.backgroundColor = Color.white;
            }

            GUILayout.EndArea();
        }


        private void DrawSkillButtons(int playerNum, int slot, SkillId current, Color highlight)
        {
            foreach (SkillId s in Enum.GetValues(typeof(SkillId)))
            {
                bool isSel = current == s;
                GUI.backgroundColor = isSel ? highlight : new Color(0.25f, 0.27f, 0.32f);
                string sName = GetSkillShortName(s);
                GUIStyle btnStyle = new GUIStyle(GUI.skin.button)
                {
                    fontSize = isSel ? 17 : 14,
                    fontStyle = isSel ? FontStyle.BoldAndItalic : FontStyle.Bold
                };
                if (GUILayout.Button(sName, btnStyle, GUILayout.Height(52)))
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
                    ProceduralAudio.Play(SoundType.MenuClick, 0.6f);
                }
            }
            GUI.backgroundColor = Color.white;
        }

        private string GetWeaponShortName(WeaponType w)
        {
            switch (w)
            {
                case WeaponType.Unarmed: return "🥊 Cận Thân";
                case WeaponType.Katana:  return "⚡ Katana";
                case WeaponType.Spear:   return "🔱 Cán Dài";
                case WeaponType.Ranged:  return "🏹 Tầm Xa";
                default: return w.ToString();
            }
        }

        private string GetSkillShortName(SkillId s)
        {
            switch (s)
            {
                case SkillId.ShadowStep:     return "🌀 Blink";
                case SkillId.DarkSurge:      return "⚡ Surge";
                case SkillId.CycloneSpin:    return "🌪 Cyclone";
                case SkillId.MeteorSlam:     return "☄️ Meteor";
                case SkillId.ShadowCounter:  return "🛡️ Counter";
                case SkillId.ExecutionLaser: return "🔴 Laser";
                default: return s.ToString();
            }
        }

        private GUIStyle EditorBoldLabel()
        {
            GUIStyle s = new GUIStyle(GUI.skin.label)
            {
                fontStyle = FontStyle.Bold,
                fontSize = 14
            };
            s.normal.textColor = Color.white;
            return s;
        }

        private GUIStyle EditorItalicLabel()
        {
            GUIStyle s = new GUIStyle(GUI.skin.label)
            {
                fontStyle = FontStyle.Italic,
                fontSize = 13
            };
            s.normal.textColor = new Color(1f, 0.9f, 0.5f);
            return s;
        }

        public void StartDuel()
        {
            if (GameManager.Instance != null && GameManager.Instance.IsPaused)
            {
                GameManager.Instance.ResumeGame();
            }

            _bannerText = "";
            _bannerTimer = 0f;

            if (p1 != null)
            {
                if (ShadowNetworkManager.Instance != null && ShadowNetworkManager.Instance.CurrentRole == NetworkPlayRole.Client)
                {
                    p1.controlType = ControlType.NetworkRemote;
                }
                else
                {
                    p1.controlType = ControlType.Human;
                }

                p1.ApplyLoadout(p1SelectedWeapon, p1SelectedSkill1, p1SelectedSkill2);
                p1.ResetForRound(new Vector3(-5.5f, -3.35f, 0));
                p1.SetFacing(1);
            }

            if (p2 != null)
            {
                if (ShadowNetworkManager.Instance != null && ShadowNetworkManager.Instance.IsNetworkActive)
                {
                    if (ShadowNetworkManager.Instance.CurrentRole == NetworkPlayRole.Host)
                    {
                        p2.controlType = ShadowNetworkManager.Instance.ConnectedClientsCount > 0
                            ? ControlType.NetworkRemote
                            : p2ControlType;
                    }
                    else if (ShadowNetworkManager.Instance.CurrentRole == NetworkPlayRole.Client)
                    {
                        p2.controlType = ControlType.Human;
                    }
                }
                else
                {
                    p2.controlType = p2ControlType;
                }

                p2.ApplyLoadout(p2SelectedWeapon, p2SelectedSkill1, p2SelectedSkill2);
                p2.ResetForRound(new Vector3(5.5f, -3.35f, 0));
                p2.SetFacing(-1);

                var ai = p2.GetComponent<AI.FighterAI>();
                if (ai != null)
                {
                    ai.difficulty = p2.controlType;
                    ai.ConfigureDifficulty();
                }
            }

            matchTimer = 99f;
            if (_countdownCoroutine != null)
            {
                StopCoroutine(_countdownCoroutine);
            }
            _countdownCoroutine = StartCoroutine(RoundIntroCountdownRoutine());

            // Broadcast to connected client if hosting
            if (ShadowNetworkManager.Instance != null && ShadowNetworkManager.Instance.CurrentRole == NetworkPlayRole.Host)
            {
                ShadowNetworkManager.Instance.SendMatchStateToAll();
            }
        }

        public IEnumerator RoundIntroCountdownRoutine()
        {
            matchState = MatchState.RoundIntro;

            if (p1 != null)
            {
                p1.ResetForRound(new Vector3(-5.5f, -3.35f, 0));
                p1.SetFacing(1);
            }
            if (p2 != null)
            {
                p2.ResetForRound(new Vector3(5.5f, -3.35f, 0));
                p2.SetFacing(-1);
            }

            // Step 1: ROUND X (0.9s)
            introMainText = $"ROUND {currentRound}";
            introSubText = "CHUẨN BỊ CHIẾN ĐẤU";
            introTextColor = Color.white;
            ProceduralAudio.Play(SoundType.KO_Gong, 0.85f, 1.25f);
            yield return StartCoroutine(WaitForSecondsPausable(0.9f));

            // Step 2: READY... (0.8s)
            introMainText = "READY...";
            introSubText = "VÀO THẾ THỦ!";
            introTextColor = new Color(1f, 0.85f, 0.2f);
            ProceduralAudio.Play(SoundType.CountdownBeep, 0.9f, 0.95f);
            yield return StartCoroutine(WaitForSecondsPausable(0.8f));

            // Step 3: 3 (0.75s)
            introMainText = "3";
            introSubText = "SẴN SÀNG...";
            introTextColor = new Color(0.3f, 0.9f, 1f);
            ProceduralAudio.Play(SoundType.CountdownBeep, 1.0f, 1.05f);
            yield return StartCoroutine(WaitForSecondsPausable(0.75f));

            // Step 4: 2 (0.75s)
            introMainText = "2";
            introSubText = "TẬP TRUNG...";
            introTextColor = new Color(1f, 0.9f, 0.2f);
            ProceduralAudio.Play(SoundType.CountdownBeep, 1.0f, 1.2f);
            yield return StartCoroutine(WaitForSecondsPausable(0.75f));

            // Step 5: 1 (0.75s)
            introMainText = "1";
            introSubText = "BẮT ĐẦU...";
            introTextColor = new Color(1f, 0.4f, 0.2f);
            ProceduralAudio.Play(SoundType.CountdownBeep, 1.1f, 1.4f);
            yield return StartCoroutine(WaitForSecondsPausable(0.75f));

            // Step 6: FIGHT! (0.8s)
            introMainText = "⚡ FIGHT! ⚡";
            introSubText = "CHIẾN ĐẤU!";
            introTextColor = new Color(1f, 0.2f, 0.3f);
            ProceduralAudio.Play(SoundType.FightBell, 1.0f);

            if (ShadowVFXManager.Instance != null)
            {
                ShadowVFXManager.Instance.SpawnShockwave(Vector3.zero, Color.yellow, 5.5f, 0.4f);
            }
            if (GameManager.Instance != null && GameManager.Instance.gameCamera != null)
            {
                GameManager.Instance.gameCamera.Shake(0.45f, 0.35f);
            }

            yield return StartCoroutine(WaitForSecondsPausable(0.75f));

            introMainText = "";
            introSubText = "";
            matchState = MatchState.Fighting;
        }

        private IEnumerator WaitForSecondsPausable(float duration)
        {
            float elapsed = 0f;
            while (elapsed < duration)
            {
                while (matchState == MatchState.Paused || Time.timeScale == 0f)
                {
                    yield return null;
                }
                elapsed += Time.deltaTime;
                yield return null;
            }
        }

        // --- IN-GAME COMBAT HUD ---
        private void DrawInGameHUD()
        {
            float w = Screen.width;
            float h = Screen.height;

            float barWidth = Mathf.Min(w * 0.38f, 440f);
            float barHeight = 24f;
            float topY = 22f;

            // Mirror Network Status in combat
            if (ShadowNetworkManager.Instance != null && ShadowNetworkManager.Instance.IsNetworkActive)
            {
                var net = ShadowNetworkManager.Instance;
                float netW = 195f;
                Rect netRect = new Rect(w - netW - 15f, 15f, netW, 26f);
                GUI.DrawTexture(netRect, _darkTex);
                string text = "";
                Color c = Color.white;
                if (net.CurrentRole == NetworkPlayRole.DedicatedServer)
                {
                    text = $"🖥️ SERVER | Đấu thủ: {net.ConnectedClientsCount}/2";
                    c = new Color(1f, 0.85f, 0.3f);
                }
                else if (net.CurrentRole == NetworkPlayRole.Host)
                {
                    text = $"👑 HOST (P1) | ĐỐI THỦ: {(net.ConnectedClientsCount > 0 ? "1/1" : "CHỜ...")}";
                    c = Color.cyan;
                }
                else
                {
                    string r = net.assignedLocalPlayerId == 1 ? "P1" : (net.assignedLocalPlayerId == 2 ? "P2" : "KHÁN GIẢ");
                    text = $"🔗 CLIENT ({r}) | {net.RoundTripTime:F0}ms";
                    c = net.assignedLocalPlayerId == 1 ? Color.cyan : (net.assignedLocalPlayerId == 2 ? new Color(1f, 0.4f, 0.5f) : Color.yellow);
                }
                GUI.Label(netRect, text, new GUIStyle(EditorBoldLabel()) { fontSize = 11, alignment = TextAnchor.MiddleCenter, normal = { textColor = c } });
            }

            // Timer in Center
            float timerW = 80f;
            Rect timerRect = new Rect((w - timerW) * 0.5f, topY - 5f, timerW, 45f);
            GUI.DrawTexture(timerRect, _darkTex);
            GUI.Label(timerRect, Mathf.CeilToInt(matchTimer).ToString(), _titleStyle);

            // Round Tracker under timer
            GUI.Label(new Rect(timerRect.x, timerRect.y + 42f, timerW, 20f), $"ROUND {currentRound}", _subStyle);

            // Pause Button under Round Tracker
            Rect pauseBtnRect = new Rect((w - 110f) * 0.5f, timerRect.y + 64f, 110f, 24f);
            GUI.backgroundColor = new Color(0.28f, 0.35f, 0.45f, 0.9f);
            if (GUI.Button(pauseBtnRect, "⏸️ TẠM DỪNG", new GUIStyle(GUI.skin.button) { fontSize = 10, fontStyle = FontStyle.Bold }))
            {
                ProceduralAudio.Play(SoundType.MenuClick, 0.7f);
                if (GameManager.Instance != null)
                {
                    GameManager.Instance.TogglePause();
                }
            }
            GUI.backgroundColor = Color.white;

            // PLAYER 1 HP & MANA (LEFT)
            if (p1 != null)
            {
                float p1X = timerRect.x - barWidth - 25f;

                // Name & Weapon
                GUI.Label(new Rect(p1X, topY - 20f, barWidth, 20f), $"P1: {p1.WeaponData.vietnameseTitle}", EditorBoldLabel());

                // HP BG
                GUI.DrawTexture(new Rect(p1X, topY, barWidth, barHeight), _darkTex);

                // Ghost HP bar
                float ghostRatio = Mathf.Clamp01(_p1GhostHp / p1.maxHealth);
                GUI.DrawTexture(new Rect(p1X + barWidth * (1f - ghostRatio), topY, barWidth * ghostRatio, barHeight), _ghostBarTex);

                // Current HP bar (Fills from right to left or left to right)
                float hpRatio = Mathf.Clamp01((float)p1.currentHealth / p1.maxHealth);
                GUI.DrawTexture(new Rect(p1X + barWidth * (1f - hpRatio), topY, barWidth * hpRatio, barHeight), _p1BarTex);

                // HP text
                GUI.Label(new Rect(p1X, topY, barWidth - 10f, barHeight), $"{p1.currentHealth} / {p1.maxHealth}", new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleRight, fontStyle = FontStyle.Bold });

                // Mana Bar
                float manaY = topY + barHeight + 4f;
                float manaH = 8f;
                GUI.DrawTexture(new Rect(p1X, manaY, barWidth, manaH), _darkTex);
                float manaRatio = Mathf.Clamp01(p1.currentMana / p1.maxMana);
                GUI.DrawTexture(new Rect(p1X + barWidth * (1f - manaRatio), manaY, barWidth * manaRatio, manaH), _manaBarTex);

                // P1 Bottom Cooldown Bar
                DrawFighterSkillBar(p1, 20f, h - 185f);

                // Combo Count
                if (p1.ComboHits > 1)
                {
                    GUI.Label(new Rect(p1X, topY + 45f, 200f, 40f), $"{p1.ComboHits} HITS COMBO!", _comboStyle);
                }
            }

            // PLAYER 2 HP & MANA (RIGHT)
            if (p2 != null)
            {
                float p2X = timerRect.x + timerW + 25f;

                // Name & Weapon
                GUI.Label(new Rect(p2X, topY - 20f, barWidth, 20f), $"P2 ({(p2.controlType == ControlType.Human ? "PvP" : "AI")}): {p2.WeaponData.vietnameseTitle}", EditorBoldLabel());

                // HP BG
                GUI.DrawTexture(new Rect(p2X, topY, barWidth, barHeight), _darkTex);

                // Ghost HP bar
                float ghostRatio = Mathf.Clamp01(_p2GhostHp / p2.maxHealth);
                GUI.DrawTexture(new Rect(p2X, topY, barWidth * ghostRatio, barHeight), _ghostBarTex);

                // Current HP bar
                float hpRatio = Mathf.Clamp01((float)p2.currentHealth / p2.maxHealth);
                GUI.DrawTexture(new Rect(p2X, topY, barWidth * hpRatio, barHeight), _p2BarTex);

                // HP text
                GUI.Label(new Rect(p2X + 10f, topY, barWidth, barHeight), $"{p2.currentHealth} / {p2.maxHealth}", new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleLeft, fontStyle = FontStyle.Bold });

                // Mana Bar
                float manaY = topY + barHeight + 4f;
                float manaH = 8f;
                GUI.DrawTexture(new Rect(p2X, manaY, barWidth, manaH), _darkTex);
                float manaRatio = Mathf.Clamp01(p2.currentMana / p2.maxMana);
                GUI.DrawTexture(new Rect(p2X, manaY, barWidth * manaRatio, manaH), _manaBarTex);

                // P2 Bottom Cooldown Bar
                DrawFighterSkillBar(p2, w - 630f, h - 185f);

                // Combo Count
                if (p2.ComboHits > 1)
                {
                    GUI.Label(new Rect(p2X + barWidth - 200f, topY + 45f, 200f, 40f), $"{p2.ComboHits} HITS COMBO!", _comboStyle);
                }
            }
        }

        private void DrawFighterSkillBar(FighterController f, float x, float y)
        {
            float slotW = 150f;
            float slotH = 110f;
            float gap = 10f;

            // Dash slot
            DrawSlot(new Rect(x, y, slotW, slotH), "DASH (360°)", f.DashCooldownProgress, f.playerId == PlayerId.Player1 ? "[L-Shift]" : "[R-Shift]");

            // Skill 1 slot
            DrawSlot(new Rect(x + (slotW + gap), y, slotW, slotH), f.Skill1Data.skillName, f.Skill1CooldownProgress, f.playerId == PlayerId.Player1 ? "[U]" : "[Num 4]", f.Skill1Data.manaCost, f.currentMana);

            // Skill 2 slot
            DrawSlot(new Rect(x + (slotW + gap) * 2, y, slotW, slotH), f.Skill2Data.skillName, f.Skill2CooldownProgress, f.playerId == PlayerId.Player1 ? "[I]" : "[Num 5]", f.Skill2Data.manaCost, f.currentMana);

            // Block prompt
            DrawSlot(new Rect(x + (slotW + gap) * 3, y, slotW, slotH), "BLOCK/PARRY", 1f, f.playerId == PlayerId.Player1 ? "[L]" : "[Num 3]");
        }

        private void DrawSlot(Rect rect, string title, float progress, string keybind, int manaCost = 0, float currentMana = 100f)
        {
            GUI.DrawTexture(rect, _darkTex);

            // Cooldown wipe
            if (progress < 1f)
            {
                float h = rect.height * (1f - progress);
                GUI.DrawTexture(new Rect(rect.x, rect.y + rect.height - h, rect.width, h), _ghostBarTex);
            }

            bool hasMana = currentMana >= manaCost;
            GUI.color = (progress >= 1f && hasMana) ? Color.white : new Color(0.6f, 0.6f, 0.6f, 0.7f);

            GUI.Label(new Rect(rect.x, rect.y + 8f, rect.width, 36f), title, new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 22, fontStyle = FontStyle.Bold });
            GUI.Label(new Rect(rect.x, rect.y + 46f, rect.width, 32f), keybind, new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 24 });

            if (manaCost > 0)
            {
                GUI.Label(new Rect(rect.x, rect.y + 74f, rect.width, 28f), $"{manaCost} MP", new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 20, normal = { textColor = Color.cyan } });
            }

            GUI.color = Color.white;
        }

        // --- CONTROLS OVERLAY HELPER ---
        private void DrawControlsOverlay()
        {
            float w = Screen.width;
            float h = Screen.height;

            float boxW = Mathf.Min(w * 0.98f, 1360f);
            Rect helpRect = new Rect((w - boxW) * 0.5f, h - 70f, boxW, 60f);
            GUI.DrawTexture(helpRect, _darkTex);
            string help = "P1: WASD | L-Shift Dash | J/K Đánh | U/I Chiêu | L Đỡ  •  [ESC / P] Tạm dừng  •  [Tab] Menu  •  [R] Đấu lại";
            GUI.Label(helpRect, help, new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 22, normal = { textColor = new Color(0.9f, 0.92f, 0.95f) } });
        }

        private void DrawBanner()
        {
            float w = Screen.width;
            float h = Screen.height;

            Rect r = new Rect(0, h * 0.35f, w, 80f);
            GUI.DrawTexture(r, _darkTex);
            GUI.Label(r, _bannerText, new GUIStyle(_titleStyle) { fontSize = 42, fontStyle = FontStyle.BoldAndItalic, normal = { textColor = Color.yellow } });
        }

        // --- ROUND INTRO / COUNTDOWN WAITING OVERLAY ---
        private void DrawRoundIntroOverlay()
        {
            float w = Screen.width;
            float h = Screen.height;

            if (string.IsNullOrEmpty(introMainText)) return;

            float boxW = Mathf.Min(w * 0.65f, 580f);
            float boxH = 175f;
            Rect boxRect = new Rect((w - boxW) * 0.5f, (h - boxH) * 0.42f, boxW, boxH);

            // Card background
            GUI.DrawTexture(boxRect, _darkTex);

            // Glowing border lines
            GUI.color = introTextColor;
            GUI.DrawTexture(new Rect(boxRect.x, boxRect.y, boxRect.width, 3f), _whiteTex);
            GUI.DrawTexture(new Rect(boxRect.x, boxRect.y + boxRect.height - 3f, boxRect.width, 3f), _whiteTex);
            GUI.color = Color.white;

            // Main Countdown text
            GUIStyle mainStyle = new GUIStyle(_titleStyle)
            {
                fontSize = 56,
                fontStyle = FontStyle.BoldAndItalic,
                normal = { textColor = introTextColor }
            };
            GUI.Label(new Rect(boxRect.x, boxRect.y + 18f, boxRect.width, 70f), introMainText, mainStyle);

            // Subtitle
            GUIStyle subStyle = new GUIStyle(_subStyle)
            {
                fontSize = 17,
                fontStyle = FontStyle.Bold,
                normal = { textColor = new Color(0.92f, 0.95f, 1f) }
            };
            GUI.Label(new Rect(boxRect.x, boxRect.y + 92f, boxRect.width, 30f), introSubText, subStyle);

            // Helper notice
            GUI.Label(new Rect(boxRect.x, boxRect.y + 130f, boxRect.width, 24f), "★ ĐANG CHỜ VÀO TRẬN - CÁC ĐẤU THỦ ĐANG VÀO THẾ SẴN SÀNG ★", new GUIStyle(_subStyle) { fontSize = 11, fontStyle = FontStyle.Bold, normal = { textColor = new Color(1f, 0.85f, 0.25f) } });
        }

        // --- PAUSE MENU OVERLAY ---
        private void DrawPauseMenu()
        {
            float w = Screen.width;
            float h = Screen.height;

            // Full screen frosted dark backdrop
            GUI.DrawTexture(new Rect(0, 0, w, h), MakeTex(2, 2, new Color(0.02f, 0.03f, 0.05f, 0.88f)));

            float modalW = Mathf.Min(w * 0.55f, 540f);
            float modalH = 430f;
            Rect modalRect = new Rect((w - modalW) * 0.5f, (h - modalH) * 0.5f, modalW, modalH);

            // Modal Background
            GUI.DrawTexture(modalRect, _darkTex);

            // Gold neon trim
            GUI.color = new Color(1f, 0.82f, 0.25f, 0.95f);
            GUI.DrawTexture(new Rect(modalRect.x, modalRect.y, modalRect.width, 3f), _whiteTex);
            GUI.DrawTexture(new Rect(modalRect.x, modalRect.y + modalRect.height - 3f, modalRect.width, 3f), _whiteTex);
            GUI.DrawTexture(new Rect(modalRect.x, modalRect.y, 3f, modalRect.height), _whiteTex);
            GUI.DrawTexture(new Rect(modalRect.x + modalRect.width - 3f, modalRect.y, 3f, modalRect.height), _whiteTex);
            GUI.color = Color.white;

            // Header
            float curY = modalRect.y + 20f;
            GUI.Label(new Rect(modalRect.x, curY, modalRect.width, 36f), "⏸️ TRẬN ĐẤU ĐANG TẠM DỪNG (PAUSED)", new GUIStyle(_titleStyle) { fontSize = 23, fontStyle = FontStyle.Bold, normal = { textColor = new Color(1f, 0.85f, 0.2f) } });
            curY += 34f;
            GUI.Label(new Rect(modalRect.x, curY, modalRect.width, 22f), "MỌI HOẠT ĐỘNG VÀ ĐÒN ĐÁNH ĐÃ ĐỨNG YÊN", new GUIStyle(_subStyle) { fontSize = 12, fontStyle = FontStyle.Bold, normal = { textColor = new Color(0.7f, 0.88f, 1f) } });

            curY += 28f;

            // Snapshot card
            Rect snapRect = new Rect(modalRect.x + 25f, curY, modalRect.width - 50f, 66f);
            GUI.DrawTexture(snapRect, MakeTex(2, 2, new Color(0.09f, 0.11f, 0.15f, 0.95f)));
            GUI.Label(new Rect(snapRect.x + 10f, snapRect.y + 8f, snapRect.width - 20f, 22f), $"Đấu Trường: Round {currentRound}  |  Thời gian còn lại: {Mathf.CeilToInt(matchTimer)}s", EditorBoldLabel());
            string p1HpStr = p1 != null ? $"{p1.currentHealth}/{p1.maxHealth} HP" : "N/A";
            string p2HpStr = p2 != null ? $"{p2.currentHealth}/{p2.maxHealth} HP" : "N/A";
            GUI.Label(new Rect(snapRect.x + 10f, snapRect.y + 34f, snapRect.width - 20f, 22f), $"P1: {p1HpStr}   vs   P2: {p2HpStr}", _subStyle);

            curY += 82f;

            // Action Buttons
            float btnW = modalRect.width - 70f;
            float btnH = 40f;
            float btnX = modalRect.x + 35f;

            // 1. Resume button
            GUI.backgroundColor = new Color(0.2f, 0.85f, 0.45f);
            if (GUI.Button(new Rect(btnX, curY, btnW, btnH), "▶️  TIẾP TỤC CHIẾN ĐẤU (RESUME)", _buttonStyle))
            {
                ProceduralAudio.Play(SoundType.MenuClick, 0.8f);
                if (GameManager.Instance != null)
                {
                    GameManager.Instance.ResumeGame();
                }
            }
            curY += 48f;

            // 2. Restart Round
            GUI.backgroundColor = new Color(0.3f, 0.65f, 1f);
            if (GUI.Button(new Rect(btnX, curY, btnW, btnH), "🔄  ĐẤU LẠI VÁN NÀY (RESTART ROUND)", _buttonStyle))
            {
                ProceduralAudio.Play(SoundType.MenuClick, 0.8f);
                RestartCurrentRound();
            }
            curY += 48f;

            // 3. Selection / Change loadout
            GUI.backgroundColor = new Color(0.85f, 0.52f, 0.2f);
            if (GUI.Button(new Rect(btnX, curY, btnW, btnH), "⚙️  ĐỔI VŨ KHÍ & CHIÊU THỨC (SELECTION)", _buttonStyle))
            {
                ProceduralAudio.Play(SoundType.MenuClick, 0.8f);
                ReturnToSelection();
            }
            curY += 48f;

            GUI.backgroundColor = Color.white;

            // Bottom hint
            GUI.Label(new Rect(modalRect.x, modalRect.y + modalRect.height - 28f, modalRect.width, 22f), "Nhấn phím [ESC] hoặc [P] trên bàn phím để tiếp tục ngay", new GUIStyle(_subStyle) { fontSize = 11, normal = { textColor = new Color(0.7f, 0.7f, 0.7f) } });
        }

        public void RestartCurrentRound()
        {
            if (GameManager.Instance != null && GameManager.Instance.IsPaused)
            {
                GameManager.Instance.ResumeGame();
            }
            StartDuel();
        }

        public void ReturnToSelection()
        {
            if (GameManager.Instance != null && GameManager.Instance.IsPaused)
            {
                GameManager.Instance.ResumeGame();
            }
            if (_countdownCoroutine != null)
            {
                StopCoroutine(_countdownCoroutine);
                _countdownCoroutine = null;
            }
            introMainText = "";
            introSubText = "";
            _bannerText = "";
            _bannerTimer = 0f;
            matchState = MatchState.Selection;

            if (p1 != null) p1.ResetForRound(new Vector3(-5.5f, -3.35f, 0));
            if (p2 != null) p2.ResetForRound(new Vector3(5.5f, -3.35f, 0));
        }

        public void RestartMatch()
        {
            if (GameManager.Instance != null && GameManager.Instance.IsPaused)
            {
                GameManager.Instance.ResumeGame();
            }
            currentRound = 1;
            p1RoundWins = 0;
            p2RoundWins = 0;
            StartDuel();
        }
    }
}
