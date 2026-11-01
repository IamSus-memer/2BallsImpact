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

        public WeaponType p1SelectedWeapon = WeaponType.Katana;
        public SkillId p1SelectedSkill1 = SkillId.ShadowStep;
        public SkillId p1SelectedSkill2 = SkillId.DarkSurge;
        public int p1ColorIndex = 0;
        public SkinType p1SelectedSkin = SkinType.Classic;
        public ArenaType p1SelectedArena = ArenaType.CyberCity;

        public WeaponType p2SelectedWeapon = WeaponType.Spear;
        public SkillId p2SelectedSkill1 = SkillId.CycloneSpin;
        public SkillId p2SelectedSkill2 = SkillId.MeteorSlam;
        public int p2ColorIndex = 1;
        public SkinType p2SelectedSkin = SkinType.Oni;
        public ArenaType p2SelectedArena = ArenaType.CyberCity;
        public ControlType p2ControlType = ControlType.AI_Medium;

        public ArenaType activeMatchArena = ArenaType.CyberCity;
        public string mapVoteSummaryText = "";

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

        private Vector2 _p1ScrollPos = Vector2.zero;
        private Vector2 _p2ScrollPos = Vector2.zero;
        private bool _initialPreviewApplied = false;

        public bool showGuidebook = false;
        private int _guidebookTab = 0;
        private Vector2 _guideScrollPos = Vector2.zero;

        private GUIStyle _titleStyle;
        private GUIStyle _subStyle;
        private GUIStyle _buttonStyle;
        private GUIStyle _comboStyle;
        private GUIStyle _boldLabelStyle;
        private GUIStyle _italicLabelStyle;

        private Texture2D _whiteTex;
        private Texture2D _darkTex;
        private Texture2D _p1BarTex;
        private Texture2D _p2BarTex;
        private Texture2D _manaBarTex;
        private Texture2D _ghostBarTex;
        private Texture2D _vsBgTex;
        private Texture2D _netBarBgTex;
        private Texture2D _p1PanelBgTex;
        private Texture2D _p2PanelBgTex;
        private Texture2D _pauseBackdropTex;
        private Texture2D _pauseSnapBgTex;
        private Texture2D _lolHudBgTex;
        private Texture2D _lolSlotBgTex;
        private Texture2D _cdOverlayTex;
        private Texture2D _guideBgTex;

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
            _vsBgTex = MakeTex(2, 2, new Color(0.15f, 0.1f, 0.05f, 0.98f));
            _netBarBgTex = MakeTex(2, 2, new Color(0.08f, 0.1f, 0.14f, 0.95f));
            _p1PanelBgTex = MakeTex(2, 2, new Color(0.02f, 0.07f, 0.12f, 0.95f));
            _p2PanelBgTex = MakeTex(2, 2, new Color(0.12f, 0.02f, 0.04f, 0.95f));
            _pauseBackdropTex = MakeTex(2, 2, new Color(0.02f, 0.03f, 0.05f, 0.88f));
            _pauseSnapBgTex = MakeTex(2, 2, new Color(0.09f, 0.11f, 0.15f, 0.95f));
            _lolHudBgTex = MakeTex(2, 2, new Color(0.03f, 0.04f, 0.06f, 0.86f));
            _lolSlotBgTex = MakeTex(2, 2, new Color(0.08f, 0.1f, 0.14f, 0.94f));
            _cdOverlayTex = MakeTex(2, 2, new Color(0.01f, 0.02f, 0.04f, 0.82f));
            _guideBgTex = MakeTex(2, 2, new Color(0.04f, 0.05f, 0.08f, 0.95f));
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

        private void OnDestroy()
        {
            DestroyTex(_whiteTex);
            DestroyTex(_darkTex);
            DestroyTex(_p1BarTex);
            DestroyTex(_p2BarTex);
            DestroyTex(_manaBarTex);
            DestroyTex(_ghostBarTex);
            DestroyTex(_vsBgTex);
            DestroyTex(_netBarBgTex);
            DestroyTex(_p1PanelBgTex);
            DestroyTex(_p2PanelBgTex);
            DestroyTex(_pauseBackdropTex);
            DestroyTex(_pauseSnapBgTex);
            DestroyTex(_lolHudBgTex);
            DestroyTex(_lolSlotBgTex);
            DestroyTex(_cdOverlayTex);
            DestroyTex(_guideBgTex);
        }

        private void DestroyTex(Texture2D tex)
        {
            if (tex != null) Destroy(tex);
        }

        public void ApplyPreviewToFighters(bool syncNetwork = true)
        {
            if (p1ColorIndex == p2ColorIndex)
            {
                p2ColorIndex = FighterCustomization.GetNonDuplicateColorIndex(p2ColorIndex, p1ColorIndex);
            }

            if (p1 != null)
            {
                Color c1 = FighterCustomization.GetColor(p1ColorIndex);
                p1.ApplyCustomization(c1, p1SelectedSkin, p1ColorIndex);
                p1.ApplyLoadout(p1SelectedWeapon, p1SelectedSkill1, p1SelectedSkill2);
            }

            if (p2 != null)
            {
                Color c2 = FighterCustomization.GetColor(p2ColorIndex);
                p2.ApplyCustomization(c2, p2SelectedSkin, p2ColorIndex);
                p2.ApplyLoadout(p2SelectedWeapon, p2SelectedSkill1, p2SelectedSkill2);
            }

            if (syncNetwork && ShadowNetworkManager.Instance != null && ShadowNetworkManager.Instance.IsNetworkActive)
            {
                ShadowNetworkManager.Instance.SyncSelectionChange();
            }
        }

        private void Update()
        {
            if (!_initialPreviewApplied && p1 != null && p2 != null)
            {
                _initialPreviewApplied = true;
                ApplyPreviewToFighters(false);
            }

            if (InputHelper.IsKeyDown(KeyCode.F1))
            {
                showGuidebook = !showGuidebook;
                ProceduralAudio.Play(SoundType.MenuClick, 0.7f);
            }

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
                fontSize = 24,
                fontStyle = FontStyle.BoldAndItalic,
                alignment = TextAnchor.MiddleCenter
            };
            _comboStyle.normal.textColor = new Color(1f, 0.85f, 0.2f);

            _buttonStyle = new GUIStyle(GUI.skin.button)
            {
                fontSize = 15,
                fontStyle = FontStyle.Bold
            };

            _boldLabelStyle = new GUIStyle(GUI.skin.label)
            {
                fontStyle = FontStyle.Bold,
                fontSize = 14
            };
            _boldLabelStyle.normal.textColor = Color.white;

            _italicLabelStyle = new GUIStyle(GUI.skin.label)
            {
                fontStyle = FontStyle.Italic,
                fontSize = 13
            };
            _italicLabelStyle.normal.textColor = new Color(1f, 0.9f, 0.5f);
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

                if (matchState == MatchState.RoundIntro)
                {
                    DrawRoundIntroOverlay();
                }
                else if (matchState == MatchState.Paused)
                {
                    DrawPauseMenu();
                }
            }

            if (showGuidebook && matchState != MatchState.Paused)
            {
                DrawGuidebookModal();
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

            GUIStyle bigTitle = new GUIStyle(_titleStyle) { fontSize = 30, fontStyle = FontStyle.BoldAndItalic };
            bigTitle.normal.textColor = Color.yellow;
            GUI.Label(new Rect(0, 4, w, 36), "⚔️ SHADOW FIGHT: DUEL OF SPHERES ⚔️", bigTitle);

            string liveVoteStatus = (p1SelectedArena == p2SelectedArena)
                ? $"🗺️ ĐẤU TRƯỜNG ĐỒNG THUẬN: {FighterCustomization.ArenaTitles[(int)p1SelectedArena % FighterCustomization.ArenaTitles.Length]}"
                : $"🎲 BỎ PHIẾU MAP: P1 [{FighterCustomization.ArenaShortNames[(int)p1SelectedArena % FighterCustomization.ArenaShortNames.Length]}] vs P2 [{FighterCustomization.ArenaShortNames[(int)p2SelectedArena % FighterCustomization.ArenaShortNames.Length]}] ➔ Random 50/50 khi bấm FIGHT!";
            GUIStyle voteHeaderStyle = new GUIStyle(_subStyle) { fontSize = 13, fontStyle = FontStyle.Bold, normal = { textColor = new Color(0.3f, 0.95f, 1f) } };
            GUI.Label(new Rect(0, 38, w, 22), liveVoteStatus, voteHeaderStyle);

            // Mirror Network Bar
            float netBarW = w * 0.98f;
            DrawMirrorNetworkBar(new Rect((w - netBarW) * 0.5f, 64f, netBarW, 42f));

            float gap = 10f;
            float panelWidth = w * 0.49f - gap;
            float topY = 112f;
            float panelHeight = h - topY - 68f;
            float p1X = gap * 0.5f;
            float p2X = w * 0.5f + gap * 0.5f;

            // Player 1 Card
            DrawPlayerSelectionPanel(new Rect(p1X, topY, panelWidth, panelHeight), 1);

            // Player 2 Card
            DrawPlayerSelectionPanel(new Rect(p2X, topY, panelWidth, panelHeight), 2);

            // Bottom Action Bar: Guidebook Button + Start Duel Button
            float bottomY = h - 58f;
            float guideBtnW = 310f;
            float startBtnW = 420f;
            float totalBottomW = guideBtnW + 16f + startBtnW;
            float startX = (w - totalBottomW) * 0.5f;

            GUI.backgroundColor = showGuidebook ? new Color(1f, 0.82f, 0.2f) : new Color(0.22f, 0.62f, 0.95f);
            GUIStyle guideBtnStyle = new GUIStyle(_buttonStyle) { fontSize = 16, fontStyle = FontStyle.Bold };
            if (GUI.Button(new Rect(startX, bottomY, guideBtnW, 48f), "📖 SỔ TAY HƯỚNG DẪN [F1]", guideBtnStyle))
            {
                ProceduralAudio.Play(SoundType.MenuClick, 0.8f);
                showGuidebook = !showGuidebook;
            }

            Rect startRect = new Rect(startX + guideBtnW + 16f, bottomY, startBtnW, 48f);
            GUI.backgroundColor = new Color(0.12f, 0.88f, 0.38f);
            GUIStyle startStyle = new GUIStyle(_buttonStyle) { fontSize = 18, fontStyle = FontStyle.BoldAndItalic };
            if (GUI.Button(startRect, "⚔️ SẴN SÀNG - VÀO TRẬN ĐẤU (FIGHT!) ⚔️", startStyle))
            {
                ProceduralAudio.Play(SoundType.MenuClick, 0.8f);
                showGuidebook = false;
                StartDuel();
            }
            GUI.backgroundColor = Color.white;
        }

        private void DrawMirrorNetworkBar(Rect rect)
        {
            GUI.DrawTexture(rect, _netBarBgTex);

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
                if (GUILayout.Button("👑 HOST (P1)", GUILayout.Height(28), GUILayout.Width(115)))
                {
                    ProceduralAudio.Play(SoundType.MenuClick, 0.8f);
                    net.StartHostMatch();
                }

                // Dedicated Server button
                GUI.backgroundColor = new Color(0.95f, 0.75f, 0.2f);
                if (GUILayout.Button("🖥️ SERVER RIÊNG", GUILayout.Height(28), GUILayout.Width(135)))
                {
                    ProceduralAudio.Play(SoundType.MenuClick, 0.8f);
                    net.StartDedicatedServer();
                }

                GUILayout.Space(6);
                GUILayout.Label("IP:", EditorBoldLabel(), GUILayout.Width(25));
                serverIpInput = GUILayout.TextField(serverIpInput, GUILayout.Width(105), GUILayout.Height(26));

                // Join button
                GUI.backgroundColor = new Color(1f, 0.35f, 0.45f);
                if (GUILayout.Button("🔗 VÀO PHÒNG", GUILayout.Height(28), GUILayout.Width(125)))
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
                if (GUILayout.Button("⏹️ DỪNG SERVER", GUILayout.Height(28), GUILayout.Width(150)))
                {
                    ProceduralAudio.Play(SoundType.MenuClick, 0.8f);
                    net.StopMatch();
                }
                GUI.backgroundColor = Color.white;
            }
            else if (net.CurrentRole == NetworkPlayRole.Host)
            {
                GUI.color = Color.cyan;
                string statusText = net.ConnectedClientsCount > 1
                    ? $"👑 ĐANG HOST (BẠN LÀ P1) - ĐỐI THỦ P2 ĐÃ VÀO PHÒNG!"
                    : "👑 ĐANG HOST (BẠN LÀ P1) - ĐANG CHỜ P2 KẾT NỐI (CÓ THỂ ĐẤU BOT)...";
                GUILayout.Label(statusText, EditorBoldLabel(), GUILayout.Width(rect.width - 180));
                GUI.color = Color.white;

                GUI.backgroundColor = new Color(0.9f, 0.25f, 0.25f);
                if (GUILayout.Button("⏹️ HỦY PHÒNG", GUILayout.Height(28), GUILayout.Width(150)))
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
                if (GUILayout.Button("⏹️ RỜI PHÒNG", GUILayout.Height(28), GUILayout.Width(150)))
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
            int myColorIdx = playerNum == 1 ? p1ColorIndex : p2ColorIndex;
            int otherColorIdx = playerNum == 1 ? p2ColorIndex : p1ColorIndex;
            Color pColor = FighterCustomization.GetColor(myColorIdx);
            string colorName = FighterCustomization.ColorNames[myColorIdx % FighterCustomization.ColorNames.Length];

            GUI.DrawTexture(rect, playerNum == 1 ? _p1PanelBgTex : _p2PanelBgTex);

            // Colored top border
            GUI.color = pColor;
            GUI.DrawTexture(new Rect(rect.x, rect.y, rect.width, 5f), _whiteTex);
            GUI.color = Color.white;

            Rect innerRect = new Rect(rect.x + 12, rect.y + 8, rect.width - 24, rect.height - 14);
            float contentWidth = innerRect.width - 22f;

            GUILayout.BeginArea(innerRect);

            if (playerNum == 1)
                _p1ScrollPos = GUILayout.BeginScrollView(_p1ScrollPos, false, false);
            else
                _p2ScrollPos = GUILayout.BeginScrollView(_p2ScrollPos, false, false);

            // Player Header
            GUIStyle headerStyle = new GUIStyle(_titleStyle) { fontSize = 20, fontStyle = FontStyle.BoldAndItalic };
            headerStyle.normal.textColor = pColor;
            SkinType curSkin = playerNum == 1 ? p1SelectedSkin : p2SelectedSkin;
            string skinTitle = FighterCustomization.SkinNames[(int)curSkin % FighterCustomization.SkinNames.Length];
            GUILayout.Label($"★ PLAYER {playerNum} — [{colorName.ToUpper()} | {skinTitle}]", headerStyle);

            GUILayout.Space(4);

            GUIStyle sectionLabel = new GUIStyle(GUI.skin.label)
            {
                fontStyle = FontStyle.Bold,
                fontSize = 14,
                normal = { textColor = new Color(1f, 0.92f, 0.6f) }
            };

            // ── COLOR SELECTION (2 ROWS x 4 COLUMNS) ──
            GUILayout.Label("🎨 CHỌN MÀU SẮC (2 DÒNG - KHÔNG TRÙNG ĐỐI THỦ):", sectionLabel);
            float colBtnW = (contentWidth - 18f) / 4f;
            for (int row = 0; row < 2; row++)
            {
                GUILayout.BeginHorizontal();
                for (int col = 0; col < 4; col++)
                {
                    int i = row * 4 + col;
                    if (i >= FighterCustomization.ColorPalette.Length) break;

                    bool isMine = (myColorIdx == i);
                    bool isTakenByOther = (otherColorIdx == i);
                    Color swatchCol = FighterCustomization.ColorPalette[i];

                    if (isTakenByOther)
                    {
                        GUI.backgroundColor = new Color(swatchCol.r * 0.3f, swatchCol.g * 0.3f, swatchCol.b * 0.3f, 0.6f);
                    }
                    else
                    {
                        GUI.backgroundColor = isMine ? Color.Lerp(swatchCol, Color.white, 0.25f) : swatchCol * 0.85f;
                    }

                    string cLabel = isTakenByOther
                        ? $"🔒 {FighterCustomization.ColorNames[i]}"
                        : (isMine ? $"✓ {FighterCustomization.ColorNames[i]}" : FighterCustomization.ColorNames[i]);

                    GUIStyle cBtnStyle = new GUIStyle(GUI.skin.button)
                    {
                        fontSize = isMine ? 13 : 12,
                        fontStyle = isMine ? FontStyle.BoldAndItalic : FontStyle.Bold
                    };

                    if (GUILayout.Button(cLabel, cBtnStyle, GUILayout.Width(colBtnW), GUILayout.Height(28)))
                    {
                        if (!isTakenByOther)
                        {
                            if (playerNum == 1) p1ColorIndex = i;
                            else p2ColorIndex = i;
                            ApplyPreviewToFighters();
                            ProceduralAudio.Play(SoundType.MenuClick, 0.65f);
                        }
                        else
                        {
                            ShowBanner("⚠️ MÀU NÀY ĐÃ ĐƯỢC ĐỐI THỦ CHỌN! HÃY CHỌN MÀU KHÁC!", 2f);
                        }
                    }
                }
                GUILayout.EndHorizontal();
                GUILayout.Space(2);
            }
            GUI.backgroundColor = Color.white;

            GUILayout.Space(4);

            // ── SKIN SELECTION (2 ROWS: 3 + 2) ──
            GUILayout.Label("🎭 CHỌN NGOẠI TRANG (SKIN ĐA TẦNG):", sectionLabel);
            SkinType[] allSkins = (SkinType[])Enum.GetValues(typeof(SkinType));
            float skinRow1W = (contentWidth - 12f) / 3f;
            GUILayout.BeginHorizontal();
            for (int i = 0; i < 3 && i < allSkins.Length; i++)
            {
                DrawSingleSkinButton(playerNum, allSkins[i], curSkin, pColor, skinRow1W);
            }
            GUILayout.EndHorizontal();
            GUILayout.Space(2);

            float skinRow2W = (contentWidth - 8f) / 2f;
            GUILayout.BeginHorizontal();
            for (int i = 3; i < allSkins.Length; i++)
            {
                DrawSingleSkinButton(playerNum, allSkins[i], curSkin, pColor, skinRow2W);
            }
            GUILayout.EndHorizontal();
            GUI.backgroundColor = Color.white;

            GUILayout.Space(6);

            // ── WEAPON SELECTION (4 COLUMNS) ──
            GUILayout.Label("⛳ CHỌN VŨ KHÍ (WEAPON):", sectionLabel);
            WeaponType curW = playerNum == 1 ? p1SelectedWeapon : p2SelectedWeapon;
            float weapBtnW = (contentWidth - 18f) / 4f;
            GUILayout.BeginHorizontal();
            foreach (WeaponType wt in Enum.GetValues(typeof(WeaponType)))
            {
                bool isSelected = curW == wt;
                GUI.backgroundColor = isSelected ? pColor : new Color(0.25f, 0.27f, 0.32f);
                string label = GetWeaponShortName(wt);
                GUIStyle btnStyle = new GUIStyle(GUI.skin.button)
                {
                    fontSize = isSelected ? 14 : 13,
                    fontStyle = isSelected ? FontStyle.BoldAndItalic : FontStyle.Bold
                };
                if (GUILayout.Button(label, btnStyle, GUILayout.Width(weapBtnW), GUILayout.Height(36)))
                {
                    if (playerNum == 1) p1SelectedWeapon = wt;
                    else p2SelectedWeapon = wt;
                    ApplyPreviewToFighters();
                    ProceduralAudio.Play(SoundType.MenuClick, 0.6f);
                }
            }
            GUILayout.EndHorizontal();
            GUI.backgroundColor = Color.white;

            WeaponData wData = WeaponData.GetDefault(playerNum == 1 ? p1SelectedWeapon : p2SelectedWeapon);
            GUIStyle weaponTitle = new GUIStyle(GUI.skin.label) { fontSize = 14, fontStyle = FontStyle.BoldAndItalic, normal = { textColor = pColor } };
            GUILayout.Label($"» {wData.vietnameseTitle}", weaponTitle);
            GUIStyle descStyle = new GUIStyle(GUI.skin.label) { fontSize = 12, wordWrap = true, normal = { textColor = new Color(0.85f, 0.9f, 0.95f) } };
            GUILayout.Label($"  {wData.description}", descStyle);

            GUILayout.Space(6);

            // ── SKILL 1 (2 ROWS x 3 COLUMNS) ──
            SkillId curS1 = playerNum == 1 ? p1SelectedSkill1 : p2SelectedSkill1;
            GUILayout.Label("⭐ CHIÊU THỨC 1 (SKILL 1):", sectionLabel);
            DrawSkillButtonsGrid(playerNum, 1, curS1, pColor, contentWidth);
            SkillData s1Data = SkillData.GetDefault(curS1);
            GUIStyle skillInfoStyle = new GUIStyle(GUI.skin.label) { fontSize = 12, fontStyle = FontStyle.Italic, normal = { textColor = new Color(1f, 0.92f, 0.45f) } };
            GUILayout.Label($"» {s1Data.vietnameseTitle}  |  Sát thương: {s1Data.damage}  |  Mana: {s1Data.manaCost}  |  Hồi: {s1Data.cooldown}s", skillInfoStyle);

            GUILayout.Space(4);

            SkillId curS2 = playerNum == 1 ? p1SelectedSkill2 : p2SelectedSkill2;
            GUILayout.Label("⭐ CHIÊU THỨC 2 (SKILL 2):", sectionLabel);
            DrawSkillButtonsGrid(playerNum, 2, curS2, pColor, contentWidth);
            SkillData s2Data = SkillData.GetDefault(curS2);
            GUILayout.Label($"» {s2Data.vietnameseTitle}  |  Sát thương: {s2Data.damage}  |  Mana: {s2Data.manaCost}  |  Hồi: {s2Data.cooldown}s", skillInfoStyle);

            GUILayout.Space(6);

            GUILayout.Label("🗺️ CHỌN BẢN ĐỒ THI ĐẤU (KHÁC MAP SẼ RANDOM 50/50):", sectionLabel);
            ArenaType curMap = playerNum == 1 ? p1SelectedArena : p2SelectedArena;
            ArenaType[] allArenas = (ArenaType[])Enum.GetValues(typeof(ArenaType));
            float mapRow1W = (contentWidth - 12f) / 3f;
            GUILayout.BeginHorizontal();
            for (int i = 0; i < 3 && i < allArenas.Length; i++)
            {
                DrawSingleArenaButton(playerNum, allArenas[i], curMap, pColor, mapRow1W);
            }
            GUILayout.EndHorizontal();
            GUILayout.Space(2);

            float mapRow2W = (contentWidth - 8f) / 2f;
            GUILayout.BeginHorizontal();
            for (int i = 3; i < allArenas.Length; i++)
            {
                DrawSingleArenaButton(playerNum, allArenas[i], curMap, pColor, mapRow2W);
            }
            GUILayout.EndHorizontal();
            GUI.backgroundColor = Color.white;

            int mapIdx = (int)curMap % FighterCustomization.ArenaTitles.Length;
            GUIStyle mapTitleStyle = new GUIStyle(GUI.skin.label) { fontSize = 13, fontStyle = FontStyle.BoldAndItalic, normal = { textColor = new Color(0.3f, 0.95f, 1f) } };
            GUILayout.Label($"» {FighterCustomization.ArenaTitles[mapIdx]}", mapTitleStyle);
            GUILayout.Label($"  {FighterCustomization.ArenaDescriptions[mapIdx]}", descStyle);

            if (playerNum == 2)
            {
                GUILayout.Space(6);
                GUILayout.Label("🎮 CHẾ ĐỘ ĐIỀU KHIỂN P2:", sectionLabel);
                float ctrlBtnW = (contentWidth - 18f) / 4f;
                GUILayout.BeginHorizontal();
                foreach (ControlType ct in Enum.GetValues(typeof(ControlType)))
                {
                    if (ct == ControlType.NetworkRemote) continue;

                    bool isCur = p2ControlType == ct;
                    GUI.backgroundColor = isCur ? Color.yellow : new Color(0.25f, 0.27f, 0.32f);
                    string ctLabel = ct == ControlType.Human ? "👥 PvP (Phím)" : ct.ToString().Replace("AI_", "🤖 Bot ");
                    GUIStyle ctStyle = new GUIStyle(GUI.skin.button) { fontSize = isCur ? 13 : 12, fontStyle = isCur ? FontStyle.BoldAndItalic : FontStyle.Bold };
                    if (GUILayout.Button(ctLabel, ctStyle, GUILayout.Width(ctrlBtnW), GUILayout.Height(32)))
                    {
                        p2ControlType = ct;
                        ProceduralAudio.Play(SoundType.MenuClick, 0.6f);
                    }
                }
                GUILayout.EndHorizontal();
                GUI.backgroundColor = Color.white;
            }

            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        private void DrawSingleArenaButton(int playerNum, ArenaType at, ArenaType curArena, Color pColor, float width)
        {
            bool isSel = (curArena == at);
            GUI.backgroundColor = isSel ? pColor : new Color(0.25f, 0.27f, 0.32f);
            string aLabel = FighterCustomization.ArenaShortNames[(int)at % FighterCustomization.ArenaShortNames.Length];
            if (isSel) aLabel = "✓ " + aLabel;

            GUIStyle aBtnStyle = new GUIStyle(GUI.skin.button)
            {
                fontSize = isSel ? 13 : 12,
                fontStyle = isSel ? FontStyle.BoldAndItalic : FontStyle.Bold
            };
            if (GUILayout.Button(aLabel, aBtnStyle, GUILayout.Width(width), GUILayout.Height(30)))
            {
                if (playerNum == 1) p1SelectedArena = at;
                else p2SelectedArena = at;

                activeMatchArena = at;
                if (Arena.ArenaBuilder.Instance != null)
                {
                    Arena.ArenaBuilder.Instance.RebuildArena(at);
                }
                if (ShadowNetworkManager.Instance != null && ShadowNetworkManager.Instance.IsNetworkActive)
                {
                    ShadowNetworkManager.Instance.SyncSelectionChange();
                }
                ProceduralAudio.Play(SoundType.MenuClick, 0.65f);
            }
        }

        private void DrawSingleSkinButton(int playerNum, SkinType st, SkinType curSkin, Color pColor, float width)
        {
            bool isSelSkin = (curSkin == st);
            GUI.backgroundColor = isSelSkin ? pColor : new Color(0.25f, 0.27f, 0.32f);
            string sLabel = FighterCustomization.SkinNames[(int)st % FighterCustomization.SkinNames.Length];
            if (isSelSkin) sLabel = "✓ " + sLabel;

            GUIStyle sBtnStyle = new GUIStyle(GUI.skin.button)
            {
                fontSize = isSelSkin ? 13 : 12,
                fontStyle = isSelSkin ? FontStyle.BoldAndItalic : FontStyle.Bold
            };
            if (GUILayout.Button(sLabel, sBtnStyle, GUILayout.Width(width), GUILayout.Height(30)))
            {
                if (playerNum == 1) p1SelectedSkin = st;
                else p2SelectedSkin = st;
                ApplyPreviewToFighters();
                ProceduralAudio.Play(SoundType.MenuClick, 0.65f);
            }
        }

        private void DrawSkillButtonsGrid(int playerNum, int slot, SkillId current, Color highlight, float contentWidth)
        {
            SkillId[] allSkills = (SkillId[])Enum.GetValues(typeof(SkillId));
            float btnW = (contentWidth - 14f) / 3f;

            for (int row = 0; row < 2; row++)
            {
                GUILayout.BeginHorizontal();
                for (int col = 0; col < 3; col++)
                {
                    int idx = row * 3 + col;
                    if (idx >= allSkills.Length) break;

                    SkillId s = allSkills[idx];
                    bool isSel = current == s;
                    GUI.backgroundColor = isSel ? highlight : new Color(0.25f, 0.27f, 0.32f);
                    string sName = GetSkillShortName(s);
                    if (isSel) sName = "✓ " + sName;

                    GUIStyle btnStyle = new GUIStyle(GUI.skin.button)
                    {
                        fontSize = isSel ? 13 : 12,
                        fontStyle = isSel ? FontStyle.BoldAndItalic : FontStyle.Bold
                    };
                    if (GUILayout.Button(sName, btnStyle, GUILayout.Width(btnW), GUILayout.Height(30)))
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
                        ApplyPreviewToFighters();
                        ProceduralAudio.Play(SoundType.MenuClick, 0.6f);
                    }
                }
                GUILayout.EndHorizontal();
                GUILayout.Space(2);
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

        private string GetSkillIconBadge(SkillId s)
        {
            switch (s)
            {
                case SkillId.ShadowStep:     return "🌀\nBLINK";
                case SkillId.DarkSurge:      return "⚡\nSURGE";
                case SkillId.CycloneSpin:    return "🌪\nSPIN";
                case SkillId.MeteorSlam:     return "☄️\nMETEOR";
                case SkillId.ShadowCounter:  return "🛡️\nCOUNTER";
                case SkillId.ExecutionLaser: return "🔴\nLASER";
                default: return s.ToString();
            }
        }

        private GUIStyle EditorBoldLabel()
        {
            if (_boldLabelStyle == null) SetupStyles();
            return _boldLabelStyle;
        }

        public void ResolveArenaVote()
        {
            if (p1SelectedArena == p2SelectedArena)
            {
                activeMatchArena = p1SelectedArena;
                int mIdx = (int)activeMatchArena % FighterCustomization.ArenaTitles.Length;
                mapVoteSummaryText = $"🗺️ ĐỒNG THUẬN: {FighterCustomization.ArenaTitles[mIdx]}";
            }
            else
            {
                bool p1WonRoll = UnityEngine.Random.value > 0.5f;
                activeMatchArena = p1WonRoll ? p1SelectedArena : p2SelectedArena;
                string winnerLabel = p1WonRoll ? "P1" : "P2";
                int mIdx = (int)activeMatchArena % FighterCustomization.ArenaTitles.Length;
                mapVoteSummaryText = $"🎲 RANDOM 50/50 ({winnerLabel} THẮNG): {FighterCustomization.ArenaTitles[mIdx]}";
            }

            if (Arena.ArenaBuilder.Instance != null)
            {
                Arena.ArenaBuilder.Instance.RebuildArena(activeMatchArena);
            }
        }

        public void StartDuel()
        {
            if (GameManager.Instance != null && GameManager.Instance.IsPaused)
            {
                GameManager.Instance.ResumeGame();
            }

            if (p1ColorIndex == p2ColorIndex)
            {
                p2ColorIndex = FighterCustomization.GetNonDuplicateColorIndex(p2ColorIndex, p1ColorIndex);
            }

            if (matchState == MatchState.Selection || (currentRound == 1 && p1RoundWins == 0 && p2RoundWins == 0))
            {
                if (ShadowNetworkManager.Instance == null || !ShadowNetworkManager.Instance.IsNetworkActive || ShadowNetworkManager.Instance.CurrentRole != NetworkPlayRole.Client)
                {
                    ResolveArenaVote();
                }
            }
            else if (Arena.ArenaBuilder.Instance != null && Arena.ArenaBuilder.Instance.currentArenaType != activeMatchArena)
            {
                Arena.ArenaBuilder.Instance.RebuildArena(activeMatchArena);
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

                Color c1 = FighterCustomization.GetColor(p1ColorIndex);
                p1.ApplyCustomization(c1, p1SelectedSkin, p1ColorIndex);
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
                        p2.controlType = ShadowNetworkManager.Instance.ConnectedClientsCount > 1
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

                Color c2 = FighterCustomization.GetColor(p2ColorIndex);
                p2.ApplyCustomization(c2, p2SelectedSkin, p2ColorIndex);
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

            introMainText = $"ROUND {currentRound}";
            introSubText = !string.IsNullOrEmpty(mapVoteSummaryText) ? mapVoteSummaryText : "CHUẨN BỊ CHIẾN ĐẤU";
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

            float barWidth = Mathf.Min(w * 0.38f, 430f);
            float barHeight = 22f;
            float topY = 20f;

            // Mirror Network Status in combat
            if (ShadowNetworkManager.Instance != null && ShadowNetworkManager.Instance.IsNetworkActive)
            {
                var net = ShadowNetworkManager.Instance;
                float netW = 195f;
                Rect netRect = new Rect(w - netW - 15f, 15f, netW, 24f);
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
                    text = $"👑 HOST (P1) | P2: {(net.ConnectedClientsCount > 1 ? "ĐÃ VÀO" : "BOT/CHỜ")}";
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
            float timerW = 76f;
            Rect timerRect = new Rect((w - timerW) * 0.5f, topY - 4f, timerW, 42f);
            GUI.DrawTexture(timerRect, _darkTex);
            GUI.Label(timerRect, Mathf.CeilToInt(matchTimer).ToString(), _titleStyle);

            // Round Tracker under timer
            GUI.Label(new Rect(timerRect.x - 10f, timerRect.y + 39f, timerW + 20f, 18f), $"ROUND {currentRound}", _subStyle);

            // Compact Pause & Guidebook Buttons under Round Tracker
            float topBtnW = 92f;
            Rect pauseBtnRect = new Rect(w * 0.5f - topBtnW - 3f, timerRect.y + 58f, topBtnW, 22f);
            GUI.backgroundColor = new Color(0.28f, 0.35f, 0.45f, 0.9f);
            if (GUI.Button(pauseBtnRect, "⏸️ TẠM DỪNG", new GUIStyle(GUI.skin.button) { fontSize = 10, fontStyle = FontStyle.Bold }))
            {
                ProceduralAudio.Play(SoundType.MenuClick, 0.7f);
                if (GameManager.Instance != null)
                {
                    GameManager.Instance.TogglePause();
                }
            }

            Rect guideBtnRect = new Rect(w * 0.5f + 3f, timerRect.y + 58f, topBtnW, 22f);
            GUI.backgroundColor = showGuidebook ? new Color(1f, 0.82f, 0.22f, 0.95f) : new Color(0.18f, 0.52f, 0.85f, 0.9f);
            if (GUI.Button(guideBtnRect, "📖 SỔ TAY [F1]", new GUIStyle(GUI.skin.button) { fontSize = 10, fontStyle = FontStyle.Bold }))
            {
                ProceduralAudio.Play(SoundType.MenuClick, 0.7f);
                showGuidebook = !showGuidebook;
            }
            GUI.backgroundColor = Color.white;

            int activeMapIdx = (int)activeMatchArena % FighterCustomization.ArenaShortNames.Length;
            GUI.Label(
                new Rect(w * 0.5f - 110f, timerRect.y + 81f, 220f, 16f),
                $"🗺️ {FighterCustomization.ArenaShortNames[activeMapIdx]}",
                new GUIStyle(_subStyle) { fontSize = 10, fontStyle = FontStyle.Bold, normal = { textColor = new Color(0.55f, 0.92f, 1f, 0.85f) } }
            );

            // PLAYER 1 HP & MANA (LEFT)
            if (p1 != null)
            {
                float p1X = timerRect.x - barWidth - 22f;

                GUI.Label(new Rect(p1X, topY - 19f, barWidth, 18f), $"P1: {p1.WeaponData.vietnameseTitle}", EditorBoldLabel());
                GUI.DrawTexture(new Rect(p1X, topY, barWidth, barHeight), _darkTex);

                float ghostRatio = Mathf.Clamp01(_p1GhostHp / p1.maxHealth);
                GUI.DrawTexture(new Rect(p1X + barWidth * (1f - ghostRatio), topY, barWidth * ghostRatio, barHeight), _ghostBarTex);

                float hpRatio = Mathf.Clamp01((float)p1.currentHealth / p1.maxHealth);
                GUI.color = p1.themeColor;
                GUI.DrawTexture(new Rect(p1X + barWidth * (1f - hpRatio), topY, barWidth * hpRatio, barHeight), _whiteTex);
                GUI.color = Color.white;

                GUI.Label(new Rect(p1X, topY, barWidth - 10f, barHeight), $"{p1.currentHealth} / {p1.maxHealth}", new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleRight, fontStyle = FontStyle.Bold, fontSize = 12 });

                float manaY = topY + barHeight + 3f;
                float manaH = 7f;
                GUI.DrawTexture(new Rect(p1X, manaY, barWidth, manaH), _darkTex);
                float manaRatio = Mathf.Clamp01(p1.currentMana / p1.maxMana);
                GUI.DrawTexture(new Rect(p1X + barWidth * (1f - manaRatio), manaY, barWidth * manaRatio, manaH), _manaBarTex);

                DrawRoundWinOrbs(p1X, manaY + manaH + 4f, barWidth, p1RoundWins, true, p1.themeColor);

                // League of Legends Style Compact Action Dock (Bottom-Left)
                DrawLoLActionDock(p1, 14f, h - 68f, false);

                if (p1.ComboHits > 1)
                {
                    GUI.Label(new Rect(p1X, topY + 56f, 190f, 32f), $"{p1.ComboHits} HITS COMBO!", _comboStyle);
                }
            }

            // PLAYER 2 HP & MANA (RIGHT)
            if (p2 != null)
            {
                float p2X = timerRect.x + timerW + 22f;

                GUI.Label(new Rect(p2X, topY - 19f, barWidth, 18f), $"P2 ({(p2.controlType == ControlType.Human ? "PvP" : "AI")}): {p2.WeaponData.vietnameseTitle}", EditorBoldLabel());
                GUI.DrawTexture(new Rect(p2X, topY, barWidth, barHeight), _darkTex);

                float ghostRatio = Mathf.Clamp01(_p2GhostHp / p2.maxHealth);
                GUI.DrawTexture(new Rect(p2X, topY, barWidth * ghostRatio, barHeight), _ghostBarTex);

                float hpRatio = Mathf.Clamp01((float)p2.currentHealth / p2.maxHealth);
                GUI.color = p2.themeColor;
                GUI.DrawTexture(new Rect(p2X, topY, barWidth * hpRatio, barHeight), _whiteTex);
                GUI.color = Color.white;

                GUI.Label(new Rect(p2X + 10f, topY, barWidth, barHeight), $"{p2.currentHealth} / {p2.maxHealth}", new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleLeft, fontStyle = FontStyle.Bold, fontSize = 12 });

                float manaY = topY + barHeight + 3f;
                float manaH = 7f;
                GUI.DrawTexture(new Rect(p2X, manaY, barWidth, manaH), _darkTex);
                float manaRatio = Mathf.Clamp01(p2.currentMana / p2.maxMana);
                GUI.DrawTexture(new Rect(p2X, manaY, barWidth * manaRatio, manaH), _manaBarTex);

                DrawRoundWinOrbs(p2X, manaY + manaH + 4f, barWidth, p2RoundWins, false, p2.themeColor);

                // League of Legends Style Compact Action Dock (Bottom-Right)
                float dockW = 6 * 50f + 5 * 4f + 12f;
                DrawLoLActionDock(p2, w - dockW - 14f, h - 68f, true);

                if (p2.ComboHits > 1)
                {
                    GUI.Label(new Rect(p2X + barWidth - 190f, topY + 56f, 190f, 32f), $"{p2.ComboHits} HITS COMBO!", _comboStyle);
                }
            }
        }

        private void DrawRoundWinOrbs(float barX, float y, float barWidth, int wins, bool alignRight, Color themeColor)
        {
            float badgeW = 142f;
            float badgeH = 20f;
            float x = alignRight ? (barX + barWidth - badgeW) : barX;

            GUI.DrawTexture(new Rect(x, y, badgeW, badgeH), _darkTex);

            string orb1 = wins >= 1 ? "●" : "○";
            string orb2 = wins >= 2 ? "●" : "○";
            string text = alignRight ? $"HIỆP THẮNG:  {orb1}  {orb2}" : $"{orb1}  {orb2}  :HIỆP THẮNG";

            GUIStyle orbStyle = new GUIStyle(EditorBoldLabel())
            {
                fontSize = 12,
                alignment = TextAnchor.MiddleCenter
            };
            orbStyle.normal.textColor = wins > 0 ? new Color(1f, 0.88f, 0.22f) : Color.Lerp(themeColor, Color.white, 0.5f);
            GUI.Label(new Rect(x, y, badgeW, badgeH), text, orbStyle);
        }

        private void DrawLoLActionDock(FighterController f, float x, float y, bool isRightSide)
        {
            float slotSize = 50f;
            float gap = 4f;
            int slotCount = 6;
            float dockW = slotCount * slotSize + (slotCount - 1) * gap + 12f;
            float dockH = slotSize + 10f;

            Rect dockRect = new Rect(x, y, dockW, dockH);
            GUI.DrawTexture(dockRect, _lolHudBgTex);

            GUI.color = new Color(f.themeColor.r, f.themeColor.g, f.themeColor.b, 0.75f);
            GUI.DrawTexture(new Rect(dockRect.x, dockRect.y, dockRect.width, 2f), _whiteTex);
            GUI.color = Color.white;

            bool isP1 = f.playerId == PlayerId.Player1;
            float startX = x + 6f;
            float slotY = y + 6f;

            // Slot 0: Normal Attack
            DrawLoLSlot(new Rect(startX + (slotSize + gap) * 0, slotY, slotSize, slotSize),
                "⚔️\nĐÁNH", isP1 ? "J" : "B/1", 1f, 0f, 0, f.currentMana, f.themeColor);

            // Slot 1: Heavy Attack
            DrawLoLSlot(new Rect(startX + (slotSize + gap) * 1, slotY, slotSize, slotSize),
                "💥\nMẠNH", isP1 ? "K" : "N/2", 1f, 0f, 0, f.currentMana, f.themeColor);

            // Slot 2: Skill 1 (Q / U)
            float s1Rem = (1f - f.Skill1CooldownProgress) * f.Skill1Data.cooldown;
            DrawLoLSlot(new Rect(startX + (slotSize + gap) * 2, slotY, slotSize, slotSize),
                GetSkillIconBadge(f.skill1), isP1 ? "U" : "H/4", f.Skill1CooldownProgress, s1Rem, f.Skill1Data.manaCost, f.currentMana, f.themeColor);

            // Slot 3: Skill 2 (W / I)
            float s2Rem = (1f - f.Skill2CooldownProgress) * f.Skill2Data.cooldown;
            DrawLoLSlot(new Rect(startX + (slotSize + gap) * 3, slotY, slotSize, slotSize),
                GetSkillIconBadge(f.skill2), isP1 ? "I" : "Y/5", f.Skill2CooldownProgress, s2Rem, f.Skill2Data.manaCost, f.currentMana, f.themeColor);

            // Slot 4: Dash (E / Shift)
            float dashRem = (1f - f.DashCooldownProgress) * f.dashCooldown;
            DrawLoLSlot(new Rect(startX + (slotSize + gap) * 4, slotY, slotSize, slotSize),
                "💨\nDASH", isP1 ? "Shift" : "R-Shf", f.DashCooldownProgress, dashRem, 0, f.currentMana, f.themeColor);

            // Slot 5: Block / Parry (R / L)
            DrawLoLSlot(new Rect(startX + (slotSize + gap) * 5, slotY, slotSize, slotSize),
                "🛡️\nPARRY", isP1 ? "L" : "M/3", 1f, 0f, 0, f.currentMana, f.themeColor);
        }

        private void DrawLoLSlot(Rect rect, string iconLabel, string keybind, float progress, float remainingSec, int manaCost, float currentMana, Color accentColor)
        {
            GUI.DrawTexture(rect, _lolSlotBgTex);

            bool isReady = progress >= 0.999f;
            bool hasMana = currentMana >= manaCost;

            // Border frame
            Color borderCol = (isReady && hasMana)
                ? Color.Lerp(accentColor, Color.white, 0.2f)
                : new Color(0.28f, 0.3f, 0.35f, 0.8f);

            GUI.color = borderCol;
            GUI.DrawTexture(new Rect(rect.x, rect.y, rect.width, 1.5f), _whiteTex);
            GUI.DrawTexture(new Rect(rect.x, rect.y + rect.height - 1.5f, rect.width, 1.5f), _whiteTex);
            GUI.DrawTexture(new Rect(rect.x, rect.y, 1.5f, rect.height), _whiteTex);
            GUI.DrawTexture(new Rect(rect.x + rect.width - 1.5f, rect.y, 1.5f, rect.height), _whiteTex);
            GUI.color = Color.white;

            // Center Icon & Short Name
            GUIStyle centerStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 10,
                fontStyle = FontStyle.Bold,
                normal = { textColor = (isReady && hasMana) ? Color.white : new Color(0.55f, 0.58f, 0.62f) }
            };
            GUI.Label(new Rect(rect.x, rect.y + 8f, rect.width, rect.height - 16f), iconLabel, centerStyle);

            // Cooldown Curtain Wipe + Remaining Seconds (LoL Style)
            if (!isReady)
            {
                float h = rect.height * (1f - progress);
                GUI.DrawTexture(new Rect(rect.x, rect.y + rect.height - h, rect.width, h), _cdOverlayTex);

                GUIStyle cdNumStyle = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.MiddleCenter,
                    fontSize = 13,
                    fontStyle = FontStyle.Bold,
                    normal = { textColor = new Color(1f, 0.88f, 0.25f) }
                };
                GUI.Label(rect, $"{remainingSec:F1}s", cdNumStyle);
            }
            else if (!hasMana && manaCost > 0)
            {
                GUI.DrawTexture(rect, _cdOverlayTex);
            }

            // Keybind Badge (Top-Left Corner)
            GUIStyle keyStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.UpperLeft,
                fontSize = 9,
                fontStyle = FontStyle.Bold,
                normal = { textColor = new Color(1f, 0.92f, 0.35f) }
            };
            GUI.Label(new Rect(rect.x + 3f, rect.y + 1f, rect.width - 4f, 14f), keybind, keyStyle);

            // Mana Cost Badge (Bottom-Right Corner)
            if (manaCost > 0)
            {
                GUIStyle mpStyle = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.LowerRight,
                    fontSize = 9,
                    fontStyle = FontStyle.Bold,
                    normal = { textColor = hasMana ? new Color(0.3f, 0.88f, 1f) : new Color(1f, 0.35f, 0.35f) }
                };
                GUI.Label(new Rect(rect.x + 2f, rect.y + rect.height - 14f, rect.width - 4f, 13f), $"{manaCost}MP", mpStyle);
            }
        }

        // --- INTERACTIVE GUIDEBOOK MODAL (NON-PAUSING IN COMBAT) ---
        private void DrawGuidebookModal()
        {
            float w = Screen.width;
            float h = Screen.height;

            float modalW = Mathf.Min(w * 0.82f, 820f);
            float modalH = Mathf.Min(h * 0.78f, 510f);
            Rect modalRect = new Rect((w - modalW) * 0.5f, (h - modalH) * 0.48f, modalW, modalH);

            GUI.DrawTexture(modalRect, _guideBgTex);

            // Gold Neon Border
            GUI.color = new Color(0.25f, 0.85f, 1f, 0.95f);
            GUI.DrawTexture(new Rect(modalRect.x, modalRect.y, modalRect.width, 3f), _whiteTex);
            GUI.DrawTexture(new Rect(modalRect.x, modalRect.y + modalRect.height - 3f, modalRect.width, 3f), _whiteTex);
            GUI.DrawTexture(new Rect(modalRect.x, modalRect.y, 3f, modalRect.height), _whiteTex);
            GUI.DrawTexture(new Rect(modalRect.x + modalRect.width - 3f, modalRect.y, 3f, modalRect.height), _whiteTex);
            GUI.color = Color.white;

            // Header & Close Button
            GUIStyle headerStyle = new GUIStyle(_titleStyle) { fontSize = 21, fontStyle = FontStyle.BoldAndItalic, normal = { textColor = Color.yellow } };
            GUI.Label(new Rect(modalRect.x, modalRect.y + 8f, modalRect.width, 30f), "📖 SỔ TAY VÕ HỌC & CẨM NANG CHIẾN THUẬT [F1]", headerStyle);

            GUI.backgroundColor = new Color(0.9f, 0.25f, 0.25f);
            if (GUI.Button(new Rect(modalRect.x + modalRect.width - 96f, modalRect.y + 8f, 84f, 28f), "✖ ĐÓNG", new GUIStyle(_buttonStyle) { fontSize = 12 }))
            {
                ProceduralAudio.Play(SoundType.MenuClick, 0.7f);
                showGuidebook = false;
            }
            GUI.backgroundColor = Color.white;

            // Real-time Warning if in Fighting state
            if (matchState == MatchState.Fighting)
            {
                GUIStyle warnStyle = new GUIStyle(_subStyle) { fontSize = 12, fontStyle = FontStyle.Bold, normal = { textColor = new Color(1f, 0.45f, 0.35f) } };
                GUI.Label(new Rect(modalRect.x, modalRect.y + 36f, modalRect.width, 20f), "⚠️ LƯU Ý: Trận đấu vẫn đang diễn ra theo thời gian thực khi mở Sổ tay! Hãy đọc nhanh!", warnStyle);
            }
            else
            {
                GUIStyle subInfo = new GUIStyle(_subStyle) { fontSize = 12, normal = { textColor = new Color(0.7f, 0.9f, 1f) } };
                GUI.Label(new Rect(modalRect.x, modalRect.y + 36f, modalRect.width, 20f), "Nắm vững hệ thống điều khiển, tầm vũ khí và thông số 6 chiêu thức trước khi bước vào quyết đấu!", subInfo);
            }

            // 4 Category Tabs
            string[] tabNames = {
                "🎮 1. ĐIỀU KHIỂN & CƠ CHẾ",
                "⚔️ 2. BỐN HỆ VŨ KHÍ",
                "⭐ 3. SÁU TUYỆT KỸ (SKILLS)",
                "⛩️ 4. ĐỊA HÌNH CHIẾN THUẬT"
            };
            float tabY = modalRect.y + 62f;
            float tabW = (modalRect.width - 36f) / 4f;
            for (int t = 0; t < tabNames.Length; t++)
            {
                bool isSel = (_guidebookTab == t);
                GUI.backgroundColor = isSel ? new Color(0.15f, 0.8f, 1f) : new Color(0.22f, 0.25f, 0.32f);
                GUIStyle tStyle = new GUIStyle(GUI.skin.button) { fontSize = 12, fontStyle = isSel ? FontStyle.BoldAndItalic : FontStyle.Bold };
                if (GUI.Button(new Rect(modalRect.x + 12f + t * (tabW + 4f), tabY, tabW, 32f), tabNames[t], tStyle))
                {
                    _guidebookTab = t;
                    _guideScrollPos = Vector2.zero;
                    ProceduralAudio.Play(SoundType.MenuClick, 0.6f);
                }
            }
            GUI.backgroundColor = Color.white;

            // Content Area
            Rect contentRect = new Rect(modalRect.x + 16f, tabY + 40f, modalRect.width - 32f, modalRect.height - 114f);
            GUILayout.BeginArea(contentRect);
            _guideScrollPos = GUILayout.BeginScrollView(_guideScrollPos, false, true);

            GUIStyle hStyle = new GUIStyle(GUI.skin.label) { fontSize = 15, fontStyle = FontStyle.Bold, normal = { textColor = new Color(1f, 0.88f, 0.25f) } };
            GUIStyle bStyle = new GUIStyle(GUI.skin.label) { fontSize = 13, wordWrap = true, normal = { textColor = new Color(0.9f, 0.94f, 0.98f) } };

            if (_guidebookTab == 0)
            {
                GUILayout.Label("🎮 BẢNG PHÍM ĐIỀU KHIỂN CHI TIẾT:", hStyle);
                GUILayout.Label(
                    "• PLAYER 1 (Bên Trái): Di chuyển [A / D]  |  Nhảy / Nhảy đôi [W hoặc Space]  |  Tụt xuống sàn 1 chiều [S]\n" +
                    "  Đánh thường Combo [J]  |  Đòn mạnh đặc trưng [K]  |  Chiêu 1 [U]  |  Chiêu 2 [I]  |  Lướt 8 hướng [Left-Shift]  |  Đỡ / Parry [L]\n\n" +
                    "• PLAYER 2 (Bên Phải): Di chuyển [◀ / ▶]  |  Nhảy / Nhảy đôi [▲ hoặc Num 8]  |  Tụt xuống sàn 1 chiều [▼]\n" +
                    "  Đánh thường Combo [B hoặc Num 1]  |  Đòn mạnh [N hoặc Num 2]  |  Chiêu 1 [H / Num 4]  |  Chiêu 2 [Y / Num 5]  |  Lướt [Right-Shift / Num 0]  |  Đỡ [M / Num 3]", bStyle);

                GUILayout.Space(8);
                GUILayout.Label("🛡️ CƠ CHẾ CHIẾN ĐẤU CỐT LÕI:", hStyle);
                GUILayout.Label(
                    "1. ĐỠ ĐÒN HOÀN HẢO (PERFECT PARRY - Cửa sổ 0.18 giây):\n" +
                    "   Nếu bạn nhấn phím Đỡ [L / M] ngay khoảnh khắc đòn đánh của đối phương chạm tới (trong vòng 0.18s), bạn sẽ kích hoạt PARRY: Miễn nhiễm 100% sát thương, hồi ngay +22 Mana và làm đối thủ bị choáng (Stun) 0.45s!\n" +
                    "2. ĐỠ ĐÒN THƯỜNG (BLOCK): Giữ phím Đỡ giúp giảm 75% sát thương nhận vào và hồi +10 Mana mỗi lần chịu đòn.\n" +
                    "3. LƯỚT VÔ HƯỚNG (360° OMNIDIRECTIONAL DASH): Phím [Shift] giúp nhân vật lướt nhanh theo bất kỳ hướng mũi tên nào đang giữ và BẤT TỬ (miễn nhiễm sát thương) trong suốt 0.22 giây lướt.", bStyle);
            }
            else if (_guidebookTab == 1)
            {
                GUILayout.Label("⚔️ THÔNG SỐ & TUYỆT KỸ CỦA 4 HỆ VŨ KHÍ:", hStyle);
                foreach (WeaponType wt in Enum.GetValues(typeof(WeaponType)))
                {
                    WeaponData wd = WeaponData.GetDefault(wt);
                    string comboStr = string.Join(" -> ", wd.comboDamage);
                    string heavyMove = wt == WeaponType.Unarmed ? "Đấm Móc Thượng Phong hất tung đối thủ lên trời"
                        : (wt == WeaponType.Katana ? "Iaijutsu Trảm: Lướt chớp nhoáng 3.5m chém ngang cực mạnh"
                        : (wt == WeaponType.Spear ? "Thương Phong Luân: Xoay thương 360 độ càn quét phía trước"
                        : "Nhảy lùi santo trên không và bắn Đại Tiễn xuyên giáp"));

                    GUILayout.Label($"★ {wd.vietnameseTitle.ToUpper()}", new GUIStyle(hStyle) { normal = { textColor = Color.cyan } });
                    GUILayout.Label(
                        $"   • Tầm đánh: {wd.attackRange}m   |   Tốc độ ra đòn: {wd.attackSpeed}s   |   Hồi Mana mỗi đòn trúng: +{wd.manaGainOnHit} MP\n" +
                        $"   • Sát thương chuỗi Combo [J]: [{comboStr}]   |   Sát thương đòn Mạnh [K]: {wd.heavyDamage} DMG\n" +
                        $"   • Đòn Mạnh Đặc Trưng [K]: {heavyMove}\n" +
                        $"   • Mô tả: {wd.description}", bStyle);
                    GUILayout.Space(6);
                }
            }
            else if (_guidebookTab == 2)
            {
                GUILayout.Label("⭐ BẢNG PHÂN TÍCH SỨC MẠNH 6 TUYỆT KỸ (SKILLS):", hStyle);
                foreach (SkillId sid in Enum.GetValues(typeof(SkillId)))
                {
                    SkillData sd = SkillData.GetDefault(sid);
                    GUILayout.Label($"★ {sd.vietnameseTitle} ({sd.skillName})", new GUIStyle(hStyle) { normal = { textColor = new Color(1f, 0.85f, 0.3f) } });
                    GUILayout.Label(
                        $"   • Sát thương: {sd.damage} DMG   |   Tiêu hao: {sd.manaCost} Mana   |   Hồi chiêu: {sd.cooldown}s   |   Thời gian niệm: {sd.castTime}s\n" +
                        $"   • Tác dụng & Chiến thuật: {sd.description}", bStyle);
                    GUILayout.Space(6);
                }
            }
            else if (_guidebookTab == 3)
            {
                GUILayout.Label("🎲 CƠ CHẾ BỎ PHIẾU BẢN ĐỒ (50/50 RANDOM MAP VOTE):", hStyle);
                GUILayout.Label(
                    "• Trước trận đấu, cả P1 và P2 đều có quyền chọn 1 trong 5 Đấu Trường.\n" +
                    "• Nếu 2 người chọn CÙNG 1 MAP: Trận đấu sẽ diễn ra ngay tại đấu trường đồng thuận đó (100%).\n" +
                    "• Nếu 2 người chọn 2 MAP KHÁC NHAU: Hệ thống sẽ tung đồng xu xác suất 50% / 50% công bằng để chọn ngẫu nhiên 1 trong 2 bản đồ!\n" +
                    "• Mọi bục nhảy trên cả 5 bản đồ đều là Sàn 1 Chiều (One-Way Platform): Nhảy xuyên từ dưới lên và nhấn [S] hoặc [Mũi tên Xuống] để tụt nhanh xuống dưới.", bStyle);

                GUILayout.Space(8);
                GUILayout.Label("🗺️ DANH SÁCH 5 ĐẤU TRƯỜNG & CƠ CHẾ ĐẶC TRƯNG:", hStyle);
                for (int m = 0; m < FighterCustomization.ArenaTitles.Length; m++)
                {
                    GUILayout.Label($"★ {m + 1}. {FighterCustomization.ArenaTitles[m].ToUpper()}", new GUIStyle(hStyle) { normal = { textColor = new Color(0.35f, 0.95f, 1f) } });
                    GUILayout.Label($"   • {FighterCustomization.ArenaDescriptions[m]}", bStyle);
                    GUILayout.Space(5);
                }
            }

            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        private void DrawBanner()
        {
            float w = Screen.width;
            float h = Screen.height;

            Rect r = new Rect(0, h * 0.22f, w, 60f);
            GUI.DrawTexture(r, _darkTex);
            GUI.Label(r, _bannerText, new GUIStyle(_titleStyle) { fontSize = 30, fontStyle = FontStyle.BoldAndItalic, normal = { textColor = Color.yellow } });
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
            GUI.DrawTexture(new Rect(0, 0, w, h), _pauseBackdropTex);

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
            GUI.DrawTexture(snapRect, _pauseSnapBgTex);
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

            ApplyPreviewToFighters();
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
