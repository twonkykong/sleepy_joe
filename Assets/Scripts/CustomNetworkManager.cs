using UnityEngine;
using Mirror;
using System.Linq;

public class CustomNetworkManager : NetworkManager
{
    private bool stopping;
    private NightBeacon beacon;
    public override void OnStartServer()
    {
        stopping = false;
        if (NightJournal.Active?.visible == true)
        {
            beacon = new NightBeacon(true);
            InvokeRepeating(nameof(Announce), .1f, .15f);
        }
    }

    private void Announce() => beacon?.Poll();
    public override void OnStopServer() { stopping = true; CancelInvoke(nameof(Announce)); beacon?.Dispose(); beacon = null; NightJournal.Select(null); }
    public override void OnServerAddPlayer(NetworkConnectionToClient conn)
    {
        var players = NetworkServer.connections.Values.Where(c => c.identity != null).Select(c => c.identity.GetComponent<PlayerSetup>()).Where(p => p != null).ToArray();
        if (players.Length >= 2) { conn.Disconnect(); return; }
        var start = GetStartPosition();
        var player = Instantiate(playerPrefab, start != null ? start.position : new Vector3(Random.Range(-2f,2f),300,Random.Range(-2f,2f)), start != null ? start.rotation : Quaternion.identity);
        player.GetComponent<PlayerSetup>().IsJoe = players.Length == 0 ? Random.value > .5f : !players[0].IsJoe;
        player.GetComponent<PlayerSetup>().Nickname = conn.authenticationData as string ?? "Player";
        NetworkServer.AddPlayerForConnection(conn, player);
        if (GameStarter.Instance != null && GameStarter.Instance.Started) { GameStarter.Instance.ServerPlaceRejoining(player.GetComponent<PlayerGameStarter>()); }
        else foreach (var p in FindObjectsOfType<PlayerGameStarter>()) p.TargetSetCanStart(players.Length == 1);
    }
    public override void OnServerDisconnect(NetworkConnectionToClient conn)
    {
        if (conn.identity != null)
        {
            var pickup = conn.identity.GetComponent<PlayerPickupController>();
            if (pickup != null) pickup.ServerRelease();
            if (SleepManager.Instance != null) SleepManager.Instance.ServerPlayerLeft(conn.identity.netId);
        }
        base.OnServerDisconnect(conn);
        if (!stopping && GameStarter.Instance != null) GameStarter.Instance.ServerPlayerLeft();
    }
}