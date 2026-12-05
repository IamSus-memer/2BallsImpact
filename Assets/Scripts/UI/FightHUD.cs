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
using ShadowFight2D.Story;

namespace ShadowFight2D.UI
{
    public partial class FightHUD : MonoBehaviour
    {
        public static FightHUD Instance;

        public FighterController p1;
        public FighterController p2;

        public int p1RoundWins = 0;
        public int p2RoundWins = 0;
        public int currentRound = 1;
        public float matchTimer = 99f;
        public MatchState matchState = MatchState.Selection;
        public GameMenuMode currentMenuMode = GameMenuMode.MainMenu;

        public int LocalOnlinePlayerId
        {
            get
            {
                if (ShadowNetworkManager.Instance != null && ShadowNetworkManager.Instance.IsNetworkActive && ShadowNetworkManager.Instance.assignedLocalPlayerId == 2)
                    return 2;
                return 1;
            }
        }

        // Real-time Preview Cameras & RenderTextures
        private Camera _p1PreviewCam;
        private Camera _p2PreviewCam;
        private Camera _p3PreviewCam;
        private RenderTexture _p1PreviewRT;
        private RenderTexture _p2PreviewRT;
        private RenderTexture _p3PreviewRT;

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
        public bool isTrainingMode = false;
        public TrainingBotMode trainingBotMode = TrainingBotMode.Dummy;

        // Mirror Network settings
        public string serverIpInput = "127.0.0.1";
        public string steamIdInput = "";
        private Vector2 _lobbyScrollPos = Vector2.zero;
        private bool _showCreateSteamRoleModal = false;
        private bool _showJoinSteamIdRoleModal = false;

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
        private Texture2D _staminaBarTex;
        private Texture2D _lowStaminaBarTex;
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
            EnsurePreviewCameras();
        }

        public void EnsurePreviewCameras()
        {
            if (_p1PreviewRT == null || !_p1PreviewRT.IsCreated())
            {
                if (_p1PreviewRT != null) _p1PreviewRT.Release();
                _p1PreviewRT = new RenderTexture(320, 320, 16, RenderTextureFormat.ARGB32);
                _p1PreviewRT.filterMode = FilterMode.Bilinear;
                _p1PreviewRT.Create();
            }
            if (_p2PreviewRT == null || !_p2PreviewRT.IsCreated())
            {
                if (_p2PreviewRT != null) _p2PreviewRT.Release();
                _p2PreviewRT = new RenderTexture(320, 320, 16, RenderTextureFormat.ARGB32);
                _p2PreviewRT.filterMode = FilterMode.Bilinear;
                _p2PreviewRT.Create();
            }
            if (_p3PreviewRT == null || !_p3PreviewRT.IsCreated())
            {
                if (_p3PreviewRT != null) _p3PreviewRT.Release();
                _p3PreviewRT = new RenderTexture(320, 320, 16, RenderTextureFormat.ARGB32);
                _p3PreviewRT.filterMode = FilterMode.Bilinear;
                _p3PreviewRT.Create();
            }

            if (_p1PreviewCam == null)
            {
                GameObject cam1Obj = new GameObject("P1_PreviewCam");
                cam1Obj.transform.SetParent(transform, false);
                _p1PreviewCam = cam1Obj.AddComponent<Camera>();
                _p1PreviewCam.orthographic = true;
                _p1PreviewCam.orthographicSize = 1.4f;
                _p1PreviewCam.clearFlags = CameraClearFlags.SolidColor;
                _p1PreviewCam.backgroundColor = new Color(0.04f, 0.06f, 0.1f, 1f);
                _p1PreviewCam.targetTexture = _p1PreviewRT;
                _p1PreviewCam.depth = -20;
            }
            else if (_p1PreviewCam.targetTexture != _p1PreviewRT)
            {
                _p1PreviewCam.targetTexture = _p1PreviewRT;
            }

            if (_p2PreviewCam == null)
            {
                GameObject cam2Obj = new GameObject("P2_PreviewCam");
                cam2Obj.transform.SetParent(transform, false);
                _p2PreviewCam = cam2Obj.AddComponent<Camera>();
                _p2PreviewCam.orthographic = true;
                _p2PreviewCam.orthographicSize = 1.4f;
                _p2PreviewCam.clearFlags = CameraClearFlags.SolidColor;
                _p2PreviewCam.backgroundColor = new Color(0.1f, 0.04f, 0.06f, 1f);
                _p2PreviewCam.targetTexture = _p2PreviewRT;
                _p2PreviewCam.depth = -20;
            }
            else if (_p2PreviewCam.targetTexture != _p2PreviewRT)
            {
                _p2PreviewCam.targetTexture = _p2PreviewRT;
            }

            if (_p3PreviewCam == null)
            {
                GameObject cam3Obj = new GameObject("P3_PreviewCam");
                cam3Obj.transform.SetParent(transform, false);
                _p3PreviewCam = cam3Obj.AddComponent<Camera>();
                _p3PreviewCam.orthographic = true;
                _p3PreviewCam.orthographicSize = 1.4f;
                _p3PreviewCam.clearFlags = CameraClearFlags.SolidColor;
                _p3PreviewCam.backgroundColor = new Color(0.06f, 0.08f, 0.04f, 1f);
                _p3PreviewCam.targetTexture = _p3PreviewRT;
                _p3PreviewCam.depth = -20;
            }
            else if (_p3PreviewCam.targetTexture != _p3PreviewRT)
            {
                _p3PreviewCam.targetTexture = _p3PreviewRT;
            }

            if (_p1PreviewCam != null && p1 != null)
            {
                Color c1 = FighterCustomization.GetColor(p1ColorIndex);
                _p1PreviewCam.backgroundColor = new Color(c1.r * 0.08f + 0.03f, c1.g * 0.08f + 0.04f, c1.b * 0.08f + 0.06f, 1f);
            }
            if (_p2PreviewCam != null && p2 != null)
            {
                Color c2 = FighterCustomization.GetColor(p2ColorIndex);
                _p2PreviewCam.backgroundColor = new Color(c2.r * 0.08f + 0.06f, c2.g * 0.08f + 0.03f, c2.b * 0.08f + 0.04f, 1f);
            }
        }

        private void InitTextures()
        {
            _whiteTex = MakeTex(2, 2, Color.white);
            _darkTex = MakeTex(2, 2, new Color(0.05f, 0.06f, 0.08f, 0.92f));
            _p1BarTex = MakeTex(2, 2, new Color(0.0f, 0.85f, 1f));
            _p2BarTex = MakeTex(2, 2, new Color(1f, 0.15f, 0.3f));
            _manaBarTex = MakeTex(2, 2, new Color(0.2f, 0.5f, 1f));
            _staminaBarTex = MakeTex(2, 2, new Color(1f, 0.78f, 0.18f));
            _lowStaminaBarTex = MakeTex(2, 2, new Color(1f, 0.32f, 0.14f));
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
            DestroyTex(_staminaBarTex);
            DestroyTex(_lowStaminaBarTex);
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
            DestroyTex(_vnDarkTranslucentTex);
            DestroyTex(_vnNameplateTex);

            if (_p1PreviewRT != null)
            {
                _p1PreviewRT.Release();
                Destroy(_p1PreviewRT);
                _p1PreviewRT = null;
            }
            if (_p2PreviewRT != null)
            {
                _p2PreviewRT.Release();
                Destroy(_p2PreviewRT);
                _p2PreviewRT = null;
            }
            if (_p1PreviewCam != null)
            {
                Destroy(_p1PreviewCam.gameObject);
                _p1PreviewCam = null;
            }
            if (_p2PreviewCam != null)
            {
                Destroy(_p2PreviewCam.gameObject);
                _p2PreviewCam = null;
            }
            if (_p3PreviewRT != null)
            {
                _p3PreviewRT.Release();
                Destroy(_p3PreviewRT);
                _p3PreviewRT = null;
            }
            if (_p3PreviewCam != null)
            {
                Destroy(_p3PreviewCam.gameObject);
                _p3PreviewCam = null;
            }
            CleanupBossRaidPreviewRig();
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
                if (matchState == MatchState.Selection) p1.transform.localScale = Vector3.one;
                Color c1 = FighterCustomization.GetColor(p1ColorIndex);
                p1.ApplyCustomization(c1, p1SelectedSkin, p1ColorIndex);
                p1.ApplyLoadout(p1SelectedWeapon, p1SelectedSkill1, p1SelectedSkill2);
                p1.SetFacing(1);
            }

            if (p2 != null)
            {
                if (matchState == MatchState.Selection) p2.transform.localScale = Vector3.one;
                Color c2 = FighterCustomization.GetColor(p2ColorIndex);
                p2.ApplyCustomization(c2, p2SelectedSkin, p2ColorIndex);
                p2.ApplyLoadout(p2SelectedWeapon, p2SelectedSkill1, p2SelectedSkill2);
                p2.SetFacing(-1);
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

            if (InputHelper.IsKeyDown(KeyCode.F1) && !IsStoryPrologueActive)
            {
                showGuidebook = !showGuidebook;
                ProceduralAudio.Play(SoundType.MenuClick, 0.7f);
            }

            if (InputHelper.IsKeyDown(KeyCode.Escape))
            {
                if (DemoMod.DemoModConfig.ShouldConsumeEscape) return;
                if (showGuidebook)
                {
                    showGuidebook = false;
                    ProceduralAudio.Play(SoundType.MenuClick, 0.7f);
                }
                else if (HasActiveStoryModal && matchState == MatchState.Selection)
                {
                    if (IsStoryPrologueActive)
                    {
                        FinishStoryPrologueCutscene();
                    }
                    else if (_activeStoryModal == StoryModalType.IntroDialogue && _modalStoryStage != null)
                    {
                        ProceduralAudio.Play(SoundType.MenuClick, 0.78f);
                        LaunchStoryStageBattle(_modalStoryStage);
                    }
                    else
                    {
                        CloseStoryModal();
                        ProceduralAudio.Play(SoundType.MenuClick, 0.7f);
                    }
                }
                else if (SteamLobbyManager.Instance != null && SteamLobbyManager.Instance.showLobbyBrowserModal)
                {
                    SteamLobbyManager.Instance.showLobbyBrowserModal = false;
                    ProceduralAudio.Play(SoundType.MenuClick, 0.7f);
                }
                else if (matchState == MatchState.Selection && currentMenuMode != GameMenuMode.MainMenu)
                {
                    if (currentMenuMode == GameMenuMode.BossRaidSetup)
                    {
                        LeaveBossRaidLobbyToMainMenu();
                    }
                    else
                    {
                        currentMenuMode = GameMenuMode.MainMenu;
                    }
                    ProceduralAudio.Play(SoundType.MenuClick, 0.7f);
                }
            }

            if (!showGuidebook)
            {
                UpdateStoryPrologueCutscene(Time.unscaledDeltaTime);
            }

            if (matchState == MatchState.Paused)
            {
                return;
            }

            if (p1 != null) _p1GhostHp = Mathf.MoveTowards(_p1GhostHp, p1.currentHealth, Time.deltaTime * 350f);
            if (p2 != null) _p2GhostHp = Mathf.MoveTowards(_p2GhostHp, p2.currentHealth, Time.deltaTime * 350f);
            UpdateBossImpactFlash(Time.unscaledDeltaTime);

            if (_bannerTimer > 0)
            {
                _bannerTimer -= Time.deltaTime;
                if (_bannerTimer <= 0) _bannerText = "";
            }

            UpdateBossRaidHudRuntime();

            bool isRoundEnding = GameManager.Instance != null && GameManager.Instance.IsRoundEnding;
            if (InputHelper.IsKeyDown(KeyCode.R) && matchState != MatchState.Selection && matchState != MatchState.Paused && !HasActiveStoryModal && !isRoundEnding)
            {
                if (Raid.BossRaidManager.IsRaidActiveGlobal)
                {
                    if (!IsOnlineRaidRoomActive() || ShadowNetworkManager.Instance.CurrentRole == NetworkPlayRole.Host)
                    {
                        RestartBossRaidMatch();
                    }
                }
                else
                {
                    RestartMatch();
                }
            }

            // Tab to toggle Selection menu (or cycle Spectator Camera in Boss Raid)
            if (InputHelper.IsKeyDown(KeyCode.Tab))
            {
                if (HasActiveStoryModal || isRoundEnding)
                {
                    return;
                }
                if (matchState == MatchState.Selection)
                {
                    if (currentMenuMode == GameMenuMode.StoryModeSetup)
                    {
                        if (!HasActiveStoryModal)
                        {
                            StoryStageDef st = StoryDatabase.GetStage(selectedStoryStageNumber);
                            if (st != null && StoryProgressManager.IsStageUnlocked(st.stageNumber))
                            {
                                OpenStoryIntroModal(st);
                            }
                        }
                    }
                    else if (currentMenuMode == GameMenuMode.BossRaidSetup)
                    {
                        TryStartBossRaidFromLobby();
                    }
                    else if (currentMenuMode != GameMenuMode.MainMenu)
                    {
                        StartDuel();
                    }
                    else
                    {
                        currentMenuMode = GameMenuMode.OfflineSetup;
                    }
                }
                else if (Raid.BossRaidManager.IsRaidActiveGlobal)
                {
                    if (matchState == MatchState.Fighting && IsLocalRaidSpectatorOrDowned() && GameManager.Instance != null && GameManager.Instance.gameCamera != null)
                    {
                        GameManager.Instance.gameCamera.CycleRaidSpectatorCamera();
                        ProceduralAudio.Play(SoundType.MenuClick, 0.55f);
                    }
                }
                else if (matchState != MatchState.Paused)
                {
                    ReturnToSelection();
                }
            }
        }

        private void LateUpdate()
        {
            EnsurePreviewCameras();
            bool inSelection = (matchState == MatchState.Selection);
            if (_p1PreviewCam != null)
            {
                _p1PreviewCam.enabled = inSelection;
                if (p1 != null)
                {
                    _p1PreviewCam.transform.position = new Vector3(p1.transform.position.x + 0.15f, p1.transform.position.y + 0.15f, -10f);
                }
            }
            if (_p2PreviewCam != null)
            {
                _p2PreviewCam.enabled = inSelection;
                if (p2 != null)
                {
                    _p2PreviewCam.transform.position = new Vector3(p2.transform.position.x - 0.15f, p2.transform.position.y + 0.15f, -10f);
                }
            }
            UpdateBossRaidPreviewCamera(inSelection);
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
                fontSize = 21,
                fontStyle = FontStyle.BoldAndItalic,
                alignment = TextAnchor.MiddleLeft,
                wordWrap = false,
                clipping = TextClipping.Overflow
            };
            _comboStyle.normal.textColor = new Color(1f, 0.88f, 0.24f);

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

            bool guidebookActive = showGuidebook && matchState != MatchState.Paused && matchState != MatchState.MatchOver;
            bool storyModalActive = HasActiveStoryModal && !guidebookActive;
            bool steamBrowserActive = SteamLobbyManager.Instance != null && SteamLobbyManager.Instance.showLobbyBrowserModal && matchState == MatchState.Selection && !guidebookActive && !storyModalActive;
            bool roleModalActive = (_showCreateSteamRoleModal || _showJoinSteamIdRoleModal) && matchState == MatchState.Selection && !guidebookActive && !storyModalActive;
            bool replacementOfferActive = ShadowNetworkManager.Instance != null && ShadowNetworkManager.Instance.hasPendingReplacementOffer;
            bool blockBackground = guidebookActive || storyModalActive || steamBrowserActive || roleModalActive || replacementOfferActive || DemoMod.DemoModConfig.IsMenuOpen || matchState == MatchState.Paused || matchState == MatchState.MatchOver;

            Event curEvt = Event.current;
            Vector2 savedMouse = curEvt != null ? curEvt.mousePosition : Vector2.zero;
            bool prevGuiEnabled = GUI.enabled;
            bool isPointerEvt = curEvt != null && (curEvt.isMouse || curEvt.isScrollWheel);

            if (blockBackground)
            {
                GUI.enabled = false;
                if (isPointerEvt)
                {
                    curEvt.mousePosition = new Vector2(-99999f, -99999f);
                }
            }

            if (matchState == MatchState.Selection)
            {
                switch (currentMenuMode)
                {
                    case GameMenuMode.MainMenu:
                        DrawMainMenuScreen();
                        break;
                    case GameMenuMode.OnlineSetup:
                        DrawOnlineSetupScreen();
                        break;
                    case GameMenuMode.OfflineSetup:
                        DrawOfflineSetupScreen();
                        break;
                    case GameMenuMode.StoryModeSetup:
                        DrawStoryModeSetupScreen();
                        break;
                    case GameMenuMode.BossRaidSetup:
                        DrawBossRaidSetupScreen();
                        break;
                }
            }
            else
            {
                DrawInGameHUD();
                DrawStoryBossOverlays();

                if (matchState == MatchState.RoundIntro)
                {
                    DrawRoundIntroOverlay();
                }
            }

            if (blockBackground)
            {
                if (curEvt != null && isPointerEvt)
                {
                    curEvt.mousePosition = savedMouse;
                }
                GUI.enabled = prevGuiEnabled;
            }

            if (matchState == MatchState.Paused)
            {
                DrawPauseMenu();
            }
            else if (matchState == MatchState.MatchOver)
            {
                DrawMatchOverScreen();
            }

            if (guidebookActive)
            {
                GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), _pauseBackdropTex);
                DrawGuidebookModal();
                if (curEvt != null && (curEvt.type == EventType.MouseDown || curEvt.type == EventType.ScrollWheel))
                {
                    curEvt.Use();
                }
            }
            else if (storyModalActive)
            {
                GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), _pauseBackdropTex);
                DrawActiveStoryModal();
                if (curEvt != null && (curEvt.type == EventType.MouseDown || curEvt.type == EventType.ScrollWheel))
                {
                    curEvt.Use();
                }
            }
            else if (steamBrowserActive)
            {
                GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), _pauseBackdropTex);
                DrawSteamLobbyBrowserModal();
                if (curEvt != null && (curEvt.type == EventType.MouseDown || curEvt.type == EventType.ScrollWheel))
                {
                    curEvt.Use();
                }
            }
            else if (roleModalActive)
            {
                GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), _pauseBackdropTex);
                if (_showCreateSteamRoleModal) DrawCreateSteamRoleModal();
                else if (_showJoinSteamIdRoleModal) DrawJoinSteamIdRoleModal();
                if (curEvt != null && (curEvt.type == EventType.MouseDown || curEvt.type == EventType.ScrollWheel))
                {
                    curEvt.Use();
                }
            }

            if (replacementOfferActive)
            {
                GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), _pauseBackdropTex);
                DrawReplacementOfferModal();
                if (curEvt != null && (curEvt.type == EventType.MouseDown || curEvt.type == EventType.ScrollWheel))
                {
                    curEvt.Use();
                }
            }

            if (!string.IsNullOrEmpty(_bannerText) && matchState != MatchState.RoundIntro && matchState != MatchState.Paused && matchState != MatchState.MatchOver)
            {
                DrawBanner();
            }
        }

        // --- 1. MAIN MENU SCREEN (INITIAL SCREEN) ---
        private void DrawMainMenuScreen()
        {
            float w = Screen.width;
            float h = Screen.height;

            // Full screen dark backdrop
            GUI.DrawTexture(new Rect(0, 0, w, h), _darkTex);

            // Top-Left Corner: Hướng Dẫn (Guidebook - Cơ chế & Phím điều khiển)
            float cornerBtnY = 16f;
            float cornerBtnH = 46f;
            float leftBtnW = Mathf.Clamp(w * 0.16f, 170f, 220f);
            Rect guideCornerRect = new Rect(18f, cornerBtnY, leftBtnW, cornerBtnH);
            DrawNeonBorder(guideCornerRect, new Color(1f, 0.85f, 0.25f, 0.9f), 2f);
            GUI.backgroundColor = new Color(0.22f, 0.20f, 0.10f, 0.92f);
            GUIStyle cornerBtnStyle = new GUIStyle(_buttonStyle)
            {
                fontSize = 13,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter
            };
            if (GUI.Button(guideCornerRect, new GUIContent("  HƯỚNG DẪN [F1]", CustomGameIcons.GuideLogo), cornerBtnStyle))
            {
                _guidebookTab = 0;
                _guideScrollPos = Vector2.zero;
                showGuidebook = true;
                ProceduralAudio.Play(SoundType.MenuClick, 0.8f);
            }

            // Compact Demo Mod Showcase Button right under Guidebook (zero overlap with Banner or Cards)
            Rect modCornerRect = new Rect(18f, cornerBtnY + cornerBtnH + 6f, leftBtnW, 34f);
            bool anyModOn = DemoMod.DemoModConfig.HasAnyActiveMod;
            DrawNeonBorder(modCornerRect, anyModOn ? new Color(0.95f, 0.52f, 1f, 0.96f) : new Color(0.68f, 0.44f, 0.92f, 0.85f), 1.8f);
            GUI.backgroundColor = anyModOn ? new Color(0.42f, 0.16f, 0.54f, 0.95f) : new Color(0.18f, 0.12f, 0.26f, 0.92f);
            if (GUI.Button(modCornerRect, anyModOn ? "⚙️ MOD DEMO: BẬT [F2]" : "⚙️ MOD DEMO [F2]", new GUIStyle(_buttonStyle) { fontSize = 11, fontStyle = FontStyle.Bold }))
            {
                DemoMod.DemoModConfig.ToggleMenu();
                ProceduralAudio.Play(SoundType.MenuClick, 0.75f);
            }

            // Top-Right Corner: Bộ Sưu Tập Vũ Khí & Chiêu Thức
            float rightBtnW = Mathf.Clamp(w * 0.19f, 195f, 245f);
            Rect collectionCornerRect = new Rect(w - rightBtnW - 18f, cornerBtnY, rightBtnW, cornerBtnH);
            DrawNeonBorder(collectionCornerRect, new Color(0.35f, 0.92f, 1f, 0.9f), 2f);
            GUI.backgroundColor = new Color(0.08f, 0.22f, 0.28f, 0.92f);
            if (GUI.Button(collectionCornerRect, new GUIContent("  VŨ KHÍ & CHIÊU THỨC", CustomGameIcons.KatanaIcon), cornerBtnStyle))
            {
                _guidebookTab = 1;
                _guideScrollPos = Vector2.zero;
                showGuidebook = true;
                ProceduralAudio.Play(SoundType.MenuClick, 0.8f);
            }
            GUI.backgroundColor = Color.white;

            // Title Banner Plate - Centered strictly in the gap between top-left & top-right buttons
            float freeSpaceX = 18f + leftBtnW + 16f;
            float freeSpaceW = (w - rightBtnW - 18f - 16f) - freeSpaceX;
            float bannerW = Mathf.Min(Mathf.Clamp(w * 0.54f, 440f, 740f), freeSpaceW);
            float bannerH = Mathf.Clamp(h * 0.14f, 94f, 114f);
            float bannerX = freeSpaceX + (freeSpaceW - bannerW) * 0.5f;
            float bannerY = Mathf.Max(h * 0.03f, 14f);
            Rect bannerRect = new Rect(bannerX, bannerY, bannerW, bannerH);

            Texture2D bannerTex = CustomGameIcons.TitleBannerTex;
            if (bannerTex != null)
            {
                GUI.DrawTexture(bannerRect, bannerTex, ScaleMode.StretchToFill);
            }
            DrawNeonBorder(bannerRect, new Color(1f, 0.84f, 0.28f, 0.9f), 3f);

            // Game Title Text - Single line, never wraps or clips
            GUIStyle bigTitle = new GUIStyle(_titleStyle)
            {
                fontSize = Mathf.Clamp(Mathf.RoundToInt(bannerW * 0.044f), 22, 38),
                fontStyle = FontStyle.BoldAndItalic,
                alignment = TextAnchor.MiddleCenter,
                wordWrap = false
            };
            bigTitle.normal.textColor = new Color(1f, 0.92f, 0.38f);
            GUI.Label(new Rect(bannerX + 8f, bannerY + 10f, bannerW - 16f, 48f), "SHADOW FIGHT: DUEL OF SPHERES", bigTitle);

            // Subtitle
            GUIStyle subTitle = new GUIStyle(_subStyle)
            {
                fontSize = Mathf.Clamp(Mathf.RoundToInt(bannerH * 0.16f), 13, 18),
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter
            };
            subTitle.normal.textColor = new Color(0.35f, 0.95f, 1f);
            GUI.Label(new Rect(bannerX, bannerY + bannerH - 34f, bannerW, 24f), "ĐẤU TRƯỜNG BÓNG ĐÊM 2D — SO TÀI ĐỐI KHÁNG ĐỈNH CAO", subTitle);

            // 2 Balanced Main Pillar Cards: CHƠI ONLINE (PvP 1v1 + Co-op Boss Raid 4P) | CHƠI OFFLINE (Đấu Tự Do/Bot/Training + Cốt Truyện 21 Màn + Boss Raid Solo 1P)
            float gap = Mathf.Clamp(w * 0.025f, 20f, 36f);
            float cardW = Mathf.Clamp((w - gap * 3f) * 0.45f, 340f, 540f);
            float cardH = Mathf.Clamp(h * 0.62f, 380f, 560f);
            float totalW = 2f * cardW + gap;
            float startX = (w - totalW) * 0.5f;
            float startY = bannerY + bannerH + 20f;

            // CARD 1: CHƠI ONLINE (Hub: PvP 1v1 + Co-op Boss Raid 4P Steam/LAN)
            Rect card1Rect = new Rect(startX, startY, cardW, cardH);
            DrawMenuModeCard(
                card1Rect,
                CustomGameIcons.OnlineLogo,
                "ONLINE",
                "CHƠI ONLINE",
                "ĐẤU PVP 1v1 & CO-OP BOSS RAID 4P (STEAM P2P / LAN)",
                new Color(0.18f, 0.88f, 1f),
                "• ĐẤU PVP 1v1: Kết nối Steam Lobby hoặc mạng LAN/IP trực tiếp, mở sẵn 9 Vũ khí & 11 Chiêu\n" +
                "• CO-OP BOSS RAID (4P): Phòng 4 người Steam/LAN — tối đa 3 đánh chính + Khán giả (0 Bot)\n" +
                "• Đồng bộ 3 màn hình thời gian thực: chọn Skin, Vũ khí, Chiêu thức & chiến Boss 50m\n" +
                "• Có cơ chế Aggro động, thanh máu Boss nhiều tầng Cuồng Nộ & Cứu đồng đội!",
                "[>] VÀO CHƠI ONLINE",
                () =>
                {
                    RestoreStandardFighterDefaults();
                    SanitizePvPLoadouts();
                    if (Arena.ArenaBuilder.Instance != null && FighterCustomization.IsStoryOnlyArena(Arena.ArenaBuilder.Instance.currentArenaType))
                    {
                        Arena.ArenaBuilder.Instance.RebuildArena(activeMatchArena);
                    }
                    ApplyPreviewToFighters(false);
                    currentMenuMode = GameMenuMode.OnlineSetup;
                    ProceduralAudio.Play(SoundType.MenuClick, 0.8f);
                }
            );

            // CARD 2: CHƠI OFFLINE (Hub: Đấu Tự Do/Bot/Training + Cốt Truyện 21 Màn + Boss Raid Solo 1P)
            Rect card2Rect = new Rect(startX + cardW + gap, startY, cardW, cardH);
            DrawMenuModeCard(
                card2Rect,
                CustomGameIcons.OfflineLogo,
                "OFFLINE",
                "CHƠI OFFLINE",
                "ĐẤU TỰ DO / BOT / TRAINING • CỐT TRUYỆN 21 MÀN • BOSS RAID SOLO",
                new Color(1f, 0.56f, 0.22f),
                "• ĐẤU TỰ DO / BOT / LUYỆN TẬP: 2P trên 1 máy, đấu Bot AI hoặc phòng Training\n" +
                "• CỐT TRUYỆN (21 MÀN): Vượt 5 Chương, hạ 5 Boss Elite & đối đầu Vị Vua Hắc Hóa\n" +
                "• BOSS RAID SOLO (1P): Đánh trực tiếp 6 Boss (5 Elite + Boss Cuối) đúng 100% scale gốc\n" +
                "• Mở đủ 9 Vũ khí & 11 Tuyệt kỹ trong Boss Raid Solo trên đấu trường rộng 50m!",
                "[>] VÀO CHƠI OFFLINE",
                () =>
                {
                    RestoreStandardFighterDefaults();
                    SanitizePvPLoadouts();
                    if (Arena.ArenaBuilder.Instance != null && FighterCustomization.IsStoryOnlyArena(Arena.ArenaBuilder.Instance.currentArenaType))
                    {
                        Arena.ArenaBuilder.Instance.RebuildArena(activeMatchArena);
                    }
                    ApplyPreviewToFighters(false);
                    currentMenuMode = GameMenuMode.OfflineSetup;
                    ProceduralAudio.Play(SoundType.MenuClick, 0.8f);
                }
            );

            // Footer
            float footerY = h - 38f;
            GUIStyle tipStyle = new GUIStyle(_subStyle) { fontSize = 13, normal = { textColor = new Color(0.65f, 0.78f, 0.9f) } };
            GUI.Label(new Rect(0, footerY, w, 24f), "[F1] Sổ tay Hướng dẫn  |  [F2] Mod Demo Showcase  |  [Tab] Vào Nhanh  |  [ESC] Tạm dừng / Quay lại", tipStyle);
        }

        private void DrawMenuModeCard(Rect rect, Texture2D iconTex, string badgeText, string title, string subTitle, Color accentColor, string description, string buttonText, Action onClick)
        {
            GUI.DrawTexture(rect, _p1PanelBgTex);
            DrawNeonBorder(rect, accentColor, 2.5f);

            float pad = 18f;
            float innerW = rect.width - pad * 2f;
            float curY = rect.y + 18f;

            // Custom Procedural Logo / Icon
            if (iconTex != null)
            {
                float iconSize = Mathf.Clamp(rect.height * 0.16f, 64f, 80f);
                Rect iconRect = new Rect(rect.x + (rect.width - iconSize) * 0.5f, curY, iconSize, iconSize);
                GUI.DrawTexture(iconRect, iconTex, ScaleMode.ScaleToFit);
                curY += iconSize + 12f;
            }
            else
            {
                curY += 20f;
            }

            // Title
            GUIStyle tStyle = new GUIStyle(EditorBoldLabel())
            {
                fontSize = Mathf.Clamp(Mathf.RoundToInt(rect.height * 0.048f), 20, 26),
                alignment = TextAnchor.MiddleCenter,
                fontStyle = FontStyle.BoldAndItalic,
                normal = { textColor = accentColor }
            };
            GUI.Label(new Rect(rect.x, curY, rect.width, 32f), title, tStyle);
            curY += 32f;

            // Subtitle
            GUIStyle subStyle = new GUIStyle(_subStyle)
            {
                fontSize = Mathf.Clamp(Mathf.RoundToInt(rect.height * 0.026f), 12, 14),
                fontStyle = FontStyle.Bold,
                normal = { textColor = new Color(0.88f, 0.92f, 0.96f) }
            };
            GUI.Label(new Rect(rect.x, curY, rect.width, 22f), subTitle, subStyle);
            curY += 26f;

            // Separator line
            GUI.color = new Color(accentColor.r, accentColor.g, accentColor.b, 0.65f);
            GUI.DrawTexture(new Rect(rect.x + 24f, curY, rect.width - 48f, 2f), _whiteTex);
            GUI.color = Color.white;
            curY += 16f;

            // Description text
            GUIStyle descStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = Mathf.Clamp(Mathf.RoundToInt(rect.height * 0.026f), 12, 14),
                wordWrap = true,
                normal = { textColor = new Color(0.9f, 0.94f, 0.98f) }
            };
            float btnH = Mathf.Clamp(rect.height * 0.11f, 48f, 58f);
            float descH = rect.height - (curY - rect.y) - btnH - 24f;
            GUI.Label(new Rect(rect.x + pad, curY, innerW, descH), description, descStyle);

            // Big Action Button at bottom of card
            Rect btnRect = new Rect(rect.x + pad, rect.y + rect.height - btnH - 16f, innerW, btnH);
            GUI.backgroundColor = accentColor;
            GUIStyle btnStyle = new GUIStyle(_buttonStyle)
            {
                fontSize = Mathf.Clamp(Mathf.RoundToInt(btnH * 0.35f), 15, 18),
                fontStyle = FontStyle.Bold
            };
            if (GUI.Button(btnRect, new GUIContent("  " + buttonText, iconTex), btnStyle))
            {
                onClick?.Invoke();
            }
            GUI.backgroundColor = Color.white;
        }

        // --- 2. ONLINE SETUP SCREEN ---
        private void DrawOnlineHubHeader(bool isRaidTab)
        {
            float w = Screen.width;
            float headerY = 6f;
            float backBtnW = Mathf.Clamp(w * 0.11f, 128f, 150f);

            GUI.backgroundColor = new Color(0.3f, 0.35f, 0.45f);
            if (GUI.Button(new Rect(14f, headerY + 4f, backBtnW, 34f), new GUIContent("  MENU CHÍNH", CustomGameIcons.BackIcon), new GUIStyle(_buttonStyle) { fontSize = 12, fontStyle = FontStyle.Bold }))
            {
                ProceduralAudio.Play(SoundType.MenuClick, 0.7f);
                if (isRaidTab)
                {
                    LeaveBossRaidLobbyToMainMenu();
                }
                else
                {
                    currentMenuMode = GameMenuMode.MainMenu;
                }
            }
            GUI.backgroundColor = Color.white;

            // Center 2-Tab Switcher inside Online Mode: PvP 1v1 | Co-op Boss Raid 4P
            float tabGap = 10f;
            float maxSpan = w - (backBtnW + 26f) * 2f;
            float tabW = Mathf.Clamp(Mathf.Min(w * 0.28f, (maxSpan - tabGap) * 0.5f), 220f, 360f);
            float totalTabsW = tabW * 2f + tabGap;
            float tabStartX = Mathf.Max(backBtnW + 24f, (w - totalTabsW) * 0.5f);

            // Tab 1: Online PvP 1v1
            Rect pvpTabRect = new Rect(tabStartX, headerY + 3f, tabW, 36f);
            GUI.backgroundColor = !isRaidTab ? new Color(0.16f, 0.76f, 0.96f) : new Color(0.16f, 0.19f, 0.26f);
            GUIStyle tabStyle1 = new GUIStyle(_buttonStyle)
            {
                fontSize = w < 1360f ? 12 : 13,
                fontStyle = !isRaidTab ? FontStyle.Bold : FontStyle.Normal
            };
            if (GUI.Button(pvpTabRect, new GUIContent("  ĐẤU PVP 1v1 (STEAM / LAN)", CustomGameIcons.OnlineLogo), tabStyle1))
            {
                if (isRaidTab)
                {
                    ProceduralAudio.Play(SoundType.MenuClick, 0.75f);
                    var net = ShadowNetworkManager.Instance;
                    if (net != null && net.isBossRaidNetworkSession && net.IsNetworkActive)
                    {
                        net.StopMatch(leaveSteamLobby: true);
                    }
                    if (_raidPreviewDummy3 != null) _raidPreviewDummy3.gameObject.SetActive(false);
                    RestoreStandardFighterDefaults();
                    SanitizePvPLoadouts();
                    if (Arena.ArenaBuilder.Instance != null && FighterCustomization.IsStoryOnlyArena(Arena.ArenaBuilder.Instance.currentArenaType))
                    {
                        Arena.ArenaBuilder.Instance.RebuildArena(activeMatchArena);
                    }
                    ApplyPreviewToFighters(false);
                    currentMenuMode = GameMenuMode.OnlineSetup;
                }
            }
            if (!isRaidTab) DrawNeonBorder(pvpTabRect, new Color(0.32f, 0.92f, 1f), 2f);

            // Tab 2: Online Co-op Boss Raid 4P (Steam / LAN)
            Rect raidTabRect = new Rect(tabStartX + tabW + tabGap, headerY + 3f, tabW, 36f);
            GUI.backgroundColor = isRaidTab ? new Color(0.95f, 0.34f, 0.24f) : new Color(0.16f, 0.19f, 0.26f);
            GUIStyle tabStyle2 = new GUIStyle(_buttonStyle)
            {
                fontSize = w < 1360f ? 12 : 13,
                fontStyle = isRaidTab ? FontStyle.Bold : FontStyle.Normal
            };
            if (GUI.Button(raidTabRect, new GUIContent("  CO-OP BOSS RAID 4P (STEAM / LAN)", CustomGameIcons.FightIcon), tabStyle2))
            {
                if (!isRaidTab)
                {
                    ProceduralAudio.Play(SoundType.MenuClick, 0.8f);
                    var net = ShadowNetworkManager.Instance;
                    if (net != null && !net.isBossRaidNetworkSession && net.IsNetworkActive)
                    {
                        net.StopMatch(leaveSteamLobby: true);
                    }
                    EnterBossRaidLobbyScreen(fromOnlineHub: true);
                }
            }
            if (isRaidTab) DrawNeonBorder(raidTabRect, new Color(1f, 0.56f, 0.34f), 2f);
            GUI.backgroundColor = Color.white;
        }

        private void DrawOnlineSetupScreen()
        {
            SanitizePvPLoadouts();
            float w = Screen.width;
            float h = Screen.height;

            // Background
            GUI.DrawTexture(new Rect(0, 0, w, h), _darkTex);

            // Unified Online Hub Header (2 Tabs: PvP 1v1 | Co-op Boss Raid 4P Steam/LAN)
            DrawOnlineHubHeader(isRaidTab: false);

            // Network Bar (Steam P2P + LAN/IP)
            float netBarW = w * 0.98f;
            DrawMirrorNetworkBar(new Rect((w - netBarW) * 0.5f, 48f, netBarW, 74f));

            // Two Columns: Left = Player Setup, Right = Character Preview Showcase
            float gap = 12f;
            float panelWidth = (w - gap * 3f) * 0.5f;
            float topY = 128f;
            float panelHeight = h - topY - 64f;
            float leftX = gap;
            float rightX = gap * 2f + panelWidth;

            int localId = LocalOnlinePlayerId;

            // LEFT: Player Setup (only for self)
            DrawPlayerSelectionPanel(new Rect(leftX, topY, panelWidth, panelHeight), localId, isOnlineMode: true);

            // RIGHT: Live Character Preview Showcase
            DrawOnlineCharacterShowcase(new Rect(rightX, topY, panelWidth, panelHeight), localId);

            // Bottom Action Bar
            float bottomY = h - 54f;
            float backBottomW = 180f;
            float guideBtnW = 260f;
            float startBtnW = 380f;
            float totalBottomW = backBottomW + 12f + guideBtnW + 12f + startBtnW;
            float startX = (w - totalBottomW) * 0.5f;

            GUI.backgroundColor = new Color(0.28f, 0.32f, 0.42f);
            if (GUI.Button(new Rect(startX, bottomY, backBottomW, 46f), new GUIContent("  MENU CHÍNH", CustomGameIcons.BackIcon), new GUIStyle(_buttonStyle) { fontSize = 14 }))
            {
                ProceduralAudio.Play(SoundType.MenuClick, 0.7f);
                currentMenuMode = GameMenuMode.MainMenu;
            }

            GUI.backgroundColor = showGuidebook ? new Color(1f, 0.82f, 0.2f) : new Color(0.22f, 0.62f, 0.95f);
            if (GUI.Button(new Rect(startX + backBottomW + 12f, bottomY, guideBtnW, 46f), new GUIContent("  SỔ TAY [F1]", CustomGameIcons.GuideLogo), new GUIStyle(_buttonStyle) { fontSize = 15 }))
            {
                ProceduralAudio.Play(SoundType.MenuClick, 0.8f);
                showGuidebook = !showGuidebook;
            }

            Rect startRect = new Rect(startX + backBottomW + 12f + guideBtnW + 12f, bottomY, startBtnW, 46f);
            GUI.backgroundColor = new Color(0.12f, 0.88f, 0.38f);
            if (GUI.Button(startRect, new GUIContent("  SẴN SÀNG - VÀO TRẬN (FIGHT!)", CustomGameIcons.FightIcon), new GUIStyle(_buttonStyle) { fontSize = 16, fontStyle = FontStyle.BoldAndItalic }))
            {
                ProceduralAudio.Play(SoundType.MenuClick, 0.8f);
                showGuidebook = false;
                StartDuel();
            }
            GUI.backgroundColor = Color.white;
        }

        // --- 3. ONLINE CHARACTER SHOWCASE (RIGHT COLUMN) ---
        private void DrawOnlineCharacterShowcase(Rect rect, int playerNum)
        {
            GUI.DrawTexture(rect, _p1PanelBgTex);

            Color pColor = FighterCustomization.GetColor(playerNum == 1 ? p1ColorIndex : p2ColorIndex);
            SkinType curSkin = playerNum == 1 ? p1SelectedSkin : p2SelectedSkin;
            WeaponType curW = playerNum == 1 ? p1SelectedWeapon : p2SelectedWeapon;
            SkillId curS1 = playerNum == 1 ? p1SelectedSkill1 : p2SelectedSkill1;
            SkillId curS2 = playerNum == 1 ? p1SelectedSkill2 : p2SelectedSkill2;
            ArenaType curMap = playerNum == 1 ? p1SelectedArena : p2SelectedArena;

            // Glowing border with player theme color
            DrawNeonBorder(rect, pColor, 3f);

            float curY = rect.y + 12f;

            GUIStyle showcaseTitle = new GUIStyle(_titleStyle) { fontSize = 19, fontStyle = FontStyle.BoldAndItalic, normal = { textColor = pColor } };
            GUI.Label(new Rect(rect.x, curY, rect.width, 26f), "XEM TRƯỚC NHÂN VẬT ĐIỀU KHIỂN", showcaseTitle);
            curY += 26f;

            GUIStyle sub = new GUIStyle(_subStyle) { fontSize = 12, normal = { textColor = new Color(0.76f, 0.84f, 0.94f) } };
            GUI.Label(new Rect(rect.x, curY, rect.width, 18f), "Hiển thị trực quan ngoại trang, vũ khí, màu sắc và tuyệt kỹ của bạn", sub);
            curY += 22f;

            float previewSize = Mathf.Clamp(rect.height * 0.38f, 180f, 240f);
            Rect previewRect = new Rect(rect.x + (rect.width - previewSize) * 0.5f, curY, previewSize, previewSize);

            GUI.DrawTexture(new Rect(previewRect.x - 3f, previewRect.y - 3f, previewSize + 6f, previewSize + 6f), _darkTex);

            RenderTexture rt = (playerNum == 1) ? _p1PreviewRT : _p2PreviewRT;
            if (rt != null && rt.IsCreated())
            {
                GUI.DrawTexture(previewRect, rt, ScaleMode.ScaleToFit);
            }
            else
            {
                GUI.DrawTexture(previewRect, _whiteTex);
            }
            DrawNeonBorder(previewRect, pColor, 1.5f);
            curY += previewSize + 14f;

            float infoW = rect.width - 28f;
            float infoX = rect.x + 14f;

            string skinName = FighterCustomization.SkinNames[(int)curSkin % FighterCustomization.SkinNames.Length];
            string colorName = FighterCustomization.ColorNames[(playerNum == 1 ? p1ColorIndex : p2ColorIndex) % FighterCustomization.ColorNames.Length];
            DrawInfoTag(new Rect(infoX, curY, (infoW - 8f) * 0.5f, 32f), "Ngoại trang", skinName, pColor);
            DrawInfoTag(new Rect(infoX + (infoW - 8f) * 0.5f + 8f, curY, (infoW - 8f) * 0.5f, 32f), "Màu sắc", colorName, pColor);
            curY += 36f;

            WeaponData wd = WeaponData.GetDefault(curW);
            DrawInfoTag(new Rect(infoX, curY, infoW, 32f), "Vũ khí", $"{wd.vietnameseTitle} ({GetWeaponShortName(curW)})", new Color(1f, 0.88f, 0.42f));
            curY += 36f;

            SkillData s1d = SkillData.GetDefault(curS1);
            SkillData s2d = SkillData.GetDefault(curS2);
            DrawInfoTag(new Rect(infoX, curY, (infoW - 8f) * 0.5f, 32f), "Chiêu 1", s1d.vietnameseTitle, new Color(0.35f, 0.94f, 1f));
            DrawInfoTag(new Rect(infoX + (infoW - 8f) * 0.5f + 8f, curY, (infoW - 8f) * 0.5f, 32f), "Chiêu 2", s2d.vietnameseTitle, new Color(0.35f, 0.94f, 1f));
            curY += 36f;

            string mapName = FighterCustomization.ArenaTitles[(int)curMap % FighterCustomization.ArenaTitles.Length];
            DrawInfoTag(new Rect(infoX, curY, infoW, 30f), "Đấu trường", mapName, new Color(0.52f, 0.96f, 0.62f));
            curY += 34f;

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

            Rect netBoxRect = new Rect(infoX, curY, infoW, 34f);
            GUI.DrawTexture(netBoxRect, _netBarBgTex);
            DrawNeonBorder(netBoxRect, new Color(netStatusCol.r, netStatusCol.g, netStatusCol.b, 0.72f), 1.2f);
            GUIStyle netStatusStyle = new GUIStyle(EditorBoldLabel()) { fontSize = 11, alignment = TextAnchor.MiddleCenter, normal = { textColor = netStatusCol } };
            GUI.Label(netBoxRect, $"TRẠNG THÁI: {netStatus}", netStatusStyle);
        }

        // --- 4. OFFLINE SETUP SCREEN (NO MIRROR BAR, PREVIEW UNDER SETUP) ---
        private void DrawOfflineSetupScreen()
        {
            SanitizePvPLoadouts();
            float w = Screen.width;
            float h = Screen.height;

            // Background
            GUI.DrawTexture(new Rect(0, 0, w, h), _darkTex);

            // Unified Offline Hub Header (Switch between Free Battle/Bot/Training & Story Mode 21 Stages)
            DrawOfflineHubHeader(isStoryTab: false);

            string liveVoteStatus = (p1SelectedArena == p2SelectedArena)
                ? $"Đấu trường đồng thuận: {FighterCustomization.GetArenaTitle(p1SelectedArena)}"
                : $"Bỏ phiếu bản đồ: P1 ({FighterCustomization.GetArenaShortName(p1SelectedArena)})  vs  P2 ({FighterCustomization.GetArenaShortName(p2SelectedArena)})  •  Ngẫu nhiên 50/50";
            GUIStyle voteHeaderStyle = new GUIStyle(_subStyle) { fontSize = 12, fontStyle = FontStyle.Bold, normal = { textColor = new Color(0.56f, 0.90f, 1f) } };
            GUI.Label(new Rect(0, 44f, w, 20f), liveVoteStatus, voteHeaderStyle);

            // NOTE: In offline mode, NO Mirror Network Bar is rendered!
            float gap = 12f;
            float panelWidth = (w - gap * 3f) * 0.5f;
            float topY = 66f;
            float panelHeight = h - topY - 64f;
            float p1X = gap;
            float p2X = gap * 2f + panelWidth;

            // Player 1 Card (with character preview box inside at the bottom)
            DrawPlayerSelectionPanel(new Rect(p1X, topY, panelWidth, panelHeight), 1, isOnlineMode: false);

            // Player 2 Card (with character preview box inside at the bottom)
            DrawPlayerSelectionPanel(new Rect(p2X, topY, panelWidth, panelHeight), 2, isOnlineMode: false);

            float bottomY = h - 54f;
            float btnGap = 10f;
            float backBottomW = Mathf.Min(155f, w * 0.14f);
            float guideBtnW = Mathf.Min(195f, w * 0.18f);
            float trainBtnW = Mathf.Min(215f, w * 0.21f);
            float startBtnW = Mathf.Min(340f, w * 0.34f);
            float totalBottomW = backBottomW + guideBtnW + trainBtnW + startBtnW + btnGap * 3f;
            float startX = (w - totalBottomW) * 0.5f;

            GUI.backgroundColor = new Color(0.28f, 0.32f, 0.42f);
            if (GUI.Button(new Rect(startX, bottomY, backBottomW, 46f), new GUIContent("  MENU CHÍNH", CustomGameIcons.BackIcon), new GUIStyle(_buttonStyle) { fontSize = 13 }))
            {
                ProceduralAudio.Play(SoundType.MenuClick, 0.7f);
                currentMenuMode = GameMenuMode.MainMenu;
            }

            float guideX = startX + backBottomW + btnGap;
            GUI.backgroundColor = showGuidebook ? new Color(1f, 0.82f, 0.2f) : new Color(0.22f, 0.62f, 0.95f);
            if (GUI.Button(new Rect(guideX, bottomY, guideBtnW, 46f), new GUIContent("  SỔ TAY [F1]", CustomGameIcons.GuideLogo), new GUIStyle(_buttonStyle) { fontSize = 14 }))
            {
                ProceduralAudio.Play(SoundType.MenuClick, 0.8f);
                showGuidebook = !showGuidebook;
            }

            float trainX = guideX + guideBtnW + btnGap;
            GUI.backgroundColor = new Color(0.75f, 0.35f, 0.95f);
            if (GUI.Button(new Rect(trainX, bottomY, trainBtnW, 46f), "🥊 LUYỆN TẬP (TRAINING)", new GUIStyle(_buttonStyle) { fontSize = 13, fontStyle = FontStyle.Bold }))
            {
                ProceduralAudio.Play(SoundType.MenuClick, 0.85f);
                showGuidebook = false;
                StartTrainingMode();
            }

            float fightX = trainX + trainBtnW + btnGap;
            Rect startRect = new Rect(fightX, bottomY, startBtnW, 46f);
            GUI.backgroundColor = new Color(0.12f, 0.88f, 0.38f);
            if (GUI.Button(startRect, new GUIContent("  BẮT ĐẦU TRẬN ĐẤU (FIGHT!)", CustomGameIcons.FightIcon), new GUIStyle(_buttonStyle) { fontSize = 15, fontStyle = FontStyle.BoldAndItalic }))
            {
                ProceduralAudio.Play(SoundType.MenuClick, 0.8f);
                showGuidebook = false;
                isTrainingMode = false;
                StartDuel();
            }
            GUI.backgroundColor = Color.white;
        }

        // --- 5. CHARACTER PREVIEW BOX INSIDE OFFLINE PANEL ---
        private void DrawCharacterPreviewCardInPanel(int playerNum, float contentWidth)
        {
            float cardH = 145f;
            Rect cardRect = GUILayoutUtility.GetRect(contentWidth, cardH);
            GUI.DrawTexture(cardRect, _darkTex);

            Color pColor = FighterCustomization.GetColor(playerNum == 1 ? p1ColorIndex : p2ColorIndex);
            SkinType curSkin = playerNum == 1 ? p1SelectedSkin : p2SelectedSkin;
            WeaponType curW = playerNum == 1 ? p1SelectedWeapon : p2SelectedWeapon;
            SkillId curS1 = playerNum == 1 ? p1SelectedSkill1 : p2SelectedSkill1;
            SkillId curS2 = playerNum == 1 ? p1SelectedSkill2 : p2SelectedSkill2;

            // Glowing border with player theme color
            DrawNeonBorder(cardRect, pColor, 2f);

            // Left preview viewport: 125x125
            float previewPadding = 10f;
            float previewSize = cardH - previewPadding * 2f;
            Rect previewRect = new Rect(cardRect.x + previewPadding, cardRect.y + previewPadding, previewSize, previewSize);

            // Subtle dark background for preview box
            GUI.DrawTexture(previewRect, _lolHudBgTex);

            RenderTexture rt = (playerNum == 1) ? _p1PreviewRT : _p2PreviewRT;
            if (rt != null && rt.IsCreated())
            {
                GUI.DrawTexture(previewRect, rt, ScaleMode.ScaleToFit);
            }
            else
            {
                GUI.DrawTexture(previewRect, _whiteTex);
            }
            DrawNeonBorder(previewRect, new Color(pColor.r, pColor.g, pColor.b, 0.6f), 1.5f);

            // Right details area
            float textX = previewRect.xMax + 12f;
            float textW = cardRect.xMax - textX - 8f;
            float curY = cardRect.y + 10f;

            GUIStyle previewHeader = new GUIStyle(EditorBoldLabel()) { fontSize = 13, normal = { textColor = pColor } };
            GUI.Label(new Rect(textX, curY, textW, 20f), $"Nhân vật P{playerNum}  •  {FighterCustomization.SkinNames[(int)curSkin % FighterCustomization.SkinNames.Length]}", previewHeader);
            curY += 22f;

            GUIStyle itemStyle = new GUIStyle(GUI.skin.label) { fontSize = 12, normal = { textColor = new Color(0.90f, 0.93f, 0.98f) } };
            GUI.Label(new Rect(textX, curY, textW, 18f), $"Màu sắc: {FighterCustomization.ColorNames[(playerNum == 1 ? p1ColorIndex : p2ColorIndex) % FighterCustomization.ColorNames.Length]}", itemStyle);
            curY += 19f;

            WeaponData wd = WeaponData.GetDefault(curW);
            GUI.Label(new Rect(textX, curY, textW, 18f), $"Vũ khí: {wd.vietnameseTitle}", itemStyle);
            curY += 19f;

            GUI.Label(new Rect(textX, curY, textW, 18f), $"Tuyệt kỹ: {GetSkillShortName(curS1)}  +  {GetSkillShortName(curS2)}", itemStyle);
            curY += 20f;

            GUIStyle hintStyle = new GUIStyle(GUI.skin.label) { fontSize = 11, fontStyle = FontStyle.Italic, normal = { textColor = new Color(0.62f, 0.80f, 0.95f, 0.85f) } };
            GUI.Label(new Rect(textX, curY, textW, 18f), "Mô hình trực tiếp hiển thị ngoại trang, vũ khí và màu sắc", hintStyle);
        }

        private void DrawInfoTag(Rect rect, string tag, string value, Color accent)
        {
            GUI.DrawTexture(rect, _darkTex);
            DrawNeonBorder(rect, new Color(accent.r, accent.g, accent.b, 0.45f), 1f);

            float tagW = Mathf.Min(rect.width * 0.38f, 130f);
            GUIStyle tagStyle = new GUIStyle(EditorBoldLabel()) { fontSize = 11, alignment = TextAnchor.MiddleLeft, normal = { textColor = new Color(0.7f, 0.75f, 0.85f) } };
            GUI.Label(new Rect(rect.x + 8f, rect.y, tagW, rect.height), tag, tagStyle);

            GUIStyle valStyle = new GUIStyle(EditorBoldLabel()) { fontSize = 12, alignment = TextAnchor.MiddleLeft, normal = { textColor = accent } };
            GUI.Label(new Rect(rect.x + tagW + 10f, rect.y, rect.width - tagW - 14f, rect.height), value, valStyle);
        }

        private void DrawNeonBorder(Rect rect, Color color, float thickness = 2f)
        {
            GUI.color = color;
            GUI.DrawTexture(new Rect(rect.x, rect.y, rect.width, thickness), _whiteTex);
            GUI.DrawTexture(new Rect(rect.x, rect.y + rect.height - thickness, rect.width, thickness), _whiteTex);
            GUI.DrawTexture(new Rect(rect.x, rect.y, thickness, rect.height), _whiteTex);
            GUI.DrawTexture(new Rect(rect.x + rect.width - thickness, rect.y, thickness, rect.height), _whiteTex);
            GUI.color = Color.white;
        }

        private void DrawMirrorNetworkBar(Rect rect)
        {
            GUI.DrawTexture(rect, _netBarBgTex);
            DrawNeonBorder(rect, new Color(0.22f, 0.78f, 1f, 0.45f), 1.5f);

            var net = ShadowNetworkManager.Instance;
            if (net == null) return;

            var lobby = SteamLobbyManager.Instance;
            bool steamReady = lobby != null && lobby.IsSteamInitialized;
            bool isSteamMode = net.CurrentTransportMode == NetworkTransportMode.Steam;
            string myLocalIp = ShadowNetworkManager.GetLocalIPv4();

            GUILayout.BeginArea(new Rect(rect.x + 10, rect.y + 4, rect.width - 20, rect.height - 8));

            // --- ROW 1: TRANSPORT MODE SWITCHER & STEAM IDENTITY ---
            GUILayout.BeginHorizontal();
            GUI.color = new Color(0.78f, 0.9f, 1f);
            GUILayout.Label("CHẾ ĐỘ MẠNG:", EditorBoldLabel(), GUILayout.Width(108));
            GUI.color = Color.white;

            GUI.enabled = !net.IsNetworkActive;
            GUI.backgroundColor = isSteamMode ? new Color(0.16f, 0.78f, 0.45f) : new Color(0.24f, 0.28f, 0.36f);
            if (GUILayout.Button("  STEAM P2P (FIZZY)", GUILayout.Height(24), GUILayout.Width(165)))
            {
                ProceduralAudio.Play(SoundType.MenuClick, 0.8f);
                net.SetTransportMode(NetworkTransportMode.Steam);
            }

            GUI.backgroundColor = !isSteamMode ? new Color(0.18f, 0.68f, 0.95f) : new Color(0.24f, 0.28f, 0.36f);
            if (GUILayout.Button("  LAN / IP (KCP)", GUILayout.Height(24), GUILayout.Width(135)))
            {
                ProceduralAudio.Play(SoundType.MenuClick, 0.8f);
                net.SetTransportMode(NetworkTransportMode.LanIP);
            }
            GUI.enabled = true;
            GUI.backgroundColor = Color.white;

            GUILayout.Space(12);
            if (steamReady)
            {
                GUI.color = new Color(0.45f, 1f, 0.65f);
                GUILayout.Label($"STEAM ONLINE: {lobby.LocalSteamName}  |  SteamID64: {lobby.LocalSteamId64}", EditorBoldLabel(), GUILayout.ExpandWidth(true));
                GUI.color = Color.white;

                GUI.backgroundColor = new Color(0.22f, 0.56f, 0.88f);
                if (GUILayout.Button(new GUIContent("  SAO CHÉP STEAM ID", CustomGameIcons.CopyIcon), GUILayout.Height(24), GUILayout.Width(165)))
                {
                    GUIUtility.systemCopyBuffer = lobby.LocalSteamId64;
                    ShowBanner($"ĐÃ SAO CHÉP STEAM ID64: {lobby.LocalSteamId64}", 3.5f);
                }
                GUI.backgroundColor = Color.white;
            }
            else
            {
                GUI.color = new Color(1f, 0.68f, 0.28f);
                string errDetail = string.IsNullOrEmpty(SteamManager.LastInitError)
                    ? "Hãy bật Steam rồi bấm Thử Kết Nối (hoặc dùng LAN / IP)"
                    : SteamManager.LastInitError;
                GUILayout.Label($"STEAM CHƯA KẾT NỐI: {errDetail}", EditorBoldLabel(), GUILayout.ExpandWidth(true));
                GUI.color = Color.white;

                GUI.backgroundColor = new Color(0.22f, 0.72f, 0.45f);
                if (GUILayout.Button("  THỬ KẾT NỐI STEAM", GUILayout.Height(24), GUILayout.Width(175)))
                {
                    ProceduralAudio.Play(SoundType.MenuClick, 0.8f);
                    if (lobby != null)
                    {
                        lobby.RetrySteamConnection();
                    }
                    else
                    {
                        SteamManager.RetryInit();
                    }
                }
                GUI.backgroundColor = Color.white;
            }
            GUILayout.EndHorizontal();

            GUILayout.Space(4);

            // --- ROW 2: CONNECTION ACTIONS ---
            GUILayout.BeginHorizontal();

            if (!net.IsNetworkActive)
            {
                if (isSteamMode)
                {
                    GUI.color = new Color(0.45f, 1f, 0.72f);
                    GUILayout.Label("[STEAM]", EditorBoldLabel(), GUILayout.Width(64));
                    GUI.color = Color.white;

                    // Create Steam Lobby + choose Player or Spectator
                    GUI.backgroundColor = new Color(0.18f, 0.82f, 0.45f);
                    string createLabel = (lobby != null && lobby.IsCreatingLobby) ? "  ĐANG TẠO PHÒNG..." : "  TẠO PHÒNG STEAM";
                    if (GUILayout.Button(new GUIContent(createLabel, CustomGameIcons.ServerIcon), GUILayout.Height(30), GUILayout.Width(175)))
                    {
                        ProceduralAudio.Play(SoundType.MenuClick, 0.8f);
                        _showCreateSteamRoleModal = true;
                    }

                    // Open Steam Lobby Browser
                    GUI.backgroundColor = new Color(0.22f, 0.72f, 0.96f);
                    if (GUILayout.Button(new GUIContent("  TÌM PHÒNG STEAM", CustomGameIcons.JoinIcon), GUILayout.Height(30), GUILayout.Width(165)))
                    {
                        ProceduralAudio.Play(SoundType.MenuClick, 0.8f);
                        if (lobby != null)
                        {
                            lobby.showLobbyBrowserModal = true;
                            lobby.RefreshLobbyList();
                        }
                    }

                    GUILayout.Space(10);
                    GUILayout.Label("SteamID64:", EditorBoldLabel(), GUILayout.Width(80));
                    steamIdInput = GUILayout.TextField(steamIdInput, GUILayout.Width(160), GUILayout.Height(28));

                    // Paste SteamID button
                    GUI.backgroundColor = new Color(0.6f, 0.65f, 0.75f);
                    if (GUILayout.Button(new GUIContent("  DÁN", CustomGameIcons.PasteIcon), GUILayout.Height(30), GUILayout.Width(72)))
                    {
                        string clip = GUIUtility.systemCopyBuffer;
                        if (!string.IsNullOrWhiteSpace(clip)) steamIdInput = clip.Trim();
                    }

                    // Direct Join by SteamID64
                    GUI.backgroundColor = new Color(1f, 0.35f, 0.45f);
                    if (GUILayout.Button(new GUIContent("  VÀO BẰNG ID", CustomGameIcons.JoinIcon), GUILayout.Height(30), GUILayout.Width(140)))
                    {
                        ProceduralAudio.Play(SoundType.MenuClick, 0.8f);
                        if (string.IsNullOrWhiteSpace(steamIdInput))
                        {
                            net.JoinSteamMatch(steamIdInput);
                        }
                        else
                        {
                            _showJoinSteamIdRoleModal = true;
                        }
                    }

                    GUI.backgroundColor = Color.white;
                }
                else
                {
                    GUI.color = new Color(0.85f, 0.9f, 1f);
                    GUILayout.Label("[LAN]", EditorBoldLabel(), GUILayout.Width(54));
                    GUI.color = Color.white;

                    // Host button
                    GUI.backgroundColor = new Color(0.2f, 0.82f, 0.95f);
                    if (GUILayout.Button(new GUIContent("  TẠO PHÒNG (P1)", CustomGameIcons.ServerIcon), GUILayout.Height(30), GUILayout.Width(170)))
                    {
                        ProceduralAudio.Play(SoundType.MenuClick, 0.8f);
                        net.StartHostMatch();
                    }

                    // Dedicated Server button
                    GUI.backgroundColor = new Color(0.95f, 0.75f, 0.2f);
                    if (GUILayout.Button(new GUIContent("  SERVER RIÊNG", CustomGameIcons.ServerIcon), GUILayout.Height(30), GUILayout.Width(135)))
                    {
                        ProceduralAudio.Play(SoundType.MenuClick, 0.8f);
                        net.StartDedicatedServer();
                    }

                    GUILayout.Space(8);
                    GUILayout.Label("IP:", EditorBoldLabel(), GUILayout.Width(24));
                    serverIpInput = GUILayout.TextField(serverIpInput, GUILayout.Width(115), GUILayout.Height(28));

                    // Paste IP button
                    GUI.backgroundColor = new Color(0.6f, 0.65f, 0.75f);
                    if (GUILayout.Button(new GUIContent("  DÁN", CustomGameIcons.PasteIcon), GUILayout.Height(30), GUILayout.Width(75)))
                    {
                        string clip = GUIUtility.systemCopyBuffer;
                        if (!string.IsNullOrWhiteSpace(clip)) serverIpInput = clip.Trim();
                    }

                    // Join button
                    GUI.backgroundColor = new Color(1f, 0.35f, 0.45f);
                    if (GUILayout.Button(new GUIContent("  VÀO PHÒNG", CustomGameIcons.JoinIcon), GUILayout.Height(30), GUILayout.Width(130)))
                    {
                        ProceduralAudio.Play(SoundType.MenuClick, 0.8f);
                        net.JoinMatch(serverIpInput);
                    }

                    GUILayout.Space(10);
                    // 1-Click Copy Local LAN IP
                    GUI.backgroundColor = new Color(0.25f, 0.55f, 0.85f);
                    if (GUILayout.Button(new GUIContent($"  SAO CHÉP IP LAN: {myLocalIp}", CustomGameIcons.CopyIcon), GUILayout.Height(30), GUILayout.Width(240)))
                    {
                        GUIUtility.systemCopyBuffer = myLocalIp;
                        ShowBanner($"ĐÃ SAO CHÉP IP LAN: {myLocalIp} (GỬI CHO BẠN BÈ ĐỂ KẾT NỐI)", 4f);
                    }
                    GUI.backgroundColor = Color.white;
                }
            }
            else if (net.CurrentRole == NetworkPlayRole.DedicatedServer)
            {
                GUI.color = new Color(1f, 0.85f, 0.3f);
                string p1Status = net.p1ConnectionId != -1 ? "P1: Đã vào" : "P1: Đang chờ...";
                string p2Status = net.p2ConnectionId != -1 ? "P2: Đã vào" : "P2: Đang chờ...";
                GUILayout.Label($"SERVER RIÊNG | IP: {myLocalIp}:7777 | {p1Status} | {p2Status} | Khách: {net.ConnectedClientsCount}", EditorBoldLabel(), GUILayout.ExpandWidth(true));
                GUI.color = Color.white;

                GUI.backgroundColor = new Color(0.3f, 0.6f, 0.95f);
                if (GUILayout.Button(new GUIContent("  SAO CHÉP IP", CustomGameIcons.CopyIcon), GUILayout.Height(30), GUILayout.Width(130)))
                {
                    GUIUtility.systemCopyBuffer = myLocalIp;
                    ShowBanner($"ĐÃ SAO CHÉP IP SERVER: {myLocalIp}", 3f);
                }

                GUI.backgroundColor = new Color(0.9f, 0.25f, 0.25f);
                if (GUILayout.Button(new GUIContent("  DỪNG SERVER", CustomGameIcons.CloseIcon), GUILayout.Height(30), GUILayout.Width(135)))
                {
                    ProceduralAudio.Play(SoundType.MenuClick, 0.8f);
                    net.StopMatch();
                }
                GUI.backgroundColor = Color.white;
            }
            else if (net.CurrentRole == NetworkPlayRole.Host)
            {
                if (isSteamMode)
                {
                    GUI.color = new Color(0.42f, 1f, 0.68f);
                    string statusText;
                    if (net.hostAsSpectator)
                    {
                        string p1S = net.p1ConnectionId != -1 ? "P1: Đã vào" : "P1: Chờ";
                        string p2S = net.p2ConnectionId != -1 ? "P2: Đã vào" : "P2: Chờ";
                        statusText = $"STEAM HOST (KHÁN GIẢ) ({lobby?.LocalSteamName}) | {p1S} | {p2S} | Khán giả: {net.SpectatorCount}";
                    }
                    else
                    {
                        statusText = net.ConnectedClientsCount > 1
                            ? $"STEAM HOST P1 ({lobby?.LocalSteamName}) | ĐỐI THỦ P2 ĐÃ VÀO PHÒNG! | PING: {net.RoundTripTime:F0}ms"
                            : $"STEAM HOST P1 ({lobby?.LocalSteamName}) | ĐANG CHỜ ĐỐI THỦ P2 — MỜI BẠN HOẶC GỬI STEAM ID";
                    }
                    GUILayout.Label(statusText, EditorBoldLabel(), GUILayout.ExpandWidth(true));
                    GUI.color = Color.white;

                    if (lobby != null && lobby.InLobby)
                    {
                        GUI.backgroundColor = new Color(0.18f, 0.78f, 0.45f);
                        if (GUILayout.Button("  MỜI BẠN STEAM", GUILayout.Height(30), GUILayout.Width(155)))
                        {
                            ProceduralAudio.Play(SoundType.MenuClick, 0.8f);
                            lobby.OpenInviteOverlay();
                        }
                    }

                    GUI.backgroundColor = new Color(0.3f, 0.6f, 0.95f);
                    if (GUILayout.Button(new GUIContent("  SAO CHÉP STEAM ID", CustomGameIcons.CopyIcon), GUILayout.Height(30), GUILayout.Width(165)))
                    {
                        if (lobby != null)
                        {
                            GUIUtility.systemCopyBuffer = lobby.LocalSteamId64;
                            ShowBanner($"ĐÃ SAO CHÉP STEAM ID64: {lobby.LocalSteamId64}", 3f);
                        }
                    }

                    GUI.backgroundColor = new Color(0.9f, 0.25f, 0.25f);
                    if (GUILayout.Button(new GUIContent("  HỦY PHÒNG", CustomGameIcons.CloseIcon), GUILayout.Height(30), GUILayout.Width(125)))
                    {
                        ProceduralAudio.Play(SoundType.MenuClick, 0.8f);
                        net.StopMatch();
                    }
                    GUI.backgroundColor = Color.white;
                }
                else
                {
                    GUI.color = Color.cyan;
                    string statusText = net.ConnectedClientsCount > 1
                        ? $"HOST P1 | ĐỐI THỦ P2 ĐÃ VÀO PHÒNG! | IP LAN: {myLocalIp}:7777"
                        : $"HOST P1 | ĐANG CHỜ P2 | GỬI IP NÀY CHO BẠN: {myLocalIp}:7777";
                    GUILayout.Label(statusText, EditorBoldLabel(), GUILayout.ExpandWidth(true));
                    GUI.color = Color.white;

                    GUI.backgroundColor = new Color(0.3f, 0.6f, 0.95f);
                    if (GUILayout.Button(new GUIContent("  SAO CHÉP IP", CustomGameIcons.CopyIcon), GUILayout.Height(30), GUILayout.Width(130)))
                    {
                        GUIUtility.systemCopyBuffer = myLocalIp;
                        ShowBanner($"ĐÃ SAO CHÉP IP LAN: {myLocalIp}", 3f);
                    }

                    GUI.backgroundColor = new Color(0.9f, 0.25f, 0.25f);
                    if (GUILayout.Button(new GUIContent("  HỦY PHÒNG", CustomGameIcons.CloseIcon), GUILayout.Height(30), GUILayout.Width(130)))
                    {
                        ProceduralAudio.Play(SoundType.MenuClick, 0.8f);
                        net.StopMatch();
                    }
                    GUI.backgroundColor = Color.white;
                }
            }
            else if (net.CurrentRole == NetworkPlayRole.Client)
            {
                GUI.color = new Color(0.4f, 1f, 0.5f);
                string roleText = net.assignedLocalPlayerId == 1 ? "P1 (XANH)" : (net.assignedLocalPlayerId == 2 ? "P2 (ĐỎ)" : "KHÁN GIẢ");
                string transportTag = isSteamMode ? "STEAM P2P" : "LAN CLIENT";
                string targetName = string.IsNullOrEmpty(net.ConnectedTargetLabel) ? net.networkAddress : net.ConnectedTargetLabel;
                GUILayout.Label($"{transportTag} | ĐÃ VÀO PHÒNG ({targetName}) • VỊ TRÍ: {roleText} • PING: {net.RoundTripTime:F0}ms", EditorBoldLabel(), GUILayout.ExpandWidth(true));
                GUI.color = Color.white;

                if (isSteamMode && lobby != null && lobby.InLobby)
                {
                    GUI.backgroundColor = new Color(0.18f, 0.78f, 0.45f);
                    if (GUILayout.Button("  MỜI BẠN", GUILayout.Height(30), GUILayout.Width(110)))
                    {
                        ProceduralAudio.Play(SoundType.MenuClick, 0.8f);
                        lobby.OpenInviteOverlay();
                    }
                }

                GUI.backgroundColor = new Color(0.9f, 0.25f, 0.25f);
                if (GUILayout.Button(new GUIContent("  RỜI PHÒNG", CustomGameIcons.CloseIcon), GUILayout.Height(30), GUILayout.Width(130)))
                {
                    ProceduralAudio.Play(SoundType.MenuClick, 0.8f);
                    net.StopMatch();
                }
                GUI.backgroundColor = Color.white;
            }

            GUILayout.EndHorizontal();
            GUILayout.EndArea();
        }

        private void DrawSteamLobbyBrowserModal()
        {
            var lobby = SteamLobbyManager.Instance;
            if (lobby == null) return;

            float w = Screen.width;
            float h = Screen.height;
            float modalW = Mathf.Min(w * 0.74f, 760f);
            float modalH = Mathf.Min(h * 0.72f, 460f);
            Rect modalRect = new Rect((w - modalW) * 0.5f, (h - modalH) * 0.48f, modalW, modalH);

            GUI.DrawTexture(modalRect, _guideBgTex);
            DrawNeonBorder(modalRect, new Color(0.24f, 0.88f, 0.58f, 0.95f), 2.5f);

            GUIStyle headerStyle = new GUIStyle(_titleStyle)
            {
                fontSize = 19,
                fontStyle = FontStyle.BoldAndItalic,
                normal = { textColor = new Color(0.35f, 1f, 0.65f) }
            };
            GUI.Label(new Rect(modalRect.x + 16f, modalRect.y + 10f, modalRect.width - 240f, 30f), "DANH SÁCH PHÒNG STEAM (FIZZYSTEAMWORKS)", headerStyle);

            GUI.backgroundColor = new Color(0.2f, 0.68f, 0.95f);
            if (GUI.Button(new Rect(modalRect.x + modalRect.width - 210f, modalRect.y + 10f, 108f, 28f), "LÀM MỚI", new GUIStyle(_buttonStyle) { fontSize = 12 }))
            {
                ProceduralAudio.Play(SoundType.MenuClick, 0.75f);
                lobby.RefreshLobbyList();
            }

            GUI.backgroundColor = new Color(0.9f, 0.25f, 0.25f);
            if (GUI.Button(new Rect(modalRect.x + modalRect.width - 96f, modalRect.y + 10f, 82f, 28f), new GUIContent("  ĐÓNG", CustomGameIcons.CloseIcon), new GUIStyle(_buttonStyle) { fontSize = 12 }))
            {
                ProceduralAudio.Play(SoundType.MenuClick, 0.7f);
                lobby.showLobbyBrowserModal = false;
            }
            GUI.backgroundColor = Color.white;

            GUI.Label(new Rect(modalRect.x + 16f, modalRect.y + 42f, modalRect.width - 32f, 20f),
                $"Trạng thái: {lobby.LastStatusMessage}  |  Hoặc dán trực tiếp SteamID64 của bạn bè để vào ngay.",
                new GUIStyle(_subStyle) { alignment = TextAnchor.MiddleLeft, fontSize = 12, normal = { textColor = new Color(0.75f, 0.9f, 1f) } });

            Rect listRect = new Rect(modalRect.x + 16f, modalRect.y + 70f, modalRect.width - 32f, modalRect.height - 86f);
            GUI.DrawTexture(listRect, _darkTex);
            DrawNeonBorder(listRect, new Color(1f, 1f, 1f, 0.14f), 1f);

            GUILayout.BeginArea(new Rect(listRect.x + 8f, listRect.y + 8f, listRect.width - 16f, listRect.height - 16f));
            _lobbyScrollPos = GUILayout.BeginScrollView(_lobbyScrollPos, false, true);

            if (!lobby.IsSteamInitialized)
            {
                GUILayout.Space(30);
                GUILayout.Label("Chưa kết nối được với Steam Client! Hãy bật Steam trước khi mở game.", new GUIStyle(_subStyle) { fontSize = 15, normal = { textColor = new Color(1f, 0.55f, 0.35f) } });
            }
            else if (lobby.IsSearchingLobbies)
            {
                GUILayout.Space(30);
                GUILayout.Label("Đang quét danh sách phòng trên máy chủ Steam...", new GUIStyle(_subStyle) { fontSize = 15, normal = { textColor = Color.cyan } });
            }
            else if (lobby.FoundLobbies.Count == 0)
            {
                GUILayout.Space(28);
                GUILayout.Label("Chưa tìm thấy phòng công khai nào đang mở.\nHãy nhấn 'TẠO PHÒNG STEAM (P1)' để mở phòng và mời bạn bè qua Steam Overlay!", new GUIStyle(_subStyle) { fontSize = 14, wordWrap = true, normal = { textColor = new Color(0.82f, 0.88f, 0.95f) } });
            }
            else
            {
                for (int i = 0; i < lobby.FoundLobbies.Count; i++)
                {
                    SteamLobbyInfo info = lobby.FoundLobbies[i];
                    Rect rowRect = GUILayoutUtility.GetRect(listRect.width - 42f, 44f);
                    GUI.DrawTexture(rowRect, _lolSlotBgTex);
                    DrawNeonBorder(rowRect, new Color(0.22f, 0.85f, 0.62f, 0.45f), 1f);

                    int maxFighters = info.isBossRaid ? Raid.BossRaidCatalog.MAX_ACTIVE_FIGHTERS : 2;
                    string modeBadge = info.isBossRaid ? "[BOSS RAID] " : "[PvP 1v1] ";
                    GUI.Label(new Rect(rowRect.x + 12f, rowRect.y + 4f, rowRect.width - 330f, 20f), modeBadge + info.lobbyName, new GUIStyle(EditorBoldLabel()) { fontSize = 14, normal = { textColor = info.isBossRaid ? new Color(1f, 0.78f, 0.35f) : Color.white } });
                    GUI.Label(new Rect(rowRect.x + 12f, rowRect.y + 22f, rowRect.width - 330f, 18f), $"Chủ phòng: {info.hostName}  |  Đánh chính: {info.playerCount}/{maxFighters}  |  Phòng: {info.memberCount}/{info.maxMembers}", new GUIStyle(GUI.skin.label) { fontSize = 11, normal = { textColor = new Color(0.68f, 0.85f, 0.95f) } });

                    if (info.playerCount < maxFighters)
                    {
                        GUI.backgroundColor = new Color(0.16f, 0.82f, 0.48f);
                        if (GUI.Button(new Rect(rowRect.xMax - 238f, rowRect.y + 7f, 114f, 30f), "ĐÁNH CHÍNH", new GUIStyle(_buttonStyle) { fontSize = 11 }))
                        {
                            ProceduralAudio.Play(SoundType.MenuClick, 0.8f);
                            lobby.JoinLobby(info.lobbyId, asSpectator: false);
                        }
                    }
                    else
                    {
                        GUI.Label(new Rect(rowRect.xMax - 242f, rowRect.y, 118f, rowRect.height), $"ĐỦ {maxFighters} NGƯỜI", new GUIStyle(EditorBoldLabel()) { alignment = TextAnchor.MiddleCenter, fontSize = 11, normal = { textColor = new Color(1f, 0.72f, 0.28f) } });
                    }

                    GUI.backgroundColor = new Color(0.22f, 0.65f, 0.95f);
                    if (GUI.Button(new Rect(rowRect.xMax - 118f, rowRect.y + 7f, 108f, 30f), "KHÁN GIẢ", new GUIStyle(_buttonStyle) { fontSize = 11 }))
                    {
                        ProceduralAudio.Play(SoundType.MenuClick, 0.8f);
                        lobby.JoinLobby(info.lobbyId, asSpectator: true);
                    }
                    GUI.backgroundColor = Color.white;

                    GUILayout.Space(6);
                }
            }

            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        private void DrawCreateSteamRoleModal()
        {
            var lobby = SteamLobbyManager.Instance;
            float w = Screen.width;
            float h = Screen.height;
            float modalW = Mathf.Min(w * 0.62f, 520f);
            float modalH = 230f;
            Rect modalRect = new Rect((w - modalW) * 0.5f, (h - modalH) * 0.48f, modalW, modalH);

            GUI.DrawTexture(modalRect, _guideBgTex);
            DrawNeonBorder(modalRect, new Color(0.24f, 0.88f, 0.58f, 0.95f), 2.5f);

            GUI.Label(new Rect(modalRect.x + 16f, modalRect.y + 16f, modalRect.width - 32f, 30f),
                "MỞ PHÒNG STEAM — CHỌN VAI TRÒ",
                new GUIStyle(_titleStyle) { fontSize = 18, fontStyle = FontStyle.Bold, normal = { textColor = new Color(0.35f, 1f, 0.65f) } });

            GUI.Label(new Rect(modalRect.x + 20f, modalRect.y + 52f, modalRect.width - 40f, 44f),
                "Bạn muốn mở phòng với tư cách Người chơi (P1) hay Khán giả?\n(Nếu làm Khán giả, phòng sẽ chờ 2 người chơi khác vào đấu.)",
                new GUIStyle(_subStyle) { fontSize = 13, wordWrap = true, normal = { textColor = new Color(0.84f, 0.92f, 1f) } });

            float btnW = (modalRect.width - 56f) * 0.5f;
            float btnY = modalRect.y + 114f;

            GUI.backgroundColor = new Color(0.16f, 0.82f, 0.48f);
            if (GUI.Button(new Rect(modalRect.x + 20f, btnY, btnW, 44f), "LÀM NGƯỜI CHƠI (P1)", new GUIStyle(_buttonStyle) { fontSize = 13, fontStyle = FontStyle.Bold }))
            {
                ProceduralAudio.Play(SoundType.MenuClick, 0.8f);
                _showCreateSteamRoleModal = false;
                if (lobby != null) lobby.CreateLobby(asSpectator: false);
            }

            GUI.backgroundColor = new Color(0.22f, 0.65f, 0.95f);
            if (GUI.Button(new Rect(modalRect.x + 36f + btnW, btnY, btnW, 44f), "LÀM KHÁN GIẢ", new GUIStyle(_buttonStyle) { fontSize = 13, fontStyle = FontStyle.Bold }))
            {
                ProceduralAudio.Play(SoundType.MenuClick, 0.8f);
                _showCreateSteamRoleModal = false;
                if (lobby != null) lobby.CreateLobby(asSpectator: true);
            }

            GUI.backgroundColor = new Color(0.45f, 0.48f, 0.55f);
            if (GUI.Button(new Rect(modalRect.x + (modalRect.width - 130f) * 0.5f, modalRect.y + 172f, 130f, 34f), "HỦY", new GUIStyle(_buttonStyle) { fontSize = 12 }))
            {
                ProceduralAudio.Play(SoundType.MenuClick, 0.7f);
                _showCreateSteamRoleModal = false;
            }
            GUI.backgroundColor = Color.white;
        }

        private void DrawJoinSteamIdRoleModal()
        {
            var net = ShadowNetworkManager.Instance;
            float w = Screen.width;
            float h = Screen.height;
            float modalW = Mathf.Min(w * 0.62f, 520f);
            float modalH = 225f;
            Rect modalRect = new Rect((w - modalW) * 0.5f, (h - modalH) * 0.48f, modalW, modalH);

            GUI.DrawTexture(modalRect, _guideBgTex);
            DrawNeonBorder(modalRect, new Color(0.32f, 0.82f, 1f, 0.95f), 2.5f);

            GUI.Label(new Rect(modalRect.x + 16f, modalRect.y + 16f, modalRect.width - 32f, 30f),
                "VÀO PHÒNG STEAM BẰNG ID — CHỌN VAI TRÒ",
                new GUIStyle(_titleStyle) { fontSize = 17, fontStyle = FontStyle.Bold, normal = { textColor = new Color(0.35f, 0.92f, 1f) } });

            GUI.Label(new Rect(modalRect.x + 20f, modalRect.y + 52f, modalRect.width - 40f, 42f),
                $"Kết nối tới SteamID: {steamIdInput}\n(Nếu phòng đã đủ 2 người chơi, bạn sẽ tự động vào làm Khán giả.)",
                new GUIStyle(_subStyle) { fontSize = 13, wordWrap = true, normal = { textColor = new Color(0.84f, 0.92f, 1f) } });

            float btnW = (modalRect.width - 56f) * 0.5f;
            float btnY = modalRect.y + 110f;

            GUI.backgroundColor = new Color(0.16f, 0.82f, 0.48f);
            if (GUI.Button(new Rect(modalRect.x + 20f, btnY, btnW, 44f), "LÀM NGƯỜI CHƠI", new GUIStyle(_buttonStyle) { fontSize = 13, fontStyle = FontStyle.Bold }))
            {
                ProceduralAudio.Play(SoundType.MenuClick, 0.8f);
                _showJoinSteamIdRoleModal = false;
                if (net != null) net.JoinSteamMatch(steamIdInput, null, asSpectator: false);
            }

            GUI.backgroundColor = new Color(0.22f, 0.65f, 0.95f);
            if (GUI.Button(new Rect(modalRect.x + 36f + btnW, btnY, btnW, 44f), "LÀM KHÁN GIẢ", new GUIStyle(_buttonStyle) { fontSize = 13, fontStyle = FontStyle.Bold }))
            {
                ProceduralAudio.Play(SoundType.MenuClick, 0.8f);
                _showJoinSteamIdRoleModal = false;
                if (net != null) net.JoinSteamMatch(steamIdInput, null, asSpectator: true);
            }

            GUI.backgroundColor = new Color(0.45f, 0.48f, 0.55f);
            if (GUI.Button(new Rect(modalRect.x + (modalRect.width - 130f) * 0.5f, modalRect.y + 168f, 130f, 34f), "HỦY", new GUIStyle(_buttonStyle) { fontSize = 12 }))
            {
                ProceduralAudio.Play(SoundType.MenuClick, 0.7f);
                _showJoinSteamIdRoleModal = false;
            }
            GUI.backgroundColor = Color.white;
        }

        private void DrawReplacementOfferModal()
        {
            var net = ShadowNetworkManager.Instance;
            if (net == null || !net.hasPendingReplacementOffer) return;

            float w = Screen.width;
            float h = Screen.height;
            float modalW = Mathf.Min(w * 0.66f, 560f);
            float modalH = 260f;
            Rect modalRect = new Rect((w - modalW) * 0.5f, (h - modalH) * 0.46f, modalW, modalH);

            GUI.DrawTexture(modalRect, _guideBgTex);
            DrawNeonBorder(modalRect, new Color(1f, 0.78f, 0.2f, 0.98f), 3f);

            GUI.Label(new Rect(modalRect.x + 16f, modalRect.y + 16f, modalRect.width - 32f, 32f),
                "CÓ NGƯỜI CHƠI VỪA THOÁT KHỎI PHÒNG!",
                new GUIStyle(_titleStyle) { fontSize = 19, fontStyle = FontStyle.Bold, normal = { textColor = new Color(1f, 0.85f, 0.25f) } });

            string slotColor = net.offeredVacatedSlot == 1 ? "PLAYER 1 (XANH)" : "PLAYER 2 (ĐỎ)";
            GUI.Label(new Rect(modalRect.x + 24f, modalRect.y + 56f, modalRect.width - 48f, 54f),
                $"{net.offeredLeftPlayerName} ({slotColor}) vừa rời trận.\nBạn có muốn thay thế người chơi vừa thoát để trở thành {slotColor} không?",
                new GUIStyle(_subStyle) { fontSize = 14, wordWrap = true, normal = { textColor = Color.white } });

            int secsLeft = Mathf.CeilToInt(net.offerRemainingSeconds);
            GUI.Label(new Rect(modalRect.x + 24f, modalRect.y + 116f, modalRect.width - 48f, 24f),
                $"Tự động chọn KHÔNG sau: {secsLeft} giây",
                new GUIStyle(EditorBoldLabel()) { alignment = TextAnchor.MiddleCenter, fontSize = 13, normal = { textColor = new Color(1f, 0.52f, 0.32f) } });

            Rect barBg = new Rect(modalRect.x + 40f, modalRect.y + 144f, modalRect.width - 80f, 10f);
            GUI.DrawTexture(barBg, _darkTex);
            float ratio = Mathf.Clamp01(net.offerRemainingSeconds / 15f);
            GUI.color = new Color(1f, 0.78f, 0.2f);
            GUI.DrawTexture(new Rect(barBg.x, barBg.y, barBg.width * ratio, barBg.height), _whiteTex);
            GUI.color = Color.white;

            float btnW = (modalRect.width - 64f) * 0.5f;
            float btnY = modalRect.y + 174f;

            GUI.backgroundColor = new Color(0.16f, 0.85f, 0.45f);
            if (GUI.Button(new Rect(modalRect.x + 24f, btnY, btnW, 48f), "CÓ (LÀM NGƯỜI CHƠI)", new GUIStyle(_buttonStyle) { fontSize = 14, fontStyle = FontStyle.Bold }))
            {
                ProceduralAudio.Play(SoundType.MenuClick, 0.85f);
                net.RespondToReplacementOffer(true);
            }

            GUI.backgroundColor = new Color(0.88f, 0.3f, 0.3f);
            if (GUI.Button(new Rect(modalRect.x + 40f + btnW, btnY, btnW, 48f), "KHÔNG (TIẾP TỤC XEM)", new GUIStyle(_buttonStyle) { fontSize = 14, fontStyle = FontStyle.Bold }))
            {
                ProceduralAudio.Play(SoundType.MenuClick, 0.75f);
                net.RespondToReplacementOffer(false);
            }
            GUI.backgroundColor = Color.white;
        }

        private void DrawSectionHeader(string title, Color accentColor, float width)
        {
            Rect r = GUILayoutUtility.GetRect(width, 22f);
            GUI.color = new Color(accentColor.r, accentColor.g, accentColor.b, 0.92f);
            GUI.DrawTexture(new Rect(r.x, r.y + 4f, 3f, 14f), _whiteTex);
            GUI.color = new Color(1f, 1f, 1f, 0.08f);
            GUI.DrawTexture(new Rect(r.x, r.yMax - 1f, r.width, 1f), _whiteTex);
            GUI.color = Color.white;

            GUIStyle headerLbl = new GUIStyle(GUI.skin.label)
            {
                fontStyle = FontStyle.Bold,
                fontSize = 12,
                alignment = TextAnchor.MiddleLeft,
                normal = { textColor = new Color(0.92f, 0.95f, 1f) }
            };
            GUI.Label(new Rect(r.x + 9f, r.y, r.width - 10f, r.height), title, headerLbl);
        }

        private void DrawSubInfoCard(string title, string detail, Color accentColor, float width, bool singleLine = false)
        {
            GUIStyle dStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 11,
                wordWrap = true,
                normal = { textColor = new Color(0.76f, 0.83f, 0.90f) }
            };

            float detailW = Mathf.Max(60f, width - 18f);
            float detailH = (!singleLine && !string.IsNullOrEmpty(detail))
                ? dStyle.CalcHeight(new GUIContent(detail), detailW)
                : 0f;
            float cardH = singleLine ? 25f : Mathf.Max(46f, 22f + detailH + 8f);

            Rect r = GUILayoutUtility.GetRect(width, cardH);
            GUI.DrawTexture(r, _lolHudBgTex);
            GUI.color = new Color(accentColor.r, accentColor.g, accentColor.b, 0.65f);
            GUI.DrawTexture(new Rect(r.x, r.y, 3f, r.height), _whiteTex);
            GUI.color = new Color(1f, 1f, 1f, 0.07f);
            DrawNeonBorder(r, new Color(accentColor.r, accentColor.g, accentColor.b, 0.22f), 1f);
            GUI.color = Color.white;

            if (singleLine)
            {
                GUIStyle lineStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 11,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleLeft,
                    normal = { textColor = Color.Lerp(accentColor, Color.white, 0.45f) }
                };
                GUI.Label(new Rect(r.x + 10f, r.y, r.width - 14f, r.height), title, lineStyle);
            }
            else
            {
                GUIStyle tStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 12,
                    fontStyle = FontStyle.Bold,
                    normal = { textColor = Color.Lerp(accentColor, Color.white, 0.25f) }
                };
                GUI.Label(new Rect(r.x + 10f, r.y + 3f, r.width - 14f, 18f), title, tStyle);
                GUI.Label(new Rect(r.x + 10f, r.y + 21f, detailW, detailH + 4f), detail, dStyle);
            }
        }

        private void DrawPlayerSelectionPanel(Rect rect, int playerNum, bool isOnlineMode = false)
        {
            int myColorIdx = playerNum == 1 ? p1ColorIndex : p2ColorIndex;
            int otherColorIdx = playerNum == 1 ? p2ColorIndex : p1ColorIndex;
            Color pColor = FighterCustomization.GetColor(myColorIdx);
            string colorName = FighterCustomization.ColorNames[myColorIdx % FighterCustomization.ColorNames.Length];

            GUI.DrawTexture(rect, playerNum == 1 ? _p1PanelBgTex : _p2PanelBgTex);
            DrawNeonBorder(rect, new Color(pColor.r, pColor.g, pColor.b, 0.36f), 1.5f);

            GUI.color = pColor;
            GUI.DrawTexture(new Rect(rect.x, rect.y, rect.width, 4f), _whiteTex);
            GUI.color = Color.white;

            Rect innerRect = new Rect(rect.x + 12, rect.y + 8, rect.width - 24, rect.height - 14);
            float contentWidth = innerRect.width - 22f;

            GUILayout.BeginArea(innerRect);

            if (playerNum == 1)
                _p1ScrollPos = GUILayout.BeginScrollView(_p1ScrollPos, false, false);
            else
                _p2ScrollPos = GUILayout.BeginScrollView(_p2ScrollPos, false, false);

            GUIStyle headerStyle = new GUIStyle(_titleStyle) { fontSize = 18, fontStyle = FontStyle.BoldAndItalic };
            headerStyle.normal.textColor = pColor;
            SkinType curSkin = playerNum == 1 ? p1SelectedSkin : p2SelectedSkin;
            string skinTitle = FighterCustomization.SkinNames[(int)curSkin % FighterCustomization.SkinNames.Length];
            string headerTitle = isOnlineMode
                ? $"NHÂN VẬT CỦA BẠN (P{playerNum})  •  {colorName}  |  {skinTitle}"
                : $"NGƯỜI CHƠI {playerNum}  •  {colorName}  |  {skinTitle}";
            GUILayout.Label(headerTitle, headerStyle);

            GUILayout.Space(5);

            string colorHeader = isOnlineMode
                ? "MÀU SẮC NHÂN VẬT"
                : "MÀU SẮC (KHÔNG TRÙNG ĐỐI THỦ)";
            DrawSectionHeader(colorHeader, pColor, contentWidth);
            GUILayout.Space(3);
            float colBtnW = (contentWidth - 18f) / 4f;
            for (int row = 0; row < 2; row++)
            {
                GUILayout.BeginHorizontal();
                for (int col = 0; col < 4; col++)
                {
                    int i = row * 4 + col;
                    if (i >= FighterCustomization.ColorPalette.Length) break;

                    bool isMine = (myColorIdx == i);
                    bool isTakenByOther = !isOnlineMode && (otherColorIdx == i);
                    Color swatchCol = FighterCustomization.ColorPalette[i];

                    if (isTakenByOther)
                    {
                        GUI.backgroundColor = new Color(swatchCol.r * 0.25f, swatchCol.g * 0.25f, swatchCol.b * 0.25f, 0.55f);
                    }
                    else
                    {
                        GUI.backgroundColor = isMine ? Color.Lerp(swatchCol, Color.white, 0.22f) : swatchCol * 0.72f;
                    }

                    string cLabel = isTakenByOther
                        ? $"✕ {FighterCustomization.ColorNames[i]}"
                        : (isMine ? $"✓ {FighterCustomization.ColorNames[i]}" : FighterCustomization.ColorNames[i]);

                    GUIStyle cBtnStyle = new GUIStyle(GUI.skin.button)
                    {
                        fontSize = 12,
                        fontStyle = isMine ? FontStyle.Bold : FontStyle.Normal
                    };

                    if (GUILayout.Button(cLabel, cBtnStyle, GUILayout.Width(colBtnW), GUILayout.Height(27)))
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
                            ShowBanner("MÀU NÀY ĐÃ ĐƯỢC ĐỐI THỦ CHỌN! HÃY CHỌN MÀU KHÁC!", 2f);
                        }
                    }
                }
                GUILayout.EndHorizontal();
                GUILayout.Space(2);
            }
            GUI.backgroundColor = Color.white;

            GUILayout.Space(6);

            DrawSectionHeader("NGOẠI TRANG (5 BỘ)", pColor, contentWidth);
            GUILayout.Space(3);
            DrawPlayableSkinsGrid(playerNum, curSkin, pColor, contentWidth);

            GUILayout.Space(7);

            DrawSectionHeader("VŨ KHÍ CHIẾN ĐẤU (9 LOẠI)", new Color(1f, 0.82f, 0.36f), contentWidth);
            GUILayout.Space(3);
            WeaponType curW = playerNum == 1 ? p1SelectedWeapon : p2SelectedWeapon;
            DrawWeaponButtonsGrid(playerNum, curW, pColor, contentWidth, enforceStoryUnlock: false);
            GUILayout.Space(3);

            WeaponData wData = WeaponData.GetDefault(playerNum == 1 ? p1SelectedWeapon : p2SelectedWeapon);
            DrawSubInfoCard(wData.vietnameseTitle, wData.description, pColor, contentWidth);

            GUILayout.Space(7);

            SkillId curS1 = playerNum == 1 ? p1SelectedSkill1 : p2SelectedSkill1;
            DrawSectionHeader(playerNum == 1 ? "CHIÊU THỨC 1 (PHÍM U)" : "CHIÊU THỨC 1 (PHÍM H / NUM 4)", new Color(0.32f, 0.90f, 1f), contentWidth);
            GUILayout.Space(3);
            DrawSkillButtonsGridGrouped(playerNum, 1, curS1, pColor, contentWidth, enforceStoryUnlock: false);
            SkillData s1Data = SkillData.GetDefault(curS1);
            DrawSubInfoCard($"{s1Data.vietnameseTitle}   •   Sát thương: {s1Data.damage}   |   Mana: {s1Data.manaCost}   |   Hồi: {s1Data.cooldown}s", "", new Color(1f, 0.88f, 0.42f), contentWidth, true);

            GUILayout.Space(6);

            SkillId curS2 = playerNum == 1 ? p1SelectedSkill2 : p2SelectedSkill2;
            DrawSectionHeader(playerNum == 1 ? "CHIÊU THỨC 2 (PHÍM I)" : "CHIÊU THỨC 2 (PHÍM Y / NUM 5)", new Color(0.32f, 0.90f, 1f), contentWidth);
            GUILayout.Space(3);
            DrawSkillButtonsGridGrouped(playerNum, 2, curS2, pColor, contentWidth, enforceStoryUnlock: false);
            SkillData s2Data = SkillData.GetDefault(curS2);
            DrawSubInfoCard($"{s2Data.vietnameseTitle}   •   Sát thương: {s2Data.damage}   |   Mana: {s2Data.manaCost}   |   Hồi: {s2Data.cooldown}s", "", new Color(1f, 0.88f, 0.42f), contentWidth, true);

            GUILayout.Space(7);

            DrawSectionHeader("BẢN ĐỒ THI ĐẤU (KHÁC NHAU SẼ NGẪU NHIÊN 50/50)", new Color(0.45f, 0.95f, 0.65f), contentWidth);
            GUILayout.Space(3);
            ArenaType curMap = playerNum == 1 ? p1SelectedArena : p2SelectedArena;
            DrawPlayableArenasGrid(playerNum, curMap, pColor, contentWidth);
            GUILayout.Space(3);

            DrawSubInfoCard(FighterCustomization.GetArenaTitle(curMap), FighterCustomization.GetArenaDescription(curMap), new Color(0.35f, 0.92f, 1f), contentWidth);

            if (!isOnlineMode && playerNum == 2)
            {
                GUILayout.Space(7);
                DrawSectionHeader("CHẾ ĐỘ ĐIỀU KHIỂN NGƯỜI CHƠI 2", new Color(1f, 0.85f, 0.30f), contentWidth);
                GUILayout.Space(3);
                float ctrlBtnW = (contentWidth - 18f) / 4f;
                GUILayout.BeginHorizontal();
                foreach (ControlType ct in Enum.GetValues(typeof(ControlType)))
                {
                    if (ct == ControlType.NetworkRemote) continue;

                    bool isCur = p2ControlType == ct;
                    GUI.backgroundColor = isCur ? new Color(0.95f, 0.82f, 0.22f) : new Color(0.19f, 0.22f, 0.28f);
                    string ctLabel = ct == ControlType.Human
                        ? "Bàn Phím"
                        : (ct == ControlType.AI_Easy ? "Bot Dễ" : (ct == ControlType.AI_Medium ? "Bot Vừa" : "Bot Khó"));
                    if (isCur) ctLabel = "✓ " + ctLabel;
                    GUIStyle ctStyle = new GUIStyle(GUI.skin.button) { fontSize = 12, fontStyle = isCur ? FontStyle.Bold : FontStyle.Normal };
                    Texture2D ctIcon = (ct == ControlType.Human) ? CustomGameIcons.HumanIcon : CustomGameIcons.BotIcon;
                    if (GUILayout.Button(new GUIContent(" " + ctLabel, ctIcon), ctStyle, GUILayout.Width(ctrlBtnW), GUILayout.Height(30)))
                    {
                        p2ControlType = ct;
                        ProceduralAudio.Play(SoundType.MenuClick, 0.6f);
                    }
                }
                GUILayout.EndHorizontal();
                GUI.backgroundColor = Color.white;
            }

            if (!isOnlineMode)
            {
                GUILayout.Space(8);
                DrawSectionHeader($"XEM TRƯỚC NHÂN VẬT P{playerNum}", pColor, contentWidth);
                GUILayout.Space(3);
                DrawCharacterPreviewCardInPanel(playerNum, contentWidth);
                GUILayout.Space(4);
            }

            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        private void DrawSingleArenaButton(int playerNum, ArenaType at, ArenaType curArena, Color pColor, float width)
        {
            bool isSel = (curArena == at);
            GUI.backgroundColor = isSel ? Color.Lerp(pColor, Color.white, 0.12f) : new Color(0.19f, 0.22f, 0.28f);
            string aLabel = FighterCustomization.ArenaShortNames[(int)at % FighterCustomization.ArenaShortNames.Length];
            if (isSel) aLabel = "✓ " + aLabel;

            GUIStyle aBtnStyle = new GUIStyle(GUI.skin.button)
            {
                fontSize = 12,
                fontStyle = isSel ? FontStyle.Bold : FontStyle.Normal
            };
            if (GUILayout.Button(new GUIContent(" " + aLabel, CustomGameIcons.GetArenaBtnIcon(at)), aBtnStyle, GUILayout.Width(width), GUILayout.Height(29)))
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
            GUI.backgroundColor = isSelSkin ? Color.Lerp(pColor, Color.white, 0.12f) : new Color(0.19f, 0.22f, 0.28f);
            string sLabel = FighterCustomization.SkinNames[(int)st % FighterCustomization.SkinNames.Length];
            if (isSelSkin) sLabel = "✓ " + sLabel;

            GUIStyle sBtnStyle = new GUIStyle(GUI.skin.button)
            {
                fontSize = 12,
                fontStyle = isSelSkin ? FontStyle.Bold : FontStyle.Normal
            };
            if (GUILayout.Button(new GUIContent(" " + sLabel, CustomGameIcons.GetSkinBtnIcon(st)), sBtnStyle, GUILayout.Width(width), GUILayout.Height(30)))
            {
                if (playerNum == 1) p1SelectedSkin = st;
                else p2SelectedSkin = st;
                ApplyPreviewToFighters();
                ProceduralAudio.Play(SoundType.MenuClick, 0.65f);
            }
        }

        private string GetWeaponShortName(WeaponType w)
        {
            switch (w)
            {
                case WeaponType.Unarmed:          return "Cận Thân";
                case WeaponType.Katana:           return "Katana";
                case WeaponType.Spear:            return "Cán Dài";
                case WeaponType.Ranged:           return "Tầm Xa";
                case WeaponType.WindTome:         return "Sách Phong";
                case WeaponType.BloodmoonKatana:  return "Huyết Đao";
                case WeaponType.ForgeHammer:      return "Chiến Chùy";
                case WeaponType.CyberLightblade:  return "Quang Kiếm";
                case WeaponType.CelestialRing:    return "Thiên Luân";
                case WeaponType.BossScepterBlade: return "Trượng Đế";
                case WeaponType.BossVoidScythe:   return "Liềm Hỗn Mang";
                default: return w.ToString();
            }
        }

        private string GetSkillShortName(SkillId s)
        {
            switch (s)
            {
                case SkillId.ShadowStep:         return "Dịch Chuyển";
                case SkillId.DarkSurge:          return "Đột Kích";
                case SkillId.CycloneSpin:        return "Xoắn Phong";
                case SkillId.MeteorSlam:         return "Nham Thạch";
                case SkillId.ShadowCounter:      return "Phản Đòn";
                case SkillId.ExecutionLaser:     return "Tia Triệt";
                case SkillId.TempestWindCombo:   return "Cuồng Phong";
                case SkillId.BloodmoonSwords:    return "Tứ Kiếm";
                case SkillId.ForgeQuake:         return "Liệt Địa";
                case SkillId.CyberVanguard:      return "Quang Tử";
                case SkillId.WormholeShift:      return "Lỗ Sâu";
                case SkillId.ImperialSwordArray:    return "Thiên Kiếm";
                case SkillId.SovereignJudgmentBeam: return "Long Uy";
                case SkillId.VoidEclipseDomain:     return "Nhật Thực";
                case SkillId.ChaosRiftCataclysm:    return "Đoạn Giới";
                default: return s.ToString();
            }
        }

        private string GetSkillIconBadge(SkillId s)
        {
            switch (s)
            {
                case SkillId.ShadowStep:         return "BLINK";
                case SkillId.DarkSurge:          return "SURGE";
                case SkillId.CycloneSpin:        return "SPIN";
                case SkillId.MeteorSlam:         return "METEOR";
                case SkillId.ShadowCounter:      return "PARRY";
                case SkillId.ExecutionLaser:     return "LASER";
                case SkillId.TempestWindCombo:   return "TEMPEST";
                case SkillId.BloodmoonSwords:    return "BLOOD";
                case SkillId.ForgeQuake:         return "QUAKE";
                case SkillId.CyberVanguard:      return "DRONE";
                case SkillId.WormholeShift:      return "PORTAL";
                case SkillId.ImperialSwordArray:    return "IMPERIAL";
                case SkillId.SovereignJudgmentBeam: return "JUDGMENT";
                case SkillId.VoidEclipseDomain:     return "ECLIPSE";
                case SkillId.ChaosRiftCataclysm:    return "CATACLYSM";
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
                mapVoteSummaryText = $"[DONG THUAN] {FighterCustomization.ArenaTitles[mIdx]}";
            }
            else
            {
                bool p1WonRoll = UnityEngine.Random.value > 0.5f;
                activeMatchArena = p1WonRoll ? p1SelectedArena : p2SelectedArena;
                string winnerLabel = p1WonRoll ? "P1" : "P2";
                int mIdx = (int)activeMatchArena % FighterCustomization.ArenaTitles.Length;
                mapVoteSummaryText = $"[RANDOM 50/50] ({winnerLabel} THANG): {FighterCustomization.ArenaTitles[mIdx]}";
            }

            if (Arena.ArenaBuilder.Instance != null)
            {
                Arena.ArenaBuilder.Instance.RebuildArena(activeMatchArena);
            }
        }

        public void StartTrainingMode()
        {
            if (ShadowNetworkManager.Instance != null && ShadowNetworkManager.Instance.IsNetworkActive)
            {
                isTrainingMode = false;
                StartDuel();
                return;
            }

            if (GameManager.Instance != null && GameManager.Instance.IsPaused)
            {
                GameManager.Instance.ResumeGame();
            }

            if (_countdownCoroutine != null)
            {
                StopCoroutine(_countdownCoroutine);
                _countdownCoroutine = null;
            }

            isStoryModeMatch = false;
            activeStoryStage = null;
            RestoreStandardFighterDefaults();
            SanitizePvPLoadouts();
            ClearStrayProjectiles();
            if (GameManager.Instance != null && GameManager.Instance.gameCamera != null)
            {
                GameManager.Instance.gameCamera.ResetCamera();
            }

            isTrainingMode = true;
            trainingBotMode = TrainingBotMode.Dummy;
            currentRound = 1;
            p1RoundWins = 0;
            p2RoundWins = 0;
            matchTimer = 99f;
            introMainText = "";
            introSubText = "";

            if (p1ColorIndex == p2ColorIndex)
            {
                p2ColorIndex = FighterCustomization.GetNonDuplicateColorIndex(p2ColorIndex, p1ColorIndex);
            }

            activeMatchArena = p1SelectedArena;
            if (Arena.ArenaBuilder.Instance != null)
            {
                Arena.ArenaBuilder.Instance.RebuildArena(activeMatchArena);
            }

            if (p1 != null)
            {
                p1.controlType = ControlType.Human;
                Color c1 = FighterCustomization.GetColor(p1ColorIndex);
                p1.ApplyCustomization(c1, p1SelectedSkin, p1ColorIndex);
                p1.ApplyLoadout(p1SelectedWeapon, p1SelectedSkill1, p1SelectedSkill2);
                p1.ResetMatchStats();
                p1.ResetForRound(new Vector3(-5.5f, -3.35f, 0));
                p1.SetFacing(1);
            }

            if (p2 != null)
            {
                p2.controlType = ControlType.AI_Medium;
                Color c2 = FighterCustomization.GetColor(p2ColorIndex);
                p2.ApplyCustomization(c2, p2SelectedSkin, p2ColorIndex);
                p2.ApplyLoadout(p2SelectedWeapon, p2SelectedSkill1, p2SelectedSkill2);
                p2.ResetMatchStats();
                p2.ResetForRound(new Vector3(5.5f, -3.35f, 0));
                p2.SetFacing(-1);

                var ai = p2.GetComponent<AI.FighterAI>();
                if (ai != null)
                {
                    ai.difficulty = ControlType.AI_Medium;
                    ai.ConfigureDifficulty();
                }
            }

            matchState = MatchState.Fighting;
            ShowBanner("🥊 CHẾ ĐỘ LUYỆN TẬP — KHÔNG GIỚI HẠN THỜI GIAN", 2.2f);
        }

        public void StartDuel()
        {
            if (GameManager.Instance != null && GameManager.Instance.IsPaused)
            {
                GameManager.Instance.ResumeGame();
            }

            if (ShadowNetworkManager.Instance != null && ShadowNetworkManager.Instance.IsNetworkActive)
            {
                isTrainingMode = false;
            }

            isStoryModeMatch = false;
            activeStoryStage = null;
            RestoreStandardFighterDefaults();
            SanitizePvPLoadouts();

            if (p1ColorIndex == p2ColorIndex)
            {
                p2ColorIndex = FighterCustomization.GetNonDuplicateColorIndex(p2ColorIndex, p1ColorIndex);
            }

            bool isNewMatch = (matchState == MatchState.Selection || matchState == MatchState.MatchOver || (currentRound == 1 && p1RoundWins == 0 && p2RoundWins == 0));
            if (isNewMatch)
            {
                if (p1 != null) p1.ResetMatchStats();
                if (p2 != null) p2.ResetMatchStats();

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
            ClearStrayProjectiles();
            if (GameManager.Instance != null && GameManager.Instance.gameCamera != null)
            {
                GameManager.Instance.gameCamera.ResetCamera();
            }

            if (p1 != null)
            {
                if (ShadowNetworkManager.Instance != null && ShadowNetworkManager.Instance.IsNetworkActive)
                {
                    if (ShadowNetworkManager.Instance.assignedLocalPlayerId == 1)
                        p1.controlType = ControlType.Human;
                    else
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
                    if (ShadowNetworkManager.Instance.assignedLocalPlayerId == 2)
                    {
                        p2.controlType = ControlType.Human;
                    }
                    else if (ShadowNetworkManager.Instance.CurrentRole == NetworkPlayRole.Host &&
                             !ShadowNetworkManager.Instance.hostAsSpectator &&
                             ShadowNetworkManager.Instance.p2ConnectionId == -1)
                    {
                        p2.controlType = p2ControlType;
                    }
                    else
                    {
                        p2.controlType = ControlType.NetworkRemote;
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

            float spawnX = (isStoryModeMatch && activeStoryStage != null && activeStoryStage.arenaType == ArenaType.ChaosThrone) ? 7.5f : 5.5f;
            if (p1 != null)
            {
                p1.ResetForRound(new Vector3(-spawnX, -3.35f, 0));
                p1.SetFacing(1);
            }
            if (p2 != null)
            {
                p2.ResetForRound(new Vector3(spawnX, -3.35f, 0));
                p2.SetFacing(-1);
            }

            if (isStoryModeMatch && activeStoryStage != null)
            {
                introMainText = $"MÀN {activeStoryStage.stageNumber}";
                introSubText = $"{activeStoryStage.enemyName.ToUpper()} — {activeStoryStage.enemyTitle}";
            }
            else
            {
                introMainText = $"ROUND {currentRound}";
                introSubText = !string.IsNullOrEmpty(mapVoteSummaryText) ? mapVoteSummaryText : "CHUẨN BỊ CHIẾN ĐẤU";
            }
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
            introMainText = "FIGHT!";
            introSubText = "CHIEN DAU!";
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
            if (Raid.BossRaidManager.IsRaidActiveGlobal)
            {
                DrawBossRaidInGameHUD();
                return;
            }

            float w = Screen.width;
            float h = Screen.height;

            float barWidth = Mathf.Min(w * 0.38f, 430f);
            float barHeight = 22f;
            float topY = 26f;

            GUIStyle playerNameStyle = new GUIStyle(EditorBoldLabel())
            {
                fontSize = 13,
                alignment = TextAnchor.MiddleLeft,
                wordWrap = false,
                clipping = TextClipping.Overflow
            };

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
                    text = $"[SERVER] | Đấu thủ: {net.ConnectedClientsCount}/2";
                    c = new Color(1f, 0.85f, 0.3f);
                }
                else if (net.CurrentRole == NetworkPlayRole.Host)
                {
                    text = $"[HOST P1] | P2: {(net.ConnectedClientsCount > 1 ? "ĐÃ VÀO" : "BOT/CHỜ")}";
                    c = Color.cyan;
                }
                else
                {
                    string r = net.assignedLocalPlayerId == 1 ? "P1" : (net.assignedLocalPlayerId == 2 ? "P2" : "KHÁN GIẢ");
                    text = $"[CLIENT] ({r}) | {net.RoundTripTime:F0}ms";
                    c = net.assignedLocalPlayerId == 1 ? Color.cyan : (net.assignedLocalPlayerId == 2 ? new Color(1f, 0.4f, 0.5f) : Color.yellow);
                }
                GUI.Label(netRect, text, new GUIStyle(EditorBoldLabel()) { fontSize = 11, alignment = TextAnchor.MiddleCenter, normal = { textColor = c } });
            }

            float timerW = 72f;
            Rect timerRect = new Rect((w - timerW) * 0.5f, topY - 5f, timerW, 36f);
            GUI.DrawTexture(timerRect, _darkTex);

            bool isUrgent = !isTrainingMode && matchState == MatchState.Fighting && matchTimer <= 10f;
            if (isUrgent)
            {
                float flash = Mathf.PingPong(Time.unscaledTime * 5f, 1f);
                Color urgentCol = Color.Lerp(new Color(1f, 0.22f, 0.22f), new Color(1f, 0.92f, 0.25f), flash);
                DrawNeonBorder(timerRect, urgentCol, 2.5f);
                GUIStyle urgentTimerStyle = new GUIStyle(_titleStyle) { fontSize = 24, normal = { textColor = urgentCol } };
                GUI.Label(timerRect, Mathf.Max(0, Mathf.CeilToInt(matchTimer)).ToString(), urgentTimerStyle);
            }
            else if (isTrainingMode)
            {
                DrawNeonBorder(timerRect, new Color(0.75f, 0.42f, 1f), 2f);
                GUIStyle infStyle = new GUIStyle(_titleStyle) { fontSize = 26, normal = { textColor = new Color(0.85f, 0.65f, 1f) } };
                GUI.Label(timerRect, "∞", infStyle);
            }
            else
            {
                GUIStyle normalTimerStyle = new GUIStyle(_titleStyle) { fontSize = 24 };
                GUI.Label(timerRect, Mathf.CeilToInt(matchTimer).ToString(), normalTimerStyle);
            }

            string roundSubtitle = isTrainingMode
                ? "LUYỆN TẬP"
                : (isStoryModeMatch && activeStoryStage != null ? $"MÀN {activeStoryStage.stageNumber}/21" : $"HIỆP {currentRound}");
            GUI.Label(new Rect(timerRect.x - 14f, timerRect.yMax + 1f, timerW + 28f, 15f), roundSubtitle, new GUIStyle(_subStyle) { fontSize = 10, fontStyle = FontStyle.Bold });

            float topBtnW = 92f;
            float btnRowY = timerRect.yMax + 17f;
            Rect pauseBtnRect = new Rect(w * 0.5f - topBtnW - 3f, btnRowY, topBtnW, 20f);
            GUI.backgroundColor = new Color(0.26f, 0.33f, 0.44f, 0.92f);
            if (GUI.Button(pauseBtnRect, new GUIContent(" TẠM DỪNG", CustomGameIcons.PauseIcon), new GUIStyle(GUI.skin.button) { fontSize = 10, fontStyle = FontStyle.Bold }))
            {
                ProceduralAudio.Play(SoundType.MenuClick, 0.7f);
                if (GameManager.Instance != null)
                {
                    GameManager.Instance.TogglePause();
                }
            }

            Rect guideBtnRect = new Rect(w * 0.5f + 3f, btnRowY, topBtnW, 20f);
            GUI.backgroundColor = showGuidebook ? new Color(1f, 0.82f, 0.22f, 0.95f) : new Color(0.18f, 0.52f, 0.85f, 0.92f);
            if (GUI.Button(guideBtnRect, new GUIContent(" SỔ TAY [F1]", CustomGameIcons.GuideLogo), new GUIStyle(GUI.skin.button) { fontSize = 10, fontStyle = FontStyle.Bold }))
            {
                ProceduralAudio.Play(SoundType.MenuClick, 0.7f);
                showGuidebook = !showGuidebook;
            }
            GUI.backgroundColor = Color.white;

            int activeMapIdx = (int)activeMatchArena % FighterCustomization.ArenaShortNames.Length;
            GUI.Label(
                new Rect(w * 0.5f - 105f, btnRowY + 21f, 210f, 15f),
                $"SÂN: {FighterCustomization.ArenaShortNames[activeMapIdx]}",
                new GUIStyle(_subStyle) { fontSize = 10, fontStyle = FontStyle.Bold, normal = { textColor = new Color(0.60f, 0.92f, 1f, 0.88f) } }
            );

            if (isTrainingMode && matchState == MatchState.Fighting)
            {
                DrawTrainingQuickBar(w * 0.5f, btnRowY + 37f);
            }

            if (p1 != null)
            {
                float p1X = timerRect.x - barWidth - 22f;

                string p1HeaderTxt = (isStoryModeMatch && activeStoryStage != null)
                    ? $"ĐỆ TỬ THÁI CỔ MÔN: {p1.WeaponData.vietnameseTitle}"
                    : $"P1: {p1.WeaponData.vietnameseTitle}";
                GUI.Label(new Rect(p1X, topY - 22f, barWidth, 21f), p1HeaderTxt, playerNameStyle);
                GUI.DrawTexture(new Rect(p1X, topY, barWidth, barHeight), _darkTex);

                float ghostRatio = Mathf.Clamp01(_p1GhostHp / p1.maxHealth);
                GUI.DrawTexture(new Rect(p1X + barWidth * (1f - ghostRatio), topY, barWidth * ghostRatio, barHeight), _ghostBarTex);

                float hpRatio = Mathf.Clamp01((float)p1.currentHealth / p1.maxHealth);
                GUI.color = p1.themeColor;
                GUI.DrawTexture(new Rect(p1X + barWidth * (1f - hpRatio), topY, barWidth * hpRatio, barHeight), _whiteTex);
                if (p1.maxHpCapOverride > 0 && p1.maxHpCapOverride < p1.maxHealth)
                {
                    float lockedRatio = 1f - Mathf.Clamp01((float)p1.maxHpCapOverride / p1.maxHealth);
                    GUI.color = new Color(0.54f, 0.012f, 0.012f, 0.85f);
                    GUI.DrawTexture(new Rect(p1X, topY, barWidth * lockedRatio, barHeight), _whiteTex);
                }
                GUI.color = Color.white;

                string p1HpLabel = (p1.maxHpCapOverride > 0 && p1.maxHpCapOverride < p1.maxHealth)
                    ? $"{p1.currentHealth} / {p1.EffectiveMaxHealth} (GIỚI HẠN 80%)"
                    : $"{p1.currentHealth} / {p1.maxHealth}";
                GUI.Label(new Rect(p1X, topY, barWidth - 10f, barHeight), p1HpLabel, new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleRight, fontStyle = FontStyle.Bold, fontSize = 12 });

                float manaY = topY + barHeight + 3f;
                float manaH = 7f;
                GUI.DrawTexture(new Rect(p1X, manaY, barWidth, manaH), _darkTex);
                float manaRatio = Mathf.Clamp01(p1.currentMana / p1.maxMana);
                GUI.DrawTexture(new Rect(p1X + barWidth * (1f - manaRatio), manaY, barWidth * manaRatio, manaH), _manaBarTex);

                float staminaY = manaY + manaH + 2f;
                float staminaH = 6f;
                GUI.DrawTexture(new Rect(p1X, staminaY, barWidth, staminaH), _darkTex);
                float staRatio = Mathf.Clamp01(p1.currentStamina / p1.maxStamina);
                Texture2D p1StaTex = staRatio < 0.25f ? _lowStaminaBarTex : _staminaBarTex;
                GUI.DrawTexture(new Rect(p1X + barWidth * (1f - staRatio), staminaY, barWidth * staRatio, staminaH), p1StaTex);

                if (isStoryModeMatch && activeStoryStage != null)
                {
                    DrawStoryStageBadge(p1X, staminaY + staminaH + 5f, barWidth, false, p1.themeColor);
                }
                else
                {
                    DrawRoundWinOrbs(p1X, staminaY + staminaH + 5f, barWidth, p1RoundWins, false, p1.themeColor);
                }

                if (!string.IsNullOrEmpty(p1.activeArenaBuffText))
                {
                    DrawArenaBuffBadge(new Rect(p1X, staminaY + staminaH + 30f, 205f, 20f), p1.activeArenaBuffText, p1.activeArenaBuffColor, false);
                }

                DrawLoLActionDock(p1, 14f, h - 68f, false);

                if (p1.ComboHits > 1)
                {
                    float comboY = staminaY + staminaH + 55f;
                    string comboTxt = $"{p1.ComboHits} HITS COMBO!";
                    GUIStyle p1ComboShadow = new GUIStyle(_comboStyle) { alignment = TextAnchor.MiddleLeft, normal = { textColor = new Color(0f, 0f, 0f, 0.78f) } };
                    GUIStyle p1ComboMain = new GUIStyle(_comboStyle) { alignment = TextAnchor.MiddleLeft };
                    GUI.Label(new Rect(p1X + 2f, comboY + 2f, 280f, 36f), comboTxt, p1ComboShadow);
                    GUI.Label(new Rect(p1X, comboY, 280f, 36f), comboTxt, p1ComboMain);
                }
            }

            if (p2 != null)
            {
                float p2X = timerRect.x + timerW + 22f;

                string storyEnemyDisplay = (isStoryModeMatch && activeStoryStage != null)
                    ? (!string.IsNullOrEmpty(p2.fighterName) ? p2.fighterName : activeStoryStage.enemyName)
                    : "";
                string p2HeaderTxt = (isStoryModeMatch && activeStoryStage != null)
                    ? $"{storyEnemyDisplay.ToUpper()} ({GetWeaponShortName(p2.weaponType)})"
                    : $"P2 ({(p2.controlType == ControlType.Human ? "PvP" : "AI")}): {p2.WeaponData.vietnameseTitle}";
                GUI.Label(new Rect(p2X, topY - 22f, barWidth, 21f), p2HeaderTxt, playerNameStyle);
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

                float staminaY = manaY + manaH + 2f;
                float staminaH = 6f;
                GUI.DrawTexture(new Rect(p2X, staminaY, barWidth, staminaH), _darkTex);
                float staRatio = Mathf.Clamp01(p2.currentStamina / p2.maxStamina);
                Texture2D p2StaTex = staRatio < 0.25f ? _lowStaminaBarTex : _staminaBarTex;
                GUI.DrawTexture(new Rect(p2X, staminaY, barWidth * staRatio, staminaH), p2StaTex);

                if (isStoryModeMatch && activeStoryStage != null)
                {
                    DrawStoryStageBadge(p2X, staminaY + staminaH + 5f, barWidth, true, p2.themeColor);
                }
                else
                {
                    DrawRoundWinOrbs(p2X, staminaY + staminaH + 5f, barWidth, p2RoundWins, true, p2.themeColor);
                }

                if (!string.IsNullOrEmpty(p2.activeArenaBuffText))
                {
                    DrawArenaBuffBadge(new Rect(p2X + barWidth - 205f, staminaY + staminaH + 30f, 205f, 20f), p2.activeArenaBuffText, p2.activeArenaBuffColor, true);
                }

                float dockW = 6 * 50f + 5 * 4f + 12f;
                DrawLoLActionDock(p2, w - dockW - 14f, h - 68f, true);

                if (p2.ComboHits > 1)
                {
                    float comboY = staminaY + staminaH + 55f;
                    string comboTxt = $"{p2.ComboHits} HITS COMBO!";
                    GUIStyle p2ComboShadow = new GUIStyle(_comboStyle) { alignment = TextAnchor.MiddleRight, normal = { textColor = new Color(0f, 0f, 0f, 0.78f) } };
                    GUIStyle p2ComboMain = new GUIStyle(_comboStyle) { alignment = TextAnchor.MiddleRight };
                    GUI.Label(new Rect(p2X + barWidth - 280f + 2f, comboY + 2f, 280f, 36f), comboTxt, p2ComboShadow);
                    GUI.Label(new Rect(p2X + barWidth - 280f, comboY, 280f, 36f), comboTxt, p2ComboMain);
                }
            }
        }

        private void DrawRoundWinOrbs(float barX, float y, float barWidth, int wins, bool alignRight, Color themeColor)
        {
            float badgeW = 142f;
            float badgeH = 21f;
            float x = alignRight ? (barX + barWidth - badgeW) : barX;

            GUI.DrawTexture(new Rect(x, y, badgeW, badgeH), _darkTex);
            DrawNeonBorder(new Rect(x, y, badgeW, badgeH), new Color(themeColor.r, themeColor.g, themeColor.b, 0.45f), 1f);

            GUIStyle textStyle = new GUIStyle(EditorBoldLabel())
            {
                fontSize = 10,
                alignment = alignRight ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft,
                normal = { textColor = new Color(0.90f, 0.93f, 0.98f) }
            };

            float labelW = 86f;
            float labelX = alignRight ? (x + badgeW - labelW - 7f) : (x + 7f);
            GUI.Label(new Rect(labelX, y, labelW, badgeH), "HIỆP THẮNG:", textStyle);

            float orbSize = 11f;
            float orbGap = 6f;
            float orbsStartX = alignRight ? (x + 8f) : (x + badgeW - (orbSize * 2f + orbGap) - 8f);

            for (int i = 0; i < 2; i++)
            {
                float ox = orbsStartX + i * (orbSize + orbGap);
                float oy = y + (badgeH - orbSize) * 0.5f;
                bool isWon = wins > i;

                // Outer border
                Color borderColor = isWon ? new Color(1f, 0.82f, 0.2f) : new Color(0.35f, 0.4f, 0.45f, 0.6f);
                GUI.color = borderColor;
                GUI.DrawTexture(new Rect(ox - 1f, oy - 1f, orbSize + 2f, orbSize + 2f), _whiteTex);

                // Inner fill
                Color fillColor = isWon ? new Color(1f, 0.92f, 0.35f) : new Color(0.12f, 0.14f, 0.18f);
                GUI.color = fillColor;
                GUI.DrawTexture(new Rect(ox, oy, orbSize, orbSize), _whiteTex);
            }
            GUI.color = Color.white;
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

            bool isP1 = f.playerId == PlayerId.Player1 || (Raid.BossRaidManager.IsRaidActiveGlobal && f.isRaidPlayer);
            float startX = x + 6f;
            float slotY = y + 6f;

            // Slot 0: Normal Attack
            Texture2D weapIcon = CustomGameIcons.GetWeaponIcon(f.weaponType);
            DrawLoLSlot(new Rect(startX + (slotSize + gap) * 0, slotY, slotSize, slotSize),
                weapIcon, "DANH", isP1 ? "J" : "B/1", 1f, 0f, 0, f.currentMana, f.themeColor);

            // Slot 1: Heavy Attack
            float heavyRem = (1f - f.HeavyCooldownProgress) * f.heavyAttackCooldown;
            DrawLoLSlot(new Rect(startX + (slotSize + gap) * 1, slotY, slotSize, slotSize),
                weapIcon, "MANH", isP1 ? "K" : "N/2", f.HeavyCooldownProgress, heavyRem, 0, f.currentMana, f.themeColor);

            // Slot 2: Skill 1 (Q / U)
            float s1Rem = (1f - f.Skill1CooldownProgress) * f.Skill1Data.cooldown;
            Texture2D s1Icon = CustomGameIcons.GetSkillIcon(f.skill1);
            DrawLoLSlot(new Rect(startX + (slotSize + gap) * 2, slotY, slotSize, slotSize),
                s1Icon, GetSkillIconBadge(f.skill1), isP1 ? "U" : "H/4", f.Skill1CooldownProgress, s1Rem, f.Skill1Data.manaCost, f.currentMana, f.themeColor);

            // Slot 3: Skill 2 (W / I)
            float s2Rem = (1f - f.Skill2CooldownProgress) * f.Skill2Data.cooldown;
            Texture2D s2Icon = CustomGameIcons.GetSkillIcon(f.skill2);
            DrawLoLSlot(new Rect(startX + (slotSize + gap) * 3, slotY, slotSize, slotSize),
                s2Icon, GetSkillIconBadge(f.skill2), isP1 ? "I" : "Y/5", f.Skill2CooldownProgress, s2Rem, f.Skill2Data.manaCost, f.currentMana, f.themeColor);

            // Slot 4: Dash (E / Shift)
            float dashRem = (1f - f.DashCooldownProgress) * f.EffectiveDashCooldown;
            DrawLoLSlot(new Rect(startX + (slotSize + gap) * 4, slotY, slotSize, slotSize),
                CustomGameIcons.SkillBlink, "DASH", isP1 ? "Shift" : "R-Shf", f.DashCooldownProgress, dashRem, 0, f.currentMana, f.themeColor);

            // Slot 5: Block / Parry (R / L)
            float parryRem = (1f - f.ParryCooldownProgress) * f.parryCooldown;
            DrawLoLSlot(new Rect(startX + (slotSize + gap) * 5, slotY, slotSize, slotSize),
                CustomGameIcons.SkillCounter, "PARRY", isP1 ? "L" : "M/3", f.ParryCooldownProgress, parryRem, 0, f.currentMana, f.themeColor);
        }

        private void DrawLoLSlot(Rect rect, Texture2D iconTex, string iconLabel, string keybind, float progress, float remainingSec, int manaCost, float currentMana, Color accentColor)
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

            // Draw Icon Texture if available
            if (iconTex != null)
            {
                float iconSize = 28f;
                Rect iconRect = new Rect(rect.x + (rect.width - iconSize) * 0.5f, rect.y + 4f, iconSize, iconSize);
                GUI.color = (isReady && hasMana) ? Color.white : new Color(0.45f, 0.45f, 0.45f, 0.6f);
                GUI.DrawTexture(iconRect, iconTex, ScaleMode.ScaleToFit);
                GUI.color = Color.white;

                GUIStyle miniLabelStyle = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.LowerCenter,
                    fontSize = 9,
                    fontStyle = FontStyle.Bold,
                    normal = { textColor = (isReady && hasMana) ? Color.white : new Color(0.55f, 0.58f, 0.62f) }
                };
                GUI.Label(new Rect(rect.x, rect.y + rect.height - 15f, rect.width, 14f), iconLabel, miniLabelStyle);
            }
            else
            {
                GUIStyle centerStyle = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.MiddleCenter,
                    fontSize = 10,
                    fontStyle = FontStyle.Bold,
                    normal = { textColor = (isReady && hasMana) ? Color.white : new Color(0.55f, 0.58f, 0.62f) }
                };
                GUI.Label(new Rect(rect.x, rect.y + 6f, rect.width, rect.height - 12f), iconLabel, centerStyle);
            }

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

            GUIStyle headerStyle = new GUIStyle(_titleStyle) { fontSize = 20, fontStyle = FontStyle.BoldAndItalic, normal = { textColor = new Color(1f, 0.88f, 0.30f) } };
            GUI.Label(new Rect(modalRect.x, modalRect.y + 8f, modalRect.width, 30f), "SỔ TAY VÕ HỌC & CẨM NANG CHIẾN THUẬT [F1]", headerStyle);

            GUI.backgroundColor = new Color(0.9f, 0.25f, 0.25f);
            if (GUI.Button(new Rect(modalRect.x + modalRect.width - 96f, modalRect.y + 8f, 84f, 28f), new GUIContent("  ĐÓNG", CustomGameIcons.CloseIcon), new GUIStyle(_buttonStyle) { fontSize = 12 }))
            {
                ProceduralAudio.Play(SoundType.MenuClick, 0.7f);
                showGuidebook = false;
            }
            GUI.backgroundColor = Color.white;

            if (matchState == MatchState.Fighting)
            {
                GUIStyle warnStyle = new GUIStyle(_subStyle) { fontSize = 12, fontStyle = FontStyle.Bold, normal = { textColor = new Color(1f, 0.45f, 0.35f) } };
                GUI.Label(new Rect(modalRect.x, modalRect.y + 36f, modalRect.width, 20f), "Lưu ý: Trận đấu vẫn đang diễn ra theo thời gian thực khi mở Sổ tay!", warnStyle);
            }
            else
            {
                GUIStyle subInfo = new GUIStyle(_subStyle) { fontSize = 12, normal = { textColor = new Color(0.7f, 0.9f, 1f) } };
                GUI.Label(new Rect(modalRect.x, modalRect.y + 36f, modalRect.width, 20f), "Nắm vững cơ chế chiến đấu, 9 vũ khí (4 gốc + 5 Di Sản Elite), 11 tuyệt kỹ và 5 đấu trường PvP!", subInfo);
            }

            GUIContent[] tabContents = {
                new GUIContent("  CƠ CHẾ", CustomGameIcons.GuideLogo),
                new GUIContent("  VŨ KHÍ", CustomGameIcons.KatanaIcon),
                new GUIContent("  KỸ NĂNG", CustomGameIcons.SkillBlink),
                new GUIContent("  MAP ĐẤU", CustomGameIcons.MapIcon)
            };
            float tabY = modalRect.y + 62f;
            float tabW = (modalRect.width - 36f) / 4f;
            for (int t = 0; t < tabContents.Length; t++)
            {
                bool isSel = (_guidebookTab == t);
                GUI.backgroundColor = isSel ? new Color(0.15f, 0.8f, 1f) : new Color(0.20f, 0.24f, 0.30f);
                GUIStyle tStyle = new GUIStyle(GUI.skin.button) { fontSize = 12, fontStyle = isSel ? FontStyle.Bold : FontStyle.Normal };
                if (GUI.Button(new Rect(modalRect.x + 12f + t * (tabW + 4f), tabY, tabW, 32f), tabContents[t], tStyle))
                {
                    _guidebookTab = t;
                    _guideScrollPos = Vector2.zero;
                    ProceduralAudio.Play(SoundType.MenuClick, 0.6f);
                }
            }
            GUI.backgroundColor = Color.white;

            Rect contentRect = new Rect(modalRect.x + 16f, tabY + 40f, modalRect.width - 32f, modalRect.height - 114f);
            GUILayout.BeginArea(contentRect);
            _guideScrollPos = GUILayout.BeginScrollView(_guideScrollPos, false, true);

            GUIStyle hStyle = new GUIStyle(GUI.skin.label) { fontSize = 14, fontStyle = FontStyle.Bold, normal = { textColor = new Color(1f, 0.88f, 0.25f) } };
            GUIStyle bStyle = new GUIStyle(GUI.skin.label) { fontSize = 13, wordWrap = true, normal = { textColor = new Color(0.9f, 0.94f, 0.98f) } };

            if (_guidebookTab == 0)
            {
                GUILayout.Label("BẢNG PHÍM ĐIỀU KHIỂN CHI TIẾT", hStyle);
                GUILayout.Label(
                    "• PLAYER 1 (Bên Trái): Di chuyển [A / D]  |  Nhảy / Nhảy đôi [W hoặc Space]  |  Tụt xuống sàn 1 chiều [S]\n" +
                    "  Đánh thường Combo [J]  |  Đòn mạnh đặc trưng [K]  |  Chiêu 1 [U]  |  Chiêu 2 [I]  |  Lướt 8 hướng [Left-Shift]  |  Đỡ / Parry [L]\n\n" +
                    "• PLAYER 2 (Bên Phải): Di chuyển [← / →]  |  Nhảy / Nhảy đôi [Lên / Num 8]  |  Tụt xuống sàn 1 chiều [Xuống / Num 2]\n" +
                    "  Đánh thường Combo [B hoặc Num 1]  |  Đòn mạnh [N hoặc Num 2]  |  Chiêu 1 [H / Num 4]  |  Chiêu 2 [Y / Num 5]  |  Lướt [Right-Shift / Num 0]  |  Đỡ [M / Num 3]", bStyle);

                GUILayout.Space(8);
                GUILayout.Label("CƠ CHẾ CHIẾN ĐẤU CỐT LÕI", hStyle);
                GUILayout.Label(
                    "1. ĐỠ ĐÒN HOÀN HẢO (PERFECT PARRY - Cửa sổ 0.18 giây, Hồi chiêu 0.25s):\n" +
                    "   Nếu bạn nhấn phím Đỡ [L / M] ngay khoảnh khắc đòn đánh chạm tới (trong 0.18s): Miễn nhiễm 100% sát thương, hồi ngay +22 Mana, +25 Thể lực và làm choáng đối thủ 0.45s!\n" +
                    "2. ĐỠ ĐÒN THƯỜNG (BLOCK): Giữ phím Đỡ giúp giảm 75% sát thương và hồi +10 Mana nhưng tốn 10 Thể lực mỗi đòn chặn (cạn Thể lực sẽ bị PHÁ THỦ!).\n" +
                    "3. THANH THỂ LỰC (STAMINA - Thanh màu Vàng dưới Mana): Mọi đòn đánh và Lướt [Shift] (18 STA) đều tốn Thể lực. Nghỉ tay 0.55s sẽ tự hồi nhanh 24/giây.\n" +
                    "4. LƯỚT VÔ HƯỚNG (360° DASH): Phím [Shift] lướt theo hướng phím đang giữ và bất tử trong 0.22 giây lướt.", bStyle);
            }
            else if (_guidebookTab == 1)
            {
                GUILayout.Label("THÔNG SỐ & TUYỆT KỸ CỦA 9 HỆ VŨ KHÍ (4 MẶC ĐỊNH + 5 DI SẢN ELITE)", hStyle);
                WeaponType[] playableWeapons = FighterCustomization.GetPlayablePvPWeapons();
                foreach (WeaponType wt in playableWeapons)
                {
                    WeaponData wd = WeaponData.GetDefault(wt);
                    string comboStr = string.Join(" → ", wd.comboDamage);
                    string heavyMove = wt switch
                    {
                        WeaponType.Unarmed         => "Đấm Móc Thượng Phong hất tung đối thủ lên trời",
                        WeaponType.Katana          => "Iaijutsu Trảm: Lướt chớp nhoáng 3.5m chém ngang cực mạnh",
                        WeaponType.Spear           => "Thương Phong Luân: Xoay thương 360 độ càn quét phía trước",
                        WeaponType.Ranged          => "Nhảy lùi santo trên không và bắn Đại Tiễn xuyên giáp",
                        WeaponType.WindTome        => "Chưởng Phong Hồi Chuyển đẩy sóng gió tầm xa hất đối thủ",
                        WeaponType.BloodmoonKatana => "Trảm Huyết Nguyệt quét vòng cung đỏ sẫm gây sát thương bùng nổ",
                        WeaponType.ForgeHammer     => "Nện Búa Dung Nham làm rung mặt đất và kích nổ tầng Nhiệt Luyện",
                        WeaponType.CyberLightblade => "Biến hình Đại Kiếm phóng sóng quang năng nổ trễ cực mạnh",
                        WeaponType.CelestialRing   => "Phóng Thiên Luân xoay tròn quay lại cắt xuyên không gian",
                        _                          => "Đòn đánh mạnh đặc trưng"
                    };

                    string groupTag = FighterCustomization.IsEliteUnlockWeapon(wt) ? " [DI SẢN ELITE]" : " [MẶC ĐỊNH]";
                    Color titleCol = FighterCustomization.IsEliteUnlockWeapon(wt) ? new Color(1f, 0.84f, 0.34f) : Color.cyan;
                    string unlockNote = FighterCustomization.IsEliteUnlockWeapon(wt)
                        ? $"\n   • Nguồn mở khóa (Story Mode): {StoryProgressManager.GetUnlockRequirementText(wt)} (Mở sẵn trong Đấu Tự Do, Training & Online PvP)"
                        : "";

                    GUILayout.Label($"• {wd.vietnameseTitle.ToUpper()}{groupTag}", new GUIStyle(hStyle) { normal = { textColor = titleCol } });
                    GUILayout.Label(
                        $"   • Tầm đánh: {wd.attackRange}m   |   Tốc độ ra đòn: {wd.attackSpeed}s   |   Thể lực: {wd.normalStaminaCost:F0} / {wd.heavyStaminaCost:F0} STA   |   Hồi Mana: +{wd.manaGainOnHit} MP\n" +
                        $"   • Sát thương chuỗi Combo [J]: [{comboStr}]   |   Sát thương đòn Mạnh [K]: {wd.heavyDamage} DMG (Hồi chiêu: {wd.heavyCooldown:0.1}s)\n" +
                        $"   • Đòn Mạnh Đặc Trưng [K]: {heavyMove}\n" +
                        $"   • Mô tả: {wd.description}{unlockNote}", bStyle);
                    GUILayout.Space(6);
                }
            }
            else if (_guidebookTab == 2)
            {
                GUILayout.Label("BẢNG PHÂN TÍCH SỨC MẠNH 11 TUYỆT KỸ (6 MẶC ĐỊNH + 5 DI SẢN ELITE)", hStyle);
                SkillId[] playableSkills = FighterCustomization.GetPlayablePvPSkills();
                foreach (SkillId sid in playableSkills)
                {
                    SkillData sd = SkillData.GetDefault(sid);
                    string groupTag = FighterCustomization.IsEliteUnlockSkill(sid) ? " [DI SẢN ELITE]" : " [MẶC ĐỊNH]";
                    Color titleCol = FighterCustomization.IsEliteUnlockSkill(sid) ? new Color(1f, 0.72f, 0.32f) : new Color(1f, 0.85f, 0.3f);
                    string unlockNote = FighterCustomization.IsEliteUnlockSkill(sid)
                        ? $"\n   • Nguồn mở khóa (Story Mode): {StoryProgressManager.GetUnlockRequirementText(sid)} (Mở sẵn trong Đấu Tự Do, Training & Online PvP)"
                        : "";
                    GUILayout.Label($"• {sd.vietnameseTitle} ({sd.skillName}){groupTag}", new GUIStyle(hStyle) { normal = { textColor = titleCol } });
                    GUILayout.Label(
                        $"   • Sát thương: {sd.damage} DMG   |   Tiêu hao: {sd.manaCost} Mana   |   Hồi chiêu: {sd.cooldown}s   |   Thời gian niệm: {sd.castTime}s\n" +
                        $"   • Tác dụng & Chiến thuật: {sd.description}{unlockNote}", bStyle);
                    GUILayout.Space(6);
                }
            }
            else if (_guidebookTab == 3)
            {
                GUILayout.Label("CƠ CHẾ BỎ PHIẾU BẢN ĐỒ (50/50 RANDOM MAP VOTE)", hStyle);
                GUILayout.Label(
                    "• Trước trận đấu, cả P1 và P2 đều có quyền chọn 1 trong 5 Đấu Trường.\n" +
                    "• Nếu 2 người chọn CÙNG 1 MAP: Trận đấu sẽ diễn ra ngay tại đấu trường đồng thuận đó (100%).\n" +
                    "• Nếu 2 người chọn 2 MAP KHÁC NHAU: Hệ thống sẽ tung đồng xu xác suất 50% / 50% công bằng để chọn ngẫu nhiên 1 trong 2 bản đồ!\n" +
                    "• Mọi bục nhảy trên cả 5 bản đồ đều là Sàn 1 Chiều (One-Way Platform): Nhảy xuyên từ dưới lên và nhấn [S] hoặc [Mũi tên Xuống] để tụt nhanh xuống dưới.", bStyle);

                GUILayout.Space(8);
                GUILayout.Label("DANH SÁCH 5 ĐẤU TRƯỜNG & CƠ CHẾ ĐẶC TRƯNG", hStyle);
                ArenaType[] playableArenas = FighterCustomization.GetPlayablePvPArenas();
                for (int m = 0; m < playableArenas.Length; m++)
                {
                    ArenaType at = playableArenas[m];
                    GUILayout.Label($"• {m + 1}. {FighterCustomization.GetArenaTitle(at).ToUpper()}", new GUIStyle(hStyle) { normal = { textColor = new Color(0.35f, 0.95f, 1f) } });
                    GUILayout.Label($"   • {FighterCustomization.GetArenaDescription(at)}", bStyle);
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
            GUI.Label(new Rect(boxRect.x, boxRect.y + 130f, boxRect.width, 24f), "[!] ĐANG CHỜ VÀO TRẬN - CÁC ĐẤU THỦ ĐANG VÀO THẾ SẴN SÀNG [!]", new GUIStyle(_subStyle) { fontSize = 11, fontStyle = FontStyle.Bold, normal = { textColor = new Color(1f, 0.85f, 0.25f) } });
        }

        private void DrawArenaBuffBadge(Rect rect, string text, Color accent, bool alignRight)
        {
            GUI.DrawTexture(rect, _lolHudBgTex);
            DrawNeonBorder(rect, new Color(accent.r, accent.g, accent.b, 0.85f), 1.5f);
            GUIStyle badgeStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = alignRight ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft,
                fontSize = 10,
                fontStyle = FontStyle.Bold,
                normal = { textColor = Color.Lerp(accent, Color.white, 0.35f) }
            };
            GUI.Label(new Rect(rect.x + 6f, rect.y, rect.width - 12f, rect.height), text, badgeStyle);
        }

        private void DrawTrainingQuickBar(float centerX, float y)
        {
            float barW = 342f;
            float barH = 24f;
            Rect barRect = new Rect(centerX - barW * 0.5f, y, barW, barH);
            GUI.DrawTexture(barRect, _lolHudBgTex);
            DrawNeonBorder(barRect, new Color(0.75f, 0.42f, 1f, 0.72f), 1.2f);

            string botLabel = trainingBotMode == TrainingBotMode.Dummy
                ? "BOT: ĐỨNG YÊN"
                : (trainingBotMode == TrainingBotMode.AutoBlock ? "BOT: TỰ ĐỠ" : "BOT: ĐÁNH TRẢ");

            GUIStyle miniBtn = new GUIStyle(GUI.skin.button) { fontSize = 10, fontStyle = FontStyle.Bold };

            GUI.backgroundColor = new Color(0.42f, 0.28f, 0.72f, 0.95f);
            if (GUI.Button(new Rect(barRect.x + 4f, barRect.y + 2f, 122f, 20f), botLabel, miniBtn))
            {
                ProceduralAudio.Play(SoundType.MenuClick, 0.7f);
                trainingBotMode = (TrainingBotMode)(((int)trainingBotMode + 1) % 3);
            }

            GUI.backgroundColor = new Color(0.20f, 0.54f, 0.82f, 0.95f);
            if (GUI.Button(new Rect(barRect.x + 130f, barRect.y + 2f, 104f, 20f), "RESET VỊ TRÍ", miniBtn))
            {
                ProceduralAudio.Play(SoundType.MenuClick, 0.7f);
                ClearStrayProjectiles();
                if (GameManager.Instance != null && GameManager.Instance.gameCamera != null)
                {
                    GameManager.Instance.gameCamera.ResetCamera();
                }
                if (p1 != null) { p1.ResetForRound(new Vector3(-5.5f, -3.35f, 0)); p1.SetFacing(1); }
                if (p2 != null) { p2.ResetForRound(new Vector3(5.5f, -3.35f, 0)); p2.SetFacing(-1); }
            }

            GUI.backgroundColor = new Color(0.18f, 0.68f, 0.45f, 0.95f);
            if (GUI.Button(new Rect(barRect.x + 238f, barRect.y + 2f, 100f, 20f), "ĐỔI BẢN ĐỒ", miniBtn))
            {
                ProceduralAudio.Play(SoundType.MenuClick, 0.7f);
                ClearStrayProjectiles();
                ArenaType[] pvpArenas = FighterCustomization.GetPlayablePvPArenas();
                int curIdx = Array.IndexOf(pvpArenas, activeMatchArena);
                activeMatchArena = pvpArenas[(curIdx + 1) % pvpArenas.Length];
                p1SelectedArena = activeMatchArena;
                if (Arena.ArenaBuilder.Instance != null)
                {
                    Arena.ArenaBuilder.Instance.RebuildArena(activeMatchArena);
                }
                if (GameManager.Instance != null && GameManager.Instance.gameCamera != null)
                {
                    GameManager.Instance.gameCamera.ResetCamera();
                }
                if (p1 != null) { p1.ResetForRound(new Vector3(-5.5f, -3.35f, 0)); p1.SetFacing(1); }
                if (p2 != null) { p2.ResetForRound(new Vector3(5.5f, -3.35f, 0)); p2.SetFacing(-1); }
            }
            GUI.backgroundColor = Color.white;
        }

        private void DrawMatchOverScreen()
        {
            if (Raid.BossRaidManager.IsRaidActiveGlobal)
            {
                DrawBossRaidMatchOverScreen();
                return;
            }

            float w = Screen.width;
            float h = Screen.height;

            GUI.DrawTexture(new Rect(0, 0, w, h), _pauseBackdropTex);

            float modalW = Mathf.Min(w * 0.68f, 600f);
            float modalH = Mathf.Min(h - 24f, 470f);
            Rect modalRect = new Rect((w - modalW) * 0.5f, (h - modalH) * 0.5f, modalW, modalH);

            GUI.DrawTexture(modalRect, _darkTex);

            bool p1Won = p1RoundWins >= p2RoundWins;
            Color winColor = p1Won
                ? (p1 != null ? p1.themeColor : Color.cyan)
                : (p2 != null ? p2.themeColor : new Color(1f, 0.25f, 0.35f));

            DrawNeonBorder(modalRect, winColor, 3f);

            float curY = modalRect.y + 18f;
            string headerText = p1Won ? "🏆 CHIẾN THẮNG! PLAYER 1 VÔ ĐỊCH!" : "🏆 CHIẾN THẮNG! PLAYER 2 VÔ ĐỊCH!";
            GUI.Label(new Rect(modalRect.x, curY, modalRect.width, 36f), headerText, new GUIStyle(_titleStyle) { fontSize = 24, normal = { textColor = winColor } });
            curY += 34f;

            int mapIdx = (int)activeMatchArena % FighterCustomization.ArenaTitles.Length;
            GUI.Label(
                new Rect(modalRect.x, curY, modalRect.width, 22f),
                $"TỈ SỐ CHUNG CUỘC:  P1  {p1RoundWins}  -  {p2RoundWins}  P2   |   🗺️ {FighterCustomization.ArenaTitles[mapIdx]}",
                new GUIStyle(_subStyle) { fontSize = 13, fontStyle = FontStyle.Bold, normal = { textColor = new Color(1f, 0.88f, 0.35f) } }
            );
            curY += 32f;

            Rect statBox = new Rect(modalRect.x + 24f, curY, modalRect.width - 48f, 178f);
            GUI.DrawTexture(statBox, _pauseSnapBgTex);
            DrawNeonBorder(statBox, new Color(1f, 0.82f, 0.28f, 0.5f), 1.5f);

            float colW = statBox.width / 3f;
            float rowY = statBox.y + 12f;

            GUIStyle colHeadP1 = new GUIStyle(_titleStyle) { fontSize = 15, normal = { textColor = p1 != null ? p1.themeColor : Color.cyan } };
            GUIStyle colHeadMid = new GUIStyle(_titleStyle) { fontSize = 14, normal = { textColor = new Color(1f, 0.88f, 0.35f) } };
            GUIStyle colHeadP2 = new GUIStyle(_titleStyle) { fontSize = 15, normal = { textColor = p2 != null ? p2.themeColor : Color.red } };

            GUI.Label(new Rect(statBox.x, rowY, colW, 24f), "PLAYER 1", colHeadP1);
            GUI.Label(new Rect(statBox.x + colW, rowY, colW, 24f), "CHỈ SỐ TRẬN ĐẤU", colHeadMid);
            GUI.Label(new Rect(statBox.x + colW * 2f, rowY, colW, 24f), "PLAYER 2", colHeadP2);
            rowY += 34f;

            int d1 = p1 != null ? p1.matchTotalDamageDealt : 0;
            int d2 = p2 != null ? p2.matchTotalDamageDealt : 0;
            int c1 = p1 != null ? p1.matchMaxCombo : 0;
            int c2 = p2 != null ? p2.matchMaxCombo : 0;
            int pr1 = p1 != null ? p1.matchParryCount : 0;
            int pr2 = p2 != null ? p2.matchParryCount : 0;

            DrawStatCompareRow(statBox.x, rowY, colW, $"{d1} DMG", "⚔️ TỔNG SÁT THƯƠNG", $"{d2} DMG", d1 >= d2);
            rowY += 38f;
            DrawStatCompareRow(statBox.x, rowY, colW, $"{c1} HITS", "🔥 COMBO DÀI NHẤT", $"{c2} HITS", c1 >= c2);
            rowY += 38f;
            DrawStatCompareRow(statBox.x, rowY, colW, $"{pr1} LẦN", "🛡️ PERFECT PARRY", $"{pr2} LẦN", pr1 >= pr2);

            curY = statBox.yMax + 20f;
            float btnW = modalRect.width - 70f;
            float btnX = modalRect.x + 35f;

            bool isRemoteClient = ShadowNetworkManager.Instance != null
                && ShadowNetworkManager.Instance.IsNetworkActive
                && ShadowNetworkManager.Instance.CurrentRole == NetworkPlayRole.Client;

            if (isRemoteClient)
            {
                GUI.Label(new Rect(btnX, curY + 8f, btnW, 30f), "⏳ Đang chờ Chủ phòng (Host) quyết định Đấu Lại hoặc Đổi Nhân Vật...", new GUIStyle(_subStyle) { fontSize = 13, fontStyle = FontStyle.Bold, normal = { textColor = new Color(1f, 0.88f, 0.35f) } });
                curY += 54f;

                GUI.backgroundColor = new Color(0.85f, 0.25f, 0.25f);
                if (GUI.Button(new Rect(btnX, curY, btnW, 42f), "⏹️  RỜI PHÒNG & VỀ MENU CHÍNH", _buttonStyle))
                {
                    ProceduralAudio.Play(SoundType.MenuClick, 0.8f);
                    ShadowNetworkManager.Instance.StopMatch();
                    ReturnToMainMenu();
                }
            }
            else
            {
                GUI.backgroundColor = new Color(0.14f, 0.86f, 0.42f);
                if (GUI.Button(new Rect(btnX, curY, btnW, 42f), "⚔️  ĐẤU LẠI NGAY (REMATCH)", _buttonStyle))
                {
                    ProceduralAudio.Play(SoundType.MenuClick, 0.85f);
                    RestartMatch();
                }
                curY += 50f;

                GUI.backgroundColor = new Color(0.85f, 0.52f, 0.18f);
                if (GUI.Button(new Rect(btnX, curY, btnW, 40f), "⚙️  ĐỔI NHÂN VẬT & BẢN ĐỒ (SELECTION)", _buttonStyle))
                {
                    ProceduralAudio.Play(SoundType.MenuClick, 0.8f);
                    ReturnToSelection();
                }
                curY += 48f;

                GUI.backgroundColor = new Color(0.78f, 0.24f, 0.26f);
                if (GUI.Button(new Rect(btnX, curY, btnW, 40f), "🏠  VỀ MENU CHÍNH (MAIN MENU)", _buttonStyle))
                {
                    ProceduralAudio.Play(SoundType.MenuClick, 0.8f);
                    ReturnToMainMenu();
                }
            }
            GUI.backgroundColor = Color.white;
        }

        private void DrawStatCompareRow(float x, float y, float colW, string leftVal, string label, string rightVal, bool leftBetter)
        {
            GUIStyle leftSt = new GUIStyle(_titleStyle) { fontSize = 16, normal = { textColor = leftBetter ? new Color(0.35f, 1f, 0.55f) : Color.white } };
            GUIStyle midSt = new GUIStyle(_subStyle) { fontSize = 12, fontStyle = FontStyle.Bold, normal = { textColor = new Color(0.82f, 0.88f, 0.96f) } };
            GUIStyle rightSt = new GUIStyle(_titleStyle) { fontSize = 16, normal = { textColor = !leftBetter ? new Color(0.35f, 1f, 0.55f) : Color.white } };

            GUI.Label(new Rect(x, y, colW, 28f), leftVal, leftSt);
            GUI.Label(new Rect(x + colW, y, colW, 28f), label, midSt);
            GUI.Label(new Rect(x + colW * 2f, y, colW, 28f), rightVal, rightSt);
        }

        private void DrawPauseMenu()
        {
            float w = Screen.width;
            float h = Screen.height;

            GUI.DrawTexture(new Rect(0, 0, w, h), _pauseBackdropTex);

            float modalW = Mathf.Min(w * 0.55f, 540f);
            float modalH = Mathf.Min(h - 24f, 565f);
            Rect modalRect = new Rect((w - modalW) * 0.5f, (h - modalH) * 0.5f, modalW, modalH);

            GUI.DrawTexture(modalRect, _darkTex);

            GUI.color = new Color(1f, 0.82f, 0.25f, 0.95f);
            GUI.DrawTexture(new Rect(modalRect.x, modalRect.y, modalRect.width, 3f), _whiteTex);
            GUI.DrawTexture(new Rect(modalRect.x, modalRect.y + modalRect.height - 3f, modalRect.width, 3f), _whiteTex);
            GUI.DrawTexture(new Rect(modalRect.x, modalRect.y, 3f, modalRect.height), _whiteTex);
            GUI.DrawTexture(new Rect(modalRect.x + modalRect.width - 3f, modalRect.y, 3f, modalRect.height), _whiteTex);
            GUI.color = Color.white;

            float curY = modalRect.y + 18f;
            bool waitingReplacement = ShadowNetworkManager.Instance != null && ShadowNetworkManager.Instance.isNetworkPausedForReplacement;
            GUI.Label(new Rect(modalRect.x, curY, modalRect.width, 34f), "⏸️ TRẬN ĐẤU ĐANG TẠM DỪNG (PAUSED)", new GUIStyle(_titleStyle) { fontSize = 22, fontStyle = FontStyle.Bold, normal = { textColor = new Color(1f, 0.85f, 0.2f) } });
            curY += 32f;
            string pauseSub = waitingReplacement && !string.IsNullOrEmpty(ShadowNetworkManager.Instance.networkPauseReason)
                ? ShadowNetworkManager.Instance.networkPauseReason
                : "MỌI HOẠT ĐỘNG VÀ ĐÒN ĐÁNH ĐÃ ĐỨNG YÊN";
            GUI.Label(new Rect(modalRect.x + 12f, curY, modalRect.width - 24f, 24f), pauseSub, new GUIStyle(_subStyle) { fontSize = 11, fontStyle = FontStyle.Bold, normal = { textColor = waitingReplacement ? new Color(1f, 0.72f, 0.28f) : new Color(0.7f, 0.88f, 1f) } });

            curY += 26f;

            Rect snapRect = new Rect(modalRect.x + 25f, curY, modalRect.width - 50f, 60f);
            GUI.DrawTexture(snapRect, _pauseSnapBgTex);
            string timeText;
            if (Raid.BossRaidManager.IsRaidActiveGlobal)
            {
                var raid = Raid.BossRaidManager.Instance;
                var bmc = raid.RaidBoss != null ? raid.RaidBoss.bossMechanic : null;
                string bossTitle = GetRaidBossRuntimeTitle(raid, bmc);
                int barsRem = bmc != null ? bmc.raidHpBarsRemaining : 1;
                timeText = $"Boss Raid ({raid.RaidPlayers.Count}P)  |  Còn lại: {Mathf.CeilToInt(raid.MatchTimeRemaining)}s";
                GUI.Label(new Rect(snapRect.x + 10f, snapRect.y + 6f, snapRect.width - 20f, 22f), $"Đấu Trường: {timeText}", EditorBoldLabel());
                string bossHpInfo = raid.RaidBoss != null ? $"{raid.RaidBoss.currentHealth}/{raid.RaidBoss.maxHealth} (×{barsRem})" : "N/A";
                GUI.Label(new Rect(snapRect.x + 10f, snapRect.y + 30f, snapRect.width - 20f, 22f), $"Đội: {raid.CountAliveNonDownedPlayers()}/{raid.RaidPlayers.Count} còn đứng   vs   {bossTitle}: {bossHpInfo}", _subStyle);
            }
            else
            {
                if (isTrainingMode)
                {
                    timeText = "Chế độ Luyện Tập (∞)";
                }
                else if (isStoryModeMatch && activeStoryStage != null)
                {
                    string phaseLbl = (activeStoryStage.isMultiPhaseBoss && p2 != null && p2.bossMechanic != null && p2.bossMechanic.currentBossPhase >= 2) ? " • Phase 2" : "";
                    timeText = $"Màn {activeStoryStage.stageNumber}/{StoryDatabase.TOTAL_STAGES}{phaseLbl}  |  Còn lại: {Mathf.CeilToInt(matchTimer)}s";
                }
                else
                {
                    timeText = $"Round {currentRound}  |  Thời gian còn lại: {Mathf.CeilToInt(matchTimer)}s";
                }
                GUI.Label(new Rect(snapRect.x + 10f, snapRect.y + 6f, snapRect.width - 20f, 22f), $"Đấu Trường: {timeText}", EditorBoldLabel());
                string p1HpStr = p1 != null ? $"{p1.currentHealth}/{p1.maxHealth} HP" : "N/A";
                string p2HpStr = p2 != null ? $"{p2.currentHealth}/{p2.maxHealth} HP" : "N/A";
                string leftLbl = isStoryModeMatch ? "Bạn" : "P1";
                string rightLbl = (isStoryModeMatch && activeStoryStage != null)
                    ? ((p2 != null && !string.IsNullOrEmpty(p2.fighterName)) ? p2.fighterName : activeStoryStage.enemyName)
                    : "P2";
                GUI.Label(new Rect(snapRect.x + 10f, snapRect.y + 30f, snapRect.width - 20f, 22f), $"{leftLbl}: {p1HpStr}   vs   {rightLbl}: {p2HpStr}", _subStyle);
            }

            curY += 70f;

            Rect audioRect = new Rect(modalRect.x + 25f, curY, modalRect.width - 50f, 78f);
            GUI.DrawTexture(audioRect, _pauseSnapBgTex);
            DrawNeonBorder(audioRect, new Color(0.35f, 0.78f, 1f, 0.45f), 1f);

            GUI.backgroundColor = ProceduralAudio.IsMuted ? new Color(0.85f, 0.25f, 0.25f) : new Color(0.18f, 0.72f, 0.48f);
            string muteLabel = ProceduralAudio.IsMuted ? "🔇 TẮT TIẾNG" : "🔊 ÂM THANH: BẬT";
            if (GUI.Button(new Rect(audioRect.x + 10f, audioRect.y + 8f, 145f, 24f), muteLabel, new GUIStyle(GUI.skin.button) { fontSize = 11, fontStyle = FontStyle.Bold }))
            {
                ProceduralAudio.ToggleMute();
                ProceduralAudio.Play(SoundType.MenuClick, 0.7f);
            }
            GUI.backgroundColor = Color.white;

            GUIStyle volLbl = new GUIStyle(GUI.skin.label) { fontSize = 11, fontStyle = FontStyle.Bold, normal = { textColor = new Color(0.85f, 0.92f, 1f) } };
            float sliderX = audioRect.x + 168f;
            float sliderW = audioRect.width - 182f;

            GUI.Label(new Rect(sliderX, audioRect.y + 6f, 110f, 18f), $"SFX: {Mathf.RoundToInt(ProceduralAudio.SfxVolume * 100f)}%", volLbl);
            float newSfx = GUI.HorizontalSlider(new Rect(sliderX + 74f, audioRect.y + 10f, sliderW - 74f, 16f), ProceduralAudio.SfxVolume, 0f, 1f);
            if (Mathf.Abs(newSfx - ProceduralAudio.SfxVolume) > 0.005f)
            {
                ProceduralAudio.SetSfxVolume(newSfx);
            }

            GUI.Label(new Rect(sliderX, audioRect.y + 42f, 110f, 18f), $"BGM: {Mathf.RoundToInt(ProceduralAudio.BgmVolume * 100f)}%", volLbl);
            float newBgm = GUI.HorizontalSlider(new Rect(sliderX + 74f, audioRect.y + 46f, sliderW - 74f, 16f), ProceduralAudio.BgmVolume, 0f, 1f);
            if (Mathf.Abs(newBgm - ProceduralAudio.BgmVolume) > 0.005f)
            {
                ProceduralAudio.SetBgmVolume(newBgm);
            }

            GUI.Label(new Rect(audioRect.x + 12f, audioRect.y + 42f, 145f, 22f), "🎵 Điều chỉnh âm lượng", new GUIStyle(GUI.skin.label) { fontSize = 11, normal = { textColor = new Color(0.68f, 0.75f, 0.85f) } });

            curY += 90f;

            float btnW = modalRect.width - 70f;
            float btnH = 40f;
            float btnX = modalRect.x + 35f;

            GUI.enabled = !waitingReplacement;
            GUI.backgroundColor = new Color(0.2f, 0.85f, 0.45f);
            if (GUI.Button(new Rect(btnX, curY, btnW, btnH), new GUIContent("  TIẾP TỤC CHIẾN ĐẤU (RESUME)", CustomGameIcons.PlayIcon), _buttonStyle))
            {
                ProceduralAudio.Play(SoundType.MenuClick, 0.8f);
                if (GameManager.Instance != null)
                {
                    GameManager.Instance.ResumeGame();
                }
            }
            curY += 48f;

            GUI.backgroundColor = new Color(0.3f, 0.65f, 1f);
            if (GUI.Button(new Rect(btnX, curY, btnW, btnH), new GUIContent("  ĐẤU LẠI VÁN NÀY (RESTART ROUND)", CustomGameIcons.RestartIcon), _buttonStyle))
            {
                ProceduralAudio.Play(SoundType.MenuClick, 0.8f);
                RestartCurrentRound();
            }
            curY += 48f;

            GUI.backgroundColor = new Color(0.85f, 0.52f, 0.2f);
            if (GUI.Button(new Rect(btnX, curY, btnW, btnH), new GUIContent("  ĐỔI VŨ KHÍ & CHIÊU THỨC", CustomGameIcons.SettingsIcon), _buttonStyle))
            {
                ProceduralAudio.Play(SoundType.MenuClick, 0.8f);
                ReturnToSelection();
            }
            curY += 48f;

            GUI.backgroundColor = new Color(0.85f, 0.25f, 0.25f);
            if (GUI.Button(new Rect(btnX, curY, btnW, btnH), new GUIContent("  VỀ MENU CHÍNH (MAIN MENU)", CustomGameIcons.HomeIcon), _buttonStyle))
            {
                ProceduralAudio.Play(SoundType.MenuClick, 0.8f);
                ReturnToMainMenu();
            }

            GUI.enabled = true;
            GUI.backgroundColor = Color.white;

            GUI.Label(new Rect(modalRect.x, modalRect.y + modalRect.height - 26f, modalRect.width, 22f), "Nhấn phím [ESC] hoặc [P] trên bàn phím để tiếp tục ngay", new GUIStyle(_subStyle) { fontSize = 11, normal = { textColor = new Color(0.7f, 0.7f, 0.7f) } });
        }

        public void RestartCurrentRound()
        {
            if (GameManager.Instance != null && GameManager.Instance.IsPaused)
            {
                GameManager.Instance.ResumeGame();
            }
            if (Raid.BossRaidManager.IsRaidActiveGlobal)
            {
                RestartBossRaidMatch();
                return;
            }
            if (isStoryModeMatch && activeStoryStage != null)
            {
                LaunchStoryStageBattle(activeStoryStage);
                return;
            }
            if (isTrainingMode)
            {
                StartTrainingMode();
            }
            else
            {
                StartDuel();
            }
        }

        public void ClearStrayProjectiles()
        {
            BloodmoonHomingSword.ClearAllSwords();
            ForgeLavaZone.ClearAllZones();
            CyberWaveProjectile.ClearAll();
            CyberVanguardController.ClearAll();
            StoryTargetRegistry.ClearAllElite5Entities();
            StoryTargetRegistry.ClearAllFinalBossEntities();
            ShadowVFXManager.ClearAllBattleDebris();
            var projs = UnityEngine.Object.FindObjectsByType<Combat.CombatProjectile>(FindObjectsInactive.Include);
            for (int i = 0; i < projs.Length; i++)
            {
                if (projs[i] != null && projs[i].gameObject != null)
                {
                    Destroy(projs[i].gameObject);
                }
            }
        }

        public void ResetArenaAndPositions()
        {
            ClearStrayProjectiles();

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

            if (Arena.ArenaBuilder.Instance != null)
            {
                Arena.ArenaBuilder.Instance.RebuildArena(activeMatchArena);
            }

            if (GameManager.Instance != null && GameManager.Instance.gameCamera != null)
            {
                GameManager.Instance.gameCamera.ResetCamera();
            }

            ApplyPreviewToFighters(false);
        }

        public void EndMatchAndReset(bool broadcastNetwork = true)
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.CancelPendingRoundEnd();
                if (GameManager.Instance.IsPaused) GameManager.Instance.ResumeGame();
            }

            if (_countdownCoroutine != null)
            {
                StopCoroutine(_countdownCoroutine);
                _countdownCoroutine = null;
            }

            matchState = MatchState.Selection;
            isStoryModeMatch = false;
            activeStoryStage = null;
            CloseStoryModal();
            RestoreStandardFighterDefaults();
            if (FighterCustomization.IsStoryOnlyArena(activeMatchArena))
            {
                activeMatchArena = FighterCustomization.IsPlayablePvPArena(p1SelectedArena) ? p1SelectedArena : ArenaType.CyberCity;
            }
            p1RoundWins = 0;
            p2RoundWins = 0;
            currentRound = 1;
            matchTimer = 99f;
            introMainText = "";
            introSubText = "";

            if (ShadowNetworkManager.Instance != null && ShadowNetworkManager.Instance.IsNetworkActive)
            {
                currentMenuMode = GameMenuMode.OnlineSetup;
            }
            else if (currentMenuMode == GameMenuMode.MainMenu)
            {
                currentMenuMode = GameMenuMode.OfflineSetup;
            }

            ResetArenaAndPositions();

            if (broadcastNetwork && ShadowNetworkManager.Instance != null && ShadowNetworkManager.Instance.CurrentRole == NetworkPlayRole.Host)
            {
                ShadowNetworkManager.Instance.SendMatchStateToAll();
            }
        }

        public void ReturnToMainMenu()
        {
            if (Raid.BossRaidManager.IsRaidActiveGlobal)
            {
                ReturnFromBossRaidToMainMenu();
                return;
            }
            if (GameManager.Instance != null)
            {
                GameManager.Instance.CancelPendingRoundEnd();
                if (GameManager.Instance.IsPaused) GameManager.Instance.ResumeGame();
            }
            if (_countdownCoroutine != null)
            {
                StopCoroutine(_countdownCoroutine);
                _countdownCoroutine = null;
            }
            isTrainingMode = false;
            isStoryModeMatch = false;
            activeStoryStage = null;
            CloseStoryModal();
            RestoreStandardFighterDefaults();
            if (FighterCustomization.IsStoryOnlyArena(activeMatchArena))
            {
                activeMatchArena = FighterCustomization.IsPlayablePvPArena(p1SelectedArena) ? p1SelectedArena : ArenaType.CyberCity;
            }
            introMainText = "";
            introSubText = "";
            _bannerText = "";
            _bannerTimer = 0f;
            matchState = MatchState.Selection;
            currentMenuMode = GameMenuMode.MainMenu;
            p1RoundWins = 0;
            p2RoundWins = 0;
            currentRound = 1;
            matchTimer = 99f;

            ResetArenaAndPositions();

            if (ShadowNetworkManager.Instance != null && ShadowNetworkManager.Instance.CurrentRole == NetworkPlayRole.Host)
            {
                ShadowNetworkManager.Instance.SendMatchStateToAll();
            }
        }

        public void ReturnToSelection()
        {
            if (Raid.BossRaidManager.IsRaidActiveGlobal)
            {
                ReturnFromBossRaidToLobby();
                return;
            }
            if (GameManager.Instance != null)
            {
                GameManager.Instance.CancelPendingRoundEnd();
                if (GameManager.Instance.IsPaused) GameManager.Instance.ResumeGame();
            }
            if (_countdownCoroutine != null)
            {
                StopCoroutine(_countdownCoroutine);
                _countdownCoroutine = null;
            }
            isTrainingMode = false;
            bool wasStory = isStoryModeMatch;
            isStoryModeMatch = false;
            activeStoryStage = null;
            CloseStoryModal();
            RestoreStandardFighterDefaults();
            if (FighterCustomization.IsStoryOnlyArena(activeMatchArena))
            {
                activeMatchArena = FighterCustomization.IsPlayablePvPArena(p1SelectedArena) ? p1SelectedArena : ArenaType.CyberCity;
            }
            introMainText = "";
            introSubText = "";
            _bannerText = "";
            _bannerTimer = 0f;
            matchState = MatchState.Selection;
            p1RoundWins = 0;
            p2RoundWins = 0;
            currentRound = 1;
            matchTimer = 99f;

            if (ShadowNetworkManager.Instance != null && ShadowNetworkManager.Instance.IsNetworkActive)
            {
                currentMenuMode = GameMenuMode.OnlineSetup;
            }
            else if (wasStory)
            {
                currentMenuMode = GameMenuMode.StoryModeSetup;
            }
            else if (currentMenuMode == GameMenuMode.MainMenu)
            {
                currentMenuMode = GameMenuMode.OfflineSetup;
            }

            ApplyPreviewToFighters();
            ResetArenaAndPositions();
            if (ShadowNetworkManager.Instance != null && ShadowNetworkManager.Instance.CurrentRole == NetworkPlayRole.Host)
            {
                ShadowNetworkManager.Instance.SendMatchStateToAll();
            }
        }

        public void RestartMatch()
        {
            if (GameManager.Instance != null && GameManager.Instance.IsPaused)
            {
                GameManager.Instance.ResumeGame();
            }
            if (Raid.BossRaidManager.IsRaidActiveGlobal)
            {
                RestartBossRaidMatch();
                return;
            }
            if (isStoryModeMatch && activeStoryStage != null)
            {
                LaunchStoryStageBattle(activeStoryStage);
                return;
            }
            if (isTrainingMode)
            {
                StartTrainingMode();
                return;
            }
            currentRound = 1;
            p1RoundWins = 0;
            p2RoundWins = 0;
            matchTimer = 99f;
            ResetArenaAndPositions();
            StartDuel();
        }
    }
}
