using Mirror;
using UnityEngine;

public class SceneNetworkSpawner : NetworkBehaviour
{
    public GameObject[] objectsToSpawn;

    public override void OnStartServer()
    {
        foreach (var obj in objectsToSpawn)
        {
            if (obj != null && obj.TryGetComponent<NetworkIdentity>(out var identity) && identity.netId == 0 && identity.sceneId == 0)
                NetworkServer.Spawn(obj);
        }
    }
}