using System;
using System.Collections;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using Mirror;
using UnityEngine;

// Optional room password for trusted LAN play. Never persist or broadcast it.
public sealed class NightGate : NetworkAuthenticator
{
    public static string Password = "";
    public static string Error = "";
    public struct Challenge : NetworkMessage { public byte[] nonce; }
    public struct Answer : NetworkMessage { public byte[] proof; public string nickname; }
    public struct Result : NetworkMessage { public bool ok; }
    readonly Dictionary<NetworkConnectionToClient,byte[]> pending = new Dictionary<NetworkConnectionToClient,byte[]>();

    public override void OnStartServer() => NetworkServer.RegisterHandler<Answer>(Check, false);
    public override void OnStopServer()
    {
        NetworkServer.UnregisterHandler<Answer>();
        pending.Clear();
        StopAllCoroutines();
    }

    public override void OnStartClient()
    {
        Error = "";
        NetworkClient.RegisterHandler<Challenge>(Reply,false);
        NetworkClient.RegisterHandler<Result>(Finish,false);
    }

    public override void OnStopClient()
    {
        NetworkClient.UnregisterHandler<Challenge>();
        NetworkClient.UnregisterHandler<Result>();
    }

    public override void OnServerAuthenticate(NetworkConnectionToClient conn)
    {
        byte[] nonce = new byte[32];
        using (var rng = RandomNumberGenerator.Create()) rng.GetBytes(nonce);
        pending[conn] = nonce;
        conn.Send(new Challenge { nonce = nonce });
        StartCoroutine(Timeout(conn));
    }

    IEnumerator Timeout(NetworkConnectionToClient conn)
    {
        yield return new WaitForSecondsRealtime(10);
        if (pending.Remove(conn)) ServerReject(conn);
    }

    public override void OnClientAuthenticate() { }

    static byte[] Proof(byte[] nonce)
    {
        using (var mac = new HMACSHA256(Encoding.UTF8.GetBytes("SJ1:" + Password)))
            return mac.ComputeHash(nonce);
    }

    void Reply(Challenge c)
    {
        if (c.nonce == null || c.nonce.Length != 32) { ClientReject(); return; }
        NetworkClient.Send(new Answer {proof = Proof(c.nonce), nickname = NightJournal.Name});
    }

    void Check(NetworkConnectionToClient conn, Answer a)
    {
        if (!pending.TryGetValue(conn,out var nonce)) return;
        pending.Remove(conn);
        var expected = Proof(nonce);
        int diff = 0;
        if (a.proof == null || a.proof.Length != expected.Length) diff=1;
        else for (int i=0;i<expected.Length;i++) diff |= expected[i]^a.proof[i];
        conn.Send(new Result {ok=diff==0});
        if (diff!=0) { StartCoroutine(RejectAfterSend(conn)); return; }
        conn.authenticationData = string.IsNullOrWhiteSpace(a.nickname) || a.nickname.Length>18 ? "Player" : a.nickname;
        ServerAccept(conn);
    }

    IEnumerator RejectAfterSend(NetworkConnectionToClient conn)
    {
        yield return new WaitForSecondsRealtime(.35f);
        ServerReject(conn);
    }

    void Finish(Result r)
    {
        if (r.ok) ClientAccept();
        else { Error="Неверный пароль"; ClientReject(); }
    }
}
