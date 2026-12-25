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
    private PickupInteractable serverHeld;
    private bool pendingPickup;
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
        if (!isLocalPlayer) return;
        if (playerSetup.InDream || GetComponent<PauseManager>().IsOpen) return;

        if (pendingPickup && Input.GetMouseButtonUp(pickupMouseButton)) CmdDrop();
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
                    "[E] " + _currentInteractable.InteractText,
                    _currentInteractable.transform.position,
                    Input.mousePosition
                );

                if (_currentPickup != null && !_currentPickup.IsHeld)
                    interactionUI.ShowPickup("[ЛКМ] Удерживать для переноса");
                else
                    interactionUI.HidePickup();
            }
            else
            {
                interactionUI.HideInteract();
                if (_currentPickup != null && !_currentPickup.IsHeld) interactionUI.ShowPickup("[ЛКМ] Удерживать для переноса"); else interactionUI.HidePickup();
            }
        }
        else
        {
            ClearHover();

            interactionUI.HideInteract();
            interactionUI.HidePickup();
        }
    }

    public void CancelForMenu()
    {
        if (isLocalPlayer && (_isHolding || pendingPickup)) CmdDrop();
        ClearLocalInteraction();
    }

    public void ClearLocalInteraction() { ClearHover(); interactionUI?.HideAll(); if (_heldObject != null) _heldObject.SetLayerIgnoreRaycast(false); _heldObject=null; _isHolding=false; pendingPickup=false; }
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

        if (pendingPickup || _currentPickup == null)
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
            messageDisplay.ShowInfoLocal("Отсюда не дотянуться…");
            return;
        }

        Vector3 targetPos = GetTargetPosition();
        holdPoint.position = targetPos;

        pendingPickup = true;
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
        if (distance > interactDistance && !(_currentInteractable is BedInteractable && playerSetup.InBed))
        {
            audioPlayer.PlayAway();
            messageDisplay.ShowInfoLocal("Отсюда не дотянуться…");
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
                messageDisplay.ShowInfoLocal(_currentInteractable.RoleMismatchError);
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
        if (serverHeld != null || playerSetup.InBed || playerSetup.InDream || itemId == null) { TargetDrop(connectionToClient); return; }
        var pickup = itemId.GetComponent<PickupInteractable>();
        if (pickup == null || Vector3.Distance(playerCenter.position,pickup.transform.position)>pickupDistance || !Allowed(pickup)) { TargetDrop(connectionToClient); return; }
        if (pickup.ServerTryPickup(netIdentity, ClampTargetPosition(grabPosition))) { serverHeld=pickup; TargetPickupSuccess(connectionToClient,itemId); }
        else TargetDrop(connectionToClient);
    }
    private bool Allowed(InteractableObject item) => item.RequiredRole == PlayerRole.Any || (playerSetup.IsJoe ? item.RequiredRole == PlayerRole.Joe : item.RequiredRole == PlayerRole.Lina);
    [Command(channel=Channels.Unreliable)] private void CmdMoveHeld(Vector3 targetPos)
    {
        if (serverHeld != null && serverHeld.HolderNetId==netId) serverHeld.ServerSetTargetPosition(ClampTargetPosition(targetPos));
    }
    [Command] private void CmdDrop() { ServerRelease(); TargetDrop(connectionToClient); }
    [Server] public void ServerRelease()
    {
        if(serverHeld != null && serverHeld.HolderNetId==netId) serverHeld.ServerDrop();
        serverHeld=null;
    }
    [Command] private void CmdInteract(NetworkIdentity itemId)
    {
        if(itemId == null || playerSetup.InDream) return;
        var item=itemId.GetComponents<InteractableObject>();
        foreach(var i in item)
        {
            if(i is PickupInteractable || !Allowed(i)) continue;
            if(Vector3.Distance(playerCenter.position,i.transform.position)>interactDistance && !(i is BedInteractable && playerSetup.InBed)) continue;
            i.ServerInteract(netIdentity); break;
        }
    }

    [TargetRpc]
    private void TargetPickupSuccess(NetworkConnection target, NetworkIdentity itemId)
    {
        pendingPickup = false;
        if (GetComponent<PauseManager>().IsOpen || !Input.GetMouseButton(pickupMouseButton)) { CmdDrop(); return; }
        _heldObject = itemId != null ? itemId.GetComponent<PickupInteractable>() : null;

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
        pendingPickup = false;
    }

    private void OnDisable()
    {
        if (isLocalPlayer && NetworkClient.active && (_isHolding || pendingPickup))
            CmdDrop();
    }
}