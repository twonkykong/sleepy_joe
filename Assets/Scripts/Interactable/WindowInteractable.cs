using Mirror;
using UnityEngine;

public class WindowInteractable : InteractableObject
{
    [SerializeField] private Animator windowAnim;
    [SerializeField] private DreamController dreamController;

    private bool _isWindowOpened;

    public override void ServerInteract(NetworkIdentity player)
    {
        _isWindowOpened = !_isWindowOpened;
        dreamController.IsColdOn = _isWindowOpened;
        OpenWindow(_isWindowOpened);
    }

    [ClientRpc]
    private void OpenWindow(bool value)
    {
        windowAnim.SetBool("IsOpen", value);
    }
    [Server]
    public void SwitchOff()
    {
        _isWindowOpened = false;
        dreamController.IsColdOn = false;
        OpenWindow(false);
    }
}
