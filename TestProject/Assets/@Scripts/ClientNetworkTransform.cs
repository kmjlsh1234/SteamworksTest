using Unity.Netcode.Components;
using UnityEngine;

/// <summary>
/// 클라이언트가 직접 위치 권한을 갖는 NetworkTransform.
/// Player 프리팹의 NetworkTransform 대신 이 컴포넌트를 사용합니다.
/// </summary>
[DisallowMultipleComponent]
public class ClientNetworkTransform : NetworkTransform
{
    protected override bool OnIsServerAuthoritative() => false;
}
