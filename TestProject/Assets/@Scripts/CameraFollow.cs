using UnityEngine;

/// <summary>
/// 플레이어를 부드럽게 추적하는 쿼터뷰 카메라.
/// Main Camera에 부착합니다.
/// </summary>
public class CameraFollow : MonoBehaviour
{
    [Header("시점 설정")]
    [SerializeField] private float distance = 25f;   // 플레이어와의 거리
    [SerializeField] private float pitch = 50f;   // 위에서 내려보는 각도 (X축)
    [SerializeField] private float yaw = 0f;   // 수평 회전 각도 (Y축, 등각 느낌)
    [SerializeField] private float smoothSpeed = 8f;    // 따라가는 부드러움

    [Header("오프셋 (카메라 중심 조정)")]
    [SerializeField] private Vector3 lookAtOffset = new(0f, 10f, 0f);

    private Transform _target;
    private Vector3 _currentVelocity;

    private void Awake()
    {
        // pitch/yaw로 고정 회전 설정
        transform.rotation = Quaternion.Euler(pitch, yaw, 0f);
    }

    private void LateUpdate()
    {
        if (_target == null)
        {
            FindLocalPlayer();
            return;
        }

        // 카메라가 바라보는 반대 방향으로 distance만큼 떨어진 위치
        Vector3 desiredPos = _target.position + lookAtOffset
                           - transform.forward * distance;

        transform.position = Vector3.SmoothDamp(
            transform.position,
            desiredPos,
            ref _currentVelocity,
            1f / smoothSpeed
        );

        // 회전은 고정 — 플레이어가 돌아도 카메라는 안 돌아감
        transform.rotation = Quaternion.Euler(pitch, yaw, 0f);
    }

    private void FindLocalPlayer()
    {
        foreach (var player in FindObjectsByType<PlayerMovement>(FindObjectsSortMode.None))
        {
            if (player.IsOwner)
            {
                _target = player.transform;
                Debug.Log("[CameraFollow] 로컬 플레이어 타겟 설정 완료");
                return;
            }
        }
    }

    public void SetTarget(Transform t) => _target = t;
}
