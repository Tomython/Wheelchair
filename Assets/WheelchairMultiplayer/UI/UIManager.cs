using UnityEngine;
using UnityEngine.UI;

public class UIManager : MonoBehaviour
{
    public static UIManager Instance { get; private set; }

    [Header("Слайдеры игрока")]
    public Slider healthSlider;
    public Slider staminaSlider;
    public Slider foodSlider;

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
        }
    }

    // Универсальные методы обновления для удобства
    public void UpdateHealth(float current, float max) { if(healthSlider) { healthSlider.maxValue = max; healthSlider.value = current; } }
    public void UpdateStamina(float current, float max) { if(staminaSlider) { staminaSlider.maxValue = max; staminaSlider.value = current; } }
    public void UpdateFood(float current, float max) { if(foodSlider) { foodSlider.maxValue = max; foodSlider.value = current; } }
}