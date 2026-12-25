using UnityEngine;
using Mirror;
using DG.Tweening;
using UnityEngine.UI;
using System.Linq;

public class CustomNetworkManager : NetworkManager
{
    public Image iris, blackout;
    Sequence curtain;
    public bool ChangingScene {get; private set;}

    public override void Start()
    {
        base.Start();
        if(singleton==this && blackout) Reveal();
    }

    public void FadeToScene(System.Action begin, float duration)
    {
        if(ChangingScene)return;
        if(!blackout){begin();return;}
        ChangingScene=true;
        curtain?.Kill();
        blackout.transform.parent.gameObject.SetActive(true);
        curtain=DOTween.Sequence().SetUpdate(true).SetLink(gameObject);
        curtain.Append(iris.DOFade(1,duration*.72f).SetEase(Ease.InSine));
        curtain.Insert(duration*.28f,blackout.DOFade(1,duration*.72f).SetEase(Ease.InQuad));
        curtain.AppendInterval(.08f).AppendCallback(()=>begin());
        // Restore access to cancellation if connection takes longer than the transition.
        curtain.AppendInterval(1.2f).AppendCallback(()=>{if(ChangingScene) Reveal();});
    }

    public void Reveal()
    {
        if(!blackout)return;
        ChangingScene=false;
        curtain?.Kill();
        blackout.transform.parent.gameObject.SetActive(true);
        curtain=DOTween.Sequence().SetUpdate(true).SetLink(gameObject);
        curtain.AppendInterval(.12f).Append(blackout.DOFade(0,.52f));
        curtain.Join(iris.DOFade(0,.78f)).OnComplete(()=>blackout.transform.parent.gameObject.SetActive(false));
    }

    public override void OnServerSceneChanged(string sceneName)
    {
        base.OnServerSceneChanged(sceneName);
        if(ChangingScene) Reveal();
    }

    public override void OnClientSceneChanged()
    {
        base.OnClientSceneChanged();
        if(ChangingScene) Reveal();
    }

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