using Mirror;
using UnityEngine;

public class PlayerSetup : NetworkBehaviour
{
    [SerializeField] private Collider col;
    public Collider BodyCollider => col;
    public PlayerMovement Movement => playerMovement;
    [SerializeField] private PlayerMessageDisplay playerMessageDisplay;
    public Transform PlayerTransform;
    [SerializeField] private RoomCamera roomCamera;
    [SerializeField] private GameObject[] localObjects;
    [SerializeField] private GameObject roomCameraObject, dreamCamera, canvasObject, playerVisualRoot, joeObject, linaObject;
    [SerializeField] private Animator joeAnimator, linaAnimator;
    [SerializeField] private GameObject readyUIRoot, checkmark;
    [SerializeField] private PlayerMovement playerMovement;
    [SerializeField] private PlayerAnimationSync playerAnimationSync;
    [SerializeField] private Rigidbody playerRigidbody;
    [SyncVar(hook=nameof(OnJoeChanged))] public bool IsJoe;
    [SyncVar(hook=nameof(OnReadyChanged))] public bool IsReady;
    [SyncVar(hook=nameof(OnInBedChanged))] public bool InBedSync;
    [SyncVar(hook=nameof(OnDreamChanged))] public bool InDream;
    [SyncVar] public string Nickname;
    public bool InBed => InBedSync;
    [SerializeField] private Vector3 _preBedPosition;
    public Animator CurrentAnimator;
    public override void OnStartServer() { ApplyState(); }
    public override void OnStartClient() { ApplyVisual(); ApplyState(); }
    public override void OnStartLocalPlayer() { NightMenu.ApplyFont(canvasObject.transform); ApplyState(); OnReadyChanged(false,IsReady); playerMessageDisplay.ClearLocal(); }
    private void OnJoeChanged(bool a,bool b) { ApplyVisual(); }
    private void OnReadyChanged(bool a,bool b) { if (isLocalPlayer && checkmark != null) checkmark.SetActive(b); }
    private void OnInBedChanged(bool a,bool b) { ApplyState(); }
    private void OnDreamChanged(bool a,bool b) {
        ApplyVisual();
        ApplyState();
        if (isLocalPlayer && !playerRigidbody.isKinematic)
        {
            playerRigidbody.velocity = Vector3.zero;
            playerRigidbody.angularVelocity = Vector3.zero;
        }
        if (isLocalPlayer) { if (b && !a) {PlayerPrefs.SetInt("sj.slept",PlayerPrefs.GetInt("sj.slept")+1);PlayerPrefs.Save();} playerMessageDisplay.ClearLocal(); GetComponent<PlayerPickupController>()?.ClearLocalInteraction(); } }
    private void ApplyVisual()
    {
        joeObject.SetActive(IsJoe); linaObject.SetActive(!IsJoe);
        joeAnimator.enabled=IsJoe; linaAnimator.enabled=!IsJoe;
        CurrentAnimator=IsJoe ? joeAnimator : linaAnimator;
        playerMovement.SetAnimator(CurrentAnimator); playerAnimationSync.SetAnimator(CurrentAnimator);
    }
    public void RefreshControls() => ApplyState();
    private void ApplyState()
    {
        bool active = !InBedSync || InDream;
        playerVisualRoot.SetActive(active);
        col.enabled=active;
        playerRigidbody.isKinematic= !active || !isLocalPlayer;
        playerMovement.enabled=active && isLocalPlayer;
        foreach(var obj in localObjects) if(obj != null) obj.SetActive(isLocalPlayer);
        roomCameraObject.SetActive(isLocalPlayer && !InDream);
        dreamCamera.SetActive(isLocalPlayer && InDream);
        playerMovement.IsInRoom=!InDream;
        if (isLocalPlayer && active) roomCamera.Target=null;
    }
    [Server] public void SetInBed(bool value)
    {
        if(value && !InBedSync) { _preBedPosition=PlayerTransform.position; GetComponent<PlayerPickupController>()?.ServerRelease(); }
        InBedSync=value; ApplyState();
    }
    [Server] public void EnterDreamSetup() { InDream=true; ApplyState(); }
    [Server] public void RpcLeaveDreamSetup() { InDream=false; ApplyState(); }
    [Server] public void RpcTeleportToPreBed() { RpcTeleportPlayer(_preBedPosition); }
    [Server] public void RpcTeleportPlayer(Vector3 position)
    {
        var rotation = PlayerTransform.rotation;
        ApplyTeleport(position, rotation);
        RpcApplyTeleport(position, rotation);
    }

    [ClientRpc]
    private void RpcApplyTeleport(Vector3 position, Quaternion rotation)
    {
        if (!isServer) ApplyTeleport(position, rotation);
    }

    private void ApplyTeleport(Vector3 position, Quaternion rotation)
    {
        // Preserve Reliable delta baselines. ServerTeleport resets them mid-stream.
        var nt = PlayerTransform.GetComponent<NetworkTransformReliable>();
        if (nt != null)
        {
            nt.serverSnapshots.Clear();
            nt.clientSnapshots.Clear();
        }
        if (!playerRigidbody.isKinematic)
        {
            playerRigidbody.velocity = Vector3.zero;
            playerRigidbody.angularVelocity = Vector3.zero;
        }
        PlayerTransform.SetPositionAndRotation(position, rotation);
        Physics.SyncTransforms();
    }
    [Server] public void RpcEnablePlayer(bool value) { ApplyState(); }
    [TargetRpc] public void RpcChangeRoomCameraTarget(Transform target) { if(isLocalPlayer) roomCamera.Target=target; }
    public bool IsDreaming() => InDream;
    [Command] private void CmdToggleReady() { if(SleepManager.Instance != null) SleepManager.Instance.ToggleReady(this); }
    [TargetRpc] public void TargetShowMessage(string msg) { playerMessageDisplay.ShowInfoLocal(msg); }
    [TargetRpc] public void ShowReadyUI(bool value) { readyUIRoot.SetActive(value); checkmark.SetActive(value && IsReady); }
    private void Update()
    {
        if(!isLocalPlayer || GetComponent<PauseManager>().IsOpen) return;
        if(SleepManager.Instance != null && SleepManager.Instance.currentState == SleepState.WaitingForReady && (Input.GetKeyDown(KeyCode.Return)||Input.GetKeyDown(KeyCode.KeypadEnter))) CmdToggleReady();
    }
}