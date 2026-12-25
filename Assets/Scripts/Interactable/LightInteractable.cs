using Mirror;
using UnityEngine;

public class LightInteractable : InteractableObject
{
    [SerializeField] private GameObject lightObject;
    [SerializeField] private DreamController dreamController;

    private bool _isLightEnabled;

    public override void ServerInteract(NetworkIdentity player)
    {
        _isLightEnabled = !_isLightEnabled;
        dreamController.IsLightOn = _isLightEnabled;
        RpcEnableLight(_isLightEnabled);
    }

    [ClientRpc]
    private void RpcEnableLight(bool value)
    {
        lightObject.SetActive(value);
    }
    [Server]
    public void SwitchOff()
    {
        _isLightEnabled = false;
        dreamController.IsLightOn = false;
        RpcEnableLight(false);
    }
}
