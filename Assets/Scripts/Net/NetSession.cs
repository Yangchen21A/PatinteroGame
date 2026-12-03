using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Sockets;
using UnityEngine;

/// <summary>
/// Online 2-player mode over the local network (two phones on the same Wi-Fi or hotspot). No server,
/// no account and no internet: the phones talk directly with small UDP messages.
///
///  - HOST (player 1, the RUNNER) runs the real game. It announces itself on the network once a second,
///    accepts one player, applies that player's tagger input and sends the game state ~30 times a second.
///  - CLIENT (player 2, the TAGGER) finds hosts from the announcements (or connects by typing the host's
///    address), sends its left/right input ~30 times a second and draws the state it receives.
///
/// Privacy / security: only the host's nickname, positions, score and input are sent, and only on the
/// local network. Messages are not encrypted; anyone on the same network could see them (acceptable for
/// a casual local game, documented as a known limitation).
/// </summary>
public class NetSession : MonoBehaviour
{
    public const int HostPort = 47777;   // the host listens here (join, input, requests)
    public const int ClientPort = 47778; // clients listen here (announcements, state)
    private const byte Magic0 = (byte)'P', Magic1 = (byte)'T', ProtocolVersion = 1;
    private const float SendInterval = 1f / 30f;
    private const float AnnounceInterval = 1f;
    private const float TimeoutSeconds = 5f;
    private const float ConnectTimeout = 8f;

    public enum Role { None, Host, Client }
    private enum Msg : byte { Announce = 1, Join = 2, Welcome = 3, Input = 4, State = 5, Leave = 6, PauseRequest = 7, ResumeRequest = 8, Full = 9 }

    /// <summary>Game state sent from the host to the client.</summary>
    public class Snapshot
    {
        public int seq;
        public byte state;
        public int score, lives, pointsToWin;
        public bool headingUp;
        public float runSeconds;
        public bool playerVisible = true;
        public Vector2 player;
        public bool botActive;
        public Vector2 bot;
        public Vector2[] taggers = new Vector2[0];
        public int p2Index = -1;
        public string flash = "";
    }

    public class FoundHost
    {
        public string name;
        public IPEndPoint endPoint;
        public float lastSeen;
    }

    public static NetSession Instance { get; private set; }

    public Role CurrentRole { get; private set; } = Role.None;
    public bool Connected { get; private set; }
    public bool Connecting { get; private set; }
    /// <summary>Short status line for the UI.</summary>
    public string Status { get; private set; } = "";
    /// <summary>Why the last session ended (shown on the main menu), or null.</summary>
    public string EndReason { get; private set; }
    public string LocalAddress { get; private set; } = "";
    public readonly List<FoundHost> Hosts = new List<FoundHost>();

    // Host side
    public float RemoteInput { get; private set; }
    public bool PauseRequested { get; set; }
    public bool ResumeRequested { get; set; }

    // Client side
    public Snapshot Latest { get; private set; }
    public float LocalInput { get; set; }

    private UdpClient udp;
    private IPEndPoint peer;
    private string hostName = "";
    private float lastHeard, nextSend, nextAnnounce, nextJoin, connectStarted;
    private int sendSeq, lastSeq = -1;
    private readonly MemoryStream outStream = new MemoryStream(512);
    private BinaryWriter writer;

    private void Awake()
    {
        Instance = this;
        writer = new BinaryWriter(outStream);
    }

    private void OnDestroy()
    {
        Stop(null);
        if (Instance == this) Instance = null;
    }

    private void OnApplicationQuit() => Stop(null);

    // ---------------- Starting / stopping ----------------

    /// <summary>Player 1: open a game for player 2 to join.</summary>
    public bool StartHost(string displayName)
    {
        Stop(null);
        if (!Open(HostPort)) return false;
        CurrentRole = Role.Host;
        hostName = string.IsNullOrEmpty(displayName) ? "Runner" : displayName;
        LocalAddress = LocalIPv4();
        Status = "Waiting for player 2 to join...";
        EndReason = null;
        nextAnnounce = 0f;
        return true;
    }

    /// <summary>Player 2: listen for hosts on the network.</summary>
    public bool StartBrowsing()
    {
        Stop(null);
        if (!Open(ClientPort)) return false;
        CurrentRole = Role.Client;
        LocalAddress = LocalIPv4();
        Hosts.Clear();
        Status = "Looking for games on this Wi-Fi...";
        EndReason = null;
        return true;
    }

    /// <summary>Player 2: join a host (found in the list or typed in).</summary>
    public void Connect(IPEndPoint host)
    {
        if (CurrentRole != Role.Client || host == null) return;
        peer = new IPEndPoint(host.Address, HostPort);
        Connecting = true;
        Connected = false;
        connectStarted = Time.unscaledTime;
        nextJoin = 0f;
        Status = $"Connecting to {peer.Address}...";
    }

    public static bool TryParseAddress(string text, out IPEndPoint endPoint)
    {
        endPoint = null;
        if (string.IsNullOrWhiteSpace(text) || !IPAddress.TryParse(text.Trim(), out IPAddress ip) ||
            ip.AddressFamily != AddressFamily.InterNetwork) return false;
        endPoint = new IPEndPoint(ip, HostPort);
        return true;
    }

    /// <summary>Leaves / closes the session. reason (if any) is shown to this player on the menu.</summary>
    public void Stop(string reason)
    {
        if (udp != null)
        {
            if (Connected && peer != null) { SendSimple(Msg.Leave); SendSimple(Msg.Leave); } // twice: UDP may drop one
            try { udp.Close(); } catch { /* already closed */ }
        }
        udp = null;
        peer = null;
        Connected = Connecting = false;
        CurrentRole = Role.None;
        RemoteInput = 0f;
        PauseRequested = ResumeRequested = false;
        Latest = null;
        lastSeq = -1;
        Hosts.Clear();
        if (reason != null) EndReason = reason;
        Status = "";
    }

    public void ClearEndReason() => EndReason = null;

    private bool Open(int port)
    {
        try
        {
            udp = new UdpClient(AddressFamily.InterNetwork);
            udp.Client.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true);
            udp.Client.Bind(new IPEndPoint(IPAddress.Any, port));
            udp.EnableBroadcast = true;
            // Windows: stop "connection reset" errors when the other side has gone (ICMP port unreachable).
            try { udp.Client.IOControl(-1744830452, new byte[] { 0 }, null); } catch { /* not Windows */ }
            return true;
        }
        catch (Exception e)
        {
            Debug.LogWarning("NetSession: could not open port " + port + ": " + e.Message);
            Status = "Network not available (is Wi-Fi on? is another copy of the game open?)";
            udp = null;
            return false;
        }
    }

    // ---------------- Loop ----------------

    private void Update()
    {
        if (udp == null) return;
        Receive();

        float now = Time.unscaledTime;
        if (CurrentRole == Role.Host)
        {
            if (!Connected && now >= nextAnnounce)
            {
                nextAnnounce = now + AnnounceInterval;
                SendAnnounce();
            }
        }
        else if (CurrentRole == Role.Client)
        {
            if (Connecting && now >= nextJoin)
            {
                nextJoin = now + 0.5f;
                SendSimple(Msg.Join);
                if (now - connectStarted > ConnectTimeout)
                {
                    Connecting = false;
                    Status = "Could not reach that game. Check that both phones are on the same Wi-Fi.";
                }
            }
            if (Connected && now >= nextSend)
            {
                nextSend = now + SendInterval;
                SendInput();
            }
            Hosts.RemoveAll(h => now - h.lastSeen > 4f);
        }

        if (Connected && now - lastHeard > TimeoutSeconds)
            Stop(CurrentRole == Role.Host ? "Lost the connection to player 2." : "Lost the connection to the runner's phone.");
    }

    /// <summary>Host: sends the state if it's time (called by GameManager every frame).</summary>
    public void SendStateIfDue(Snapshot s)
    {
        if (CurrentRole != Role.Host || !Connected || Time.unscaledTime < nextSend) return;
        nextSend = Time.unscaledTime + SendInterval;
        s.seq = ++sendSeq;
        Begin(Msg.State);
        writer.Write(s.seq);
        writer.Write(s.state);
        writer.Write(s.score);
        writer.Write(s.lives);
        writer.Write(s.pointsToWin);
        writer.Write(s.headingUp);
        writer.Write(s.runSeconds);
        writer.Write(s.playerVisible);
        writer.Write(s.player.x); writer.Write(s.player.y);
        writer.Write(s.botActive);
        writer.Write(s.bot.x); writer.Write(s.bot.y);
        writer.Write((byte)s.taggers.Length);
        foreach (var t in s.taggers) { writer.Write(t.x); writer.Write(t.y); }
        writer.Write((sbyte)s.p2Index);
        string flash = s.flash ?? "";
        writer.Write(flash.Length > 80 ? flash.Substring(0, 80) : flash);
        SendTo(peer);
    }

    public void RequestPause() { if (CurrentRole == Role.Client && Connected) SendSimple(Msg.PauseRequest); }
    public void RequestResume() { if (CurrentRole == Role.Client && Connected) SendSimple(Msg.ResumeRequest); }

    // ---------------- Receiving ----------------

    private void Receive()
    {
        int guard = 0;
        while (udp != null && udp.Available > 0 && guard++ < 64)
        {
            IPEndPoint from = null;
            byte[] data;
            try { data = udp.Receive(ref from); }
            catch (SocketException) { break; }
            catch (ObjectDisposedException) { return; }
            try { Handle(data, from); }
            catch (Exception e) { Debug.LogWarning("NetSession: bad message ignored: " + e.Message); }
        }
    }

    private void Handle(byte[] data, IPEndPoint from)
    {
        if (data.Length < 4 || data[0] != Magic0 || data[1] != Magic1 || data[2] != ProtocolVersion) return;
        var msg = (Msg)data[3];
        using (var reader = new BinaryReader(new MemoryStream(data, 4, data.Length - 4)))
        {
            if (CurrentRole == Role.Host) HandleAsHost(msg, reader, from);
            else if (CurrentRole == Role.Client) HandleAsClient(msg, reader, from);
        }
    }

    private void HandleAsHost(Msg msg, BinaryReader r, IPEndPoint from)
    {
        bool fromPeer = peer != null && peer.Equals(from);
        switch (msg)
        {
            case Msg.Join:
                if (Connected && !fromPeer) { SendSimpleTo(Msg.Full, from); return; }
                peer = from;
                if (!Connected) Status = "Player 2 joined!";
                Connected = true;
                lastHeard = Time.unscaledTime;
                SendSimple(Msg.Welcome);
                break;
            case Msg.Input:
                if (!fromPeer) return;
                lastHeard = Time.unscaledTime;
                RemoteInput = Mathf.Clamp(r.ReadSingle(), -1f, 1f);
                break;
            case Msg.PauseRequest: if (fromPeer) { PauseRequested = true; lastHeard = Time.unscaledTime; } break;
            case Msg.ResumeRequest: if (fromPeer) { ResumeRequested = true; lastHeard = Time.unscaledTime; } break;
            case Msg.Leave: if (fromPeer) Stop("Player 2 left the game."); break;
        }
    }

    private void HandleAsClient(Msg msg, BinaryReader r, IPEndPoint from)
    {
        bool fromPeer = peer != null && peer.Address.Equals(from.Address) && from.Port == HostPort;
        switch (msg)
        {
            case Msg.Announce:
            {
                string name = r.ReadString();
                if (name.Length > 16) name = name.Substring(0, 16);
                var ep = new IPEndPoint(from.Address, HostPort);
                var found = Hosts.Find(h => h.endPoint.Equals(ep));
                if (found == null) Hosts.Add(found = new FoundHost { endPoint = ep });
                found.name = name;
                found.lastSeen = Time.unscaledTime;
                break;
            }
            case Msg.Welcome:
                if (!fromPeer || !Connecting) return;
                Connecting = false;
                Connected = true;
                lastHeard = Time.unscaledTime;
                Status = "Connected!";
                break;
            case Msg.Full:
                if (!fromPeer) return;
                Connecting = false;
                Status = "That game already has 2 players.";
                break;
            case Msg.State:
                if (!fromPeer || !Connected) return;
                lastHeard = Time.unscaledTime;
                ReadState(r);
                break;
            case Msg.Leave:
                if (fromPeer && Connected) Stop("The runner left the game.");
                break;
        }
    }

    private void ReadState(BinaryReader r)
    {
        var s = new Snapshot { seq = r.ReadInt32() };
        if (s.seq <= lastSeq) return; // old / duplicated packet
        s.state = r.ReadByte();
        s.score = r.ReadInt32();
        s.lives = r.ReadInt32();
        s.pointsToWin = r.ReadInt32();
        s.headingUp = r.ReadBoolean();
        s.runSeconds = r.ReadSingle();
        s.playerVisible = r.ReadBoolean();
        s.player = new Vector2(r.ReadSingle(), r.ReadSingle());
        s.botActive = r.ReadBoolean();
        s.bot = new Vector2(r.ReadSingle(), r.ReadSingle());
        int n = r.ReadByte();
        s.taggers = new Vector2[n];
        for (int i = 0; i < n; i++) s.taggers[i] = new Vector2(r.ReadSingle(), r.ReadSingle());
        s.p2Index = r.ReadSByte();
        s.flash = r.ReadString();
        lastSeq = s.seq;
        Latest = s;
    }

    // ---------------- Sending ----------------

    private void Begin(Msg msg)
    {
        outStream.SetLength(0);
        writer.Write(Magic0); writer.Write(Magic1); writer.Write(ProtocolVersion); writer.Write((byte)msg);
    }

    private void SendTo(IPEndPoint to)
    {
        if (udp == null || to == null) return;
        writer.Flush();
        try { udp.Send(outStream.GetBuffer(), (int)outStream.Length, to); }
        catch (Exception e) { Debug.LogWarning("NetSession: send failed: " + e.Message); }
    }

    private void SendSimple(Msg msg) => SendSimpleTo(msg, peer);

    private void SendSimpleTo(Msg msg, IPEndPoint to)
    {
        Begin(msg);
        SendTo(to);
    }

    private void SendInput()
    {
        Begin(Msg.Input);
        writer.Write(Mathf.Clamp(LocalInput, -1f, 1f));
        SendTo(peer);
    }

    private void SendAnnounce()
    {
        Begin(Msg.Announce);
        writer.Write(hostName);
        SendTo(new IPEndPoint(IPAddress.Broadcast, ClientPort));
        // Some routers drop 255.255.255.255; also try the usual /24 subnet broadcast address.
        if (IPAddress.TryParse(LocalAddress, out IPAddress local))
        {
            byte[] b = local.GetAddressBytes();
            b[3] = 255;
            SendTo(new IPEndPoint(new IPAddress(b), ClientPort));
        }
    }

    /// <summary>This device's address on the local network (shown so player 2 can type it in).</summary>
    public static string LocalIPv4()
    {
        try
        {
            // No packet is sent: "connecting" a UDP socket only picks the outgoing interface.
            using (var s = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp))
            {
                s.Connect("10.255.255.255", 1);
                var ep = s.LocalEndPoint as IPEndPoint;
                if (ep != null && !IPAddress.IsLoopback(ep.Address) && !ep.Address.Equals(IPAddress.Any)) return ep.Address.ToString();
            }
        }
        catch { /* no route */ }
        try
        {
            foreach (var a in Dns.GetHostEntry(Dns.GetHostName()).AddressList)
                if (a.AddressFamily == AddressFamily.InterNetwork && !IPAddress.IsLoopback(a)) return a.ToString();
        }
        catch { /* no DNS */ }
        return "unknown";
    }
}
