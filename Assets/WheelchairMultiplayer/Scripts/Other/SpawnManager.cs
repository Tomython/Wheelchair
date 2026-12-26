using UnityEngine;
using Unity.Netcode;
using System.Collections;

public class SpawnManager : NetworkBehaviour
{
    [Header("Настройки спавна")]
    public GameObject playerPrefab;
    public Transform spawnPoint;
    public float spawnRadius = 1.5f;

    // Метод для начального спавна
    public override void OnNetworkSpawn()
    {
        if (IsServer)
        {
            foreach (var client in NetworkManager.Singleton.ConnectedClientsList)
                SpawnPlayerForClient(client.ClientId);

            NetworkManager.Singleton.OnClientConnectedCallback += OnClientConnected;
        }
    }

    public override void OnNetworkDespawn()
    {
        if (IsServer)
            NetworkManager.Singleton.OnClientConnectedCallback -= OnClientConnected;
    }

    private void OnClientConnected(ulong clientId)
    {
        if (clientId == NetworkManager.ServerClientId) return;
        SpawnPlayerForClient(clientId);
    }

    public void SpawnPlayerForClient(ulong clientId, Vector3? customPosition = null)
    {
        if (spawnPoint == null)
        {
            Debug.LogError("SpawnManager: spawnPoint не назначен!");
            return;
        }

        Vector3 spawnPos;
        Quaternion spawnRot = spawnPoint.rotation;

        if (customPosition.HasValue)
        {
            spawnPos = customPosition.Value;
        }
        else
        {
            Vector2 randomCircle = Random.insideUnitCircle * spawnRadius;
            spawnPos = spawnPoint.position + new Vector3(randomCircle.x, 0f, randomCircle.y);
        }

        GameObject player = Instantiate(playerPrefab, spawnPos, spawnRot);
        NetworkObject netObj = player.GetComponent<NetworkObject>();
        netObj.SpawnAsPlayerObject(clientId);
    }

    // ✅ НОВЫЙ МЕТОД – респавн существующего игрока через задержку
    public void RespawnPlayer(NetworkObject playerNetObj, Vector3 respawnPosition, Quaternion respawnRotation, float delay)
    {
        if (!IsServer) return;
        StartCoroutine(RespawnCoroutine(playerNetObj, respawnPosition, respawnRotation, delay));
    }

    private IEnumerator RespawnCoroutine(NetworkObject playerNetObj, Vector3 position, Quaternion rotation, float delay)
    {
        // Отключаем игрока (он неактивен)
        playerNetObj.gameObject.SetActive(false);

        yield return new WaitForSeconds(delay);

        // Перемещаем и включаем
        playerNetObj.transform.position = position;
        playerNetObj.transform.rotation = rotation;
        playerNetObj.gameObject.SetActive(true);

        // Сбрасываем здоровье (найдём компонент PlayerHealth)
        PlayerHealth health = playerNetObj.GetComponent<PlayerHealth>();
        if (health != null)
        {
            health.currentHealth.Value = health.maxHealth;
            health.isDead = false;
        }

        Debug.Log($"Игрок {playerNetObj.OwnerClientId} воскрес на {position}");
    }
}