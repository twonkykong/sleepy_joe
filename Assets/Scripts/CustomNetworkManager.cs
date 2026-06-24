using UnityEngine;
using Mirror;
using System.Collections;

public class CustomNetworkManager : NetworkManager
{
    private int _playersCount;

    private int nextSpawn = 0;

    private bool _isJoeTaken;

    // Вызывается при старте хоста
    public override void OnStartHost()
    {
        Debug.Log("Host started");
    }

    // Вызывается на сервере, когда подключается новый игрок
    public override void OnServerAddPlayer(NetworkConnectionToClient conn)
    {
        Vector3 spawnPos = new Vector3(Random.Range(-2f, 2f), 300, Random.Range(-2f, 2f));

        _playersCount++;

        GameObject player = Instantiate(playerPrefab, spawnPos, Quaternion.identity);

        PlayerSetup setup = player.GetComponent<PlayerSetup>();

        if (_playersCount == 1)
        {
            _isJoeTaken = Random.Range(0f, 1f) > 0.5f;
            setup.IsJoe = _isJoeTaken;
        }
        else
        {
            setup.IsJoe = !_isJoeTaken;
        }

        NetworkServer.AddPlayerForConnection(conn, player);

        if (_playersCount == 2)
        {
            Debug.Log("2 players");
            foreach (PlayerGameStarter playerGameStarter in FindObjectsOfType<PlayerGameStarter>())
            {
                Debug.Log(playerGameStarter.name);
                playerGameStarter.RpcEnableStart();
            }
        }
    }

    public override void OnStartClient()
    {
        Debug.Log("Client started");
    }

    public override void OnServerDisconnect(NetworkConnectionToClient conn)
    {
        base.OnServerDisconnect(conn);
        StartCoroutine(StopNextFrame());
    }

    private IEnumerator StopNextFrame()
    {
        yield return null;
        StopHost();
    }
}