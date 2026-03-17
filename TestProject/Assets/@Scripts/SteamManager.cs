using Netcode.Transports.Facepunch;
using Steamworks;
using Steamworks.Data;
using System;
using Unity.Netcode;
using UnityEngine;

/// <summary>
/// Steam 클라이언트 초기화 및 유지.
/// SplashScene의 빈 GameObject에 부착 — DontDestroyOnLoad로 전 씬에 유지됩니다.
/// ※ Assets/ 루트에 steam_appid.txt 파일을 생성하고 AppID를 입력하세요.
/// </summary>
public class SteamManager : MonoBehaviour
{
    public static SteamManager Instance { get; private set; }
    public static bool Initialized { get; private set; }

    [Header("Steam App ID (steam_appid.txt 와 동일)")]
    [SerializeField] private uint appId = 480; // 480 = SpaceWar 테스트 AppID

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        InitializeSteam();
    }

    private void InitializeSteam()
    {
        if (SteamClient.IsValid)
        {
            Initialized = true;
            Debug.Log("[SteamManager] 이미 초기화됨 — 재초기화 생략");
            return;
        }

        try
        {
            SteamClient.Init(appId, true);
            Initialized = true;
            Debug.Log($"[SteamManager] 초기화 완료 — {SteamClient.Name} ({SteamClient.SteamId})");
        }
        catch (Exception e)
        {
            Initialized = false;
            Debug.LogError($"[SteamManager] 초기화 실패: {e.Message}");
        }
    }

    // Facepunch는 콜백을 매 프레임 수동으로 실행해야 합니다
    private void Update()
    {
        if (Initialized) SteamClient.RunCallbacks();
    }

    private void OnApplicationQuit()
    {
        if (!Initialized) return;
        SteamClient.Shutdown();
        Initialized = false;
    }
}
