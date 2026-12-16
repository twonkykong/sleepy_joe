using Mirror;
using UnityEngine;
public class DreamTVLight : NetworkBehaviour
{
    [SerializeField] private GameObject[] lights;
    public void SetLight(int mode)
    {
        for(int i=0;i<lights.Length;i++) if(lights[i]!=null) lights[i].SetActive(mode!=4 && i==mode);
    }
}