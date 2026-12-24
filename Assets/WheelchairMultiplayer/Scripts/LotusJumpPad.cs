using Unity.Netcode;
using UnityEngine;

public class LotusJumpPad : NetworkBehaviour
{
    [Header("Jump Settings")]
    [SerializeField] private float jumpForce = 1500f;
    [SerializeField] private float upwardBias = 1.5f;
    [SerializeField] private float cooldownTime = 0.5f;

    private float _lastTriggerTime;

    private void OnTriggerEnter(Collider other)
    {
        if (!IsServer) return;
        if (Time.time < _lastTriggerTime + cooldownTime) return;

        if (!TryGetCarRigidbody(other, out Rigidbody carRb, out NetworkObject carNetObj)) return;

        // ---- НОВЫЙ РАСЧЁТ НАПРАВЛЕНИЯ ----
        float yaw = transform.eulerAngles.y * Mathf.Deg2Rad;
        Vector3 horizontalDir = new Vector3(Mathf.Sin(yaw), 0, Mathf.Cos(yaw));
        Vector3 direction = (horizontalDir + Vector3.up * upwardBias).normalized;
        // ---------------------------------

        carRb.AddForce(direction * jumpForce, ForceMode.Impulse);

        _lastTriggerTime = Time.time;
        OnCarJumpedClientRpc(carNetObj.NetworkObjectId);
    }

    private bool TryGetCarRigidbody(Collider other, out Rigidbody rb, out NetworkObject netObj)
    {
        rb = null;
        netObj = null;

        rb = other.attachedRigidbody;
        if (rb == null) return false;

        netObj = rb.GetComponent<NetworkObject>();
        if (netObj == null)
            netObj = rb.GetComponentInParent<NetworkObject>();
        if (netObj == null) return false;

        if (netObj.GetComponentInChildren<WheelCollider>() == null)
            return false;

        return true;
    }

    [ClientRpc]
    private void OnCarJumpedClientRpc(ulong carNetworkId)
    {
        Debug.Log($"Машина {carNetworkId} подпрыгнула!");
        // Тут визуал
    }
}