// The SteamManager is designed to work with Steamworks.NET
// This file is released into the public domain.
// Where that dedication is not recognized you are granted a perpetual,
// irrevocable license to copy and modify this file as you see fit.
//
// Version: 1.0.13 (Enhanced with InitEx diagnostics, RetryInit & standalone steam_appid safeguard)

#if !(UNITY_STANDALONE_WIN || UNITY_STANDALONE_LINUX || UNITY_STANDALONE_OSX || STEAMWORKS_WIN || STEAMWORKS_LIN_OSX)
#define DISABLESTEAMWORKS
#endif

using UnityEngine;
#if !DISABLESTEAMWORKS
using System;
using System.IO;
using System.Collections;
using Steamworks;
#endif

//
// The SteamManager provides a base implementation of Steamworks.NET on which you can build upon.
// It handles the basics of starting up and shutting down the SteamAPI for use.
//
[DisallowMultipleComponent]
public class SteamManager : MonoBehaviour {
#if !DISABLESTEAMWORKS
	protected static bool s_EverInitialized = false;

	protected static SteamManager s_instance;
	protected static SteamManager Instance {
		get {
			if (s_instance == null) {
				return new GameObject("SteamManager").AddComponent<SteamManager>();
			}
			else {
				return s_instance;
			}
		}
	}

	protected bool m_bInitialized = false;
	public static bool Initialized {
		get {
			return Instance.m_bInitialized;
		}
	}

	public static string LastInitError { get; private set; } = "";

	protected SteamAPIWarningMessageHook_t m_SteamAPIWarningMessageHook;

	[AOT.MonoPInvokeCallback(typeof(SteamAPIWarningMessageHook_t))]
	protected static void SteamAPIDebugTextHook(int nSeverity, System.Text.StringBuilder pchDebugText) {
		Debug.LogWarning(pchDebugText);
	}

#if UNITY_2019_3_OR_NEWER
	// In case of disabled Domain Reload, reset static members before entering Play Mode.
	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void InitOnPlayMode()
	{
		s_EverInitialized = false;
		s_instance = null;
		LastInitError = "";
	}
#endif

	public static bool RetryInit() {
		if (Instance.m_bInitialized) {
			return true;
		}
		return Instance.TryInitializeSteam();
	}

	protected virtual void Awake() {
		// Only one instance of SteamManager at a time!
		if (s_instance != null) {
			Destroy(gameObject);
			return;
		}
		s_instance = this;

		if (s_EverInitialized) {
			throw new System.Exception("Tried to Initialize the SteamAPI twice in one session!");
		}

		// We want our SteamManager Instance to persist across scenes.
		DontDestroyOnLoad(gameObject);

		TryInitializeSteam();
	}

	private void EnsureStandaloneAppIdFile() {
		if (Application.isEditor) return;

		try {
			string exeDir = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
			string cwdAppIdPath = Path.Combine(Directory.GetCurrentDirectory(), "steam_appid.txt");
			string exeAppIdPath = Path.Combine(exeDir, "steam_appid.txt");

			// If launched from a shortcut with another working directory, switch CWD to exe folder when steam_appid.txt is there
			if (!File.Exists(cwdAppIdPath) && File.Exists(exeAppIdPath)) {
				Directory.SetCurrentDirectory(exeDir);
				cwdAppIdPath = exeAppIdPath;
			}

			// Fallback: if build folder is missing steam_appid.txt (and not launched via Steam client), write default Spacewar 480
			if (!File.Exists(cwdAppIdPath) && string.IsNullOrEmpty(Environment.GetEnvironmentVariable("SteamAppId"))) {
				string targetPath = Directory.Exists(exeDir) ? exeAppIdPath : cwdAppIdPath;
				File.WriteAllText(targetPath, "480");
				if (Directory.Exists(exeDir)) {
					Directory.SetCurrentDirectory(exeDir);
				}
				Debug.LogWarning($"[Steamworks.NET] 'steam_appid.txt' was missing next to executable. Created default '480' at '{targetPath}'.");
			}
		}
		catch (Exception ex) {
			Debug.LogWarning($"[Steamworks.NET] Could not verify/create steam_appid.txt: {ex.Message}");
		}
	}

	private bool TryInitializeSteam() {
		if (m_bInitialized) return true;

		if (!Packsize.Test()) {
			Debug.LogError("[Steamworks.NET] Packsize Test returned false, the wrong version of Steamworks.NET is being run in this platform.", this);
		}

		if (!DllCheck.Test()) {
			Debug.LogError("[Steamworks.NET] DllCheck Test returned false, One or more of the Steamworks binaries seems to be the wrong version.", this);
		}

		EnsureStandaloneAppIdFile();

		try {
			// Once you get a Steam AppID assigned by Valve, replace AppId_t.Invalid with your AppID and remove steam_appid.txt.
			if (SteamAPI.RestartAppIfNecessary(AppId_t.Invalid)) {
				Debug.Log("[Steamworks.NET] Shutting down because RestartAppIfNecessary returned true. Steam will restart the application.");
				Application.Quit();
				return false;
			}
		}
		catch (System.DllNotFoundException e) {
			LastInitError = "Không tìm thấy thư viện steam_api64.dll";
			Debug.LogError("[Steamworks.NET] Could not load [lib]steam_api.dll/so/dylib. It's likely not in the correct location. Refer to the README for more details.\n" + e, this);
			return false;
		}

		ESteamAPIInitResult initResult = SteamAPI.InitEx(out string steamErrMsg);
		m_bInitialized = (initResult == ESteamAPIInitResult.k_ESteamAPIInitResult_OK);
		if (!m_bInitialized) {
			LastInitError = string.IsNullOrEmpty(steamErrMsg) ? initResult.ToString() : steamErrMsg;
			Debug.LogError($"[Steamworks.NET] SteamAPI.InitEx() failed ({initResult}): {steamErrMsg}", this);
			return false;
		}

		LastInitError = "";
		s_EverInitialized = true;

		if (enabled && m_SteamAPIWarningMessageHook == null) {
			m_SteamAPIWarningMessageHook = new SteamAPIWarningMessageHook_t(SteamAPIDebugTextHook);
			SteamClient.SetWarningMessageHook(m_SteamAPIWarningMessageHook);
		}
		return true;
	}

	// This should only ever get called on first load and after an Assembly reload, You should never Disable the Steamworks Manager yourself.
	protected virtual void OnEnable() {
		if (s_instance == null) {
			s_instance = this;
		}

		if (!m_bInitialized) {
			return;
		}

		if (m_SteamAPIWarningMessageHook == null) {
			// Set up our callback to receive warning messages from Steam.
			// You must launch with "-debug_steamapi" in the launch args to receive warnings.
			m_SteamAPIWarningMessageHook = new SteamAPIWarningMessageHook_t(SteamAPIDebugTextHook);
			SteamClient.SetWarningMessageHook(m_SteamAPIWarningMessageHook);
		}
	}

	// OnApplicationQuit gets called too early to shutdown the SteamAPI.
	// Because the SteamManager should be persistent and never disabled or destroyed we can shutdown the SteamAPI here.
	// Thus it is not recommended to perform any Steamworks work in other OnDestroy functions as the order of execution can not be garenteed upon Shutdown. Prefer OnDisable().
	protected virtual void OnDestroy() {
		if (s_instance != this) {
			return;
		}

		s_instance = null;

		if (!m_bInitialized) {
			return;
		}

		SteamAPI.Shutdown();
	}

	protected virtual void Update() {
		if (!m_bInitialized) {
			return;
		}

		// Run Steam client callbacks
		SteamAPI.RunCallbacks();
	}
#else
	public static bool Initialized => false;
	public static string LastInitError => "Nền tảng không hỗ trợ Steamworks";
	public static bool RetryInit() => false;
#endif // !DISABLESTEAMWORKS
}
