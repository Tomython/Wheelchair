using Unity.Netcode;
using UnityEngine;

public class PlayerData : NetworkBehaviour
{
    // Сетевая переменная – последний чекпоинт (доступна всем, пишет только сервер)
    public NetworkVariable<Vector3> LastCheckpoint = new NetworkVariable<Vector3>(
        Vector3.zero,
        NetworkVariableReadPermission.Everyone,
        NetworkVariableWritePermission.Server
    );
}