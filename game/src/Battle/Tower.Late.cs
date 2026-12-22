using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

namespace BubbleDefense;

/// <summary>
/// The six bugs past 1,200,000 pops: Stink Bug, Farming Ant, Whirligig Beetle, Antlion, Rhino Beetle and Ant Nest.
/// Stink clouds and whirlpools are puddles, pits are in Battle.Late.cs, and the nest's ants live here.
/// </summary>
public partial class Tower
{
	// ------------------------------------------------------------ stink bug

	/// <summary>Lobs a stink bomb ahead of the crowd. It bursts into a cloud that rots what stands in it.</summary>
	void Stink(Battle battle, Bubble target)
	{
		_squash = 0.9f; _recoil = -5f;
		float radius = S("blob") * (1f + S("radius")), life = S("duration") * (1f + S("lasts"));
		float leadAt = Mathf.Min(target.Lane.Length, target.Dist + target.Velocity * 0.9f);

		void Throw(Vector2 spot, float seconds)
		{
			var zone = Zone(PuddleKind.Stink, spot, radius, seconds);
			Lob(battle, Muzzle(55f), spot, 0.55f, 80f, 11f, new Color("b8d040"), new Color("3e4e0c"), () => battle.AddPuddle(zone));
		}

		for (int i = 0; i < N("puddles"); i++)
			Throw(i == 0 ? battle.PointAhead(target, 0.9f) : target.Lane.At(Mathf.Max(0f, leadAt - 100f * i)), life);
		// Miasma: every third throw covers all the track in reach.
		if (Has("flood") && _spits++ % 3 == 0)
			foreach (var spot in battle.TrackSpots(Position, Range, 14)) Throw(spot, 6f);
	}

	// ------------------------------------------------------------ whirligig beetle

	/// <summary>Flicks a whirlpool onto the track ahead of the crowd.</summary>
	void Whirl(Battle battle, Bubble target)
	{
		_squash = 0.8f; _recoil = -4f; _arms = 1f; _burst = 1.5f;
		float radius = S("blob") * (1f + S("radius")) * (Wet ? 1f + S("waterBlob") : 1f), life = S("duration") * (1f + S("lasts"));
		float leadAt = Mathf.Min(target.Lane.Length, target.Dist + target.Velocity * 0.9f);
		for (int i = 0; i < N("puddles"); i++)
		{
			var spot = i == 0 ? battle.PointAhead(target, 0.9f) : target.Lane.At(Mathf.Max(0f, leadAt - 100f * i));
			var zone = Zone(PuddleKind.Whirl, spot, radius, life);
			Lob(battle, Muzzle(50f), spot, 0.5f, 60f, 10f, new Color("bfeeff"), new Color("1e6a98"), () => battle.AddPuddle(zone));
		}
	}

	// ------------------------------------------------------------ rhino beetle

	/// <summary>Rears up and slams: strips what is near and throws it back along the track.</summary>
	void Slam(Battle battle)
	{
		_squash = 1.1f; _recoil = 12f; _burst = 2f; _arms = 1f;
		float range = Range;
		var at = Position;
		var dust = new Color("c8a878");
		battle.Air.Ring(at, range, dust, 0.5f, 18f);
		battle.Air.Ring(at, range * 0.62f, new Color("fff0cc"), 0.4f, 8f, 0.06f);
		battle.Ground.Dust(at, Def.Footprint * 1.6f);
		for (int i = 0; i < 8; i++)
		{
			float a = Mathf.Tau * i / 8f + 0.2f;
			var from = at + DMath.FromAngle(a) * 24f;
			var to = at + DMath.FromAngle(a) * range * 0.9f;
			battle.Air.Add(0.35f, (c, p) => c.DrawLine(from.Lerp(to, p * 0.5f), from.Lerp(to, p), new Color(dust, 1f - p), 6f * (1f - p) + 1f, true));
		}
		foreach (var b in battle.Nearest(at, range, Pierce))
		{
			float layers = Pops * (b.IsBoss ? 1f + S("bossMul") : 1f);
			battle.PopThen(b, layers, dust, o =>
			{
				if (Has("knock")) o.Haul(S("knock"));
				if (Has("slow")) o.Slow(1f - S("slow"), S("slowTime"));
				if (Has("stun")) o.Freeze(S("stun"));
				if (Has("mark")) o.Mark(S("mark"), S("markTime"));
			}, soak: 1f - S("armourPierce"));
		}
	}

	// ------------------------------------------------------------ farming ant

	/// <summary>It has nothing to fire: it tends its aphids now and then, and pays out at the end of a round (Battle.Late.cs).</summary>
	void Farm(float dt, Battle battle)
	{
		Facing += DMath.Sin(_time * 0.8f) * dt * 0.25f;
		if ((_cd -= dt) > 0f) return;
		_cd = Def.Cooldown;
		_squash = 0.4f; _arms = 1f;
		battle.Air.Sparkles(Position + new Vector2(0f, -Def.Footprint * 0.6f), 2, new Color("c8f070"));
	}

	// ------------------------------------------------------------ antlion

	/// <summary>Digs pits where bubbles are coming. Each pit is its own thing (Battle.Late.cs) and snaps by itself.</summary>
	void Antlion(float dt, Battle battle)
	{
		var near = battle.Aim(this, Position, Range).OrderByDescending(b => b.Ahead).FirstOrDefault();
		if (near != null) Facing = Mathf.LerpAngle(Facing, DMath.Angle(near.Pos - Position) + Mathf.Pi / 2f, Mathf.Min(1f, dt * 10f));
		else Facing += DMath.Sin(_time * 0.8f) * dt * 0.25f;
		_cd -= dt * Rate;
		if (_cd > 0f) return;
		if (!battle.LayPit(this)) { _cd = 0.6f; return; }
		Swings++;
		_squash = 0.8f; _arms = 1f; _recoil = -6f;
		// The first pit comes quickly, so a new Antlion is not idle while the crowd walks in.
		_cd = Mathf.Max(_cd + Def.Cooldown * (battle.PitsOf(this) <= 1 ? 0.25f : 1f), 0f);
	}

	/// <summary>A pit goes off: it strips and holds the bubbles around it.</summary>
	public void PitSnap(Battle battle, Vector2 at, float radius)
	{
		_squash = 0.6f; _arms = 1f;
		var sand = new Color("d8b878");
		battle.Air.Ring(at, radius * 1.4f, sand, 0.4f, 10f);
		battle.Air.Sparkles(at, 8, sand);
		battle.Ground.Dust(at, radius);
		float hold = S("pitHold"), slow = S("pitSlow");
		foreach (var b in battle.InRange(at, radius * 1.5f).OrderBy(b => b.Pos.DistanceSquaredTo(at)).Take(Pierce).ToList())
		{
			float layers = Pops * (b.IsBoss ? 1f + S("bossMul") : 1f);
			battle.PopThen(b, layers, sand, o =>
			{
				o.Freeze(hold, once: true);
				if (slow > 0f) o.Slow(1f - slow, hold + 3f);
			});
		}
	}

	// ------------------------------------------------------------ ant nest

	sealed class Ant
	{
		public Vector2 Pos, Dir = new(0f, -1f);
		/// <summary>0 resting in the nest, 1 running out, 2 biting, 3 running home.</summary>
		public int State;
		public Bubble? Prey;
		public int Bites;
		public float Wait, Gap, Walk;
	}

	readonly List<Ant> _ants = new();

	/// <summary>How many ants are out of the nest, for the dev checks.</summary>
	public int AntsOut => _ants.Count(a => a.State != 0);

	void Nest(float dt, Battle battle)
	{
		int want = N("ants");
		while (_ants.Count < want) _ants.Add(new Ant { Pos = Position, Wait = 0.35f * _ants.Count });
		if (_ants.Count > want) _ants.RemoveRange(want, _ants.Count - want);

		var reach = Prefer(battle.Aim(this, Position, Range + 40f)).Where(battle.CanHit).ToList();
		if (reach.Count > 0) Facing = Mathf.LerpAngle(Facing, DMath.Angle(reach[0].Pos - Position) + Mathf.Pi / 2f, Mathf.Min(1f, dt * 8f));
		else Facing += DMath.Sin(_time * 0.8f) * dt * 0.25f;

		float speed = S("antSpeed");
		for (int i = 0; i < _ants.Count; i++)
		{
			var a = _ants[i];
			// Prey that is gone, out of the nest's reach or out of sight is dropped.
			if (a.Prey != null && (!battle.InYard(a.Prey) || !battle.CanHit(a.Prey) || a.Prey.Pos.DistanceTo(Position) > Range + 60f)) a.Prey = null;
			switch (a.State)
			{
				case 0:
					a.Pos = Position;
					if ((a.Wait -= dt) > 0f || reach.Count == 0) break;
					a.Prey = PickPrey(reach, a, i);
					a.State = 1;
					break;
				case 1:
					if (a.Prey == null && !Retarget(a, reach, i)) { a.State = 3; break; }
					if (Walk(a, a.Prey!.Pos, speed * dt, Reach(a.Prey))) (a.State, a.Gap) = (2, 0.1f);
					break;
				case 2:
					if (a.Prey == null)
					{
						a.State = Retarget(a, reach, i) ? 1 : 3;
						break;
					}
					Walk(a, a.Prey.Pos, speed * dt, Reach(a.Prey));
					if ((a.Gap -= dt) > 0f) break;
					a.Gap = S("biteGap");
					Bite(battle, a.Prey);
					if (++a.Bites >= N("stamina")) a.State = 3;
					break;
				default:
					if (Walk(a, Position, speed * dt, 4f))
					{
						a.State = 0;
						a.Bites = 0;
						a.Wait = Mathf.Max(0.2f, S("rest"));
					}
					break;
			}
		}
	}

	static float Reach(Bubble b) => (b.IsBoss ? b.BossRadius : Bubble.DrawRadius(b.Layers)) * 0.85f;

	/// <summary>Takes a bubble no other ant is on if there is one, or shares the crowd out by number.</summary>
	Bubble PickPrey(List<Bubble> reach, Ant me, int index)
	{
		foreach (var b in reach)
			if (!_ants.Any(o => o != me && o.Prey == b && o.State != 0)) return b;
		return reach[index % reach.Count];
	}

	bool Retarget(Ant a, List<Bubble> reach, int index)
	{
		if (reach.Count == 0) return false;
		a.Prey = PickPrey(reach, a, index);
		return true;
	}

	/// <summary>Runs towards a point. True once within <paramref name="close"/> of it.</summary>
	static bool Walk(Ant a, Vector2 to, float step, float close)
	{
		var way = to - a.Pos;
		float gap = way.Length();
		if (gap > 0.01f) a.Dir = way / gap;
		if (gap <= close) return true;
		a.Pos += a.Dir * Mathf.Min(step, gap - close * 0.5f);
		a.Walk += step * 0.35f;
		return gap - step <= close;
	}

	void Bite(Battle battle, Bubble b)
	{
		Swings++;
		_squash = 0.25f;
		float layers = Pops * (b.IsBoss ? 1f + S("bossMul") : 1f);
		var jaws = new Color("e0602a");
		battle.Air.Sparkles(b.Pos, 2, jaws);
		battle.PopPaying(b, layers, jaws, S("compost"), 1f - S("armourPierce"));
		if (!Has("cleave")) return;
		foreach (var o in battle.InRange(b.Pos, 46f).Where(o => o != b).OrderBy(o => o.Pos.DistanceSquaredTo(b.Pos)).Take(N("cleave")).ToList())
			battle.PopPaying(o, layers, jaws, S("compost"), 1f - S("armourPierce"));
	}

	/// <summary>The ants that are out, small and busy.</summary>
	void DrawAnts(CanvasItem c)
	{
		if (Def.Id != "antnest" || _sellT >= 0f) return;
		var ink = new Color("2a1608");
		var fill = new Color(Tiers[1] >= 5 ? "7a1a10" : Tiers[1] >= 3 ? "a02a16" : "b8451e");
		foreach (var a in _ants)
		{
			if (a.State == 0) continue;
			var d = a.Dir;
			var side = d.Orthogonal();
			for (int k = -1; k <= 1; k++)
			{
				float sway = Mathf.Sin(a.Walk * 2.2f + k * 2.1f) * 2.6f;
				var root = a.Pos + d * (k * 3.2f);
				c.DrawLine(root, root + side * 6.5f + d * sway, ink, 1.6f, true);
				c.DrawLine(root, root - side * 6.5f - d * sway, ink, 1.6f, true);
			}
			foreach (var (back, r) in new[] { (-7.5f, 4.8f), (-1.5f, 3.4f), (4.5f, 3.8f) })
			{
				c.DrawCircle(a.Pos + d * back, r + 1.5f, ink);
				c.DrawCircle(a.Pos + d * back, r, fill);
			}
			c.DrawLine(a.Pos + d * 7f, a.Pos + d * 11f + side * 3f, ink, 1.3f, true);
			c.DrawLine(a.Pos + d * 7f, a.Pos + d * 11f - side * 3f, ink, 1.3f, true);
			c.DrawCircle(a.Pos + d * 2.5f - side * 0.5f, 1f, new Color(1, 1, 1, 0.55f));
		}
	}
}
