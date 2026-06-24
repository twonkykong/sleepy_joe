using Mirror;
using UnityEngine;

public class PlayerSetup : NetworkBehaviour
{
    [SerializeField] private Collider col;
    [SerializeField] private PlayerMessageDisplay playerMessageDisplay;

    [Header("Player Objects")]
    public Transform PlayerTransform;
    [SerializeField] private RoomCamera roomCamera;

    [SerializeField] private GameObject[] localObjects;

    [SerializeField] private GameObject roomCameraObject;
    [SerializeField] private GameObject dreamCamera;
    [SerializeField] private GameObject canvasObject;
    [SerializeField] private GameObject playerVisualRoot;

    [Header("Visual Models")]
    [SerializeField] private GameObject joeObject;
    [SerializeField] private GameObject linaObject;
    [SerializeField] private Animator joeAnimator;
    [SerializeField] private Animator linaAnimator;

    [Header("Ready UI")]
    [SerializeField] private GameObject readyUIRoot;
    [SerializeField] private GameObject checkmark;

    [Header("Movement")]
    [SerializeField] private PlayerMovement playerMovement;
    [SerializeField] private PlayerAnimationSync playerAnimationSync;
    [SerializeField] private Rigidbody playerRigidbody;

    [SyncVar(hook = nameof(OnJoeChanged))]
    public bool IsJoe;

    [SyncVar(hook = nameof(OnReadyChanged))]
    public bool IsReady;

    [SyncVar(hook = nameof(OnInBedSyncChanged))]
    public bool InBedSync;

    public bool InBed => InBedSync;

    [SerializeField] private Vector3 _preBedPosition;

    public Animator CurrentAnimator;

    public override void OnStartClient()
    {
        if (!isLocalPlayer)
        {
            foreach (GameObject obj in localObjects)
                obj.SetActive(false);
        }
        else
        {
            CmdLeaveDreamSetupRequest();
        }

        ApplyVisual();
    }

    private void OnJoeChanged(bool oldValue, bool newValue)
    {
        ApplyVisual();

        CurrentAnimator =
            newValue
            ? joeAnimator
            : linaAnimator;
    }

    private void OnReadyChanged(bool oldValue, bool newValue)
    {
        if (!isLocalPlayer) return;
        checkmark.SetActive(newValue);
    }

    private void OnInBedSyncChanged(bool oldValue, bool newValue)
    {
        if (newValue)
        {
            if (isServer)
                RpcSavePrebedPosition(PlayerTransform.position);
            else
                CmdSavePrebedPosition(PlayerTransform.position);
        }

        // =========================
        // FIXED RPC FLOW
        // =========================

        if (isServer)
        {
            if (isLocalPlayer)
                SleepManager.Instance?.RefreshReadyUI();
            RpcEnablePlayer(!newValue);
        }
        else
        {
            CmdRequestUpdateVisuals(newValue);
            CmdRequestEnablePlayer(!newValue);
        }
    }

    [Command(requiresAuthority = false)]
    private void CmdSavePrebedPosition(Vector3 pos)
    {
        RpcSavePrebedPosition(pos);
    }

    [ClientRpc]
    private void RpcSavePrebedPosition(Vector3 pos)
    {
        _preBedPosition = pos;
    }

    [ClientRpc]
    public void RpcTeleportToPreBed()
    {
        PlayerTransform.position = _preBedPosition;
    }

    [ClientRpc]
    private void RpcUpdateVisuals(bool newValue)
    {
    }

    [Command(requiresAuthority =false)]
    private void CmdRequestUpdateVisuals(bool value)
    {
        if (isLocalPlayer)
            SleepManager.Instance?.RefreshReadyUI();
    }

    // =========================
    // NEW FIX
    // =========================

    [Command(requiresAuthority = false)]
    private void CmdRequestEnablePlayer(bool value)
    {
        RpcEnablePlayer(value);
    }

    [TargetRpc]
    public void RpcChangeRoomCameraTarget(Transform target)
    {
        roomCamera.Target = target;
    }

    private void ApplyVisual()
    {
        joeObject.SetActive(IsJoe);
        linaObject.SetActive(!IsJoe);

        joeAnimator.enabled = IsJoe;
        linaAnimator.enabled = !IsJoe;

        Animator selected =
            IsJoe
            ? joeAnimator
            : linaAnimator;

        playerMovement?.SetAnimator(selected);
        playerAnimationSync?.SetAnimator(selected);
    }

    [ClientRpc]
    public void EnterDreamSetup()
    {
        playerMovement.IsInRoom = false;

        roomCameraObject.SetActive(false);
        dreamCamera.SetActive(true);
    }

    [ClientRpc]
    public void RpcLeaveDreamSetup()
    {
        playerMovement.IsInRoom = true;

        roomCameraObject.SetActive(true);
        dreamCamera.SetActive(false);
    }

    [Command]
    private void CmdLeaveDreamSetupRequest()
    {
        if (NetworkServer.active)
            RpcLeaveDreamSetup();
    }

    [ClientRpc]
    public void RpcTeleportPlayer(Vector3 position)
    {
        PlayerTransform.position = position;
        roomCamera.Target = null;
    }

    [ClientRpc]
    public void RpcEnablePlayer(bool value)
    {
        playerVisualRoot.SetActive(value);

        if (playerRigidbody != null)
            playerRigidbody.isKinematic = !value;

        col.enabled = value;
        playerMovement.enabled = value;

        if (value)
            ApplyVisual();
    }

    public bool IsDreaming()
    {
        return InBedSync &&
               SleepManager.Instance != null &&
               SleepManager.Instance.currentState == SleepState.Dreaming;
    }

    public void SetInBed(bool inBed)
    {
        InBedSync = inBed;
    }

    [Command]
    private void CmdToggleReady()
    {
        SleepManager.Instance.ToggleReady(this);
    }

    [TargetRpc]
    public void TargetShowMessage(string msg)
    {
        Debug.Log(msg);

        playerMessageDisplay.ShowInfo(msg);
    }

    // =========================
    // FIXED
    // =========================

    [ClientRpc]
    public void ShowReadyUI(bool value)
    {
        readyUIRoot.SetActive(value);

        if (!value)
            checkmark.SetActive(false);
    }

    private void Update()
    {
        if (!isLocalPlayer)
            return;

        if (SleepManager.Instance != null &&
            SleepManager.Instance.currentState == SleepState.WaitingForReady)
        {
            if (Input.GetKeyDown(KeyCode.Return) ||
                Input.GetKeyDown(KeyCode.KeypadEnter))
            {
                CmdToggleReady();
            }
        }
    }
}