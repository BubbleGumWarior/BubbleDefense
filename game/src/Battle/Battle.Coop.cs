using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

namespace BubbleDefense;

/// <summary>One player's side of a match: their coins and hero. A solo match has one.</summary>
sealed class Seat
{
	public int Index;
	public string Name = "";
	/// <summary>Null for a co-op player who has no hero in this match.</summary>
	public HeroDef? HeroDef;
	public List<ModDef> Mods = new();
	/// <summary>The hero once placed.</summary>
	public Hero? Hero;
	/// <summary>Hero pops already written to the save.</summary>
	public int Coins, Banked;
	public bool Ready, Away, Left;
}

/// <summary>
/// The players and what they do. Every change a player makes to the match is an <see cref="Act"/>, carried
/// out by Apply. Alone, that happens at once. In co-op it goes to the host and comes back in a turn, so every
/// phone carries it out before the same tick and they all play the same match.
/// </summary>
public partial class Battle
{
	readonly Seat?[] _seats = { new Seat(), null, null, null };
	/// <summary>Which seat this phone plays.</summary>
	int _mine;
	/// <summary>How many players the match started with.</summary>
	int _players = 1;
	Seat Me => _seats[_mine]!;

	/// <summary>The co-op game, or null when playing alone.</summary>
	Session? _net;
	/// <summary>Where nothing may be built, when the answer must not depend on this screen's shape.</summary>
	Area? _area;
	/// <summary>Team coins too few to split yet.</summary>
	int _pool;
	int _nextId;
	long _tick;
	/// <summary>The next action of the log to carry out.</summary>
	int _nextAct;
	double _due;
	/// <summary>Faded bugs on this phone that the host has not confirmed yet, by action number.</summary>
	readonly Dictionary<int, Tower> _waiting = new();

	// ------------------------------------------------------------ players and coins

	/// <summary>Seats a co-op game's players. Called before the yard is built.</summary>
	void SeatPlayers(Session net)
	{
		_net = net;
		_mine = net.MySeat;
		_players = 0;
		for (int i = 0; i < Net.MaxSeats; i++)
		{
			var info = net.Setup.Seats[i];
			_seats[i] = null;
			if (!info.Used) continue;
			var hero = info.Hero == "" ? null : GameData.HeroById(info.Hero);
			_seats[i] = new Seat { Index = i, Name = info.Name, HeroDef = hero, Mods = hero == null ? new() : GameData.ModsFor(hero, info.Mods) };
			_players++;
		}
		_area = net.Setup.Area;
		// Test matches only, and then given to every copy alike.
		if (int.TryParse(Net.Arg("--testcoins"), out var rich)) GameData.Economy.StartCoins = rich;
		if (int.TryParse(Net.Arg("--testlives"), out var few)) _lives = GameData.Economy.StartLives = few;
		ShareStartCoins();
	}

	void ShareStartCoins()
	{
		_pool = 0;
		foreach (var seat in _seats)
			if (seat != null) seat.Coins = 0;
		Earn(GameData.Economy.StartCoins);
	}

	/// <summary>Coins the whole team made, split evenly. An odd coin waits for the next lot.</summary>
	void Earn(int coins)
	{
		int sharing = 0;
		foreach (var seat in _seats)
			if (seat is { Left: false }) sharing++;
		if (sharing == 0) return;
		_pool += coins;
		int share = _pool / sharing;
		if (share <= 0) return;
		foreach (var seat in _seats)
			if (seat is { Left: false }) seat.Coins += share;
		_pool -= share * sharing;
	}

	string Each(int coins) => _players > 1 ? $"{coins} coins between you" : $"{coins} coins";

	int HeroCostOf(Seat seat) => GameData.Priced(GameData.HeroCost(seat.HeroDef!, seat.Mods));
	/// <summary>What it costs a player to put this down in this mode: mods make the hero dearer.</summary>
	int CostOf(TowerDef def, Seat seat) => def is HeroDef ? HeroCostOf(seat) : GameData.Priced(def.Cost);
	int CostOf(TowerDef def) => CostOf(def, Me);

	Tower? Bug(int id) => _towers.FirstOrDefault(t => t.Id == id);
	bool Mine(Tower t) => t.SeatNo == _mine;

	// ------------------------------------------------------------ actions

	/// <summary>This player does something.</summary>
	void Do(Act act)
	{
		if (_net == null)
		{
			act.Seat = _mine;
			Apply(act);
			// Shopping between rounds is kept. During a round this does nothing.
			SaveRun();
			return;
		}
		if (_net.Phase != Phase.Playing) return;
		if (_net.Offline) { Refuse("Reconnecting…"); return; }
		_net.Send(act);
		if (act.T == "place") ShowWaiting(act);
	}

	/// <summary>A faded bug where this player's new one will stand, until the host's turn brings it.</summary>
	void ShowWaiting(Act act)
	{
		var def = act.S == "hero" ? Me.HeroDef : GameData.Towers.FirstOrDefault(t => t.Id == act.S);
		if (def == null) return;
		var faded = Build(def, Me);
		faded.IsGhost = true;
		faded.Position = new Vector2(act.X, act.Y);
		faded.Modulate = new Color(1, 1, 1, 0.45f);
		_towerLayer.AddChild(faded);
		_waiting[act.N] = faded;
	}

	/// <summary>
	/// Carries out an action. Everything is checked here, against the match as it stands, because another
	/// player may have got there first. Only the player who acted is told why it did not work.
	/// </summary>
	void Apply(Act a)
	{
		if (a.Seat < 0 || a.Seat >= Net.MaxSeats || _seats[a.Seat] is not { } seat) return;
		bool mine = seat == Me;
		if (mine && _waiting.Remove(a.N, out var faded)) faded.QueueFree();
		if (seat.Left) return;
		switch (a.T)
		{
			case "place":
			{
				var def = a.S == "hero" ? seat.HeroDef : GameData.Towers.FirstOrDefault(t => t.Id == a.S);
				if (def == null || def is HeroDef && seat.Hero != null) return;
				var at = new Vector2(a.X, a.Y);
				var why = seat.Coins < CostOf(def, seat) ? $"Not enough coins for {def.Name}" : SpotProblem(at, def.Footprint, swims: def.Swims);
				if (why != null) { if (mine) Refuse(why); return; }
				Place(def, at, seat);
				if (mine) Sound.Play(Sfx.BugPlace);
				if (mine) TutorialPlaced();
				break;
			}
			case "upgrade":
				// X is the tier the player saw, so a second tap before the first arrived buys nothing.
				if (Bug(a.I) is { Selling: false } up && up.SeatNo == seat.Index && a.V >= 0 && a.V < up.Def.Paths.Count && up.Tiers[a.V] == (int)a.X)
					Buy(up, a.V, seat);
				break;
			case "target":
				if (Bug(a.I) is { Selling: false } aimed && aimed.SeatNo == seat.Index && aimed.Accepts((TargetMode)a.V))
				{
					aimed.Aiming = (TargetMode)a.V;
					// Rebuilt next frame: this can run inside the card's own button signal.
					Callable.From(() => { if (_selected == aimed) Select(aimed); }).CallDeferred();
				}
				break;
			case "sell":
				if (Bug(a.I) is { Selling: false } sold && sold is not Hero && sold.SeatNo == seat.Index) Sell(sold, seat);
				break;
			case "cast":
			{
				if (seat.Hero is not { CanCast: true } hero || _held) return;
				var was = _by;
				_by = hero;
				var why = hero.Cast(this, new Vector2(a.X, a.Y), a.I);
				_by = was;
				if (!mine) return;
				if (why != null) { Refuse(why); return; }
				_targeting = false;
				_messageLeft = 0f;
				break;
			}
			case "give":
			{
				if (a.I < 0 || a.I >= Net.MaxSeats || _seats[a.I] is not { Left: false } to || to == seat) return;
				int amount = a.V < 0 ? seat.Coins : Math.Min(a.V, seat.Coins);
				if (amount <= 0) return;
				seat.Coins -= amount;
				to.Coins += amount;
				if (mine) Message($"You gave {to.Name} {amount} coins");
				else if (to == Me) Message($"{seat.Name} gave you {amount} coins");
				break;
			}
			case "ready":
				if (RoundRunning || _won) return;
				seat.Ready = a.V == 1;
				CheckReady();
				break;
			case "auto":
				// The host's alone, as pause is.
				if (a.Seat != 0) return;
				_auto = a.V == 1;
				Paint(_autoBtn, _auto);
				break;
			case "pause":
				if (a.Seat != 0) return;
				SetHeld(a.V == 1);
				break;
			case "away":
				(seat.Away, seat.Ready) = (true, false);
				if (!mine) Message($"{seat.Name} lost the connection");
				CheckReady();
				break;
			case "back":
				if (seat.Away && !mine) Message($"{seat.Name} is back");
				seat.Away = false;
				break;
			case "leave":
			{
				// Their bugs stay and fight; no one can sell or upgrade them.
				(seat.Left, seat.Ready) = (true, false);
				int coins = seat.Coins;
				seat.Coins = 0;
				Earn(coins);
				Message($"{seat.Name} left. Their coins were shared out.");
				CheckReady();
				break;
			}
		}
	}

	/// <summary>A round starts once everyone who is here has said they are ready.</summary>
	void CheckReady()
	{
		if (RoundRunning || _won) return;
		var here = _seats.Where(s => s is { Left: false, Away: false }).ToList();
		if (here.Count > 0 && here.All(s => s!.Ready)) SendWave();
	}

	// ------------------------------------------------------------ playing the host's turns

	/// <summary>Plays the match up to the host's latest turn, a little behind it so that it runs smoothly.</summary>
	void PlayTurns(float delta)
	{
		var net = _net!;
		void Due()
		{
			while (_nextAct < net.Log.Count && net.Log[_nextAct].At <= _tick) Apply(net.Log[_nextAct++]);
		}
		Due();
		long behind = net.End - _tick;
		_due += delta * 60.0 * net.Speed * Net.Turbo;
		// Late by more than two turns (a hiccup, or coming back): run fast until caught up.
		int turn = Net.TicksPerTurn * net.Speed * Net.Turbo;
		if (behind - _due > turn * 2) _due = behind - turn;
		ulong until = Godot.Time.GetTicksMsec() + (behind > CatchUpFrom ? 40u : 12u);
		while (_due >= 1 && _tick < net.End)
		{
			Time += Net.Step;
			if (_held) Hold(Net.Step);
			else Simulate(Net.Step);
			_tick++;
			_due--;
			if (_tick % 60 == 0) net.Report(_tick, MatchHash());
			if (_trace) Trace();
			Due();
			if (Godot.Time.GetTicksMsec() >= until) break;
		}
		if (_tick >= net.End) _due = Math.Min(_due, 1);
		net.BattleReady = net.End - _tick < 60 * Net.Turbo;
	}

	/// <summary>A fingerprint of the match, the same on every phone that has played it the same way.</summary>
	ulong MatchHash()
	{
		var (bubbles, bugs, other, totals) = Snapshot();
		var print = Print.New();
		foreach (var part in new[] { bubbles, bugs, other, totals }) print.Add(part.Value);
		print.Add(_pool);
		foreach (var seat in _seats)
		{
			if (seat == null) continue;
			print.Add(seat.Left);
			print.Add(seat.Ready);
		}
		return print.Value;
	}
}
