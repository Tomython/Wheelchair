using Unity.Netcode;
using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(WheelchairStamina))]
public class WheelchairController : NetworkBehaviour
{
    [Header("Колеса")]
    public WheelCollider wheelLeft;
    public WheelCollider wheelRight;
    public WheelCollider[] wheels; // Для скрипта поверхностей
    public Transform visualLeft;
    public Transform visualRight;

    [Header("Настройки движения")]
    public float motorTorque = 150f;   
    public float brakeTorque = 300f;  
    public float turnSensitivity = 0.8f; 
    public Vector3 centerOfMassOffset = new Vector3(0, -0.5f, 0);

    private Rigidbody rb;
    private PickupSystem pickup;
    private WheelchairStamina staminaSystem;

    [HideInInspector] public float currentMotorTorque;
    [HideInInspector] public float currentBrakeTorque;

    [Header("Импульсное управление")]
    public float impulseStep = 0.3f;          // Сила одного «щелчка» (доля от maxTorque)
    public float dampingFactor = 2.0f;        // Скорость затухания импульса (чем больше, тем быстрее останавливается)
    public float impulseThreshold = 0.05f;    // Минимальный импульс, при котором колёса ещё крутятся

    private float currentImpulse = 0f;        // Текущий накопленный импульс (-1..1)

    void Awake()
    {
        staminaSystem = GetComponent<WheelchairStamina>();
        currentMotorTorque = motorTorque;
        currentBrakeTorque = brakeTorque;
    }

    public override void OnNetworkSpawn()
    {
        rb = GetComponent<Rigidbody>();
        rb.centerOfMass += centerOfMassOffset;
        pickup = GetComponent<PickupSystem>();

        if (!IsServer)
        {
            rb.isKinematic = true; 
        }
    }

    void FixedUpdate()
    {
        if (!IsOwner) return;

        if (pickup != null && pickup.IsCarrying())
        {
            StopMovement();
            return;
        }

        // Получаем текущий импульс как желаемое движение
        float move = currentImpulse;

        // Поворот – по клавишам (без изменений)
        float turn = 0f;
        if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) turn = 1f;
        else if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) turn = -1f;
        if (Input.GetKey(KeyCode.Space)) StopMovement();

        bool isMoving = Mathf.Abs(move) > 0.1f || Mathf.Abs(turn) > 0.1f;

        // Проверка стамины
        if (!staminaSystem.HasStamina && isMoving)
        {
            StopMovement();
            SyncStaminaServerRpc(move, turn, Time.fixedDeltaTime);
            return;
        }

        // Расчёт сил
        float leftForce = (move + turn * turnSensitivity) * currentMotorTorque;
        float rightForce = (move - turn * turnSensitivity) * currentMotorTorque;

        ApplyTorque(wheelLeft, leftForce);
        ApplyTorque(wheelRight, rightForce);

        // ---- ЗАТУХАНИЕ ИМПУЛЬСА ----
        if (Mathf.Abs(currentImpulse) > impulseThreshold)
        {
            // Уменьшаем импульс с течением времени
            currentImpulse *= (1f - dampingFactor * Time.fixedDeltaTime);
            if (Mathf.Abs(currentImpulse) < impulseThreshold)
                currentImpulse = 0f;
        }
        else
        {
            currentImpulse = 0f;
        }

        // Отправляем на сервер запрос на изменение стамины
        SyncStaminaServerRpc(move, turn, Time.fixedDeltaTime);

        UpdateVisuals(wheelLeft, visualLeft);
        UpdateVisuals(wheelRight, visualRight);
    }

    [ServerRpc]
    void SyncStaminaServerRpc(float move, float turn, float deltaTime)
    {
        float effort = Mathf.Max(Mathf.Abs(move), Mathf.Abs(turn));
        staminaSystem.ProcessStaminaLogic(effort, deltaTime);
    }

    void Update()
    {
        if (!IsOwner) 
        {
            // Визуализация для не-владельца (как было)
            UpdateVisuals(wheelLeft, visualLeft);
            UpdateVisuals(wheelRight, visualRight);
            return;
        }

        // Прокрутка мыши → добавляем импульс
        float scroll = Input.GetAxis("Mouse ScrollWheel");
        if (Mathf.Abs(scroll) > 0.01f)
        {
            // scroll > 0 → вперёд, scroll < 0 → назад
            currentImpulse = Mathf.Clamp(currentImpulse + scroll * impulseStep, -1f, 1f);
        }
    }

    public void StopMovement()
    {
        currentImpulse = 0f;   // сброс
        wheelLeft.motorTorque = 0;
        wheelRight.motorTorque = 0;
        wheelLeft.brakeTorque = currentBrakeTorque;
        wheelRight.brakeTorque = currentBrakeTorque;
    }

    void ApplyTorque(WheelCollider wheel, float force)
    {
        if (Mathf.Abs(force) < 0.01f)
        {
            wheel.motorTorque = 0;
            wheel.brakeTorque = currentBrakeTorque;
        }
        else
        {
            wheel.brakeTorque = 0;
            wheel.motorTorque = force;
        }
    }

    void UpdateVisuals(WheelCollider collider, Transform visual)
    {
        if (visual == null) return;
        Vector3 pos; Quaternion rot;
        collider.GetWorldPose(out pos, out rot);
        visual.position = pos; visual.rotation = rot;
    }
}