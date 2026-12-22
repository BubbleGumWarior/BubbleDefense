using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

namespace BubbleDefense;

/// <summary>
/// Dev only: the upgrade probes and the unlock checks for the six bugs past 1,200,000 pops
/// (<c>--sim=towers</c> asks <see cref="LateProbe"/> first; <c>--sim=unlocks</c> runs <see cref="CheckLateBugs"/>).
/// </summary>
public partial class Battle
{
	// ------------------------------------------------------------ scenes

	/// <summary>The coins a cleared round pays, with this many in hand.</summary>
	float RoundPay(Tower bug, int coins)
	{
		_ = bug;
		_coins = coins;
		int before = _coins;
		Put(TrackLength / 2f, 1).Haste = 0.001f;
		_toSpawn = 0;
		_roundLive = true;
		_bubbles.Clear();
		Run(0.5f);
		return _coins - before;
	}

	/// <summary>A pit goes off on the middle of a packed crowd; the layers it took.</summary>
	float PitLost(Tower bug)
	{
		var crowd = Row(bug, 40, 10f);
		_by = bug;
		bug.PitSnap(this, crowd[20].Pos, 36f);
		_by = null;
		return Lost(crowd, 300);
	}

	List<Bubble> PitCrowd(Tower bug) => Row(bug, 24, 12f);

	/// <summary>Seconds until the Antlion has two pits down, with a long line of walkers coming.</summary>
	float PitClock(Tower bug)
	{
		Walkers(bug, 60, 40f);
		// The first pit comes quickly whatever the pace, so time the fifth, or the last it has room for.
		int goal = Math.Min(5, Mathf.RoundToInt(bug.Stat("pits")));
		float from = Time, at = 60f;
		Steps(60f, () => { if (at >= 60f && PitsOf(bug) >= goal) at = Time - from; });
		return at;
	}

	/// <summary>The first pit the Antlion digs, after something has walked into it.</summary>
	Pit? FirstPit(Tower bug)
	{
		Walkers(bug, 30, 34f);
		for (float t = 0f; t < 12f && PitsOf(bug) == 0; t += SimStep) Run(SimStep);
		return _pits.FirstOrDefault(p => p.Owner == bug);
	}

	float Softened(Tower bug)
	{
		var w = Still(Closest(bug.Position), 300, BubbleKind.Warden);
		float low = w.Toughness;
		Steps(5f, () => low = Mathf.Min(low, w.Toughness));
		return low;
	}

	// ------------------------------------------------------------ upgrade probes

	(Func<Tower, float> read, bool up)? LateProbe(string bug, string key, float value)
	{
		bool more = value > 0f;
		(Func<Tower, float>, bool) Up(Func<Tower, float> read) => (read, true);
		(Func<Tower, float>, bool) Down(Func<Tower, float> read) => (read, false);
		switch (key)
		{
			// ---------------- stink bug and whirligig beetle
			case "pierce" when bug is "stinkbug" or "whirligig": return Up(t => t.Pierce);
			case "radius" when bug is "stinkbug" or "whirligig": return (t => MostPuddles(t, p => p.Radius), more);
			case "solid": return Down(t =>
			{
				var m = Put(Closest(t.Position), 300, BubbleKind.Drifter, mirage: true);
				m.Haste = 0.001f;
				float hazy = 0f;
				Steps(10f, () => hazy += m.Hazy ? SimStep : 0f);
				return hazy;
			});
			case "soften": return Down(Softened);
			case "solvent": return Up(t => { t.Position = PointAlong(Closest(t.Position)); Still(Closest(t.Position), 300, BubbleKind.Gloop); Run(1f); return t.RateBuff; });
			case "pullIn" when bug == "whirligig": return Up(t => MostPuddles(t, p => p.PullIn));
			case "sendBack" when bug == "whirligig": return Up(t => MostPuddles(t, p => p.SendBack));
			// A shorter wait is a better one, so read it as how far under a hundred seconds it is.
			case "sendEvery": return Up(t => MostPuddles(t, p => p.SendBack > 0f && p.SendEvery > 0f ? 100f - p.SendEvery : 0f));

			// ---------------- farming ant
			case "farm": return Up(t => RoundPay(t, 1000));
			case "interest": return Up(t => RoundPay(t, 2000));
			case "interestCap": return Up(t => RoundPay(t, 200_000));
			case "honey": return Up(t => Beside(t, "bee").Tip);

			// ---------------- antlion
			case "pops" when bug == "antlion": return Up(PitLost);
			case "pierce" when bug == "antlion": return Up(PitLost);
			case "bossMul" when bug == "antlion": return Up(t => { var b = BossBubble(t); _by = t; t.PitSnap(this, b.Pos, 36f); _by = null; return 4000 - b.Layers; });
			case "rate" when bug == "antlion": return Down(t => t.Def.Cooldown / t.AttackRate);
			case "pitHold": return Up(t => { var c = PitCrowd(t); _by = t; t.PitSnap(this, c[12].Pos, 36f); _by = null; return c.Max(b => b.FreezeLeft); });
			case "pitSlow": return Down(t => { var c = PitCrowd(t); _by = t; t.PitSnap(this, c[12].Pos, 36f); _by = null; return c.Min(b => b.SlowFactor); });
			case "pits": return Up(t => { Walkers(t, 12, 260f); int most = 0; Steps(30f, () => most = Math.Max(most, PitsOf(t))); return most; });
			case "pitWide": return Up(t => { var p = FirstPit(t); return p?.Radius ?? 0f; });
			case "reload": return Down(t =>
			{
				var p = FirstPit(t);
				if (p == null) return 99f;
				Still(Closest(p.Pos), 300).Pos = p.Pos;
				Run(0.5f);
				return p.ReloadMax;
			});

			// ---------------- ant nest
			case "ants": return Up(t => Output(t, 10f));
			case "rest" or "stamina" or "antSpeed": return Up(t => Output(t, 30f));
			// A slam throws the Warden back, so put it where it was each second, or it walks out of range after one.
			case "armourPierce" when bug is "rhinobeetle" or "antnest": return Up(t => { float at = Closest(t.Position); var w = Still(at, 300, BubbleKind.Warden); for (int i = 0; i < 40; i++) { w.Dist = at; w.Pos = PointAlong(at); Run(1f); } return 300 - w.Layers; });
			case "rate" when bug == "rhinobeetle": return Up(t => Output(t, 20f));
			case "cleave": return Up(t => Output(t, 8f));
		}
		return null;
	}

	// ------------------------------------------------------------ unlock checks

	void CheckLateBugs()
	{
		var late = GameData.Towers.Where(t => t.UnlockPops > 1_200_000).ToList();
		Check("Late bugs", "six bugs open past 1.2 million pops, in order", late.Count == 6 && late.Select(t => t.UnlockPops).SequenceEqual(late.Select(t => t.UnlockPops).OrderBy(x => x)), string.Join(", ", late.Select(t => $"{t.Name} {t.UnlockPops / 1_000_000f:0.#}M")));

		// Stink Bug: a cloud rots what stands in it, and it can smell in the dark.
		var stink = Bug("stinkbug");
		var smelly = Crowd(stink, 6, 40, 20f);
		foreach (var b in smelly) b.Haste = 0.001f;
		Run(8f);
		Check("Stink Bug", "its cloud wears layers off what stands in it", smelly.Sum(b => 40 - Math.Max(0, b.Layers)) >= 20, $"{smelly.Sum(b => 40 - Math.Max(0, b.Layers))} layers");
		Check("Stink Bug", "a stink cloud is on the track", _puddles.Any(p => p.Kind == PuddleKind.Stink), $"{_puddles.Count(p => p.Kind == PuddleKind.Stink)} clouds");
		Check("Stink Bug", "it sees in the dark", stink.NightSight);
		var spoiled = Bug("stinkbug", 0, 0, 3);
		var mender = Put(Closest(spoiled.Position), 40, BubbleKind.Mender);
		mender.Haste = 0.001f;
		var hurt = Put(mender.Dist + 10f, 40);
		hurt.Haste = 0.001f;
		Run(3f);
		hurt.Pop(10f, _born);
		int low = hurt.Layers, back = 0;
		Steps(5f, () => { back += Math.Max(0, hurt.Layers - low); low = hurt.Layers; });
		Check("Stink Bug", "Spoiled stops a Mender mending inside a cloud", back == 0, $"{back} layers came back");
		var control = Bug("stinkbug");
		control.Position = PointAlong(Closest(control.Position));
		Put(Closest(control.Position), 300, BubbleKind.Gloop).Haste = 0.001f;
		Run(1f);
		var solvent = Bug("stinkbug", 0, 0, 4);
		solvent.Position = PointAlong(Closest(solvent.Position));
		Put(Closest(solvent.Position), 300, BubbleKind.Gloop).Haste = 0.001f;
		Run(1f);
		Check("Stink Bug", "Gloop sticks to a plain one, and Solvent Fumes keeps it off", control.Gloops.Count > 0 && solvent.Gloops.Count == 0 && solvent.RateBuff >= 0.999f, $"{control.Gloops.Count} stuck to the plain one, {solvent.Gloops.Count} to Solvent");

		// Farming Ant: pays at the end of a round, and its honeydew pays on pops.
		var plain = Bug("farmant");
		float one = RoundPay(plain, 1000);
		var herd = Bug("farmant", 3);
		float many = RoundPay(herd, 1000);
		Check("Farming Ant", "each round pays its farm coins", many - one >= 100, $"{one:0} against {many:0}");
		var bank = Bug("farmant", 0, 0, 3);
		float flat = RoundPay(bank, 1000), saved = RoundPay(bank, 100_000);
		Check("Farming Ant", "Savings pays interest, up to its cap", saved - flat >= 100 && saved - flat <= bank.Buff("interestCap") + 1f, $"{saved - flat:0} on 100,000");
		var honey = Bug("farmant", 0, 4);
		var bee = Beside(honey, "bee");
		Check("Farming Ant", "honeydew lifts what a bug beside it earns", bee.Tip > 0.1f, $"+{bee.Tip * 100f:0}%");

		// Whirligig Beetle: a whirlpool pulls and slows.
		var whirl = Bug("whirligig", 2);
		var pool = Crowd(whirl, 4, 300, 30f);
		int whirls = 0;
		Steps(6f, () => whirls = Math.Max(whirls, _puddles.Count(p => p.Kind == PuddleKind.Whirl)));
		Check("Whirligig Beetle", "it lays whirlpools on the track", whirls > 0, $"{whirls} whirlpools");
		var swimmer = Bug("whirligig");
		float landRange = swimmer.Range;
		swimmer.Position = _map.Zones.FirstOrDefault(z => z.Kind == "pond")?.Center ?? swimmer.Position;
		Run(SimStep);
		Check("Whirligig Beetle", "on water it reaches further", !_map.Zones.Any(z => z.Kind == "pond") || swimmer.Range > landRange, $"{landRange:0} to {swimmer.Range:0}");
		var abyss = Bug("whirligig", 0, 6);
		var walkers = Walkers(abyss, 24, 40f);
		Run(12f);
		Check("Whirligig Beetle", "Abyss sends a bubble back along the track", walkers.Any(b => b.SentBack), $"{walkers.Count(b => b.SentBack)} sent back");
		_ = pool;

		// Antlion: a pit goes off once and refills.
		var lion = Bug("antlion");
		var queue = Crowd(lion, 10, 20, 60f);
		foreach (var b in queue) { b.Dist -= 200f; b.Pos = PointAlong(b.Dist); }
		int snaps = 0;
		bool wasReady = true;
		float dug = 0f;
		for (float t = 0f; t < 25f; t += SimStep)
		{
			Run(SimStep);
			dug = Math.Max(dug, PitsOf(lion));
			foreach (var p in _pits.Where(p => p.Owner == lion))
				if (wasReady && !p.Ready) snaps++;
			wasReady = _pits.All(p => p.Owner != lion || p.Ready);
		}
		Check("Antlion", "it digs pits on the track", dug >= 1, $"{dug} pits");
		Check("Antlion", "a pit goes off on what walks in", queue.Any(b => b.Layers < 20 || b.Dead), $"{queue.Count(b => b.Layers < 20 || b.Dead)} of 10 hit");
		Check("Antlion", "a spent pit refills", snaps >= 1 && _pits.Any(p => p.Owner == lion && p.Ready), $"{snaps} snaps");

		// Rhino Beetle: a slam strips and throws back.
		var rhino = Bug("rhinobeetle");
		var crowd = Crowd(rhino, 6, 30, 16f);
		foreach (var b in crowd) b.Haste = 0.001f;
		var before = crowd.Select(b => b.Dist).ToList();
		Run(4f);
		Check("Rhino Beetle", "a slam strips the bubbles near it", crowd.Sum(b => 30 - Math.Max(0, b.Layers)) >= 20, $"{crowd.Sum(b => 30 - Math.Max(0, b.Layers))} layers");
		Check("Rhino Beetle", "and throws them back along the track", crowd.Where(b => !b.Dead).Select((b, i) => b.Dist < before[crowd.IndexOf(b)] - 10f).Any(x => x), "");
		var horned = Bug("rhinobeetle", 0, 0, 6);
		var plate = Put(Closest(horned.Position), 8, BubbleKind.Warden);
		plate.Haste = 0.01f;
		Run(4f);
		var bare = Bug("rhinobeetle");
		var plate2 = Put(Closest(bare.Position), 8, BubbleKind.Warden);
		plate2.Haste = 0.01f;
		Run(4f);
		Check("Rhino Beetle", "Titan Horn cuts through a Warden's plates", 8 - plate.Layers > 8 - plate2.Layers, $"{8 - plate.Layers} against {8 - plate2.Layers}");

		// Ant Nest: ants run out, bite, and go home.
		var nest = Bug("antnest");
		var feast = Crowd(nest, 8, 60, 20f);
		foreach (var b in feast) b.Haste = 0.001f;
		int out0 = 0;
		Steps(5f, () => out0 = Math.Max(out0, nest.AntsOut));
		Run(12f);
		Check("Ant Nest", "its ants go out to the bubbles", out0 >= 1, $"{out0} out at once");
		Check("Ant Nest", "and bite them", feast.Sum(b => 60 - Math.Max(0, b.Layers)) >= 20, $"{feast.Sum(b => 60 - Math.Max(0, b.Layers))} layers");
		Check("Ant Nest", "they tire and go home to rest", nest.Swings >= 6, $"{nest.Swings} bites");
		var empty = Bug("antnest");
		Run(10f);
		Check("Ant Nest", "with nothing to bite no ant leaves", empty.AntsOut == 0);
	}
}
