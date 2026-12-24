using Unity.Netcode;
using UnityEngine;

public class CheckpointTrigger : NetworkBehaviour
{
    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;
        Debug.Log($"Checkpoint triggered by {other.name} at {transform.position}");

        ulong playerId = other.GetComponent<NetworkObject>().OwnerClientId;
        Vector3 checkpointPos = transform.position;

        if (IsServer)
        {
            UpdateCheckpointForPlayer(playerId, checkpointPos);
        }
        else
        {
            UpdateCheckpointForPlayerServerRpc(playerId, checkpointPos);
        }
    }

    [ServerRpc(RequireOwnership = false)]
    private void UpdateCheckpointForPlayerServerRpc(ulong playerId, Vector3 checkpointPos)
    {
        UpdateCheckpointForPlayer(playerId, checkpointPos);
    }

    private void UpdateCheckpointForPlayer(ulong playerId, Vector3 checkpointPos)
    {
        GameObject playerObj = NetworkManager.Singleton.ConnectedClients[playerId].PlayerObject.gameObject;
        PlayerData data = playerObj.GetComponent<PlayerData>();
        if (data != null)
        {
            data.LastCheckpoint.Value = checkpointPos;
        }
    }
}