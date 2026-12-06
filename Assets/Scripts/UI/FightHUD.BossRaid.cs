using System.Collections.Generic;
using UnityEngine;
using ShadowFight2D.Audio;
using ShadowFight2D.Core;
using ShadowFight2D.Fighters;
using ShadowFight2D.Network;
using ShadowFight2D.Raid;
using ShadowFight2D.Skills;
using ShadowFight2D.Story;
using ShadowFight2D.VFX;
using ShadowFight2D.Weapons;

namespace ShadowFight2D.UI
{
    public partial class FightHUD
    {
        // =========================================================================
        // BOSS RAID LOBBY STATE (1–3P CO-OP + SPECTATORS, REAL-TIME 3-SLOT PREVIEW)
        // =========================================================================
        private enum BossRaidConnectTab
        {
            Solo1P = 0,
            Steam4P = 1,
            Lan4P = 2
        }

        private BossRaidConnectTab _raidConnectTab = BossRaidConnectTab.Solo1P;
        private bool _raidEnteredFromOnlineHub = false;
        public RaidBossId selectedRaidBossId = RaidBossId.Elite1_GrandBrother;

        private readonly RaidPlayerLoadout[] _raidSoloLoadouts = new RaidPlayerLoadout[BossRaidCatalog.MAX_ACTIVE_FIGHTERS];
        private readonly Vector2[] _raidSlotScrolls = new Vector2[BossRaidCatalog.MAX_ACTIVE_FIGHTERS];
        private bool _raidLobbyInitialized = false;
        private bool _raidJoinAsSpectatorToggle = false;
        private string _raidLanIpInput = "127.0.0.1";
        private string _raidSteamIdInput = "";

        // Dedicated off-stage dummy fighter so Slot 3 renders live via _p3PreviewCam alongside p1 & p2
        private FighterController _raidPreviewDummy3;
        private bool _raidPreviewDirty = true;

        private void EnsureBossRaidLobbyInitialized()
        {
            if (_raidLobbyInitialized) return;
            _raidLobbyInitialized = true;
            for (int i = 0; i < BossRaidCatalog.MAX_ACTIVE_FIGHTERS; i++)
            {
                _raidSoloLoadouts[i] = RaidPlayerLoadout.CreateDefault(i, i == 0 ? "Bạn (Solo)" : $"Slot {i + 1}");
                _raidSoloLoadouts[i].Sanitize();
            }
            _raidLanIpInput = string.IsNullOrWhiteSpace(serverIpInput) ? "127.0.0.1" : serverIpInput;
            _raidSteamIdInput = steamIdInput ?? "";
        }

        public void EnterBossRaidLobbyScreen()
        {
            EnterBossRaidLobbyScreen(IsOnlineRaidRoomActive());
        }

        public void EnterBossRaidLobbyScreen(bool fromOnlineHub)
        {
            EnsureBossRaidLobbyInitialized();
            RestoreStandardFighterDefaults();
            isTrainingMode = false;
            isStoryModeMatch = false;
            _raidEnteredFromOnlineHub = fromOnlineHub || IsOnlineRaidRoomActive();
            if (_raidEnteredFromOnlineHub)
            {
                if (_raidConnectTab == BossRaidConnectTab.Solo1P)
                {
                    _raidConnectTab = BossRaidConnectTab.Steam4P;
                }
            }
            else
            {
                _raidConnectTab = BossRaidConnectTab.Solo1P;
            }
            currentMenuMode = GameMenuMode.BossRaidSetup;
            matchState = MatchState.Selection;
            _raidPreviewDirty = true;
            EnsureRaidPreviewDummy3();
            ApplyBossRaidLobbyPreviews();
        }

        public void LeaveBossRaidLobbyToMainMenu()
        {
            var net = ShadowNetworkManager.Instance;
            if (net != null && net.isBossRaidNetworkSession && net.IsNetworkActive)
            {
                net.StopMatch(leaveSteamLobby: true);
            }
            if (_raidPreviewDummy3 != null)
            {
                _raidPreviewDummy3.gameObject.SetActive(false);
            }
            currentMenuMode = GameMenuMode.MainMenu;
            ApplyPreviewToFighters(false);
        }

        private void EnsureRaidPreviewDummy3()
        {
            if (_raidPreviewDummy3 != null) return;

            GameObject dummyObj = new GameObject("RaidSlot3_PreviewDummy");
            dummyObj.transform.position = new Vector3(120f, -3.35f, 0f);
            _raidPreviewDummy3 = dummyObj.AddComponent<FighterController>();
            _raidPreviewDummy3.playerId = PlayerId.Player3;
            _raidPreviewDummy3.fighterName = "Raid Slot 3 Preview";
            _raidPreviewDummy3.controlType = ControlType.NetworkRemote;
            _raidPreviewDummy3.facingDirection = 1;

            Rigidbody2D rb = dummyObj.GetComponent<Rigidbody2D>();
            if (rb != null)
            {
                rb.bodyType = RigidbodyType2D.Kinematic;
                rb.simulated = false;
            }
            Collider2D col = dummyObj.GetComponent<Collider2D>();
            if (col != null) col.enabled = false;
        }

        private void CleanupBossRaidPreviewRig()
        {
            if (_raidPreviewDummy3 != null)
            {
                if (Application.isPlaying) Destroy(_raidPreviewDummy3.gameObject);
                else DestroyImmediate(_raidPreviewDummy3.gameObject);
                _raidPreviewDummy3 = null;
            }
        }

        private void UpdateBossRaidPreviewCamera(bool inSelection)
        {
            bool showRaid3 = inSelection && currentMenuMode == GameMenuMode.BossRaidSetup;
            if (_p3PreviewCam != null)
            {
                _p3PreviewCam.enabled = showRaid3;
                if (showRaid3 && _raidPreviewDummy3 != null)
                {
                    _p3PreviewCam.transform.position = new Vector3(
                        _raidPreviewDummy3.transform.position.x + 0.15f,
                        _raidPreviewDummy3.transform.position.y + 0.15f,
                        -10f);
                }
            }
            if (_raidPreviewDummy3 != null && _raidPreviewDummy3.gameObject.activeSelf != showRaid3)
            {
                _raidPreviewDummy3.gameObject.SetActive(showRaid3);
            }
        }

        public void ApplyBossRaidLobbyPreviews()
        {
            EnsureBossRaidLobbyInitialized();
            EnsureRaidPreviewDummy3();

            RaidPlayerLoadout s0 = GetDisplaySlotLoadout(0, out bool occ0, out _);
            RaidPlayerLoadout s1 = GetDisplaySlotLoadout(1, out bool occ1, out _);
            RaidPlayerLoadout s2 = GetDisplaySlotLoadout(2, out bool occ2, out _);

            ApplySingleSlotPreview(p1, _p1PreviewCam, s0, occ0);
            ApplySingleSlotPreview(p2, _p2PreviewCam, s1, occ1);
            ApplySingleSlotPreview(_raidPreviewDummy3, _p3PreviewCam, s2, occ2);
            _raidPreviewDirty = false;
        }

        private void ApplySingleSlotPreview(FighterController target, Camera cam, RaidPlayerLoadout loadout, bool occupied)
        {
            loadout.Sanitize();
            Color col = FighterCustomization.GetColor(loadout.colorIndex);

            if (target != null && matchState == MatchState.Selection)
            {
                target.transform.localScale = Vector3.one;
                target.ApplyCustomization(occupied ? col : new Color(0.28f, 0.30f, 0.36f), loadout.skin, loadout.colorIndex);
                target.ApplyLoadout(loadout.weapon, loadout.skill1, loadout.skill2);
                target.SetFacing(1);
            }

            if (cam != null)
            {
                cam.backgroundColor = occupied
                    ? new Color(col.r * 0.10f + 0.03f, col.g * 0.10f + 0.04f, col.b * 0.10f + 0.06f, 1f)
                    : new Color(0.04f, 0.045f, 0.06f, 1f);
            }
        }

        private bool IsOnlineRaidRoomActive()
        {
            var net = ShadowNetworkManager.Instance;
            return net != null && net.isBossRaidNetworkSession && net.IsNetworkActive;
        }

        private RaidPlayerLoadout GetDisplaySlotLoadout(int slotIndex, out bool isOccupied, out string ownerName)
        {
            EnsureBossRaidLobbyInitialized();
            var net = ShadowNetworkManager.Instance;

            if (IsOnlineRaidRoomActive())
            {
                RaidLobbyStateMsg snap = net.latestRaidLobbyState;
                if (snap.slots != null && slotIndex >= 0 && slotIndex < snap.slots.Length)
                {
                    RaidSlotStateNet st = snap.slots[slotIndex];
                    isOccupied = st.isOccupied;
                    ownerName = string.IsNullOrEmpty(st.playerName) ? $"Slot {slotIndex + 1}" : st.playerName;
                    var lo = new RaidPlayerLoadout
                    {
                        slotIndex = slotIndex,
                        playerName = ownerName,
                        skin = (SkinType)st.skinType,
                        colorIndex = st.colorIndex,
                        weapon = (WeaponType)st.weaponType,
                        skill1 = (SkillId)st.skill1,
                        skill2 = (SkillId)st.skill2,
                        isReady = st.isReady
                    };
                    lo.Sanitize();
                    return lo;
                }
            }

            // Offline Solo 1P mode: ONLY Slot 0 is occupied (0 AI ally bots!)
            isOccupied = (slotIndex == 0);
            ownerName = isOccupied ? _raidSoloLoadouts[0].playerName : "Trống (Chỉ Co-op Online)";
            RaidPlayerLoadout solo = _raidSoloLoadouts[Mathf.Clamp(slotIndex, 0, BossRaidCatalog.MAX_ACTIVE_FIGHTERS - 1)];
            solo.Sanitize();
            return solo;
        }

        private int GetActiveLobbyFighterCount()
        {
            if (IsOnlineRaidRoomActive())
            {
                var snap = ShadowNetworkManager.Instance.latestRaidLobbyState;
                int count = 0;
                if (snap.slots != null)
                {
                    for (int i = 0; i < snap.slots.Length; i++)
                    {
                        if (snap.slots[i].isOccupied) count++;
                    }
                }
                return Mathf.Clamp(count, 1, BossRaidCatalog.MAX_ACTIVE_FIGHTERS);
            }
            return 1;
        }

        public bool TryStartBossRaidFromLobby()
        {
            EnsureBossRaidLobbyInitialized();
            var net = ShadowNetworkManager.Instance;

            if (IsOnlineRaidRoomActive())
            {
                if (net.CurrentRole != NetworkPlayRole.Host)
                {
                    ShowBanner("[RAID] CHỈ CHỦ PHÒNG (HOST) MỚI CÓ THỂ BẮT ĐẦU TRẬN ĐẤU!", 3f);
                    return false;
                }
                showGuidebook = false;
                if (_raidPreviewDummy3 != null) _raidPreviewDummy3.gameObject.SetActive(false);
                return net.HostStartNetworkRaidMatch();
            }

            // Offline Solo 1P Boss Raid (100% original Story Boss scale, 0 AI ally bots)
            showGuidebook = false;
            if (_raidPreviewDummy3 != null) _raidPreviewDummy3.gameObject.SetActive(false);
            RaidPlayerLoadout soloHero = _raidSoloLoadouts[0];
            soloHero.slotIndex = 0;
            soloHero.Sanitize();

            if (BossRaidCatalog.IsBossSealed(selectedRaidBossId))
            {
                selectedRaidBossId = RaidBossId.Elite1_GrandBrother;
                ShowBanner("🔒 BOSS CUỐI ĐANG ĐƯỢC PHONG ẤN — HẸN GẶP TẠI NGÀY THUYẾT TRÌNH!", 2.8f);
                return false;
            }

            bool started = BossRaidManager.EnsureInitialized().StartRaidMatch(
                selectedRaidBossId,
                new RaidPlayerLoadout[] { soloHero },
                localSlotIndex: 0,
                isNetworkClient: false
            );

            if (started)
            {
                matchState = MatchState.Fighting;
                matchTimer = BossRaidManager.Instance.MatchTimeRemaining;
                ShowBanner($"⚔️ BOSS RAID SOLO — {BossRaidCatalog.GetBoss(selectedRaidBossId).raidDisplayName.ToUpper()}!", 2.8f);
            }
            return started;
        }

        // =========================================================================
        // MAIN BOSS RAID SETUP SCREEN (RESPONSIVE 3-SCREEN REAL-TIME LOBBY)
        // =========================================================================

        private void DrawBossRaidSetupScreen()
        {
            EnsureBossRaidLobbyInitialized();
            if (_raidPreviewDirty || IsOnlineRaidRoomActive())
            {
                ApplyBossRaidLobbyPreviews();
            }

            float w = Screen.width;
            float h = Screen.height;
            GUI.DrawTexture(new Rect(0, 0, w, h), _darkTex);

            var net = ShadowNetworkManager.Instance;
            bool inOnlineRoom = IsOnlineRaidRoomActive();
            if (inOnlineRoom)
            {
                selectedRaidBossId = net.raidSelectedBossId;
            }

            // 1. Contextual Hub Header: Online Hub (2 Tabs) vs Offline Hub (3 Tabs)
            float pad = Mathf.Clamp(w * 0.012f, 8f, 16f);
            bool onlineContext = _raidEnteredFromOnlineHub || inOnlineRoom;
            if (onlineContext)
            {
                DrawOnlineHubHeader(isRaidTab: true);
            }
            else
            {
                DrawOfflineHubHeader(activeOfflineTab: 2);
            }

            // 2. Connection Bar (Online 4P Steam/LAN) OR Sleek Solo 1P Info Bar (Offline)
            float connBarY = 48f;
            float connBarH;
            if (onlineContext)
            {
                connBarH = 68f;
                DrawBossRaidConnectionBar(new Rect(pad, connBarY, w - pad * 2f, connBarH));
            }
            else
            {
                connBarH = 38f;
                DrawBossRaidSoloBanner(new Rect(pad, connBarY, w - pad * 2f, connBarH));
            }

            // 3. 6 Raid Boss Selector + Live Scaling Preview Strip
            float bossBarY = connBarY + connBarH + 6f;
            float bossBarH = 74f;
            DrawBossRaidBossPickerStrip(new Rect(pad, bossBarY, w - pad * 2f, bossBarH));

            // 4. 3 Real-Time Character Cards (Slot 1 | Slot 2 | Slot 3)
            float bottomH = 52f;
            float specBarH = 26f;
            float cardsY = bossBarY + bossBarH + 6f;
            float cardsH = Mathf.Max(220f, h - cardsY - specBarH - bottomH - 14f);
            float cardGap = Mathf.Clamp(w * 0.01f, 8f, 14f);
            float cardW = (w - pad * 2f - cardGap * 2f) / 3f;

            for (int slot = 0; slot < BossRaidCatalog.MAX_ACTIVE_FIGHTERS; slot++)
            {
                Rect cardRect = new Rect(pad + slot * (cardW + cardGap), cardsY, cardW, cardsH);
                DrawBossRaidSlotCard(cardRect, slot);
            }

            // 5. Spectators Bar
            float specY = cardsY + cardsH + 4f;
            DrawBossRaidSpectatorStrip(new Rect(pad, specY, w - pad * 2f, specBarH));

            // 6. Bottom Action Bar
            DrawBossRaidBottomBar(new Rect(pad, h - bottomH - 4f, w - pad * 2f, bottomH));
        }

        private void DrawBossRaidSoloBanner(Rect rect)
        {
            GUI.DrawTexture(rect, _netBarBgTex);
            DrawNeonBorder(rect, new Color(1f, 0.45f, 0.24f, 0.72f), 1.5f);

            float btnW = 240f;
            GUIStyle infoSt = new GUIStyle(EditorBoldLabel())
            {
                fontSize = 12,
                alignment = TextAnchor.MiddleLeft,
                normal = { textColor = new Color(0.76f, 0.94f, 1f) }
            };
            GUI.Label(
                new Rect(rect.x + 12f, rect.y, rect.width - btnW - 28f, rect.height),
                "⚔️ BOSS RAID SOLO (1P OFFLINE) — Boss giữ nguyên 100% kích thước Story gốc • Mở đủ 9 Vũ khí & 11 Chiêu • 0 Bot đồng đội",
                infoSt
            );

            GUI.backgroundColor = new Color(0.16f, 0.72f, 0.92f);
            if (GUI.Button(new Rect(rect.xMax - btnW - 8f, rect.y + 5f, btnW, rect.height - 10f), "🌐 CHUYỂN SANG CO-OP ONLINE 4P →", new GUIStyle(_buttonStyle) { fontSize = 11, fontStyle = FontStyle.Bold }))
            {
                ProceduralAudio.Play(SoundType.MenuClick, 0.8f);
                EnterBossRaidLobbyScreen(fromOnlineHub: true);
            }
            GUI.backgroundColor = Color.white;
        }

        private void DrawBossRaidConnectionBar(Rect rect)
        {
            GUI.DrawTexture(rect, _netBarBgTex);
            DrawNeonBorder(rect, new Color(0.32f, 0.78f, 1f, 0.55f), 1.5f);

            var net = ShadowNetworkManager.Instance;
            var lobby = SteamLobbyManager.Instance;
            bool inOnlineRoom = IsOnlineRaidRoomActive();

            GUILayout.BeginArea(new Rect(rect.x + 8f, rect.y + 4f, rect.width - 16f, rect.height - 8f));

            // Row 1: Tab switcher (Solo 1P / Steam 4P / LAN 4P) + Room summary
            GUILayout.BeginHorizontal();
            GUI.enabled = !inOnlineRoom;
            DrawRaidConnectTabBtn("SOLO 1P", BossRaidConnectTab.Solo1P, new Color(0.24f, 0.78f, 0.96f), 96f);
            DrawRaidConnectTabBtn("STEAM 4P", BossRaidConnectTab.Steam4P, new Color(0.18f, 0.84f, 0.50f), 104f);
            DrawRaidConnectTabBtn("LAN 4P", BossRaidConnectTab.Lan4P, new Color(1f, 0.62f, 0.20f), 96f);
            GUI.enabled = true;

            GUILayout.Space(10f);

            if (inOnlineRoom)
            {
                RaidLobbyStateMsg snap = net.latestRaidLobbyState;
                int fighters = GetActiveLobbyFighterCount();
                int specs = snap.spectators != null ? snap.spectators.Length : 0;
                int total = Mathf.Max(snap.totalRoomMembers, fighters + specs);
                string roleLabel = net.raidLocalAssignedSlot >= 0
                    ? $"BẠN: CHIẾN BINH SLOT {net.raidLocalAssignedSlot + 1}"
                    : "BẠN: KHÁN GIẢ";
                string hostTag = net.CurrentRole == NetworkPlayRole.Host ? "HOST" : $"CLIENT ({net.RoundTripTime:F0}ms)";

                GUI.color = new Color(0.45f, 1f, 0.72f);
                GUILayout.Label($"[{hostTag}] Phòng: {total}/4  |  Đánh chính: {fighters}/3  |  Khán giả: {specs}  |  {roleLabel}",
                    EditorBoldLabel(), GUILayout.ExpandWidth(true));
                GUI.color = Color.white;
            }
            else if (_raidConnectTab == BossRaidConnectTab.Solo1P)
            {
                GUI.color = new Color(0.76f, 0.92f, 1f);
                GUILayout.Label("Chế độ Solo 1P: Chiến đấu 1 mình — Boss giữ nguyên 100% kích thước bản Story gốc, KHÔNG có Bot đồng đội.",
                    EditorBoldLabel(), GUILayout.ExpandWidth(true));
                GUI.color = Color.white;
            }
            else if (_raidConnectTab == BossRaidConnectTab.Steam4P)
            {
                bool steamReady = lobby != null && lobby.IsSteamInitialized;
                GUI.color = steamReady ? new Color(0.45f, 1f, 0.72f) : new Color(1f, 0.68f, 0.28f);
                string steamText = steamReady
                    ? $"STEAM: {lobby.LocalSteamName} (ID: {lobby.LocalSteamId64})"
                    : "STEAM chưa mở — bấm Thử Kết Nối Steam hoặc chuyển sang tab LAN 4P";
                GUILayout.Label(steamText, EditorBoldLabel(), GUILayout.ExpandWidth(true));
                GUI.color = Color.white;

                if (steamReady)
                {
                    GUI.backgroundColor = new Color(0.25f, 0.58f, 0.88f);
                    if (GUILayout.Button("SAO CHÉP ID", GUILayout.Height(24f), GUILayout.Width(100f)))
                    {
                        GUIUtility.systemCopyBuffer = lobby.LocalSteamId64;
                        ShowBanner($"ĐÃ SAO CHÉP STEAM ID64: {lobby.LocalSteamId64}", 3f);
                    }
                    GUI.backgroundColor = Color.white;
                }
                else
                {
                    GUI.backgroundColor = new Color(0.22f, 0.75f, 0.45f);
                    if (GUILayout.Button("THỬ KẾT NỐI STEAM", GUILayout.Height(24f), GUILayout.Width(150f)))
                    {
                        if (lobby != null) lobby.RetrySteamConnection();
                        else SteamManager.RetryInit();
                    }
                    GUI.backgroundColor = Color.white;
                }
            }
            else
            {
                string myIp = ShadowNetworkManager.GetLocalIPv4();
                GUI.color = new Color(1f, 0.85f, 0.48f);
                GUILayout.Label($"Mạng LAN / IP nội bộ — IP máy bạn: {myIp}:7777 (Mở phòng tối đa 4 người: 3 đánh chính + Khán giả)",
                    EditorBoldLabel(), GUILayout.ExpandWidth(true));
                GUI.color = Color.white;

                GUI.backgroundColor = new Color(0.25f, 0.58f, 0.88f);
                if (GUILayout.Button("SAO CHÉP IP", GUILayout.Height(24f), GUILayout.Width(100f)))
                {
                    GUIUtility.systemCopyBuffer = myIp;
                    ShowBanner($"ĐÃ SAO CHÉP IP LAN: {myIp}", 3f);
                }
                GUI.backgroundColor = Color.white;
            }
            GUILayout.EndHorizontal();

            GUILayout.Space(4f);

            // Row 2: Actions (Connect / Create / Invite / Role Switch / Leave)
            GUILayout.BeginHorizontal();
            if (inOnlineRoom)
            {
                // Role Switch button: Fighter <-> Spectator
                bool isSpec = net.raidLocalIsSpectator;
                GUI.backgroundColor = isSpec ? new Color(0.18f, 0.82f, 0.48f) : new Color(0.24f, 0.62f, 0.94f);
                string switchText = isSpec ? "VÀO SLOT ĐÁNH CHÍNH" : "CHUYỂN LÀM KHÁN GIẢ";
                if (GUILayout.Button(switchText, GUILayout.Height(28f), GUILayout.Width(185f)))
                {
                    ProceduralAudio.Play(SoundType.MenuClick, 0.8f);
                    net.RequestRaidRoleSwitch(wantSpectator: !isSpec, preferredSlot: -1);
                }

                if (net.CurrentRole == NetworkPlayRole.Host && net.IsSteamTransportActive && lobby != null && lobby.InLobby)
                {
                    GUI.backgroundColor = new Color(0.24f, 0.78f, 0.55f);
                    if (GUILayout.Button("MỜI BẠN STEAM", GUILayout.Height(28f), GUILayout.Width(145f)))
                    {
                        ProceduralAudio.Play(SoundType.MenuClick, 0.8f);
                        lobby.OpenInviteOverlay();
                    }
                }
                else if (net.CurrentRole == NetworkPlayRole.Host && !net.IsSteamTransportActive)
                {
                    string hostIp = ShadowNetworkManager.GetLocalIPv4();
                    GUI.backgroundColor = new Color(0.28f, 0.60f, 0.90f);
                    if (GUILayout.Button($"SAO CHÉP IP: {hostIp}", GUILayout.Height(28f), GUILayout.Width(195f)))
                    {
                        GUIUtility.systemCopyBuffer = hostIp;
                        ShowBanner($"ĐÃ SAO CHÉP IP PHÒNG RAID LAN: {hostIp}", 3.5f);
                    }
                }

                GUILayout.FlexibleSpace();

                GUI.backgroundColor = new Color(0.88f, 0.24f, 0.24f);
                string leaveLabel = net.CurrentRole == NetworkPlayRole.Host ? "ĐÓNG PHÒNG RAID" : "RỜI PHÒNG RAID";
                if (GUILayout.Button(leaveLabel, GUILayout.Height(28f), GUILayout.Width(150f)))
                {
                    ProceduralAudio.Play(SoundType.MenuClick, 0.8f);
                    net.StopMatch(leaveSteamLobby: true);
                    _raidPreviewDirty = true;
                }
                GUI.backgroundColor = Color.white;
            }
            else if (_raidConnectTab == BossRaidConnectTab.Solo1P)
            {
                GUI.color = new Color(0.84f, 0.90f, 0.96f);
                GUILayout.Label("Tùy chỉnh Ngoại trang, Màu, Vũ khí (9/9) & Chiêu thức (11/11) ở thẻ SLOT 1 rồi bấm 'BẮT ĐẦU BOSS RAID!' bên dưới.",
                    GUILayout.ExpandWidth(true));
                GUI.color = Color.white;
            }
            else if (_raidConnectTab == BossRaidConnectTab.Steam4P)
            {
                _raidJoinAsSpectatorToggle = GUILayout.Toggle(_raidJoinAsSpectatorToggle, " Vào làm Khán Giả", GUILayout.Width(135f), GUILayout.Height(26f));

                GUI.backgroundColor = new Color(0.16f, 0.84f, 0.48f);
                if (GUILayout.Button("TẠO PHÒNG RAID STEAM (4P)", GUILayout.Height(28f), GUILayout.Width(210f)))
                {
                    ProceduralAudio.Play(SoundType.MenuClick, 0.8f);
                    if (lobby != null) lobby.CreateBossRaidLobby(asSpectator: _raidJoinAsSpectatorToggle);
                }

                GUI.backgroundColor = new Color(0.22f, 0.72f, 0.96f);
                if (GUILayout.Button("TÌM PHÒNG STEAM", GUILayout.Height(28f), GUILayout.Width(145f)))
                {
                    ProceduralAudio.Play(SoundType.MenuClick, 0.8f);
                    if (lobby != null)
                    {
                        lobby.showLobbyBrowserModal = true;
                        lobby.RefreshLobbyList();
                    }
                }

                GUILayout.Space(8f);
                GUILayout.Label("SteamID64:", EditorBoldLabel(), GUILayout.Width(78f));
                _raidSteamIdInput = GUILayout.TextField(_raidSteamIdInput, GUILayout.Width(148f), GUILayout.Height(26f));

                GUI.backgroundColor = new Color(0.55f, 0.62f, 0.72f);
                if (GUILayout.Button("DÁN", GUILayout.Height(28f), GUILayout.Width(52f)))
                {
                    string clip = GUIUtility.systemCopyBuffer;
                    if (!string.IsNullOrWhiteSpace(clip)) _raidSteamIdInput = clip.Trim();
                }

                GUI.backgroundColor = new Color(0.95f, 0.36f, 0.32f);
                if (GUILayout.Button("VÀO BẰNG ID", GUILayout.Height(28f), GUILayout.Width(115f)))
                {
                    ProceduralAudio.Play(SoundType.MenuClick, 0.8f);
                    net?.JoinSteamBossRaidMatch(_raidSteamIdInput, null, asSpectator: _raidJoinAsSpectatorToggle);
                }
                GUI.backgroundColor = Color.white;
            }
            else
            {
                _raidJoinAsSpectatorToggle = GUILayout.Toggle(_raidJoinAsSpectatorToggle, " Vào làm Khán Giả", GUILayout.Width(135f), GUILayout.Height(26f));

                GUI.backgroundColor = new Color(0.20f, 0.82f, 0.96f);
                if (GUILayout.Button("TẠO PHÒNG RAID LAN (4P)", GUILayout.Height(28f), GUILayout.Width(205f)))
                {
                    ProceduralAudio.Play(SoundType.MenuClick, 0.8f);
                    net?.StartLanBossRaidHost(hostAsSpectator: _raidJoinAsSpectatorToggle);
                }

                GUILayout.Space(10f);
                GUILayout.Label("IP Host:", EditorBoldLabel(), GUILayout.Width(58f));
                _raidLanIpInput = GUILayout.TextField(_raidLanIpInput, GUILayout.Width(138f), GUILayout.Height(26f));

                GUI.backgroundColor = new Color(0.55f, 0.62f, 0.72f);
                if (GUILayout.Button("DÁN", GUILayout.Height(28f), GUILayout.Width(52f)))
                {
                    string clip = GUIUtility.systemCopyBuffer;
                    if (!string.IsNullOrWhiteSpace(clip)) _raidLanIpInput = clip.Trim();
                }

                GUI.backgroundColor = new Color(0.95f, 0.36f, 0.32f);
                if (GUILayout.Button("VÀO PHÒNG LAN", GUILayout.Height(28f), GUILayout.Width(135f)))
                {
                    ProceduralAudio.Play(SoundType.MenuClick, 0.8f);
                    net?.JoinLanBossRaidMatch(_raidLanIpInput, asSpectator: _raidJoinAsSpectatorToggle);
                }
                GUI.backgroundColor = Color.white;
            }
            GUILayout.EndHorizontal();

            GUILayout.EndArea();
        }

        private void DrawRaidConnectTabBtn(string label, BossRaidConnectTab tab, Color activeCol, float width)
        {
            bool active = (_raidConnectTab == tab);
            GUI.backgroundColor = active ? activeCol : new Color(0.20f, 0.23f, 0.29f);
            if (GUILayout.Button(label, GUILayout.Height(24f), GUILayout.Width(width)))
            {
                _raidConnectTab = tab;
                if (tab == BossRaidConnectTab.Solo1P && !IsOnlineRaidRoomActive())
                {
                    _raidEnteredFromOnlineHub = false;
                }
                ProceduralAudio.Play(SoundType.MenuClick, 0.7f);
            }
            GUI.backgroundColor = Color.white;
        }

        private void DrawBossRaidBossPickerStrip(Rect rect)
        {
            if (BossRaidCatalog.IsBossSealed(selectedRaidBossId))
            {
                selectedRaidBossId = RaidBossId.Elite1_GrandBrother;
            }
            GUI.DrawTexture(rect, _p2PanelBgTex);
            RaidBossEntry activeEntry = BossRaidCatalog.GetBoss(selectedRaidBossId);
            DrawNeonBorder(rect, activeEntry.accentColor, 1.8f);

            var net = ShadowNetworkManager.Instance;
            bool canPickBoss = !IsOnlineRaidRoomActive() || net.CurrentRole == NetworkPlayRole.Host;
            int activeFighters = GetActiveLobbyFighterCount();
            RaidBossScaling sc = BossRaidCatalog.ComputeScaling(selectedRaidBossId, activeFighters);

            GUILayout.BeginArea(new Rect(rect.x + 8f, rect.y + 4f, rect.width - 16f, rect.height - 8f));

            // Row 1: 6 Boss Selector Buttons (Final Boss sealed cleanly when StoryDatabase.IsFinalBossSealed is true)
            GUILayout.BeginHorizontal();
            for (int i = 0; i < BossRaidCatalog.Bosses.Length; i++)
            {
                RaidBossEntry b = BossRaidCatalog.Bosses[i];
                bool isSealed = BossRaidCatalog.IsBossSealed(b.bossId);
                bool isSel = !isSealed && (b.bossId == selectedRaidBossId);
                GUI.backgroundColor = isSealed
                    ? new Color(0.10f, 0.11f, 0.15f)
                    : (isSel ? b.accentColor : new Color(0.18f, 0.20f, 0.25f));
                GUI.enabled = canPickBoss || isSealed;
                string shortLabel = isSealed
                    ? "🔒 BOSS CUỐI (PHONG ẤN)"
                    : (b.isFinalBoss ? "BOSS CUỐI: ĐẠI ĐIỆN HOÀNG KIM" : $"E{i + 1}: {b.raidDisplayName}");
                if (GUILayout.Button(shortLabel, GUILayout.Height(30f)))
                {
                    if (isSealed)
                    {
                        ShowBanner("🔒 BOSS CUỐI ĐANG ĐƯỢC PHONG ẤN TẠM THỜI — HẸN GẶP TẠI NGÀY THUYẾT TRÌNH!", 2.8f);
                        ProceduralAudio.Play(SoundType.MenuClick, 0.45f);
                    }
                    else
                    {
                        selectedRaidBossId = b.bossId;
                        ProceduralAudio.Play(SoundType.MenuClick, 0.75f);
                        if (IsOnlineRaidRoomActive() && net.CurrentRole == NetworkPlayRole.Host)
                        {
                            net.HostSelectRaidBoss(b.bossId);
                        }
                    }
                }
                GUI.enabled = true;
            }
            GUI.backgroundColor = Color.white;
            GUILayout.EndHorizontal();

            GUILayout.Space(4f);

            // Row 2: Live Scaling Telemetry for current party size (1P / 2P / 3P)
            string scaleInfo = activeEntry.isFinalBoss
                ? (activeFighters == 1
                    ? $"Scale: {sc.resolvedPhase1Scale:F2}x → {sc.resolvedPhase2Scale:F2}x (100% chuẩn Story)"
                    : $"Scale: {sc.resolvedPhase1Scale:F2}x → {sc.resolvedPhase2Scale:F2}x")
                : (activeFighters == 1
                    ? $"Scale: {sc.resolvedPhase1Scale:F2}x (100% chuẩn Story)"
                    : $"Scale: {sc.resolvedPhase1Scale:F2}x (+{Mathf.RoundToInt((sc.bossScaleMultiplier - 1f) * 100f)}%)");

            string hpInfo = activeEntry.isFinalBoss
                ? $"Máu: P1 ×{sc.phase1HpBars} ({sc.hpPerBarPhase1}) + P2 ×{sc.phase2HpBars} ({sc.hpPerBarPhase2}) = {sc.totalEffectiveHp} HP"
                : $"Máu: ×{sc.phase1HpBars} tầng ({sc.hpPerBarPhase1}/tầng = {sc.totalEffectiveHp} HP)";

            string reviveInfo = sc.reviveEnabled ? $"Cứu hộ: {sc.sharedRevives} lượt chung (3.0s)" : "Cứu hộ: Tắt (Solo)";
            string summary = $"[{activeFighters}P] {activeEntry.arenaThemeLabel}  •  {scaleInfo}  •  {hpInfo}  •  Thời gian: {Mathf.RoundToInt(sc.matchTimeSeconds)}s  •  {reviveInfo}  •  0 Bot";

            GUIStyle infoStyle = new GUIStyle(EditorBoldLabel())
            {
                fontSize = 11,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = new Color(1f, 0.90f, 0.62f) }
            };
            GUILayout.Label(summary, infoStyle, GUILayout.Height(26f));

            GUILayout.EndArea();
        }

        private void DrawBossRaidSlotCard(Rect rect, int slotIndex)
        {
            var net = ShadowNetworkManager.Instance;
            bool inOnlineRoom = IsOnlineRaidRoomActive();
            RaidPlayerLoadout lo = GetDisplaySlotLoadout(slotIndex, out bool isOccupied, out string ownerName);

            bool isLocalOwner = inOnlineRoom
                ? (net.raidLocalAssignedSlot == slotIndex)
                : (slotIndex == 0);

            Color themeCol = isOccupied ? FighterCustomization.GetColor(lo.colorIndex) : new Color(0.32f, 0.36f, 0.44f);
            GUI.DrawTexture(rect, _p1PanelBgTex);
            DrawNeonBorder(rect, isLocalOwner ? Color.Lerp(themeCol, Color.white, 0.25f) : themeCol, isLocalOwner ? 2.5f : 1.5f);

            GUILayout.BeginArea(new Rect(rect.x + 8f, rect.y + 6f, rect.width - 16f, rect.height - 12f));

            // Slot Header
            GUILayout.BeginHorizontal();
            GUIStyle slotTitle = new GUIStyle(EditorBoldLabel())
            {
                fontSize = 13,
                normal = { textColor = isOccupied ? themeCol : new Color(0.62f, 0.66f, 0.74f) }
            };
            string youTag = isLocalOwner ? " [BẠN]" : "";
            GUILayout.Label($"SLOT {slotIndex + 1} — {ownerName}{youTag}", slotTitle, GUILayout.ExpandWidth(true));

            if (isOccupied && inOnlineRoom)
            {
                GUIStyle rdyStyle = new GUIStyle(EditorBoldLabel())
                {
                    fontSize = 11,
                    alignment = TextAnchor.MiddleRight,
                    normal = { textColor = lo.isReady ? new Color(0.35f, 1f, 0.55f) : new Color(1f, 0.78f, 0.32f) }
                };
                GUILayout.Label(lo.isReady ? "✔ SẴN SÀNG" : "ĐANG CHỌN...", rdyStyle, GUILayout.Width(92f));
            }
            GUILayout.EndHorizontal();

            // Live RenderTexture Preview Box + Quick Spec Summary
            float previewDim = Mathf.Clamp(rect.height * 0.28f, 84f, 128f);
            GUILayout.BeginHorizontal();
            Rect prevBox = GUILayoutUtility.GetRect(previewDim, previewDim, GUILayout.Width(previewDim), GUILayout.Height(previewDim));
            GUI.DrawTexture(prevBox, _darkTex);
            RenderTexture rt = slotIndex == 0 ? _p1PreviewRT : (slotIndex == 1 ? _p2PreviewRT : _p3PreviewRT);
            if (isOccupied && rt != null && rt.IsCreated())
            {
                GUI.DrawTexture(prevBox, rt, ScaleMode.ScaleToFit);
            }
            else
            {
                GUI.Label(prevBox, isOccupied ? "..." : "TRỐNG", new GUIStyle(_subStyle) { fontSize = 13, normal = { textColor = new Color(0.55f, 0.60f, 0.70f) } });
            }
            DrawNeonBorder(prevBox, themeCol, 1.2f);

            GUILayout.Space(8f);
            GUILayout.BeginVertical();
            if (isOccupied)
            {
                GUIStyle specLbl = new GUIStyle(GUI.skin.label) { fontSize = 11, normal = { textColor = new Color(0.86f, 0.92f, 0.98f) } };
                GUILayout.Label($"• Skin: {FighterCustomization.GetSkinName(lo.skin)}", specLbl);
                GUILayout.Label($"• Màu: {FighterCustomization.ColorNames[lo.colorIndex % FighterCustomization.ColorNames.Length]}", specLbl);
                GUILayout.Label($"• Vũ khí: {GetWeaponShortName(lo.weapon)}", specLbl);
                GUILayout.Label($"• Chiêu 1: {GetSkillShortName(lo.skill1)}", specLbl);
                GUILayout.Label($"• Chiêu 2: {GetSkillShortName(lo.skill2)}", specLbl);
            }
            else
            {
                GUIStyle emptyLbl = new GUIStyle(GUI.skin.label) { fontSize = 11, wordWrap = true, normal = { textColor = new Color(0.62f, 0.68f, 0.78f) } };
                if (inOnlineRoom)
                {
                    GUILayout.Label("Chưa có người chơi ở vị trí này.\n(Không sinh Bot đồng đội)", emptyLbl);
                    GUILayout.Space(6f);
                    GUI.backgroundColor = new Color(0.18f, 0.80f, 0.50f);
                    if (GUILayout.Button($"VÀO SLOT {slotIndex + 1}", GUILayout.Height(26f)))
                    {
                        ProceduralAudio.Play(SoundType.MenuClick, 0.8f);
                        net.RequestRaidRoleSwitch(wantSpectator: false, preferredSlot: slotIndex);
                    }
                    GUI.backgroundColor = Color.white;
                }
                else
                {
                    GUILayout.Label("Chế độ Solo 1P.\nChuyển sang tab STEAM 4P hoặc LAN 4P để mời thêm 1–2 đồng đội thật.", emptyLbl);
                }
            }
            GUILayout.EndVertical();
            GUILayout.EndHorizontal();

            GUILayout.Space(4f);

            // Interactive Loadout Controls (ONLY for local player's owned slot; real-time synced to all screens!)
            _raidSlotScrolls[slotIndex] = GUILayout.BeginScrollView(_raidSlotScrolls[slotIndex], false, true);
            if (isLocalOwner && isOccupied)
            {
                bool changed = DrawRaidSlotCustomizerControls(ref lo);
                if (changed)
                {
                    lo.Sanitize();
                    if (inOnlineRoom)
                    {
                        net.SendLocalRaidSlotConfig(lo);
                    }
                    else
                    {
                        _raidSoloLoadouts[0] = lo;
                    }
                    _raidPreviewDirty = true;
                    ApplyBossRaidLobbyPreviews();
                }

                if (inOnlineRoom)
                {
                    GUILayout.Space(6f);
                    GUI.backgroundColor = lo.isReady ? new Color(0.92f, 0.58f, 0.16f) : new Color(0.16f, 0.85f, 0.44f);
                    if (GUILayout.Button(lo.isReady ? "HỦY SẴN SÀNG" : "✔ XÁC NHẬN SẴN SÀNG", GUILayout.Height(28f)))
                    {
                        lo.isReady = !lo.isReady;
                        ProceduralAudio.Play(SoundType.MenuClick, 0.8f);
                        net.SendLocalRaidSlotConfig(lo);
                    }
                    GUI.backgroundColor = Color.white;
                }
            }
            else if (isOccupied)
            {
                GUIStyle watchHint = new GUIStyle(_subStyle)
                {
                    fontSize = 11,
                    wordWrap = true,
                    normal = { textColor = new Color(0.64f, 0.78f, 0.90f) }
                };
                GUILayout.Space(8f);
                GUILayout.Label("Đang đồng bộ trang bị theo thời gian thực từ màn hình của đồng đội.", watchHint);
            }
            GUILayout.EndScrollView();

            GUILayout.EndArea();
        }

        private bool DrawRaidSlotCustomizerControls(ref RaidPlayerLoadout lo)
        {
            bool changed = false;

            // 1. Skins (5 playable skins — Boss skins locked)
            GUILayout.Label("Ngoại trang:", EditorBoldLabel());
            SkinType[] skins = FighterCustomization.GetPlayablePlayerSkins();
            GUILayout.BeginHorizontal();
            for (int i = 0; i < skins.Length; i++)
            {
                bool sel = (lo.skin == skins[i]);
                GUI.backgroundColor = sel ? new Color(0.26f, 0.86f, 1f) : new Color(0.20f, 0.22f, 0.28f);
                if (GUILayout.Button(FighterCustomization.GetSkinName(skins[i]), GUILayout.Height(22f)))
                {
                    lo.skin = skins[i];
                    lo.isReady = false;
                    changed = true;
                    ProceduralAudio.Play(SoundType.MenuClick, 0.65f);
                }
            }
            GUI.backgroundColor = Color.white;
            GUILayout.EndHorizontal();

            // 2. Colors (8 palette choices)
            GUILayout.Label("Màu sắc:", EditorBoldLabel());
            GUILayout.BeginHorizontal();
            for (int c = 0; c < FighterCustomization.ColorPalette.Length; c++)
            {
                Color col = FighterCustomization.ColorPalette[c];
                GUI.backgroundColor = (lo.colorIndex == c) ? col : Color.Lerp(col, new Color(0.15f, 0.16f, 0.20f), 0.62f);
                if (GUILayout.Button(lo.colorIndex == c ? "●" : "", GUILayout.Height(20f)))
                {
                    lo.colorIndex = c;
                    lo.isReady = false;
                    changed = true;
                    ProceduralAudio.Play(SoundType.MenuClick, 0.65f);
                }
            }
            GUI.backgroundColor = Color.white;
            GUILayout.EndHorizontal();

            // 3. Weapons (Full 9 playable weapons unlocked; Final Boss weapons strictly locked!)
            List<WeaponType> raidWeapons = StoryProgressManager.GetAvailableWeapons(isStoryMode: false, isCoopBoss: true);
            GUILayout.Label($"Vũ khí ({raidWeapons.Count}/9 — Full Elite, khóa Boss Cuối):", EditorBoldLabel());
            changed |= DrawCompactChoiceGrid(raidWeapons, lo.weapon, 3, w => GetWeaponShortName(w), new Color(1f, 0.78f, 0.25f), out WeaponType pickedW);
            if (pickedW != lo.weapon)
            {
                lo.weapon = pickedW;
                lo.isReady = false;
            }

            // 4. Skill 1 & Skill 2 (Full 11 playable skills unlocked; Final Boss skills strictly locked!)
            List<SkillId> raidSkills = StoryProgressManager.GetAvailableSkills(isStoryMode: false, isCoopBoss: true);
            GUILayout.Label($"Chiêu 1 ({raidSkills.Count}/11):", EditorBoldLabel());
            changed |= DrawCompactChoiceGrid(raidSkills, lo.skill1, 3, s => GetSkillShortName(s), new Color(0.28f, 0.90f, 1f), out SkillId pickedS1);
            if (pickedS1 != lo.skill1)
            {
                lo.skill1 = pickedS1;
                if (lo.skill2 == lo.skill1) lo.skill2 = lo.skill1 == SkillId.ShadowStep ? SkillId.DarkSurge : SkillId.ShadowStep;
                lo.isReady = false;
            }

            GUILayout.Label($"Chiêu 2 ({raidSkills.Count}/11):", EditorBoldLabel());
            changed |= DrawCompactChoiceGrid(raidSkills, lo.skill2, 3, s => GetSkillShortName(s), new Color(0.68f, 0.48f, 1f), out SkillId pickedS2);
            if (pickedS2 != lo.skill2)
            {
                lo.skill2 = pickedS2;
                if (lo.skill1 == lo.skill2) lo.skill1 = lo.skill2 == SkillId.ShadowStep ? SkillId.DarkSurge : SkillId.ShadowStep;
                lo.isReady = false;
            }

            return changed;
        }

        private bool DrawCompactChoiceGrid<T>(
            List<T> items,
            T current,
            int columns,
            System.Func<T, string> labelFn,
            Color activeColor,
            out T selected)
        {
            selected = current;
            bool changed = false;
            int count = items.Count;
            int idx = 0;

            GUIStyle choiceBtnStyle = new GUIStyle(_buttonStyle)
            {
                fontSize = 11,
                wordWrap = false,
                padding = new RectOffset(2, 2, 1, 1),
                alignment = TextAnchor.MiddleCenter
            };

            while (idx < count)
            {
                GUILayout.BeginHorizontal();
                for (int col = 0; col < columns; col++)
                {
                    if (idx < count)
                    {
                        T item = items[idx];
                        bool isSel = EqualityComparer<T>.Default.Equals(item, current);
                        GUI.backgroundColor = isSel ? activeColor : new Color(0.20f, 0.22f, 0.28f);
                        if (GUILayout.Button(labelFn(item), choiceBtnStyle, GUILayout.Height(24f)))
                        {
                            selected = item;
                            changed = !isSel;
                            ProceduralAudio.Play(SoundType.MenuClick, 0.65f);
                        }
                        idx++;
                    }
                    else
                    {
                        GUILayout.FlexibleSpace();
                    }
                }
                GUI.backgroundColor = Color.white;
                GUILayout.EndHorizontal();
            }
            return changed;
        }

        private void DrawBossRaidSpectatorStrip(Rect rect)
        {
            GUI.DrawTexture(rect, _netBarBgTex);
            DrawNeonBorder(rect, new Color(0.42f, 0.55f, 0.72f, 0.45f), 1f);

            string specText = "Khán giả trong phòng (0): Chưa có — Phòng tối đa 4 người (tối đa 3 đánh chính + Khán giả theo dõi).";
            if (IsOnlineRaidRoomActive())
            {
                var snap = ShadowNetworkManager.Instance.latestRaidLobbyState;
                if (snap.spectators != null && snap.spectators.Length > 0)
                {
                    string[] names = new string[snap.spectators.Length];
                    for (int i = 0; i < snap.spectators.Length; i++) names[i] = snap.spectators[i].playerName;
                    specText = $"Khán giả trong phòng ({names.Length}): {string.Join(", ", names)}";
                }
            }

            GUIStyle st = new GUIStyle(GUI.skin.label)
            {
                fontSize = 11,
                alignment = TextAnchor.MiddleLeft,
                normal = { textColor = new Color(0.76f, 0.86f, 0.96f) }
            };
            GUI.Label(new Rect(rect.x + 10f, rect.y, rect.width - 20f, rect.height), specText, st);
        }

        private void DrawBossRaidBottomBar(Rect rect)
        {
            var net = ShadowNetworkManager.Instance;
            bool inOnlineRoom = IsOnlineRaidRoomActive();
            bool canStart = !inOnlineRoom || net.CurrentRole == NetworkPlayRole.Host;

            float backW = Mathf.Min(170f, rect.width * 0.16f);
            float guideW = Mathf.Min(210f, rect.width * 0.20f);
            float startW = Mathf.Min(380f, rect.width * 0.38f);
            float gap = 12f;
            float totalW = backW + guideW + startW + gap * 2f;
            float startX = rect.x + (rect.width - totalW) * 0.5f;
            float btnY = rect.y + 3f;
            float btnH = rect.height - 6f;

            GUI.backgroundColor = new Color(0.28f, 0.32f, 0.42f);
            if (GUI.Button(new Rect(startX, btnY, backW, btnH), new GUIContent("  MENU CHÍNH", CustomGameIcons.BackIcon), new GUIStyle(_buttonStyle) { fontSize = 13 }))
            {
                ProceduralAudio.Play(SoundType.MenuClick, 0.7f);
                LeaveBossRaidLobbyToMainMenu();
            }

            GUI.backgroundColor = showGuidebook ? new Color(1f, 0.82f, 0.2f) : new Color(0.22f, 0.62f, 0.95f);
            if (GUI.Button(new Rect(startX + backW + gap, btnY, guideW, btnH), new GUIContent("  SỔ TAY [F1]", CustomGameIcons.GuideLogo), new GUIStyle(_buttonStyle) { fontSize = 14 }))
            {
                ProceduralAudio.Play(SoundType.MenuClick, 0.8f);
                showGuidebook = !showGuidebook;
            }

            Rect ctaRect = new Rect(startX + backW + guideW + gap * 2f, btnY, startW, btnH);
            GUI.enabled = canStart;
            GUI.backgroundColor = canStart ? new Color(0.95f, 0.28f, 0.22f) : new Color(0.32f, 0.35f, 0.40f);
            string ctaText = canStart
                ? (inOnlineRoom ? $"  ⚔️ BẮT ĐẦU CO-OP RAID ({GetActiveLobbyFighterCount()}P)!" : "  ⚔️ BẮT ĐẦU BOSS RAID SOLO!")
                : "  ⏳ ĐANG CHỜ HOST BẮT ĐẦU...";
            if (GUI.Button(ctaRect, new GUIContent(ctaText, CustomGameIcons.FightIcon), new GUIStyle(_buttonStyle) { fontSize = 15, fontStyle = FontStyle.BoldAndItalic }))
            {
                ProceduralAudio.Play(SoundType.MenuClick, 0.85f);
                TryStartBossRaidFromLobby();
            }
            GUI.enabled = true;
            GUI.backgroundColor = Color.white;
        }

        // =========================================================================
        // STEP 7: IN-MATCH BOSS RAID HUD, SPECTATOR OVERLAY & PARTY SCOREBOARD
        // =========================================================================

        private float _raidBossGhostHp = 1000f;
        private int _raidLastTrackedBossBars = -1;

        public bool IsLocalRaidSpectatorOrDowned()
        {
            if (!BossRaidManager.IsRaidActiveGlobal) return false;
            FighterController local = BossRaidManager.Instance.GetLocalControlledPlayer();
            return local == null || local.IsDead || local.isDowned;
        }

        public bool IsLocalRaidSpectator()
        {
            if (!BossRaidManager.IsRaidActiveGlobal) return false;
            return BossRaidManager.Instance.LocalControlledSlotIndex < 0
                || BossRaidManager.Instance.GetLocalControlledPlayer() == null;
        }

        private void UpdateBossRaidHudRuntime()
        {
            if (!BossRaidManager.IsRaidActiveGlobal)
            {
                _raidLastTrackedBossBars = -1;
                return;
            }

            var raid = BossRaidManager.Instance;
            if (raid.RaidBoss != null)
            {
                BossMechanicController bmc = raid.RaidBoss.bossMechanic;
                int bars = bmc != null ? bmc.raidHpBarsRemaining : 1;
                if (_raidLastTrackedBossBars != bars)
                {
                    _raidLastTrackedBossBars = bars;
                    _raidBossGhostHp = raid.RaidBoss.currentHealth;
                }
                else if (_raidBossGhostHp > raid.RaidBoss.currentHealth)
                {
                    _raidBossGhostHp = Mathf.MoveTowards(_raidBossGhostHp, raid.RaidBoss.currentHealth, Time.unscaledDeltaTime * Mathf.Max(280f, raid.RaidBoss.maxHealth * 0.48f));
                }
                else
                {
                    _raidBossGhostHp = raid.RaidBoss.currentHealth;
                }
            }

            // Spectator / Downed camera focus quick keys: 0 (Auto), 1..3 (Slot 1..3), 4 (Boss Close-up)
            if (matchState == MatchState.Fighting && IsLocalRaidSpectatorOrDowned() && GameManager.Instance != null && GameManager.Instance.gameCamera != null)
            {
                var cam = GameManager.Instance.gameCamera;
                if (InputHelper.IsKeyDown(KeyCode.Alpha0))
                {
                    cam.SetRaidSpectatorCameraMode(-1);
                    ProceduralAudio.Play(SoundType.MenuClick, 0.5f);
                }
                else if (InputHelper.IsKeyDown(KeyCode.Alpha1))
                {
                    cam.SetRaidSpectatorCameraMode(0);
                    ProceduralAudio.Play(SoundType.MenuClick, 0.5f);
                }
                else if (InputHelper.IsKeyDown(KeyCode.Alpha2))
                {
                    cam.SetRaidSpectatorCameraMode(1);
                    ProceduralAudio.Play(SoundType.MenuClick, 0.5f);
                }
                else if (InputHelper.IsKeyDown(KeyCode.Alpha3))
                {
                    cam.SetRaidSpectatorCameraMode(2);
                    ProceduralAudio.Play(SoundType.MenuClick, 0.5f);
                }
                else if (InputHelper.IsKeyDown(KeyCode.Alpha4))
                {
                    cam.SetRaidSpectatorCameraMode(3);
                    ProceduralAudio.Play(SoundType.MenuClick, 0.5f);
                }
            }
        }

        /// <summary>
        /// Layered Souls/MMO-style Boss Multi-Bar colors:
        /// Bar 1 (final): Crimson Red | Bar 2: Molten Amber | Bar 3+: Royal Violet-Magenta.
        /// </summary>
        public static Color GetRaidBossMultiBarColor(int barLayerNumber, bool isChaosPhase2 = false)
        {
            if (barLayerNumber >= 3) return isChaosPhase2 ? new Color(0.68f, 0.16f, 1.00f) : new Color(0.76f, 0.24f, 0.98f);
            if (barLayerNumber == 2) return isChaosPhase2 ? new Color(0.95f, 0.22f, 0.58f) : new Color(1.00f, 0.54f, 0.12f);
            return isChaosPhase2 ? new Color(0.95f, 0.12f, 0.36f) : new Color(0.92f, 0.18f, 0.24f);
        }

        /// <summary>
        /// Resolves live Boss title for Raid HUD & Scoreboard — automatically switches to
        /// "CHÚA TỂ HỖN MANG (PHASE 2)" when the Final Boss enters Phase 2!
        /// </summary>
        public static string GetRaidBossRuntimeTitle(BossRaidManager raid, BossMechanicController bmc)
        {
            if (raid == null) return "RAID BOSS";
            RaidBossEntry entry = raid.ActiveBossEntry;
            bool isFinal = entry != null && entry.isFinalBoss;
            bool isPhase2 = (bmc != null && bmc.currentBossPhase >= 2)
                || (Arena.ArenaBuilder.Instance != null && Arena.ArenaBuilder.Instance.IsChaosThroneMorphed);

            if (isFinal)
            {
                return isPhase2
                    ? "👑 CHÚA TỂ HỖN MANG (PHASE 2)"
                    : "👑 VỊ VUA HẮC HÓA — HOÀNG ĐẾ PHÁN QUYẾT";
            }

            if (entry != null && !string.IsNullOrEmpty(entry.raidDisplayName))
            {
                return entry.raidDisplayName.ToUpper();
            }

            return raid.RaidBoss != null && !string.IsNullOrEmpty(raid.RaidBoss.fighterName)
                ? raid.RaidBoss.fighterName.ToUpper()
                : "RAID BOSS";
        }

        public static string FormatRaidTime(float seconds)
        {
            float clamped = Mathf.Max(0f, seconds);
            int mins = Mathf.FloorToInt(clamped / 60f);
            float secs = clamped - mins * 60f;
            return string.Format(System.Globalization.CultureInfo.InvariantCulture, "{0:00}:{1:00.0}", mins, secs);
        }

        private void DrawBossRaidInGameHUD()
        {
            var raid = BossRaidManager.Instance;
            if (raid == null) return;

            float w = Screen.width;
            float h = Screen.height;
            FighterController boss = raid.RaidBoss;
            BossMechanicController bmc = boss != null ? boss.bossMechanic : null;

            // 1. Cinematic Boss Overlays (Impact rim flash + Elite 2 Bloodmoon vignette)
            DrawRaidCinematicOverlays(w, h, bmc);

            // 2. Top-Center Boss Multi-Bar Health, Title, Phase, Shield/Crack & Countdown Timer
            DrawRaidBossTopCenterPanel(w, raid, boss, bmc);

            // 3. Top-Right Network Status + Pause / Guidebook Quick Buttons
            DrawRaidTopRightControls(w, raid);

            // 4. Top-Left Compact 1–3P Party Cards + Aggro Target + Revive Progress + Shared Hearts
            DrawRaidPartyTopLeftPanel(w, h, raid);

            // 5. Bottom Region: Active Fighter Action Dock OR Spectator Camera Banner
            if (IsLocalRaidSpectator())
            {
                DrawRaidSpectatorBottomBanner(w, h, raid, isTrueSpectator: true);
            }
            else
            {
                FighterController local = raid.GetLocalControlledPlayer();
                if (local != null)
                {
                    if (local.isDowned || local.IsDead)
                    {
                        DrawRaidSpectatorBottomBanner(w, h, raid, isTrueSpectator: false);
                    }
                    else
                    {
                        float dockW = 6 * 50f + 5 * 4f + 12f;
                        DrawLoLActionDock(local, (w - dockW) * 0.5f, h - 68f, false);

                        if (local.ComboHits > 1)
                        {
                            string comboTxt = $"{local.ComboHits} HITS COMBO!";
                            float cy = h - 108f;
                            GUIStyle shadowSt = new GUIStyle(_comboStyle) { alignment = TextAnchor.MiddleCenter, normal = { textColor = new Color(0f, 0f, 0f, 0.80f) } };
                            GUIStyle mainSt = new GUIStyle(_comboStyle) { alignment = TextAnchor.MiddleCenter };
                            GUI.Label(new Rect(w * 0.5f - 170f + 2f, cy + 2f, 340f, 34f), comboTxt, shadowSt);
                            GUI.Label(new Rect(w * 0.5f - 170f, cy, 340f, 34f), comboTxt, mainSt);
                        }
                    }
                }
            }
        }

        private void DrawRaidCinematicOverlays(float w, float h, BossMechanicController bmc)
        {
            if (_bossImpactFlashTimer > 0f)
            {
                float a = Mathf.Clamp01(_bossImpactFlashTimer / Mathf.Max(0.01f, _bossImpactFlashDuration)) * 0.28f;
                GUI.color = new Color(_bossImpactFlashColor.r, _bossImpactFlashColor.g, _bossImpactFlashColor.b, a);
                float rim = 34f;
                GUI.DrawTexture(new Rect(0f, 0f, w, rim), _whiteTex);
                GUI.DrawTexture(new Rect(0f, h - rim, w, rim), _whiteTex);
                GUI.DrawTexture(new Rect(0f, rim, rim, h - rim * 2f), _whiteTex);
                GUI.DrawTexture(new Rect(w - rim, rim, rim, h - rim * 2f), _whiteTex);
                GUI.color = Color.white;
            }

            if (bmc != null && bmc.bloodmoonDomainActive)
            {
                GUI.color = new Color(0.54f, 0.012f, 0.012f, 0.13f);
                GUI.DrawTexture(new Rect(0f, 0f, w, h), _whiteTex);
                float fogW = w * 0.22f;
                float fogH = h * 0.24f;
                GUI.color = new Color(0.54f, 0.012f, 0.012f, 0.34f);
                GUI.DrawTexture(new Rect(0f, 0f, fogW, fogH), _whiteTex);
                GUI.DrawTexture(new Rect(w - fogW, 0f, fogW, fogH), _whiteTex);
                GUI.DrawTexture(new Rect(0f, h - fogH, fogW, fogH), _whiteTex);
                GUI.DrawTexture(new Rect(w - fogW, h - fogH, fogW, fogH), _whiteTex);
                GUI.color = Color.white;
            }
        }

        private void DrawRaidBossTopCenterPanel(float w, BossRaidManager raid, FighterController boss, BossMechanicController bmc)
        {
            float panelW = Mathf.Clamp(w * 0.48f, 440f, 650f);
            float panelX = (w - panelW) * 0.5f;
            float topY = 10f;

            bool isFinal = raid.ActiveBossEntry != null && raid.ActiveBossEntry.isFinalBoss;
            bool isPhase2 = (bmc != null && bmc.currentBossPhase >= 2)
                || (Arena.ArenaBuilder.Instance != null && Arena.ArenaBuilder.Instance.IsChaosThroneMorphed);

            string bossTitle = GetRaidBossRuntimeTitle(raid, bmc);
            Color accent = isPhase2
                ? new Color(0.95f, 0.16f, 0.48f)
                : (raid.ActiveBossEntry != null ? raid.ActiveBossEntry.accentColor : new Color(1f, 0.84f, 0.28f));

            // Row 1: Boss Title + Countdown Timer Pill
            float timerW = 92f;
            float titleW = panelW - timerW - 8f;
            Rect titleRect = new Rect(panelX, topY, titleW, 24f);
            GUI.DrawTexture(titleRect, _darkTex);
            DrawNeonBorder(titleRect, new Color(accent.r, accent.g, accent.b, 0.85f), 1.5f);

            string partyTag = raid.RaidPlayers.Count == 1 ? "SOLO 1P" : $"CO-OP {raid.RaidPlayers.Count}P";
            GUI.Label(
                new Rect(titleRect.x + 8f, titleRect.y, titleRect.width - 16f, titleRect.height),
                $"{bossTitle}  •  [{partyTag}]",
                new GUIStyle(EditorBoldLabel()) { fontSize = 12, alignment = TextAnchor.MiddleLeft, normal = { textColor = accent } }
            );

            // Countdown Timer box
            Rect timerRect = new Rect(titleRect.xMax + 8f, topY, timerW, 24f);
            GUI.DrawTexture(timerRect, _darkTex);
            bool urgent = matchState == MatchState.Fighting && raid.MatchTimeRemaining <= 15f;
            Color tCol = urgent
                ? Color.Lerp(new Color(1f, 0.22f, 0.22f), new Color(1f, 0.92f, 0.25f), Mathf.PingPong(Time.unscaledTime * 5f, 1f))
                : new Color(0.94f, 0.96f, 1f);
            DrawNeonBorder(timerRect, urgent ? tCol : new Color(0.50f, 0.65f, 0.85f, 0.7f), urgent ? 2.2f : 1.2f);
            int remSec = Mathf.Max(0, Mathf.CeilToInt(raid.MatchTimeRemaining));
            GUI.Label(
                timerRect,
                $"⏱ {remSec / 60:00}:{remSec % 60:00}",
                new GUIStyle(EditorBoldLabel()) { fontSize = 13, alignment = TextAnchor.MiddleCenter, normal = { textColor = tCol } }
            );

            // Row 2: Layered Multi-Bar Boss Health Bar (×3 / ×2 / ×1)
            float barY = titleRect.yMax + 4f;
            float barH = 26f;
            float badgeW = 54f;
            Rect barRect = new Rect(panelX, barY, panelW - badgeW - 4f, barH);
            Rect stackBadgeRect = new Rect(barRect.xMax + 4f, barY, badgeW, barH);

            int barsRem = Mathf.Max(1, bmc != null ? bmc.raidHpBarsRemaining : 1);
            int barsMax = Mathf.Max(barsRem, bmc != null ? bmc.raidHpBarsMax : 1);
            int curHp = boss != null ? Mathf.Max(0, boss.currentHealth) : 0;
            int maxHp = boss != null ? Mathf.Max(1, boss.maxHealth) : 1;
            float hpRatio = Mathf.Clamp01((float)curHp / maxHp);
            float ghostRatio = Mathf.Clamp01(_raidBossGhostHp / maxHp);

            GUI.DrawTexture(barRect, _darkTex);

            // Underlying next bar peeks cleanly behind current bar when barsRem > 1!
            if (barsRem > 1)
            {
                Color underCol = GetRaidBossMultiBarColor(barsRem - 1, isPhase2);
                GUI.color = new Color(underCol.r * 0.72f, underCol.g * 0.72f, underCol.b * 0.72f, 0.88f);
                GUI.DrawTexture(barRect, _whiteTex);
            }

            // Ghost drain trail
            if (ghostRatio > hpRatio)
            {
                GUI.color = new Color(1f, 0.95f, 0.80f, 0.82f);
                GUI.DrawTexture(new Rect(barRect.x, barRect.y, barRect.width * ghostRatio, barRect.height), _whiteTex);
            }

            // Current active top health bar color
            Color topBarCol = GetRaidBossMultiBarColor(barsRem, isPhase2);
            GUI.color = topBarCol;
            GUI.DrawTexture(new Rect(barRect.x, barRect.y, barRect.width * hpRatio, barRect.height), _whiteTex);
            GUI.color = Color.white;

            // Subtle segment ticks (every 25%) for instant visual pacing
            GUI.color = new Color(0f, 0f, 0f, 0.32f);
            for (int seg = 1; seg <= 3; seg++)
            {
                float sx = barRect.x + barRect.width * (seg * 0.25f);
                GUI.DrawTexture(new Rect(sx, barRect.y, 1.5f, barRect.height), _whiteTex);
            }
            GUI.color = Color.white;
            DrawNeonBorder(barRect, isPhase2 ? new Color(0.95f, 0.16f, 0.48f) : accent, 1.8f);

            // Exact HP readout inside bar
            string stunTag = (bmc != null && bmc.IsRaidStunImmune()) ? "  [MIỄN CHOÁNG]" : "";
            string hpTxt = $"{curHp} / {maxHp} HP{stunTag}";
            GUI.Label(
                barRect,
                hpTxt,
                new GUIStyle(EditorBoldLabel()) { fontSize = 12, alignment = TextAnchor.MiddleCenter, normal = { textColor = Color.white } }
            );

            // Multi-bar Stack Badge (×3 / ×2 / ×1)
            GUI.DrawTexture(stackBadgeRect, _darkTex);
            DrawNeonBorder(stackBadgeRect, topBarCol, 1.8f);
            GUI.Label(
                stackBadgeRect,
                $"×{barsRem}",
                new GUIStyle(_titleStyle) { fontSize = 16, alignment = TextAnchor.MiddleCenter, normal = { textColor = Color.Lerp(topBarCol, Color.white, 0.35f) } }
            );

            // Row 3: Optional Boss Secondary Mechanics (Virtual Shield / Space Shatter Crack / Active Mechanic Pill)
            float subY = barRect.yMax + 4f;

            if (bmc != null && bmc.virtualShieldMaxHp > 0 && bmc.virtualShieldHp > 0)
            {
                float sW = Mathf.Min(panelW * 0.62f, 320f);
                Rect sBg = new Rect((w - sW) * 0.5f, subY, sW, 17f);
                GUI.DrawTexture(sBg, _darkTex);
                float ratio = Mathf.Clamp01((float)bmc.virtualShieldHp / bmc.virtualShieldMaxHp);
                GUI.color = new Color(0.28f, 0.80f, 1.00f);
                GUI.DrawTexture(new Rect(sBg.x, sBg.y, sBg.width * ratio, sBg.height), _whiteTex);
                GUI.color = Color.white;
                DrawNeonBorder(sBg, new Color(0.00f, 0.92f, 1.00f), 1.4f);
                GUI.Label(sBg, $"🛡️ GIÁP ẢO TITAN: {bmc.virtualShieldHp} / {bmc.virtualShieldMaxHp}",
                    new GUIStyle(EditorBoldLabel()) { fontSize = 10, alignment = TextAnchor.MiddleCenter, normal = { textColor = Color.white } });
                subY += 20f;
            }

            if (bmc != null && bmc.mechanicId == BossMechanicId.Elite5_AstralAnomaly && bmc.isSpaceShatterRitualActive)
            {
                float cW = Mathf.Min(panelW * 0.72f, 360f);
                Rect cBg = new Rect((w - cW) * 0.5f, subY, cW, 18f);
                GUI.DrawTexture(cBg, _darkTex);
                float ratio = Mathf.Clamp01(bmc.spaceShatterCrackPercent / 100f);
                GUI.color = Color.Lerp(new Color(0.60f, 0.85f, 1.00f), new Color(1.00f, 0.20f, 0.35f), ratio);
                GUI.DrawTexture(new Rect(cBg.x, cBg.y, cBg.width * ratio, cBg.height), _whiteTex);
                GUI.color = Color.white;
                DrawNeonBorder(cBg, new Color(0.96f, 0.72f, 0.25f), 1.5f);
                GUI.Label(cBg, $"🌌 VẾT NỨT KHÔNG GIAN: {Mathf.RoundToInt(bmc.spaceShatterCrackPercent)}%  •  PHÁ {bmc.remainingAstralPillars}/4 CỘT!",
                    new GUIStyle(EditorBoldLabel()) { fontSize = 10, alignment = TextAnchor.MiddleCenter, normal = { textColor = Color.white } });
                subY += 21f;
            }

            if (bmc != null && !string.IsNullOrEmpty(bmc.activeMechanicStatusText))
            {
                float bW = Mathf.Clamp(panelW * 0.76f, 340f, 460f);
                Rect bRect = new Rect((w - bW) * 0.5f, subY, bW, 20f);
                GUI.DrawTexture(bRect, _darkTex);
                DrawNeonBorder(bRect, bmc.activeMechanicStatusColor, 1.4f);
                GUI.Label(bRect, bmc.activeMechanicStatusText,
                    new GUIStyle(EditorBoldLabel()) { fontSize = 10, alignment = TextAnchor.MiddleCenter, normal = { textColor = bmc.activeMechanicStatusColor } });
            }
            else if (isFinal && barsMax > 1)
            {
                // Zero-spoiler bar caption: never hint at Phase 2 while fighting Phase 1
                string pCap = isPhase2
                    ? $"CHÚA TỂ HỖN MANG • NGAI VÀNG ĐỔ VỠ • TẦNG MÁU {barsRem}/{barsMax}"
                    : $"ĐẠI ĐIỆN HOÀNG KIM • TẦNG MÁU {barsRem}/{barsMax}";
                GUI.Label(new Rect(panelX, subY - 1f, panelW, 16f), pCap,
                    new GUIStyle(_subStyle) { fontSize = 10, fontStyle = FontStyle.Bold, normal = { textColor = new Color(accent.r, accent.g, accent.b, 0.90f) } });
            }
        }

        private void DrawRaidTopRightControls(float w, BossRaidManager raid)
        {
            float rightPad = 12f;
            float curY = 10f;

            // Online status pill when in LAN / Steam Raid
            if (IsOnlineRaidRoomActive())
            {
                var net = ShadowNetworkManager.Instance;
                float netW = 205f;
                Rect netRect = new Rect(w - netW - rightPad, curY, netW, 22f);
                GUI.DrawTexture(netRect, _darkTex);
                string roleTxt;
                Color roleCol;
                if (net.CurrentRole == NetworkPlayRole.Host)
                {
                    string hRole = IsLocalRaidSpectator() ? "KHÁN GIẢ" : $"SLOT {net.raidLocalAssignedSlot + 1}";
                    roleTxt = $"[HOST • {hRole}] | {raid.RaidPlayers.Count}P RAID";
                    roleCol = new Color(0.35f, 0.95f, 1f);
                }
                else
                {
                    string cRole = IsLocalRaidSpectator() ? "KHÁN GIẢ" : $"SLOT {net.raidLocalAssignedSlot + 1}";
                    roleTxt = $"[CLIENT • {cRole}] | {net.RoundTripTime:F0}ms";
                    roleCol = IsLocalRaidSpectator() ? new Color(1f, 0.85f, 0.30f) : new Color(0.45f, 1f, 0.65f);
                }
                DrawNeonBorder(netRect, new Color(roleCol.r, roleCol.g, roleCol.b, 0.65f), 1.2f);
                GUI.Label(netRect, roleTxt, new GUIStyle(EditorBoldLabel()) { fontSize = 10, alignment = TextAnchor.MiddleCenter, normal = { textColor = roleCol } });
                curY += 26f;
            }

            // Compact Pause + Guidebook buttons
            float btnW = 98f;
            float btnGap = 5f;
            float totalW = btnW * 2f + btnGap;
            float startX = w - totalW - rightPad;

            GUI.backgroundColor = new Color(0.26f, 0.33f, 0.44f, 0.92f);
            if (GUI.Button(new Rect(startX, curY, btnW, 22f), new GUIContent(" TẠM DỪNG", CustomGameIcons.PauseIcon), new GUIStyle(GUI.skin.button) { fontSize = 10, fontStyle = FontStyle.Bold }))
            {
                ProceduralAudio.Play(SoundType.MenuClick, 0.7f);
                GameManager.Instance?.TogglePause();
            }

            GUI.backgroundColor = showGuidebook ? new Color(1f, 0.82f, 0.22f, 0.95f) : new Color(0.18f, 0.52f, 0.85f, 0.92f);
            if (GUI.Button(new Rect(startX + btnW + btnGap, curY, btnW, 22f), new GUIContent(" SỔ TAY [F1]", CustomGameIcons.GuideLogo), new GUIStyle(GUI.skin.button) { fontSize = 10, fontStyle = FontStyle.Bold }))
            {
                ProceduralAudio.Play(SoundType.MenuClick, 0.7f);
                showGuidebook = !showGuidebook;
            }
            GUI.backgroundColor = Color.white;
        }

        private void DrawRaidPartyTopLeftPanel(float w, float h, BossRaidManager raid)
        {
            float cardW = Mathf.Clamp(w * 0.21f, 225f, 275f);
            float cardH = 60f;
            float gapY = 6f;
            float leftX = 12f;
            float curY = 10f;

            FighterController localPlayer = raid.GetLocalControlledPlayer();
            FighterController aggroTarget = raid.ActiveAggroTarget;

            for (int i = 0; i < raid.RaidPlayers.Count; i++)
            {
                FighterController p = raid.RaidPlayers[i];
                if (p == null) continue;

                Rect cardRect = new Rect(leftX, curY, cardW, cardH);
                bool isLocal = (p == localPlayer);
                bool hasAggro = (p == aggroTarget && !p.IsDead && !p.isDowned);

                GUI.DrawTexture(cardRect, _lolHudBgTex);

                Color borderCol;
                float borderW = 1.4f;
                if (p.IsDead)
                {
                    borderCol = new Color(0.40f, 0.40f, 0.44f, 0.7f);
                }
                else if (p.isDowned)
                {
                    float pulse = Mathf.PingPong(Time.unscaledTime * 4f, 1f);
                    borderCol = Color.Lerp(new Color(1f, 0.35f, 0.20f), new Color(1f, 0.86f, 0.25f), pulse);
                    borderW = 2.0f;
                }
                else if (hasAggro)
                {
                    borderCol = new Color(1f, 0.32f, 0.22f, 0.95f);
                    borderW = 2.2f;
                }
                else if (isLocal)
                {
                    borderCol = Color.Lerp(p.themeColor, Color.white, 0.30f);
                    borderW = 2.0f;
                }
                else
                {
                    borderCol = new Color(p.themeColor.r, p.themeColor.g, p.themeColor.b, 0.70f);
                }
                DrawNeonBorder(cardRect, borderCol, borderW);

                // Row 1: Slot Name + [BẠN] + Aggro Target Badge
                string pName = !string.IsNullOrEmpty(p.fighterName) ? p.fighterName : $"Chiến Binh {i + 1}";
                string youTag = isLocal ? " [BẠN]" : "";
                GUI.Label(
                    new Rect(cardRect.x + 7f, cardRect.y + 3f, cardW - 84f, 17f),
                    $"{pName}{youTag}",
                    new GUIStyle(EditorBoldLabel()) { fontSize = 11, alignment = TextAnchor.MiddleLeft, normal = { textColor = p.IsDead ? new Color(0.6f, 0.6f, 0.65f) : p.themeColor } }
                );

                if (hasAggro)
                {
                    Rect aggroRect = new Rect(cardRect.xMax - 76f, cardRect.y + 3f, 70f, 16f);
                    GUI.color = new Color(0.85f, 0.14f, 0.14f, 0.92f);
                    GUI.DrawTexture(aggroRect, _whiteTex);
                    GUI.color = Color.white;
                    GUI.Label(aggroRect, "🎯 AGGRO", new GUIStyle(EditorBoldLabel()) { fontSize = 9, alignment = TextAnchor.MiddleCenter, normal = { textColor = new Color(1f, 0.95f, 0.65f) } });
                }
                else if (p.isDowned)
                {
                    Rect dwnRect = new Rect(cardRect.xMax - 76f, cardRect.y + 3f, 70f, 16f);
                    GUI.color = new Color(0.88f, 0.45f, 0.08f, 0.92f);
                    GUI.DrawTexture(dwnRect, _whiteTex);
                    GUI.color = Color.white;
                    GUI.Label(dwnRect, "✚ GỤC NGÃ", new GUIStyle(EditorBoldLabel()) { fontSize = 9, alignment = TextAnchor.MiddleCenter, normal = { textColor = Color.white } });
                }
                else if (p.IsDead)
                {
                    GUI.Label(new Rect(cardRect.xMax - 76f, cardRect.y + 3f, 70f, 16f), "☠ TỬ TRẬN",
                        new GUIStyle(EditorBoldLabel()) { fontSize = 9, alignment = TextAnchor.MiddleRight, normal = { textColor = new Color(0.72f, 0.42f, 0.45f) } });
                }

                // Row 2: HP Bar OR Downed Revive Progress Bar
                float innerX = cardRect.x + 7f;
                float innerW = cardW - 14f;
                float hpY = cardRect.y + 22f;
                float hpH = 15f;
                Rect hpRect = new Rect(innerX, hpY, innerW, hpH);
                GUI.DrawTexture(hpRect, _darkTex);

                if (p.isDowned)
                {
                    float rev = Mathf.Clamp01(p.reviveProgress);
                    GUI.color = new Color(0.18f, 0.92f, 0.48f, 0.95f);
                    GUI.DrawTexture(new Rect(hpRect.x, hpRect.y, hpRect.width * rev, hpRect.height), _whiteTex);
                    GUI.color = Color.white;
                    GUI.Label(hpRect, $"✚ ĐANG CỨU HỘ: {Mathf.RoundToInt(rev * 100f)}%",
                        new GUIStyle(EditorBoldLabel()) { fontSize = 10, alignment = TextAnchor.MiddleCenter, normal = { textColor = Color.white } });
                }
                else
                {
                    float hpRatio = Mathf.Clamp01((float)p.currentHealth / Mathf.Max(1, p.maxHealth));
                    GUI.color = p.IsDead ? new Color(0.32f, 0.32f, 0.36f) : p.themeColor;
                    GUI.DrawTexture(new Rect(hpRect.x, hpRect.y, hpRect.width * hpRatio, hpRect.height), _whiteTex);
                    if (p.maxHpCapOverride > 0 && p.maxHpCapOverride < p.maxHealth)
                    {
                        float lockedRatio = 1f - Mathf.Clamp01((float)p.maxHpCapOverride / p.maxHealth);
                        GUI.color = new Color(0.54f, 0.012f, 0.012f, 0.85f);
                        GUI.DrawTexture(new Rect(hpRect.xMax - hpRect.width * lockedRatio, hpRect.y, hpRect.width * lockedRatio, hpRect.height), _whiteTex);
                    }
                    GUI.color = Color.white;
                    GUI.Label(hpRect, $"{Mathf.Max(0, p.currentHealth)} / {p.EffectiveMaxHealth}",
                        new GUIStyle(EditorBoldLabel()) { fontSize = 10, alignment = TextAnchor.MiddleCenter, normal = { textColor = Color.white } });
                }

                // Row 3: Mana Bar (left half) + Stamina Bar (right half)
                float subBarY = hpY + hpH + 4f;
                float halfW = (innerW - 4f) * 0.5f;

                Rect manaRect = new Rect(innerX, subBarY, halfW, 6f);
                GUI.DrawTexture(manaRect, _darkTex);
                float manaRatio = Mathf.Clamp01(p.currentMana / Mathf.Max(1f, p.maxMana));
                GUI.DrawTexture(new Rect(manaRect.x, manaRect.y, manaRect.width * manaRatio, manaRect.height), _manaBarTex);

                Rect staRect = new Rect(innerX + halfW + 4f, subBarY, halfW, 6f);
                GUI.DrawTexture(staRect, _darkTex);
                float staRatio = Mathf.Clamp01(p.currentStamina / Mathf.Max(1f, p.maxStamina));
                GUI.DrawTexture(new Rect(staRect.x, staRect.y, staRect.width * staRatio, staRect.height), staRatio < 0.25f ? _lowStaminaBarTex : _staminaBarTex);

                // Row 4: Weapon short tag
                GUI.Label(
                    new Rect(innerX, subBarY + 6f, innerW, 13f),
                    p.WeaponData != null ? p.WeaponData.vietnameseTitle : p.weaponType.ToString(),
                    new GUIStyle(GUI.skin.label) { fontSize = 9, normal = { textColor = new Color(0.75f, 0.84f, 0.94f, 0.90f) } }
                );

                curY += cardH + gapY;
            }

            // Shared Revive Counter Bar (❤️ Lượt cứu còn lại)
            Rect revBar = new Rect(leftX, curY, cardW, 24f);
            GUI.DrawTexture(revBar, _darkTex);
            if (raid.SharedRevivesMax > 0)
            {
                bool lowRev = raid.SharedRevivesRemaining <= 1;
                Color rCol = lowRev ? new Color(1f, 0.36f, 0.30f) : new Color(0.32f, 0.96f, 0.58f);
                DrawNeonBorder(revBar, new Color(rCol.r, rCol.g, rCol.b, 0.78f), 1.4f);

                string hearts = "";
                for (int hIdx = 0; hIdx < raid.SharedRevivesMax; hIdx++)
                {
                    hearts += (hIdx < raid.SharedRevivesRemaining) ? "❤️" : "🖤";
                }
                GUI.Label(
                    new Rect(revBar.x + 8f, revBar.y, revBar.width - 16f, revBar.height),
                    $"Lượt cứu còn lại: {raid.SharedRevivesRemaining}/{raid.SharedRevivesMax}  {hearts}",
                    new GUIStyle(EditorBoldLabel()) { fontSize = 11, alignment = TextAnchor.MiddleLeft, normal = { textColor = rCol } }
                );
            }
            else
            {
                DrawNeonBorder(revBar, new Color(0.55f, 0.65f, 0.78f, 0.55f), 1.2f);
                GUI.Label(
                    new Rect(revBar.x + 8f, revBar.y, revBar.width - 16f, revBar.height),
                    "⚔️ SOLO 1P — KHÔNG CÓ LƯỢT CỨU",
                    new GUIStyle(EditorBoldLabel()) { fontSize = 10, alignment = TextAnchor.MiddleCenter, normal = { textColor = new Color(0.80f, 0.88f, 0.96f) } }
                );
            }
        }

        private void DrawRaidSpectatorBottomBanner(float w, float h, BossRaidManager raid, bool isTrueSpectator)
        {
            float barW = Mathf.Clamp(w * 0.64f, 520f, 760f);
            float barH = 56f;
            Rect rect = new Rect((w - barW) * 0.5f, h - barH - 12f, barW, barH);

            GUI.DrawTexture(rect, _lolHudBgTex);
            Color borderCol = isTrueSpectator ? new Color(1f, 0.82f, 0.25f, 0.95f) : new Color(1f, 0.42f, 0.22f, 0.95f);
            DrawNeonBorder(rect, borderCol, 2f);

            var cam = GameManager.Instance != null ? GameManager.Instance.gameCamera : null;
            string camLabel = cam != null ? cam.GetRaidSpectatorCameraLabel() : "TOÀN CẢNH ĐỘI & BOSS";
            string topTitle = isTrueSpectator
                ? $"👁️ CHẾ ĐỘ KHÁN GIẢ (SPECTATOR)  •  {camLabel}"
                : $"✚ BẠN ĐANG GỤC NGÃ / CHỜ CỨU  •  {camLabel}";

            GUI.Label(
                new Rect(rect.x + 10f, rect.y + 4f, rect.width - 20f, 20f),
                topTitle,
                new GUIStyle(EditorBoldLabel()) { fontSize = 12, alignment = TextAnchor.MiddleCenter, normal = { textColor = borderCol } }
            );

            // Clickable camera mode pills + hotkey hint
            float btnY = rect.y + 27f;
            float btnH = 22f;
            int pCount = raid.RaidPlayers.Count;
            int totalBtns = 2 + pCount; // [0] Auto, [1..pCount] Players, [4] Boss
            float btnGap = 6f;
            float btnW = Mathf.Min(128f, (rect.width - 24f - btnGap * (totalBtns - 1)) / totalBtns);
            float startX = rect.x + (rect.width - (btnW * totalBtns + btnGap * (totalBtns - 1))) * 0.5f;
            int curMode = cam != null ? cam.raidSpectatorFocusMode : -1;

            int idx = 0;
            DrawSpectatorCamButton(new Rect(startX + (btnW + btnGap) * idx++, btnY, btnW, btnH), "[0] Toàn Cảnh", curMode == -1, () => cam?.SetRaidSpectatorCameraMode(-1));
            for (int p = 0; p < pCount; p++)
            {
                int capSlot = p;
                string lbl = $"[{p + 1}] Slot {raid.RaidPlayers[p].raidSlotIndex + 1}";
                DrawSpectatorCamButton(new Rect(startX + (btnW + btnGap) * idx++, btnY, btnW, btnH), lbl, curMode == capSlot, () => cam?.SetRaidSpectatorCameraMode(capSlot));
            }
            DrawSpectatorCamButton(new Rect(startX + (btnW + btnGap) * idx, btnY, btnW, btnH), "[4] Boss", curMode == 3, () => cam?.SetRaidSpectatorCameraMode(3));
        }

        private void DrawSpectatorCamButton(Rect rect, string label, bool active, System.Action onClick)
        {
            GUI.backgroundColor = active ? new Color(1f, 0.78f, 0.22f) : new Color(0.22f, 0.26f, 0.34f);
            if (GUI.Button(rect, label, new GUIStyle(GUI.skin.button) { fontSize = 10, fontStyle = FontStyle.Bold }))
            {
                ProceduralAudio.Play(SoundType.MenuClick, 0.55f);
                onClick?.Invoke();
            }
            GUI.backgroundColor = Color.white;
        }

        // =========================================================================
        // BOSS RAID MATCH OVER SCREEN (PARTY SCOREBOARD + REMATCH / LOBBY / MENU)
        // =========================================================================

        private void DrawBossRaidMatchOverScreen()
        {
            var raid = BossRaidManager.Instance;
            if (raid == null) return;

            if (!raid.IsNetworkClientMode)
            {
                raid.SyncLivePlayerStats();
            }

            float w = Screen.width;
            float h = Screen.height;
            GUI.DrawTexture(new Rect(0, 0, w, h), _pauseBackdropTex);

            float modalW = Mathf.Clamp(w * 0.76f, 620f, 820f);
            float modalH = Mathf.Min(h - 24f, 520f);
            Rect modalRect = new Rect((w - modalW) * 0.5f, (h - modalH) * 0.5f, modalW, modalH);

            GUI.DrawTexture(modalRect, _darkTex);

            bool won = raid.DidPartyWin;
            Color accent = won ? new Color(0.28f, 0.96f, 0.54f) : new Color(0.98f, 0.28f, 0.30f);
            DrawNeonBorder(modalRect, accent, 3f);

            float curY = modalRect.y + 16f;
            string headerText = won ? "🏆 CHIẾN THẮNG BOSS RAID!" : "☠ THẤT BẠI BOSS RAID";
            GUI.Label(
                new Rect(modalRect.x, curY, modalRect.width, 36f),
                headerText,
                new GUIStyle(_titleStyle) { fontSize = 26, normal = { textColor = accent } }
            );
            curY += 36f;

            BossMechanicController bmc = raid.RaidBoss != null ? raid.RaidBoss.bossMechanic : null;
            string bossTitle = GetRaidBossRuntimeTitle(raid, bmc);
            string clearTimeStr = FormatRaidTime(raid.ElapsedRaidTime);
            string subLine = $"{bossTitle}   •   Đội {raid.RaidPlayers.Count}P   •   ⏱ Thời gian: {clearTimeStr}";
            GUI.Label(
                new Rect(modalRect.x + 16f, curY, modalRect.width - 32f, 22f),
                subLine,
                new GUIStyle(_subStyle) { fontSize = 13, fontStyle = FontStyle.Bold, normal = { textColor = new Color(1f, 0.88f, 0.42f) } }
            );
            curY += 22f;

            if (!string.IsNullOrEmpty(raid.RaidResultReason))
            {
                GUI.Label(
                    new Rect(modalRect.x + 16f, curY, modalRect.width - 32f, 20f),
                    raid.RaidResultReason,
                    new GUIStyle(_subStyle) { fontSize = 11, normal = { textColor = new Color(0.84f, 0.90f, 0.98f) } }
                );
            }
            curY += 26f;

            // Party Scoreboard Table (1–3 Human Players)
            int rowCount = Mathf.Clamp(raid.RaidPlayers.Count, 1, BossRaidCatalog.MAX_ACTIVE_FIGHTERS);
            float tableH = 40f + rowCount * 44f + 16f;
            Rect tableRect = new Rect(modalRect.x + 22f, curY, modalRect.width - 44f, tableH);
            GUI.DrawTexture(tableRect, _pauseSnapBgTex);
            DrawNeonBorder(tableRect, new Color(1f, 0.84f, 0.30f, 0.55f), 1.6f);

            // Column widths: Name (32%), Total DMG (20%), Max Combo (16%), Parry (16%), Revives (16%)
            float col0W = tableRect.width * 0.32f;
            float col1W = tableRect.width * 0.20f;
            float col2W = tableRect.width * 0.16f;
            float col3W = tableRect.width * 0.16f;
            float col4W = tableRect.width - col0W - col1W - col2W - col3W;

            float hy = tableRect.y + 8f;
            GUIStyle headSt = new GUIStyle(EditorBoldLabel()) { fontSize = 11, alignment = TextAnchor.MiddleCenter, normal = { textColor = new Color(1f, 0.86f, 0.36f) } };
            GUIStyle headLeft = new GUIStyle(headSt) { alignment = TextAnchor.MiddleLeft };

            GUI.Label(new Rect(tableRect.x + 12f, hy, col0W - 12f, 24f), "CHIẾN BINH", headLeft);
            GUI.Label(new Rect(tableRect.x + col0W, hy, col1W, 24f), "⚔️ TỔNG SÁT THƯƠNG", headSt);
            GUI.Label(new Rect(tableRect.x + col0W + col1W, hy, col2W, 24f), "🔥 COMBO CAO NHẤT", headSt);
            GUI.Label(new Rect(tableRect.x + col0W + col1W + col2W, hy, col3W, 24f), "🛡️ PARRY", headSt);
            GUI.Label(new Rect(tableRect.x + col0W + col1W + col2W + col3W, hy, col4W, 24f), "✚ CỨU ĐỒNG ĐỘI", headSt);

            // Divider line
            GUI.color = new Color(1f, 0.84f, 0.30f, 0.35f);
            GUI.DrawTexture(new Rect(tableRect.x + 10f, hy + 26f, tableRect.width - 20f, 1.5f), _whiteTex);
            GUI.color = Color.white;

            // Find MVP (highest damage dealt)
            int mvpIndex = 0;
            int bestDmg = -1;
            for (int i = 0; i < rowCount && i < raid.MatchStats.Length; i++)
            {
                if (raid.MatchStats[i].totalDamageDealt > bestDmg)
                {
                    bestDmg = raid.MatchStats[i].totalDamageDealt;
                    mvpIndex = i;
                }
            }

            float rowY = hy + 34f;
            for (int i = 0; i < rowCount && i < raid.MatchStats.Length; i++)
            {
                RaidPlayerMatchStats st = raid.MatchStats[i];
                FighterController fp = i < raid.RaidPlayers.Count ? raid.RaidPlayers[i] : null;
                Color pCol = fp != null ? fp.themeColor : Color.cyan;
                bool isMvp = (rowCount > 1 && i == mvpIndex && st.totalDamageDealt > 0);

                Rect rowRect = new Rect(tableRect.x + 8f, rowY, tableRect.width - 16f, 38f);
                GUI.color = isMvp ? new Color(1f, 0.84f, 0.25f, 0.14f) : new Color(0.14f, 0.17f, 0.24f, 0.55f);
                GUI.DrawTexture(rowRect, _whiteTex);
                GUI.color = Color.white;

                string pLabel = !string.IsNullOrEmpty(st.playerName) ? st.playerName : $"Slot {i + 1}";
                if (isMvp) pLabel = $"★ {pLabel} [MVP]";

                GUIStyle nameSt = new GUIStyle(EditorBoldLabel()) { fontSize = 13, alignment = TextAnchor.MiddleLeft, normal = { textColor = isMvp ? new Color(1f, 0.90f, 0.35f) : pCol } };
                GUIStyle valSt = new GUIStyle(_titleStyle) { fontSize = 15, alignment = TextAnchor.MiddleCenter, normal = { textColor = Color.white } };
                GUIStyle dmgSt = new GUIStyle(valSt) { normal = { textColor = isMvp ? new Color(0.35f, 1f, 0.58f) : new Color(1f, 0.85f, 0.45f) } };

                GUI.Label(new Rect(tableRect.x + 14f, rowY, col0W - 18f, 38f), pLabel, nameSt);
                GUI.Label(new Rect(tableRect.x + col0W, rowY, col1W, 38f), $"{st.totalDamageDealt:N0}", dmgSt);
                GUI.Label(new Rect(tableRect.x + col0W + col1W, rowY, col2W, 38f), $"{st.highestCombo} HITS", valSt);
                GUI.Label(new Rect(tableRect.x + col0W + col1W + col2W, rowY, col3W, 38f), $"{st.parryCount}", valSt);
                GUI.Label(new Rect(tableRect.x + col0W + col1W + col2W + col3W, rowY, col4W, 38f), $"{st.revivesPerformed}", valSt);

                rowY += 44f;
            }

            // Action Buttons (Bottom of Modal)
            float btnAreaY = Mathf.Max(tableRect.yMax + 18f, modalRect.yMax - 150f);
            float btnW = modalRect.width - 80f;
            float btnX = modalRect.x + 40f;

            bool isRemoteClient = IsOnlineRaidRoomActive()
                && ShadowNetworkManager.Instance.CurrentRole == NetworkPlayRole.Client;

            if (isRemoteClient)
            {
                GUI.Label(
                    new Rect(btnX, btnAreaY + 8f, btnW, 30f),
                    "⏳ Đang chờ Chủ phòng (Host) quyết định Chơi Lại hoặc Về Lobby Raid...",
                    new GUIStyle(_subStyle) { fontSize = 13, fontStyle = FontStyle.Bold, normal = { textColor = new Color(1f, 0.88f, 0.38f) } }
                );

                GUI.backgroundColor = new Color(0.84f, 0.25f, 0.26f);
                if (GUI.Button(new Rect(btnX, btnAreaY + 52f, btnW, 42f), "🏠  RỜI PHÒNG & VỀ MENU CHÍNH", _buttonStyle))
                {
                    ProceduralAudio.Play(SoundType.MenuClick, 0.8f);
                    ReturnFromBossRaidToMainMenu();
                }
            }
            else
            {
                GUI.backgroundColor = new Color(0.14f, 0.86f, 0.42f);
                if (GUI.Button(new Rect(btnX, btnAreaY, btnW, 42f), "⚔️  CHƠI LẠI BOSS RAID (REMATCH)", _buttonStyle))
                {
                    ProceduralAudio.Play(SoundType.MenuClick, 0.85f);
                    RestartBossRaidMatch();
                }

                float halfGap = 10f;
                float halfBtnW = (btnW - halfGap) * 0.5f;
                float row2Y = btnAreaY + 52f;

                GUI.backgroundColor = new Color(0.88f, 0.54f, 0.16f);
                if (GUI.Button(new Rect(btnX, row2Y, halfBtnW, 40f), "⚙️  VỀ LOBBY BOSS RAID", _buttonStyle))
                {
                    ProceduralAudio.Play(SoundType.MenuClick, 0.8f);
                    ReturnFromBossRaidToLobby();
                }

                GUI.backgroundColor = new Color(0.78f, 0.24f, 0.26f);
                if (GUI.Button(new Rect(btnX + halfBtnW + halfGap, row2Y, halfBtnW, 40f), "🏠  VỀ MENU CHÍNH", _buttonStyle))
                {
                    ProceduralAudio.Play(SoundType.MenuClick, 0.8f);
                    ReturnFromBossRaidToMainMenu();
                }
            }
            GUI.backgroundColor = Color.white;
        }

        public bool RestartBossRaidMatch()
        {
            if (GameManager.Instance != null && GameManager.Instance.IsPaused)
            {
                GameManager.Instance.ResumeGame();
            }
            if (IsOnlineRaidRoomActive())
            {
                var net = ShadowNetworkManager.Instance;
                if (net.CurrentRole != NetworkPlayRole.Host) return false;
                return net.HostStartNetworkRaidMatch();
            }
            return TryStartBossRaidFromLobby();
        }

        public void ReturnFromBossRaidToLobby()
        {
            if (GameManager.Instance != null && GameManager.Instance.IsPaused)
            {
                GameManager.Instance.ResumeGame();
            }
            if (IsOnlineRaidRoomActive())
            {
                var net = ShadowNetworkManager.Instance;
                if (net.CurrentRole == NetworkPlayRole.Host)
                {
                    net.HostReturnRaidToLobby();
                    return;
                }
                // Remote client leaving match voluntarily exits the online room cleanly
                ReturnFromBossRaidToMainMenu();
                return;
            }

            if (BossRaidManager.IsRaidActiveGlobal)
            {
                BossRaidManager.Instance.CleanupRaid(restorePvpDefaults: false);
            }
            EnterBossRaidLobbyScreen(fromOnlineHub: _raidEnteredFromOnlineHub);
        }

        public void ReturnFromBossRaidToMainMenu()
        {
            if (GameManager.Instance != null && GameManager.Instance.IsPaused)
            {
                GameManager.Instance.ResumeGame();
            }
            if (BossRaidManager.IsRaidActiveGlobal)
            {
                BossRaidManager.Instance.CleanupRaid(restorePvpDefaults: true);
            }
            LeaveBossRaidLobbyToMainMenu();
            matchState = MatchState.Selection;
            currentMenuMode = GameMenuMode.MainMenu;
            ResetArenaAndPositions();
        }
    }
}
