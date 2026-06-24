using Mirror;
using UnityEngine;

public class FanInteractable : InteractableObject
{
    [SerializeField] private Animator anim;
    [SerializeField] private DreamController dreamController;

    private bool _isOn;

    public override void ServerInteract(NetworkIdentity player)
    {
        _isOn = !_isOn;
        dreamController.IsFanOn = _isOn;
        SetAnim(_isOn);
    }

    [ClientRpc]
    private void SetAnim(bool value)
    {
        anim.SetBool("IsOn", value);
    }
}
