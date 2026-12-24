using UnityEngine;
using Unity.Netcode;

[RequireComponent(typeof(PlayerFood))]
[RequireComponent(typeof(PlayerData))]
public class PlayerHealth : NetworkBehaviour
{
    public float maxHealth = 100f;
    public float regenRate = 2f;
    public float strongHitThreshold = 20f;
    public float respawnDelay = 3f;

    public bool isDead = false;  // теперь public, чтобы SpawnManager мог сбросить
    private PlayerFood foodSystem;
    private PlayerData playerData;
    private SpawnManager spawnManager;

    public NetworkVariable<float> currentHealth = new NetworkVariable<float>(
        100f,
        NetworkVariableReadPermission.Everyone,
        NetworkVariableWritePermission.Server
    );

    void Awake()
    {
        foodSystem = GetComponent<PlayerFood>();
        playerData = GetComponent<PlayerData>();
    }

    public override void OnNetworkSpawn()
    {
        currentHealth.OnValueChanged += OnHealthChanged;
        if (IsOwner && UIManager.Instance != null)
            UIManager.Instance.UpdateHealth(currentHealth.Value, maxHealth);

        if (IsServer)
        {
            spawnManager = FindObjectOfType<SpawnManager>();
            if (spawnManager == null)
                Debug.LogError("SpawnManager не найден на сцене!");
        }
    }

    public override void OnNetworkDespawn()
    {
        currentHealth.OnValueChanged -= OnHealthChanged;
    }

    void FixedUpdate()
    {
        if (!IsServer) return;

        if (foodSystem.IsWellFed && currentHealth.Value < maxHealth && currentHealth.Value > 0)
        {
            currentHealth.Value = Mathf.Min(maxHealth, currentHealth.Value + regenRate * Time.fixedDeltaTime);
        }
    }

    public void TakeDamage(float damageAmount)
    {
        if (!IsServer) return;

        currentHealth.Value = Mathf.Max(0f, currentHealth.Value - damageAmount);

        if (damageAmount >= strongHitThreshold)
        {
            Debug.Log("Получен сильный удар!");
        }

        if (currentHealth.Value <= 0)
        {
            Die();
        }
    }

    public void OnTriggerEnter(Collider col){
        if(col.tag == "Water"){
            Die();
        }
    }

    private void Die()
    {
        if (isDead) return;
        isDead = true;

        Debug.Log("Игрок погиб");
        if (IsServer && spawnManager != null)
        {
            // Получаем позицию респавна
            Vector3 respawnPos = playerData.LastCheckpoint.Value;
            if (respawnPos == Vector3.zero && spawnManager.spawnPoint != null)
            {
                respawnPos = spawnManager.spawnPoint.position;
            }

            Quaternion respawnRot = spawnManager.spawnPoint != null ? spawnManager.spawnPoint.rotation : Quaternion.identity;

            // Вызываем респавн через SpawnManager
            spawnManager.RespawnPlayer(GetComponent<NetworkObject>(), respawnPos, respawnRot, respawnDelay);
        }
    }

    private void OnHealthChanged(float oldVal, float newVal)
    {
        if (IsOwner && UIManager.Instance != null)
            UIManager.Instance.UpdateHealth(newVal, maxHealth);
    }
}