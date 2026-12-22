using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

namespace BubbleDefense;

public enum Phase { Connecting, Lobby, Playing, Over }

/// <summary>
/// One co-op game, as host or guest. It lives under the tree's root, so it carries on between the Home
/// screen and the yard.
///
/// The host puts everyone's actions in order, stamps each with the tick it takes effect on, and ten times a
/// second sends a turn: "these actions, and you may now play up to this tick". No phone plays past the last
/// turn it has. All of the match so far is therefore just the list of actions and the latest tick, which is
/// what a returning phone is sent, and what the host saves to resume.
/// </summary>
public partial class Session : Node
{
	/// <summary>A player silent this long is treated as gone, and the match waits for them.</summary>
	const double SilentAfter = 4.0;
	const float WaitSeconds = 15f;

	public static Session? Current { get; private set; }

	public bool IsHost { get; private set; }
	public int MySeat { get; private set; } = -1;
	public Phase Phase { get; private set; } = Phase.Connecting;
	public Setup Setup { get; private set; } = new();
	/// <summary>Every action of the match, in the order it happens.</summary>
	public readonly List<Act> Log = new();
	/// <summary>The match may be played up to this tick.</summary>
	public long End { get; private set; }
	/// <summary>1, or 2 while the host has 2x on.</summary>
	public int Speed { get; private set; } = 1;
	/// <summary>The player the match is waiting for, and the seconds left of the wait.</summary>
	public string WaitingFor { get; private set; } = "";
	public int WaitLeft { get; private set; }
	/// <summary>A guest has lost the host and is trying to get back.</summary>
	public bool Offline { get; private set; }
	/// <summary>Two phones disagreed about the match.</summary>
	public bool OutOfStep { get; private set; }
	public string HostAddress { get; private set; } = "";
	/// <summary>Why the game ended, once it has.</summary>
	public string Why { get; private set; } = "";
	/// <summary>Set by the yard once it has played up to <see cref="End"/>; the host starts no turns before.</summary>
	public bool BattleReady;

	public event Action? Changed;
	/// <summary>The match starts, or this phone has been let back into it: open the yard.</summary>
	public event Action? Started;
	public event Action<string>? Ended;

	sealed class Link
	{
		public ENetPacketPeer Peer = null!;
		public int Seat = -1;
		public double Heard;
	}

	ENetConnection? _enet;
	ENetPacketPeer? _server;
	readonly List<Link> _links = new();
	readonly string[] _tokens = new string[Net.MaxSeats];
	readonly Vector2[] _screens = new Vector2[Net.MaxSeats];
	readonly string[] _owned = new string[Net.MaxSeats];
	readonly int[] _lastN = new int[Net.MaxSeats];
	/// <summary>Seats whose player has dropped and not come back.</summary>
	readonly bool[] _gone = new bool[Net.MaxSeats];
	readonly List<Act> _pending = new(), _unacked = new();
	readonly Dictionary<long, ulong> _hashes = new();
	readonly List<(long tick, ulong hash)> _claims = new();
	PacketPeerUdp? _beacon;
	Browser? _search;
	FileAccess? _file;
	int _n, _waitSeat = -1;
	float _waitTime;
	double _now, _turnClock, _beat, _heard, _retryIn, _retryStep = 1, _linger = -1;
	long _hashTick;
	ulong _hash;
	string _game = "", _name = "Player", _hero = "";
	string[] _mods = Array.Empty<string>();
	bool _ready, _joinedOnce, _startedSent;
	Vector2 _screen;

	// ------------------------------------------------------------ opening

	static Session Make(Node from, bool host, Vector2 screen)
	{
		Current?.Close(leaving: false);
		var s = new Session { Name = "Session", IsHost = host, ProcessMode = ProcessModeEnum.Always, _screen = screen };
		s._name = CoopStore.Name;
		Current = s;
		from.GetTree().Root.CallDeferred(Node.MethodName.AddChild, s);
		return s;
	}

	/// <summary>Opens a lobby. Null when this device cannot listen, most likely because another copy already is.</summary>
	public static Session? Host(Node from, string map, string mode, Vector2 screen, string hero, string[] mods, string owned)
	{
		var s = Make(from, true, screen);
		if (!s.Listen()) { s.Close(leaving: false); return null; }
		CoopStore.Forget();
		s._game = Guid.NewGuid().ToString("N").Substring(0, 12);
		(s.MySeat, s.Phase) = (0, Phase.Lobby);
		s.Setup = new Setup { Map = map, Mode = mode };
		s.Setup.Seats[0] = new SeatInfo { Used = true, Name = s._name, Hero = hero, Mods = mods, Ready = true };
		(s._tokens[0], s._screens[0], s._owned[0]) = (CoopStore.Token, screen, owned);
		return s;
	}

	/// <summary>Carries on the match this device was hosting when the app was closed.</summary>
	public static Session? Resume(Node from, Vector2 screen)
	{
		if (!CoopStore.Hosting) return null;
		var lines = FileAccess.GetFileAsString(CoopStore.MatchPath).Split('\n', StringSplitOptions.RemoveEmptyEntries);
		var header = lines.Length > 0 ? Net.Unpack(lines[0].ToUtf8Buffer()) : null;
		if (header?.Setup == null || header.Tokens == null || header.Game == null) return null;
		var s = Make(from, true, screen);
		if (!s.Listen()) { s.Close(leaving: false); return null; }
		(s._game, s.Setup, s.MySeat, s.Phase) = (header.Game, header.Setup, 0, Phase.Playing);
		Array.Copy(header.Tokens, s._tokens, Net.MaxSeats);
		foreach (var line in lines.Skip(1))
		{
			// The last line may be half written if the app was killed.
			if (Net.Unpack(line.ToUtf8Buffer()) is not { K: "turn" } turn) continue;
			if (turn.Acts != null) s.Log.AddRange(turn.Acts);
			s.End = Math.Max(s.End, turn.End);
		}
		// A guest can be a moment further on than the file. Going past every phone keeps new actions ahead of all.
		s.End += 120;
		foreach (var act in s.Log) s._lastN[act.Seat] = Math.Max(s._lastN[act.Seat], act.N);
		s._n = s._lastN[0];
		s._file = FileAccess.Open(CoopStore.MatchPath, FileAccess.ModeFlags.ReadWrite);
		s._file?.SeekEnd();
		s._file?.StoreString("\n");
		// Everyone else is away until they find the host again.
		for (int i = 1; i < Net.MaxSeats; i++)
			if (s.Setup.Seats[i].Used && !s.Left(i)) s.Drop(i, wait: false);
		Callable.From(() => s.Started?.Invoke()).CallDeferred();
		return s;
	}

	public static Session Join(Node from, string address, Vector2 screen, string hero, string[] mods, string owned)
	{
		var s = Make(from, false, screen);
		(s.HostAddress, s._hero, s._mods, s._ownedMine) = (address, hero, mods, owned);
		s.Connect();
		return s;
	}

	/// <summary>Goes back into the match this device was in when the app was closed.</summary>
	public static Session? Rejoin(Node from, Vector2 screen, string hero, string[] mods, string owned)
	{
		if (CoopStore.Game == "" || CoopStore.Address == "") return null;
		var s = Make(from, false, screen);
		(s.HostAddress, s._game, s._joinedOnce) = (CoopStore.Address, CoopStore.Game, true);
		(s._hero, s._mods, s._ownedMine) = (hero, mods, owned);
		s.Offline = true;
		s.Connect();
		return s;
	}

	string _ownedMine = "";

	bool Listen()
	{
		_enet = new ENetConnection();
		if (_enet.CreateHostBound(Net.Arg("--bind") ?? "*", Net.Port, 8) != Error.Ok) { _enet = null; return false; }
		_beacon = new PacketPeerUdp();
		_beacon.SetBroadcastEnabled(true);
		return true;
	}

	void Connect()
	{
		_enet?.Destroy();
		_enet = new ENetConnection();
		_server = null;
		if (_enet.CreateHost(1) != Error.Ok) { _enet = null; return; }
		_server = _enet.ConnectToHost(HostAddress, Net.Port);
		_server?.SetTimeout(32, 4000, 8000);
		_heard = _now;
	}

	// ------------------------------------------------------------ the lobby

	// A leave still waiting for its turn counts: a quick rejoin must not slip in ahead of it.
	bool Left(int seat) => Log.Concat(_pending).Any(a => a.Seat == seat && a.T == "leave");

	bool Taken(string hero, int except) => Enumerable.Range(0, Net.MaxSeats).Any(i => i != except && Setup.Seats[i].Used && Setup.Seats[i].Hero == hero);

	/// <summary>Chooses this player's hero, or says they are ready. The host settles two picks of one hero.</summary>
	public void Pick(string hero, string[] mods, bool ready)
	{
		(_hero, _mods, _ready) = (hero, mods, ready);
		if (IsHost) Seat(0, hero, mods, true);
		else Send(new Msg { K = "pick", Hero = hero, Mods = mods, Ready = ready });
	}

	void Seat(int seat, string hero, string[] mods, bool ready)
	{
		var info = Setup.Seats[seat];
		if (hero == "" || !Taken(hero, seat)) (info.Hero, info.Mods) = (hero, mods);
		info.Ready = ready;
		Tell();
	}

	/// <summary>A hero no one else has, out of those a player owns.</summary>
	string FreeHero(string wanted, int seat)
		=> wanted != "" && !Taken(wanted, seat) ? wanted
			: (_owned[seat] ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault(h => !Taken(h, seat)) ?? "";

	/// <summary>Sends the lobby to everyone and redraws our own.</summary>
	void Tell()
	{
		if (IsHost && Phase == Phase.Lobby) Broadcast(new Msg { K = "lobby", Setup = Setup });
		Changed?.Invoke();
	}

	/// <summary>The host sets the map and mode.</summary>
	public void Choose(string map, string mode)
	{
		if (!IsHost || Phase != Phase.Lobby) return;
		(Setup.Map, Setup.Mode) = (map, mode);
		Tell();
	}

	public bool CanStart => IsHost && Phase == Phase.Lobby && Setup.Seats.All(s => !s.Used || s.Ready);

	public void Start()
	{
		if (!CanStart) return;
		Setup.TimePack = Save.TimePack;
		var area = new Area();
		for (int i = 0; i < Net.MaxSeats; i++)
			// Only the host's screen has the pause and 2x buttons.
			if (Setup.Seats[i].Used) area.Cover(_screens[i] == Vector2.Zero ? _screen : _screens[i], Setup.TimePack && i == 0);
		Setup.Area = area;
		Phase = Phase.Playing;
		_file = FileAccess.Open(CoopStore.MatchPath, FileAccess.ModeFlags.Write);
		_file?.StoreLine(Text(new Msg { K = "header", Game = _game, Setup = Setup, Tokens = _tokens.Select(t => t ?? "").ToArray() }));
		_file?.Flush();
		CoopStore.Hosting = true;
		Broadcast(new Msg { K = "start", Setup = Setup });
		Started?.Invoke();
	}

	static string Text(Msg m) => System.Text.Encoding.UTF8.GetString(Net.Pack(m));

	// ------------------------------------------------------------ during the match

	/// <summary>This player does something. It happens when the host has put it into a turn.</summary>
	public void Send(Act act)
	{
		act.Seat = MySeat;
		act.N = ++_n;
		if (IsHost) { _lastN[0] = act.N; _pending.Add(act); return; }
		_unacked.Add(act);
		Send(new Msg { K = "act", Act = act });
	}

	/// <summary>The host stops waiting for a dropped player.</summary>
	public void CarryOn() => _waitSeat = -1;

	/// <summary>The yard's fingerprint of the match at a tick, to be compared between phones.</summary>
	public void Report(long tick, ulong hash)
	{
		(_hashTick, _hash) = (tick, hash);
		if (!IsHost) return;
		_hashes[tick] = hash;
		CompareClaims();
	}

	void CompareClaims()
	{
		for (int i = _claims.Count - 1; i >= 0; i--)
		{
			if (!_hashes.TryGetValue(_claims[i].tick, out var mine)) continue;
			if (mine != _claims[i].hash && !OutOfStep)
			{
				OutOfStep = true;
				GD.PushWarning($"Out of step at tick {_claims[i].tick}");
				Broadcast(new Msg { K = "desync", Tick = _claims[i].tick });
				Changed?.Invoke();
			}
			_claims.RemoveAt(i);
		}
	}

	/// <summary>The match is won: there is nothing to come back to.</summary>
	public void Finished()
	{
		_file?.Close();
		_file = null;
		CoopStore.Forget();
	}

	/// <summary>
	/// Ends this phone's part. <paramref name="leaving"/> means on purpose: the host ends the game for
	/// everyone, a guest gives up the seat.
	/// </summary>
	public void Close(bool leaving)
	{
		if (Current == this) Current = null;
		if (Phase == Phase.Over) return;
		if (leaving)
		{
			if (IsHost) Broadcast(new Msg { K = "end", Why = "The host ended the game" });
			else if (Phase == Phase.Playing) Send(new Act { T = "leave" });
			else Send(new Msg { K = "bye" });
			Finished();
		}
		Phase = Phase.Over;
		_file?.Close();
		_file = null;
		_beacon?.Close();
		_search?.Close();
		// A moment for the goodbye to arrive before the link is dropped.
		_enet?.Flush();
		_linger = 0.6;
		if (!leaving) Shut();
	}

	void Shut()
	{
		foreach (var link in _links)
			if (link.Peer.IsActive()) link.Peer.PeerDisconnect();
		if (_server != null && _server.IsActive()) _server.PeerDisconnect();
		_enet?.Flush();
		_enet?.Destroy();
		_enet = null;
		QueueFree();
	}

	void End_(string why)
	{
		if (Phase == Phase.Over) return;
		Why = why;
		Close(leaving: false);
		Ended?.Invoke(why);
	}

	// ------------------------------------------------------------ sending

	static void Put(ENetPacketPeer peer, byte[] bytes) => peer.Send(0, bytes, (int)ENetPacketPeer.FlagReliable);


	void Send(Msg m)
	{
		if (_now < _stalled) return;
		if (_server != null && _server.GetState() == ENetPacketPeer.PeerState.Connected) Put(_server, Net.Pack(m));
	}

	void Broadcast(Msg m)
	{
		var bytes = Net.Pack(m);
		foreach (var link in _links)
			if (link.Seat >= 0 && link.Peer.GetState() == ENetPacketPeer.PeerState.Connected) Put(link.Peer, bytes);
	}

	// ------------------------------------------------------------ every frame

	public override void _Process(double delta)
	{
		_now += delta;
		if (_linger >= 0)
		{
			_enet?.Service();
			if ((_linger -= delta) < 0) Shut();
			return;
		}
		Service();
		if (Phase == Phase.Over) return;
		if (IsHost) HostFrame(delta);
		else GuestFrame(delta);
	}

	double _stalled;

	/// <summary>Dev only: hears and says nothing for a while, as when Wi-Fi drops.</summary>
	public void TestStall(double seconds) => _stalled = _now + seconds;

	void Service()
	{
		if (_now < _stalled) return;
		while (_enet != null && Phase != Phase.Over)
		{
			var result = _enet.Service();
			var type = (ENetConnection.EventType)result[0].AsInt32();
			if (type is ENetConnection.EventType.None or ENetConnection.EventType.Error) return;
			var peer = result[1].As<ENetPacketPeer>();
			switch (type)
			{
				case ENetConnection.EventType.Connect:
					if (!IsHost) { Hello(); break; }
					if (!Net.IsLocal(peer.GetRemoteAddress())) { peer.PeerDisconnectNow(); break; }
					peer.SetTimeout(32, 4000, 8000);
					_links.Add(new Link { Peer = peer, Heard = _now });
					break;
				case ENetConnection.EventType.Disconnect:
					if (IsHost) Lost(_links.Find(l => l.Peer == peer));
					else if (peer == _server) LostHost();
					break;
				case ENetConnection.EventType.Receive:
					var msg = Net.Unpack(peer.GetPacket());
					if (msg == null) break;
					if (IsHost) { if (_links.Find(l => l.Peer == peer) is { } link) FromGuest(link, msg); }
					else if (peer == _server) FromHost(msg);
					break;
			}
		}
	}

	// ------------------------------------------------------------ host

	void HostFrame(double delta)
	{
		_beat += delta;
		foreach (var link in _links.ToList())
			if (link.Seat >= 0 && _now - link.Heard > SilentAfter && !_gone[link.Seat])
			{
				if (Phase == Phase.Lobby) { link.Peer.PeerDisconnectNow(); Lost(link); }
				else Drop(link.Seat, wait: true);
			}
		if (_beat >= 1)
		{
			_beat = 0;
			Announce();
			if (Phase == Phase.Lobby) Broadcast(new Msg { K = "lobby", Setup = Setup });
		}
		// While the yard loads or catches up there are no turns, so something else says the host is alive.
		if (Phase == Phase.Playing && !BattleReady && _beat < delta) Broadcast(new Msg { K = "ping" });
		if (Phase != Phase.Playing || !BattleReady) return;

		// A hiccup is not made up for: the match simply waits.
		_turnClock = Math.Min(_turnClock + delta, 0.3);
		while (_turnClock >= 0.1)
		{
			_turnClock -= 0.1;
			Turn();
		}
	}

	void Turn()
	{
		if (_waitSeat >= 0 && ((_waitTime -= 0.1f) <= 0f || !_gone[_waitSeat])) _waitSeat = -1;
		WaitingFor = _waitSeat >= 0 ? Setup.Seats[_waitSeat].Name : "";
		WaitLeft = Mathf.CeilToInt(_waitTime);
		foreach (var act in _pending) act.At = End;
		var acts = _pending.ToList();
		_pending.Clear();
		Log.AddRange(acts);
		// Test matches can be run faster than life.
		if (_waitSeat < 0) End += Net.TicksPerTurn * Speed * Net.Turbo;
		var turn = new Msg { K = "turn", End = End, Speed = Speed, Acts = acts.Count > 0 ? acts : null, Wait = WaitingFor, WaitLeft = WaitLeft };
		Broadcast(turn);
		_file?.StoreLine(Text(turn));
		_file?.Flush();
	}

	public void SetSpeed(int speed) => Speed = speed;

	void Announce()
	{
		if (_beacon == null) return;
		var bytes = Net.Pack(new Msg
		{
			K = "beacon", Version = Net.Version, Game = _game, Name = _name,
			N = Setup.Seats.Count(s => s.Used), Started = Phase == Phase.Playing,
			Setup = new Setup { Map = Setup.Map, Mode = Setup.Mode },
		});
		// Some hotspots pass only the network's own broadcast address, so both are tried.
		var targets = new List<string> { "255.255.255.255" };
		targets.AddRange(Net.LocalAddresses().Select(a => a.Substring(0, a.LastIndexOf('.')) + ".255"));
		if (Net.Arg("--bind") == "127.0.0.1") targets = new() { "127.0.0.1" };
		foreach (var target in targets)
		{
			_beacon.SetDestAddress(target, Net.BeaconPort);
			_beacon.PutPacket(bytes);
		}
	}

	void Lost(Link? link)
	{
		if (link == null) return;
		_links.Remove(link);
		if (link.Seat < 0 || _links.Any(l => l.Seat == link.Seat)) return;
		if (Phase == Phase.Lobby)
		{
			Setup.Seats[link.Seat] = new SeatInfo();
			_tokens[link.Seat] = "";
			Tell();
		}
		else if (!Left(link.Seat)) Drop(link.Seat, wait: true);
	}

	void Drop(int seat, bool wait)
	{
		if (_gone[seat]) return;
		_gone[seat] = true;
		_pending.Add(new Act { Seat = seat, T = "away" });
		if (wait) (_waitSeat, _waitTime) = (seat, WaitSeconds);
		Changed?.Invoke();
	}

	void Back(int seat)
	{
		if (!_gone[seat]) return;
		_gone[seat] = false;
		_pending.Add(new Act { Seat = seat, T = "back" });
		if (_waitSeat == seat) _waitSeat = -1;
		Changed?.Invoke();
	}

	void Refuse(Link link, string why)
	{
		Put(link.Peer, Net.Pack(new Msg { K = "reject", Why = why }));
		link.Peer.PeerDisconnectLater();
		_links.Remove(link);
	}

	void FromGuest(Link link, Msg m)
	{
		link.Heard = _now;
		if (m.K == "hello") { Welcome(link, m); return; }
		int seat = link.Seat;
		if (seat < 0) return;
		if (Phase == Phase.Playing && _gone[seat] && m.K != "bye") Back(seat);
		switch (m.K)
		{
			case "pick" when Phase == Phase.Lobby:
				Seat(seat, m.Hero ?? "", m.Mods ?? Array.Empty<string>(), m.Ready);
				break;
			case "act" when Phase == Phase.Playing && m.Act is { } act:
				// Sent again after a drop: already done. A guest cannot claim to be someone else or the host.
				if (act.N <= _lastN[seat] || act.T is "away" or "back") break;
				_lastN[seat] = act.N;
				act.Seat = seat;
				_pending.Add(act);
				break;
			case "ping" when m.Tick > 0:
				_claims.Add((m.Tick, m.Hash));
				CompareClaims();
				break;
			case "bye" when Phase == Phase.Lobby:
				_links.Remove(link);
				Setup.Seats[seat] = new SeatInfo();
				_tokens[seat] = "";
				link.Peer.PeerDisconnectLater();
				Tell();
				break;
		}
	}

	void Welcome(Link link, Msg m)
	{
		if (m.Version != Net.Version || m.Data != Net.DataCode() || !Net.SameBuild(Net.Build, m.Build ?? ""))
		{
			Refuse(link, "The host has a different version of the game. Install the same one on both.");
			return;
		}
		if (string.IsNullOrEmpty(m.Token)) return;
		int seat = Array.IndexOf(_tokens, m.Token);
		bool returning = seat >= 0 && Setup.Seats[seat].Used;
		if (returning && Left(seat)) { Refuse(link, "You left that game."); return; }
		if (!returning)
		{
			if (Phase != Phase.Lobby) { Refuse(link, "That game has already started."); return; }
			seat = Array.FindIndex(Setup.Seats, s => !s.Used);
			if (seat < 0) { Refuse(link, "That game is full."); return; }
		}
		if (m.Game is { Length: > 0 } game && game != _game) { Refuse(link, "That game is over."); return; }

		// The same player on a new connection: the old one is dead.
		foreach (var old in _links.Where(l => l != link && l.Seat == seat).ToList())
		{
			old.Peer.PeerDisconnectNow();
			_links.Remove(old);
		}
		link.Seat = seat;
		(_tokens[seat], _screens[seat], _owned[seat]) = (m.Token, new Vector2(m.W, m.H), m.Why ?? "");
		if (!returning)
		{
			var name = string.IsNullOrWhiteSpace(m.Name) ? $"Player {seat + 1}" : m.Name;
			Setup.Seats[seat] = new SeatInfo { Used = true, Name = name, Mods = m.Mods ?? Array.Empty<string>() };
			Setup.Seats[seat].Hero = FreeHero(m.Hero ?? "", seat);
			if (Setup.Seats[seat].Hero != m.Hero) Setup.Seats[seat].Mods = Array.Empty<string>();
		}
		Put(link.Peer, Net.Pack(new Msg { K = "welcome", Seat = seat, Game = _game, N = _lastN[seat], Setup = Setup, Started = Phase == Phase.Playing }));
		if (Phase == Phase.Lobby) { Tell(); return; }

		// A guest may have played on a little past what the host has saved.
		End = Math.Max(End, m.Tick);
		var missed = Log.Skip(Math.Clamp(m.Have, 0, Log.Count)).ToList();
		Put(link.Peer, Net.Pack(new Msg { K = "turn", End = End, Speed = Speed, Acts = missed }));
		Back(seat);
	}

	// ------------------------------------------------------------ guest

	void Hello()
	{
		_heard = _now;
		Send(new Msg
		{
			K = "hello", Version = Net.Version, Data = Net.DataCode(), Build = Net.Build, Token = CoopStore.Token, Game = _game,
			Name = _name, Hero = _hero, Mods = _mods, Why = _ownedMine, W = _screen.X, H = _screen.Y, Have = Log.Count, Tick = _hashTick,
		});
	}

	void GuestFrame(double delta)
	{
		double quiet = _now - _heard;
		if (!_joinedOnce)
		{
			if (quiet > 6) End_("No game answered at that address.");
			return;
		}
		if (quiet > 3 && !Offline) { Offline = true; _retryIn = 1; _retryStep = 1; Changed?.Invoke(); }
		if (Offline)
		{
			// The host may have a new address after the network came back.
			_search ??= new Browser();
			_search.Poll(_now);
			if (_search.Games.TryGetValue(_game, out var found) && found.Address != HostAddress)
			{
				HostAddress = found.Address;
				_retryIn = 0;
			}
			if ((_retryIn -= delta) <= 0)
			{
				_retryStep = Math.Min(_retryStep + 1, 5);
				_retryIn = _retryStep;
				Connect();
			}
			return;
		}
		if ((_beat += delta) < 0.5) return;
		_beat = 0;
		Send(new Msg { K = "ping", Tick = _hashTick, Hash = _hash });
	}

	void LostHost()
	{
		if (!_joinedOnce) return;
		if (!Offline) { Offline = true; _retryIn = 0.5; _retryStep = 1; Changed?.Invoke(); }
	}

	void FromHost(Msg m)
	{
		_heard = _now;
		bool wasOffline = Offline && m.K != "reject" && m.K != "end";
		if (wasOffline) { Offline = false; _search?.Close(); _search = null; }
		switch (m.K)
		{
			case "welcome":
				(MySeat, _game, _joinedOnce) = (m.Seat, m.Game ?? "", true);
				_n = Math.Max(_n, m.N);
				Setup = m.Setup ?? Setup;
				CoopStore.Remember(_game, HostAddress);
				if (!m.Started) { Phase = Phase.Lobby; Changed?.Invoke(); break; }
				Phase = Phase.Playing;
				// What was sent just before a drop goes again; the host ignores what it already has.
				foreach (var act in _unacked.Where(a => a.N > m.N)) Send(new Msg { K = "act", Act = act });
				_unacked.RemoveAll(a => a.N <= m.N);
				break;
			case "lobby" when m.Setup != null:
				Setup = m.Setup;
				Changed?.Invoke();
				break;
			case "start" when m.Setup != null:
				Setup = m.Setup;
				Phase = Phase.Playing;
				_startedSent = true;
				Started?.Invoke();
				break;
			case "turn":
				if (m.Acts != null)
					foreach (var act in m.Acts)
					{
						Log.Add(act);
						if (act.Seat == MySeat) _unacked.RemoveAll(a => a.N <= act.N);
					}
				End = Math.Max(End, m.End);
				(Speed, WaitingFor, WaitLeft) = (Math.Max(1, m.Speed), m.Wait ?? "", m.WaitLeft);
				// Coming back into a match from the Home screen: open the yard once the history is here.
				if (!_startedSent) { _startedSent = true; Started?.Invoke(); }
				break;
			case "desync":
				OutOfStep = true;
				GD.PushWarning($"Out of step at tick {m.Tick}");
				Changed?.Invoke();
				break;
			case "reject":
				CoopStore.Forget();
				End_(m.Why ?? "The host refused.");
				break;
			case "end":
				CoopStore.Forget();
				End_(m.Why ?? "The game is over.");
				break;
		}
		if (wasOffline) Changed?.Invoke();
	}
}

/// <summary>Listens for hosts announcing themselves on the local network.</summary>
public sealed class Browser
{
	public record Found(string Address, string Name, string Map, string Mode, int Players, bool Started, double Seen);

	public readonly Dictionary<string, Found> Games = new();
	public readonly bool Listening;
	readonly PacketPeerUdp _udp = new();

	public Browser()
	{
		Listening = _udp.Bind(Net.BeaconPort, Net.Arg("--bind") ?? "*") == Error.Ok;
		// On Android this also asks Wi-Fi to let broadcasts through.
		_udp.SetBroadcastEnabled(true);
	}

	public void Poll(double now)
	{
		while (_udp.GetAvailablePacketCount() > 0)
		{
			var msg = Net.Unpack(_udp.GetPacket());
			var address = _udp.GetPacketIP();
			if (msg is not { K: "beacon", Game: { } game, Setup: { } setup } || msg.Version != Net.Version || !Net.IsLocal(address)) continue;
			Games[game] = new Found(address, msg.Name ?? "Host", setup.Map, setup.Mode, msg.N, msg.Started, now);
		}
		foreach (var key in Games.Where(g => now - g.Value.Seen > 4).Select(g => g.Key).ToList()) Games.Remove(key);
	}

	public void Close() => _udp.Close();
}
