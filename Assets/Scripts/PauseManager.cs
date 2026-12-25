using Mirror;
using UnityEngine;

public class PauseManager : NetworkBehaviour
{
    [SerializeField] private MonoBehaviour[] disableScripts;

    [SerializeField] private GameObject pausePanel;

    [SerializeField] private GameObject quitButton;
    [SerializeField] private GameObject wakeUpButton;

    [SyncVar(hook = nameof(IsSleepingChanged))]
    public bool IsSleeping;

    private void IsSleepingChanged(bool oldValue, bool newValue)
    {
        if (!isLocalPlayer)
            return;

        quitButton.SetActive(!IsSleeping);
        wakeUpButton.SetActive(IsSleeping);
    }
    
    public void Quit()
    {
        var net=(CustomNetworkManager)NetworkManager.singleton;
        net.FadeToScene(()=>{
            if (NetworkServer.active && NetworkClient.active) net.StopHost();
            else net.StopClient();
        },.55f);
    }

    public void WakeUp()
    {
        Resume();
        CmdWakeUp();
    }

    public void SpiderContact()
    {
        if(isLocalPlayer && GetComponent<PlayerSetup>().InDream) CmdWakeUp();
    }

    [Command] private void CmdWakeUp() { if (SleepManager.Instance != null && SleepManager.Instance.IsPlayerDreaming(GetComponent<PlayerSetup>())) SleepManager.Instance.EndDream(false); }
    public bool IsOpen => pausePanel != null && pausePanel.activeSelf;

    private void Update()
    {
        if (!isLocalPlayer || !Input.GetKeyDown(KeyCode.Escape)) return;
        if (IsOpen) Resume(); else Pause();
    }

    public void Resume()
    {
        if (!isLocalPlayer) return;
        GetComponent<PlayerSetup>().Movement.SetInputBlocked(false);
        pausePanel.SetActive(false);
        GetComponent<PlayerSetup>().RefreshControls();
    }

    public void Pause()
    {
        if (!isLocalPlayer || IsOpen) return;
        GetComponent<PlayerMessageDisplay>()?.ClearLocal();
        GetComponent<PlayerPickupController>()?.CancelForMenu();
        GetComponent<PlayerSetup>().Movement.SetInputBlocked(true);

        pausePanel.SetActive(true);
    }
}
