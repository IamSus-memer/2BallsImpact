#if !(UNITY_STANDALONE_WIN || UNITY_STANDALONE_LINUX || UNITY_STANDALONE_OSX || STEAMWORKS_WIN || STEAMWORKS_LIN_OSX)
#define DISABLESTEAMWORKS
#endif

using System;
using System.Collections.Generic;
using UnityEngine;
using Mirror;
using ShadowFight2D.Audio;
using ShadowFight2D.Core;
using ShadowFight2D.Fighters;
using ShadowFight2D.Raid;
using ShadowFight2D.UI;
#if !DISABLESTEAMWORKS
using Steamworks;
#endif

namespace ShadowFight2D.Network
{
    /// <summary>
    /// Unified 4-person Co-op Boss Raid room manager on top of Mirror (both LAN/KCP and Steam/FizzySteamworks).
    /// Supports up to 4 connected members: max 3 active human fighters + Spectators (0 AI ally bots),
    /// real-time Lobby loadout synchronization across all screens, Fighter <-> Spectator role switching,
    /// zero-trust Host loadout sanitization (blocking Final Boss items), and safe mid-match disconnects.
    /// Completely isolated from PvP 1v1 via isBossRaidNetworkSession.
    /// </summary>
    public partial class ShadowNetworkManager
    {
        public const int RAID_MAX_ROOM_MEMBERS = BossRaidCatalog.MAX_ROOM_PLAYERS;      // 4 (unified LAN & Steam)
        public const int RAID_MAX_FIGHTER_SLOTS = BossRaidCatalog.MAX_ACTIVE_FIGHTERS;  // 3 active fighters max

        public bool isBossRaidNetworkSession { get; private set; } = false;
        public RaidBossId raidSelectedBossId = RaidBossId.Elite1_GrandBrother;

        // Server-authoritative 3 combat slots (-1 = empty, >=0 = Mirror connId; 0 = Host)
        public readonly int[] raidSlotConnIds = new int[RAID_MAX_FIGHTER_SLOTS] { -1, -1, -1 };
        public readonly RaidPlayerLoadout[] raidSlotLoadouts = new RaidPlayerLoadout[RAID_MAX_FIGHTER_SLOTS];

        private readonly List<int> _raidSpectatorConnIds = new List<int>();
        private readonly Dictionary<int, string> _raidMemberNames = new Dictionary<int, string>();
        private readonly HashSet<int> _raidPendingJoinConns = new HashSet<int>();

        // Local client/host cached assignment & latest lobby broadcast
        public int raidLocalAssignedSlot { get; private set; } = -1; // 0..2 = Fighter, -1 = Spectator
        public bool raidLocalIsSpectator => raidLocalAssignedSlot < 0;
        public RaidLobbyStateMsg latestRaidLobbyState { get; private set; }

        public event Action<RaidLobbyStateMsg> OnRaidLobbyStateUpdated;
        public event Action<RaidMatchControlMsg> OnRaidMatchControlReceived;

        public int RaidActiveFighterCount
        {
            get
            {
                int c = 0;
                for (int i = 0; i < RAID_MAX_FIGHTER_SLOTS; i++)
                {
                    if (raidSlotConnIds[i] != -1) c++;
                }
                return c;
            }
        }

        public int RaidSpectatorCount => _raidSpectatorConnIds.Count;
        public int RaidTotalRoomMembers => RaidActiveFighterCount + _raidSpectatorConnIds.Count;

        public void InitializeDefaultRaidSlotLoadouts()
        {
            for (int i = 0; i < RAID_MAX_FIGHTER_SLOTS; i++)
            {
                raidSlotLoadouts[i] = RaidPlayerLoadout.CreateDefault(i);
                raidSlotConnIds[i] = -1;
            }
        }

        public void ClearBossRaidRoomState()
        {
            isBossRaidNetworkSession = false;
            raidLocalAssignedSlot = -1;
            _raidSpectatorConnIds.Clear();
            _raidMemberNames.Clear();
            _raidPendingJoinConns.Clear();
            InitializeDefaultRaidSlotLoadouts();
            latestRaidLobbyState = BuildRaidLobbyStateMsg("");
            BossRaidNetworkBridge.ClearAllClientProxies();

            if (BossRaidManager.IsRaidActiveGlobal)
            {
                BossRaidManager.Instance.CleanupRaid(restorePvpDefaults: true);
            }
        }

        // =========================================================================
        // UNIFIED 4-PERSON HOST / JOIN ENTRY POINTS (LAN KCP & STEAM FIZZY)
        // =========================================================================

        public void StartLanBossRaidHost(bool hostAsSpectator = false)
        {
            PrepareCleanStateForBossRaidSession();
            if (!SetTransportMode(NetworkTransportMode.LanIP)) return;

            BeginBossRaidHostInternal(hostAsSpectator, isSteam: false);
        }

        public void JoinLanBossRaidMatch(string ip, bool asSpectator = false)
        {
            PrepareCleanStateForBossRaidSession();
            if (!SetTransportMode(NetworkTransportMode.LanIP)) return;

            isBossRaidNetworkSession = true;
            desiredJoinAsSpectator = asSpectator;
            raidLocalAssignedSlot = -1;
            if (string.IsNullOrWhiteSpace(ip)) ip = "127.0.0.1";
            networkAddress = ip.Trim();
            ConnectedTargetLabel = $"{networkAddress}:7777";

            Debug.Log($"[BossRaidNet] Connecting LAN Boss Raid client to {networkAddress}:7777 (asSpectator={asSpectator})...");
            StartClient();

            if (FightHUD.Instance != null)
            {
                FightHUD.Instance.currentMenuMode = GameMenuMode.BossRaidSetup;
                FightHUD.Instance.ShowBanner($"[RAID LAN] ĐANG KẾT NỐI PHÒNG 4 NGƯỜI TẠI {networkAddress}:7777...", 3.5f);
            }
        }

        public void StartSteamBossRaidHost(bool hostAsSpectator = false)
        {
            PrepareCleanStateForBossRaidSession();
            if (!SetTransportMode(NetworkTransportMode.Steam)) return;

            BeginBossRaidHostInternal(hostAsSpectator, isSteam: true);
        }

        public void JoinSteamBossRaidMatch(string hostSteamId64, string hostDisplayName = null, bool asSpectator = false)
        {
            if (string.IsNullOrWhiteSpace(hostSteamId64) || !ulong.TryParse(hostSteamId64.Trim(), out ulong parsedSteamId) || parsedSteamId == 0)
            {
                if (FightHUD.Instance != null)
                    FightHUD.Instance.ShowBanner("[RAID STEAM] STEAM ID64 KHÔNG HỢP LỆ!", 4f);
                return;
            }

#if !DISABLESTEAMWORKS
            if (!SteamManager.Initialized)
            {
                if (FightHUD.Instance != null)
                    FightHUD.Instance.ShowBanner("[RAID STEAM] CHƯA KẾT NỐI ĐƯỢC STEAM! HÃY MỞ STEAM CLIENT TRƯỚC.", 4.5f);
                return;
            }
            if (parsedSteamId == SteamUser.GetSteamID().m_SteamID)
            {
                if (FightHUD.Instance != null)
                    FightHUD.Instance.ShowBanner("[RAID STEAM] KHÔNG THỂ TỰ KẾT NỐI VÀO STEAM ID CỦA CHÍNH BẠN!", 4.5f);
                return;
            }
#endif

            PrepareCleanStateForBossRaidSession();
            if (!SetTransportMode(NetworkTransportMode.Steam)) return;

            isBossRaidNetworkSession = true;
            desiredJoinAsSpectator = asSpectator;
            raidLocalAssignedSlot = -1;
            networkAddress = parsedSteamId.ToString();
            ConnectedTargetLabel = string.IsNullOrEmpty(hostDisplayName) ? networkAddress : hostDisplayName;

            Debug.Log($"[BossRaidNet] Connecting Steam Boss Raid client to {networkAddress} (asSpectator={asSpectator})...");
            StartClient();

            if (FightHUD.Instance != null)
            {
                FightHUD.Instance.currentMenuMode = GameMenuMode.BossRaidSetup;
                FightHUD.Instance.ShowBanner($"[RAID STEAM] ĐANG KẾT NỐI PHÒNG BOSS RAID CỦA {ConnectedTargetLabel}...", 3.5f);
            }
        }

        private void PrepareCleanStateForBossRaidSession()
        {
            if (FightHUD.Instance != null && (FightHUD.Instance.matchState != MatchState.Selection || FightHUD.Instance.isStoryModeMatch || FightHUD.Instance.HasActiveStoryModal))
            {
                FightHUD.Instance.EndMatchAndReset(false);
            }
            if (IsNetworkActive)
            {
                StopMatch(leaveSteamLobby: false);
            }
            ClearSpectatorAndReplacementState();
            ClearBossRaidRoomState();
        }

        private void BeginBossRaidHostInternal(bool asSpectator, bool isSteam)
        {
            isBossRaidNetworkSession = true;
            hostAsSpectator = asSpectator;
            desiredJoinAsSpectator = asSpectator;
            maxConnections = RAID_MAX_ROOM_MEMBERS;
            ConnectedClientsCount = 0;

            string localName = GetLocalDisplayName(isSteam ? "Steam Host" : "LAN Host");
            ConnectedTargetLabel = isSteam ? localName : $"{GetLocalIPv4()}:7777";

            // Seat Host (connId = 0) into Slot 0 or Spectator immediately
            ServerAssignRaidJoin(0, localName, asSpectator, out int hostSlot, out _, out _);
            raidLocalAssignedSlot = hostSlot;

            StartHost();

            if (isSteam && SteamLobbyManager.Instance != null)
            {
                SteamLobbyManager.Instance.UpdateLobbyPlayerCount(RaidActiveFighterCount, RAID_MAX_FIGHTER_SLOTS);
            }

            BroadcastRaidLobbyState(isSteam
                ? $"Phòng Boss Raid Steam 4 người đã mở ({localName})"
                : $"Phòng Boss Raid LAN 4 người đã mở ({ConnectedTargetLabel})");

            if (FightHUD.Instance != null)
            {
                FightHUD.Instance.currentMenuMode = GameMenuMode.BossRaidSetup;
                string msg = isSteam
                    ? "[RAID STEAM] PHÒNG 4 NGƯỜI ĐÃ MỞ (TỐI ĐA 3 ĐÁNH CHÍNH + KHÁN GIẢ)!"
                    : $"[RAID LAN] PHÒNG 4 NGƯỜI ĐÃ MỞ TẠI {ConnectedTargetLabel}!";
                FightHUD.Instance.ShowBanner(msg, 4.5f);
            }
        }

        private string GetLocalDisplayName(string fallback)
        {
#if !DISABLESTEAMWORKS
            if (SteamManager.Initialized)
            {
                string n = SteamFriends.GetPersonaName();
                if (!string.IsNullOrWhiteSpace(n)) return n;
            }
#endif
            return fallback;
        }

        // =========================================================================
        // MIRROR SERVER & CLIENT HANDLER REGISTRATION
        // =========================================================================

        private void RegisterRaidServerHandlers()
        {
            NetworkServer.RegisterHandler<RaidJoinRoleMsg>(OnServerReceiveRaidJoinRole);
            NetworkServer.RegisterHandler<RaidRoleSwitchRequestMsg>(OnServerReceiveRaidRoleSwitch);
            NetworkServer.RegisterHandler<RaidSlotConfigMsg>(OnServerReceiveRaidSlotConfig);
            NetworkServer.RegisterHandler<RaidBossSelectMsg>(OnServerReceiveRaidBossSelect);
            NetworkServer.RegisterHandler<RaidInputMsg>(OnServerReceiveRaidInput);
        }

        private void RegisterRaidClientHandlers()
        {
            NetworkClient.RegisterHandler<RaidRoleAssignMsg>(OnClientReceiveRaidRoleAssign);
            NetworkClient.RegisterHandler<RaidLobbyStateMsg>(OnClientReceiveRaidLobbyState);
            NetworkClient.RegisterHandler<RaidRoomRejectedMsg>(OnClientReceiveRaidRoomRejected);
            NetworkClient.RegisterHandler<RaidMatchControlMsg>(OnClientReceiveRaidMatchControl);
            NetworkClient.RegisterHandler<RaidFighterSyncMsg>(OnClientReceiveRaidFighterSync);
            NetworkClient.RegisterHandler<RaidBossStateMsg>(OnClientReceiveRaidBossState);
            NetworkClient.RegisterHandler<RaidVfxEventMsg>(OnClientReceiveRaidVfxEvent);
            NetworkClient.RegisterHandler<RaidSoundEventMsg>(OnClientReceiveRaidSoundEvent);
            NetworkClient.RegisterHandler<RaidWorldEntitySyncMsg>(OnClientReceiveRaidWorldEntitySync);
        }

        private void HandleRaidServerConnect(NetworkConnectionToClient conn)
        {
            ConnectedClientsCount++;

            // Host local connection (connId == 0) already seated in BeginBossRaidHostInternal
            if (CurrentRole == NetworkPlayRole.Host && conn.connectionId == 0)
            {
                conn.Send(new RaidRoleAssignMsg
                {
                    assignedSlotIndex = raidLocalAssignedSlot,
                    isSpectator = raidLocalAssignedSlot < 0,
                    isHost = true
                });
                conn.Send(BuildRaidLobbyStateMsg(""));
                return;
            }

            // Enforce strict 4-person unified room limit (LAN & Steam)
            if (RaidTotalRoomMembers >= RAID_MAX_ROOM_MEMBERS)
            {
                conn.Send(new RaidRoomRejectedMsg
                {
                    reason = $"Phòng Boss Raid đã đủ tối đa {RAID_MAX_ROOM_MEMBERS} người!"
                });
                conn.Disconnect();
                return;
            }

            _raidPendingJoinConns.Add(conn.connectionId);
        }

        private void HandleRaidServerDisconnect(NetworkConnectionToClient conn)
        {
            ConnectedClientsCount = Mathf.Max(0, ConnectedClientsCount - 1);
            _raidPendingJoinConns.Remove(conn.connectionId);

            ServerRemoveRaidMember(conn.connectionId, out string leftName, out int vacatedSlot);

            if (SteamLobbyManager.Instance != null)
            {
                SteamLobbyManager.Instance.UpdateLobbyPlayerCount(RaidActiveFighterCount, RAID_MAX_FIGHTER_SLOTS);
            }

            string banner = vacatedSlot >= 0
                ? $"[RAID] CHIẾN BINH SLOT {vacatedSlot + 1} ({leftName}) ĐÃ RỜI PHÒNG!"
                : $"[RAID] KHÁN GIẢ ({leftName}) ĐÃ RỜI PHÒNG.";

            BroadcastRaidLobbyState(banner);

            if (BossRaidManager.IsRaidActiveGlobal && vacatedSlot >= 0)
            {
                NetworkServer.SendToAll(new RaidMatchControlMsg
                {
                    command = 4, // MemberLeftMidMatch
                    bossId = (int)raidSelectedBossId,
                    partyWon = false,
                    bannerText = banner
                });
            }

            if (FightHUD.Instance != null)
            {
                FightHUD.Instance.ShowBanner(banner, 3.5f);
            }
        }

        private void HandleRaidClientConnect()
        {
            if (NetworkServer.active) return;

            NetworkClient.Send(new RaidJoinRoleMsg
            {
                wantSpectator = desiredJoinAsSpectator,
                playerName = GetLocalDisplayName("Chiến Binh")
            });
        }

        private void HandleRaidClientDisconnect()
        {
            if (!NetworkServer.active)
            {
                ClearBossRaidRoomState();
            }
        }

        // =========================================================================
        // SERVER-AUTHORITATIVE ROOM LOGIC (PURE & TESTABLE IN UNITY ENGINE)
        // =========================================================================

        public bool ServerAssignRaidJoin(
            int connId,
            string playerName,
            bool wantSpectator,
            out int assignedSlot,
            out bool rejected,
            out string rejectReason)
        {
            assignedSlot = -1;
            rejected = false;
            rejectReason = "";

            bool alreadyInRoom = IsConnInRaidRoom(connId);
            if (!alreadyInRoom && RaidTotalRoomMembers >= RAID_MAX_ROOM_MEMBERS)
            {
                rejected = true;
                rejectReason = $"Phòng Boss Raid đã đủ tối đa {RAID_MAX_ROOM_MEMBERS} người!";
                return false;
            }

            string cleanName = string.IsNullOrWhiteSpace(playerName) ? $"Người chơi #{connId}" : playerName.Trim();
            if (cleanName.Length > 20) cleanName = cleanName.Substring(0, 20);
            _raidMemberNames[connId] = cleanName;

            // Remove from any previous position first (idempotent)
            RemoveConnFromSlotsAndSpectators(connId);

            bool matchInProgress = BossRaidManager.IsRaidActiveGlobal;
            bool tryFighter = !wantSpectator && !matchInProgress;

            if (tryFighter)
            {
                int freeSlot = FindFirstEmptyRaidSlot();
                if (freeSlot >= 0)
                {
                    raidSlotConnIds[freeSlot] = connId;
                    RaidPlayerLoadout lo = RaidPlayerLoadout.CreateDefault(freeSlot, cleanName);
                    lo.colorIndex = PickNonDuplicateRaidColor(lo.colorIndex, freeSlot);
                    lo.Sanitize();
                    raidSlotLoadouts[freeSlot] = lo;
                    assignedSlot = freeSlot;
                    if (connId == 0) raidLocalAssignedSlot = freeSlot;
                    return true;
                }
            }

            // Fallback or explicit Spectator
            if (!_raidSpectatorConnIds.Contains(connId))
            {
                _raidSpectatorConnIds.Add(connId);
            }
            assignedSlot = -1;
            if (connId == 0) raidLocalAssignedSlot = -1;
            return true;
        }

        public bool ServerSwitchRaidRole(int connId, bool wantSpectator, int preferredSlot, out int newSlot, out string statusMessage)
        {
            newSlot = FindRaidSlotOfConn(connId);
            statusMessage = "";

            if (!IsConnInRaidRoom(connId))
            {
                statusMessage = "Kết nối chưa ở trong phòng Boss Raid.";
                return false;
            }

            if (BossRaidManager.IsRaidActiveGlobal)
            {
                statusMessage = "Không thể đổi vai trò khi trận Boss Raid đang diễn ra!";
                return false;
            }

            string memberName = _raidMemberNames.TryGetValue(connId, out string n) ? n : $"Người chơi #{connId}";

            if (wantSpectator)
            {
                if (newSlot >= 0)
                {
                    raidSlotConnIds[newSlot] = -1;
                    raidSlotLoadouts[newSlot] = RaidPlayerLoadout.CreateDefault(newSlot);
                }
                if (!_raidSpectatorConnIds.Contains(connId))
                {
                    _raidSpectatorConnIds.Add(connId);
                }
                newSlot = -1;
                if (connId == 0)
                {
                    raidLocalAssignedSlot = -1;
                    hostAsSpectator = true;
                }
                statusMessage = $"{memberName} chuyển sang chế độ Khán Giả.";
                return true;
            }

            // Want Fighter role (specific empty slot or first available 0..2)
            int targetSlot = -1;
            if (preferredSlot >= 0 && preferredSlot < RAID_MAX_FIGHTER_SLOTS)
            {
                if (raidSlotConnIds[preferredSlot] == -1 || raidSlotConnIds[preferredSlot] == connId)
                {
                    targetSlot = preferredSlot;
                }
            }
            if (targetSlot < 0)
            {
                targetSlot = FindFirstEmptyRaidSlot();
            }

            if (targetSlot < 0)
            {
                statusMessage = "Đã đủ 3 người đánh chính! Hãy ở chế độ Khán Giả hoặc chờ trống slot.";
                return false;
            }

            // Preserve existing loadout if switching between two fighter slots
            RaidPlayerLoadout carried = (newSlot >= 0)
                ? raidSlotLoadouts[newSlot]
                : RaidPlayerLoadout.CreateDefault(targetSlot, memberName);

            if (newSlot >= 0 && newSlot != targetSlot)
            {
                raidSlotConnIds[newSlot] = -1;
                raidSlotLoadouts[newSlot] = RaidPlayerLoadout.CreateDefault(newSlot);
            }
            _raidSpectatorConnIds.Remove(connId);

            raidSlotConnIds[targetSlot] = connId;
            carried.slotIndex = targetSlot;
            carried.playerName = memberName;
            carried.isReady = false;
            carried.Sanitize();
            raidSlotLoadouts[targetSlot] = carried;

            newSlot = targetSlot;
            if (connId == 0)
            {
                raidLocalAssignedSlot = targetSlot;
                hostAsSpectator = false;
            }
            statusMessage = $"{memberName} vào vị trí Chiến Binh Slot {targetSlot + 1}.";
            return true;
        }

        public bool ServerApplyRaidSlotConfig(int connId, RaidSlotConfigMsg cfg)
        {
            if (cfg.slotIndex < 0 || cfg.slotIndex >= RAID_MAX_FIGHTER_SLOTS) return false;
            // Ownership check: only the owner of this slot can edit it
            if (raidSlotConnIds[cfg.slotIndex] != connId) return false;

            string memberName = _raidMemberNames.TryGetValue(connId, out string n) ? n : $"Chiến Binh {cfg.slotIndex + 1}";
            RaidPlayerLoadout updated = new RaidPlayerLoadout
            {
                slotIndex = cfg.slotIndex,
                playerName = memberName,
                skin = (SkinType)cfg.skinType,
                colorIndex = cfg.colorIndex,
                weapon = (WeaponType)cfg.weaponType,
                skill1 = (SkillId)cfg.skill1,
                skill2 = (SkillId)cfg.skill2,
                isReady = cfg.isReady
            };

            // Zero-trust Host sanitization: strips any Final Boss weapons/skills or Boss skins
            updated.Sanitize();
            raidSlotLoadouts[cfg.slotIndex] = updated;
            return true;
        }

        public bool ServerSelectRaidBoss(int connId, RaidBossId bossId)
        {
            // Only Host (connId == 0) may pick the Raid Boss
            if (connId != 0) return false;
            int idx = Mathf.Clamp((int)bossId, 0, BossRaidCatalog.Bosses.Length - 1);
            RaidBossId candidate = (RaidBossId)idx;
            if (BossRaidCatalog.IsBossSealed(candidate)) return false;
            raidSelectedBossId = candidate;
            return true;
        }

        public void ServerRemoveRaidMember(int connId, out string leftName, out int vacatedSlot)
        {
            leftName = _raidMemberNames.TryGetValue(connId, out string n) ? n : $"Người chơi #{connId}";
            _raidMemberNames.Remove(connId);

            vacatedSlot = FindRaidSlotOfConn(connId);
            if (vacatedSlot >= 0)
            {
                raidSlotConnIds[vacatedSlot] = -1;
                raidSlotLoadouts[vacatedSlot] = RaidPlayerLoadout.CreateDefault(vacatedSlot);

                // Safe mid-match disconnect: cleanly eliminate disconnected fighter & retarget Boss Aggro (NEVER spawn AI bot!)
                if (BossRaidManager.IsRaidActiveGlobal)
                {
                    var raidPlayers = BossRaidManager.Instance.RaidPlayers;
                    for (int i = 0; i < raidPlayers.Count; i++)
                    {
                        FighterController fp = raidPlayers[i];
                        if (fp != null && fp.raidSlotIndex == vacatedSlot && !fp.IsDead)
                        {
                            fp.ForceKillFromRaidWipe();
                            break;
                        }
                    }
                    BossRaidManager.Instance.ReevaluateAggroTarget();
                }
            }
            _raidSpectatorConnIds.Remove(connId);
        }

        public RaidLobbyStateMsg BuildRaidLobbyStateMsg(string banner = "")
        {
            var slotStates = new RaidSlotStateNet[RAID_MAX_FIGHTER_SLOTS];
            for (int i = 0; i < RAID_MAX_FIGHTER_SLOTS; i++)
            {
                int cid = raidSlotConnIds[i];
                bool occupied = cid != -1;
                RaidPlayerLoadout lo = raidSlotLoadouts[i];
                lo.Sanitize();
                slotStates[i] = new RaidSlotStateNet
                {
                    slotIndex = i,
                    isOccupied = occupied,
                    connectionId = cid,
                    playerName = occupied && _raidMemberNames.TryGetValue(cid, out string nm) ? nm : "",
                    skinType = (int)lo.skin,
                    colorIndex = lo.colorIndex,
                    weaponType = (int)lo.weapon,
                    skill1 = (int)lo.skill1,
                    skill2 = (int)lo.skill2,
                    isReady = occupied && lo.isReady
                };
            }

            var specStates = new RaidSpectatorInfoNet[_raidSpectatorConnIds.Count];
            for (int i = 0; i < _raidSpectatorConnIds.Count; i++)
            {
                int scid = _raidSpectatorConnIds[i];
                specStates[i] = new RaidSpectatorInfoNet
                {
                    connectionId = scid,
                    playerName = _raidMemberNames.TryGetValue(scid, out string nm) ? nm : $"Khán Giả #{scid}"
                };
            }

            return new RaidLobbyStateMsg
            {
                selectedBossId = (int)raidSelectedBossId,
                maxRoomMembers = RAID_MAX_ROOM_MEMBERS,
                totalRoomMembers = RaidTotalRoomMembers,
                isMatchInProgress = BossRaidManager.IsRaidActiveGlobal,
                slots = slotStates,
                spectators = specStates,
                statusBanner = banner ?? ""
            };
        }

        public void BroadcastRaidLobbyState(string banner = "")
        {
            RaidLobbyStateMsg msg = BuildRaidLobbyStateMsg(banner);
            latestRaidLobbyState = msg;
            OnRaidLobbyStateUpdated?.Invoke(msg);

            if (NetworkServer.active)
            {
                NetworkServer.SendToAll(msg);
            }
        }

        // =========================================================================
        // SERVER NETWORK MESSAGE HANDLERS
        // =========================================================================

        private void OnServerReceiveRaidJoinRole(NetworkConnectionToClient conn, RaidJoinRoleMsg msg)
        {
            _raidPendingJoinConns.Remove(conn.connectionId);

            bool ok = ServerAssignRaidJoin(conn.connectionId, msg.playerName, msg.wantSpectator, out int assignedSlot, out bool rejected, out string rejectReason);
            if (!ok || rejected)
            {
                conn.Send(new RaidRoomRejectedMsg { reason = rejectReason });
                conn.Disconnect();
                return;
            }

            conn.Send(new RaidRoleAssignMsg
            {
                assignedSlotIndex = assignedSlot,
                isSpectator = assignedSlot < 0,
                isHost = conn.connectionId == 0
            });

            if (SteamLobbyManager.Instance != null)
            {
                SteamLobbyManager.Instance.UpdateLobbyPlayerCount(RaidActiveFighterCount, RAID_MAX_FIGHTER_SLOTS);
            }

            string joinName = _raidMemberNames.TryGetValue(conn.connectionId, out string nm) ? nm : $"Người chơi #{conn.connectionId}";
            string banner = assignedSlot >= 0
                ? $"[RAID] {joinName} ĐÃ VÀO SLOT {assignedSlot + 1}!"
                : $"[RAID] {joinName} ĐÃ VÀO VỚI TƯ CÁCH KHÁN GIẢ!";

            BroadcastRaidLobbyState(banner);
            ProceduralAudio.Play(SoundType.Parry, 0.9f);
        }

        private void OnServerReceiveRaidRoleSwitch(NetworkConnectionToClient conn, RaidRoleSwitchRequestMsg msg)
        {
            bool changed = ServerSwitchRaidRole(conn.connectionId, msg.wantSpectator, msg.preferredSlot, out int newSlot, out string status);
            if (!changed)
            {
                conn.Send(BuildRaidLobbyStateMsg(status));
                return;
            }

            conn.Send(new RaidRoleAssignMsg
            {
                assignedSlotIndex = newSlot,
                isSpectator = newSlot < 0,
                isHost = conn.connectionId == 0
            });

            if (SteamLobbyManager.Instance != null)
            {
                SteamLobbyManager.Instance.UpdateLobbyPlayerCount(RaidActiveFighterCount, RAID_MAX_FIGHTER_SLOTS);
            }

            BroadcastRaidLobbyState(status);
        }

        private void OnServerReceiveRaidSlotConfig(NetworkConnectionToClient conn, RaidSlotConfigMsg msg)
        {
            if (ServerApplyRaidSlotConfig(conn.connectionId, msg))
            {
                BroadcastRaidLobbyState("");
            }
        }

        private void OnServerReceiveRaidBossSelect(NetworkConnectionToClient conn, RaidBossSelectMsg msg)
        {
            if (ServerSelectRaidBoss(conn.connectionId, (RaidBossId)msg.bossId))
            {
                RaidBossEntry entry = BossRaidCatalog.GetBoss(raidSelectedBossId);
                BroadcastRaidLobbyState($"Host đã chọn Boss: {entry.raidDisplayName}");
            }
        }

        private void OnServerReceiveRaidInput(NetworkConnectionToClient conn, RaidInputMsg msg)
        {
            if (!BossRaidManager.IsRaidActiveGlobal) return;
            int ownedSlot = FindRaidSlotOfConn(conn.connectionId);
            if (ownedSlot < 0 || ownedSlot != msg.slotIndex) return;

            var raidPlayers = BossRaidManager.Instance.RaidPlayers;
            for (int i = 0; i < raidPlayers.Count; i++)
            {
                FighterController fp = raidPlayers[i];
                if (fp != null && fp.raidSlotIndex == ownedSlot && !fp.IsDead && !fp.isDowned)
                {
                    fp.ExecuteNetworkInputs(
                        msg.horizontal, msg.vertical,
                        msg.jump, msg.dash, msg.attack,
                        msg.heavy, msg.skill1, msg.skill2, msg.block
                    );
                    return;
                }
            }
        }

        // =========================================================================
        // CLIENT NETWORK MESSAGE HANDLERS
        // =========================================================================

        private void OnClientReceiveRaidRoleAssign(RaidRoleAssignMsg msg)
        {
            raidLocalAssignedSlot = msg.isSpectator ? -1 : msg.assignedSlotIndex;
            if (FightHUD.Instance != null)
            {
                string label = raidLocalAssignedSlot >= 0
                    ? $"[RAID] BẠN ĐANG Ở VỊ TRÍ CHIẾN BINH SLOT {raidLocalAssignedSlot + 1}!"
                    : "[RAID] BẠN ĐANG Ở CHẾ ĐỘ KHÁN GIẢ!";
                FightHUD.Instance.ShowBanner(label, 3.5f);
            }
        }

        private void OnClientReceiveRaidLobbyState(RaidLobbyStateMsg msg)
        {
            latestRaidLobbyState = msg;
            raidSelectedBossId = (RaidBossId)Mathf.Clamp(msg.selectedBossId, 0, BossRaidCatalog.Bosses.Length - 1);

            if (!NetworkServer.active && msg.slots != null)
            {
                for (int i = 0; i < RAID_MAX_FIGHTER_SLOTS && i < msg.slots.Length; i++)
                {
                    RaidSlotStateNet s = msg.slots[i];
                    raidSlotConnIds[i] = s.isOccupied ? s.connectionId : -1;
                    raidSlotLoadouts[i] = new RaidPlayerLoadout
                    {
                        slotIndex = i,
                        playerName = s.playerName ?? "",
                        skin = (SkinType)s.skinType,
                        colorIndex = s.colorIndex,
                        weapon = (WeaponType)s.weaponType,
                        skill1 = (SkillId)s.skill1,
                        skill2 = (SkillId)s.skill2,
                        isReady = s.isReady
                    };
                    raidSlotLoadouts[i].Sanitize();
                }
            }

            OnRaidLobbyStateUpdated?.Invoke(msg);
        }

        private void OnClientReceiveRaidRoomRejected(RaidRoomRejectedMsg msg)
        {
            string reason = string.IsNullOrEmpty(msg.reason) ? "Không thể tham gia phòng Boss Raid." : msg.reason;
            if (FightHUD.Instance != null)
            {
                FightHUD.Instance.ShowBanner($"[RAID] {reason}", 4.5f);
            }
        }

        private void OnClientReceiveRaidMatchControl(RaidMatchControlMsg msg)
        {
            OnRaidMatchControlReceived?.Invoke(msg);

            if (NetworkServer.active) return;

            if (msg.command == 0) // StartRaid on Client/Spectator
            {
                RaidPlayerLoadout[] activeLoadouts = CollectOccupiedRaidLoadouts(out int localCompactIndex);
                if (activeLoadouts.Length > 0)
                {
                    BossRaidManager.EnsureInitialized().StartRaidMatch(
                        (RaidBossId)msg.bossId,
                        activeLoadouts,
                        localSlotIndex: localCompactIndex,
                        isNetworkClient: true
                    );
                    if (FightHUD.Instance != null)
                    {
                        FightHUD.Instance.matchState = MatchState.Fighting;
                    }
                }
            }
            else if (msg.command == 1) // ReturnToLobby
            {
                if (BossRaidManager.IsRaidActiveGlobal)
                {
                    BossRaidManager.Instance.CleanupRaid(restorePvpDefaults: false);
                }
                if (FightHUD.Instance != null)
                {
                    FightHUD.Instance.matchState = MatchState.Selection;
                    FightHUD.Instance.currentMenuMode = GameMenuMode.BossRaidSetup;
                }
            }
            else if (msg.command == 3) // MatchEnded broadcast from Host
            {
                if (BossRaidManager.IsRaidActiveGlobal && !BossRaidManager.Instance.IsRaidFinished)
                {
                    BossRaidManager.Instance.ApplyNetworkBossState(new RaidBossStateMsg
                    {
                        bossId = msg.bossId,
                        bossPhase = BossRaidManager.Instance.RaidBoss?.bossMechanic?.currentBossPhase ?? 1,
                        barsRemaining = BossRaidManager.Instance.RaidBoss?.bossMechanic?.raidHpBarsRemaining ?? 1,
                        barsMax = BossRaidManager.Instance.RaidBoss?.bossMechanic?.raidHpBarsMax ?? 1,
                        matchTimeRemaining = BossRaidManager.Instance.MatchTimeRemaining,
                        elapsedRaidTime = BossRaidManager.Instance.ElapsedRaidTime,
                        sharedRevivesRemaining = BossRaidManager.Instance.SharedRevivesRemaining,
                        sharedRevivesMax = BossRaidManager.Instance.SharedRevivesMax,
                        chaosGravityOverride = Arena.ArenaBuilder.Instance != null ? Arena.ArenaBuilder.Instance.chaosGravityOverride : 1f,
                        isChaosThroneMorphed = Arena.ArenaBuilder.Instance != null && Arena.ArenaBuilder.Instance.IsChaosThroneMorphed,
                        isRaidFinished = true,
                        didPartyWin = msg.partyWon,
                        resultReason = msg.bannerText
                    });
                }
            }
            else if (!string.IsNullOrEmpty(msg.bannerText) && FightHUD.Instance != null)
            {
                FightHUD.Instance.ShowBanner(msg.bannerText, 3.5f);
            }
        }

        private void OnClientReceiveRaidFighterSync(RaidFighterSyncMsg msg)
        {
            if (NetworkServer.active) return;
            if (BossRaidManager.IsRaidActiveGlobal)
            {
                BossRaidManager.Instance.ApplyNetworkFighterSync(msg);
            }
        }

        private void OnClientReceiveRaidBossState(RaidBossStateMsg msg)
        {
            if (NetworkServer.active) return;
            if (BossRaidManager.IsRaidActiveGlobal)
            {
                BossRaidManager.Instance.ApplyNetworkBossState(msg);
            }
        }

        private void OnClientReceiveRaidVfxEvent(RaidVfxEventMsg msg)
        {
            if (NetworkServer.active) return;
            // Enabled for BOTH Online Boss Raid AND Online PvP 1v1 so Client/Member machines see 100% of VFX!
            if (BossRaidManager.IsRaidActiveGlobal || !isBossRaidNetworkSession)
            {
                BossRaidNetworkBridge.ApplyVfxEvent(msg);
            }
        }

        private void OnClientReceiveRaidSoundEvent(RaidSoundEventMsg msg)
        {
            if (NetworkServer.active) return;
            if (BossRaidManager.IsRaidActiveGlobal || !isBossRaidNetworkSession)
            {
                BossRaidNetworkBridge.ApplySoundEvent(msg);
            }
        }

        private void OnClientReceiveRaidWorldEntitySync(RaidWorldEntitySyncMsg msg)
        {
            if (NetworkServer.active) return;
            if (BossRaidManager.IsRaidActiveGlobal || !isBossRaidNetworkSession)
            {
                BossRaidNetworkBridge.ApplyWorldEntitySync(msg);
            }
        }

        // =========================================================================
        // STEP 5: HOST ~30Hz FIGHTER SYNC & ~15Hz BOSS STATE SYNC
        // =========================================================================

        public RaidFighterSyncMsg BuildRaidFighterSyncMsg()
        {
            if (!BossRaidManager.IsRaidActiveGlobal)
            {
                return new RaidFighterSyncMsg { fighters = Array.Empty<RaidFighterSnapshotNet>() };
            }

            var mgr = BossRaidManager.Instance;
            int total = mgr.RaidPlayers.Count + (mgr.RaidBoss != null ? 1 : 0);
            var arr = new RaidFighterSnapshotNet[total];
            int idx = 0;

            for (int i = 0; i < mgr.RaidPlayers.Count; i++)
            {
                FighterController fp = mgr.RaidPlayers[i];
                if (fp == null) continue;
                Rigidbody2D rb = fp.GetComponent<Rigidbody2D>();
                int slot = fp.raidSlotIndex >= 0 ? fp.raidSlotIndex : i;
                int revPerf = (slot >= 0 && slot < mgr.MatchStats.Length) ? mgr.MatchStats[slot].revivesPerformed : 0;

                arr[idx++] = new RaidFighterSnapshotNet
                {
                    entitySlot = slot,
                    position = fp.transform.position,
                    velocity = rb != null ? rb.linearVelocity : Vector2.zero,
                    facing = fp.facingDirection,
                    health = fp.currentHealth,
                    maxHealth = fp.maxHealth,
                    mana = fp.currentMana,
                    stamina = fp.currentStamina,
                    state = (int)fp.state,
                    combo = fp.ComboHits,
                    scale = fp.transform.localScale.x,
                    weaponType = (int)fp.weaponType,
                    skill1 = (int)fp.skill1,
                    skill2 = (int)fp.skill2,
                    colorIndex = fp.colorIndex,
                    skinType = (int)fp.skinType,
                    isDowned = fp.isDowned,
                    reviveProgress = fp.reviveProgress,
                    totalDamageDealt = fp.matchTotalDamageDealt,
                    highestCombo = fp.matchMaxCombo,
                    parryCount = fp.matchParryCount,
                    revivesPerformed = revPerf
                };
            }

            if (mgr.RaidBoss != null)
            {
                FighterController boss = mgr.RaidBoss;
                Rigidbody2D brb = boss.GetComponent<Rigidbody2D>();
                arr[idx++] = new RaidFighterSnapshotNet
                {
                    entitySlot = 3,
                    position = boss.transform.position,
                    velocity = brb != null ? brb.linearVelocity : Vector2.zero,
                    facing = boss.facingDirection,
                    health = boss.currentHealth,
                    maxHealth = boss.maxHealth,
                    mana = boss.currentMana,
                    stamina = boss.currentStamina,
                    state = (int)boss.state,
                    combo = boss.ComboHits,
                    scale = boss.transform.localScale.x,
                    weaponType = (int)boss.weaponType,
                    skill1 = (int)boss.skill1,
                    skill2 = (int)boss.skill2,
                    colorIndex = boss.colorIndex,
                    skinType = (int)boss.skinType,
                    isDowned = false,
                    reviveProgress = 0f
                };
            }

            if (idx < arr.Length)
            {
                Array.Resize(ref arr, idx);
            }
            return new RaidFighterSyncMsg { fighters = arr };
        }

        public RaidBossStateMsg BuildRaidBossStateMsg()
        {
            if (!BossRaidManager.IsRaidActiveGlobal)
            {
                return default;
            }

            var mgr = BossRaidManager.Instance;
            FighterController boss = mgr.RaidBoss;
            Story.BossMechanicController mech = boss != null ? boss.bossMechanic : null;

            return new RaidBossStateMsg
            {
                bossId = mgr.ActiveBossEntry != null ? (int)mgr.ActiveBossEntry.bossId : (int)raidSelectedBossId,
                bossDisplayName = boss != null ? boss.fighterName : "",
                bossPhase = mech != null ? mech.currentBossPhase : 1,
                barsRemaining = mech != null ? mech.raidHpBarsRemaining : 1,
                barsMax = mech != null ? mech.raidHpBarsMax : 1,
                virtualShieldHp = mech != null ? mech.virtualShieldHp : 0,
                virtualShieldMaxHp = mech != null ? mech.virtualShieldMaxHp : 0,
                spaceShatterCrackPercent = mech != null ? mech.spaceShatterCrackPercent : 0f,
                remainingAstralPillars = mech != null ? mech.remainingAstralPillars : 0,
                isOverheated = mech != null && mech.isOverheated,
                isFlying = mech != null && mech.isFlying,
                isTransitioningPhase = mech != null && mech.isTransitioningPhase,
                mechanicStatusText = mech != null ? (mech.activeMechanicStatusText ?? "") : "",
                aggroSlotIndex = mgr.ActiveAggroTarget != null ? mgr.ActiveAggroTarget.raidSlotIndex : -1,
                matchTimeRemaining = mgr.MatchTimeRemaining,
                elapsedRaidTime = mgr.ElapsedRaidTime,
                sharedRevivesRemaining = mgr.SharedRevivesRemaining,
                sharedRevivesMax = mgr.SharedRevivesMax,
                chaosGravityOverride = Arena.ArenaBuilder.Instance != null ? Arena.ArenaBuilder.Instance.chaosGravityOverride : 1.0f,
                isChaosThroneMorphed = Arena.ArenaBuilder.Instance != null && Arena.ArenaBuilder.Instance.IsChaosThroneMorphed,
                isRaidFinished = mgr.IsRaidFinished,
                didPartyWin = mgr.DidPartyWin,
                resultReason = mgr.RaidResultReason ?? ""
            };
        }

        public void BroadcastRaidFighterSync(int channelId = Channels.Unreliable)
        {
            if (!NetworkServer.active || !isBossRaidNetworkSession || !BossRaidManager.IsRaidActiveGlobal) return;
            NetworkServer.SendToAll(BuildRaidFighterSyncMsg(), channelId);
        }

        public void BroadcastRaidBossState(int channelId = Channels.Unreliable)
        {
            if (!NetworkServer.active || !isBossRaidNetworkSession || !BossRaidManager.IsRaidActiveGlobal) return;
            NetworkServer.SendToAll(BuildRaidBossStateMsg(), channelId);
        }

        private void HandleHostRaidMatchEnded(bool partyWon, string reason)
        {
            if (!NetworkServer.active || !isBossRaidNetworkSession) return;
            BroadcastRaidFighterSync(Channels.Reliable);
            BroadcastRaidBossState(Channels.Reliable);
            NetworkServer.SendToAll(new RaidMatchControlMsg
            {
                command = 3, // MatchEnded
                bossId = (int)raidSelectedBossId,
                partyWon = partyWon,
                bannerText = reason ?? ""
            });
        }

        // =========================================================================
        // CLIENT / HOST CONVENIENCE ACTIONS (CONSUMED BY STEP 4 LOBBY UI)
        // =========================================================================

        public void RequestRaidRoleSwitch(bool wantSpectator, int preferredSlot = -1)
        {
            if (!isBossRaidNetworkSession) return;

            if (NetworkServer.active)
            {
                if (ServerSwitchRaidRole(0, wantSpectator, preferredSlot, out _, out string status))
                {
                    if (SteamLobbyManager.Instance != null)
                    {
                        SteamLobbyManager.Instance.UpdateLobbyPlayerCount(RaidActiveFighterCount, RAID_MAX_FIGHTER_SLOTS);
                    }
                    BroadcastRaidLobbyState(status);
                }
            }
            else if (NetworkClient.isConnected)
            {
                NetworkClient.Send(new RaidRoleSwitchRequestMsg
                {
                    wantSpectator = wantSpectator,
                    preferredSlot = preferredSlot
                });
            }
        }

        public void SendLocalRaidSlotConfig(RaidPlayerLoadout loadout)
        {
            if (!isBossRaidNetworkSession || raidLocalAssignedSlot < 0) return;

            loadout.slotIndex = raidLocalAssignedSlot;
            loadout.Sanitize();

            RaidSlotConfigMsg cfg = new RaidSlotConfigMsg
            {
                slotIndex = loadout.slotIndex,
                skinType = (int)loadout.skin,
                colorIndex = loadout.colorIndex,
                weaponType = (int)loadout.weapon,
                skill1 = (int)loadout.skill1,
                skill2 = (int)loadout.skill2,
                isReady = loadout.isReady
            };

            if (NetworkServer.active)
            {
                if (ServerApplyRaidSlotConfig(0, cfg))
                {
                    BroadcastRaidLobbyState("");
                }
            }
            else if (NetworkClient.isConnected)
            {
                NetworkClient.Send(cfg);
            }
        }

        public void HostSelectRaidBoss(RaidBossId bossId)
        {
            if (!isBossRaidNetworkSession || !NetworkServer.active) return;

            if (ServerSelectRaidBoss(0, bossId))
            {
                RaidBossEntry entry = BossRaidCatalog.GetBoss(raidSelectedBossId);
                BroadcastRaidLobbyState($"Host đã chọn Boss: {entry.raidDisplayName}");
            }
        }

        public bool HostStartNetworkRaidMatch()
        {
            if (!isBossRaidNetworkSession || !NetworkServer.active) return false;
            if (BossRaidCatalog.IsBossSealed(raidSelectedBossId)) return false;

            RaidPlayerLoadout[] activeLoadouts = CollectOccupiedRaidLoadouts(out int localCompactIndex);
            if (activeLoadouts.Length == 0)
            {
                if (FightHUD.Instance != null)
                    FightHUD.Instance.ShowBanner("[RAID] CẦN ÍT NHẤT 1 NGƯỜI CHƠI Ở SLOT ĐÁNH CHÍNH!", 3.5f);
                return false;
            }

            bool started = BossRaidManager.EnsureInitialized().StartRaidMatch(
                raidSelectedBossId,
                activeLoadouts,
                localSlotIndex: localCompactIndex,
                isNetworkClient: false
            );

            if (!started) return false;

            // Preserve original lobby slot indices on spawned fighters so RaidInputMsg routes accurately
            AssignLobbySlotIndicesToRaidPlayers();
            BossRaidManager.Instance.OnRaidMatchEnded -= HandleHostRaidMatchEnded;
            BossRaidManager.Instance.OnRaidMatchEnded += HandleHostRaidMatchEnded;

            if (FightHUD.Instance != null)
            {
                FightHUD.Instance.matchState = MatchState.Fighting;
            }

            BroadcastRaidLobbyState("");
            NetworkServer.SendToAll(new RaidMatchControlMsg
            {
                command = 0, // StartRaid
                bossId = (int)raidSelectedBossId,
                partyWon = false,
                bannerText = $"BẮT ĐẦU BOSS RAID: {BossRaidCatalog.GetBoss(raidSelectedBossId).raidDisplayName.ToUpper()}!"
            });
            return true;
        }

        public bool HostReturnRaidToLobby()
        {
            if (!isBossRaidNetworkSession || !NetworkServer.active) return false;

            if (BossRaidManager.IsRaidActiveGlobal)
            {
                BossRaidManager.Instance.CleanupRaid(restorePvpDefaults: false);
            }

            // Reset ready flags so players can adjust weapons/skills before next run
            for (int i = 0; i < RAID_MAX_FIGHTER_SLOTS; i++)
            {
                if (raidSlotConnIds[i] != -1)
                {
                    raidSlotLoadouts[i].isReady = false;
                }
            }

            if (FightHUD.Instance != null)
            {
                FightHUD.Instance.EnterBossRaidLobbyScreen();
            }

            NetworkServer.SendToAll(new RaidMatchControlMsg
            {
                command = 1, // ReturnToLobby
                bossId = (int)raidSelectedBossId,
                partyWon = false,
                bannerText = "Host đã đưa cả phòng quay lại Lobby Boss Raid."
            });
            BroadcastRaidLobbyState("Đã quay lại Lobby Boss Raid.");
            return true;
        }

        public RaidPlayerLoadout[] CollectOccupiedRaidLoadouts(out int localCompactIndex)
        {
            localCompactIndex = -1;
            var list = new List<RaidPlayerLoadout>(RAID_MAX_FIGHTER_SLOTS);
            for (int i = 0; i < RAID_MAX_FIGHTER_SLOTS; i++)
            {
                if (raidSlotConnIds[i] != -1)
                {
                    if (i == raidLocalAssignedSlot) localCompactIndex = list.Count;
                    RaidPlayerLoadout lo = raidSlotLoadouts[i];
                    lo.Sanitize();
                    list.Add(lo);
                }
            }
            return list.ToArray();
        }

        private void AssignLobbySlotIndicesToRaidPlayers()
        {
            if (!BossRaidManager.IsRaidActiveGlobal) return;
            var raidPlayers = BossRaidManager.Instance.RaidPlayers;
            int pIdx = 0;
            for (int slot = 0; slot < RAID_MAX_FIGHTER_SLOTS && pIdx < raidPlayers.Count; slot++)
            {
                if (raidSlotConnIds[slot] != -1)
                {
                    raidPlayers[pIdx].raidSlotIndex = slot;
                    pIdx++;
                }
            }
        }

        // =========================================================================
        // INTERNAL SLOT / ROOM HELPERS
        // =========================================================================

        public bool IsConnInRaidRoom(int connId)
        {
            return FindRaidSlotOfConn(connId) >= 0 || _raidSpectatorConnIds.Contains(connId);
        }

        public int FindRaidSlotOfConn(int connId)
        {
            for (int i = 0; i < RAID_MAX_FIGHTER_SLOTS; i++)
            {
                if (raidSlotConnIds[i] == connId) return i;
            }
            return -1;
        }

        private int FindFirstEmptyRaidSlot()
        {
            for (int i = 0; i < RAID_MAX_FIGHTER_SLOTS; i++)
            {
                if (raidSlotConnIds[i] == -1) return i;
            }
            return -1;
        }

        private void RemoveConnFromSlotsAndSpectators(int connId)
        {
            int existing = FindRaidSlotOfConn(connId);
            if (existing >= 0)
            {
                raidSlotConnIds[existing] = -1;
                raidSlotLoadouts[existing] = RaidPlayerLoadout.CreateDefault(existing);
            }
            _raidSpectatorConnIds.Remove(connId);
        }

        private int PickNonDuplicateRaidColor(int desired, int excludeSlot)
        {
            int count = FighterCustomization.ColorPalette.Length;
            int idx = ((desired % count) + count) % count;
            for (int attempt = 0; attempt < count; attempt++)
            {
                int candidate = (idx + attempt) % count;
                bool taken = false;
                for (int s = 0; s < RAID_MAX_FIGHTER_SLOTS; s++)
                {
                    if (s != excludeSlot && raidSlotConnIds[s] != -1 && raidSlotLoadouts[s].colorIndex == candidate)
                    {
                        taken = true;
                        break;
                    }
                }
                if (!taken) return candidate;
            }
            return idx;
        }
    }
}
