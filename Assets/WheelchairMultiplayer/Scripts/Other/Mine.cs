using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

[RequireComponent(typeof(NetworkObject), typeof(Collider))]
public class NetworkMine : NetworkBehaviour
{
    [Header("Explosion Settings")]
    [SerializeField] private float _explosionRadius = 5f;
    [SerializeField] private float _explosionForce = 700f;
    [SerializeField] private float _upwardModifier = 0.5f;
    [SerializeField] private float _damage = 50f;
    [SerializeField] private float _delay = 0.2f;

    [Header("Effects")]
    [SerializeField] private GameObject _explosionEffectPrefab;

    [Header("Sync Settings")]
    [SerializeField] private float _syncDelay = 0.15f; // задержка перед синхронизацией позиций

    private bool _exploded;
    private Collider _triggerCollider;

    private void Awake()
    {
        _triggerCollider = GetComponent<Collider>();
        _triggerCollider.isTrigger = true;
    }

    public override void OnNetworkSpawn()
    {
        if (!IsServer) return;
        _exploded = false;
        _triggerCollider.enabled = true;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!IsServer || _exploded) return;

        if (other.CompareTag("Player") || other.CompareTag("Enemy"))
        {
            _exploded = true;
            _triggerCollider.enabled = false;

            if (_delay <= 0)
                Explode();
            else
                StartCoroutine(ExplodeAfterDelay(_delay));
        }
    }

    private System.Collections.IEnumerator ExplodeAfterDelay(float delay)
    {
        yield return new WaitForSeconds(delay);
        Explode();
    }

    private void Explode()
    {
        // --- 1. Физика и урон (только на сервере) ---
        Collider[] hits = Physics.OverlapSphere(transform.position, _explosionRadius);
        List<NetworkObject> affectedObjects = new List<NetworkObject>();

        foreach (Collider hit in hits)
        {
            if (hit.gameObject == gameObject) continue;

            // Урон
            if (hit.TryGetComponent<IDamageable>(out var damageable))
                damageable.TakeDamage(_damage);

            // Физика
            if (hit.attachedRigidbody != null)
            {
                hit.attachedRigidbody.AddExplosionForce(
                    _explosionForce, transform.position, _explosionRadius,
                    _upwardModifier, ForceMode.Impulse);

                // Сохраняем NetworkObject для синхронизации
                var netObj = hit.attachedRigidbody.GetComponent<NetworkObject>();
                if (netObj != null && netObj.IsSpawned)
                    affectedObjects.Add(netObj);
            }
        }

        // --- 2. Визуальный эффект на всех клиентах ---
        PlayExplosionEffectClientRpc(transform.position);

        // --- 3. Принудительная синхронизация позиций через задержку ---
        if (affectedObjects.Count > 0)
            StartCoroutine(SyncPositionsAfterDelay(affectedObjects.ToArray(), _syncDelay));

        // --- 4. Удаление мины ---
        GetComponent<NetworkObject>().Despawn();
    }

    private System.Collections.IEnumerator SyncPositionsAfterDelay(NetworkObject[] objects, float delay)
    {
        yield return new WaitForSeconds(delay);

        // Собираем данные на сервере
        ulong[] netIds = new ulong[objects.Length];
        Vector3[] positions = new Vector3[objects.Length];
        for (int i = 0; i < objects.Length; i++)
        {
            if (objects[i] != null && objects[i].IsSpawned)
            {
                netIds[i] = objects[i].NetworkObjectId;
                positions[i] = objects[i].transform.position;
            }
            else
            {
                netIds[i] = ulong.MaxValue; // маркер "недействительный"
            }
        }

        SyncPositionsClientRpc(netIds, positions);
    }

    [ClientRpc]
    private void SyncPositionsClientRpc(ulong[] netIds, Vector3[] positions)
    {
        for (int i = 0; i < netIds.Length; i++)
        {
            if (netIds[i] == ulong.MaxValue) continue;

            if (NetworkManager.Singleton.SpawnManager.SpawnedObjects.TryGetValue(netIds[i], out NetworkObject netObj))
            {
                if (netObj != null)
                    netObj.transform.position = positions[i];
            }
        }
    }

    [ClientRpc]
    private void PlayExplosionEffectClientRpc(Vector3 position)
    {
        if (_explosionEffectPrefab != null)
        {
            var effect = Instantiate(_explosionEffectPrefab, position, Quaternion.identity);
            var ps = effect.GetComponent<ParticleSystem>();
            if (ps != null)
            {
                ps.Play();
                Destroy(effect, ps.main.duration);
            }
            else
            {
                Destroy(effect, 3f);
            }
        }
    }

    #if UNITY_EDITOR
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, _explosionRadius);
    }
    #endif
}

// Интерфейс для получения урона
public interface IDamageable
{
    void TakeDamage(float amount);
}