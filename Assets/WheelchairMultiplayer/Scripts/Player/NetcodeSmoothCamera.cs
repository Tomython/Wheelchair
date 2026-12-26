using Unity.Netcode;
using UnityEngine;

public class NetcodeSmoothCamera : NetworkBehaviour
{
    private Transform _cameraHolder; // Точка-гнездо, где камера должна быть
    private bool _isInitialized = false;

    [Header("Настройки плавности")]
    [Tooltip("Время сглаживания позиции. Оптимально: 0.05 - 0.1")]
    public float positionSmoothTime = 0.05f;
    [Tooltip("Скорость сглаживания вращения мыши.")]
    public float rotationSmoothSpeed = 20f;

    private Vector3 _currentVelocity = Vector3.zero;

    public override void OnNetworkSpawn()
    {
        // Если это ЧУЖОЙ игрок, нам его камера не нужна — удаляем её
        if (!IsLocalPlayer)
        {
            Destroy(gameObject);
            return;
        }

        // Если это НАШ игрок (Локальный):
        _cameraHolder = transform.parent; // Запоминаем гнездо
        transform.SetParent(null);         // ОЛЕЙ-ОП! Отвязываем камеру от сетевого префаба
        _isInitialized = true;
    }

    private void LateUpdate()
    {
        if (!_isInitialized || _cameraHolder == null) return;

        // 1. Позицию привязываем ЖЕСТКО. 
        // Благодаря Rigidbody Interpolate, эта позиция уже будет идеально гладкой!
        transform.position = _cameraHolder.position;

        // 2. Вращение привязываем ЖЕСТКО (или с очень высокой скоростью Slerp)
        // В шутерах от первого лица сглаживание поворота головы часто вызывает тошноту,
        // так как возникает инпут-лаг (задержка) между движением мыши и картинкой.
        transform.rotation = _cameraHolder.rotation;
    }

    // Если игрока удалят (убьют или он выйдет), удаляем и отвязанную камеру
    private void OnDestroy()
    {
        if (gameObject != null && !transform.parent) 
        {
            Destroy(gameObject);
        }
    }
}