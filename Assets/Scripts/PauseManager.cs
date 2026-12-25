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
        if (NetworkServer.active && NetworkClient.active) CustomNetworkManager.singleton.StopHost();
        else CustomNetworkManager.singleton.StopClient();
    }

    public void WakeUp()
    {
        Resume();
        CmdWakeUp();
    }

    [Command] private void CmdWakeUp() { if (SleepManager.Instance != null && SleepManager.Instance.SleepingPlayer == GetComponent<PlayerSetup>()) SleepManager.Instance.EndDream(false); }
    public bool IsOpen => pausePanel != null && pausePanel.activeSelf;

    private void Update()
    {
        if (!isLocalPlayer || !Input.GetKeyDown(KeyCode.Escape)) return;
        if (IsOpen) Resume(); else Pause();
    }

    public void Resume()
    {
        foreach (MonoBehaviour monoBeh in disableScripts)
            if (monoBeh != null) monoBeh.enabled = true;
        pausePanel.SetActive(false);
        GetComponent<PlayerSetup>().RefreshControls();
    }

    public void Pause()
    {
        if (!isLocalPlayer || IsOpen) return;
        GetComponent<PlayerMessageDisplay>()?.ClearLocal();
        GetComponent<PlayerPickupController>()?.CancelForMenu();
        foreach (MonoBehaviour monoBeh in disableScripts) if (monoBeh != null) monoBeh.enabled = false;
        pausePanel.SetActive(true);
    }
}
