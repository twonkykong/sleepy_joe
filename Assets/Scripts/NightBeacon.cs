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
    const string SessionRequest = "SleepyJoe/2?";
    const string SessionPrefix = "SleepyJoe/2!";
    readonly string session = Guid.NewGuid().ToString("N");
    readonly Dictionary<string,string> addresses = new Dictionary<string,string>();
    readonly HashSet<string> identified = new HashSet<string>();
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
        addresses.Clear();
        identified.Clear();
        if (socket == null || host) return;
        // Keep discovery compatible with hosts using the original protocol.
        Send(SessionRequest, new IPEndPoint(IPAddress.Broadcast, Port));
        Send(SessionRequest, new IPEndPoint(IPAddress.Loopback, Port));
        Send(Request, new IPEndPoint(IPAddress.Broadcast, Port));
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
                    if ((msg == Request || msg == SessionRequest) && NetworkServer.active && NightJournal.Active?.visible == true)
                    {
                        string header = msg == SessionRequest ? SessionPrefix + session : Prefix;
                        Send(header + NetworkServer.connections.Count + "  " + NightJournal.Active.title, peer);
                    }
                }
                else if (peer.Port == Port) changed |= Record(msg, peer.Address);
            }
        }
        catch (SocketException) { }
        return changed;
    }

    bool Record(string msg, IPAddress peer)
    {
        string address = peer.ToString();
        string id = null;
        string value;
        if (msg.StartsWith(SessionPrefix, StringComparison.Ordinal))
        {
            if (msg.Length < SessionPrefix.Length + 36) return false;
            id = msg.Substring(SessionPrefix.Length, 32);
            if (!Guid.TryParseExact(id, "N", out _)) return false;
            value = msg.Substring(SessionPrefix.Length + 32);
        }
        else if (msg.StartsWith(Prefix, StringComparison.Ordinal) && !identified.Contains(address))
            value = msg.Substring(Prefix.Length);
        else return false;

        if (value.Length < 4 || value.Length > 32 || value.Contains("\n")) return false;
        string caption = value.Substring(3) + "    " + value[0] + "/2";
        bool changed = false;
        if (id != null && addresses.TryGetValue(id, out var previous) && previous != address)
        {
            // One host may answer through loopback, Ethernet and Wi-Fi.
            if (IPAddress.IsLoopback(peer))
                changed = Rooms.Remove(previous);
            else
            {
                if (identified.Count < 128) identified.Add(address);
                changed = Rooms.Remove(address);
                address = previous;
            }
        }
        if (Rooms.Count >= 32 && !Rooms.ContainsKey(address)) return changed;
        if (id != null)
        {
            identified.Add(address);
            addresses[id] = address;
        }
        if (Rooms.TryGetValue(address, out var old) && old == caption) return changed;
        Rooms[address] = caption;
        return true;
    }

    public void Dispose() { socket?.Close(); socket = null; }
}
