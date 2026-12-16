// PickupInteractable.cs

using Mirror;
using UnityEngine;

[RequireComponent(typeof(Rigidbody), typeof(NetworkTransformReliable))]
public class PickupInteractable : InteractableObject
{
    [SerializeField] private float followSpeed = 20f;

    private Rigidbody _rb;
    private int _originalLayer;

    [SyncVar]
    private bool _isHeld;

    [SyncVar]
    private uint _holderNetId;

    [SyncVar(hook = nameof(OnUseGravityChanged))]
    private bool _useGravity = true;

    [SyncVar(hook = nameof(OnFreezeRotationChanged))]
    private bool _freezeRotation = false;

    private Vector3 _targetPosition;

    public bool IsHeld => _isHeld;
    public uint HolderNetId => _holderNetId;

    public override void Awake()
    {
        base.Awake();

        _rb = GetComponent<Rigidbody>();

        _rb.useGravity = true;
        _rb.isKinematic = false;
        _rb.interpolation = RigidbodyInterpolation.Interpolate;
        _rb.collisionDetectionMode = CollisionDetectionMode.Continuous;

        _originalLayer = gameObject.layer;
    }

    public override void OnStartClient()
    {
        if (!isServer) _rb.isKinematic = true;
    }
    private void FixedUpdate()
    {
        if (!isServer)
            return;

        if (!_isHeld)
            return;

        Vector3 nextPosition = Vector3.Lerp(
            _rb.position,
            _targetPosition,
            followSpeed * Time.fixedDeltaTime
        );

        _rb.MovePosition(nextPosition);
    }

    private void OnUseGravityChanged(bool oldValue, bool newValue)
    {
        if (_rb != null)
            _rb.useGravity = newValue;
    }

    private void OnFreezeRotationChanged(bool oldValue, bool newValue)
    {
        if (_rb != null)
        {
            _rb.constraints = newValue
                ? RigidbodyConstraints.FreezeRotation
                : RigidbodyConstraints.None;
        }
    }

    public void SetLayerIgnoreRaycast(bool ignore)
    {
        gameObject.layer = ignore
            ? LayerMask.NameToLayer("Ignore Raycast")
            : _originalLayer;
    }

    [Server]
    public bool ServerTryPickup(NetworkIdentity player, Vector3 grabPosition)
    {
        if (_isHeld)
            return false;

        _isHeld = true;
        _holderNetId = player.netId;

        _useGravity = false;
        _freezeRotation = true;

        _targetPosition = grabPosition;

        _rb.velocity = Vector3.zero;
        _rb.angularVelocity = Vector3.zero;

        transform.position = grabPosition;

        _rb.useGravity = false;
        _rb.constraints = RigidbodyConstraints.FreezeRotation;

        return true;
    }

    [Server]
    public void ServerSetTargetPosition(Vector3 targetPosition)
    {
        if (!_isHeld)
            return;

        _targetPosition = targetPosition;
    }

    [Server]
    public void ServerDrop()
    {
        _isHeld = false;
        _holderNetId = 0;

        _useGravity = true;
        _freezeRotation = false;

        _rb.velocity = Vector3.zero;
        _rb.angularVelocity = Vector3.zero;

        _rb.useGravity = true;
        _rb.constraints = RigidbodyConstraints.None;
    }

    public override void ServerInteract(NetworkIdentity player)
    {
    }
}