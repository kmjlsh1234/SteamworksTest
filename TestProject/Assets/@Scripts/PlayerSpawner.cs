using Unity.Netcode;
using UnityEngine;

/// <summary>
/// GameScene의 빈 GameObject에 부착.
/// 호스트/클라이언트 모두 연결 완료 시 플레이어를 0,0,0에 스폰합니다.
/// </summary>
public class PlayerSpawner : MonoBehaviour
{
    [SerializeField] private GameObject playerPrefab; // Player 프리팹 연결

    private void Start()
    {
        // 이미 NetworkManager가 실행 중일 때(씬 전환 후 진입)에도 작동하도록
        if (NetworkManager.Singleton == null) return;

        if (NetworkManager.Singleton.IsHost)
        {
            // 호스트 자신 스폰
            SpawnPlayer(NetworkManager.Singleton.LocalClientId);

            // 이미 연결된 다른 클라이언트 스폰
            foreach (var clientId in NetworkManager.Singleton.ConnectedClientsIds)
            {
                if (clientId != NetworkManager.Singleton.LocalClientId)
                    SpawnPlayer(clientId);
            }

            // 이후 새로 연결되는 클라이언트 스폰
            NetworkManager.Singleton.OnClientConnectedCallback += SpawnPlayer;
        }
    }

    private void OnDestroy()
    {
        if (NetworkManager.Singleton != null)
            NetworkManager.Singleton.OnClientConnectedCallback -= SpawnPlayer;
    }

    private void SpawnPlayer(ulong clientId)
    {
        GameObject player = Instantiate(playerPrefab, Vector3.zero, Quaternion.identity);
        player.GetComponent<NetworkObject>().SpawnAsPlayerObject(clientId, true);
        Debug.Log($"[PlayerSpawner] 플레이어 스폰 완료 — clientId: {clientId}");
    }
}
