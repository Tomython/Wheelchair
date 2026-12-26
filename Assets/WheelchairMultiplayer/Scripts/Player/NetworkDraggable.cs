using Unity.Netcode;
using UnityEngine;

[RequireComponent(typeof(Rigidbody), typeof(NetworkObject))]
public class NetworkDraggable : NetworkBehaviour
{
    [Header("Drag Settings")]
    [SerializeField] private float _dragForce = 800f;
    [SerializeField] private float _dragDamping = 10f;
    [SerializeField] private float _maxDragSpeed = 12f;

    private NetworkVariable<bool> _isGrabbed = new(false);
    private NetworkVariable<Vector3> _targetPosition = new(
        Vector3.zero,
        writePerm: NetworkVariableWritePermission.Owner   // ← ЭТО РАЗРЕШАЕТ ЗАПИСЬ ВЛАДЕЛЬЦУ
    );

    private Rigidbody _rb;

    private void Awake()
    {
        _rb = GetComponent<Rigidbody>();
    }

    public override void OnNetworkSpawn()
    {
        if (!IsServer) return;

        _isGrabbed.OnValueChanged += OnGrabbedStateChanged;
    }

    private void OnGrabbedStateChanged(bool old, bool grabbed)
    {
        if (grabbed)
        {
            _rb.useGravity = false;
            _rb.linearDamping = _dragDamping;
        }
        else
        {
            _rb.useGravity = true;
            _rb.linearDamping = 1f; // или восстанавливать исходное значение
        }
    }

    private void FixedUpdate()
    {
        if (!IsServer) return;
        if (!_isGrabbed.Value) return;

        Vector3 toTarget = _targetPosition.Value - _rb.position;
        Vector3 force = toTarget * _dragForce;

        // Ограничиваем максимальную скорость, чтобы не улетало бесконечно
        _rb.AddForce(force, ForceMode.Force);
        if (_rb.linearVelocity.magnitude > _maxDragSpeed)
            _rb.linearVelocity = _rb.linearVelocity.normalized * _maxDragSpeed;
    }

    // Вызывается клиентом (после получения владения)
    public void SetTargetPosition(Vector3 pos)
    {
        if (IsOwner)
            _targetPosition.Value = pos;
    }

    public void Grab()
    {
        if (IsServer)
        {
            _isGrabbed.Value = true;
        }
    }

    public void Release(Vector3 throwVelocity)
    {
        if (!IsServer) return;

        _isGrabbed.Value = false;

        if (throwVelocity.sqrMagnitude > 0.01f)
            _rb.AddForce(throwVelocity, ForceMode.Impulse);
    }
}