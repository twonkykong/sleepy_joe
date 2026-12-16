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
    }

    private void RpcChangeVisual(int oldValue, int newValue)
    {
        Debug.Log(oldValue);
        Debug.Log(newValue);
        if (oldValue >= 0 && oldValue < lights.Length && oldValue != 4)
        {
            tvMaterial.SetTextureOffset("_MainTex", new Vector2(0.36f, 0f));
            lights[oldValue].SetActive(false);
        }

        if (newValue >= 0 && newValue < lights.Length && newValue != 4)
        {
            tvMaterial.SetTextureOffset("_MainTex", new Vector2(0.36f, -0.5f));
            lights[newValue].SetActive(true);
        }
    }

    [Server] public void SetMode(int mode) { currentMode=mode; if(DreamController.Instance != null) DreamController.Instance.TVMode=mode; }
    public override void OnStartClient() { for(int i=0;i<lights.Length;i++) lights[i].SetActive(i==currentMode && currentMode!=4); }
    public override void ServerInteract(NetworkIdentity player)
    {
        SetMode(currentMode == 4 ? 0 : currentMode + 1);
        Debug.Log("TV");
    }
}
