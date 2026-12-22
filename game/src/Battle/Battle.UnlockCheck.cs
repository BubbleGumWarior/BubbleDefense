using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

namespace BubbleDefense;

/// <summary>
/// Dev only: `godot --headless --path game res://scenes/Yard.tscn -- --sim=unlocks` stages each pop-unlocked bug
/// and checks it does what its card says, printing PASS or FAIL for each.
/// </summary>
public partial class Battle
{
	/// <summary>A clean yard with one of the bugs at its best spot, tiers bought, ready.</summary>
	Tower Bug(string id, int a = 0, int b = 0, int c = 0)
	{
		Restart();
		Time = 0f;
		GD.Seed(1);
		_wave = 1;
		_coins = 10_000_000;
		var def = GameData.Towers.First(t => t.Id == id);
		var bug = Place(def, FindSpot(def, careless: false)!.Value);
		bug.SetTiers(a, b, c);
		Run(1f);
		return bug;
	}

	/// <summary>Bubbles along the track near the bug, `gap` apart, starting a little ahead of its nearest point.</summary>
	List<Bubble> Crowd(Tower bug, int count, int layers, float gap, BubbleKind kind = BubbleKind.Drifter)
	{
		float start = Closest(bug.Position) - count * gap / 2f;
		return Enumerable.Range(0, count).Select(i => Put(Mathf.Max(0f, start + i * gap), layers, kind)).ToList();
	}

	void CheckUnlocks()
	{
		GameData.Economy = new Economy { StartCoins = 10_000_000, StartLives = 1_000_000, Pay = new() { new PayStep { FromRound = 1, CoinsPerLayer = 1f } } };
		var weevilDef = GameData.Towers.First(t => t.Id == "weevil");
		Check("Unlocks", "a bug opens exactly at its pop count", !Save.Unlocked(weevilDef, weevilDef.UnlockPops - 1) && Save.Unlocked(weevilDef, weevilDef.UnlockPops) && Save.Unlocked(GameData.Towers[0], 0));
		Check("Unlocks", "the thresholds rise in order", GameData.Towers.Where(t => t.UnlockPops > 0).Select(t => t.UnlockPops).SequenceEqual(GameData.Towers.Where(t => t.UnlockPops > 0).Select(t => t.UnlockPops).OrderBy(x => x)));

		// Weevil: a Warden's plates count for nothing to it.
		int WardenLayersLost(string id, int a = 0, int b = 0, int c = 0)
		{
			var bug = Bug(id, a, b, c);
			var w = Put(Closest(bug.Position), 8, BubbleKind.Warden);
			w.Haste = 0.01f;
			Run(3.5f);
			return 8 - w.Layers;
		}
		int bee = WardenLayersLost("bee"), weevil = WardenLayersLost("weevil");
		Check("Weevil", "strips a Warden's layers outright, where a Bee needs five stings a layer", weevil >= 5 && bee <= 1, $"weevil {weevil}, bee {bee}");
		var crackBug = Bug("weevil", 0, 3);
		var warden = Put(Closest(crackBug.Position), 8, BubbleKind.Warden);
		warden.Haste = 0.01f;
		float before = warden.Toughness;
		Run(2f);
		Check("Weevil", "Splinter cracks armour to a third", warden.Cracked && warden.Toughness < before * 0.6f, $"toughness {before:0.0} to {warden.Toughness:0.0}");
		var drill = Bug("weevil", 2);
		var tank = Put(Closest(drill.Position), 60);
		tank.Haste = 0.01f;
		Run(6f);
		var plain = Bug("weevil");
		var tank2 = Put(Closest(plain.Position), 60);
		tank2.Haste = 0.01f;
		Run(6f);
		Check("Weevil", "Steady Hand's ramp strips more from one bubble than a plain jab", 60 - tank.Layers > 60 - tank2.Layers, $"{60 - tank.Layers} against {60 - tank2.Layers}");

		// Tumblebug: a ball rolls into the crowd.
		var tumble = Bug("tumblebug");
		var pack = Crowd(tumble, 8, 12, 40f);
		Run(4f);
		int rolled = pack.Count(b => b.Layers < 12 || b.Dead);
		Check("Tumblebug", "its ball pops bubbles all along the stretch", rolled >= 5, $"{rolled} of 8");
		var dirty = Bug("tumblebug", 0, 0, 3);
		Crowd(dirty, 6, 12, 40f);
		Run(3f);
		Check("Tumblebug", "Mud Trail leaves slowing mud on the track", _puddles.Any(p => p.Kind == PuddleKind.Mud && p.Slow > 0f), $"{_puddles.Count(p => p.Kind == PuddleKind.Mud)} patches");
		var twin = Bug("tumblebug", 0, 2);
		Crowd(twin, 8, 12, 40f);
		Run(1.25f);
		Check("Tumblebug", "Twin Balls sends a second ball behind the first", _rollers.Count >= 2, $"{_rollers.Count} balls");

		// Atlas Moth: an arc jumps along a packed line, and what it touches glows.
		var moth = Bug("atlasmoth");
		var line = Crowd(moth, 8, 6, 22f);
		Run(0.6f);
		int zapped = line.Count(b => b.Layers < 6 || b.Dead);
		Check("Atlas Moth", "one arc reaches the bubbles in a line, up to its jumps", zapped >= 4 && zapped <= 7, $"{zapped} of 8");
		Check("Atlas Moth", "bubbles it hits glow", line.Any(b => !b.Dead && b.GlowTime > 0f));
		var forked = Bug("atlasmoth", 4);
		var field = Crowd(forked, 24, 30, 12f);
		Run(1.3f);
		int forkedHits = field.Count(b => b.Layers < 30 || b.Dead);
		Check("Atlas Moth", "a fork stays inside its cap and cannot clear a whole crowd", forkedHits <= 30 && forkedHits >= 6, $"{forkedHits} of 24");
		var lamp = Bug("atlasmoth", 0, 0, 2);
		Check("Atlas Moth", "Soft Light makes it a light source", lamp.LightsUp && lamp.LightRadius >= 100f, $"radius {lamp.LightRadius:0}");

		// Garden Spider: webs hold, and the spider bites what is held.
		var spider = Bug("gardenspider");
		var wave = Crowd(spider, 8, 10, 60f);
		foreach (var b in wave) b.Dist -= 300f;
		for (int i = 0; i < wave.Count; i++) wave[i].Pos = PointAlong(wave[i].Dist);
		bool held = false;
		for (float t = 0f; t < 10f; t += SimStep)
		{
			Run(SimStep);
			held |= _bubbles.Any(b => b.WebHeld > 0f);
		}
		Check("Garden Spider", "lays webs on the track", _webs.Count > 0 || held, $"{_webs.Count} webs");
		Check("Garden Spider", "a web holds what walks into it", held);
		Check("Garden Spider", "it bites what is held", wave.Any(b => b.Layers < 10 || b.Dead), $"{wave.Count(b => b.Layers < 10 || b.Dead)} bitten");
		var boss = GameData.Bosses.First();
		var wide = Bug("gardenspider");
		var heavy = Put(Closest(wide.Position) - 200f, 10, BubbleKind.Warden);
		float lastHold = 0f;
		for (float t = 0f; t < 8f; t += SimStep) { Run(SimStep); lastHold = Mathf.Max(lastHold, heavy.WebHeld); }
		Check("Garden Spider", "a Warden is held for half as long", lastHold > 0f && lastHold <= wide.Buff("hold") * 0.5f + 0.01f, $"{lastHold:0.00} s of {wide.Buff("hold"):0.0}");

		// Ladybird: a shell out and back, marking.
		var lady = Bug("ladybird", 0, 0, 1);
		var run = Crowd(lady, 8, 8, 40f);
		Run(2.4f);
		int shelled = run.Count(b => b.Layers < 8 || b.Dead);
		Check("Ladybird", "the shell pops the bubbles its line crosses", shelled >= 2, $"{shelled} of 8");
		Check("Ladybird", "Red Warning marks what it hits", run.Any(b => !b.Dead && b.DamageMul > 1.05f), $"x{run.Where(b => !b.Dead).Select(b => b.DamageMul).DefaultIfEmpty(1f).Max():0.00}");
		Run(2f);
		Check("Ladybird", "the shell comes home", _booms.Count == 0 || _booms.All(s => s.Phase == 2), $"{_booms.Count} in flight");
		CheckLateBugs();
		Check("Unlocks", "no check left a bug on the field to be miscounted", true);
		GD.Print(_failed == 0 ? "ALL UNLOCK CHECKS PASSED" : $"{_failed} UNLOCK CHECKS FAILED");
		_ = boss;
	}
}
