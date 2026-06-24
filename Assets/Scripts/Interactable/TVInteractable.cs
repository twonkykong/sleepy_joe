using Mirror;
using UnityEngine;

public class TVInteractable : InteractableObject
{
    [SerializeField] private Material tvMaterial;
    [SerializeField] private GameObject[] lights;

    [SyncVar(hook = nameof(OnModeChanged))]
    public int currentMode;

    private void OnModeChanged(int oldValue, int newValue)
    {
        Debug.Log("CALLRPC");
        RpcChangeVisual(oldValue, newValue);
        DreamController.Instance.TVMode = newValue;
    }

    [ClientRpc]
    private void RpcChangeVisual(int oldValue, int newValue)
    {
        Debug.Log(oldValue);
        Debug.Log(newValue);
        if (oldValue != 4)
        {
            tvMaterial.SetTextureOffset("_MainTex", new Vector2(0.36f, 0f));
            lights[oldValue].SetActive(false);
        }

        if (newValue != 4)
        {
            tvMaterial.SetTextureOffset("_MainTex", new Vector2(0.36f, -0.5f));
            lights[newValue].SetActive(true);
        }
    }

    public override void ServerInteract(NetworkIdentity player)
    {
        currentMode = currentMode == 4 ? 0 : currentMode + 1;
        Debug.Log("TV");
    }
}
