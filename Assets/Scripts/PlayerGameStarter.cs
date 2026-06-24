using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
using Mirror;

public class PlayerGameStarter : NetworkBehaviour
{
    [SerializeField] private Transform playerTransform;

    [SerializeField] private GameObject gameStarterPanel;
    [SerializeField] private GameObject readyCheckMark;

    private bool _isReady;
    [SerializeField] private bool _canStart;

    private void Update()
    {
        if (!isLocalPlayer || !_canStart) return;

        if (Input.GetKeyDown(KeyCode.Return))
        {
            SetReady();
        }
    }
    
    private void SetReady()
    {
        _isReady = !_isReady;
        readyCheckMark.SetActive(_isReady);
        GameStarter.Instance.CmdSetPlayerReady(_isReady ? 1 : -1);
    }

    [ClientRpc]
    public void RpcTeleport(Vector3 position)
    {
        playerTransform.position = position;
        gameStarterPanel.SetActive(false);
        enabled = false;
    }

    [TargetRpc]
    public void RpcEnableStart()
    {
        _canStart = true;
        gameStarterPanel.SetActive(true);
    }
}
