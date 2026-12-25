using UnityEngine;
using Mirror;

public class PlayerGameStarter : NetworkBehaviour
{
    [SerializeField] private Transform playerTransform;
    [SerializeField] private GameObject gameStarterPanel;
    [SerializeField] private GameObject readyCheckMark;
    [SerializeField] private bool _canStart;
    [SyncVar(hook=nameof(OnReady))] public bool Ready;
    private void OnReady(bool oldValue,bool value) { if (isLocalPlayer) readyCheckMark.SetActive(value); }
    public override void OnStartLocalPlayer() { gameStarterPanel.SetActive(_canStart); }
    private void Update()
    {
        if (!isLocalPlayer || !_canStart || GetComponent<PauseManager>().IsOpen) return;
        if (Input.GetKeyDown(KeyCode.Return)) CmdReady(!Ready);
    }
    [Command] private void CmdReady(bool ready) { if (GameStarter.Instance != null) GameStarter.Instance.ServerReady(this, ready); }
    [Server] public void RpcTeleport(Vector3 position)
    {
        GetComponent<PlayerSetup>().RpcTeleportPlayer(position);
        TargetSetCanStart(false);
    }
    [TargetRpc] public void RpcEnableStart() { _canStart = GameStarter.Instance == null || !GameStarter.Instance.Started; gameStarterPanel.SetActive(_canStart); }
    [TargetRpc] public void TargetSetCanStart(bool value) { _canStart = value; gameStarterPanel.SetActive(value); readyCheckMark.SetActive(false); }
}