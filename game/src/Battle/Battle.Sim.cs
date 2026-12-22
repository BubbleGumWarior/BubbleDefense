using Godot;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace BubbleDefense;

/// <summary>
/// Dev only: scripted players run the real yard rules as fast as the machine allows, to balance the economy.
/// `godot --headless --path game res://scenes/Yard.tscn -- --sim=all [--rounds=80] [--seeds=3] [--eco=file.json]`
/// `--hero=vex` gives every player that hero, placed after their second bug and using its ability.
/// `--night=off` plays every round in daylight. `--prep=firefly,firefly` is what the careful players buy before night, from round `--prepfrom`.
/// `--sim=heroes` puts each hero alone at its best spot and measures it at levels 1, 10 and 20.
/// `--sim=bench [--team=bee,bee+cricket] [--budgets=650,4000] [--spots=4]` compares bugs at equal money; `--sim=tutorial` plays the tutorial.
/// </summary>
public partial class Battle
{
	const float SimStep = 1f / 30f;

	/// <summary>
	/// A scripted player. The plan is bought in order ("bee" places one, "0:1x2" buys two tiers of path 1
	/// on the first bug placed). After it, the bot buys whatever is cheapest: an upgrade on a bug it has,
	/// or the next bug of its roster.
	/// </summary>
	sealed record Bot(string Name, string Plan, string Roster, bool Careless = false);

	static readonly Bot[] Bots =
	{
		new("bees", "bee bee bee", "bee"),
		new("balanced", "bee bee bee 0:1x2 1:1x2 2:1x2 beetle spittlebug 4:1x1 mosquito 5:2x2 cricket firefly", "bee beetle mosquito firefly mantis dragonfly"),
		new("beetle-first", "beetle bee 0:0x2 bee 1:1x2 bee spittlebug", "bee beetle mosquito firefly mantis"),
		new("spittle-first", "spittlebug 0:1x1 bee bee bee", "bee beetle firefly mosquito mantis"),
		new("snail-first", "snail 0:2x1 bee bee bee", "bee beetle firefly mosquito mantis"),
		new("mixed", "bee bee bee 0:1x2 1:1x2", "bee beetle spittlebug bee snail dragonfly firefly mosquito mantis"),
		new("snipers", "bee bee 0:1x3 firefly 2:0x3 cricket 3:0x3 firefly mosquito 2:0x3", "firefly mosquito beetle cricket"),
		new("income-first", "bee cricket 1:2x3 bee cricket 3:2x3 bee beetle", "bee beetle firefly mosquito"),
		new("no-upgrades", "bee bee bee", "bee beetle mosquito firefly mantis spittlebug dragonfly snail"),
		new("beginner", "", "bee beetle mosquito firefly mantis", Careless: true),
		new("careless", "", "bee beetle mosquito firefly mantis spittlebug dragonfly snail cricket", Careless: true),
	};

	/// <summary>The two paths a sensible player takes: six tiers of the first, three of the second.</summary>
	(int main, int side) PathsOf(string bug) => _mainOverride >= 0 ? (_mainOverride, _mainOverride == 0 ? 1 : 0) : bug switch
	{
		"bee" => (1, 0),
		"beetle" => (1, 0),
		"spittlebug" => (1, 0),
		"mosquito" => (1, 2),
		"snail" => (2, 0),
		"lanternbug" => (2, 0),
		"dragonfly" => (0, 2),
		_ => (0, 1),
	};

	Random _rng = new();
	/// <summary>What a sensible player buys before the first night, from --prep=firefly,firefly (or none).</summary>
	string[] _prep = Array.Empty<string>();
	/// <summary>The round they start saving for it (--prepfrom).</summary>
	int _prepFrom;
	/// <summary>Set by the benchmark to try each path.</summary>
	int _mainOverride = -1;
	bool _tall;
	int _maxBugs = int.MaxValue;
	Queue<string> _plan = new();
	/// <summary>A careless player's next idea, kept until it can be paid for.</summary>
	Func<bool>? _whim;
	/// <summary>Points along each lane, for judging how much track a spot reaches.</summary>
	Vector2[][] _trackSamples = Array.Empty<Vector2[]>();

	void RunSim(string which, Func<string, string?> arg)
	{
		SetProcess(false);
		_noSave = true;
		_simHero = arg("--hero") != null;
		int rounds = int.TryParse(arg("--rounds"), out var r) ? r : GameData.Mode.Rounds;
		int seeds = int.TryParse(arg("--seeds"), out var s) ? s : 3;
		if (arg("--eco") is { } eco) GameData.Economy = GameData.Read<Economy>(eco);
		GameData.Economy.Rounds = rounds;
		// The balance runs play the real day and night; the bug comparisons stay in daylight.
		_alwaysDay = which is "bench" or "power" or "build" or "heroes" || arg("--night") == "off";
		// The bug comparisons are run without bosses, so they stay comparable.
		_noBosses = which is "bench" or "power" or "build" or "heroes" || arg("--bosses") == "off";
		_prep = (arg("--prep") ?? "lanternbug").Split(',').Where(id => id != "none").ToArray();
		_prepFrom = int.TryParse(arg("--prepfrom"), out var from) ? from : FirstNight - 3;
		_trackSamples = _map.Lanes.Select(l => Enumerable.Range(0, (int)(l.Length / 30f)).Select(i => l.At(i * 30f)).ToArray()).ToArray();

		if (which == "towers")
		{
			CheckTowers();
			GetTree().Quit();
			return;
		}
		if (which == "unlocks")
		{
			CheckUnlocks();
			GetTree().Quit();
			return;
		}
		if (which == "resume")
		{
			CheckResume();
			GetTree().Quit();
			return;
		}
		if (which == "mods")
		{
			CheckMods();
			GetTree().Quit();
			return;
		}
		if (which == "heroes")
		{
			HeroReport();
			GetTree().Quit();
			return;
		}
		if (which == "bench")
		{
			Bench(arg);
			GetTree().Quit();
			return;
		}
		if (which == "power")
		{
			Power(arg("--team"));
			GetTree().Quit();
			return;
		}
		if (which == "build")
		{
			Build(arg("--builds") ?? "firefly:3-6-0+dragonfly:0-3-6");
			GetTree().Quit();
			return;
		}
		if (which == "tutorial")
		{
			CheckTutorial();
			GetTree().Quit();
			return;
		}
		var e = GameData.Economy;
		GD.Print($"SIM start={e.StartCoins} lives={e.StartLives} pay={string.Join(" ", e.Pay.Select(p => $"{p.FromRound}:{p.CoinsPerLayer.ToString(CultureInfo.InvariantCulture)}"))} rounds={rounds}");
		foreach (var bot in Bots)
		{
			if (which != "all" && !which.Split(',').Contains(bot.Name)) continue;
			// Only the careless player rolls dice.
			for (int seed = 1; seed <= (bot.Careless ? seeds : 1); seed++) Play(bot, seed, rounds);
		}
		GetTree().Quit();
	}

	void Play(Bot bot, int seed, int rounds)
	{
		Restart();
		_overruns = 0;
		Time = 0f;
		_rng = new Random(seed);
		GD.Seed((ulong)seed);
		_plan = new Queue<string>(Steps(bot.Plan));
		_whim = null;
		int earned = 0, firstLeak = 0, reached = 0;
		var marks = new List<string>();
		float peak = 0f;

		for (int round = 1; round <= rounds; round++)
		{
			Shop(bot);
			ShopHero();
			int before = _coins, spent = 0;
			SendWave();
			float shopIn = 0f, clock = 0f;
			while ((_toSpawn > 0 || _bubbles.Count > 0 || _born.Count > 0) && clock < 900f)
			{
				Time += SimStep;
				clock += SimStep;
				Simulate(SimStep);
				if (_overruns > 0) break;
				// How close the crowd came to the end of the track, bosses aside.
				foreach (var b in _bubbles) if (!b.IsBoss) peak = Mathf.Max(peak, b.Dist / b.Lane.Length);
				SimCast();
				if ((shopIn -= SimStep) > 0f) continue;
				shopIn = 0.5f;
				int had = _coins;
				ShopHero();
				Shop(bot);
				spent += had - _coins;
			}
			if (_overruns > 0) break;
			float took = clock;
			earned += _coins - before + spent;
			reached = round;
			if (firstLeak == 0 && _lives < GameData.Economy.StartLives) firstLeak = round;
			if (round % 5 == 0 || round == 1)
				marks.Add($"r{round}: tier6={_towers.Count(t => t.Tiers.Any(x => x >= 6))} tier5={_towers.Count(t => t.Tiers.Any(x => x == 5))} spent={_towers.Sum(t => t.Spent)} peak={peak:0.00} time={took:0}s lives={_lives} coins={_coins} earned={earned} bugs={_towers.Count} tiers={_towers.Sum(t => t.PointsUsed)}"
					+ (_hero == null ? "" : $" hero=L{_hero.Level} heropops={_hero.HeroPops} of {_pops}"));
			if (round % 5 == 0) peak = 0f;
		}
		string result = _overruns > 0 ? $"LOST in round {reached + 1}" : $"survived {reached}, lives {_lives}";
		GD.Print($"RUN {bot.Name}#{seed}: {result}, first leak {(firstLeak == 0 ? "never" : firstLeak.ToString())}");
		foreach (var mark in marks) GD.Print("    " + mark);
	}

	bool _simHero;

	/// <summary>The sims' player puts the hero down once two bugs stand and it can be paid for.</summary>
	void ShopHero()
	{
		if (!_simHero || _hero != null || _towers.Count < 2 || _coins < HeroCost) return;
		if (FindSpot(_heroDef, careless: false) is { } spot) Place(_heroDef, spot);
	}

	/// <summary>Uses the ability as soon as it is ready, on the leading bubble if it needs aiming.</summary>
	void SimCast()
	{
		if (_hero == null || !_hero.CanCast || _bubbles.Count < 4) return;
		var lead = _bubbles.MaxBy(b => b.Ahead)!.Pos;
		// Monarch stays where the sim put it: moving well needs a player.
		if (_hero.Def.Id == "monarch") return;
		_by = _hero;
		_hero.Cast(this, lead);
		_by = null;
	}

	/// <summary>Walks the tutorial with each bug on its marked spot and reports what leaks. The last round's shopping is all Bees.</summary>
	void CheckTutorial()
	{
		StartTutorial();
		int round = 0;
		for (int i = 0; i < _steps.Count; i++)
		{
			GoTo(i);
			if (Now.Type == "place") Place(GameData.Towers.First(t => t.Id == Now.Bug), SpotOf(Now));
			if (Now.Type != "round") continue;
			if (Now.FreeShop)
				while (_coins >= 200 && FindSpot(GameData.Towers[0], false) is { } spot) Place(GameData.Towers[0], spot);
			// The popup left over from a leak would hold the round.
			_leakPopup = false;
			Render();
			int lives = _lives;
			StartTutorialRound();
			for (float clock = 0f; (_toSpawn > 0 || _bubbles.Count > 0 || _born.Count > 0) && clock < 300f; clock += SimStep)
			{
				Time += SimStep;
				Simulate(SimStep);
			}
			_roundRunning = false;
			GD.Print($"TUTORIAL round {++round}: lost {lives - _lives} lives, coins {_coins}, bugs {_towers.Count}");
		}
	}

	/// <summary>
	/// How strong each bug is, away from the economy: build with a fixed budget and no income, then send
	/// ever later rounds until one costs more than five lives. A team is bug ids joined by "+". Each is
	/// tried on every main path (a lone bug only) and built both wide (cheapest thing first) and tall
	/// (finish one bug before the next); the best result counts.
	/// </summary>
	void Bench(Func<string, string?> arg)
	{
		var teams = (arg("--team") ?? string.Join(",", GameData.Towers.Select(t => t.Id))).Split(',');
		var budgets = (arg("--budgets") ?? "650,1500,4000,12000,30000").Split(',').Select(int.Parse).ToArray();
		int cap = int.TryParse(arg("--cap"), out var c) ? c : 150;
		// With --spots=4 money is no object and only that many bugs may stand: what one spot is worth.
		int spots = int.TryParse(arg("--spots"), out var n) ? n : 0;
		if (spots > 0 && arg("--budgets") == null) budgets = new[] { 10_000_000 };
		// With --stress=yes the score is how big a crowd of top level bubbles they see off.
		bool stress = arg("--stress") != null;

		foreach (var team in teams)
		{
			var ids = team.Split('+');
			var cells = new List<string>();
			foreach (var budget in budgets)
			{
				(float held, string how) best = (-1f, "");
				for (int main = 0; main < (ids.Length == 1 ? 3 : 1); main++)
					foreach (var style in new[] { "wide", "tall", "spam" })
					{
						GameData.Economy = new Economy { StartCoins = budget, StartLives = 100, Pay = new() { new PayStep { FromRound = 1, CoinsPerLayer = 0f } } };
						Restart();
						Time = 0f;
						GD.Seed(1);
						_mainOverride = ids.Length == 1 ? main : -1;
						_tall = style == "tall";
						_maxBugs = spots > 0 ? spots : int.MaxValue;
						// Spam: as many plain bugs as the money buys, then upgrades with what is left.
						var bot = new Bot("bench", "", string.Join(' ', ids));
						if (style == "spam")
							while (_towers.Count < _maxBugs && BuyNext(bot)) { }
						Shop(bot);
						int spent = budget - _coins;
						float held = stress ? Crowd() : Hold(cap);
						var path = ids.Length == 1 ? GameData.Towers.First(t => t.Id == ids[0]).Paths[main].Name : "mix";
						if (held > best.held) best = (held, $"{path}, {style}, {_towers.Count} bugs, {spent}");
					}
				cells.Add($"{(budget == 10_000_000 ? $"{spots} spots" : budget.ToString())}: {(stress ? "x" : "r")}{best.held.ToString(CultureInfo.InvariantCulture)} [{best.how}]");
			}
			GD.Print($"BENCH {team} | {string.Join(" | ", cells)}");
		}
		_mainOverride = -1;
		_tall = false;
		_maxBugs = int.MaxValue;
	}

	/// <summary>
	/// The biggest crowd these bugs see off. Waves of level 20 bubbles (with Froth and Mirage) arrive
	/// faster and faster: x1 is the pace of a late round, x2 twice as many a second.
	/// </summary>
	float Crowd()
	{
		float held = 0f;
		foreach (float crowd in new[] { 0.25f, 0.5f, 0.75f, 1f, 1.5f, 2f, 3f, 4f, 5f, 6f, 8f })
		{
			_lives = 100;
			_wave = 40;
			int count = Mathf.RoundToInt(80 * crowd), sent = 0;
			float wait = 0f, clock = 0f;
			while ((sent < count || _bubbles.Count > 0) && clock < 900f && _lives >= 95)
			{
				if ((wait -= SimStep) <= 0f && sent < count)
				{
					var b = WaveBubble(_wave, sent++);
					Walk(b, _map.Lanes[0]);
					wait += 0.3f / crowd;
				}
				Time += SimStep;
				clock += SimStep;
				Simulate(SimStep);
			}
			if (_lives < 95) break;
			held = crowd;
		}
		return held;
	}

	/// <summary>The last round these bugs see off. Every round up to 20, then every fifth.</summary>
	int Hold(int cap)
	{
		int held = 0;
		for (int round = 1; round <= cap; round += round < 20 ? 1 : 5)
		{
			_wave = round - 1;
			_lives = 100;
			SendWave();
			float clock = 0f;
			while ((_toSpawn > 0 || _bubbles.Count > 0 || _born.Count > 0) && clock < 900f && _lives >= 95)
			{
				Time += SimStep;
				clock += SimStep;
				Simulate(SimStep);
			}
			if (_lives < 95) break;
			held = round;
		}
		return held;
	}

	/// <summary>
	/// Exact loadouts, such as "firefly:3-6-0+dragonfly:0-3-6,mantis:6-3-0": what each costs, the round a
	/// run has earned that much by, and how far it gets on its own with no income.
	/// </summary>
	void Build(string builds)
	{
		foreach (var build in builds.Split(','))
		{
			GameData.Economy = new Economy { StartCoins = 10_000_000, StartLives = 100, Pay = new() { new PayStep { FromRound = 1, CoinsPerLayer = 0f } } };
			Restart();
			Time = 0f;
			GD.Seed(1);
			foreach (var part in build.Split('+'))
			{
				var bits = part.Split(':');
				var def = GameData.Towers.First(t => t.Id == bits[0]);
				var tower = Place(def, FindSpot(def, careless: false)!.Value);
				var tiers = bits[1].Split('-').Select(int.Parse).ToArray();
				for (int path = 0; path < 3; path++)
					while (tower.Tiers[path] < tiers[path]) Buy(tower, path);
			}
			int cost = 10_000_000 - _coins;
			int affordable = 0, earned = GameData.Mode.Coins;
			while (earned < cost && affordable < 200) earned += LayersIn(++affordable);
			float crowd = Crowd();
			foreach (var t in _towers) t.QueueRedraw();
			_bubbles.Clear();
			_puddles.Clear();
			_shots.Clear();
			int held = Hold(150);
			_bubbles.Clear();
			_puddles.Clear();
			_shots.Clear();
			float power = Throughput();
			GD.Print($"BUILD {build}: cost {cost}, earned by round {affordable}, holds round {held}, crowd x{crowd.ToString(CultureInfo.InvariantCulture)}, {power:0} layers a second");
		}
	}

	/// <summary>
	/// What tier 6 buys: layers a second against an endless crowd of level 20 bubbles, at five tiers in the
	/// main path and then at six, with three in the other path both times. Also the price of each.
	/// </summary>
	void Power(string? only)
	{
		GameData.Economy = new Economy { StartCoins = 10_000_000, StartLives = 100, Pay = new() { new PayStep { FromRound = 1, CoinsPerLayer = 0f } } };
		foreach (var def in GameData.Towers.Where(t => t.Id is not ("cricket" or "farmant") && (only == null || only.Split(',').Contains(t.Id))))
		{
			var cells = new List<string>();
			for (int main = 0; main < 3; main++)
			{
				var shown = new List<string>();
				foreach (int top in new[] { 5, 6 })
				{
					Restart();
					Time = 0f;
					GD.Seed(1);
					var tower = Place(def, FindSpot(def, careless: false)!.Value);
					while (tower.Tiers[main] < top) Buy(tower, main);
					int side = main == 0 ? 1 : 0;
					while (tower.Tiers[side] < 3) Buy(tower, side);
					shown.Add($"{Throughput():0} for {tower.Spent}");
				}
				cells.Add($"{def.Paths[main].Name}: {shown[0]} -> {shown[1]}");
			}
			GD.Print($"POWER {def.Name} | {string.Join(" | ", cells)}");
		}
	}

	float Throughput()
	{
		float wait = 0f;
		int sent = 0, before = 0;
		for (float clock = 0f; clock < 45f; clock += SimStep)
		{
			if ((wait -= SimStep) <= 0f)
			{
				var b = WaveBubble(40, sent++);
				Walk(b, _map.Lanes[0]);
				wait += 0.08f;
			}
			Time += SimStep;
			_lives = 1_000_000;
			Simulate(SimStep);
			SimCast();
			if (clock < 15f) before = _pops;
		}
		return (_pops - before) / 30f;
	}

	/// <summary>Each hero on its own: layers a second against an endless crowd, and the last round it holds.</summary>
	void HeroReport()
	{
		GameData.Economy = new Economy { StartCoins = 10_000_000, StartLives = 100, Pay = new() { new PayStep { FromRound = 1, CoinsPerLayer = 0f } } };
		// Levels stay where the report sets them.
		GameData.HeroRules.XpPerSecond = GameData.HeroRules.XpPerPop = 0f;
		foreach (var def in GameData.Heroes)
		{
			var cells = new List<string>();
			foreach (int level in new[] { 1, 10, 20 })
			{
				Hero Stand()
				{
					Restart();
					Time = 0f;
					GD.Seed(1);
					var hero = (Hero)Place(def, FindSpot(def, careless: false)!.Value);
					hero.SetLevel(level);
					return hero;
				}
				Stand();
				float power = Throughput();
				var again = Stand();
				int held = Hold(60);
				cells.Add($"L{level}: {power:0.0} layers a second, holds round {held}, {again.HeroPops} hero pops of {_pops}");
			}
			GD.Print($"HERO {def.Name} ({def.Cost}) | {string.Join(" | ", cells)}");
		}
	}

	/// <summary>Layers in one round, which at a coin a layer is what it pays.</summary>
	static int LayersIn(int round) => Enumerable.Range(0, WaveSize(round)).Sum(i => WaveBubble(round, i).LayersInside);

	// ------------------------------------------------------------ the scripted player

	void Shop(Bot bot)
	{
		for (int guard = 0; guard < 40; guard++)
		{
			// Anyone paying attention saves up for the night once it is close. A careless player does not.
			if (!bot.Careless && !_alwaysDay && _wave >= _prepFrom
				&& _prep.FirstOrDefault(id => _towers.Count(t => t.Def.Id == id) < _prep.Count(p => p == id)) is { } need)
			{
				if (!TryPlace(need, careless: false)) return;
				continue;
			}
			if (_plan.Count > 0)
			{
				if (!Follow(_plan.Peek())) return;
				_plan.Dequeue();
			}
			else if (bot.Careless)
			{
				_whim ??= Whim(bot);
				if (!_whim()) return;
				_whim = null;
			}
			else if (!BuyCheapest(bot)) return;
		}
	}

	/// <summary>True once the plan step is done (or can never be done).</summary>
	bool Follow(string step)
	{
		if (!step.Contains(':')) return TryPlace(step, careless: false);
		var parts = step.Split(':').Select(int.Parse).ToArray();
		var (index, path) = (parts[0], parts[1]);
		// Plans count bugs, not the hero.
		var tower = _towers.Where(t => t is not Hero).ElementAtOrDefault(index);
		if (tower == null) return true;
		var problem = BuyProblem(tower, path);
		if (problem == "Not enough coins") return false;
		if (problem == null) Buy(tower, path);
		return true;
	}

	/// <summary>"0:1x3" is the same as "0:1 0:1 0:1".</summary>
	static IEnumerable<string> Steps(string plan)
		=> plan.Split(' ', StringSplitOptions.RemoveEmptyEntries)
			.SelectMany(token => token.Split('x') is [var step, var times] ? Enumerable.Repeat(step, int.Parse(times)) : new[] { token });

	bool TryPlace(string id, bool careless)
	{
		var def = GameData.Towers.First(t => t.Id == id);
		if (_coins < CostOf(def)) return false;
		var spot = FindSpot(def, careless);
		if (spot != null) Place(def, spot.Value);
		return true;
	}

	/// <summary>The path a sensible player would buy next on this bug, or -1.</summary>
	int NextPath(Tower t)
	{
		var (main, side) = PathsOf(t.Def.Id);
		int[] order = t.Tiers[main] < 3 ? new[] { main, side } : t.Tiers[side] < 2 ? new[] { side, main } : new[] { main, side };
		foreach (var path in order)
		{
			var problem = BuyProblem(t, path);
			if (problem == null || problem == "Not enough coins") return path;
		}
		return -1;
	}

	/// <summary>Lanes open now or within two rounds, and the next one after that: its sign says when it opens.</summary>
	IEnumerable<int> LanesToHold()
	{
		var next = _map.Lanes.Find(l => l.Opens > _wave + 2);
		return _map.Lanes.Where(l => l.Opens <= _wave + 2 || l == next).Select(l => l.Index);
	}

	/// <summary>How much of a lane the bugs already standing reach.</summary>
	int Watched(int lane) => _towers.Sum(t => _trackSamples[lane].Count(p => p.DistanceTo(t.Position) <= Mathf.Max(t.Range, 200f)));

	bool Unwatched() => _map.Lanes.Count > 1 && _towers.Count > 0 && LanesToHold().Any(i => _map.Lanes[i].Opens <= _wave + 5 && Watched(i) < 12);

	bool BuyNext(Bot bot)
	{
		var roster = bot.Roster.Split(' ');
		var next = GameData.Towers.First(t => t.Id == roster[_towers.Count % roster.Length]);
		if (_coins < CostOf(next) || FindSpot(next, false) is not { } spot) return false;
		Place(next, spot);
		return true;
	}

	bool BuyCheapest(Bot bot)
	{
		var roster = bot.Roster.Split(' ');
		var next = GameData.Towers.First(t => t.Id == roster[_towers.Count % roster.Length]);
		var open = _towers.Select(t => (tower: t, path: NextPath(t))).Where(u => u.path >= 0);
		var upgrade = (_tall ? open : open.OrderBy(u => u.tower.PriceOf(u.path))).FirstOrDefault();
		// A new bug is worth a little more than an upgrade of the same price, and a lane nothing watches needs one.
		bool place = _towers.Count < _maxBugs && (Unwatched() || bot.Name == "no-upgrades" || upgrade.tower == null || !_tall && CostOf(next) * 1.2f < upgrade.tower.PriceOf(upgrade.path));
		if (!place && upgrade.tower == null) return false;
		if (place)
		{
			if (_coins < CostOf(next)) return false;
			if (FindSpot(next, false) is { } spot)
			{
				Place(next, spot);
				return true;
			}
			// The yard is full: the money goes on upgrades instead.
			if (upgrade.tower == null) return false;
		}
		if (_coins < upgrade.tower!.PriceOf(upgrade.path)) return false;
		Buy(upgrade.tower, upgrade.path);
		return true;
	}

	/// <summary>A careless player buys random things and puts bugs anywhere they reach the path.</summary>
	Func<bool> Whim(Bot bot)
	{
		if (_towers.Count > 0 && _rng.NextDouble() < 0.4)
		{
			var t = _towers[_rng.Next(_towers.Count)];
			int path = _rng.Next(3);
			return () =>
			{
				var problem = BuyProblem(t, path);
				if (problem == "Not enough coins") return false;
				if (problem == null) Buy(t, path);
				return true;
			};
		}
		// Something they can pay for now, if there is anything.
		var roster = bot.Roster.Split(' ');
		var affordable = roster.Where(id => CostOf(GameData.Towers.First(t => t.Id == id)) <= _coins).ToArray();
		if (affordable.Length > 0) roster = affordable;
		var id = roster[_rng.Next(roster.Length)];
		return () => TryPlace(id, careless: true);
	}

	/// <summary>The legal spot that covers the most track (for a Cricket, the most bugs). A careless player is less fussy.</summary>
	Vector2? FindSpot(TowerDef def, bool careless)
	{
		var spots = new List<(Vector2 at, float score)>();
		// With more than one lane, track that is already well watched counts for less.
		var lanes = LanesToHold().Select(i => (samples: _trackSamples[i], weight: _map.Lanes.Count == 1 ? 1f : (_map.Lanes[i].Opens > _wave + 2 ? 0.3f : 1f) / (1f + Watched(i) / 20f))).ToList();
		for (float x = 30f; x < MapData.Width; x += 28f)
			for (float y = 30f; y < MapData.Height; y += 28f)
			{
				var at = new Vector2(x, y);
				float score = 0f;
				// A Queen has no range of her own.
				float reach = def.Range > 0f ? def.Range : 200f;
				foreach (var (samples, weight) in lanes)
					foreach (var p in samples)
					{
						float d = p.DistanceTo(at);
						if (d <= reach && d >= def.MinRange) score += weight;
					}
				if (def.Id is "cricket" or "farmant") score = score * 0.05f + _towers.Count(t => t.Def.Id != "cricket" && t.Position.DistanceTo(at) <= def.Range) * 10f;
				if (score <= 0f || SpotProblem(at, def.Footprint, swims: def.Swims) != null) continue;
				spots.Add((at, score));
			}
		if (spots.Count == 0) return null;
		if (!careless) return spots.MaxBy(s => s.score).at;
		// Not the best spot, but not a silly one: somewhere in the better half.
		return spots.OrderByDescending(s => s.score).ElementAt(_rng.Next((spots.Count + 1) / 2)).at;
	}
}
