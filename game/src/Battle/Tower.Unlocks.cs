using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

namespace BubbleDefense;

/// <summary>The bugs earned with lifetime pops: Weevil, Tumblebug, Atlas Moth, Garden Spider and Ladybird.</summary>
public partial class Tower
{
	// ------------------------------------------------------------ weevil

	Bubble? _jabbed;
	float _jabRamp, _lastJab;

	/// <summary>Bubbles one jab reaches: Twin Jab's second, and any a Cricket's pierce adds.</summary>
	int Jabs => 1 + (Has("twin") ? 1 : 0) + PierceBuff;

	/// <summary>A snout jab. Plates mean nothing to it, and what it hits may crack for every other bug.</summary>
	void Jab(Battle battle, Bubble target)
	{
		_squash = 0.7f; _recoil = -10f;
		float now = battle.Time;
		if (_jabbed != target)
		{
			// Deep Bore keeps the ramp for a moment after a pop, so the next bubble starts where the last left off.
			bool carry = _jabbed is { Dead: true } && now - _lastJab <= S("rampKeep") + Def.Cooldown / Rate + 0.1f;
			if (!carry) _jabRamp = 0f;
			_jabbed = target;
		}
		_lastJab = now;
		JabAt(battle, target, Pops + _jabRamp);
		_jabRamp = Mathf.Min(S("rampCap"), _jabRamp + S("rampStep"));
		if (Jabs < 2) return;
		foreach (var next in Prefer(battle.Aim(this, Position, Range).Where(b => b != target)).Take(Jabs - 1)) JabAt(battle, next, Pops);
	}

	void JabAt(Battle battle, Bubble b, float layers)
	{
		var from = Muzzle(84f);
		var to = b.Pos;
		battle.Air.Add(0.18f, (c, p) =>
		{
			c.DrawLine(from, to, new Color(1f, 0.97f, 0.82f, 1f - p), 8f * (1f - p) + 2f, true);
			c.DrawCircle(to, 8f + 18f * p, new Color(1f, 0.95f, 0.7f, 0.9f * (1f - p)));
		});
		if (b.IsBoss) layers *= 1f + S("bossMul");
		if (Has("crack")) CrackAt(battle, b);
		// A Warden's plates count for nothing; a boss's armour for half.
		battle.Pop(b, layers, new Color("e8d8b0"), soak: b.IsBoss ? 0.5f : b.Kind == BubbleKind.Warden ? 0f : 1f);
	}

	void CrackAt(Battle battle, Bubble b)
	{
		float soak = Has("crackFull") ? 0f : 1f / Mathf.Max(1f, S("crackPow"));
		b.Crack(S("crack"), soak, S("crackBonus"));
		if (!Has("crackSpread")) return;
		foreach (var o in battle.InRange(b.Pos, S("crackReach")).Where(o => o != b && o.Armoured && !o.Cracked).OrderBy(o => o.Pos.DistanceSquaredTo(b.Pos)).Take(N("crackSpread")))
		{
			o.Crack(S("crack"), soak, S("crackBonus"));
			var a = b.Pos;
			var z = o.Pos;
			battle.Air.Add(0.3f, (c, p) => c.DrawLine(a, z, new Color(1f, 1f, 1f, 1f - p), 3f, true));
		}
	}

	// ------------------------------------------------------------ tumblebug

	/// <summary>Lobs balls of mud onto the track beyond the lead bubble; each rolls back down it against the crowd.</summary>
	void Roll(Battle battle, Bubble target)
	{
		_squash = 0.9f; _recoil = -8f; _burst = 1f;
		float radius = 15f * (1f + S("size"));
		var mud = new Color("8a6a48");
		for (int i = 0; i < N("balls"); i++)
		{
			// Land ahead of where the lead will be when this ball arrives, or a quick one is never under it.
			var lane = target.Lane;
			float start = Mathf.Min(lane.Length, target.Dist + target.Velocity * (0.4f + 0.6f * i) + 30f);
			var spot = lane.At(start);
			float travel = Has("avalanche") ? start : S("roll");
			var ball = new Roller
			{
				Owner = this, Lane = lane, Dist = start, Left = travel, Radius = radius, Pops = Pops, Pierce = Pierce,
				Slow = S("slow"), SlowTime = S("slowTime"), Mark = S("mark"), MarkTime = S("markTime"), Shove = S("shove"),
				Trail = S("trail"), TrailTime = S("trailTime"), Compost = S("compost"),
				Mound = Has("mound"), Avalanche = Has("avalanche"), Split = Has("split"),
			};
			Lob(battle, Muzzle(40f), spot, 0.4f, 70f, radius * 0.8f, mud, new Color("3a2410"), () => battle.AddRoller(ball), 0.6f * i);
		}
	}

	// ------------------------------------------------------------ atlas moth

	int _arcs;

	/// <summary>A bolt of static at the lead bubble, jumping on to the nearest bubbles. Whatever it touches glows.</summary>
	void Arc(Battle battle, Bubble target)
	{
		_squash = 0.5f; _burst = 1.5f;
		bool clap = Has("clap") && ++_arcs % 5 == 0;
		int jumps = N("jumps") + PierceBuff, forks = Has("fork") ? 2 : 1;
		float reach = S("jumpReach") * (1f + S("jumpWide")), layers = Pops;
		var hit = new HashSet<Bubble> { target };
		Zap(battle, Muzzle(40f), target, layers, clap);
		var wave = new List<Bubble> { target };
		// A fork doubles the bubbles an arc can reach, not the number of jumps; Thunderhead's endless arc stops at 30.
		int cap = jumps >= 99 ? 30 + PierceBuff : (jumps + 1) * forks;
		for (int jump = 0; jump < jumps && wave.Count > 0 && hit.Count < cap; jump++)
		{
			layers *= 1f + S("jumpRamp");
			var next = new List<Bubble>();
			foreach (var from in wave)
				foreach (var to in battle.InRange(from.Pos, reach).Where(b => !hit.Contains(b)).OrderBy(b => b.Pos.DistanceSquaredTo(from.Pos)).Take(forks).ToList())
				{
					if (hit.Count >= cap) break;
					hit.Add(to);
					Zap(battle, from.Pos, to, layers, clap);
					next.Add(to);
				}
			wave = next;
		}
		if (clap) battle.Air.Ring(Position, Def.Footprint * 2.5f, new Color("bfe4ff"), 0.4f, 8f);
	}

	void Zap(Battle battle, Vector2 from, Bubble b, float layers, bool clap)
	{
		var to = b.Pos;
		var pts = new List<Vector2> { from };
		var side = (to - from).Orthogonal().Normalized();
		for (int i = 1; i < 5; i++) pts.Add(from.Lerp(to, i / 5f) + side * (GD.Randf() - 0.5f) * 22f);
		pts.Add(to);
		var line = pts.ToArray();
		battle.Air.Add(0.24f, (c, p) =>
		{
			c.DrawPolyline(line, new Color(0.55f, 0.8f, 1f, 0.55f * (1f - p)), 10f * (1f - p) + 3f, true);
			c.DrawPolyline(line, new Color(1f, 1f, 1f, 1f - p), 3f, true);
		});
		battle.PopThen(b, layers, new Color("bfe4ff"), o =>
		{
			o.Glow(S("glow"));
			if (Has("slow")) o.Slow(1f - S("slow"), S("slowTime"));
			// The clap is rare enough to take hold even on a bubble the last arc stunned.
			if (clap) o.Freeze(S("clap"), once: true);
			else if (Has("stun")) o.Freeze(S("stun"));
		});
	}

	// ------------------------------------------------------------ ladybird

	/// <summary>Throws a shell out along the line to the lead bubble, out to the edge of its reach, and back.</summary>
	void Throw(Battle battle, Bubble target)
	{
		_squash = 0.8f; _recoil = 6f; _burst = 1f;
		int shells = N("shells");
		var targets = Prefer(battle.Aim(this, Position, Range));
		for (int i = 0; i < shells; i++)
		{
			// A pair each take a bubble of their own; a bigger flight fans out round the lead.
			var aim = shells <= 2 && targets.Count > 0 ? targets[i % targets.Count] : target;
			float turn = shells <= 2 ? (aim == target && i > 0 ? 0.12f : 0f) : (i - (shells - 1) / 2f) * 0.2f;
			// Lead it halfway: enough to catch a quick one, without throwing past the crowd behind it.
			var dir = DMath.Turned((battle.PointAhead(aim, Position.DistanceTo(aim.Pos) / 1120f) - Position).Normalized(), turn);
			battle.AddBoomerang(new Boomerang
			{
				Owner = this, Pos = Muzzle(30f), Goal = Position + dir * Range, Speed = 560f * ShotSpeedBuff, Pops = Pops, Size = S("size"), Left = Pierce,
				Bounces = N("ricochet"), Mark = S("mark"), MarkTime = S("markTime"), MarkSpread = N("markSpread"), SolidMark = Has("solidMark"),
			});
		}
	}

	// ------------------------------------------------------------ garden spider

	float _web = 1f;

	/// <summary>Spins webs across the track, then bites whatever they hold.</summary>
	void Spider(float dt, Battle battle)
	{
		if ((_web -= dt) <= 0f)
		{
			int lays = Has("parlour") ? 2 : 1;
			bool laid = false;
			for (int i = 0; i < lays; i++) laid |= battle.LayWeb(this);
			if (laid) { _squash = 0.6f; _burst = 1f; }
			_web = laid ? Mathf.Max(0.6f, S("webEvery")) : 0.6f;
		}
		var held = battle.HeldIn(Position, Range);
		if (held.Count > 0)
		{
			float want = DMath.Angle(held[0].Pos - Position) + Mathf.Pi / 2f;
			Facing = Mathf.LerpAngle(Facing, want, Mathf.Min(1f, dt * 14f));
		}
		_cd -= dt * Rate;
		if (_cd > 0f || held.Count == 0) { _cd = Mathf.Max(_cd, 0f); return; }
		_cd = Mathf.Max(_cd + Def.Cooldown, 0f);
		Swings++;
		_squash = 0.8f; _recoil = -6f;
		Bite(battle, held);
		if (EchoBuff && ++_attacks % 5 == 0) Bite(battle, held.Where(b => !b.Dead).ToList());
	}

	void Bite(Battle battle, List<Bubble> held)
	{
		foreach (var b in Has("biteAll") ? held : held.Take(1).ToList())
		{
			var from = Muzzle(50f);
			var to = b.Pos;
			battle.Air.Add(0.2f, (c, p) =>
			{
				c.DrawLine(from, to, new Color(0.95f, 0.95f, 0.9f, 0.9f * (1f - p)), 3f, true);
				c.DrawCircle(to, 6f + 10f * p, new Color(0.75f, 0.1f, 0.1f, 0.8f * (1f - p)));
			});
			battle.Pop(b, Pops, new Color("c8d8a0"));
			if (Has("paralyse") && !b.Bitten)
			{
				b.Bitten = true;
				b.Extend(S("paralyse"));
			}
		}
	}
}
