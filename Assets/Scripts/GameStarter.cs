using Mirror;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class GameStarter : NetworkBehaviour
{
    public static GameStarter Instance;

    [SerializeField] private SkyboxController skyboxController;
    [SerializeField] private Transform[] spawnPoints;

    private int _playersReady;

    private void Awake()
    {
        Instance = this;
    }

    [Command(requiresAuthority = false)]
    public void CmdSetPlayerReady(int value)
    {
        _playersReady += value;
        Debug.Log(_playersReady);

        if (_playersReady == 2)
        {
            Debug.Log("AAA 2 PLAYERS");
            skyboxController.SetSkyToDay();
            //RpcTeleportPlayers();

            PlayerGameStarter[] players = FindObjectsOfType<PlayerGameStarter>();
            for (int i = 0; i < 2; i += 1)
            {
                players[i].RpcTeleport(spawnPoints[i].position);
            }

            enabled = false;
        }
    }

    [ClientRpc]
    private void RpcTeleportPlayers()
    {
    }
}
