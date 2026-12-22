using Godot;
using System;
using System.Linq;

namespace BubbleDefense;

/// <summary>
/// Dev only: a player that taps for itself, so a co-op match can be tested with several copies of the game
/// on one computer. Added to the arguments that open a session (see Home.Coop.cs):
/// `--bot [--until=ticks] [--stall=tick,seconds] [--leave=tick] [--coopshot=file.png --shot-at=tick]`.
/// Each copy prints a fingerprint of the match every ten seconds of play; copies that agree print the same.
/// </summary>
public partial class Battle
{
	bool _trace;
	Random _bot = new(1);
	long _until = long.MaxValue, _leaveAt = long.MaxValue, _stallAt = long.MaxValue, _shotAt = long.MaxValue;
	double _stallFor;
	string? _shotFile;

	void StartBot()
	{
		var args = OS.GetCmdlineUserArgs();
		if (!args.Contains("--bot") && !args.Contains("--trace")) return;
		_trace = true;
		if (long.TryParse(Net.Arg("--until"), out var until)) _until = until;
		if (long.TryParse(Net.Arg("--leave"), out var leave)) _leaveAt = leave;
		if (Net.Arg("--stall")?.Split(',') is { Length: 2 } stall) (_stallAt, _stallFor) = (long.Parse(stall[0]), double.Parse(stall[1]));
		(_shotFile, _shotAt) = (Net.Arg("--coopshot"), long.TryParse(Net.Arg("--shot-at"), out var at) ? at : long.MaxValue);
		if (!args.Contains("--bot")) return;
		_bot = new Random(_mine * 7919 + 17);
		var timer = new Timer { WaitTime = 0.35 / Net.Turbo, Autostart = true };
		timer.Timeout += BotTurn;
		AddChild(timer);
	}

	/// <summary>Called after each tick of a traced match.</summary>
	void Trace()
	{
		if (_tick % 600 == 0)
			GD.Print($"COOP tick={_tick} hash={MatchHash():X16} round={_wave} lives={_lives} pops={_pops} bugs={_towers.Count} coins={string.Join('/', _seats.Where(s => s != null).Select(s => s!.Coins))} overruns={_overruns}");
		if (_tick == _stallAt) { GD.Print("COOP stalling"); _net!.TestStall(_stallFor); }
		if (_tick == _leaveAt)
		{
			GD.Print("COOP leaving");
			var tree = GetTree();
			tree.CreateTimer(3).Timeout += () => tree.Quit();
			Leave();
		}
		// `--ui=give|card|leave` opens that before the screenshot.
		if (_tick == _shotAt - 60)
		{
			var other = _towers.FirstOrDefault(t => !Mine(t) && t is not Hero);
			if (Net.Arg("--ui") == "give") ShowGive(_seats.First(s => s != null && s != Me)!);
			else if (Net.Arg("--ui") == "card" && other != null) Select(other);
			else if (Net.Arg("--ui") == "leave") AskLeave();
		}
		if (_tick == _shotAt) Shoot();
		if (_tick >= _until)
		{
			GD.Print($"COOP done at {_tick}, out of step: {_net!.OutOfStep}");
			_until = long.MaxValue;
			GetTree().Quit();
		}
	}

	async void Shoot()
	{
		if (_shotFile is not { } file) return;
		_shotFile = null;
		await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
		GetViewport().GetTexture().GetImage().SavePng(file);
		GD.Print($"COOP shot {file}");
	}

	void BotTurn()
	{
		var net = _net!;
		if (Net.Arg("--ui") == "waiting" && net.WaitingFor != "") Shoot();
		if (net.Phase != Phase.Playing || net.Offline || _tick + 30 * Net.Turbo < net.End) return;
		bool running = RoundRunning;
		if (!running && !_won && !Me.Ready && _bot.Next(3) == 0) Do(new Act { T = "ready", V = 1 });
		var own = _towers.Where(t => Mine(t) && t is not Hero && !t.Selling).ToList();

		if (Me.HeroDef != null && Me.Hero == null && Me.Coins >= HeroCostOf(Me)) BotPlace(Me.HeroDef, "hero");
		else if (own.Count < 8 && _bot.Next(3) == 0)
		{
			var open = GameData.Towers.Where(t => t.UnlockPops <= 0 && Me.Coins >= CostOf(t)).ToList();
			if (open.Count > 0) { var def = open[_bot.Next(open.Count)]; BotPlace(def, def.Id); }
		}
		else if (own.Count > 0 && _bot.Next(2) == 0)
		{
			var tower = own[_bot.Next(own.Count)];
			int path = _bot.Next(tower.Def.Paths.Count);
			if (BuyProblem(tower, path) == null) Do(new Act { T = "upgrade", I = tower.Id, V = path, X = tower.Tiers[path] });
		}

		if (own.Count > 4 && _bot.Next(60) == 0) Do(new Act { T = "sell", I = own[_bot.Next(own.Count)].Id });
		if (Me.Hero is { CanCast: true } hero && _bubbles.Count > 0)
		{
			var spot = hero.Def.Id == "monarch" ? NearestSpot(_bubbles[0].Pos, hero.Def.Footprint) : _bubbles.MaxBy(b => b.Dist)!.Pos;
			int seated = -1;
			if (hero.Def.Id == "brewster" && own.FirstOrDefault(t => t is not Hero) is { } bug)
				(seated, spot) = (bug.Id, NearestSpot(hero.Position, bug.Def.Footprint, bug.Def.Swims));
			Do(new Act { T = "cast", I = seated, X = spot.X, Y = spot.Y });
		}
		var others = _seats.Where(s => s is { Left: false } && s != Me).ToList();
		if (others.Count > 0 && Me.Coins > 200 && _bot.Next(40) == 0) Do(new Act { T = "give", I = others[_bot.Next(others.Count)]!.Index, V = 50 });

		// The host's switches.
		if (!net.IsHost) return;
		if (_bot.Next(120) == 0 || _held && _bot.Next(8) == 0) Do(new Act { T = "pause", V = _held ? 0 : 1 });
		if (_bot.Next(50) == 0) net.SetSpeed(net.Speed == 2 ? 1 : 2);
		if (_bot.Next(150) == 0) Do(new Act { T = "auto", V = _auto ? 0 : 1 });
		if (net.WaitingFor != "" && _bot.Next(20) == 0) net.CarryOn();
	}

	void BotPlace(TowerDef def, string id)
	{
		var lane = _map.Lanes[_bot.Next(_map.Lanes.Count)];
		var near = lane.At((float)_bot.NextDouble() * lane.Length) + new Vector2(_bot.Next(-120, 121), _bot.Next(-120, 121));
		var spot = NearestSpot(near, def.Footprint, def.Swims);
		if (SpotProblem(spot, def.Footprint, swims: def.Swims) == null) Do(new Act { T = "place", S = id, X = spot.X, Y = spot.Y });
	}
}
