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
        CmdWakeUp();
        pausePanel.SetActive(false);
    }

    [Command] private void CmdWakeUp() { if (SleepManager.Instance != null && SleepManager.Instance.SleepingPlayer == GetComponent<PlayerSetup>()) SleepManager.Instance.EndDream(false); }
    public void Resume()
    {
        foreach (MonoBehaviour monoBeh in disableScripts) monoBeh.enabled = true;
        pausePanel.SetActive(false);
    }

    public void Pause()
    {
        Debug.Log("PAUSE");
        foreach (MonoBehaviour monoBeh in disableScripts) monoBeh.enabled = false;
        pausePanel.SetActive(true);
    }
}
