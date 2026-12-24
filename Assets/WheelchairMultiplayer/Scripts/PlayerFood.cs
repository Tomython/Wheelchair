using Unity.Netcode;
using UnityEngine;

public class PlayerFood : NetworkBehaviour
{
    public float maxFood = 100f;
    public float hungerRate = 1f; // Трата еды в секунду

    public NetworkVariable<float> currentFood = new NetworkVariable<float>(100f, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

    public override void OnNetworkSpawn()
    {
        currentFood.OnValueChanged += OnFoodChanged;
        if (IsOwner && UIManager.Instance != null) UIManager.Instance.UpdateFood(currentFood.Value, maxFood);
    }

    public override void OnNetworkDespawn()
    {
        currentFood.OnValueChanged -= OnFoodChanged;
    }

    void FixedUpdate()
    {
        if (!IsServer) return;

        // Пассивный голод со временем
        if (currentFood.Value > 0)
        {
            currentFood.Value = Mathf.Max(0f, currentFood.Value - hungerRate * Time.fixedDeltaTime);
        }
    }

    // Проверка сытости для здоровья (больше 50%)
    public bool IsWellFed => currentFood.Value > (maxFood * 0.5f);

    // Множитель усталости для стамины (чем меньше еды, тем выше множитель траты)
    public float GetStaminaDrainMultiplier()
    {
        if (currentFood.Value <= 0) return 3.0f;       // При нулевом голоде тратится в 3 раза быстрее
        if (currentFood.Value < 30f) return 2.0f;     // Меньше 30% — в 2 раза быстрее
        return 1.0f;                                  // Нормально
    }

    private void OnFoodChanged(float oldVal, float newVal)
    {
        if (IsOwner && UIManager.Instance != null) UIManager.Instance.UpdateFood(newVal, maxFood);
    }
}
