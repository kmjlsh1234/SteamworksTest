using System;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// GameScene 전반을 관리합니다.
/// GameScene의 빈 GameObject에 부착합니다.
///
/// NetworkManager.Singleton.SceneManager를 통해 씬 전환이 이루어지므로
/// NetworkManager는 이전 씬에서 DontDestroyOnLoad로 유지되어야 합니다.
/// (NetworkManager 오브젝트 Inspector → DontDestroyOnLoad 체크)
/// </summary>
public class GameManager : MonoBehaviour  // NetworkBehaviour → MonoBehaviour
{
    public static GameManager Instance { get; private set; }
    [SerializeField] private Button leaveButton;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        leaveButton?.onClick.AddListener(LeaveGame);
    }

    private void OnDestroy()
    {
        // 씬 언로드 시 싱글톤 정리
        if (Instance == this)
            Instance = null;

        // 클라이언트 연결 끊김 콜백 해제
        if (NetworkManager.Singleton != null)
            NetworkManager.Singleton.OnClientDisconnectCallback -= OnClientDisconnect;
    }

    private void Start()
    {
        if (NetworkManager.Singleton != null)
            NetworkManager.Singleton.OnClientDisconnectCallback += OnClientDisconnect;
    }

    private void OnClientDisconnect(ulong clientId)
    {
        // 호스트가 나가면 전원 로비로 복귀
        if (clientId == NetworkManager.ServerClientId)
        {
            Debug.Log("[GameManager] 호스트 연결 종료 → 로비로 이동");
            LeaveGame();
        }
    }

    public void LeaveGame()
    {
        LobbyManager.Instance?.LeaveLobby();

        if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening)
            NetworkManager.Singleton.Shutdown();

        SceneManager.LoadScene("LobbyScene");
    }
}
