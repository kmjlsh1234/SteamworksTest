using Netcode.Transports.Facepunch;
using Steamworks;
using Steamworks.Data;
using System;
using System.Threading.Tasks;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Steam 로비 생성/탐색/참가 담당.
/// SteamManager와 동일한 DontDestroyOnLoad GameObject에 함께 부착합니다.
/// </summary>
public class LobbyManager : MonoBehaviour
{
    public static LobbyManager Instance { get; private set; }

    public Lobby? CurrentLobby { get; private set; }
    public bool IsHost => NetworkManager.Singleton != null && NetworkManager.Singleton.IsHost;

    [Header("Lobby Settings")]
    [SerializeField] private int maxPlayers = 4;
    private const string GameTag = "SpellBrigadeClone_v1";

    // ── UI에서 구독할 이벤트 ──────────────────────────────────────────────
    public event Action<string> OnStatusChanged;   // 상태 메시지
    public event Action OnHostStarted;     // 호스트 준비 완료
    public event Action OnMatchFound;      // 클라이언트 로비 입장 완료
    public event Action<string> OnMatchFailed;     // 오류

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    private void OnEnable()
    {
        SteamMatchmaking.OnLobbyCreated += HandleLobbyCreated;
        SteamMatchmaking.OnLobbyEntered += HandleLobbyEntered;
        SteamMatchmaking.OnLobbyMemberJoined += HandleMemberJoined;
        SteamMatchmaking.OnLobbyMemberLeave += HandleMemberLeave;
        SteamFriends.OnGameLobbyJoinRequested += HandleJoinRequest;
    }

    private void OnDisable()
    {
        SteamMatchmaking.OnLobbyCreated -= HandleLobbyCreated;
        SteamMatchmaking.OnLobbyEntered -= HandleLobbyEntered;
        SteamMatchmaking.OnLobbyMemberJoined -= HandleMemberJoined;
        SteamMatchmaking.OnLobbyMemberLeave -= HandleMemberLeave;
        SteamFriends.OnGameLobbyJoinRequested -= HandleJoinRequest;
    }

    // ── 공개 API ──────────────────────────────────────────────────────────

    /// <summary>
    /// The Spell Brigade 스타일 빠른 매치:
    /// 빈 자리 있는 로비 검색 → 없으면 새 로비 생성
    /// </summary>
    public async Task QuickJoinAsync()
    {
        OnStatusChanged?.Invoke("로비 검색 중...");
        try
        {
            Lobby[] lobbies = await SteamMatchmaking.LobbyList
                .WithMaxResults(20)
                .WithKeyValue("game", GameTag)
                .WithSlotsAvailable(1)
                .RequestAsync();

            if (lobbies != null && lobbies.Length > 0)
            {
                int idx = UnityEngine.Random.Range(0, lobbies.Length);
                OnStatusChanged?.Invoke($"로비 발견 ({lobbies.Length}개) — 참가 중...");
                await lobbies[idx].Join();
            }
            else
            {
                OnStatusChanged?.Invoke("빈 로비 없음 — 새 로비 생성 중...");
                await CreateLobbyAsync();
            }
        }
        catch (Exception e)
        {
            Debug.LogError($"[LobbyManager] QuickJoin 실패: {e}");
            OnMatchFailed?.Invoke($"매치 실패: {e.Message}");
        }
    }

    /// <summary>호스트 전용: 모든 클라이언트를 GameScene으로 이동</summary>
    public void StartGame()
    {
        if (!IsHost) return;
        NetworkManager.Singleton.SceneManager.LoadScene("GameScene", LoadSceneMode.Single);
    }

    public void LeaveLobby()
    {
        CurrentLobby?.Leave();
        CurrentLobby = null;
        if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening)
            NetworkManager.Singleton.Shutdown();
    }

    // ── Private 헬퍼 ─────────────────────────────────────────────────────

    private async Task CreateLobbyAsync()
    {
        Lobby? lobby = await SteamMatchmaking.CreateLobbyAsync(maxPlayers);
        if (!lobby.HasValue) { OnMatchFailed?.Invoke("로비 생성 실패"); return; }

        CurrentLobby = lobby.Value;
        CurrentLobby.Value.SetPublic();
        CurrentLobby.Value.SetJoinable(true);
        CurrentLobby.Value.SetData("game", GameTag);
        CurrentLobby.Value.SetData("host", SteamClient.SteamId.Value.ToString());
    }

    // ── Steam 콜백 ────────────────────────────────────────────────────────

    private void HandleLobbyCreated(Result result, Lobby lobby)
    {
        if (result != Result.OK) { OnMatchFailed?.Invoke($"로비 생성 오류 ({result})"); return; }
        Debug.Log("[LobbyManager] 로비 생성 완료 → Host 시작");
        NetworkManager.Singleton.StartHost();
        OnHostStarted?.Invoke();
    }

    private void HandleLobbyEntered(Lobby lobby)
    {
        CurrentLobby = lobby;
        if (NetworkManager.Singleton.IsHost) return; // 호스트는 이미 시작됨

        // 클라이언트: transport에 호스트 SteamID 설정 후 접속
        if (!ulong.TryParse(lobby.GetData("host"), out ulong hostId))
        {
            OnMatchFailed?.Invoke("호스트 정보를 읽을 수 없습니다."); return;
        }

        var transport = NetworkManager.Singleton.GetComponent<FacepunchTransport>();
        transport.targetSteamId = hostId;

        Debug.Log($"[LobbyManager] Client 시작 → 호스트 ID: {hostId}");
        NetworkManager.Singleton.StartClient();
        OnMatchFound?.Invoke();
    }

    private void HandleMemberJoined(Lobby lobby, Friend friend) =>
        Debug.Log($"[LobbyManager] 참가: {friend.Name}");

    private void HandleMemberLeave(Lobby lobby, Friend friend) =>
        Debug.Log($"[LobbyManager] 퇴장: {friend.Name}");

    private async void HandleJoinRequest(Lobby lobby, SteamId id) =>
        await lobby.Join();
}
