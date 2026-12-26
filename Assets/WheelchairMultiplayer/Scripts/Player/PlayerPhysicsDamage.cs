using Unity.Netcode;
using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(PlayerHealth))] // Ссылка на отдельный рабочий скрипт здоровья
public class PlayerPhysicsDamage : NetworkBehaviour
{
    [Header("Урон от врезания (Статичные стены)")]
    [Tooltip("Минимальная скорость (м/с) для получения урона. Начните с 3.0f.")]
    public float crashThreshold = 3.0f;        
    public float crashDamageMultiplier = 5.0f; 

    [Header("Урон от падения (Высота)")]
    [Tooltip("Скорость падения вниз (Y), при превышении которой будет урон. Например, -5.0f.")]
    public float fallThreshold = -5.0f;       
    public float fallDamageMultiplier = 6.0f;  

    private Rigidbody rb;
    private PlayerHealth healthSystem;
    private float lastVerticalVelocity;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        healthSystem = GetComponent<PlayerHealth>();
    }

    void FixedUpdate()
    {
        if (!IsServer) return;

        // Фиксируем скорость падения в каждом физическом кадре
        // Для Unity 2023+ используем linearVelocity. В старых версиях Unity замените на rb.velocity.y
        lastVerticalVelocity = rb.linearVelocity.y; 
    }

    // 1. Фиксация ударов о статичные стены
    private void OnCollisionEnter(Collision collision)
    {
        if (!IsServer) return;

        float relativeSpeed = collision.relativeVelocity.magnitude;

        if (relativeSpeed > crashThreshold)
        {
            // Берем нормаль из первой точки контакта в массиве
            Vector3 collisionNormal = collision.contacts[0].normal;
            float crashSpeed = Vector3.Dot(collision.relativeVelocity, collisionNormal);
            crashSpeed = Mathf.Abs(crashSpeed);

            if (crashSpeed > crashThreshold)
            {
                float damage = (crashSpeed - crashThreshold) * crashDamageMultiplier;
                
                // Наносим урон в отдельный скрипт здоровья
                healthSystem.TakeDamage(damage);
                
                Debug.Log($"[УДАР СЕРВЕР] Врезался в статичную стену! Скорость: {crashSpeed:F1} м/с. Урон: {damage:F1}");
            }
        }
    }


    // 2. Фиксация жесткого приземления
    private void OnCollisionStay(Collision collision)
    {
        if (!IsServer) return;

        if (lastVerticalVelocity < fallThreshold)
        {
            float excessVelocity = Mathf.Abs(lastVerticalVelocity) - Mathf.Abs(fallThreshold);
            float damage = excessVelocity * fallDamageMultiplier;
            
            healthSystem.TakeDamage(damage);
            
            Debug.Log($"[ПАДЕНИЕ СЕРВЕР] Жесткое приземление! Скорость Y: {lastVerticalVelocity:F1} м/с. Урон: {damage:F1}");
            
            lastVerticalVelocity = 0;
        }
    }
}