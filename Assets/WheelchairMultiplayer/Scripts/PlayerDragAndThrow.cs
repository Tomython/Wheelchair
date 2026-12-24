using Unity.Netcode;
using UnityEngine;

[RequireComponent(typeof(NetworkObject))]
public class PlayerDragAndThrow : NetworkBehaviour
{
    [Header("Interaction Settings")]
    [SerializeField] private float _interactRadius = 3f;
    [SerializeField] private float _holdDistance = 2f; // расстояние от камеры, где висит предмет
    [SerializeField] private LayerMask _draggableMask = ~0;

    [Header("Throw Settings")]
    [SerializeField] private float _throwMultiplier = 2f; // усиление броска от движения мыши

    private Camera _cam;
    private NetworkDraggable _currentDraggable;
    private Vector3 _lastHoldPosition; // для вычисления скорости броска

    private void Start()
    {
        _cam = GetComponentInChildren<Camera>() ?? Camera.main;
    }

    private void Update()
    {
        if (!IsOwner) return;

        if (Input.GetMouseButtonDown(0))
        {
            TryGrab();
        }

        if (_currentDraggable != null)
        {
            UpdateHoldPosition();

            if (Input.GetMouseButtonUp(0))
            {
                ReleaseAndThrow();
            }
        }
    }

    private void TryGrab()
    {
        // Ищем объект в радиусе (можно через Physics.OverlapSphere + луч, или просто луч с проверкой расстояния)
        Ray ray = _cam.ScreenPointToRay(Input.mousePosition);
        RaycastHit hit;
        if (Physics.Raycast(ray, out hit, _interactRadius, _draggableMask))
        {
            NetworkDraggable draggable = hit.collider.GetComponentInParent<NetworkDraggable>();
            if (draggable == null) return;

            // Запрашиваем сервер на захват
            RequestGrabServerRpc(draggable.NetworkObjectId);
        }
    }

    [ServerRpc]
    private void RequestGrabServerRpc(ulong targetObjectId, ServerRpcParams rpcParams = default)
    {
        if (NetworkManager.Singleton.SpawnManager.SpawnedObjects.TryGetValue(targetObjectId, out NetworkObject netObj))
        {
            if (Vector3.Distance(transform.position, netObj.transform.position) > _interactRadius)
                return; // объект слишком далеко

            // Передаём владение клиенту, чтобы он мог управлять целью
            netObj.ChangeOwnership(rpcParams.Receive.SenderClientId);

            var draggable = netObj.GetComponent<NetworkDraggable>();
            draggable?.Grab();

            // Сообщаем клиенту, какой объект захвачен (можно через ClientRpc или просто через ссылку, если владение получено)
            ConfirmGrabClientRpc(targetObjectId);
        }
    }

    [ClientRpc]
    private void ConfirmGrabClientRpc(ulong targetObjectId)
    {
        if (IsOwner)
        {
            if (NetworkManager.Singleton.SpawnManager.SpawnedObjects.TryGetValue(targetObjectId, out NetworkObject netObj))
            {
                _currentDraggable = netObj.GetComponent<NetworkDraggable>();
                _lastHoldPosition = _cam.transform.position + _cam.transform.forward * _holdDistance;
            }
        }
    }

    private void UpdateHoldPosition()
    {
        Vector3 targetPos = _cam.transform.position + _cam.transform.forward * _holdDistance;
        _currentDraggable.SetTargetPosition(targetPos);
        // Запоминаем для расчёта скорости броска (можно сохранять несколько последних позиций для сглаживания)
        _lastHoldPosition = targetPos;
    }

    private void ReleaseAndThrow()
    {
        // Вычисляем вектор броска на основе движения цели за последний кадр
        Vector3 currentHold = _cam.transform.position + _cam.transform.forward * _holdDistance;
        Vector3 throwVelocity = (currentHold - _lastHoldPosition) / Time.deltaTime * _throwMultiplier;

        // Просим сервер отпустить с этим импульсом
        ReleaseServerRpc(_currentDraggable.NetworkObjectId, throwVelocity);

        _currentDraggable = null;
    }

    [ServerRpc]
    private void ReleaseServerRpc(ulong objectId, Vector3 throwVelocity)
    {
        if (NetworkManager.Singleton.SpawnManager.SpawnedObjects.TryGetValue(objectId, out NetworkObject netObj))
        {
            var draggable = netObj.GetComponent<NetworkDraggable>();
            draggable?.Release(throwVelocity);

            // Возвращаем владение серверу (или оставляем ничьим — на ваш выбор)
            netObj.RemoveOwnership();
        }
    }
}