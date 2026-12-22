using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

namespace BubbleDefense;

public enum PuddleKind { Foam, Slime, Fire, Rain, Moon, Honey, Mud, Stink, Whirl, Web }

/// <summary>A patch on the ground. Whatever stands in it gets its effects.</summary>
public sealed class Puddle
{
	public Vector2 Pos;
	public float Radius, Left, Age;
	public PuddleKind Kind;
	public Tower? Owner;
	/// <summary>Share of speed taken off, 0 to 1.</summary>
	public float Slow;
	/// <summary>Extra share of layers a bubble loses from every hit while wet.</summary>
	public float Wet;
	/// <summary>Layers stripped per second.</summary>
	public float Dps;
	public float EntryStop, Glue, PullIn, Trap, TrapSlow, SendBack, Linger;
	public bool Stack, Grow, Bog;
	/// <summary>Dissolve: nothing standing in it can be mended, and a Mender in it cannot mend.</summary>
	public bool NoRegrow;
	/// <summary>Stink: a Mirage inside cannot turn hazy, and armour inside counts for less (0 is none, 1 is all of it).</summary>
	public bool Solid;
	public float Soften;
	/// <summary>Seconds before this owner's whirlpools may send another bubble back, where it is not the usual ten.</summary>
	public float SendEvery;
	/// <summary>Bubbles that have already set off the entry effects.</summary>
	public readonly HashSet<Bubble> Entered = new();
	public Vector2[] Spots = Array.Empty<Vector2>();
	/// <summary>How many bubbles it can wear down at once, and how many it is wearing down this frame. It slows any number.</summary>
	public int Pierce, Busy;
}

/// <summary>A flying projectile that pops what it touches.</summary>
public sealed class Shot
{
	public Vector2 Pos, Dir;
	public float Speed, Travel, Pops, Ramp, Size = 1f;
	public int Pierce = 1;
	public bool Homing, Retarget;
	/// <summary>Fired by a bug that sees in the dark, so it can turn onto unlit bubbles.</summary>
	public bool NightSight;
	public Bubble? Target;
	public Color Color;
	/// <summary>What a mod's shot does to a bubble it touches, besides popping.</summary>
	public Action<Bubble>? OnHit;
	/// <summary>Drawn instead of the arrowhead, for a ball or a rock.</summary>
	public Texture2D? Sprite;
	public Tower? Owner;
	public readonly HashSet<Bubble> Hit = new();
}

/// <summary>Everything the bugs do to bubbles.</summary>
public partial class Battle
{
	const int MaxShots = 400;
	/// <summary>Stacked slows never take off more than this, so bubbles keep creeping.</summary>
	const float MinStackedSpeed = 0.3f;

	readonly List<Puddle> _puddles = new();
	readonly List<Shot> _shots = new();
	/// <summary>Fractions of coins from income buffs.</summary>
	float _bank;
	float _income;
	/// <summary>Extra share of coins on the pops being worked out right now (Compost).</summary>
	float _payBonus;
	bool _roundLive;

	// ------------------------------------------------------------ popping

	/// <summary>Strips layers off a bubble. There is no health: fractions from beams and zones build up into whole layers.</summary>
	public void Pop(Bubble b, float layers, Color color, bool quiet = false, float soak = 1f)
	{
		if (b.Dead || !Hittable(b) || layers <= 0f) return;
		int before = b.Layers;
		// Softening Venom: everyone else's hits take more off a poisoned bubble. The poison itself keeps its own rate.
		float softened = b.VenomBy is { } vex && _by != vex ? vex.Buff("soften") : 0f;
		// A barman's beer adds flat layers to each hit a shot lands, not to burns, beams, patches or poison, so a bug
		// that lands many hits gains far more from it than one that lands a few big ones.
		float beer = quiet ? 0f : _by?.Beer ?? 0f;
		int popped = b.Pop(layers * (b.DamageMul + softened) * (_by?.DamageBuff ?? 1f) * (_by?.TierBoost ?? 1f) + beer, _born, b.Hazy, soak);
		if (popped == 0)
		{
			b.Flash = Mathf.Max(b.Flash, quiet ? 0.25f : 0.6f);
			// Armour answers with a steel clink instead of the hit's own colour.
			if (!quiet) Air.Sparkles(b.Pos, 3, b.Kind == BubbleKind.Warden ? new Color("c9d4e3") : color);
			if (!quiet && b.Toughness > 1f) Sound.Play(Sfx.ArmourClink);
			return;
		}
		Pay(popped);
		CreditHero(b, popped);
		Burst(b.Pos, before, popped);
		// A Froth that split is marked dead but still has layers: its Drifters keep the poison.
		if (b.Dead && b.Layers <= 0) VenomLeap(b);
	}

	/// <summary>Pops, then does <paramref name="then"/> to the bubble, or to the Drifters a Froth split into.</summary>
	public void PopThen(Bubble b, float layers, Color color, Action<Bubble> then, float soak = 1f)
	{
		int before = _born.Count;
		Pop(b, layers, color, soak: soak);
		if (!b.Dead) then(b);
		else
			for (int i = before; i < _born.Count; i++) then(_born[i]);
	}

	/// <summary>Pops a bubble outright, with everything inside it.</summary>
	public void Destroy(Bubble b)
	{
		if (b.Dead || !Hittable(b)) return;
		// A boss is never finished off outright: it takes a big bite instead.
		if (b.IsBoss) { Pop(b, Mathf.Max(5f, b.BossMax * 0.03f), new Color("ff5a2a")); return; }
		b.Dead = true;
		Pay(b.LayersInside);
		CreditHero(b, b.LayersInside);
		Burst(b.Pos, b.Layers, b.Layers);
		VenomLeap(b);
	}

	void Pay(int popped)
	{
		_pops += popped;
		// _by is whoever threw, burnt or poisoned what did the popping.
		if (_by != null) _by.PopCount += popped;
		float tax = _by is Hero hero ? hero.Buff("tax") : 0f;
		_bank += popped * GameData.Economy.PayAt(_wave) * (1f + _income) * (1f + tax) * (1f + _payBonus) * (1f + (_by?.Tip ?? 0f));
		int whole = (int)_bank;
		Earn(whole);
		_bank -= whole;
	}

	/// <summary>Each popped skin bursts in its own colour.</summary>
	void Burst(Vector2 at, int before, int popped)
	{
		Sound.Play(Sfx.Pop);
		int bursts = Math.Min(popped, Math.Min(before, 4));
		for (int i = 0; i < bursts; i++)
		{
			var skin = Bubble.ColorOf(before - i);
			Air.Ring(at, Bubble.DrawRadius(before - i) + 10f, skin, 0.25f, 4f, i * 0.06f);
			Air.Sparkles(at, 4, skin);
		}
	}

	/// <summary>The bubbles an area attack reaches: only so many at once, those furthest along first.</summary>
	public List<Bubble> Nearest(Vector2 at, float range, int pierce)
		=> InRange(at, range).OrderByDescending(b => b.Ahead).Take(pierce).ToList();

	public void Explode(Vector2 at, float radius, float layers, int pierce)
	{
		Air.Add(0.35f, (c, p) =>
		{
			float r = radius * (1f - Mathf.Pow(1f - p, 3f));
			c.DrawCircle(at, r, new Color(1f, 0.69f, 0.25f, 0.75f * (1f - p)));
			c.DrawArc(at, r * 1.15f, 0, Mathf.Tau, 40, new Color(1f, 0.95f, 0.75f, 1f - p), 6f, true);
		});
		foreach (var b in Nearest(at, radius, pierce)) Pop(b, layers, new Color("ffb040"));
	}

	public void Push(Vector2 at, float radius, float distance)
	{
		foreach (var b in InRange(at, radius)) b.Haul(distance);
	}

	// ------------------------------------------------------------ shots

	public void Fire(Shot shot)
	{
		shot.Owner = _by;
		if (_shots.Count < MaxShots) _shots.Add(shot);
	}

	void UpdateShots(float dt)
	{
		for (int i = _shots.Count - 1; i >= 0; i--)
		{
			var s = _shots[i];
			_by = s.Owner;
			if (s.Homing)
			{
				bool gone = s.Target == null || s.Target.Dead || !Hittable(s.Target) || s.Hit.Contains(s.Target);
				// Look for a new target after a miss, or to carry a piercing sting onward.
				if (gone) s.Target = s.Retarget || s.Hit.Count > 0 ? InRange(s.Pos, 260f).Where(b => !s.Hit.Contains(b) && (b.Lit || s.NightSight)).OrderBy(b => b.Pos.DistanceSquaredTo(s.Pos)).FirstOrDefault() : null;
				if (s.Target != null) s.Dir = (s.Target.Pos - s.Pos).Normalized();
			}
			float step = Mathf.Min(s.Speed * dt, s.Travel);
			var end = s.Pos + s.Dir * step;
			var struck = _bubbles
				.Where(b => !b.Dead && Hittable(b) && !s.Hit.Contains(b)
					&& Geometry2D.GetClosestPointToSegment(b.Pos, s.Pos, end).DistanceTo(b.Pos) < Bubble.DrawRadius(b.Layers) + 8f * s.Size)
				.OrderBy(b => b.Pos.DistanceSquaredTo(s.Pos)).ToList();
			foreach (var b in struck)
			{
				Pop(b, s.Pops + s.Ramp * s.Hit.Count, s.Color);
				s.OnHit?.Invoke(b);
				s.Hit.Add(b);
				if (--s.Pierce <= 0) break;
			}
			s.Pos = end;
			s.Travel -= step;
			if (s.Pierce <= 0 || s.Travel <= 0.01f) _shots.RemoveAt(i);
		}
		_by = null;
	}

	void DrawShots(CanvasItem c)
	{
		var ink = new Color("3a2410");
		foreach (var s in _shots)
		{
			if (s.Sprite != null)
			{
				// A rolling ball turns as it travels
				float half = 12f * s.Size;
				c.DrawSetTransform(s.Pos, s.Travel * 0.04f, Vector2.One);
				c.DrawTextureRect(s.Sprite, new Rect2(-half, -half, half * 2f, half * 2f), false);
				c.DrawSetTransform(Vector2.Zero);
				continue;
			}
			var side = s.Dir.Orthogonal() * 6f * s.Size;
			var pts = new[] { s.Pos + s.Dir * 14f * s.Size, s.Pos - s.Dir * 8f * s.Size + side, s.Pos - s.Dir * 8f * s.Size - side };
			c.DrawColoredPolygon(pts, s.Color);
			c.DrawPolyline(new[] { pts[0], pts[1], pts[2], pts[0] }, ink, 2.5f, true);
		}
	}

	// ------------------------------------------------------------ puddles

	public void AddPuddle(Puddle p)
	{
		p.Owner ??= _by;
		var spots = new Vector2[p.Kind == PuddleKind.Rain ? 40 : 6];
		for (int i = 0; i < spots.Length; i++) spots[i] = p.Pos + new Vector2(GD.Randf() - 0.5f, (GD.Randf() - 0.5f) * 0.7f) * p.Radius * (p.Kind == PuddleKind.Rain ? 1.8f : 1.1f);
		p.Spots = spots;
		_puddles.Add(p);
		if (p.Kind is not (PuddleKind.Rain or PuddleKind.Mud)) Ground.Ring(p.Pos, p.Radius * 1.2f, p.Kind == PuddleKind.Slime ? new Color("b8d8a0") : Colors.White, 0.35f, 6f);
	}

	void UpdatePuddles(float dt)
	{
		for (int i = _puddles.Count - 1; i >= 0; i--)
		{
			var p = _puddles[i];
			p.Age += dt;
			if (p.Grow && p.Age < 4f)
			{
				p.Radius *= 1f + 0.12f * dt;
				if (p.Bog) p.Dps += 0.2f * dt;
			}
			if ((p.Left -= dt) <= 0f) _puddles.RemoveAt(i);
		}
	}

	/// <summary>Applies the patches under a bubble. Returns its speed multiplier, the layers a second it loses and whose patch that is.</summary>
	(float speed, float dps, Tower? by) Soak(Bubble b, float dt, out bool wet)
	{
		float slow = 0f, stacked = 1f, dps = 0f, bog = 0f;
		Tower? by = null;
		wet = false;
		foreach (var p in _puddles)
		{
			if (p.Pos.DistanceTo(b.Pos) >= p.Radius) continue;
			if (p.Stack) stacked *= 1f - p.Slow;
			else slow = Mathf.Max(slow, p.Slow);
			bool worn = p.Dps > 0f && !b.Hazy && p.Busy++ < p.Pierce;
			if (worn && (p.Bog || p.Dps > dps)) by = p.Owner;
			if (worn && p.Bog) bog += p.Dps;
			else if (worn) dps = Mathf.Max(dps, p.Dps);
			// Moonlight holds a Mirage solid like foam does, and counts as the hero's debuff.
			if (p.Kind == PuddleKind.Moon) { wet = true; b.Mark(0.2f, p.Owner?.SeatNo ?? 0); }
			if (p.Kind is PuddleKind.Honey or PuddleKind.Web) b.Mark(0.2f, p.Owner?.SeatNo ?? 0);
			if (p.Kind is PuddleKind.Foam or PuddleKind.Rain or PuddleKind.Whirl or PuddleKind.Web)
			{
				wet = true;
				b.Soak(p.Wet, 0.2f);
			}
			if (p.Kind == PuddleKind.Stink)
			{
				if (p.Solid) b.HoldSolid(0.2f);
				if (!b.Hazy)
				{
					b.Soak(p.Wet, 0.2f);
					if (p.Soften > 0f) b.Crack(0.2f, 1f - p.Soften, 0f);
				}
			}
			if (b.Hazy) continue;
			if (p.NoRegrow) b.NoRegrowTime = Mathf.Max(b.NoRegrowTime, 0.2f);
			if (worn && p.Linger > 0f) b.Poison(p.Dps, p.Linger, p.Owner);
			if (p.PullIn > 0f)
			{
				b.Haul(p.PullIn * dt, b.Lane.OffsetNear(p.Pos, b.Dist));
			}
			if (p.Entered.Add(b)) Enter(b, p);
		}
		// Stacking never takes a bubble below the floor, but one patch may: Cement's 60% is 60%.
		return (Mathf.Max(Mathf.Min(1f - slow, MinStackedSpeed), (1f - slow) * stacked), Mathf.Max(dps, bog), by);
	}

	void Enter(Bubble b, Puddle p)
	{
		if (p.EntryStop > 0f) b.Freeze(p.EntryStop);
		if (p.Glue > 0f && !b.Glued) { b.Glued = true; b.Freeze(p.Glue, once: true); }
		if (p.Trap > 0f && !b.Trapped)
		{
			b.Trapped = true;
			b.Freeze(p.Trap, once: true);
			if (p.TrapSlow > 0f) b.Slow(1f - p.TrapSlow, p.Trap + 2f);
		}
		if (p.SendBack > 0f && !b.SentBack && !b.IsBoss && p.Owner != null && Time >= p.Owner.SendBackAt)
		{
			b.SentBack = true;
			p.Owner.SendBackAt = Time + (p.SendEvery > 0f ? p.SendEvery : 10f);
			Air.Ring(b.Pos, 60f, new Color("a890ff"), 0.5f, 10f);
			b.Dist = Mathf.Max(0f, b.Dist - p.SendBack * b.Lane.Length);
		}
	}

	void DrawPuddles(CanvasItem c)
	{
		DrawWebs(c);
		DrawPits(c);
		foreach (var p in _puddles)
		{
			float a = Mathf.Min(1f, p.Left);
			if (p.Kind == PuddleKind.Moon)
			{
				float wave = 0.5f + 0.5f * Mathf.Sin(Time * 4f);
				c.DrawCircle(p.Pos, p.Radius, new Color(0.78f, 0.9f, 1f, (0.3f + 0.08f * wave) * a));
				c.DrawCircle(p.Pos, p.Radius * 0.62f, new Color(1f, 1f, 0.9f, 0.18f * a));
				c.DrawArc(p.Pos, p.Radius, 0, Mathf.Tau, 64, new Color(0.9f, 0.97f, 1f, 0.9f * a), 5f, true);
				continue;
			}
			if (p.Kind == PuddleKind.Rain)
			{
				foreach (var s in p.Spots)
				{
					var drop = s + new Vector2(0, (Time * 90f + s.X) % 24f - 12f);
					c.DrawLine(drop, drop + new Vector2(0, 14f), new Color(0.75f, 0.95f, 0.2f, 0.7f), 4f, true);
				}
				continue;
			}
			var (fill, edge, dot, size) = p.Kind switch
			{
				PuddleKind.Honey => (new Color("f2b01e"), new Color("a8660a"), new Color("ffe27a"), 9f),
				PuddleKind.Fire => (new Color("ff8a2a"), new Color("b02a08"), new Color("ffd45e"), 9f),
				PuddleKind.Mud => (new Color("8a6a48"), new Color("4a3418"), new Color("b08a58"), 7f),
				PuddleKind.Stink => (new Color("9bb82e"), new Color("4a5e10"), new Color("d8e86a"), 10f),
				PuddleKind.Web => (new Color("f4f4ee"), new Color("8a909a"), new Color("ffffff"), 4f),
				PuddleKind.Whirl => (new Color("5ab8e0"), new Color("1e6a98"), new Color("e8faff"), 6f),
				PuddleKind.Slime => (new Color(p.Dps > 0f ? "8cb85a" : p.Trap > 0f || p.PullIn > 0f ? "8a6a48" : p.Glue > 0f || p.EntryStop > 0f ? "e8b450" : "b4c896"), new Color("5a7a44"), Colors.White, 7f),
				_ => (new Color(p.Dps > 0f ? "e4f6a8" : "f4fafc"), new Color("9fb4bf"), Colors.White, 11f),
			};
			var ring = MapData.Ring(p.Pos, new Vector2(p.Radius, p.Radius * 0.8f), 28);
			c.DrawColoredPolygon(ring, new Color(fill, 0.85f * a));
			c.DrawPolyline(ring.Append(ring[0]).ToArray(), new Color(edge, a), 3.5f, true);
			foreach (var s in p.Spots) c.DrawCircle(s, size, new Color(dot, (p.Kind == PuddleKind.Slime ? 0.45f : 0.85f) * a));
			if (p.Kind == PuddleKind.Whirl) DrawWhirl(c, p, a);
			else if (p.Kind == PuddleKind.Stink) DrawStink(c, p, a);
		}
	}

	/// <summary>A whirlpool's turning arms.</summary>
	void DrawWhirl(CanvasItem c, Puddle p, float a)
	{
		for (int arm = 0; arm < 3; arm++)
		{
			float turn = -Time * 2.2f + arm * Mathf.Tau / 3f;
			var pts = new Vector2[14];
			for (int i = 0; i < pts.Length; i++)
			{
				float f = i / (pts.Length - 1f), ang = turn + f * 3.4f, r = p.Radius * (0.96f - f * 0.85f);
				pts[i] = p.Pos + new Vector2(Mathf.Cos(ang) * r, Mathf.Sin(ang) * r * 0.8f);
			}
			c.DrawPolyline(pts, new Color(1f, 1f, 1f, 0.8f * a), 4f, true);
		}
		c.DrawCircle(p.Pos, p.Radius * 0.1f, new Color(0.1f, 0.35f, 0.55f, 0.9f * a));
	}

	/// <summary>Fumes rising off a stink cloud.</summary>
	void DrawStink(CanvasItem c, Puddle p, float a)
	{
		for (int i = 0; i < 4; i++)
		{
			float phase = (Time * 0.6f + i * 0.25f) % 1f;
			var s = p.Spots[i % p.Spots.Length];
			var from = s + new Vector2(0, 6f - phase * 38f);
			var wave = new[] { from, from + new Vector2(6f, -9f), from + new Vector2(-4f, -18f), from + new Vector2(5f, -27f) };
			c.DrawPolyline(wave, new Color(0.78f, 0.9f, 0.3f, 0.75f * (1f - phase) * a), 3.5f, true);
		}
	}

	// ------------------------------------------------------------ crickets

	/// <summary>The strongest of each kind counts in full, the others add a quarter.</summary>
	static float Strongest(IEnumerable<float> values)
	{
		float best = 0f, sum = 0f;
		foreach (var v in values) { best = Mathf.Max(best, v); sum += v; }
		return best + (sum - best) * 0.25f;
	}

	void UpdateBuffs()
	{
		var crickets = _towers.Where(t => t.Def.Id == "cricket").ToList();
		foreach (var t in _towers)
		{
			var near = t.Def.Id == "cricket" ? new List<Tower>() : crickets.Where(c => t.Position.DistanceTo(c.Position) <= c.Range).ToList();
			t.RateBuff = 1f + Strongest(near.Select(c => c.Buff("buffRate")));
			t.RangeBuff = 1f + Strongest(near.Select(c => c.Buff("buffRange")));
			t.ShotSpeedBuff = 1f + Strongest(near.Select(c => c.Buff("buffShot")));
			t.PierceBuff = near.Count == 0 ? 0 : Mathf.RoundToInt(near.Max(c => c.Buff("buffPierce")));
			t.EchoBuff = near.Any(c => c.Buff("echo") > 0f);
			t.Wet = t.Def.Swims && _map.OnWater(t.Position);
		}
		ApplyHeroAuras();
		ApplyHoneydew();
		// A beam has no attacks to speed up or to add to, so a Chorus makes it strip more instead.
		foreach (var t in _towers)
			if (t.Def.Id == "firefly")
				t.DamageBuff *= 1f + Strongest(crickets.Where(c => t.Position.DistanceTo(c.Position) <= c.Range).Select(c => c.Buff("buffRate")));
		foreach (var t in _towers)
			if (t.Def.Id == "firefly" && t.EchoBuff) t.DamageBuff *= 1.2f;
		UpdateGloop();
		_moonDust = _towers.Select(t => t.Buff("glowMark")).DefaultIfEmpty(0f).Max();
		_income = Strongest(crickets.Select(c => c.Buff("income")));
	}

	/// <summary>The round reward, challenge rewards and the Cricket's Encore and Golden Concert pay out once a round is cleared.</summary>
	void UpdateRoundEnd()
	{
		if (_toSpawn > 0 || _bossPending != null) _roundLive = true;
		if (!_roundLive || _toSpawn > 0 || _bossPending != null || _bubbles.Count > 0 || _born.Count > 0) return;
		_roundLive = false;
		_roundCleared = true;
		// Not when the last bubble of the round is the one that lost the game.
		if (_lives > 0) Sound.Play(Sfx.RoundClear);
		PayRound();
		PayTakings();
		PayFarms();
		PayChallenge();
		BankHeroPops();
		if (!_tutorial && _wave >= GameData.Economy.Rounds) Win();
		var crickets = _towers.Where(t => t.Def.Id == "cricket").ToList();
		float bonus = Strongest(crickets.Select(c => c.Buff("encore")));
		bonus += Strongest(crickets.Select(c => c.Buff("golden") * _towers.Count(t => t != c && t.Position.DistanceTo(c.Position) <= c.Range)));
		if (bonus <= 0f) return;
		Earn(Mathf.RoundToInt(bonus));
		foreach (var c in crickets.Where(c => c.Buff("encore") > 0f)) Air.Coins(c.Position);
		Message($"Serenade bonus: {Each(Mathf.RoundToInt(bonus))}");
	}

	/// <summary>A barman's takings go to the player who brought him, not to the team.</summary>
	void PayTakings()
	{
		foreach (var seat in _seats)
		{
			if (seat is not { Left: false, Hero: { } hero } || hero.Takings <= 0) continue;
			seat.Coins += hero.Takings;
			hero.Serve();
			Air.Coins(hero.Position);
			if (seat == Me) Message($"Round {_wave} cleared. {hero.Info.Name} took {hero.Takings} coins at the bar");
		}
	}

	/// <summary>Whether what is acting now can touch this bubble: a hazy Mirage cannot be, by most.</summary>
	public bool CanHit(Bubble b) => Hittable(b);
	public bool InYard(Bubble b) => !b.Dead && _bubbles.Contains(b);

	/// <summary>The flat reward, the same for each player however many are playing. A later message may cover its own.</summary>
	void PayRound()
	{
		int each = GameData.Economy.RoundCoins;
		if (_tutorial || each <= 0) return;
		Earn(each * _seats.Count(s => s is { Left: false }));
		Message($"Round {_wave} cleared: {each} coins");
	}
}
