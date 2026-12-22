using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

namespace BubbleDefense;

/// <summary>
/// Dev only: `godot --headless --path game res://scenes/Yard.tscn -- --sim=towers` buys every upgrade of
/// every bug and checks each thing on its card: the same scene is played just before and just after the
/// upgrade, and what it promises has to show. An upgrade with a stat nobody has written a check for fails.
/// </summary>
public partial class Battle
{
	// ------------------------------------------------------------ scenes

	/// <summary>A bug at its best spot with its tiers bought, and nothing on the track yet.</summary>
	Tower StageBug(TowerDef def, int[] tiers)
	{
		Restart();
		Time = 0f;
		GD.Seed(1);
		_wave = 1;
		_coins = 10_000_000;
		var bug = Place(def, FindSpot(def, careless: false)!.Value);
		bug.SetTiers(tiers[0], tiers[1], tiers[2]);
		Run(1f);
		return bug;
	}

	/// <summary>A bubble standing where it is put: a bug may still haul it, but it does not walk.</summary>
	Bubble Still(float dist, int layers = 300, BubbleKind kind = BubbleKind.Drifter)
	{
		var b = Put(Mathf.Max(0f, dist), layers, kind);
		b.Haste = 0.001f;
		return b;
	}

	List<Bubble> Row(Tower bug, int count, float gap, int layers = 300, float ahead = 0f)
	{
		float start = Closest(bug.Position) - count * gap / 2f + ahead;
		return Enumerable.Range(0, count).Select(i => Still(start + i * gap, layers)).ToList();
	}

	static int Lost(IEnumerable<Bubble> crowd, int layers) => crowd.Sum(b => layers - Math.Max(0, b.Layers));

	void Steps(float seconds, Action each)
	{
		for (float t = 0f; t < seconds; t += SimStep) { Run(SimStep); each(); }
	}

	/// <summary>Layers stripped from a packed crowd that stands still.</summary>
	float Output(Tower bug, float seconds = 8f, int count = 30, float gap = 14f, int layers = 300)
	{
		var crowd = Row(bug, count, gap, layers);
		Run(seconds);
		return Lost(crowd, layers);
	}

	/// <summary>How many bubbles one attack reaches.</summary>
	float Reached(Tower bug, int count, float gap)
	{
		var crowd = Row(bug, count, gap);
		int swings = bug.Swings;
		for (float t = 0f; t < 10f && bug.Swings == swings; t += SimStep) Run(SimStep);
		bug.StunLeft = 1000f;
		// A pulse pops nothing, so what it slowed counts too.
		var reached = new HashSet<Bubble>(crowd.Where(b => b.SlowLeft > 0f));
		Steps(4f, () => reached.UnionWith(crowd.Where(b => b.SlowLeft > 0f)));
		reached.UnionWith(crowd.Where(b => b.Layers < 300 || b.Dead));
		return reached.Count;
	}

	/// <summary>Layers one attack strips, over however many times it passes.</summary>
	float Stripped(Tower bug, int count, float gap)
	{
		var crowd = Row(bug, count, gap);
		int swings = bug.Swings;
		for (float t = 0f; t < 10f && bug.Swings == swings; t += SimStep) Run(SimStep);
		bug.StunLeft = 1000f;
		Run(4f);
		return Lost(crowd, 300);
	}

	/// <summary>A bubble that walks slowly enough to still be on the track when a check ends.</summary>
	Bubble Slowly(float dist)
	{
		var b = Put(Mathf.Max(0f, dist), 300);
		b.Haste = 0.3f;
		return b;
	}

	/// <summary>How far a line of walking bubbles gets. Less is more control.</summary>
	float Progress(Tower bug, float seconds = 14f, int count = 12, float gap = 60f)
	{
		float start = Closest(bug.Position) - bug.Def.Range - 120f;
		var crowd = Enumerable.Range(0, count).Select(i => Slowly(start - i * gap)).ToList();
		var from = crowd.Select(b => b.Dist).ToList();
		Run(seconds);
		return crowd.Select((b, i) => Mathf.Min(b.Dist, TrackLength - 1f) - from[i]).Sum();
	}

	/// <summary>The most any bubble was made to take from hits.</summary>
	float Marked(Tower bug, float seconds = 8f)
	{
		var crowd = Row(bug, 14, 16f);
		float most = 1f;
		Steps(seconds, () => most = Mathf.Max(most, crowd.Max(b => b.DamageMul)));
		return most;
	}

	/// <summary>Seconds a mark stays on after the bug stops.</summary>
	float MarkedFor(Tower bug)
	{
		var crowd = Row(bug, 14, 16f);
		int swings = bug.Swings;
		for (float t = 0f; t < 10f && bug.Swings == swings; t += SimStep) Run(SimStep);
		bug.StunLeft = 1000f;
		float last = 0f, at = Time;
		Steps(12f, () => { if (crowd.Any(b => !b.Dead && b.DamageMul > 1.01f)) last = Time - at; });
		return last;
	}

	float MostPuddles(Tower bug, Func<Puddle, float> read, float seconds = 12f)
	{
		Row(bug, 14, 16f);
		float most = 0f;
		Steps(seconds, () => most = Mathf.Max(most, _puddles.Select(read).DefaultIfEmpty(0f).Max()));
		return most;
	}

	float PuddleCount(Tower bug, float seconds = 9f)
	{
		Row(bug, 14, 16f);
		var seen = new HashSet<Puddle>();
		Steps(seconds, () => seen.UnionWith(_puddles));
		return seen.Count;
	}

	/// <summary>Bubbles that walk into the bug's reach, for webs.</summary>
	List<Bubble> Walkers(Tower bug, int count = 30, float gap = 34f)
	{
		float start = Closest(bug.Position) - bug.Range - 40f;
		return Enumerable.Range(0, count).Select(i => Slowly(start - i * gap)).ToList();
	}

	float WebMeasure(Tower bug, Func<List<Bubble>, float> read, float seconds = 16f)
	{
		var crowd = Walkers(bug);
		float most = 0f;
		Steps(seconds, () => most = Mathf.Max(most, read(crowd)));
		return most;
	}

	float WebsLaid(Tower bug, float seconds = 16f)
	{
		Walkers(bug, 60, 40f);
		var seen = new HashSet<Web>();
		Steps(seconds, () => seen.UnionWith(_webs));
		return seen.Count;
	}

	/// <summary>Fires once, then moves or removes the target while the shot is in the air. 1 if something is still hit.</summary>
	float Redirected(Tower bug, bool killed)
	{
		var target = Still(Closest(bug.Position));
		for (float t = 0f; t < 5f && _shots.Count == 0; t += SimStep) Run(SimStep);
		bug.StunLeft = 1000f;
		var other = killed ? Still(target.Dist + 120f) : target;
		if (killed) target.Dead = true;
		else { target.Dist += 130f; target.Pos = target.Lane.At(target.Dist); }
		Run(1.5f);
		return other.Layers < 300 ? 1f : 0f;
	}

	Bubble BossBubble(Tower bug)
	{
		var b = Still(Closest(bug.Position), 4000);
		b.Boss = GameData.Bosses.First();
		(b.BossMax, b.BossRadius) = (4000, 40f);
		return b;
	}

	// ------------------------------------------------------------ what each stat has to show

	/// <summary>A number read from the yard with the upgrade bought, and whether buying it should raise or lower it.</summary>
	(Func<Tower, float> read, bool up)? Probe(string bug, string key, float value)
	{
		bool more = value > 0f;
		(Func<Tower, float>, bool) Up(Func<Tower, float> read) => (read, true);
		(Func<Tower, float>, bool) Down(Func<Tower, float> read) => (read, false);
		if (LateProbe(bug, key, value) is { } late) return late;
		switch (key)
		{
			// A shell crosses the line out and back, so it is its layers that show the pierce.
			case "pierce" when bug == "ladybird": return Up(t => Stripped(t, 120, 5f));

			// ---------------- plain numbers
			case "rate" or "rateX":
				if (bug == "firefly") return null;
				if (bug == "gardenspider") return Up(t => { Walkers(t); Run(14f); return t.Swings; });
				// Twelve seconds of attacks at a bubble that never leaves.
				return (t => { Still(Closest(t.Position), 400); Run(12f); return t.Swings; }, more);
			case "pops":
				if (bug == "gardenspider") return Up(t => { var c = Walkers(t); Run(12f); return Lost(c, 300); });
				if (bug == "firefly") return Up(t => Output(t, 5f));
				// Jackhammer gives up a layer a jab for its speed.
				return more ? Up(t => Output(t)) : Down(t => t.Stat("pops"));
			case "range": return Up(t => t.Range);
			case "wholeMap": return Up(t => t.Range);
			case "pierce":
				if (bug is "spittlebug" or "snail") return Up(t => t.Pierce);
				if (bug == "mosquito") return Up(t => Reached(t, 30, 8f));
				if (bug == "bee") return Up(t => Reached(t, 40, 9f));
				return Up(t => Reached(t, 60, 9f));
			case "radius":
				if (bug is "spittlebug" or "snail") return (t => MostPuddles(t, p => p.Radius), more);
				// A blast leaves nothing to measure, and pierce caps what one reaches: 1-1 also proves it hits more.
				return (t => bug == "beetle" && t.Tiers[2] == 0 && t.Tiers[0] < 2 ? Reached(t, 70, 17f) : t.Stat("radius"), more);

			// ---------------- bee
			case "shots": return bug == "mosquito" ? Up(t => Reached(t, 8, 130f) * 1000f + Output(t)) : Up(t => Output(t, 6f, 6, 20f));
			case "fan": return Up(t => { Row(t, 1, 1f); int most = 0; Steps(2f, () => most = Math.Max(most, _shots.Select(s => Mathf.RoundToInt(s.Dir.Angle() * 20f)).Distinct().Count())); return most; });
			case "ramp": return Up(t => Output(t, 8f, 40, 9f));
			case "homing": return Up(t => Redirected(t, killed: false));
			case "nightSight": return Up(t => t.NightSight ? 1f : 0f);
			case "retarget": return Up(t => Redirected(t, killed: true));
			case "volleyAll": return Up(t => Reached(t, 40, 30f));

			// ---------------- beetle
			case "knock": return Down(t => Progress(t));
			case "burnRing": return Up(t => MostPuddles(t, p => p.Kind == PuddleKind.Fire ? p.Dps : 0f));
			case "bombs": return Up(t => Output(t, 6f));
			case "minis": return Up(t => Output(t, 6f, 70, 12f));
			case "seek": return Up(t => { var c = new[] { Still(Closest(t.Position)), Still(Closest(t.Position) + 170f), Still(Closest(t.Position) - 170f) }; Run(8f); return Lost(c, 300); });
			case "barrage": return Up(t => Reached(t, 50, 24f));

			// ---------------- zones
			case "slow" or "slowTime": return Down(t => Progress(t));
			case "lasts": return Up(t => MostPuddles(t, p => p.Age + p.Left, 6f));
			case "trail" when bug == "spittlebug": return Up(t => PuddleCount(t));
			case "stack": return Down(t => Progress(t));
			case "dps": return Up(t => Output(t, 10f));
			case "wet": return Up(t => Marked(t));
			case "noRegrow": return Down(t =>
			{
				var hurt = Still(Closest(t.Position), 40);
				Run(3f);
				hurt.Pop(10f, _born);
				Still(hurt.Dist + 20f, 40, BubbleKind.Mender);
				int low = hurt.Layers, back = 0;
				Steps(5f, () => { back += Math.Max(0, hurt.Layers - low); low = hurt.Layers; });
				return back;
			});
			case "acidRain": return Up(t => { var far = Still(Farthest(t.Position), 100); far.Dist = Track().Where(d => PointAlong(d).DistanceTo(t.Position) < t.Range).DefaultIfEmpty(0f).MaxBy(d => PointAlong(d).DistanceTo(t.Position)); far.Pos = far.Lane.At(far.Dist); Row(t, 8, 14f); Run(10f); return 100 - far.Layers; });
			case "puddles": return Up(t => PuddleCount(t));
			case "grow": return Up(t => MostPuddles(t, p => p.Grow ? p.Radius : 0f));
			case "flood": return Up(t => PuddleCount(t));
			case "entryStop": return Down(t => Progress(t));
			case "glue": return Down(t => Progress(t));
			case "pullIn": return Down(t => Progress(t));
			case "trap" or "trapSlow": return Down(t => Progress(t));
			case "sendBack": return Down(t => Progress(t));
			case "linger": return Up(t => MostPuddles(t, p => p.Linger));
			case "bog": return Up(t => MostPuddles(t, p => p.Bog ? p.Dps : 0f));

			// ---------------- firefly
			case "rampSpeed": return Up(t => Output(t, 2f, 1, 1f));
			case "rampMax": return Up(t => Output(t, 6f, 1, 1f));
			case "hold" when bug == "firefly": return Up(t => Output(t, 8f, 40, 6f, 12));
			case "through": return Up(t => Output(t, 5f));
			case "beams": return Up(t => Reached(t, 30, 9f) + Output(t, 2f));
			case "burn": return Up(t => Output(t, 8f));
			case "burnTime": return Up(t => { var c = Row(t, 6, 16f); Run(1.6f); t.StunLeft = 1000f; int was = Lost(c, 300); Run(9f); return Lost(c, 300) - was; });
			case "spread": return Up(t => Output(t, 6f, 24, 30f));
			// Its own light only covers what is near it, so it stands on the track for this one.
			case "aura" or "burns": return Up(t => { t.Position = PointAlong(Closest(t.Position)); Row(t, 40, 12f); int most = 0; Steps(5f, () => most = Math.Max(most, t.Alight)); return most; });

			// ---------------- dragonfly
			case "freeze": return Down(t => Progress(t));
			case "deepFreeze": return Down(t => Progress(t, 16f));
			case "push": return Down(t => Progress(t));
			case "antiBlink": return Down(t =>
			{
				var s = Still(Closest(t.Position) - 60f, 300, BubbleKind.Skimmer);
				float hopped = 0f, last = s.Dist;
				Steps(6f, () => { if (s.Dist - last > 40f) hopped++; last = s.Dist; });
				return hopped;
			});
			case "wind": return Down(t => Progress(t));
			case "pulses": return Up(PulseRings);
			case "spin": return Down(t => Progress(t));

			// ---------------- mosquito
			case "mark" when bug == "mosquito": return Up(t => Marked(t));
			case "stun": return Up(t => { var c = Row(t, 10, 16f); float longest = 0f; Steps(8f, () => longest = Mathf.Max(longest, c.Max(b => b.FreezeLeft))); return longest; });
			case "bossBane": return Up(t => { var b = BossBubble(t); Run(6f); return 4000 - b.Layers; });
			case "antiGloop": return Up(t => { Still(Closest(t.Position), 300, BubbleKind.Gloop); Run(1f); return t.RateBuff; });
			case "menderMode": return Up(t =>
			{
				t.Aiming = t.Accepts(TargetMode.Mender) ? TargetMode.Mender : TargetMode.First;
				float mid = Closest(t.Position);
				var lead = Still(mid + 200f);
				var mender = Still(mid - 200f, 300, BubbleKind.Mender);
				Run(4f);
				return 300 - mender.Layers;
			});
			case "menderHunter": return Up(t => { var m = Still(Closest(t.Position), 300, BubbleKind.Mender); Run(6f); return 300 - m.Layers; });
			case "execute" when bug == "assassin": return Up(t => { var b = Still(Closest(t.Position), 40); FirstStab(t); return b.Dead ? 1f : 0f; });
			case "execute": return Up(t => { var c = Row(t, 20, 40f, 2); Run(2f); return c.Count(b => b.Dead); });

			// ---------------- cricket
			case "buffRate": return Up(t => Beside(t, "bee").RateBuff);
			case "buffRange": return Up(t => Beside(t, "bee").Range);
			case "buffShot": return Up(t => Beside(t, "bee").ShotSpeedBuff);
			case "buffPierce": return Up(t => Beside(t, "bee").Pierce);
			case "echo": return Up(t => Beside(t, "bee").EchoBuff ? 1f : 0f);
			case "income": return Up(t => { var b = Still(TrackLength / 2f, 300); int coins = _coins; Pop(b, 200f, Colors.White); return _coins - coins; });
			case "encore": return Up(RoundBonus);
			case "golden": return Up(RoundBonus);

			// ---------------- mantis
			case "blades": return Up(t => Output(t, 8f, 40, 12f));
			case "bladeSpeed": return Up(t => Output(t, 10f, 60, 10f));
			case "bladePops": return Up(t => Output(t, 8f, 40, 12f));
			case "fullCircle": return Up(t => { var c = Row(t, 60, 9f); Run(6f); return c.Count(b => b.Layers < 300); });
			case "sweeps": return Up(t => Output(t, 6f));
			case "sweepSlow": return Down(t => Progress(t));
			case "pull": return Down(t => Progress(t));
			case "hold" when bug == "mantis": return Down(t => Progress(t));

			// ---------------- lantern bug
			case "supernova": return Up(t => Output(t, 4f));
			case "lasting": return Up(t => { var c = Row(t, 1, 1f); Run(2f); t.StunLeft = 1000f; Run(8f); return c[0].GlowTime > 0f ? 1f : 0f; });
			case "ring": return Up(t => Output(t, 4f, 30, 14f));
			case "forever": return Up(t => { var c = Row(t, 1, 1f); Run(2f); t.StunLeft = 1000f; Run(9f); int was = c[0].Layers; Run(4f); return was - c[0].Layers; });

			// ---------------- assassin bug
			case "bleed" or "bleedTime": return Up(t => { var b = Still(Closest(t.Position), 3000); Run(4f); t.StunLeft = 1000f; int was = b.Layers; Run(12f); return was - b.Layers; });
			case "stacks": return Up(t => { var b = Still(Closest(t.Position), 30000); Run(40f); return b.Wounds; });
			case "armourPierce": return Up(t => { var w = Still(Closest(t.Position), 300, BubbleKind.Warden); Run(6f); return 300 - w.Layers; });
			case "speedMul": return Up(t => { var far = Still(FarthestInYard(t.Position), 300); Run(0.2f); return t.Body.DistanceTo(t.Position); });
			case "pounce": return Up(t => { var b = Still(Closest(t.Position), 300); FirstStab(t); return b.Wounds; });
			case "carry": return Up(t =>
			{
				float mid = Closest(t.Position);
				var first = Still(mid, 3000);
				Run(6f);
				first.Dead = true;
				Run(SimStep);
				var next = Still(mid + 60f, 3000);
				FirstStab(t);
				return next.Wounds;
			});

			// ---------------- water strider
			case "ripples": return Up(t => Output(t, 8f));
			case "spear": return Up(t => { var b = Still(Closest(t.Position), 3000); Run(10f); return 3000 - b.Layers; });
			case "spearStun": return Up(t => { var b = Still(Closest(t.Position), 3000); float longest = 0f; Steps(6f, () => longest = Mathf.Max(longest, b.FreezeLeft)); return longest; });
			case "tsunami": return Down(t => Progress(t));
			case "waterRate": return Up(t => { OnPond(t); return t.AttackRate; });
			case "waterRange": return Up(t => { OnPond(t); return t.Range; });

			// ---------------- weevil
			case "rampStep": return Up(t => Output(t, 6f, 1, 1f));
			case "rampCap": return Up(t => Output(t, 14f, 1, 1f));
			case "rampKeep": return Up(t => Output(t, 10f, 40, 6f, 10));
			case "bossMul": return Up(t => { var b = BossBubble(t); Run(6f); return 4000 - b.Layers; });
			case "crack": return Up(CrackedFor);
			case "crackPow": return Down(t => { var w = Still(Closest(t.Position), 300, BubbleKind.Warden); Run(3f); return w.Toughness; });
			case "crackFull": return Down(t => { var w = Still(Closest(t.Position), 300, BubbleKind.Warden); Run(3f); return w.Toughness; });
			case "crackBonus": return Up(t => { var w = Still(Closest(t.Position), 300, BubbleKind.Warden); Run(3f); return w.DamageMul; });
			case "crackSpread" or "crackReach": return Up(t => { var w = Enumerable.Range(0, 14).Select(i => Still(Closest(t.Position) - 210f + i * 30f, 300, BubbleKind.Warden)).ToList(); Run(4f); return w.Count(b => b.Cracked); });
			case "twin": return Up(t => Reached(t, 10, 20f));

			// ---------------- tumblebug
			case "size": return Up(t => BallSize(t));
			case "shove": return Down(t => Progress(t));
			case "avalanche": return Up(t => Reached(t, 80, 12f));
			case "balls": return Up(t => Output(t, 6f, 60, 14f));
			case "split": return Up(t => { Row(t, 40, 14f); int most = 0; Steps(5f, () => most = Math.Max(most, _rollers.Count)); return most; });
			case "mark": return Up(t => Marked(t));
			case "markTime": return Up(MarkedFor);
			case "trail": return Up(t => MostPuddles(t, p => p.Kind == PuddleKind.Mud ? p.Slow : 0f));
			case "trailTime": return Up(t => MostPuddles(t, p => p.Kind == PuddleKind.Mud ? p.Age + p.Left : 0f));
			case "compost": return Up(t => { var c = Row(t, 20, 14f); int coins = _coins, pops = _pops; Run(8f); return (_coins - coins) / (float)Math.Max(1, _pops - pops); });
			case "mound": return Up(t => MostPuddles(t, p => p.Kind == PuddleKind.Mud && p.Dps > 0f ? p.Slow : 0f));

			// ---------------- atlas moth
			case "jumps": return Up(t => Reached(t, 40, 40f));
			case "jumpWide": return Up(t => Reached(t, 10, 130f));
			case "fork": return Up(t => Reached(t, 40, 22f));
			case "jumpRamp": return Up(t => Output(t, 5f, 40, 40f));
			case "clap": return Down(t => Progress(t, 16f));
			case "glow": return Up(t => { var c = Row(t, 8, 16f); float most = 0f; Steps(3f, () => most = Mathf.Max(most, c.Max(b => b.GlowTime))); return most; });
			case "lamp": return Up(t => t.LightRadius);
			case "lightRate": return Up(t => { Beside(t, "lanternbug").StunLeft = 1000f; Still(Closest(t.Position), 300); Run(12f); return t.Swings; });
			case "glowMark": return Up(t => Marked(t, 4f));
			case "eclipseProof": return Up(t => t.EclipseProof ? 1f : 0f);

			// ---------------- garden spider
			case "catch": return Up(t => WebMeasure(t, c => _webs.Where(w => w.Owner == t).Select(w => w.Caught.Count).DefaultIfEmpty(0).Max()));
			case "dew": return Up(t => WebMeasure(t, c => c.Max(b => b.DamageMul)));
			case "cocoon": return Up(t => WebMeasure(t, c => c.Max(b => b.WebHeld)));
			case "hold": return Up(t => WebMeasure(t, c => c.Max(b => b.WebHeld)));
			case "paralyse": return Up(t => WebMeasure(t, c => c.Max(b => b.WebHeld)));
			case "biteAll": return Up(t => { var c = Walkers(t); Run(14f); return Lost(c, 300); });
			case "webEvery": return Up(t => WebsLaid(t));
			case "webWide": return Up(t => WebMeasure(t, c => _webs.Select(w => w.Half).DefaultIfEmpty(0f).Max(), 8f));
			// Walkers far apart, so that no web fills and tears before the last one is laid.
			case "webs": return Up(t => { Walkers(t, 12, 260f); int most = 0; Steps(30f, () => most = Math.Max(most, _webs.Count(w => !w.Torn))); return most; });
			case "parlour": return Up(t => { Walkers(t, 60, 40f); Run(2f); return _webs.Count; });

			// ---------------- ladybird
			case "shells": return Up(t => Output(t, 7f, 40, 14f));
			case "ricochet": return Up(t => Reached(t, 40, 30f));
			case "solidMark": return Down(t =>
			{
				var m = Put(Closest(t.Position), 300, BubbleKind.Drifter, mirage: true);
				m.Haste = 0.001f;
				float hazy = 0f;
				Steps(10f, () => hazy += m.Hazy ? SimStep : 0f);
				return hazy;
			});
			case "markSpread": return Up(t => { var c = Row(t, 20, 45f); Run(1.6f); return c.Count(b => b.DamageMul > 1.01f); });
		}
		return null;
	}

	/// <summary>Moves a bug onto the map's pond.</summary>
	void OnPond(Tower bug)
	{
		bug.Position = _map.Zones.First(z => z.Kind == "pond").Center;
		Run(SimStep);
	}

	/// <summary>Runs until the bug has attacked once more.</summary>
	void FirstStab(Tower bug)
	{
		int swings = bug.Swings;
		for (float t = 0f; t < 10f && bug.Swings == swings; t += SimStep) Run(SimStep);
	}

	/// <summary>The part of the track furthest from here that is well inside the garden.</summary>
	float FarthestInYard(Vector2 from) => Track().Where(d => d < TrackLength - 600f && PointAlong(d) is var p && p.X > 100f && p.X < MapData.Width - 100f && p.Y > 60f && p.Y < MapData.Height - 60f)
		.MaxBy(d => PointAlong(d).DistanceTo(from));

	/// <summary>Another bug put next to this one, with the buffs counted.</summary>
	Tower Beside(Tower bug, string id)
	{
		var other = PutBug(id, bug.Position + new Vector2(90f, 0f));
		Run(1.5f);
		return other;
	}

	float RoundBonus(Tower cricket)
	{
		Beside(cricket, "bee");
		int coins = _coins;
		// A round with one bubble in it, cleared at once.
		Put(TrackLength / 2f, 1).Haste = 0.001f;
		_toSpawn = 0;
		_roundLive = true;
		_bubbles.Clear();
		Run(0.5f);
		return _coins - coins;
	}

	float BallSize(Tower bug)
	{
		Row(bug, 20, 14f);
		float most = 0f;
		Steps(5f, () => most = Mathf.Max(most, Mathf.Max(_rollers.Select(r => r.Radius).DefaultIfEmpty(0f).Max(), _booms.Select(s => s.Size * 100f).DefaultIfEmpty(0f).Max())));
		return most;
	}

	/// <summary>Seconds a crack lasts once the Weevil stops.</summary>
	float CrackedFor(Tower bug)
	{
		var w = Still(Closest(bug.Position), 300, BubbleKind.Warden);
		Run(2f);
		bug.StunLeft = 1000f;
		float last = 0f, at = Time;
		Steps(8f, () => { if (w.Cracked) last = Time - at; });
		return last;
	}

	/// <summary>Pulses that reach one bubble in a few seconds, told apart by the slow they put back on.</summary>
	float PulseRings(Tower bug)
	{
		_bubbles.Clear();
		var c = Still(Closest(bug.Position), 300);
		int waves = 0;
		float left = 0f;
		Steps(8f, () =>
		{
			float now = c.SlowLeft;
			if (now > left + 0.01f) waves++;
			left = now;
		});
		return waves * 1000f;
	}

	// ------------------------------------------------------------ the special bubbles and targeting

	void CheckSpecials()
	{
		var bee = StageBug(GameData.Towers.First(t => t.Id == "bee"), new int[3]);
		// Beside the track: a Gloop has to pass close to stick.
		var gloop = Still(Closest(bee.Position), 3, BubbleKind.Gloop);
		bee.Position = gloop.Pos + new Vector2(0f, 60f);
		bee.StunLeft = 1000f;
		Run(0.2f);
		float slowed = bee.RateBuff;
		gloop.Dist += 800f;
		gloop.Pos = gloop.Lane.At(gloop.Dist);
		Run(0.5f);
		Check("Gloop", "slows a bug it passes, and stays stuck after moving on", Mathf.IsEqualApprox(slowed, GloopSlow) && Mathf.IsEqualApprox(bee.RateBuff, GloopSlow), $"{slowed:0.00} then {bee.RateBuff:0.00}");
		gloop.Dead = true;
		Run(0.2f);
		Check("Gloop", "lets go once it is popped", bee.RateBuff == 1f && bee.Gloops.Count == 0, $"{bee.RateBuff:0.00}");

		_bubbles.Clear();
		var hopper = Still(400f, 10, BubbleKind.Skimmer);
		float at = hopper.Dist;
		bee.Position = new Vector2(-4000f, -4000f);
		Run(HopEvery + 0.1f);
		Check("Skimmer", "hops forward along the track", hopper.Dist - at > HopLength * 0.9f, $"{hopper.Dist - at:0}");

		_bubbles.Clear();
		var hurt = Still(500f, 40);
		hurt.Pop(12f, _born);
		var mender = Still(520f, 3, BubbleKind.Mender);
		Run(8f);
		Check("Mender", "gives layers back, never past what a bubble started with", hurt.Layers == 40, $"{hurt.Layers} of 40");
		hurt.Pop(39f, _born);
		Run(20f);
		hurt.Pop(hurt.Layers - 1, _born);
		Run(20f);
		Check("Mender", "cannot mend more than one bubble's worth, ever", hurt.Layers <= 2, $"{hurt.Layers}");
		mender.Dead = true;

		// Boss escorts: what each fight sends, and the Leviathan's Mender keeping up with its Wardens.
		List<Bubble> Escort(string boss)
		{
			_bubbles.Clear();
			_born.Clear();
			var def = GameData.Bosses.First(b => b.Id == boss);
			SendEscort(new Bubble { Boss = def, BossRadius = def.Radius, Lane = Still(0f).Lane, Dist = 500f }, def.Phases.Select(p => p.Spawn).First(x => x != null && (boss != "mother" || x.Kind == "skimmer"))!);
			_bubbles.Clear();
			_bubbles.AddRange(_born);
			_born.Clear();
			return _bubbles.ToList();
		}
		foreach (var id in new[] { "storm", "mother" })
		{
			var sent = Escort(id);
			Check("Boss", $"{id} sends Skimmers at their own pace", sent.Count > 0 && sent.All(b => b.Kind == BubbleKind.Skimmer && b.Haste == 1f), string.Join(" ", sent.Select(b => b.Kind)));
		}
		var tide = Escort("leviathan");
		var knights = tide.Where(b => b.Kind == BubbleKind.Warden).ToList();
		var healer = tide.Single(b => b.Kind == BubbleKind.Mender);
		foreach (var k in knights) k.Pop(3f * k.Armour, _born);
		int worn = knights.Sum(k => k.Layers);
		Run(6f);
		float apart = knights.Min(k => k.Pos.DistanceTo(healer.Pos));
		Check("Boss", "the Leviathan's Mender keeps up with its Wardens and mends them", knights.Sum(k => k.Layers) > worn && apart <= MendReach, $"{worn} to {knights.Sum(k => k.Layers)} layers, {apart:0} apart");
		_bubbles.Clear();

		// Targeting: four bubbles told apart by where they are and what they are.
		var aimer = StageBug(GameData.Towers.First(t => t.Id == "mosquito"), new int[3]);
		float mid = Closest(aimer.Position);
		var close = Still(mid, 50);
		var first = Still(mid + 250f, 60);
		var last = Still(mid - 250f, 70);
		var strong = Still(mid + 120f, 200);
		Bubble Picks(TargetMode mode)
		{
			Do(new Act { T = "target", I = aimer.Id, V = (int)mode });
			var all = new[] { close, first, last, strong };
			var was = all.Select(b => b.Layers).ToArray();
			// Let the needle that is loaded fly first, then watch where the next one goes.
			aimer.StunLeft = 0f;
			int swings = aimer.Swings;
			for (float t = 0f; t < 5f && aimer.Swings == swings; t += SimStep) Run(SimStep);
			aimer.StunLeft = 0.6f;
			Run(0.6f);
			return all.Select((b, i) => (b, lost: was[i] - b.Layers)).MaxBy(x => x.lost).b;
		}
		foreach (var (mode, want) in new[] { (TargetMode.First, first), (TargetMode.Last, last), (TargetMode.Strong, strong), (TargetMode.Close, close) })
			Check("Targeting", $"{mode} picks the right bubble", Picks(mode) == want);
		Check("Targeting", "Mender is only there once Hunter is bought", !aimer.Accepts(TargetMode.Mender) && aimer.NextAim == TargetMode.First);
		Do(new Act { T = "upgrade", I = aimer.Id, V = 2, X = 0 });
		Check("Targeting", "buying Hunter turns it to Menders", aimer.Aiming == TargetMode.Mender, $"{aimer.Aiming}");

		var stag = StageBug(GameData.HeroById("stag"), new int[3]);
		var passing = Still(Closest(stag.Position), 3, BubbleKind.Gloop);
		stag.Position = passing.Pos + new Vector2(0f, 60f);
		Run(0.3f);
		Check("Gloop", "cannot slow Captain Stag", stag.Gloops.Count == 0);

		CheckStrider();
		CheckAssassin();
		CheckBrewster();

		// The waves: none of the three before its round, all of them from then on.
		foreach (var special in GameData.Waves.Specials)
		{
			bool Has(int round) => Enumerable.Range(0, GameData.Waves.BaseSize + 40).Take(30).Any(i => WaveBubble(round, i).Kind == special.BubbleKind);
			Check("Waves", $"{special.Kind} first walks in round {special.From}", !Has(special.From - 1) && Has(special.From));
		}
	}

	// ------------------------------------------------------------ the Assassin Bug and Brewster

	void CheckStrider()
	{
		var def = GameData.Towers.First(t => t.Id == "waterstrider");
		var bug = StageBug(def, new int[3]);
		var pond = _map.Zones.First(z => z.Kind == "pond").Center;
		string? swimmer = SpotProblem(pond, def.Footprint, bug, swims: true), walker = SpotProblem(pond, def.Footprint, bug);
		Check("Water Strider", "can stand on a pond, where other bugs cannot", swimmer == null && walker != null, $"{swimmer ?? "free"} / {walker ?? "free"}");

		float reach = bug.Range, rate = bug.AttackRate;
		OnPond(bug);
		Check("Water Strider", "reaches further and taps faster on water", bug.Wet && bug.Range > reach && bug.AttackRate > rate, $"{reach:0} to {bug.Range:0}, {rate:0.00} to {bug.AttackRate:0.00}");

		var dry = StageBug(def, new int[3]);
		var crowd = Row(dry, 5, 30f);
		FirstStab(dry);
		dry.StunLeft = 1000f;
		Run(2f);
		Check("Water Strider", "one ripple strips each bubble it passes once", crowd.All(b => 300 - b.Layers == 1), string.Join(",", crowd.Select(b => 300 - b.Layers)));
	}

	void CheckAssassin()
	{
		var bug = StageBug(GameData.Towers.First(t => t.Id == "assassin"), new int[3]);
		var near = Still(Closest(bug.Position), 40);
		var strong = Still(FarthestInYard(bug.Position), 900);
		Run(5f);
		Check("Assassin", "goes for the strongest bubble, however far", bug.Prey == strong && bug.OnPrey && strong.Layers < 900 && near.Layers == 40, $"{strong.Layers} and {near.Layers}");
		Check("Assassin", "stacks wounds on it", strong.Wounds >= 3, $"{strong.Wounds}");
		bug.StunLeft = 1000f;
		int was = strong.Layers;
		Run(1f);
		Check("Assassin", "wounds bleed on their own", strong.Layers < was, $"{was} to {strong.Layers}");
		Run(6f);
		Check("Assassin", "wounds close once it stops", strong.Wounds == 0, $"{strong.Wounds}");
		bug.StunLeft = 0f;
		var boss = BossBubble(bug);
		Run(3f);
		Check("Assassin", "drops everything for a boss", bug.Prey == boss);
		_bubbles.Clear();
		Run(4f);
		Check("Assassin", "comes home when there is nothing to hunt", bug.Body.DistanceTo(bug.Position) < 8f, $"{bug.Body.DistanceTo(bug.Position):0}");
	}

	void CheckBrewster()
	{
		var def = GameData.HeroById("brewster");
		var hero = (Hero)StageBug(def, new int[3]);
		var seat = Me;
		var bee = PutBug("bee", hero.Position + new Vector2(90f, 0f));
		var away = PutBug("bee", PointAlong(Farthest(hero.Position)));
		Run(1.5f);
		Check("Brewster", "gives a beer to a bug beside him and no further", bee.Beer >= 1f && away.Beer == 0f, $"{bee.Beer:0.#} and {away.Beer:0.#}");

		int Shot(Tower by, bool quiet)
		{
			_bubbles.Clear();
			var b = Still(Closest(by.Position));
			_by = by;
			Pop(b, 1f, Colors.White, quiet);
			_by = null;
			return 300 - b.Layers;
		}
		Check("Brewster", "a beer adds to a shot's hit, not to damage over time", Shot(bee, false) == Shot(away, false) + Mathf.RoundToInt(bee.Beer) && Shot(bee, true) == Shot(away, true), $"{Shot(bee, false)} against {Shot(away, false)}");

		_bubbles.Clear();
		foreach (int level in new[] { 1, 12 })
		{
			hero.SetLevel(level);
			Check("Brewster", $"at level {level} his takings are {20 * level} coins a round", hero.Takings == 20 * level, $"{hero.Takings}");
		}
		hero.SetLevel(10);
		int coins = seat.Coins;
		_toSpawn = 0;
		_roundLive = true;
		Run(0.2f);
		int flat = GameData.Economy.RoundCoins;
		Check("Brewster", "and are paid when a round is cleared", seat.Coins - coins >= 200 && seat.Coins - coins <= 200 + flat, $"{seat.Coins - coins}");
		_roundLive = false;

		var spot = NearestSpot(away.Position + new Vector2(0f, 120f), bee.Def.Footprint);
		float before = bee.Position.DistanceTo(spot);
		hero.Cast(this, spot, bee.Id);
		Run(2f);
		Check("Brewster", "New Seat moves a bug across the garden", before > 300f && bee.Position.DistanceTo(spot) < 1f, $"{bee.Position.DistanceTo(spot):0}");
		Check("Brewster", "a beer wears off once it is out of his reach", bee.Beer == 0f, $"{bee.Beer:0.#}");

		hero.SetLevel(20);
		hero.Cast(this, NearestSpot(hero.Position + new Vector2(100f, 0f), bee.Def.Footprint), bee.Id);
		Run(2f);
		float held = bee.Beer;
		hero.Cast(this, spot, bee.Id);
		Run(2f);
		Check("Brewster", "from level 20 a bug keeps its beer when it is moved away", held >= 1f && bee.Beer == held, $"{held:0.#} then {bee.Beer:0.#}");
	}

	// ------------------------------------------------------------ the run

	/// <summary>Every bug's tiers 4 to 6 have a price and a bonus, and the bonus is what a hit gains.</summary>
	void CheckTierBoost()
	{
		foreach (var def in GameData.Towers)
			Check(def.Name, "tiers 4 to 6 are priced and boosted, each more than the last",
				def.Late.Length == 3 && def.LateBoost.Length == 3 && def.Late[0] < def.Late[1] && def.Late[1] < def.Late[2]
				&& def.LateBoost[0] > 1f && def.LateBoost[0] < def.LateBoost[1] && def.LateBoost[1] < def.LateBoost[2]);
		var firefly = GameData.Towers.First(t => t.Id == "firefly");
		int Hit(int tier)
		{
			var bug = StageBug(firefly, new[] { tier, 0, 0 });
			bug.StunLeft = 1000f;
			_bubbles.Clear();
			var b = Still(Closest(bug.Position));
			_by = bug;
			Pop(b, 10f, Colors.White);
			_by = null;
			return 300 - b.Layers;
		}
		int three = Hit(3), six = Hit(6);
		Check("High tiers", "a tier 6 Firefly's hit strips what its bonus says", three == 10 && six == Mathf.RoundToInt(10f * firefly.LateBoost[2]), $"{three} at tier 3, {six} at tier 6");
	}

	void CheckTowers()
	{
		GameData.Economy = new Economy { StartCoins = 10_000_000, StartLives = 1_000_000, Pay = new() { new PayStep { FromRound = 1, CoinsPerLayer = 1f } } };
		_alwaysDay = true;
		_failed = 0;
		int upgrades = 0, things = 0;
		CheckTierBoost();
		// The upgrade checks measure what each tier itself does: the high tier bonus would swamp their bubbles.
		foreach (var def in GameData.Towers) def.LateBoost = System.Array.Empty<float>();
		foreach (var def in GameData.Towers)
			for (int p = 0; p < def.Paths.Count; p++)
				for (int tier = 0; tier < def.Paths[p].Tiers.Count; tier++)
				{
					var up = def.Paths[p].Tiers[tier];
					var before = new int[3];
					var after = new int[3];
					(before[p], after[p]) = (tier, tier + 1);
					upgrades++;
					foreach (var (key, value) in up.Mods)
					{
						string who = $"{def.Name} {p + 1}-{tier + 1} {up.Name}";
						if (Probe(def.Id, key, value) is not { } probe) { Check(who, $"{key} has a check", false); continue; }
						things++;
						float a = probe.read(StageBug(def, before));
						float b = probe.read(StageBug(def, after));
						bool ok = probe.up ? b > a + 0.001f : b < a - 0.001f;
						if (!ok) Check(who, $"{key} {(probe.up ? "raises" : "lowers")} what it should", false, $"{a:0.##} to {b:0.##} : {up.Desc}");
					}
				}
		CheckSpecials();
		GD.Print($"TOWERS {upgrades} upgrades, {things} stats checked");
		GD.Print(_failed == 0 ? "ALL TOWER CHECKS PASSED" : $"{_failed} TOWER CHECKS FAILED");
	}
}
