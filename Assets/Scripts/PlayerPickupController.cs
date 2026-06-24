using Mirror;
using UnityEngine;

public class PlayerPickupController : NetworkBehaviour
{
    [SerializeField] private PlayerSetup playerSetup;
    [SerializeField] private AudioPlayer audioPlayer;
    [SerializeField] private Camera cam;
    [SerializeField] private Transform holdPoint;
    [SerializeField] private Transform playerCenter;

    [Header("Distances")]
    [SerializeField] private float hoverRayMaxDistance = 100f;
    [SerializeField] private float pickupDistance = 3f;
    [SerializeField] private float interactDistance = 3f;
    [SerializeField] private float holdMaxDistance = 2f;
    [SerializeField] private float holdOffset = 1f;

    [Header("Networking")]
    [SerializeField] private float commandSendRate = 0.02f;

    [Header("Layers")]
    [SerializeField] private LayerMask playerLayer = -1;

    [Header("UI")]
    [SerializeField] private PlayerMessageDisplay messageDisplay;
    [SerializeField] private PlayerInteractionUI interactionUI;

    [Header("Controls")]
    [SerializeField] private KeyCode interactKey = KeyCode.E;
    [SerializeField] private int pickupMouseButton = 0;

    private InteractableObject _currentInteractable;
    private PickupInteractable _currentPickup;
    private PickupInteractable _heldObject;

    private bool _isHolding;
    private float _lastCommandTime;
    private int _raycastMask;

    public bool IsHolding => _isHolding;

    public override void OnStartClient()
    {
        if (!isLocalPlayer)
        {
            enabled = false;
            return;
        }

        int ignoreRaycastLayer = LayerMask.NameToLayer("Ignore Raycast");
        _raycastMask = ~(playerLayer | (1 << ignoreRaycastLayer));

        interactionUI?.Init(cam);
    }

    private void Update()
    {
        if (!isLocalPlayer)
            return;

        if (_isHolding)
        {
            HandleHoldMovement();
            HandleDropInput();

            interactionUI.HideInteract();
            interactionUI.HidePickup();
            return;
        }

        HandleHover();
        HandlePickupStart();
        HandleInteractInput();
    }

    private void HandleHover()
    {
        Ray ray = cam.ScreenPointToRay(Input.mousePosition);

        if (Physics.Raycast(ray, out RaycastHit hit, hoverRayMaxDistance, _raycastMask))
        {
            InteractableObject[] interactables =
                hit.collider.GetComponentsInParent<InteractableObject>();

            PickupInteractable newPickup = null;
            InteractableObject newInteractable = null;

            foreach (var i in interactables)
            {
                if (i is PickupInteractable pickup)
                    newPickup = pickup;
                else
                    newInteractable = i;
            }

            if (newPickup != _currentPickup)
            {
                _currentPickup?.OnHoverExit();
                newPickup?.OnHoverEnter();
            }

            if (newInteractable != _currentInteractable)
            {
                _currentInteractable?.OnHoverExit();
                newInteractable?.OnHoverEnter();
            }

            _currentPickup = newPickup;
            _currentInteractable = newInteractable;

            if (_currentInteractable != null)
            {
                interactionUI.ShowInteract(
                    _currentInteractable.InteractText,
                    _currentInteractable.transform.position,
                    Input.mousePosition
                );

                if (_currentPickup != null && !_currentPickup.IsHeld)
                    interactionUI.ShowPickup("ЛКМ - поднять");
                else
                    interactionUI.HidePickup();
            }
            else
            {
                interactionUI.HideInteract();
                interactionUI.HidePickup();
            }
        }
        else
        {
            ClearHover();

            interactionUI.HideInteract();
            interactionUI.HidePickup();
        }
    }

    private void ClearHover()
    {
        _currentPickup?.OnHoverExit();
        _currentInteractable?.OnHoverExit();

        _currentPickup = null;
        _currentInteractable = null;
    }

    private void HandlePickupStart()
    {
        if (!Input.GetMouseButtonDown(pickupMouseButton))
            return;

        if (_currentPickup == null)
            return;

        if (_currentPickup.IsHeld)
            return;

        float distance = Vector3.Distance(
            playerCenter.position,
            _currentPickup.transform.position
        );

        // PRIORITY 1: DISTANCE
        if (distance > pickupDistance)
        {
            audioPlayer.PlayAway();
            messageDisplay.ShowInfo("Слишком далеко!");
            return;
        }

        Vector3 targetPos = GetTargetPosition();
        holdPoint.position = targetPos;

        CmdRequestPickup(_currentPickup.netIdentity, targetPos);

        audioPlayer.PlayUse();
    }

    private void HandleInteractInput()
    {
        if (!Input.GetKeyDown(interactKey))
            return;

        if (_currentInteractable == null)
            return;

        float distance = Vector3.Distance(
            playerCenter.position,
            _currentInteractable.transform.position
        );

        // PRIORITY 1: DISTANCE
        if (distance > interactDistance)
        {
            audioPlayer.PlayAway();
            messageDisplay.ShowInfo("Слишком далеко!");
            return;
        }

        // PRIORITY 2: ROLE
        if (_currentInteractable.RequiredRole != PlayerRole.Any)
        {
            bool isJoe = playerSetup.IsJoe;

            bool wrongRole =
                (isJoe && _currentInteractable.RequiredRole != PlayerRole.Joe) ||
                (!isJoe && _currentInteractable.RequiredRole != PlayerRole.Lina);

            if (wrongRole)
            {
                messageDisplay.ShowInfo(_currentInteractable.RoleMismatchError);
                return;
            }
        }

        CmdInteract(_currentInteractable.netIdentity);
        audioPlayer.PlayUse();
    }

    private void HandleHoldMovement()
    {
        if (_heldObject == null)
            return;

        Vector3 targetPos = GetTargetPosition();

        holdPoint.position = targetPos;

        if (Time.time - _lastCommandTime < commandSendRate)
            return;

        _lastCommandTime = Time.time;

        CmdMoveHeld(targetPos);
    }

    private Vector3 GetTargetPosition()
    {
        Ray ray = cam.ScreenPointToRay(Input.mousePosition);

        if (Physics.Raycast(ray, out RaycastHit hit, hoverRayMaxDistance, _raycastMask))
        {
            return ClampTargetPosition(
                hit.point - cam.transform.forward * holdOffset
            );
        }

        return ClampTargetPosition(
            ray.GetPoint(hoverRayMaxDistance) - cam.transform.forward * holdOffset
        );
    }

    private Vector3 ClampTargetPosition(Vector3 targetPos)
    {
        Vector3 center = playerCenter.position;

        Vector3 delta = targetPos - center;

        if (delta.magnitude > holdMaxDistance)
        {
            delta = delta.normalized * holdMaxDistance;
            targetPos = center + delta;
        }

        return targetPos;
    }

    private void HandleDropInput()
    {
        if (Input.GetMouseButtonUp(pickupMouseButton))
            CmdDrop();
    }

    [Command]
    private void CmdRequestPickup(NetworkIdentity itemId, Vector3 grabPosition)
    {
        if (itemId == null)
            return;

        PickupInteractable pickup = itemId.GetComponent<PickupInteractable>();
        if (pickup == null)
            return;

        float distance = Vector3.Distance(
            playerCenter.position,
            pickup.transform.position
        );

        if (distance > pickupDistance)
            return;

        if (pickup.ServerTryPickup(netIdentity, grabPosition))
        {
            TargetPickupSuccess(connectionToClient, itemId);
        }
    }

    [Command]
    private void CmdMoveHeld(Vector3 targetPos)
    {
        targetPos = ClampTargetPosition(targetPos);

        foreach (NetworkIdentity identity in NetworkServer.spawned.Values)
        {
            PickupInteractable pickup =
                identity.GetComponent<PickupInteractable>();

            if (pickup != null &&
                pickup.HolderNetId == netIdentity.netId)
            {
                pickup.ServerSetTargetPosition(targetPos);
                return;
            }
        }
    }

    [Command]
    private void CmdDrop()
    {
        foreach (NetworkIdentity identity in NetworkServer.spawned.Values)
        {
            PickupInteractable pickup =
                identity.GetComponent<PickupInteractable>();

            if (pickup != null &&
                pickup.HolderNetId == netIdentity.netId)
            {
                pickup.ServerDrop();
                TargetDrop(connectionToClient);
                return;
            }
        }
    }

    [Command]
    private void CmdInteract(NetworkIdentity itemId)
    {
        itemId?.GetComponent<InteractableObject>()
              ?.ServerInteract(netIdentity);
    }

    [TargetRpc]
    private void TargetPickupSuccess(NetworkConnection target, NetworkIdentity itemId)
    {
        _heldObject = itemId.GetComponent<PickupInteractable>();

        if (_heldObject != null)
        {
            _heldObject.SetLayerIgnoreRaycast(true);
            _isHolding = true;

            ClearHover();

            interactionUI.HideInteract();
            interactionUI.HidePickup();
        }
    }

    [TargetRpc]
    private void TargetDrop(NetworkConnection target)
    {
        if (_heldObject != null)
            _heldObject.SetLayerIgnoreRaycast(false);

        _heldObject = null;
        _isHolding = false;
    }

    private void OnDisable()
    {
        if (isLocalPlayer && _isHolding)
            CmdDrop();
    }
}