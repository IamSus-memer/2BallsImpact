#if !(UNITY_STANDALONE_WIN || UNITY_STANDALONE_LINUX || UNITY_STANDALONE_OSX || STEAMWORKS_WIN || STEAMWORKS_LIN_OSX)
#define DISABLESTEAMWORKS
#endif

using System;
using System.Collections.Generic;
using UnityEngine;
using Mirror;
using ShadowFight2D.Core;
using ShadowFight2D.UI;
#if !DISABLESTEAMWORKS
using Steamworks;
#endif

namespace ShadowFight2D.Network
{
    [Serializable]
    public class SteamLobbyInfo
    {
        public ulong lobbyId;
        public string lobbyName;
        public string hostName;
        public string hostSteamId;
        public int memberCount;
        public int maxMembers;
        public int playerCount;
        public bool isBossRaid;
    }

    public class SteamLobbyManager : MonoBehaviour
    {
        public static SteamLobbyManager Instance { get; private set; }

        public const string GAME_LOBBY_KEY = "ShadowFight2D_DuelOfSpheres_v1";
        private const string KEY_GAME = "GameKey";
        private const string KEY_HOST_ADDR = "HostAddress";
        private const string KEY_HOST_NAME = "HostName";
        private const string KEY_LOBBY_NAME = "LobbyName";
        private const string KEY_PLAYER_COUNT = "PlayerCount";
        private const string KEY_ROOM_MODE = "RoomMode";
        public const string ROOM_MODE_PVP = "PvP";
        public const string ROOM_MODE_BOSS_RAID = "BossRaid";

        public bool IsCreatingLobby { get; private set; }
        public bool IsSearchingLobbies { get; private set; }
        public bool IsJoiningLobby { get; private set; }
        public bool showLobbyBrowserModal = false;
        public bool pendingHostAsSpectator { get; private set; } = false;
        public bool pendingJoinAsSpectator { get; private set; } = false;
        public bool pendingCreateBossRaid { get; private set; } = false;
        public string LastStatusMessage { get; private set; } = "";
        public readonly List<SteamLobbyInfo> FoundLobbies = new List<SteamLobbyInfo>();

#if !DISABLESTEAMWORKS
        public CSteamID CurrentLobbyId { get; private set; } = CSteamID.Nil;

        public bool IsSteamInitialized => SteamManager.Initialized;
        public bool InLobby => IsSteamInitialized && CurrentLobbyId.IsValid() && CurrentLobbyId != CSteamID.Nil;
        public string LocalSteamName => IsSteamInitialized ? SteamFriends.GetPersonaName() : "Chưa kết nối Steam";
        public string LocalSteamId64 => IsSteamInitialized ? SteamUser.GetSteamID().m_SteamID.ToString() : "";

        private CallResult<LobbyCreated_t> _crLobbyCreated;
        private CallResult<LobbyMatchList_t> _crLobbyMatchList;
        private CallResult<LobbyEnter_t> _crLobbyEntered;

        private Callback<GameLobbyJoinRequested_t> _cbLobbyJoinRequested;
        private Callback<LobbyChatUpdate_t> _cbLobbyChatUpdate;
        private bool _callbacksRegistered = false;
        private bool _checkedLaunchArgs = false;
#else
        public bool IsSteamInitialized => false;
        public bool InLobby => false;
        public string LocalSteamName => "Steam không khả dụng";
        public string LocalSteamId64 => "";
#endif

        public static void EnsureInitialized()
        {
            if (Instance != null) return;

            var existing = FindAnyObjectByType<SteamLobbyManager>();
            if (existing != null)
            {
                Instance = existing;
                return;
            }

            if (ShadowNetworkManager.Instance != null)
            {
                Instance = ShadowNetworkManager.Instance.gameObject.AddComponent<SteamLobbyManager>();
            }
            else
            {
                GameObject obj = new GameObject("SteamLobbyManager");
                DontDestroyOnLoad(obj);
                Instance = obj.AddComponent<SteamLobbyManager>();
            }
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
        }

        private void Start()
        {
#if !DISABLESTEAMWORKS
            TryInitializeSteamCallbacks();
            CheckCommandLineLobbyInvite();
#endif
        }

        private void OnEnable()
        {
#if !DISABLESTEAMWORKS
            TryInitializeSteamCallbacks();
#endif
        }

        private void OnDisable()
        {
#if !DISABLESTEAMWORKS
            DisposeCallbacks();
#endif
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                LeaveLobby();
#if !DISABLESTEAMWORKS
                DisposeCallbacks();
#endif
                Instance = null;
            }
        }

#if !DISABLESTEAMWORKS
        public bool RetrySteamConnection()
        {
            if (SteamManager.RetryInit())
            {
                TryInitializeSteamCallbacks();
                if (ShadowNetworkManager.Instance != null && !ShadowNetworkManager.Instance.IsNetworkActive)
                {
                    ShadowNetworkManager.Instance.SetTransportMode(NetworkTransportMode.Steam, silent: true);
                }
                ShowStatusBanner($"[STEAM] KẾT NỐI STEAM THÀNH CÔNG! ({LocalSteamName})", 3.5f);
                return true;
            }

            string err = SteamManager.LastInitError;
            LastStatusMessage = string.IsNullOrEmpty(err) ? "Steam chưa chạy" : err;
            ShowStatusBanner($"[STEAM] KẾT NỐI THẤT BẠI: {LastStatusMessage}", 4.5f);
            return false;
        }

        private void TryInitializeSteamCallbacks()
        {
            if (_callbacksRegistered) return;
            if (!SteamManager.Initialized)
            {
                LastStatusMessage = string.IsNullOrEmpty(SteamManager.LastInitError)
                    ? "Steam chưa chạy (Hãy bật Steam rồi bấm Thử Kết Nối)"
                    : SteamManager.LastInitError;
                return;
            }

            _crLobbyCreated = CallResult<LobbyCreated_t>.Create(OnLobbyCreated);
            _crLobbyMatchList = CallResult<LobbyMatchList_t>.Create(OnLobbyMatchList);
            _crLobbyEntered = CallResult<LobbyEnter_t>.Create(OnLobbyEntered);

            _cbLobbyJoinRequested = Callback<GameLobbyJoinRequested_t>.Create(OnGameLobbyJoinRequested);
            _cbLobbyChatUpdate = Callback<LobbyChatUpdate_t>.Create(OnLobbyChatUpdate);

            _callbacksRegistered = true;
            LastStatusMessage = $"Steam sẵn sàng ({LocalSteamName})";
        }

        private void DisposeCallbacks()
        {
            _crLobbyCreated?.Dispose();
            _crLobbyCreated = null;
            _crLobbyMatchList?.Dispose();
            _crLobbyMatchList = null;
            _crLobbyEntered?.Dispose();
            _crLobbyEntered = null;
            _cbLobbyJoinRequested?.Dispose();
            _cbLobbyJoinRequested = null;
            _cbLobbyChatUpdate?.Dispose();
            _cbLobbyChatUpdate = null;
            _callbacksRegistered = false;
        }

        private void CheckCommandLineLobbyInvite()
        {
            if (_checkedLaunchArgs || !SteamManager.Initialized) return;
            _checkedLaunchArgs = true;

            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (string.Equals(args[i], "+connect_lobby", StringComparison.OrdinalIgnoreCase) &&
                    ulong.TryParse(args[i + 1], out ulong lobbyId) && lobbyId > 0)
                {
                    Debug.Log($"[SteamLobby] Launch argument +connect_lobby detected: {lobbyId}");
                    JoinLobby(new CSteamID(lobbyId));
                    break;
                }
            }
        }

        public void CreateLobby(bool asSpectator = false, ELobbyType lobbyType = ELobbyType.k_ELobbyTypePublic, int maxMembers = 10)
        {
            CreateLobbyInternal(asSpectator, isBossRaid: false, lobbyType: lobbyType, maxMembers: maxMembers);
        }

        public void CreateBossRaidLobby(bool asSpectator = false, ELobbyType lobbyType = ELobbyType.k_ELobbyTypePublic)
        {
            CreateLobbyInternal(asSpectator, isBossRaid: true, lobbyType: lobbyType, maxMembers: Raid.BossRaidCatalog.MAX_ROOM_PLAYERS);
        }

        private void CreateLobbyInternal(bool asSpectator, bool isBossRaid, ELobbyType lobbyType, int maxMembers)
        {
            TryInitializeSteamCallbacks();
            if (!IsSteamInitialized)
            {
                ShowStatusBanner("[STEAM] CHƯA KẾT NỐI ĐƯỢC STEAM! HÃY MỞ ỨNG DỤNG STEAM VÀ ĐĂNG NHẬP TRƯỚC.", 4.5f);
                return;
            }

            if (IsCreatingLobby) return;

            if (ShadowNetworkManager.Instance != null && ShadowNetworkManager.Instance.IsNetworkActive)
            {
                ShadowNetworkManager.Instance.StopMatch();
            }

            LeaveLobby();

            pendingHostAsSpectator = asSpectator;
            pendingCreateBossRaid = isBossRaid;
            IsCreatingLobby = true;
            LastStatusMessage = isBossRaid ? "Đang tạo phòng Boss Raid 4 người trên Steam..." : "Đang tạo phòng trên Steam...";
            ShowStatusBanner(isBossRaid ? "[RAID STEAM] ĐANG TẠO PHÒNG 4 NGƯỜI TRÊN STEAM..." : "[STEAM] ĐANG TẠO PHÒNG TRÊN STEAM...", 2.5f);

            SteamAPICall_t apiCall = SteamMatchmaking.CreateLobby(lobbyType, maxMembers);
            _crLobbyCreated.Set(apiCall);
        }

        public void RefreshLobbyList()
        {
            TryInitializeSteamCallbacks();
            if (!IsSteamInitialized)
            {
                ShowStatusBanner("[STEAM] CHƯA KẾT NỐI ĐƯỢC STEAM! KHÔNG THỂ TÌM PHÒNG.", 4f);
                return;
            }

            IsSearchingLobbies = true;
            FoundLobbies.Clear();
            LastStatusMessage = "Đang tìm phòng Steam...";

            SteamMatchmaking.AddRequestLobbyListStringFilter(KEY_GAME, GAME_LOBBY_KEY, ELobbyComparison.k_ELobbyComparisonEqual);
            SteamMatchmaking.AddRequestLobbyListDistanceFilter(ELobbyDistanceFilter.k_ELobbyDistanceFilterWorldwide);
            SteamMatchmaking.AddRequestLobbyListResultCountFilter(25);

            SteamAPICall_t apiCall = SteamMatchmaking.RequestLobbyList();
            _crLobbyMatchList.Set(apiCall);
        }

        public void JoinLobby(ulong lobbyId, bool asSpectator = false)
        {
            JoinLobby(new CSteamID(lobbyId), asSpectator);
        }

        public void JoinLobby(CSteamID lobbyId, bool asSpectator = false)
        {
            TryInitializeSteamCallbacks();
            if (!IsSteamInitialized)
            {
                ShowStatusBanner("[STEAM] CHƯA KẾT NỐI ĐƯỢC STEAM! KHÔNG THỂ VÀO PHÒNG.", 4f);
                return;
            }

            if (!lobbyId.IsValid() || lobbyId == CSteamID.Nil)
            {
                ShowStatusBanner("[STEAM] MÃ LOBBY KHÔNG HỢP LỆ!", 3.5f);
                return;
            }

            if (ShadowNetworkManager.Instance != null && ShadowNetworkManager.Instance.IsNetworkActive)
            {
                ShadowNetworkManager.Instance.StopMatch();
            }

            LeaveLobby();

            pendingJoinAsSpectator = asSpectator;
            IsJoiningLobby = true;
            LastStatusMessage = "Đang vào Lobby Steam...";
            ShowStatusBanner("[STEAM] ĐANG KẾT NỐI VÀO LOBBY STEAM...", 3f);

            SteamAPICall_t apiCall = SteamMatchmaking.JoinLobby(lobbyId);
            _crLobbyEntered.Set(apiCall);
        }

        public void UpdateLobbyPlayerCount(int playerCount, int maxFighters = 2)
        {
            if (InLobby && NetworkServer.active)
            {
                SteamMatchmaking.SetLobbyData(CurrentLobbyId, KEY_PLAYER_COUNT, Mathf.Clamp(playerCount, 0, Mathf.Max(2, maxFighters)).ToString());
            }
        }

        public void OpenInviteOverlay()
        {
            if (!IsSteamInitialized)
            {
                ShowStatusBanner("[STEAM] CHƯA KẾT NỐI ĐƯỢC STEAM!", 3.5f);
                return;
            }

            if (!InLobby)
            {
                ShowStatusBanner("[STEAM] HÃY BẤM 'TẠO PHÒNG STEAM' TRƯỚC KHI MỜI BẠN BÈ!", 3.5f);
                return;
            }

            SteamFriends.ActivateGameOverlayInviteDialog(CurrentLobbyId);
        }

        public void LeaveLobby()
        {
            if (IsSteamInitialized && CurrentLobbyId.IsValid() && CurrentLobbyId != CSteamID.Nil)
            {
                SteamMatchmaking.LeaveLobby(CurrentLobbyId);
                Debug.Log($"[SteamLobby] Left lobby {CurrentLobbyId}");
            }
            CurrentLobbyId = CSteamID.Nil;
            IsCreatingLobby = false;
            IsJoiningLobby = false;
        }

        private void OnLobbyCreated(LobbyCreated_t callback, bool bIOFailure)
        {
            IsCreatingLobby = false;

            if (bIOFailure || callback.m_eResult != EResult.k_EResultOK)
            {
                LastStatusMessage = $"Tạo phòng Steam thất bại ({callback.m_eResult})";
                ShowStatusBanner($"[STEAM] TẠO PHÒNG THẤT BẠI! MÃ LỖI: {callback.m_eResult}", 4.5f);
                return;
            }

            CurrentLobbyId = new CSteamID(callback.m_ulSteamIDLobby);
            string mySteamId = SteamUser.GetSteamID().m_SteamID.ToString();
            string myName = SteamFriends.GetPersonaName();

            SteamMatchmaking.SetLobbyData(CurrentLobbyId, KEY_GAME, GAME_LOBBY_KEY);
            SteamMatchmaking.SetLobbyData(CurrentLobbyId, KEY_HOST_ADDR, mySteamId);
            SteamMatchmaking.SetLobbyData(CurrentLobbyId, KEY_HOST_NAME, myName);
            SteamMatchmaking.SetLobbyData(CurrentLobbyId, KEY_ROOM_MODE, pendingCreateBossRaid ? ROOM_MODE_BOSS_RAID : ROOM_MODE_PVP);
            SteamMatchmaking.SetLobbyData(CurrentLobbyId, KEY_LOBBY_NAME, pendingCreateBossRaid ? $"[RAID] Phòng của {myName}" : $"Phòng của {myName}");
            SteamMatchmaking.SetLobbyData(CurrentLobbyId, KEY_PLAYER_COUNT, pendingHostAsSpectator ? "0" : "1");

            LastStatusMessage = pendingCreateBossRaid ? $"Đã mở phòng Boss Raid Steam ({myName})" : $"Đã mở phòng Steam ({myName})";
            Debug.Log($"[SteamLobby] Lobby created: {CurrentLobbyId}, HostAddress={mySteamId}, HostAsSpectator={pendingHostAsSpectator}, BossRaid={pendingCreateBossRaid}");

            if (ShadowNetworkManager.Instance != null)
            {
                if (pendingCreateBossRaid)
                {
                    ShadowNetworkManager.Instance.StartSteamBossRaidHost(pendingHostAsSpectator);
                }
                else
                {
                    ShadowNetworkManager.Instance.StartSteamHostMatch(pendingHostAsSpectator);
                }
            }
        }

        private void OnLobbyMatchList(LobbyMatchList_t callback, bool bIOFailure)
        {
            IsSearchingLobbies = false;
            FoundLobbies.Clear();

            if (bIOFailure)
            {
                LastStatusMessage = "Lỗi tìm phòng Steam";
                ShowStatusBanner("[STEAM] KHÔNG THỂ TẢI DANH SÁCH PHÒNG STEAM!", 3.5f);
                return;
            }

            for (int i = 0; i < callback.m_nLobbiesMatching; i++)
            {
                CSteamID lobbyId = SteamMatchmaking.GetLobbyByIndex(i);
                string gameKey = SteamMatchmaking.GetLobbyData(lobbyId, KEY_GAME);
                if (gameKey != GAME_LOBBY_KEY) continue;

                string hostAddr = SteamMatchmaking.GetLobbyData(lobbyId, KEY_HOST_ADDR);
                if (string.IsNullOrEmpty(hostAddr)) continue;

                string hostName = SteamMatchmaking.GetLobbyData(lobbyId, KEY_HOST_NAME);
                string lobbyName = SteamMatchmaking.GetLobbyData(lobbyId, KEY_LOBBY_NAME);
                string roomMode = SteamMatchmaking.GetLobbyData(lobbyId, KEY_ROOM_MODE);
                bool isRaidLobby = string.Equals(roomMode, ROOM_MODE_BOSS_RAID, StringComparison.OrdinalIgnoreCase);
                int members = SteamMatchmaking.GetNumLobbyMembers(lobbyId);
                string playerCountRaw = SteamMatchmaking.GetLobbyData(lobbyId, KEY_PLAYER_COUNT);
                int maxCap = isRaidLobby ? Raid.BossRaidCatalog.MAX_ACTIVE_FIGHTERS : 2;
                int parsedPlayers = int.TryParse(playerCountRaw, out int pc) ? Mathf.Clamp(pc, 0, maxCap) : Mathf.Min(maxCap, members);

                FoundLobbies.Add(new SteamLobbyInfo
                {
                    lobbyId = lobbyId.m_SteamID,
                    lobbyName = string.IsNullOrEmpty(lobbyName) ? $"Phòng #{lobbyId.m_SteamID % 10000}" : lobbyName,
                    hostName = string.IsNullOrEmpty(hostName) ? "Unknown" : hostName,
                    hostSteamId = hostAddr,
                    memberCount = members,
                    maxMembers = SteamMatchmaking.GetLobbyMemberLimit(lobbyId),
                    playerCount = parsedPlayers,
                    isBossRaid = isRaidLobby
                });
            }

            LastStatusMessage = $"Tìm thấy {FoundLobbies.Count} phòng Steam";
        }

        private void OnLobbyEntered(LobbyEnter_t callback, bool bIOFailure)
        {
            IsJoiningLobby = false;

            if (bIOFailure || (EChatRoomEnterResponse)callback.m_EChatRoomEnterResponse != EChatRoomEnterResponse.k_EChatRoomEnterResponseSuccess)
            {
                LastStatusMessage = "Không thể vào Lobby Steam";
                ShowStatusBanner($"[STEAM] VÀO PHÒNG THẤT BẠI! ({(EChatRoomEnterResponse)callback.m_EChatRoomEnterResponse})", 4f);
                return;
            }

            CurrentLobbyId = new CSteamID(callback.m_ulSteamIDLobby);

            if (NetworkServer.active)
                return;

            string hostAddress = SteamMatchmaking.GetLobbyData(CurrentLobbyId, KEY_HOST_ADDR);
            string hostName = SteamMatchmaking.GetLobbyData(CurrentLobbyId, KEY_HOST_NAME);
            string roomMode = SteamMatchmaking.GetLobbyData(CurrentLobbyId, KEY_ROOM_MODE);
            bool isRaidLobby = string.Equals(roomMode, ROOM_MODE_BOSS_RAID, StringComparison.OrdinalIgnoreCase);

            if (string.IsNullOrEmpty(hostAddress))
            {
                LastStatusMessage = "Phòng Steam không hợp lệ";
                ShowStatusBanner("[STEAM] PHÒNG KHÔNG CÓ ĐỊA CHỈ HOST HỢP LỆ!", 4f);
                LeaveLobby();
                return;
            }

            showLobbyBrowserModal = false;
            if (FightHUD.Instance != null)
            {
                FightHUD.Instance.currentMenuMode = isRaidLobby ? GameMenuMode.BossRaidSetup : GameMenuMode.OnlineSetup;
            }

            LastStatusMessage = $"Đang kết nối tới {hostName}...";
            Debug.Log($"[SteamLobby] Entered lobby {CurrentLobbyId} (BossRaid={isRaidLobby}), connecting to Host SteamID={hostAddress}");

            if (ShadowNetworkManager.Instance != null)
            {
                if (isRaidLobby)
                {
                    ShadowNetworkManager.Instance.JoinSteamBossRaidMatch(hostAddress, hostName, pendingJoinAsSpectator);
                }
                else
                {
                    ShadowNetworkManager.Instance.JoinSteamMatch(hostAddress, hostName, pendingJoinAsSpectator);
                }
            }
        }

        private void OnGameLobbyJoinRequested(GameLobbyJoinRequested_t callback)
        {
            Debug.Log($"[SteamLobby] Friend invite accepted for lobby {callback.m_steamIDLobby}");
            if (FightHUD.Instance != null)
            {
                if (FightHUD.Instance.matchState != MatchState.Selection || FightHUD.Instance.isStoryModeMatch || FightHUD.Instance.HasActiveStoryModal)
                {
                    FightHUD.Instance.EndMatchAndReset(false);
                }
                FightHUD.Instance.currentMenuMode = GameMenuMode.OnlineSetup;
            }
            JoinLobby(callback.m_steamIDLobby);
        }

        private void OnLobbyChatUpdate(LobbyChatUpdate_t callback)
        {
            if (callback.m_ulSteamIDLobby != CurrentLobbyId.m_SteamID) return;

            CSteamID changedUser = new CSteamID(callback.m_ulSteamIDUserChanged);
            if (changedUser == SteamUser.GetSteamID()) return;

            string persona = SteamFriends.GetFriendPersonaName(changedUser);
            EChatMemberStateChange stateChange = (EChatMemberStateChange)callback.m_rgfChatMemberStateChange;

            if ((stateChange & EChatMemberStateChange.k_EChatMemberStateChangeEntered) != 0)
            {
                ShowStatusBanner($"[STEAM] {persona} ĐÃ THAM GIA LOBBY!", 3.5f);
            }
            else if ((stateChange & (EChatMemberStateChange.k_EChatMemberStateChangeLeft |
                                     EChatMemberStateChange.k_EChatMemberStateChangeDisconnected |
                                     EChatMemberStateChange.k_EChatMemberStateChangeKicked)) != 0)
            {
                ShowStatusBanner($"[STEAM] {persona} ĐÃ RỜI LOBBY!", 3f);
            }
        }
#else
        public void CreateLobby(bool asSpectator = false, int lobbyType = 2, int maxMembers = 10)
        {
            ShowStatusBanner("[STEAM] NỀN TẢNG HIỆN TẠI KHÔNG HỖ TRỢ STEAMWORKS!", 4f);
        }

        public void CreateBossRaidLobby(bool asSpectator = false, int lobbyType = 2)
        {
            ShowStatusBanner("[RAID STEAM] NỀN TẢNG HIỆN TẠI KHÔNG HỖ TRỢ STEAMWORKS!", 4f);
        }

        public void RefreshLobbyList() { }
        public void JoinLobby(ulong lobbyId, bool asSpectator = false) { }
        public void UpdateLobbyPlayerCount(int playerCount, int maxFighters = 2) { }
        public void OpenInviteOverlay() { }
        public void LeaveLobby() { }
#endif

        private void ShowStatusBanner(string msg, float duration)
        {
            if (FightHUD.Instance != null)
            {
                FightHUD.Instance.ShowBanner(msg, duration);
            }
            else
            {
                Debug.Log(msg);
            }
        }
    }
}
