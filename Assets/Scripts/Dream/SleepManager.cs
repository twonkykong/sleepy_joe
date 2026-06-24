using Mirror;
using System.Collections.Generic;
using UnityEngine;

public enum SleepState
{
    Lobby,
    WaitingForReady,
    Dreaming
}

public class SleepManager : NetworkBehaviour
{
    public static SleepManager Instance;

    public BedType TargetBedType;

    [SerializeField] private LevelsManager levelsManager;

    [SyncVar] public SleepState currentState = SleepState.Lobby;
    [SyncVar] public int currentDreamIndex = 0;

    [SerializeField] private SkyboxController skyboxController;
    [SerializeField] private DreamController dreamController;

    [SerializeField] private List<DreamZone> dreamZones;
    [SerializeField] private BedInteractable currentBed;

    private readonly SyncList<uint> readyPlayers = new SyncList<uint>();

    public PlayerSetup SleepingPlayer;

    private void Awake()
    {
        Instance = this;
    }

    public override void OnStartServer()
    {
        currentState = SleepState.Lobby;
        readyPlayers.Clear();
        SleepingPlayer = null;
    }

    public override void OnStartClient()
    {
        //RefreshReadyUI();
    }

    [ClientRpc]
    private void RpcSetSleepingPlayer(PlayerSetup value)
    {
        SleepingPlayer = value;
    }

    public void OnPlayerBedChanged(BedInteractable bed)
    {
        if (!isServer) return;

        currentBed = bed;

        SleepingPlayer = null;

        if (currentBed.occupantNetId != 0 &&
            NetworkServer.spawned.TryGetValue(currentBed.occupantNetId, out var id))
        {
            SleepingPlayer = id.GetComponent<PlayerSetup>();
            RpcSetSleepingPlayer(SleepingPlayer);
        }

        if (SleepingPlayer != null)
        {
            currentState = SleepState.WaitingForReady;

            foreach (var setup in FindObjectsOfType<PlayerSetup>())
            {
                setup.IsReady = false;
                setup.ShowReadyUI(true);
            }

            readyPlayers.Clear();
        }
        else
        {
            foreach (var setup in FindObjectsOfType<PlayerSetup>())
                setup.ShowReadyUI(false);

            currentState = SleepState.Lobby;
            readyPlayers.Clear();
        }
    }

    [Server]
    public void ToggleReady(PlayerSetup player)
    {
        if (currentState != SleepState.WaitingForReady) return;

        if (readyPlayers.Contains(player.netId))
        {
            readyPlayers.Remove(player.netId);
            player.IsReady = false;
        }
        else
        {
            readyPlayers.Add(player.netId);
            player.IsReady = true;
        }

        if (readyPlayers.Count >= 2)
            StartDream();
    }

    [Server]
    private void StartDream()
    {
        currentState = SleepState.Dreaming;

        RpcEnableDreamZone(true, currentDreamIndex);

        dreamController.DreamStarted = true;

        SleepingPlayer.GetComponent<PauseManager>().IsSleeping = true;
        SleepingPlayer.RpcEnablePlayer(true);
        SleepingPlayer.EnterDreamSetup();
        SleepingPlayer.RpcTeleportPlayer(dreamZones[currentDreamIndex].SpawnPoint);

        currentBed.SetSleepAnimation(true);

        RefreshReadyUI();
        skyboxController.SetSkyToNight();

        Debug.Log("START DREAM TEST PLAYER IS JOE - " + SleepingPlayer.IsJoe);

        if (SleepingPlayer.IsJoe != (dreamZones[currentDreamIndex].requiredRole == PlayerRole.Joe))
        {
            string kidName = dreamZones[currentDreamIndex].requiredRole == PlayerRole.Joe ? "Джо" : "Лины";
            SleepingPlayer.GetComponent<PlayerMessageDisplay>().ShowWarning("Этот сон предназначен для " + kidName);
        }

        SleepingPlayer.GetComponent<PlayerMessageDisplay>().ShowFullScreen(dreamZones[currentDreamIndex].levelName);
    }

    [Server]
    public void EndDream(bool success)
    {
        currentState = SleepState.Lobby;

        currentBed.SetSleepAnimation(false);
        currentBed.ServerClearOccupant();

        RpcEnableDreamZone(false, currentDreamIndex);

        if (success)
        {
            currentDreamIndex++;
            levelsManager.LevelCompleted();
        }
        else
        {
            SleepingPlayer.GetComponentInChildren<AudioPlayer>().PlayScream();
        }

        SleepingPlayer.GetComponent<PlayerMessageDisplay>().HideWarning();
        SleepingPlayer.GetComponent<PauseManager>().IsSleeping = false;
        dreamController.DreamStarted = false;
        dreamController.IsColdOn = false;

        SleepingPlayer.RpcTeleportToPreBed();
        SleepingPlayer.RpcLeaveDreamSetup();

        SleepingPlayer = null;
        readyPlayers.Clear();

        RefreshReadyUI();
        skyboxController.SetSkyToDay();
    }

    [ClientRpc]
    private void RpcEnableDreamZone(bool value, int index)
    {
        dreamZones[index].gameObject.SetActive(value);
    }

    public void RefreshReadyUI()
    {
        var players = FindObjectsOfType<PlayerSetup>();
        foreach (var p in players)
            p.ShowReadyUI(currentState == SleepState.WaitingForReady);
    }

    public bool IsPlayerDreaming(PlayerSetup player)
    {
        return currentState == SleepState.Dreaming && SleepingPlayer == player;
    }
}