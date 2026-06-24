using Mirror;
using UnityEngine;

public class SceneNetworkSpawner : NetworkBehaviour
{
    public GameObject[] objectsToSpawn;

    public override void OnStartServer()
    {
        NetworkServer.Spawn(gameObject); // спавним себя, чтобы RPC работали
        foreach (var obj in objectsToSpawn)
        {
            if (obj != null && !NetworkServer.spawned.ContainsKey(obj.GetComponent<NetworkIdentity>().netId))
                NetworkServer.Spawn(obj);
        }
    }
}