using Mirror;
using UnityEngine;
using System.Linq;

public class GameStarter : NetworkBehaviour
{
    public static GameStarter Instance;
    [SerializeField] private SkyboxController skyboxController;
    [SerializeField] private Transform[] spawnPoints;
    [SyncVar] public bool Started;
    private void Awake() { Instance = this; }
    private void OnDestroy() { if (Instance == this) Instance = null; }
    [Server] public void ServerReady(PlayerGameStarter player, bool ready)
    {
        if (Started || player == null) return;
        var players = NetworkServer.connections.Values.Where(c => c.identity != null).Select(c => c.identity.GetComponent<PlayerGameStarter>()).Where(p => p != null).ToArray();
        if (players.Length != 2 || !players.Contains(player)) return;
        player.Ready = ready;
        if (!players.All(p => p.Ready)) return;
        if (spawnPoints == null || spawnPoints.Length < 2) { Debug.LogError("Missing start positions"); return; }
        Started = true;
        skyboxController.SetSkyToDay();
        for (int i = 0; i < players.Length; i++) players[i].RpcTeleport(spawnPoints[i].position);
    }
    [Server] public void ServerPlaceRejoining(PlayerGameStarter player) { if (player != null && spawnPoints != null && spawnPoints.Length >= 2) player.RpcTeleport(spawnPoints[player.GetComponent<PlayerSetup>().IsJoe ? 0 : 1].position); }
    [Server] public void ServerPlayerLeft()
    {
        foreach (var p in FindObjectsOfType<PlayerGameStarter>()) { p.Ready = false; p.TargetSetCanStart(false); }
    }
}