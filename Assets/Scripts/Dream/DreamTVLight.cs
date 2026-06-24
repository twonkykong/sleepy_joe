using Mirror;
using UnityEngine;

public class DreamTVLight : NetworkBehaviour
{
    [SerializeField] private GameObject[] lights;

    private int _lastMode;

    [ClientRpc]
    public void SetLight(int mode)
    {
        if (mode != 0) lights[_lastMode].SetActive(false);
        if (mode != 4) lights[_lastMode].SetActive(true);
    }
}
