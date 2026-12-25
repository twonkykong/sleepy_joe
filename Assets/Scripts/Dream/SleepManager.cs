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

    [SyncVar] public BedType TargetBedType;

    [SerializeField] private LevelsManager levelsManager;

    [SyncVar] public SleepState currentState = SleepState.Lobby;
    [SyncVar] public int currentDreamIndex = 0;

    [SerializeField] private SkyboxController skyboxController;
    [SerializeField] private DreamController dreamController;

    [SerializeField] private List<DreamZone> dreamZones;
    [SerializeField] private BedInteractable currentBed;

    private readonly SyncList<uint> readyPlayers = new SyncList<uint>();

    [SyncVar] public PlayerSetup SleepingPlayer;

    public bool AllNightsComplete => currentDreamIndex >= dreamZones.Count;

    private void Awake()
    {
        Instance = this;
    }

    public override void OnStartServer()
    {
        currentState = SleepState.Lobby;
        readyPlayers.Clear();
        SleepingPlayer = null;
        if (NightJournal.Active != null)
        {
            currentDreamIndex = Mathf.Clamp(NightJournal.Active.completed, 0, dreamZones.Count);
            TargetBedType = currentDreamIndex == 0 ? BedType.Bed : BedType.Sofa;
        }
    }

    public override void OnStartClient()
    {
        //RefreshReadyUI();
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
        if (SleepingPlayer == null || currentDreamIndex < 0 || currentDreamIndex >= dreamZones.Count) return;
        currentState = SleepState.Dreaming;

        dreamZones[currentDreamIndex].gameObject.SetActive(true);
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
        if (currentState != SleepState.Dreaming || SleepingPlayer == null || currentBed == null) return;
        currentState = SleepState.Lobby;

        uint sleeper = SleepingPlayer.netId;
        bool joe = SleepingPlayer.IsJoe;
        int night = currentDreamIndex + 1;
        currentBed.SetSleepAnimation(false);
        currentBed.ServerClearOccupant();

        dreamZones[currentDreamIndex].gameObject.SetActive(false);
        RpcEnableDreamZone(false, currentDreamIndex);

        if (success)
        {
            currentDreamIndex++;
            levelsManager.LevelCompleted();
            NightJournal.Complete(currentDreamIndex);
        }
        else
        {
            SleepingPlayer.GetComponentInChildren<AudioPlayer>(true)?.PlayScream();
        }

        SleepingPlayer.GetComponent<PlayerMessageDisplay>().HideWarning();
        SleepingPlayer.GetComponent<PauseManager>().IsSleeping = false;
        dreamController.DreamStarted = false;
        foreach(var light in FindObjectsOfType<LightInteractable>()) light.SwitchOff();
        foreach(var fan in FindObjectsOfType<FanInteractable>()) fan.SwitchOff();
        foreach(var window in FindObjectsOfType<WindowInteractable>()) window.SwitchOff();
        foreach(var tv in FindObjectsOfType<TVInteractable>()) tv.SetMode(4);

        SleepingPlayer.RpcTeleportToPreBed();
        SleepingPlayer.RpcLeaveDreamSetup();

        SleepingPlayer = null;
        currentBed = null;
        foreach (var p in FindObjectsOfType<PlayerSetup>()) p.IsReady = false;
        readyPlayers.Clear();

        RefreshReadyUI();
        skyboxController.SetSkyToDay();
        RpcWakeNotice(sleeper, joe, success, night);
    }

    [ClientRpc]
    private void RpcWakeNotice(uint sleeper, bool joe, bool success, int night)
    {
        var local = NetworkClient.localPlayer;
        if (local == null) return;
        if (success) { PlayerPrefs.SetInt("sj.won",1); PlayerPrefs.Save(); }
        var text = success ? $"Ночь {night} позади" :
            local.netId == sleeper ? "Вы проснулись" : joe ? "Джо проснулся" : "Лина проснулась";
        local.GetComponent<PlayerMessageDisplay>().QueueNotice(text);
    }

    [ClientRpc]
    private void RpcEnableDreamZone(bool value, int index)
    {
        dreamZones[index].gameObject.SetActive(value);
    }

    [Server] public void ServerPlayerLeft(uint id)
    {
        if (currentState == SleepState.Dreaming) EndDream(false);
        else if (currentBed != null) { currentBed.ServerClearOccupant(); currentBed = null; }
        SleepingPlayer = null; currentState = SleepState.Lobby; readyPlayers.Clear();
        foreach(var p in FindObjectsOfType<PlayerSetup>()) { p.IsReady=false; p.ShowReadyUI(false); }
    }
    public void RefreshReadyUI()
    {
        if (!isServer) return;
        var players = FindObjectsOfType<PlayerSetup>();
        foreach (var p in players)
            p.ShowReadyUI(currentState == SleepState.WaitingForReady);
    }

    public bool IsPlayerDreaming(PlayerSetup player)
    {
        return currentState == SleepState.Dreaming && SleepingPlayer == player;
    }
}