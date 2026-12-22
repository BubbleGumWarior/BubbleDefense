using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

namespace BubbleDefense;

/// <summary>
/// Dev only: `godot --headless --path game res://scenes/Yard.tscn -- --sim=mods` sets up a small scene
/// for every hero mod, checks that it does what its card says and prints PASS or FAIL for each.
/// </summary>
public partial class Battle
{
	int _failed;

	void Check(string mod, string what, bool ok, string seen = "")
	{
		if (!ok) _failed++;
		GD.Print($"{(ok ? "PASS" : "FAIL")} {mod}: {what}{(seen == "" ? "" : $" ({seen})")}");
	}

	/// <summary>A clean yard with just this hero, standing and ready.</summary>
	Hero Stage(string id, string? mod, int level = 10)
	{
		Restart();
		Time = 0f;
		GD.Seed(1);
		_wave = 1;
		_heroDef = GameData.HeroById(id);
		_heroMods = GameData.ModsFor(_heroDef, mod == null ? Array.Empty<string>() : new[] { mod });
		_coins = 10_000_000;
		var hero = (Hero)Place(_heroDef, FindSpot(_heroDef, careless: false)!.Value);
		hero.SetLevel(level);
		Run(1f);
		return hero;
	}

	void Run(float seconds)
	{
		for (float t = 0f; t < seconds; t += SimStep)
		{
			Time += SimStep;
			_lives = 1_000_000;
			Simulate(SimStep);
		}
	}

	Bubble Put(float dist, int layers, BubbleKind kind = BubbleKind.Drifter, bool mirage = false)
	{
		var b = new Bubble { Kind = kind, Layers = layers, Mirage = mirage, Dist = dist };
		Walk(b, _map.Lanes[0]);
		return b;
	}

	Tower PutBug(string id, Vector2 near)
	{
		var def = GameData.Towers.First(t => t.Id == id);
		var bug = Place(def, NearestSpot(near, def.Footprint));
		return bug;
	}

	/// <summary>Places along the track, every 10 units.</summary>
	IEnumerable<float> Track() => Enumerable.Range(0, (int)(TrackLength / 10f)).Select(i => i * 10f);
	float Closest(Vector2 to) => Track().MinBy(d => PointAlong(d).DistanceTo(to));
	float Farthest(Vector2 from) => Track().Where(d => d < TrackLength - 600f).MaxBy(d => PointAlong(d).DistanceTo(from));

	void CheckMods()
	{
		GameData.Economy = new Economy { StartCoins = 10_000_000, StartLives = 1_000_000, Pay = new() { new PayStep { FromRound = 1, CoinsPerLayer = 1f } } };
		GameData.HeroRules.XpPerSecond = GameData.HeroRules.XpPerPop = 0f;
		_alwaysDay = true;
		_failed = 0;
		CheckHoney();
		CheckStag();
		CheckLuna();
		CheckVex();
		CheckQueen();
		CheckMonarch();
		CheckSilk();
		CheckRolo();
		CheckDot();
		foreach (var def in GameData.Heroes) Soak(def);
		GD.Print(_failed == 0 ? "MODS all checks passed" : $"MODS {_failed} checks FAILED");
	}

	/// <summary>Real waves, day into night, with all of a hero's mods on: nothing may break and the hero must play a part.</summary>
	void Soak(HeroDef def)
	{
		Restart();
		Time = 0f;
		GD.Seed(1);
		_alwaysDay = false;
		_heroDef = def;
		_heroMods = def.Mods;
		_coins = 10_000_000;
		var hero = (Hero)Place(def, FindSpot(def, careless: false)!.Value);
		hero.SetLevel(10);
		foreach (var id in new[] { "bee", "beetle", "firefly", "lanternbug", "spittlebug", "dragonfly", "cricket" })
			PutBug(id, hero.Position + Vector2.FromAngle(_towers.Count) * 150f);
		int casts = 0;
		for (_wave = 15; _wave < 30;)
		{
			SendWave();
			for (float clock = 0f; RoundRunning && clock < 200f; clock += SimStep)
			{
				Run(0.001f);
				if (!hero.CanCast || _bubbles.Count < 4) continue;
				var lead = _bubbles.MaxBy(b => b.Ahead)!.Pos;
				// Monarch needs somewhere free to land.
				var spot = def.Id == "monarch" ? FindSpot(def, careless: true) ?? hero.Position : lead;
				_by = hero;
				if (hero.Cast(this, spot) == null) casts++;
				_by = null;
			}
		}
		Check($"{def.Name}, all three mods", "plays rounds 16 to 30", _towers.Contains(hero) && casts + (hero.HasAbility ? 0 : 1) > 0 && hero.HeroPops > 0,
			$"{casts} casts, {hero.HeroPops} hero pops of {_pops}");
		_alwaysDay = true;
	}

	void CheckHoney()
	{
		int Hurt(string? mod)
		{
			var h = Stage("honey", mod, level: 5);
			_shots.Clear();
			var pack = Enumerable.Range(0, 8).Select(_ => Put(Closest(h.Position), 10)).ToList();
			Run(0.3f);
			return pack.Count(b => b.Layers < 10);
		}
		int plain = Hurt(null), lance = Hurt("lance");
		Check("Lance Sting", "one sting goes through a whole pack", lance == 8 && plain <= 2, $"plain {plain}, mod {lance} of 8");

		var honey = Stage("honey", "honeyPot");
		Check("Honey Pot", "is aimed and renames the ability", honey.NeedsSpot && honey.AbilityName == "Honey Pot");
		float far = Farthest(honey.Position);
		var stuck = Put(far, 10);
		_by = honey;
		string? why = honey.Cast(this, PointAlong(far));
		_by = null;
		Run(0.2f);
		Check("Honey Pot", "slows without popping", why == null && stuck.Velocity < 105f * stuck.SpeedMul * 0.6f && stuck.Layers == 10, $"speed {stuck.Velocity:0}");

		var hive = Stage("honey", "hiveMind");
		var near = PutBug("bee", hive.Position + new Vector2(110, 0));
		var away = PutBug("bee", PointAlong(Farthest(hive.Position)));
		Run(0.1f);
		Check("Hive Mind", "only Bees near her speed up", near.RateBuff > 1.2f && away.RateBuff == 1f, $"near {near.RateBuff:0.00}, far {away.RateBuff:0.00}");
		string slower = hive.StatsText, usual = Stage("honey", null).StatsText;
		Check("Hive Mind", "her own attack is slower", slower != usual, slower);
	}

	void CheckStag()
	{
		// Two bubbles in reach on well separated sides of him.
		(float a, float b) Sides(Hero h)
		{
			var reach = Track().Where(d => PointAlong(d).DistanceTo(h.Position) <= h.Range - 20f).ToList();
			var pairs = reach.SelectMany(a => reach, (a, b) => (a, b));
			return pairs.MaxBy(p => Mathf.Abs(Mathf.AngleDifference((PointAlong(p.a) - h.Position).Angle(), (PointAlong(p.b) - h.Position).Angle())));
		}
		(int hit, float spread) Swung(string? mod)
		{
			var h = Stage("stag", mod, level: 1);
			var (a, b) = Sides(h);
			float spread = Mathf.Abs(Mathf.AngleDifference((PointAlong(a) - h.Position).Angle(), (PointAlong(b) - h.Position).Angle()));
			var pair = new[] { Put(a, 20), Put(b, 20) };
			Run(0.1f);
			return (pair.Count(x => x.Layers < 20), spread);
		}
		var plain = Swung(null);
		var round = Swung("fullCircle");
		Check("Full Circle", "one swipe reaches both sides", round.hit == 2 && plain.hit == 1, $"plain {plain.hit}, mod {round.hit}, {Mathf.RadToDeg(plain.spread):0} degrees apart");

		var stag = Stage("stag", "jawLock");
		float at = Closest(stag.Position);
		var small = Put(at, 5);
		var big = Put(at, 20, BubbleKind.Froth);
		_by = stag;
		string? why = stag.Cast(this, stag.Position);
		_by = null;
		Check("Jaw Lock", "takes the toughest bubble whole and leaves the rest", why == null && big.Dead && !small.Dead && small.Layers == 5);

		var warm = Stage("stag", "momentum");
		string cold = warm.StatsText;
		float spot = Closest(warm.Position);
		for (int i = 0; i < 60; i++) { _bubbles.Clear(); Put(spot, 20); Run(0.25f); }
		string hot = warm.StatsText;
		_bubbles.Clear();
		Run(5f);
		Check("Momentum", "speeds up while hitting and cools when idle", hot != cold && warm.StatsText == cold, $"cold [{cold.Split('·')[0].Trim()}] warm [{hot.Split('·')[0].Trim()}]");
	}

	void CheckLuna()
	{
		var luna = Stage("luna", "dazzleDust");
		var b = Put(Closest(luna.Position), 6);
		float stopped = 1f;
		for (int i = 0; i < 20; i++) { Run(0.1f); if (b.Dazzled) stopped = Mathf.Min(stopped, b.Velocity); }
		Check("Dazzle Dust", "stops the bubble and pops nothing", b.Dazzled && b.Layers == 6 && stopped == 0f, $"layers {b.Layers}");
		float after = b.Dist;
		Run(1f);
		Check("Dazzle Dust", "only stops it once", b.Dist > after);

		var moon = Stage("luna", "fullMoon");
		Check("Full Moon", "needs no aiming", !moon.NeedsSpot);
		_alwaysDay = false;
		_wave = 18;
		var dark = Put(Farthest(moon.Position), 5, mirage: true);
		Run(2.3f);
		bool wasDark = !dark.Lit, wasHazy = dark.Hazy;
		_by = moon;
		string? why = moon.Cast(this, moon.Position);
		_by = null;
		Run(0.2f);
		Check("Full Moon", "lights a far bubble and holds a Mirage solid", why == null && wasDark && wasHazy && dark.Lit && !dark.Hazy,
			$"cast {why ?? "ok"}, dark {wasDark}, hazy {wasHazy}, lit {dark.Lit}, still hazy {dark.Hazy}, dead {dark.Dead}");
		Run(10f);
		var later = Put(Farthest(moon.Position), 5);
		Run(0.1f);
		Check("Full Moon", "wears off", !later.Lit);
		_alwaysDay = true;

		(Tower bee, Tower fly) Glow(string? mod)
		{
			var h = Stage("luna", mod);
			var bee = PutBug("bee", h.Position + new Vector2(120, 0));
			var fly = PutBug("firefly", h.Position + new Vector2(-120, 0));
			Run(0.1f);
			return (bee, fly);
		}
		var (bee0, fly0) = Glow(null);
		float plainBee = bee0.RateBuff, plainFly = fly0.DamageBuff;
		var (bee1, fly1) = Glow("sharedGlow");
		Check("Shared Glow", "a Bee speeds up too, a Firefly gets less than before", plainBee == 1f && bee1.RateBuff > 1f && fly1.DamageBuff > 1f && fly1.DamageBuff < plainFly,
			$"Bee {plainBee:0.00} to {bee1.RateBuff:0.00}, Firefly {plainFly:0.00} to {fly1.DamageBuff:0.00}");
	}

	void CheckVex()
	{
		foreach (var (level, rate) in new[] { (1, 1), (20, 20) })
		{
			var h = Stage("vex", null, level);
			float held = Farthest(h.Position);
			var victim = Put(held, 200);
			Envenom(victim, h);
			// Held in place, or at this many layers it would walk off the end before the count is done.
			void Hold() { for (int i = 0; i < 20; i++) { victim.Dist = held; Run(0.1f); } }
			Hold();
			int first = 200 - victim.Layers;
			Hold();
			int second = 200 - victim.Layers - first;
			Check($"Poison at level {level}", $"pops {rate} a second and does not wear off", Math.Abs(first - 2 * rate) <= 1 && Math.Abs(second - 2 * rate) <= 1, $"{first} then {second} layers in 2 s each");
		}

		// A bubble lost by a poisoned one and a clean one to the same 4-layer hit, from another bug and from Vex.
		int Hit(string? mod, bool poisoned, bool byVex = false)
		{
			var h = Stage("vex", mod);
			var b = Put(Farthest(h.Position), 100);
			if (poisoned) Envenom(b, h);
			_by = byVex ? h : null;
			Pop(b, 4f, Colors.White);
			_by = null;
			return 100 - b.Layers;
		}
		int clean = Hit(null, false), soft = Hit(null, true), own = Hit(null, true, byVex: true);
		Check("Softening Venom", "other bugs take 25% more off a poisoned bubble, Vex does not", clean == 4 && soft == 5 && own == 4, $"clean {clean}, poisoned {soft}, own {own}");

		(bool moved, int hit) Leapt(string? mod)
		{
			var h = Stage("vex", mod);
			float away = Farthest(h.Position);
			var host = Put(away, 5);
			var next = Put(away, 50);
			Envenom(host, h);
			Destroy(host);
			return (next.VenomBy == h, Hit(mod, true));
		}
		var stays = Leapt(null);
		var leaps = Leapt("venomLeap");
		Check("Venom Leap", "the poison moves on, in place of the extra damage", !stays.moved && leaps.moved && leaps.hit == 4, $"moved {stays.moved} to {leaps.moved}, hit {stays.hit} to {leaps.hit}");

		(int stung, float rate) Stung(string? mod)
		{
			var h = Stage("vex", mod);
			float at = Closest(h.Position);
			var pack = Enumerable.Range(0, 4).Select(_ => Put(at, 50)).ToList();
			Run(0.1f);
			return (pack.Count(b => b.Poisoned), pack.Max(b => b.VenomRate));
		}
		var single = Stung(null);
		var twin = Stung("twinSting");
		Check("Twin Sting", "one sting poisons two bubbles, at half speed", single.stung == 1 && twin.stung == 2 && Mathf.IsEqualApprox(twin.rate, single.rate / 2f), $"{single.stung} at {single.rate:0.#} to {twin.stung} at {twin.rate:0.#}");

		(float speed, float glow) Poisoned(string? mod)
		{
			var h = Stage("vex", mod);
			var b = Put(Farthest(h.Position), 100);
			Envenom(b, h);
			Run(0.2f);
			return (b.Velocity / b.SpeedMul, b.GlowTime);
		}
		var plain = Poisoned(null);
		var numb = Poisoned("numbingVenom");
		Check("Numbing Venom", "poisoned bubbles slow down and stop glowing", numb.speed < plain.speed * 0.75f && plain.glow > 0f && numb.glow <= 0f, $"speed {plain.speed:0} to {numb.speed:0}");
	}

	void CheckQueen()
	{
		(int near, int far) Patrolled(string? mod)
		{
			var h = Stage("queen", mod);
			var near = Put(Closest(h.Position), 20);
			var far = Put(Farthest(h.Position), 20);
			Run(3f);
			return (20 - near.Layers, 20 - far.Layers);
		}
		var plain = Patrolled(null);
		var guard = Patrolled("royalGuard");
		Check("Royal Guard", "helpers hit together by her and leave the far track alone", guard.far == 0 && plain.far > 0 && guard.near > plain.near, $"near {plain.near} to {guard.near}, far {plain.far} to {guard.far}");

		var queen = Stage("queen", "royalDecree");
		var bee = PutBug("bee", PointAlong(Farthest(queen.Position)));
		Put(0f, 5);
		_by = queen;
		string? why = queen.Cast(this, queen.Position);
		_by = null;
		Run(0.1f);
		float during = bee.RateBuff;
		Run(12f);
		Check("Royal Decree", "speeds up a Bee across the yard, then ends", why == null && during >= 1.5f && bee.RateBuff == 1f, $"{during:0.00} then {bee.RateBuff:0.00}");

		float Paid(string? mod)
		{
			var h = Stage("queen", mod);
			_bubbles.Clear();
			int coins = _coins, pops = _pops;
			// Spread along the whole track, so every helper has something to pop.
			for (float d = 100f; d < TrackLength - 600f; d += 150f) Put(d, 20);
			Run(3f);
			return (_coins - coins) / (float)Math.Max(1, _pops - pops);
		}
		float usual = Paid(null), taxed = Paid("hiveTax");
		Check("Hive Tax", "her bees' pops pay half as many coins again", taxed > usual * 1.4f && taxed < usual * 1.6f, $"{usual:0.00} to {taxed:0.00} a layer, {_pops} pops");
		string helpers = Stage("queen", "hiveTax").StatsText;
		Check("Hive Tax", "costs a helper", helpers.Contains("4 helpers") && Stage("queen", null).StatsText.Contains("5 helpers"));
	}

	void CheckMonarch()
	{
		var gust = Stage("monarch", "wingGust");
		float at = Closest(gust.Position);
		var blown = Put(at, 10);
		var free = Put(at, 10);
		_bubbles.Remove(free);
		Run(1.5f);
		float unhindered = at + 105f * blown.SpeedMul * 1.5f;
		Check("Wing Gust", "pushes a bubble back without popping it", blown.Layers == 10 && blown.Dist < unhindered - 30f, $"{unhindered - blown.Dist:0} behind");

		(bool hit, float cooldown) Flight(string? mod)
		{
			var h = Stage("monarch", mod);
			var from = h.Position;
			// Somewhere far enough off that the way there crosses the track.
			var spots = Enumerable.Range(0, 400).Select(i => new Vector2(80 + i % 20 * 70, 80 + i / 20 * 45))
				.Where(p => SpotProblem(p, h.Def.Footprint, h) == null && p.DistanceTo(from) > 300f);
			float Gap(Vector2 to) => Track().Min(d => Geometry2D.GetClosestPointToSegment(PointAlong(d), from, to).DistanceTo(PointAlong(d)) + (PointAlong(d).DistanceTo(from) > h.Range + 60f ? 0f : 1000f));
			var goal = spots.MinBy(Gap);
			float cross = Track().Where(d => PointAlong(d).DistanceTo(from) > h.Range + 60f)
				.MinBy(d => Geometry2D.GetClosestPointToSegment(PointAlong(d), from, goal).DistanceTo(PointAlong(d)));
			var b = Put(cross, 20);
			_by = h;
			h.Cast(this, goal);
			_by = null;
			float cooldown = h.CooldownLeft;
			while (h.Flying) { b.Dist = cross; Run(0.001f); }
			return (b.Layers < 20, cooldown);
		}
		var plain = Flight(null);
		var strafe = Flight("strafingRun");
		Check("Strafing Run", "the flight itself strips layers, on a longer cooldown", !plain.hit && strafe.hit && strafe.cooldown > plain.cooldown * 1.2f, $"cooldown {plain.cooldown:0} to {strafe.cooldown:0} s");

		var fresh = Stage("monarch", "freshLanding");
		var bee = PutBug("bee", fresh.Position + new Vector2(110, 0));
		Run(0.1f);
		float early = bee.RateBuff;
		for (int i = 0; i < 20; i++) { _bubbles.Clear(); Put(0f, 1); Run(1f); }
		Check("Fresh Landing", "a big boost that fades to nothing", early > 1.4f && bee.RateBuff == 1f, $"{early:0.00} then {bee.RateBuff:0.00}");
	}
	/// <summary>A distance along the track that is well inside the hero's reach but not on top of it.</summary>
	float InReach(Hero h, float from = 120f) => Track().First(d => { float far = PointAlong(d).DistanceTo(h.Position); return far >= from && far <= h.Range - 30f; });

	void CheckSilk()
	{
		int Strands(string? mod)
		{
			var h = Stage("silk", mod, level: 5);
			_shots.Clear();
			float at = InReach(h);
			Put(at, 20);
			Put(at + 30f, 20);
			Run(SimStep);
			return _shots.Count;
		}
		int one = Strands(null), two = Strands("twinStrand");
		Check("Twin Strand", "a second bolt flies at the next bubble", one == 1 && two == 2, $"{one} bolt to {two}");
		Check("Twin Strand", "her attack is slower", Stage("silk", "twinStrand").StatsText != Stage("silk", null).StatsText);

		var plainWeb = Stage("silk", null);
		Check("Cocoon", "the usual ability is aimed at a spot", plainWeb.NeedsSpot);
		var cocoon = Stage("silk", "cocoon");
		var far = Put(Farthest(cocoon.Position), 10);
		var near = Put(Closest(cocoon.Position), 10);
		_by = cocoon;
		string? why = cocoon.Cast(this, cocoon.Position);
		_by = null;
		Check("Cocoon", "needs no aiming and stops bubbles all over the track without popping them",
			!cocoon.NeedsSpot && why == null && far.FreezeLeft > 2f && near.FreezeLeft > 2f && far.Layers == 10, $"cast {why ?? "ok"}, stopped {far.FreezeLeft:0.0} s");

		(float held, int lost) Webbed(string? mod)
		{
			var h = Stage("silk", mod);
			var b = Put(InReach(h), 100);
			Run(0.4f);
			int before = b.Layers;
			Pop(b, 20f, Colors.White);
			return (b.SlowLeft, before - b.Layers);
		}
		var usual = Webbed(null);
		var longer = Webbed("longSilk");
		Check("Long Silk", "webs hold much longer, for a smaller bonus", longer.held > usual.held * 1.6f && longer.lost < usual.lost && usual.lost > 20,
			$"held {usual.held:0.0} to {longer.held:0.0} s, a 20 layer hit took {usual.lost} to {longer.lost}");
	}

	void CheckRolo()
	{
		int Rolled(string? mod)
		{
			var h = Stage("rolo", mod, level: 5);
			var pack = Enumerable.Range(0, 8).Select(_ => Put(InReach(h), 20)).ToList();
			Run(0.6f);
			return pack.Count(b => b.Layers < 20);
		}
		int plain = Rolled(null), boulder = Rolled("boulder");
		Check("Boulder", "the ball goes through a whole pack", boulder == 8 && plain <= 5, $"{plain} to {boulder} of 8");

		(float dist, string stats) Knocked(string? mod)
		{
			var h = Stage("rolo", mod);
			var b = Put(InReach(h), 40);
			Run(0.6f);
			return (b.Dist, h.StatsText);
		}
		var soft = Knocked(null);
		var heavy = Knocked("ballast");
		Check("Ballast", "the ball knocks a bubble much further back", heavy.dist < soft.dist - 30f && heavy.stats != soft.stats, $"{soft.dist - heavy.dist:0} further");

		var roll = Stage("rolo", null);
		var rock = Stage("rolo", "rockfall");
		Check("Rockfall", "is aimed, where the ball down every track is not", rock.NeedsSpot && !roll.NeedsSpot);
		float spot = Farthest(rock.Position);
		var pack2 = Enumerable.Range(0, 6).Select(_ => Put(spot, 20)).ToList();
		var before = pack2.Select(b => b.Dist).ToList();
		_by = rock;
		string? why = rock.Cast(this, PointAlong(spot));
		_by = null;
		bool crushed = pack2.All(b => !b.Dead && b.Layers < 20), pushed = pack2.Select((b, i) => before[i] - b.Dist).All(d => d > 50f);
		Check("Rockfall", "crushes a patch and pushes it back", why == null && crushed && pushed, $"cast {why ?? "ok"}, layers {pack2[0].Layers}, back {before[0] - pack2[0].Dist:0}");
	}

	void CheckDot()
	{
		int Spots(string? mod)
		{
			var h = Stage("dot", mod, level: 5);
			_shots.Clear();
			float at = InReach(h);
			Put(at, 20);
			Put(at + 30f, 20);
			Run(SimStep);
			return _shots.Count;
		}
		int one = Spots(null), two = Spots("spotVolley");
		Check("Spot Volley", "a second spot flies at the next bubble", one == 1 && two == 2, $"{one} spot to {two}");
		Check("Spot Volley", "her attack is slower", Stage("dot", "spotVolley").StatsText != Stage("dot", null).StatsText);

		// Her spots hit harder on a bubble in the last quarter of the track than on one earlier on.
		int Struck(float share)
		{
			var h = Stage("dot", null);
			float at = TrackLength * share;
			h.MoveTo(NearestSpot(PointAlong(at), h.Def.Footprint));
			var b = Put(at, 100);
			if (h.Position.DistanceTo(b.Pos) > h.Range) GD.Print($"FAIL Last Stand: the bubble at {share:0.00} is out of reach");
			Run(0.4f);
			return 100 - b.Layers;
		}
		int early = Struck(0.4f), late = Struck(0.88f);
		Check("Last Stand", "bubbles in the last quarter of the track lose extra layers", late == early + 2 && early > 0, $"{early} layers early, {late} late");

		// One bubble gets through, and what it cost.
		int Leak(out Bubble b)
		{
			b = Put(TrackLength - 1f, 40);
			_lives = 1_000_000;
			Time += SimStep;
			Simulate(SimStep);
			return 1_000_000 - _lives;
		}
		var charm = Stage("dot", null);
		int paid = Leak(out var leaked);
		Check("Lucky Charm", "a leak costs fewer lives", paid == leaked.Layers - charm.Charm && charm.Charm >= 1, $"{paid} lives for {leaked.Layers} layers, charm {charm.Charm}");

		var ward = Stage("dot", null);
		_by = ward;
		string? why = ward.Cast(this, ward.Position);
		_by = null;
		int free = Leak(out _);
		Run(12f);
		int after = Leak(out _);
		Check("Guardian Ward", "a leak costs nothing while it lasts, then costs again", why == null && free == 0 && after > 0, $"{free} while warded, {after} after");

		var mend = Stage("dot", "mend");
		_lives = 500_000;
		_by = mend;
		string? healed = mend.Cast(this, mend.Position);
		_by = null;
		Check("Mend", "gives lives back and leaves no ward", healed == null && _lives > 500_000 && _lives <= 500_000 + 8 && WardLeft == 0f, $"{_lives - 500_000} lives");

		var check = Stage("dot", "spotCheck");
		int unspared = Leak(out var spotLeak);
		Check("Spot Check", "her spots pass through more bubbles, but nothing is taken off a leak",
			check.Charm == 0 && unspared == spotLeak.Layers && check.StatsText.Contains($"Pierce: {charm.Pierce + 2}"), $"{unspared} lives for {spotLeak.Layers} layers");
	}
}
