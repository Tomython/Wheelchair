using Unity.Netcode;
using UnityEngine;

[RequireComponent(typeof(PlayerFood))]
public class WheelchairStamina : NetworkBehaviour
{
    public float maxStamina = 100f;
    public float staminaConsumption = 5f; 
    public float staminaRegen = 15f;      

    public NetworkVariable<float> currentStamina = new NetworkVariable<float>(100f, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
    private PlayerFood foodSystem;

    void Awake()
    {
        foodSystem = GetComponent<PlayerFood>();
    }

    public override void OnNetworkSpawn()
    {
        currentStamina.OnValueChanged += OnStaminaValueChanged;
        if (IsOwner && UIManager.Instance != null) UIManager.Instance.UpdateStamina(currentStamina.Value, maxStamina);
    }

    public override void OnNetworkDespawn()
    {
        currentStamina.OnValueChanged -= OnStaminaValueChanged;
    }

    public bool HasStamina => currentStamina.Value > 5f;

    public void ProcessStaminaLogic(float effort, float deltaTime)
    {
        if (!IsServer) return;

        float targetStamina = currentStamina.Value;

        // Если игрок прикладывает усилия (крутит колеса)
        if (effort > 0.1f)
        {
            // Умножаем базовый расход на дебафф от голода и на силу нажатия кнопок
            float finalDrain = staminaConsumption * foodSystem.GetStaminaDrainMultiplier() * effort;
            targetStamina -= finalDrain * deltaTime;
        }
        else
        {
            targetStamina += staminaRegen * deltaTime;
        }

        currentStamina.Value = Mathf.Clamp(targetStamina, 0f, maxStamina);
    }

    private void OnStaminaValueChanged(float oldVal, float newVal)
    {
        if (IsOwner && UIManager.Instance != null) UIManager.Instance.UpdateStamina(newVal, maxStamina);
    }
}
