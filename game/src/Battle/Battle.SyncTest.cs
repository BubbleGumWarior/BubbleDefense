using Godot;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;

namespace BubbleDefense;

/// <summary>A running fingerprint (64-bit FNV-1a). Floats go in bit for bit, so any difference shows.</summary>
public struct Print
{
	public ulong Value;
	public static Print New() => new() { Value = 14695981039346656037UL };

	public void Add(int x)
	{
		unchecked
		{
			for (int i = 0; i < 32; i += 8) Value = (Value ^ (byte)(x >> i)) * 1099511628211UL;
		}
	}
	public void Add(float f) => Add(BitConverter.SingleToInt32Bits(f));
	public void Add(bool b) => Add(b ? 1 : 0);
	public void Add(Vector2 v) { Add(v.X); Add(v.Y); }
	public void Add(string s) { foreach (var ch in s) Add((int)ch); }
	public void Add(ulong x) { Add(unchecked((int)x)); Add(unchecked((int)(x >> 32))); }

	/// <summary>Short enough to read off one phone and compare with another.</summary>
	public readonly string Code => ((uint)(Value ^ (Value >> 32))).ToString("X8").Insert(4, "-");
}

public partial class Tower
{
	internal void AddTo(ref Print p)
	{
		p.Add(Def.Id);
		p.Add(Position);
		p.Add(Facing);
		p.Add(PopCount);
		p.Add((int)Aiming);
		p.Add(Gloops.Count);
		p.Add(KeptBeer);
		p.Add(Body);
		foreach (var t in Tiers) p.Add(t);
		p.Add(_time);
		p.Add(_cd);
		p.Add(_ramp);
		p.Add(StunLeft);
		p.Add(RateBuff);
		p.Add(DamageBuff);
		if (this is not Hero hero) return;
		p.Add(hero.Level);
		p.Add(hero.CooldownLeft);
		p.Add(hero.HeroPops);
		p.Add(hero.Flying);
	}
}

/// <summary>
/// The phone check for co-op (docs/MULTIPLAYER.md, phase 0): a fixed scripted match, stepped at 60 ticks a
/// second and fingerprinted once a second. Two devices that show the same match code computed the same match.
/// Run it from the Co-op panel, with `--synctest` after `--` on the game, or headless on the yard with
/// `--sim=sync [--out=file.txt]`. The full list of fingerprints goes to user://synctest.txt.
/// </summary>
public partial class Battle
{
	/// <summary>Set by Home: open the yard to run the check instead of a match.</summary>
	public static bool SyncRequested;

	const float SyncStep = 1f / 60f;
	const int SyncEvery = 60, SyncSeconds = 30;

	/// <summary>One stretch of the check: a clean yard on a map, every bug, one hero, one round.</summary>
	readonly record struct SyncPart(string Map, string Hero, bool Mods, int Round);

	/// <summary>Every map rule, every hero with and without mods, night, eclipse, challenges and every boss.</summary>
	static readonly SyncPart[] SyncParts =
	{
		new("meadow-loop", "honey", false, 15), new("meadow-loop", "honey", true, 40),
		new("meadow-loop", "stag", false, 25), new("meadow-loop", "stag", true, 80),
		new("meadow-loop", "luna", false, 19), new("meadow-loop", "luna", true, 95),
		new("meadow-loop", "vex", false, 35), new("meadow-loop", "vex", true, 120),
		new("lily-pad-run", "queen", false, 45), new("lily-pad-run", "queen", true, 55),
		new("reed-crossing", "monarch", false, 33), new("reed-crossing", "monarch", true, 85),
		new("rotten-row", "luna", true, 28), new("meadow-loop", "queen", true, 150),
		new("meadow-loop", "brewster", false, 45), new("reed-crossing", "brewster", true, 85),
		new("meadow-loop", "silk", false, 30), new("lily-pad-run", "silk", true, 60),
		new("meadow-loop", "rolo", false, 30), new("reed-crossing", "rolo", true, 70),
		new("meadow-loop", "dot", false, 35), new("rotten-row", "dot", true, 60),
	};

	async void RunSyncTest(bool quit, string? outFile = null)
	{
		SetProcess(false);
		_noSave = true;
		var economy = GameData.Economy;
		string modeBefore = GameData.Mode.Id;
		var status = quit ? null : ShowSyncScreen();
		try
		{
			// The hardest mode has every boss. Money and lives never run out.
			var mode = GameData.SelectMode("impossible");
			GameData.Economy = new Economy { StartCoins = 10_000_000, StartLives = 1_000_000_000, Rounds = mode.Rounds, Pay = new() { new PayStep { FromRound = 1, CoinsPerLayer = 1f } } };
			_area = new Area { Right = MapData.Width - 200f };
			_alwaysDay = _noBosses = false;

			var report = new StringBuilder();
			void Line(string text)
			{
				report.AppendLine(text);
				GD.Print("SYNC " + text);
			}

			Line($"device {OS.GetName()} {Engine.GetArchitectureName()} {OS.GetModelName()}");
			Line($"data {DataCode()}");
			// The first line must agree between devices. The second is the system's own maths, which the match
			// does not use: it is listed so a mismatch after a code change explains itself.
			var (math, system) = MathCodes();
			Line("math " + string.Join(" ", math.Select(m => $"{m.name}={m.code}")));
			Line("system " + string.Join(" ", system.Select(m => $"{m.name}={m.code}")));
			var mathAll = Print.New();
			foreach (var (_, code) in math) mathAll.Add(code);

			var match = Print.New();
			var checkpoints = new StringBuilder("part second bubbles bugs other totals\n");
			var total = Stopwatch.StartNew();
			var slice = Stopwatch.StartNew();
			long ticks = 0;

			for (int i = 0; i < SyncParts.Length; i++)
			{
				var part = SyncParts[i];
				var home = SetUpPart(i, part, out var perch);
				int overruns = _overruns, second = 0, casts = 0;
				var mine = Print.New();
				for (int tick = 1; tick <= SyncSeconds * SyncEvery; tick++)
				{
					Time += SyncStep;
					Simulate(SyncStep);
					if (SyncCast(home, perch)) casts++;
					ticks++;
					bool over = _overruns != overruns || !RoundRunning;
					if (tick % SyncEvery == 0 || over)
					{
						second++;
						var (bubbles, bugs, other, totals) = Snapshot();
						checkpoints.AppendLine($"{i + 1} {second} {bubbles.Code} {bugs.Code} {other.Code} {totals.Code}");
						foreach (var p in new[] { bubbles, bugs, other, totals }) { mine.Add(p.Value); match.Add(p.Value); }
					}
					if (over) break;

					if (status == null || slice.ElapsedMilliseconds < 60) continue;
					status.Text = $"Part {i + 1} of {SyncParts.Length}  ·  keep this screen open";
					await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
					// Back was pressed and the yard is gone.
					if (!IsInstanceValid(this) || !IsInsideTree()) return;
					slice.Restart();
				}
				Line($"part {i + 1:00} {part.Map} {part.Hero}{(part.Mods ? "+mods" : "")} round {part.Round}: {mine.Code}  ({_towers.Count} bugs, {casts} casts, {second} checks, {_pops} pops)");
			}

			double played = ticks * SyncStep, took = total.Elapsed.TotalSeconds;
			Line($"played {played:0} s of match in {took:0.0} s, {played / took:0.0}x real time");
			Line($"MATCH {match.Code}   MATH {mathAll.Code}");

			string full = report + "\n" + checkpoints;
			using (var file = FileAccess.Open("user://synctest.txt", FileAccess.ModeFlags.Write)) file?.StoreString(full);
			if (outFile != null)
				using (var file = FileAccess.Open(outFile, FileAccess.ModeFlags.Write)) file?.StoreString(full);

			if (status != null)
				status.Text = $"Match  {match.Code}\nMath  {mathAll.Code}\n\nBoth phones must show the same two codes.\nData {DataCode()}  ·  {took:0} s";
		}
		finally
		{
			GameData.Economy = economy;
			GameData.SelectMode(modeBefore);
			if (IsInstanceValid(this)) _area = null;
		}
		if (quit) GetTree().Quit();
	}

	/// <summary>A clean yard for one part. Returns where the hero stands, and a second spot for Monarch to fly to.</summary>
	Vector2 SetUpPart(int index, SyncPart part, out Vector2 perch)
	{
		_map = MapData.Load($"res://data/maps/{part.Map}.json");
		_trackSamples = _map.Lanes.Select(l => Enumerable.Range(0, (int)(l.Length / 30f)).Select(i => l.At(i * 30f)).ToArray()).ToArray();
		Restart();
		Ground.Clear();
		Air.Clear();
		Time = 0f;
		_spawnTimer = 0f;
		_roundCleared = _auto = false;
		_heroDef = GameData.HeroById(part.Hero);
		_heroMods = part.Mods ? GameData.ModsFor(_heroDef, _heroDef.Mods.Select(m => m.Id)) : new();
		_wave = part.Round - 1;

		// The hero first, so it gets a good spot however crowded the map becomes.
		var home = FindSpot(_heroDef, careless: false) ?? new Vector2(400f, 400f);
		((Hero)Place(_heroDef, home)).SetLevel(GameData.HeroRules.MaxLevel);

		for (int i = 0; i < GameData.Towers.Count; i++)
		{
			var def = GameData.Towers[i];
			if (FindSpot(def, careless: false) is not { } spot) continue;
			var tiers = new int[3];
			int main = (i + index) % 3;
			tiers[main] = 2 + (i + index) % 5;
			tiers[(main + 1) % 3] = (index + i) % 3;
			var bug = Place(def, spot);
			bug.SetTiers(tiers[0], tiers[1], tiers[2]);
			var aim = (TargetMode)((i + index) % 5);
			if (bug.Accepts(aim)) bug.Aiming = aim;
		}
		perch = FindSpot(_heroDef, careless: false) ?? home;
		SendWave();
		return home;
	}

	/// <summary>Uses the ability whenever it is ready. Monarch goes back and forth between her two spots, and Brewster moves bugs to and fro.</summary>
	bool SyncCast(Vector2 home, Vector2 perch)
	{
		if (_hero == null || !_hero.CanCast || _bubbles.Count == 0) return false;
		var spot = _hero.Def.Id != "monarch" ? _bubbles.MaxBy(b => b.Dist)!.Pos
			: _hero.Position.DistanceTo(home) < 1f ? perch : home;
		int seated = -1;
		if (_hero.Def.Id == "brewster")
		{
			// Whichever bug has waited longest goes to the other side. With Last Orders the bug is not looked at.
			var bug = _towers.Where(t => t != _hero).OrderBy(t => t.Id).Skip((int)(Time / _hero.FullCooldown) % 8).First();
			seated = bug.Id;
			spot = NearestSpot(bug.Position.DistanceTo(home) < _hero.Aura ? perch : home, bug.Def.Footprint, bug.Def.Swims);
		}
		_by = _hero;
		bool cast = _hero.Cast(this, spot, seated) == null;
		_by = null;
		return cast;
	}

	(Print bubbles, Print bugs, Print other, Print totals) Snapshot()
	{
		Print bubbles = Print.New(), bugs = Print.New(), other = Print.New(), totals = Print.New();

		bubbles.Add(_bubbles.Count);
		bubbles.Add(_born.Count);
		foreach (var b in _bubbles)
		{
			bubbles.Add((int)b.Kind);
			bubbles.Add(b.Layers);
			bubbles.Add(b.Lane.Index);
			bubbles.Add(b.Dist);
			bubbles.Add(b.Pos);
			bubbles.Add(b.Velocity);
			bubbles.Add(b.Poisoned);
			bubbles.Add(b.Wounds);
			bubbles.Add(b.BurnTime);
			bubbles.Add(b.Mirage);
			bubbles.Add(b.Hazy);
			bubbles.Add(b.Lit);
		}

		bugs.Add(_towers.Count);
		foreach (var t in _towers) t.AddTo(ref bugs);

		other.Add(_wardLeft);
		other.Add(_shots.Count);
		foreach (var s in _shots) { other.Add(s.Pos); other.Add(s.Dir); other.Add(s.Travel); other.Add(s.Pierce); }
		other.Add(_puddles.Count);
		foreach (var p in _puddles) { other.Add(p.Pos); other.Add(p.Radius); other.Add(p.Left); }
		other.Add(_rollers.Count);
		foreach (var r in _rollers) { other.Add(r.Pos); other.Add(r.Dist); }
		other.Add(_booms.Count);
		foreach (var s in _booms) { other.Add(s.Pos); other.Add(s.Phase); }
		other.Add(_webs.Count);
		foreach (var w in _webs) { other.Add(w.Pos); other.Add(w.Left); }

		totals.Add(_wave);
		totals.Add(_toSpawn);
		foreach (var seat in _seats)
			if (seat != null) totals.Add(seat.Coins);
		totals.Add(_bank);
		totals.Add(_lives);
		totals.Add(_pops);
		return (bubbles, bugs, other, totals);
	}

	/// <summary>Two builds with different data are different games, however good their sums.</summary>
	static string DataCode()
	{
		var print = Print.New();
		var files = new[] { "towers", "heroes", "bosses", "challenges", "waves", "economy", "modes" }.Select(f => $"res://data/{f}.json")
			.Concat(SyncParts.Select(p => $"res://data/maps/{p.Map}.json").Distinct());
		foreach (var path in files)
			foreach (var b in FileAccess.GetFileAsBytes(path))
				if (b != '\r') print.Add((int)b);
		return print.Code;
	}

	/// <summary>
	/// The sums a match leans on, each on its own, so a mismatch names its cause. Then the system's own maths,
	/// which is known to differ between devices and must stay out of the match (see DMath).
	/// </summary>
	static (List<(string name, string code)> match, List<(string name, string code)> system) MathCodes()
	{
		var codes = new List<(string, string)>();
		var system = new List<(string, string)>();
		void Probe(string name, Func<float, float, float> f, List<(string, string)>? into = null)
		{
			var print = Print.New();
			for (int i = 0; i < 4000; i++)
				print.Add(f((i * 137 % 4001 - 2000) / 313f, (i * 71 % 3989 - 1994) / 97f));
			(into ?? codes).Add((name, print.Code));
		}
		Probe("basic", (a, b) => (a * b + a / (b + 100f)) * 1.7f - b);
		Probe("sqrt", (a, b) => Mathf.Sqrt(a * a + b * b));
		Probe("sin", (a, b) => DMath.Sin(a * b));
		Probe("cos", (a, b) => DMath.Cos(a * b));
		Probe("atan2", (a, b) => DMath.Atan2(a, b));
		Probe("sin", (a, b) => Mathf.Sin(a * b), system);
		Probe("cos", (a, b) => Mathf.Cos(a * b), system);
		Probe("atan2", (a, b) => Mathf.Atan2(a, b), system);
		Probe("pow", (a, b) => Mathf.Pow(Mathf.Abs(a) + 0.1f, 3f), system);
		Probe("exp", (a, b) => Mathf.Exp(a), system);

		var track = Print.New();
		var lane = MapData.Load("res://data/maps/meadow-loop.json").Lanes[0];
		track.Add(lane.Length);
		for (float d = 0f; d < lane.Length; d += 3.7f) track.Add(lane.At(d));
		for (float x = 40f; x < MapData.Width; x += 97f) track.Add(lane.Curve.GetClosestPoint(new Vector2(x, x % MapData.Height)));
		codes.Add(("track", track.Code));
		return (codes, system);
	}

	/// <summary>Covers the yard while the check runs. Returns the line that reports on it.</summary>
	Label ShowSyncScreen()
	{
		var cover = new ColorRect { Color = new Color("1b2a12"), MouseFilter = MouseFilterEnum.Stop };
		cover.SetAnchorsPreset(LayoutPreset.FullRect);
		var center = new CenterContainer();
		center.SetAnchorsPreset(LayoutPreset.FullRect);
		cover.AddChild(center);
		var col = new VBoxContainer();
		col.AddThemeConstantOverride("separation", 28);
		center.AddChild(col);
		col.AddChild(Words("Phone check", 56, Cream));
		var status = Words("Starting…", 40, Cream);
		col.AddChild(status);
		var close = TextButton("Close", 30, new Color("ffc83d"), new Color("3a2606"), new Vector2(260, 84));
		close.SizeFlagsHorizontal = SizeFlags.ShrinkCenter;
		close.Pressed += Leave;
		col.AddChild(close);
		AddChild(cover);
		return status;
	}
}
