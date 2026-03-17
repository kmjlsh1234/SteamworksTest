using Steamworks;
using TMPro;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// LobbyScene UI 컨트롤러.
/// LobbyScene Canvas에 부착합니다.
///
/// Inspector 연결 항목
/// ─ joinPanel      : 매치 전 패널 (quickJoinButton, statusText)
/// ─ waitingPanel   : 매치 후 패널 (playerCountText, startGameButton, waitingText)
/// ─ leaveButton    : 나가기 버튼 (대기 중에만 활성)
/// </summary>
public class LobbyUI : MonoBehaviour
{
    [Header("참가 전 UI")]
    [SerializeField] private GameObject joinPanel;
    [SerializeField] private Button quickJoinButton;
    [SerializeField] private TMP_Text statusText;

    [Header("대기실 UI")]
    [SerializeField] private GameObject waitingPanel;
    [SerializeField] private TMP_Text playerCountText;
    [SerializeField] private Button startGameButton; // 호스트만 노출
    [SerializeField] private TMP_Text waitingText;     // 클라이언트용 안내 문구

    [Header("공통")]
    [SerializeField] private TMP_Text playerNameText;
    [SerializeField] private Button leaveButton;

    private LobbyManager _lobby;

    private void Start()
    {
        _lobby = LobbyManager.Instance;
        playerNameText.text = SteamClient.Name;

        ShowJoinPanel();

        quickJoinButton.onClick.AddListener(OnQuickJoinClicked);
        startGameButton.onClick.AddListener(() => _lobby.StartGame());
        leaveButton.onClick.AddListener(OnLeaveClicked);

        _lobby.OnStatusChanged += s => statusText.text = s;
        _lobby.OnHostStarted += OnHostReady;
        _lobby.OnMatchFound += OnJoinedAsClient;
        _lobby.OnMatchFailed += OnFailed;

        NetworkManager.Singleton.OnClientConnectedCallback += _ => RefreshPlayerCount();
        NetworkManager.Singleton.OnClientDisconnectCallback += _ => RefreshPlayerCount();
    }

    private void OnDestroy()
    {
        if (_lobby == null) return;
        _lobby.OnStatusChanged -= s => statusText.text = s;
        _lobby.OnHostStarted -= OnHostReady;
        _lobby.OnMatchFound -= OnJoinedAsClient;
        _lobby.OnMatchFailed -= OnFailed;
    }

    // ── 버튼 핸들러 ──────────────────────────────────────────────────────

    private async void OnQuickJoinClicked()
    {
        quickJoinButton.interactable = false;
        await _lobby.QuickJoinAsync();
    }

    private void OnLeaveClicked()
    {
        _lobby.LeaveLobby();
        SceneManager.LoadScene("LobbyScene"); // 씬 재로드로 UI 초기화
    }

    // ── 이벤트 핸들러 ────────────────────────────────────────────────────

    private void OnHostReady()
    {
        ShowWaitingPanel(isHost: true);
        RefreshPlayerCount();
    }

    private void OnJoinedAsClient()
    {
        ShowWaitingPanel(isHost: false);
        RefreshPlayerCount();
    }

    private void OnFailed(string error)
    {
        statusText.text = $"오류: {error}";
        quickJoinButton.interactable = true;
    }

    // ── UI 헬퍼 ───────────────────────────────────────────────────────────

    private void ShowJoinPanel()
    {
        joinPanel.SetActive(true);
        waitingPanel.SetActive(false);
        leaveButton.gameObject.SetActive(false);
    }

    private void ShowWaitingPanel(bool isHost)
    {
        joinPanel.SetActive(false);
        waitingPanel.SetActive(true);
        leaveButton.gameObject.SetActive(true);
        startGameButton.gameObject.SetActive(isHost);
        waitingText.gameObject.SetActive(!isHost);
        waitingText.text = "호스트가 게임을 시작할 때까지 기다려주세요...";
    }

    private void RefreshPlayerCount()
    {
        if (_lobby.CurrentLobby == null) return;
        int cur = _lobby.CurrentLobby.Value.MemberCount;
        int max = _lobby.CurrentLobby.Value.MaxMembers;
        playerCountText.text = $"플레이어: {cur} / {max}";
    }
}
