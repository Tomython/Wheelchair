using Unity.Netcode;
using UnityEngine;

public class MineSpawner : NetworkBehaviour
{
    [SerializeField] private GameObject _minePrefab; // перетащи префаб мины

    public override void OnNetworkSpawn()
    {
        // Спавним мину только на сервере
        if (!IsServer) return;

        GameObject mine = Instantiate(_minePrefab, transform.position, transform.rotation);
        mine.GetComponent<NetworkObject>().Spawn();
    }
}