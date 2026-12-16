using Mirror;
using UnityEngine;

public class RemoteInteractable : InteractableObject
{
    [SerializeField] private TVInteractable tv;

    public override void ServerInteract(NetworkIdentity player)
    {
        Debug.Log("REMOTE");
        tv.SetMode(tv.currentMode == 4 ? 0 : tv.currentMode + 1);
    }
}
