#if !(UNITY_STANDALONE_WIN || UNITY_STANDALONE_LINUX || UNITY_STANDALONE_OSX || STEAMWORKS_WIN || STEAMWORKS_LIN_OSX)
#define DISABLESTEAMWORKS
#endif

using System;
using System.Collections;
using UnityEngine;
using Mirror;
using kcp2k;
using ShadowFight2D.Core;
using ShadowFight2D.Fighters;
using ShadowFight2D.UI;
using ShadowFight2D.Audio;
#if !DISABLESTEAMWORKS
using Mirror.FizzySteam;
using Steamworks;
#endif

namespace ShadowFight2D.Network
{
    public enum NetworkPlayRole
    {
        Offline = 0,
        Host = 1,
        Client = 2,
        DedicatedServer = 3
    }

    public enum NetworkTransportMode
    {
        Steam = 0,
        LanIP = 1
    }

    public class ShadowNetworkManager : NetworkManager
    {
        public static ShadowNetworkManager Instance { get; private set; }

        public NetworkPlayRole CurrentRole
        {
            get
            {
                if (NetworkServer.active && !NetworkClient.active) return NetworkPlayRole.DedicatedServer;
                if (NetworkServer.active && NetworkClient.isConnected) return NetworkPlayRole.Host;
                if (!NetworkServer.active && NetworkClient.isConnected) return NetworkPlayRole.Client;
                return NetworkPlayRole.Offline;
            }
        }

        public NetworkTransportMode CurrentTransportMode { get; private set; } = NetworkTransportMode.Steam;
        public bool IsSteamTransportActive => CurrentTransportMode == NetworkTransportMode.Steam;
        public string ConnectedTargetLabel { get; private set; } = "";

        public bool IsNetworkActive => NetworkServer.active || NetworkClient.active;
        public int ConnectedClientsCount { get; private set; } = 0;
        public double RoundTripTime => NetworkTime.rtt * 1000.0; // in milliseconds

        // Player assignments
        public int assignedLocalPlayerId = 1; // 1 = P1 (Cyan), 2 = P2 (Crimson), 0 = Spectator
        public int p1ConnectionId = -1;
        public int p2ConnectionId = -1;

        private KcpTransport _kcpTransport;
#if !DISABLESTEAMWORKS
        private FizzySteamworks _fizzyTransport;
#endif

        public static void EnsureInitialized()
        {
            if (Instance == null && FindAnyObjectByType<ShadowNetworkManager>() == null)
            {
                GameObject obj = new GameObject("ShadowNetworkManager");
                obj.AddComponent<ShadowNetworkManager>();
            }
        }

        public override void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            // Initialize Steamworks before attaching/enabling FizzySteamworks
            bool steamInitialized = SteamManager.Initialized;

            // Configure KCP Transport (LAN / Direct IP fallback)
            _kcpTransport = GetComponent<KcpTransport>();
            if (_kcpTransport == null)
            {
                _kcpTransport = gameObject.AddComponent<KcpTransport>();
            }
            ConfigureKcpTransport();

#if !DISABLESTEAMWORKS
            // Configure FizzySteamworks Transport (Steam P2P Relay)
            if (steamInitialized)
            {
                _fizzyTransport = GetComponent<FizzySteamworks>();
                if (_fizzyTransport == null)
                {
                    _fizzyTransport = gameObject.AddComponent<FizzySteamworks>();
                }
                ConfigureFizzyTransport();
            }
#endif

            if (steamInitialized && SetTransportMode(NetworkTransportMode.Steam, silent: true))
            {
                Debug.Log("[ShadowNetwork] Steamworks initialized. Default transport: FizzySteamworks.");
            }
            else
            {
                SetTransportMode(NetworkTransportMode.LanIP, silent: true);
                Debug.Log("[ShadowNetwork] Steamworks not initialized. Default transport: KcpTransport (LAN/IP).");
            }

            SteamLobbyManager.EnsureInitialized();

            networkAddress = "127.0.0.1";
            dontDestroyOnLoad = true;
            runInBackground = true;
            autoCreatePlayer = false; // We use procedure-generated fighters via GameManager

            base.Awake();
        }

        private void ConfigureKcpTransport()
        {
            if (_kcpTransport == null) return;
            _kcpTransport.Port = 7777;
            _kcpTransport.NoDelay = true;
            _kcpTransport.Interval = 10;
            // CRITICAL FOR LAN PLAY: DualMode = true causes IPv6 socket dual mode, which fails to receive
            // or route IPv4 LAN broadcast/unicast packets on Windows and gets blocked by Windows Defender Firewall.
            // Setting DualMode = false forces standard IPv4 socket bound to 0.0.0.0:7777.
            _kcpTransport.DualMode = false;
        }

#if !DISABLESTEAMWORKS
        private void ConfigureFizzyTransport()
        {
            if (_fizzyTransport == null) return;
            _fizzyTransport.Channels = new EP2PSend[2]
            {
                EP2PSend.k_EP2PSendReliable,
                EP2PSend.k_EP2PSendUnreliableNoDelay
            };
            _fizzyTransport.Timeout = 25;
            _fizzyTransport.AllowSteamRelay = true;
            _fizzyTransport.UseNextGenSteamNetworking = true;
        }
#endif

        public bool SetTransportMode(NetworkTransportMode mode, bool silent = false)
        {
            if (IsNetworkActive)
            {
                if (!silent && FightHUD.Instance != null)
                    FightHUD.Instance.ShowBanner("[MẠNG] HÃY NGẮT KẾT NỐI HIỆN TẠI TRƯỚC KHI ĐỔI CHẾ ĐỘ MẠNG!", 3f);
                return false;
            }

            if (mode == NetworkTransportMode.Steam)
            {
#if !DISABLESTEAMWORKS
                if (!SteamManager.Initialized && !SteamManager.RetryInit())
                {
                    if (!silent && FightHUD.Instance != null)
                    {
                        string reason = string.IsNullOrEmpty(SteamManager.LastInitError) ? "Steam chưa chạy" : SteamManager.LastInitError;
                        FightHUD.Instance.ShowBanner($"[STEAM] CHƯA KẾT NỐI ĐƯỢC STEAM ({reason})", 4.5f);
                    }
                    return false;
                }

                if (_fizzyTransport == null)
                {
                    _fizzyTransport = GetComponent<FizzySteamworks>() ?? gameObject.AddComponent<FizzySteamworks>();
                    ConfigureFizzyTransport();
                }

                if (_kcpTransport != null) _kcpTransport.enabled = false;
                _fizzyTransport.enabled = true;
                transport = _fizzyTransport;
                Transport.active = _fizzyTransport;
                CurrentTransportMode = NetworkTransportMode.Steam;
                return true;
#else
                if (!silent && FightHUD.Instance != null)
                    FightHUD.Instance.ShowBanner("[STEAM] NỀN TẢNG NÀY KHÔNG HỖ TRỢ STEAMWORKS!", 3.5f);
                return false;
#endif
            }
            else
            {
                if (_kcpTransport == null)
                {
                    _kcpTransport = GetComponent<KcpTransport>() ?? gameObject.AddComponent<KcpTransport>();
                }
                ConfigureKcpTransport();

#if !DISABLESTEAMWORKS
                if (_fizzyTransport != null) _fizzyTransport.enabled = false;
#endif
                _kcpTransport.enabled = true;
                transport = _kcpTransport;
                Transport.active = _kcpTransport;
                CurrentTransportMode = NetworkTransportMode.LanIP;
                return true;
            }
        }

        public static string GetLocalIPv4()
        {
            try
            {
                using (var socket = new System.Net.Sockets.Socket(System.Net.Sockets.AddressFamily.InterNetwork, System.Net.Sockets.SocketType.Dgram, 0))
                {
                    socket.Connect("8.8.8.8", 65530);
                    var endPoint = socket.LocalEndPoint as System.Net.IPEndPoint;
                    if (endPoint != null)
                        return endPoint.Address.ToString();
                }
            }
            catch
            {
                try
                {
                    foreach (var netInterface in System.Net.NetworkInformation.NetworkInterface.GetAllNetworkInterfaces())
                    {
                        if (netInterface.OperationalStatus == System.Net.NetworkInformation.OperationalStatus.Up &&
                            netInterface.NetworkInterfaceType != System.Net.NetworkInformation.NetworkInterfaceType.Loopback)
                        {
                            var ipProps = netInterface.GetIPProperties();
                            foreach (var addr in ipProps.UnicastAddresses)
                            {
                                if (addr.Address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork)
                                {
                                    return addr.Address.ToString();
                                }
                            }
                        }
                    }
                }
                catch { }
            }
            return "127.0.0.1";
        }

        // --- STEAM HOST / CLIENT COMMANDS (FIZZYSTEAMWORKS) ---
        public void StartSteamHostMatch()
        {
            if (IsNetworkActive)
            {
                StopMatch(leaveSteamLobby: false);
            }

            if (!SetTransportMode(NetworkTransportMode.Steam))
            {
                return;
            }

            p1ConnectionId = 0; // Host is Player 1
            p2ConnectionId = -1;
            assignedLocalPlayerId = 1;
            ConnectedClientsCount = 0;

#if !DISABLESTEAMWORKS
            ConnectedTargetLabel = SteamManager.Initialized ? SteamFriends.GetPersonaName() : "Steam Host";
#else
            ConnectedTargetLabel = "Steam Host";
#endif

            Debug.Log("[ShadowNetwork] Starting Steam Host via FizzySteamworks...");
            StartHost();

            if (GameManager.Instance != null)
            {
                if (GameManager.Instance.player1 != null) GameManager.Instance.player1.controlType = ControlType.Human;
                if (GameManager.Instance.player2 != null && FightHUD.Instance != null)
                    GameManager.Instance.player2.controlType = FightHUD.Instance.p2ControlType;
            }

            if (FightHUD.Instance != null)
            {
                FightHUD.Instance.ShowBanner("[STEAM HOST] PHÒNG STEAM ĐÃ MỞ! BẤM 'MỜI BẠN STEAM' HOẶC GỬI STEAM ID.", 5f);
            }
        }

        public void JoinSteamMatch(string hostSteamId64, string hostDisplayName = null)
        {
            if (string.IsNullOrWhiteSpace(hostSteamId64) || !ulong.TryParse(hostSteamId64.Trim(), out ulong parsedSteamId) || parsedSteamId == 0)
            {
                if (FightHUD.Instance != null)
                    FightHUD.Instance.ShowBanner("[STEAM] STEAM ID64 KHÔNG HỢP LỆ! (VÍ DỤ: 76561198...)", 4f);
                return;
            }

#if !DISABLESTEAMWORKS
            if (!SteamManager.Initialized)
            {
                if (FightHUD.Instance != null)
                    FightHUD.Instance.ShowBanner("[STEAM] CHƯA KẾT NỐI ĐƯỢC STEAM! HÃY MỞ STEAM CLIENT TRƯỚC.", 4.5f);
                return;
            }

            CSteamID targetSid = new CSteamID(parsedSteamId);
            if (!targetSid.IsValid())
            {
                if (FightHUD.Instance != null)
                    FightHUD.Instance.ShowBanner("[STEAM] MÃ STEAM ID KHÔNG ĐÚNG ĐỊNH DẠNG!", 4f);
                return;
            }

            if (parsedSteamId == SteamUser.GetSteamID().m_SteamID)
            {
                if (FightHUD.Instance != null)
                    FightHUD.Instance.ShowBanner("[STEAM] KHÔNG THỂ TỰ KẾT NỐI VÀO STEAM ID CỦA CHÍNH BẠN! (CẦN 2 TÀI KHOẢN STEAM)", 4.5f);
                return;
            }
#endif

            if (IsNetworkActive)
            {
                StopMatch(leaveSteamLobby: false);
            }

            if (!SetTransportMode(NetworkTransportMode.Steam))
            {
                return;
            }

            networkAddress = parsedSteamId.ToString();
            ConnectedTargetLabel = string.IsNullOrEmpty(hostDisplayName) ? networkAddress : hostDisplayName;

            Debug.Log($"[ShadowNetwork] Connecting via FizzySteamworks to SteamID {networkAddress}...");
            StartClient();

            if (FightHUD.Instance != null)
            {
                FightHUD.Instance.ShowBanner($"[STEAM] ĐANG KẾT NỐI TỚI {ConnectedTargetLabel}...", 3.5f);
            }
        }

        // --- HOST / CLIENT / DEDICATED SERVER COMMANDS (LAN / IP) ---
        public void StartHostMatch()
        {
            if (IsNetworkActive)
            {
                StopMatch();
            }

            SetTransportMode(NetworkTransportMode.LanIP);

            p1ConnectionId = 0; // Host is Player 1
            p2ConnectionId = -1;
            assignedLocalPlayerId = 1;
            ConnectedClientsCount = 0;

            string localIp = GetLocalIPv4();
            ConnectedTargetLabel = $"{localIp}:7777";
            Debug.Log($"[ShadowNetwork] Starting Host on IP {localIp}:7777 (IPv4 DualMode=false)...");
            StartHost();

            if (GameManager.Instance != null)
            {
                if (GameManager.Instance.player1 != null) GameManager.Instance.player1.controlType = ControlType.Human;
                if (GameManager.Instance.player2 != null && FightHUD.Instance != null)
                    GameManager.Instance.player2.controlType = FightHUD.Instance.p2ControlType;
            }

            if (FightHUD.Instance != null)
            {
                FightHUD.Instance.ShowBanner($"[HOST] PHÒNG MỞ TẠI IP LAN: {localIp}:7777 (BẠN ĐIỀU KHIỂN P1)", 5f);
            }
        }

        public void StartDedicatedServer()
        {
            if (IsNetworkActive)
            {
                StopMatch();
            }

            SetTransportMode(NetworkTransportMode.LanIP);

            p1ConnectionId = -1;
            p2ConnectionId = -1;
            ConnectedClientsCount = 0;

            string localIp = GetLocalIPv4();
            ConnectedTargetLabel = $"{localIp}:7777";
            Debug.Log($"[ShadowNetwork] Starting Dedicated Server on IP {localIp}:7777...");
            StartServer();

            if (GameManager.Instance != null)
            {
                if (GameManager.Instance.player1 != null) GameManager.Instance.player1.controlType = ControlType.NetworkRemote;
                if (GameManager.Instance.player2 != null) GameManager.Instance.player2.controlType = ControlType.NetworkRemote;
            }

            if (FightHUD.Instance != null)
            {
                FightHUD.Instance.ShowBanner($"[SERVER] SERVER RIÊNG ĐÃ MỞ TẠI IP LAN: {localIp}:7777 - ĐANG ĐỢI 2 ĐẤU THỦ...", 5f);
            }
        }

        public void JoinMatch(string ip)
        {
            if (IsNetworkActive)
            {
                StopMatch();
            }

            SetTransportMode(NetworkTransportMode.LanIP);

            if (string.IsNullOrWhiteSpace(ip)) ip = "127.0.0.1";
            networkAddress = ip.Trim();
            ConnectedTargetLabel = $"{networkAddress}:7777";

            Debug.Log($"[ShadowNetwork] Connecting to {networkAddress}:7777...");
            StartClient();

            if (FightHUD.Instance != null)
            {
                FightHUD.Instance.ShowBanner($"[KET NOI] ĐANG KẾT NỐI ĐẾN {networkAddress}:7777...", 3f);
            }
        }

        public void StopMatch(bool leaveSteamLobby = true)
        {
            if (NetworkServer.active && NetworkClient.isConnected)
            {
                StopHost();
            }
            else if (NetworkClient.active)
            {
                StopClient();
            }
            else if (NetworkServer.active)
            {
                StopServer();
            }

            if (leaveSteamLobby && SteamLobbyManager.Instance != null)
            {
                SteamLobbyManager.Instance.LeaveLobby();
            }

            p1ConnectionId = -1;
            p2ConnectionId = -1;
            ConnectedClientsCount = 0;
            assignedLocalPlayerId = 1;
            ConnectedTargetLabel = "";
            ResetFighterControlTypes(false);

            if (leaveSteamLobby && FightHUD.Instance != null)
            {
                FightHUD.Instance.ShowBanner("[OFFLINE] ĐÃ NGẮT KẾT NỐI MẠNG - TRỞ VỀ OFFLINE", 2.5f);
            }
        }

        // --- SERVER LIFECYCLE ---
        public override void OnStartServer()
        {
            base.OnStartServer();
            Debug.Log("[ShadowNetwork] Server started.");

            NetworkServer.RegisterHandler<FighterInputMsg>(OnServerReceiveFighterInput);
            NetworkServer.RegisterHandler<FighterSyncMsg>(OnServerReceiveFighterSync);
            NetworkServer.RegisterHandler<CombatActionMsg>(OnServerReceiveCombatAction);
            NetworkServer.RegisterHandler<MatchStateMsg>(OnServerReceiveMatchState);
        }

        public override void OnServerConnect(NetworkConnectionToClient conn)
        {
            base.OnServerConnect(conn);

            ConnectedClientsCount++;
            int assignedId = 0;

            if (CurrentRole == NetworkPlayRole.DedicatedServer)
            {
                if (p1ConnectionId == -1)
                {
                    p1ConnectionId = conn.connectionId;
                    assignedId = 1;
                    if (GameManager.Instance != null && GameManager.Instance.player1 != null)
                        GameManager.Instance.player1.controlType = ControlType.NetworkRemote;
                }
                else if (p2ConnectionId == -1)
                {
                    p2ConnectionId = conn.connectionId;
                    assignedId = 2;
                    if (GameManager.Instance != null && GameManager.Instance.player2 != null)
                        GameManager.Instance.player2.controlType = ControlType.NetworkRemote;
                }
                else
                {
                    assignedId = 0; // Spectator
                }
            }
            else // Host mode (Host is P1)
            {
                if (conn.connectionId == 0)
                {
                    p1ConnectionId = 0;
                    assignedId = 1;
                    if (GameManager.Instance != null && GameManager.Instance.player1 != null)
                        GameManager.Instance.player1.controlType = ControlType.Human;
                }
                else if (p2ConnectionId == -1)
                {
                    p2ConnectionId = conn.connectionId;
                    assignedId = 2;
                    if (GameManager.Instance != null && GameManager.Instance.player2 != null)
                        GameManager.Instance.player2.controlType = ControlType.NetworkRemote;
                }
                else
                {
                    assignedId = 0; // Spectator
                }
            }

            // Send slot assignment packet to connecting client
            conn.Send(new PlayerAssignMsg
            {
                assignedPlayerId = assignedId,
                isDedicatedServer = CurrentRole == NetworkPlayRole.DedicatedServer
            });

            if (FightHUD.Instance != null && !(CurrentRole == NetworkPlayRole.Host && conn.connectionId == 0))
            {
                string info = assignedId == 1 ? "PLAYER 1 (XANH) ĐÃ VÀO!" : (assignedId == 2 ? "PLAYER 2 (ĐỎ) ĐÃ VÀO!" : "KHÁN GIẢ ĐÃ VÀO PHÒNG!");
                FightHUD.Instance.ShowBanner($"[ONLINE] {info}", 3.5f);
                ProceduralAudio.Play(SoundType.Parry, 1f);
                SendMatchStateToAll();
            }
        }

        public override void OnServerDisconnect(NetworkConnectionToClient conn)
        {
            base.OnServerDisconnect(conn);
            ConnectedClientsCount = Mathf.Max(0, ConnectedClientsCount - 1);

            if (conn.connectionId == p1ConnectionId)
            {
                p1ConnectionId = -1;
                if (FightHUD.Instance != null) FightHUD.Instance.ShowBanner("[CANH BAO] PLAYER 1 ĐÃ RỜI PHÒNG", 3f);
            }
            else if (conn.connectionId == p2ConnectionId)
            {
                p2ConnectionId = -1;
                if (FightHUD.Instance != null) FightHUD.Instance.ShowBanner("[CANH BAO] PLAYER 2 ĐÃ RỜI PHÒNG", 3f);
            }

            if ((ConnectedClientsCount == 0 && CurrentRole != NetworkPlayRole.DedicatedServer) ||
                (p2ConnectionId == -1 && CurrentRole == NetworkPlayRole.Host))
            {
                if (GameManager.Instance != null && GameManager.Instance.player2 != null && FightHUD.Instance != null)
                {
                    GameManager.Instance.player2.controlType = FightHUD.Instance.p2ControlType;
                }
            }
        }

        // --- CLIENT LIFECYCLE ---
        public override void OnStartClient()
        {
            base.OnStartClient();
            Debug.Log("[ShadowNetwork] Client started.");

            NetworkClient.RegisterHandler<PlayerAssignMsg>(OnClientReceivePlayerAssign);
            NetworkClient.RegisterHandler<FighterSyncMsg>(OnClientReceiveFighterSync);
            NetworkClient.RegisterHandler<CombatActionMsg>(OnClientReceiveCombatAction);
            NetworkClient.RegisterHandler<MatchStateMsg>(OnClientReceiveMatchState);
        }

        private void OnClientReceivePlayerAssign(PlayerAssignMsg msg)
        {
            if (NetworkServer.active && !msg.isDedicatedServer)
            {
                assignedLocalPlayerId = 1;
                if (GameManager.Instance != null && GameManager.Instance.player1 != null)
                {
                    GameManager.Instance.player1.controlType = ControlType.Human;
                }
                return;
            }

            assignedLocalPlayerId = msg.assignedPlayerId;

            if (GameManager.Instance != null)
            {
                if (assignedLocalPlayerId == 1)
                {
                    if (GameManager.Instance.player1 != null) GameManager.Instance.player1.controlType = ControlType.Human;
                    if (GameManager.Instance.player2 != null) GameManager.Instance.player2.controlType = ControlType.NetworkRemote;
                    if (FightHUD.Instance != null) FightHUD.Instance.ShowBanner("[XAC NHAN] BẠN ĐÃ ĐƯỢC GÁN LÀ PLAYER 1 (XANH CYAN)!", 4f);
                }
                else if (assignedLocalPlayerId == 2)
                {
                    if (GameManager.Instance.player1 != null) GameManager.Instance.player1.controlType = ControlType.NetworkRemote;
                    if (GameManager.Instance.player2 != null) GameManager.Instance.player2.controlType = ControlType.Human;
                    if (FightHUD.Instance != null) FightHUD.Instance.ShowBanner("[XAC NHAN] BẠN ĐÃ ĐƯỢC GÁN LÀ PLAYER 2 (ĐỎ CRIMSON)!", 4f);
                }
                else // Spectator
                {
                    if (GameManager.Instance.player1 != null) GameManager.Instance.player1.controlType = ControlType.NetworkRemote;
                    if (GameManager.Instance.player2 != null) GameManager.Instance.player2.controlType = ControlType.NetworkRemote;
                    if (FightHUD.Instance != null) FightHUD.Instance.ShowBanner("[XEM] BẠN LÀ KHÁN GIẢ (SPECTATOR) ĐANG XEM TRẬN ĐẤU!", 4f);
                }
            }
        }

        public override void OnClientConnect()
        {
            base.OnClientConnect();
            Debug.Log("[ShadowNetwork] Successfully connected to Server.");
        }

        public override void OnClientDisconnect()
        {
            base.OnClientDisconnect();
            Debug.Log("[ShadowNetwork] Disconnected from server.");

            if (!NetworkServer.active)
            {
                if (SteamLobbyManager.Instance != null)
                {
                    SteamLobbyManager.Instance.LeaveLobby();
                }

                ResetFighterControlTypes(false);

                if (FightHUD.Instance != null)
                {
                    string hint = CurrentTransportMode == NetworkTransportMode.Steam
                        ? "[MAT KET NOI] MẤT KẾT NỐI STEAM VỚI HOST! (KIỂM TRA STEAM ĐANG MỞ & STEAM ID)"
                        : "[MAT KET NOI] MẤT KẾT NỐI VỚI SERVER! (KIỂM TRA IP HOST & WINDOWS FIREWALL)";
                    FightHUD.Instance.ShowBanner(hint, 4.5f);
                }
            }
        }

        public override void OnClientError(TransportError error, string reason)
        {
            base.OnClientError(error, reason);
            Debug.LogWarning($"[ShadowNetwork] Client Transport Error: {error} - {reason}");
            if (FightHUD.Instance != null)
            {
                FightHUD.Instance.ShowBanner($"[LOI KET NOI] {error}: {reason}", 4f);
            }
        }

        public override void OnServerError(NetworkConnectionToClient conn, TransportError error, string reason)
        {
            base.OnServerError(conn, error, reason);
            Debug.LogWarning($"[ShadowNetwork] Server Transport Error ({conn?.connectionId}): {error} - {reason}");
        }

        private void ResetFighterControlTypes(bool isConnectedAsHost)
        {
            if (GameManager.Instance == null) return;

            if (GameManager.Instance.player1 != null)
            {
                GameManager.Instance.player1.controlType = ControlType.Human;
            }

            if (GameManager.Instance.player2 != null && FightHUD.Instance != null)
            {
                GameManager.Instance.player2.controlType = isConnectedAsHost && ConnectedClientsCount > 0
                    ? ControlType.NetworkRemote
                    : FightHUD.Instance.p2ControlType;
            }
        }

        // --- MESSAGE BROADCAST & RECEIVE ---
        public void SyncSelectionChange()
        {
            if (!IsNetworkActive || FightHUD.Instance == null) return;

            if (NetworkServer.active)
            {
                SendMatchStateToAll();
            }
            else if (NetworkClient.isConnected)
            {
                MatchStateMsg msg = new MatchStateMsg
                {
                    matchState = (int)FightHUD.Instance.matchState,
                    matchTimer = FightHUD.Instance.matchTimer,
                    p1Wins = FightHUD.Instance.p1RoundWins,
                    p2Wins = FightHUD.Instance.p2RoundWins,
                    currentRound = FightHUD.Instance.currentRound,
                    p1Weapon = (int)FightHUD.Instance.p1SelectedWeapon,
                    p1Skill1 = (int)FightHUD.Instance.p1SelectedSkill1,
                    p1Skill2 = (int)FightHUD.Instance.p1SelectedSkill2,
                    p1ColorIndex = FightHUD.Instance.p1ColorIndex,
                    p1Skin = (int)FightHUD.Instance.p1SelectedSkin,
                    p2Weapon = (int)FightHUD.Instance.p2SelectedWeapon,
                    p2Skill1 = (int)FightHUD.Instance.p2SelectedSkill1,
                    p2Skill2 = (int)FightHUD.Instance.p2SelectedSkill2,
                    p2ColorIndex = FightHUD.Instance.p2ColorIndex,
                    p2Skin = (int)FightHUD.Instance.p2SelectedSkin,
                    p1Arena = (int)FightHUD.Instance.p1SelectedArena,
                    p2Arena = (int)FightHUD.Instance.p2SelectedArena,
                    activeArena = (int)FightHUD.Instance.activeMatchArena,
                    mapVoteSummary = FightHUD.Instance.mapVoteSummaryText ?? "",
                    bannerText = ""
                };
                NetworkClient.Send(msg);
            }
        }

        public void SendMatchStateToAll()
        {
            if (!NetworkServer.active || FightHUD.Instance == null || GameManager.Instance == null) return;

            if (FightHUD.Instance.p1ColorIndex == FightHUD.Instance.p2ColorIndex)
            {
                FightHUD.Instance.p2ColorIndex = FighterCustomization.GetNonDuplicateColorIndex(FightHUD.Instance.p2ColorIndex, FightHUD.Instance.p1ColorIndex);
            }

            MatchStateMsg msg = new MatchStateMsg
            {
                matchState = (int)FightHUD.Instance.matchState,
                matchTimer = FightHUD.Instance.matchTimer,
                p1Wins = FightHUD.Instance.p1RoundWins,
                p2Wins = FightHUD.Instance.p2RoundWins,
                currentRound = FightHUD.Instance.currentRound,
                p1Weapon = (int)FightHUD.Instance.p1SelectedWeapon,
                p1Skill1 = (int)FightHUD.Instance.p1SelectedSkill1,
                p1Skill2 = (int)FightHUD.Instance.p1SelectedSkill2,
                p1ColorIndex = FightHUD.Instance.p1ColorIndex,
                p1Skin = (int)FightHUD.Instance.p1SelectedSkin,
                p2Weapon = (int)FightHUD.Instance.p2SelectedWeapon,
                p2Skill1 = (int)FightHUD.Instance.p2SelectedSkill1,
                p2Skill2 = (int)FightHUD.Instance.p2SelectedSkill2,
                p2ColorIndex = FightHUD.Instance.p2ColorIndex,
                p2Skin = (int)FightHUD.Instance.p2SelectedSkin,
                p1Arena = (int)FightHUD.Instance.p1SelectedArena,
                p2Arena = (int)FightHUD.Instance.p2SelectedArena,
                activeArena = (int)FightHUD.Instance.activeMatchArena,
                mapVoteSummary = FightHUD.Instance.mapVoteSummaryText ?? "",
                bannerText = "",
                p1Damage = GameManager.Instance.player1 != null ? GameManager.Instance.player1.matchTotalDamageDealt : 0,
                p1MaxCombo = GameManager.Instance.player1 != null ? GameManager.Instance.player1.matchMaxCombo : 0,
                p1Parries = GameManager.Instance.player1 != null ? GameManager.Instance.player1.matchParryCount : 0,
                p2Damage = GameManager.Instance.player2 != null ? GameManager.Instance.player2.matchTotalDamageDealt : 0,
                p2MaxCombo = GameManager.Instance.player2 != null ? GameManager.Instance.player2.matchMaxCombo : 0,
                p2Parries = GameManager.Instance.player2 != null ? GameManager.Instance.player2.matchParryCount : 0
            };

            NetworkServer.SendToAll(msg);
        }

        private void OnServerReceiveFighterInput(NetworkConnectionToClient conn, FighterInputMsg msg)
        {
            if (GameManager.Instance == null) return;

            // Route input to P1 or P2 depending on connection
            int targetId = msg.playerId;
            if (CurrentRole == NetworkPlayRole.DedicatedServer)
            {
                if (conn.connectionId == p1ConnectionId) targetId = 1;
                else if (conn.connectionId == p2ConnectionId) targetId = 2;
                else return; // Spectator
            }
            else
            {
                targetId = 2; // Remote client is P2
            }

            FighterController target = targetId == 1 ? GameManager.Instance.player1 : GameManager.Instance.player2;
            if (target != null)
            {
                target.ExecuteNetworkInputs(
                    msg.horizontal, msg.vertical,
                    msg.jump, msg.dash, msg.attack,
                    msg.heavy, msg.skill1, msg.skill2, msg.block
                );
            }
        }

        private void OnServerReceiveFighterSync(NetworkConnectionToClient conn, FighterSyncMsg msg)
        {
            if (GameManager.Instance == null) return;
            FighterController target = msg.playerId == 2 ? GameManager.Instance.player2 : GameManager.Instance.player1;
            if (target != null && target.controlType == ControlType.NetworkRemote)
            {
                target.SyncNetworkState(msg.position, msg.velocity, msg.facing, msg.health, msg.mana, msg.stamina, (FighterState)msg.state, msg.combo);
            }
        }

        private void OnServerReceiveCombatAction(NetworkConnectionToClient conn, CombatActionMsg msg)
        {
            // Broadcast combat action to all clients for synchronized VFX / Audio
            NetworkServer.SendToAll(msg);
        }

        private void OnServerReceiveMatchState(NetworkConnectionToClient conn, MatchStateMsg msg)
        {
            if (FightHUD.Instance != null)
            {
                if (CurrentRole == NetworkPlayRole.DedicatedServer && conn.connectionId == p1ConnectionId)
                {
                    FightHUD.Instance.p1SelectedWeapon = (WeaponType)msg.p1Weapon;
                    FightHUD.Instance.p1SelectedSkill1 = (SkillId)msg.p1Skill1;
                    FightHUD.Instance.p1SelectedSkill2 = (SkillId)msg.p1Skill2;
                    FightHUD.Instance.p1SelectedSkin = (SkinType)msg.p1Skin;
                    FightHUD.Instance.p1ColorIndex = FighterCustomization.GetNonDuplicateColorIndex(msg.p1ColorIndex, FightHUD.Instance.p2ColorIndex);
                    FightHUD.Instance.p1SelectedArena = (ArenaType)msg.p1Arena;
                }
                else
                {
                    FightHUD.Instance.p2SelectedWeapon = (WeaponType)msg.p2Weapon;
                    FightHUD.Instance.p2SelectedSkill1 = (SkillId)msg.p2Skill1;
                    FightHUD.Instance.p2SelectedSkill2 = (SkillId)msg.p2Skill2;
                    FightHUD.Instance.p2SelectedSkin = (SkinType)msg.p2Skin;
                    FightHUD.Instance.p2ColorIndex = FighterCustomization.GetNonDuplicateColorIndex(msg.p2ColorIndex, FightHUD.Instance.p1ColorIndex);
                    FightHUD.Instance.p2SelectedArena = (ArenaType)msg.p2Arena;
                }
                FightHUD.Instance.ApplyPreviewToFighters(false);
                SendMatchStateToAll();
            }
        }

        private void OnClientReceiveFighterSync(FighterSyncMsg msg)
        {
            if (GameManager.Instance == null || NetworkServer.active) return;

            FighterController target = msg.playerId == 1 ? GameManager.Instance.player1 : GameManager.Instance.player2;
            if (target == null) return;

            if (target.colorIndex != msg.colorIndex || (int)target.skinType != msg.skinType)
            {
                Color c = FighterCustomization.GetColor(msg.colorIndex);
                target.ApplyCustomization(c, (SkinType)msg.skinType, msg.colorIndex);
            }

            if (target.controlType == ControlType.NetworkRemote)
            {
                target.SyncNetworkState(msg.position, msg.velocity, msg.facing, msg.health, msg.mana, msg.stamina, (FighterState)msg.state, msg.combo);
            }
            else
            {
                target.currentHealth = msg.health;
                target.currentMana = msg.mana;
                target.currentStamina = msg.stamina;
                if (Vector2.Distance(target.transform.position, msg.position) > 1.8f)
                {
                    target.transform.position = Vector3.Lerp(target.transform.position, new Vector3(msg.position.x, msg.position.y, target.transform.position.z), 0.35f);
                }
            }
        }

        private void OnClientReceiveCombatAction(CombatActionMsg msg)
        {
            if (NetworkServer.active) return;

            int myId = assignedLocalPlayerId;
            if (msg.sourcePlayerId == myId) return;

            if (msg.actionType == 0) // Normal Attack
            {
                ProceduralAudio.Play(SoundType.SwingLight, 0.7f);
            }
            else if (msg.actionType == 1) // Heavy Attack
            {
                ProceduralAudio.Play(SoundType.SwingHeavy, 0.85f);
            }
            else if (msg.actionType == 4) // Parry
            {
                ProceduralAudio.Play(SoundType.Parry, 1f);
                VFX.ShadowVFXManager.Instance.SpawnHitSparks(msg.position, Color.yellow, 22);
            }
            else if (msg.actionType == 5) // Dash
            {
                ProceduralAudio.Play(SoundType.Dash, 0.8f);
            }
            else if (msg.actionType == 6) // Damage
            {
                VFX.ShadowVFXManager.Instance.SpawnHitSparks(msg.position, msg.isHeavy ? Color.red : Color.cyan, msg.isHeavy ? 16 : 8);
                if (msg.damage > 0)
                {
                    VFX.ShadowVFXManager.Instance.SpawnDamageNumber(msg.position, msg.damage, msg.damage > 100);
                }
            }
        }

        private void OnClientReceiveMatchState(MatchStateMsg msg)
        {
            if (FightHUD.Instance == null || GameManager.Instance == null) return;
            if (NetworkServer.active) return;

            MatchState prevState = FightHUD.Instance.matchState;
            MatchState nextState = (MatchState)msg.matchState;

            FightHUD.Instance.matchTimer = msg.matchTimer;
            FightHUD.Instance.p1RoundWins = msg.p1Wins;
            FightHUD.Instance.p2RoundWins = msg.p2Wins;
            FightHUD.Instance.currentRound = msg.currentRound;

            FightHUD.Instance.p1SelectedWeapon = (WeaponType)msg.p1Weapon;
            FightHUD.Instance.p1SelectedSkill1 = (SkillId)msg.p1Skill1;
            FightHUD.Instance.p1SelectedSkill2 = (SkillId)msg.p1Skill2;
            FightHUD.Instance.p1ColorIndex = msg.p1ColorIndex;
            FightHUD.Instance.p1SelectedSkin = (SkinType)msg.p1Skin;

            FightHUD.Instance.p2SelectedWeapon = (WeaponType)msg.p2Weapon;
            FightHUD.Instance.p2SelectedSkill1 = (SkillId)msg.p2Skill1;
            FightHUD.Instance.p2SelectedSkill2 = (SkillId)msg.p2Skill2;
            FightHUD.Instance.p2ColorIndex = msg.p2ColorIndex;
            FightHUD.Instance.p2SelectedSkin = (SkinType)msg.p2Skin;

            FightHUD.Instance.p1SelectedArena = (ArenaType)msg.p1Arena;
            FightHUD.Instance.p2SelectedArena = (ArenaType)msg.p2Arena;
            FightHUD.Instance.activeMatchArena = (ArenaType)msg.activeArena;
            if (!string.IsNullOrEmpty(msg.mapVoteSummary))
            {
                FightHUD.Instance.mapVoteSummaryText = msg.mapVoteSummary;
            }

            if (Arena.ArenaBuilder.Instance != null && Arena.ArenaBuilder.Instance.currentArenaType != FightHUD.Instance.activeMatchArena)
            {
                Arena.ArenaBuilder.Instance.RebuildArena(FightHUD.Instance.activeMatchArena);
            }

            FightHUD.Instance.ApplyPreviewToFighters(false);

            if (GameManager.Instance.player1 != null)
            {
                GameManager.Instance.player1.matchTotalDamageDealt = msg.p1Damage;
                GameManager.Instance.player1.matchMaxCombo = msg.p1MaxCombo;
                GameManager.Instance.player1.matchParryCount = msg.p1Parries;
            }
            if (GameManager.Instance.player2 != null)
            {
                GameManager.Instance.player2.matchTotalDamageDealt = msg.p2Damage;
                GameManager.Instance.player2.matchMaxCombo = msg.p2MaxCombo;
                GameManager.Instance.player2.matchParryCount = msg.p2Parries;
            }

            if (prevState != MatchState.RoundIntro && nextState == MatchState.RoundIntro)
            {
                FightHUD.Instance.StartDuel();
            }
            else if (prevState != MatchState.Selection && nextState == MatchState.Selection)
            {
                FightHUD.Instance.EndMatchAndReset(false);
            }
            else
            {
                FightHUD.Instance.matchState = nextState;
            }

            if (!string.IsNullOrEmpty(msg.bannerText))
            {
                FightHUD.Instance.ShowBanner(msg.bannerText, 3f);
            }
        }
    }
}
