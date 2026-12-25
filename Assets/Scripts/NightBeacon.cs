using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using System.Text;
using Mirror;
using UnityEngine;

// LAN discovery only. Gameplay stays on the project's existing KCP port.
public sealed class NightBeacon : IDisposable
{
    const int Port = 48732;
    const string Request = "SleepyJoe/1?";
    const string Prefix = "SleepyJoe/1!";
    readonly bool host;
    UdpClient socket;
    float next;
    public readonly Dictionary<string,string> Rooms = new Dictionary<string,string>();
    public bool Available => socket != null;

    public NightBeacon(bool server)
    {
        host = server;
        try
        {
            socket = new UdpClient(server ? Port : 0);
            socket.EnableBroadcast = true;
            socket.Client.Blocking = false;
        }
        catch (Exception e) { Debug.LogWarning(e.Message); Dispose(); }
    }

    public void Search()
    {
        Rooms.Clear();
        if (socket == null || host) return;
        Send(Request, new IPEndPoint(IPAddress.Broadcast, Port));
        Send(Request, new IPEndPoint(IPAddress.Loopback, Port));
    }

    void Send(string value, IPEndPoint address)
    {
        var bytes = Encoding.UTF8.GetBytes(value);
        try { socket.Send(bytes, bytes.Length, address); }
        catch (SocketException e) { Debug.LogWarning(e.Message); }
    }

    public bool Poll()
    {
        if (socket == null || Time.unscaledTime < next) return false;
        next = Time.unscaledTime + .12f;
        bool changed = false;
        try
        {
            for (int i = 0; i < 10 && socket.Available > 0; i++)
            {
                IPEndPoint peer = null;
                var data = socket.Receive(ref peer);
                if (data.Length > 180) continue;
                string msg = Encoding.UTF8.GetString(data);
                if (host)
                {
                    if (msg == Request && NetworkServer.active && NightJournal.Active?.visible == true)
                        Send(Prefix + NetworkServer.connections.Count + "  " + NightJournal.Active.title, peer);
                }
                else if (msg.StartsWith(Prefix, StringComparison.Ordinal) && Rooms.Count < 32)
                {
                    string value = msg.Substring(Prefix.Length);
                    if (value.Length < 4 || value.Length > 32 || value.Contains("\n")) continue;
                    Rooms[peer.Address.ToString()] = value.Substring(3) + "    " + value[0] + "/2";
                    changed = true;
                }
            }
        }
        catch (SocketException) { }
        return changed;
    }

    public void Dispose() { socket?.Close(); socket = null; }
}
