using Unity.Netcode;
using UnityEngine;

/// <summary>
/// 방향키 입력으로 플레이어를 이동시킵니다.
/// NetworkBehaviour를 상속하므로 반드시 NetworkObject가 있어야 합니다.
/// </summary>
[RequireComponent(typeof(NetworkObject))]
public class PlayerMovement : NetworkBehaviour
{
    [Header("Movement")]
    [SerializeField] private float moveSpeed = 5f;

    // 동기화가 필요한 위치/회전은 NetworkTransform이 처리하므로
    // 여기서는 오직 "내 오브젝트만" 입력을 받으면 됩니다.

    private void Update()
    {
        // IsOwner : 이 클라이언트가 해당 NetworkObject의 소유자일 때만 true
        if (!IsOwner) return;

        float h = Input.GetAxisRaw("Horizontal"); // ←→
        float v = Input.GetAxisRaw("Vertical");   // ↑↓

        Vector3 dir = new Vector3(h, 0f, v).normalized;
        transform.position += dir * moveSpeed * Time.deltaTime;
    }
}
