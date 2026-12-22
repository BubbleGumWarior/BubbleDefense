using Godot;
using System.Collections.Generic;
using System.Linq;

namespace BubbleDefense;

/// <summary>
/// The Water Strider. It goes on ponds as well as on the lawn, and is quicker and reaches further on water.
/// It taps the surface and a ripple runs out from it, stripping each bubble it passes once.
/// </summary>
public partial class Tower
{
	/// <summary>How fast a ripple runs outward, in map units a second.</summary>
	const float RippleSpeed = 520f;

	sealed class Ripple
	{
		public Vector2 At;
		public float Radius, Max, Push, Wait;
		/// <summary>How many more bubbles it can strip.</summary>
		public int Left;
		public readonly HashSet<Bubble> Hit = new();
	}

	readonly List<Ripple> _ripples = new();
	int _taps;

	/// <summary>Set every step: it swims, and is on a pond.</summary>
	public bool Wet;
	public bool Strides => Def.Id == "waterstrider";

	void Stride(float dt, Battle battle)
	{
		var target = Prefer(battle.Aim(this, Position, Range)).FirstOrDefault();
		if (target != null) Facing = Mathf.LerpAngle(Facing, DMath.Angle(target.Pos - Position) + Mathf.Pi / 2f, Mathf.Min(1f, dt * 14f));
		else Facing += DMath.Sin(_time * 0.8f) * dt * 0.25f;

		_cd -= dt * Rate;
		if (_cd > 0f || target == null) { _cd = Mathf.Max(_cd, 0f); return; }
		_cd = Mathf.Max(_cd + Def.Cooldown, 0f);
		Swings++;
		Tap(battle, 0f);
		if (EchoBuff && ++_attacks % 5 == 0) Tap(battle, 0.11f);
	}

	void Tap(Battle battle, float later)
	{
		_arms = 1f; _squash = 0.5f; _burst = 2f;
		bool great = Has("tsunami") && ++_taps % 4 == 0;
		for (int i = 0; i < N("ripples"); i++)
			_ripples.Add(new Ripple
			{
				At = Position,
				Max = Range * (great ? 2f : 1f),
				Wait = later + i * 0.22f,
				Left = Pierce + (great ? 30 : 0),
				Push = S("push") + (great ? S("tsunami") : 0f),
			});
		if (Has("spear")) Spear(battle);
	}

	/// <summary>Ripples already on their way run on, whatever happens to the bug that made them.</summary>
	void RunRipples(float dt, Battle battle)
	{
		foreach (var r in _ripples)
		{
			if (r.Wait > 0f) { r.Wait -= dt; continue; }
			r.Radius += RippleSpeed * dt;
			if (r.Left <= 0) continue;
			var reached = battle.InRange(r.At, Mathf.Min(r.Radius, r.Max)).Where(b => !r.Hit.Contains(b) && battle.CanHit(b))
				.OrderBy(b => b.Pos.DistanceSquaredTo(r.At)).Take(r.Left).ToList();
			foreach (var b in reached)
			{
				r.Left--;
				r.Hit.Add(b);
				Splash(battle, b, r);
			}
		}
		_ripples.RemoveAll(r => r.Radius >= r.Max);
	}

	void Splash(Battle battle, Bubble b, Ripple r)
	{
		float layers = Pops * (b.IsBoss ? 1f + S("bossMul") : 1f);
		battle.PopThen(b, layers, new Color("c8f2ff"), x =>
		{
			// What comes out of a split bubble has had this ripple too.
			r.Hit.Add(x);
			if (Has("slow")) x.Slow(1f - S("slow"), S("slowTime"));
			if (Has("freeze")) x.Freeze(S("freeze"));
			if (r.Push > 0f) x.Haul(r.Push);
			if (Has("mark")) x.Mark(S("mark"), 3f);
		});
	}

	/// <summary>A jab with its beak at the strongest bubble in reach, on top of the ripple.</summary>
	void Spear(Battle battle)
	{
		var prey = battle.Aim(this, Position, Range)
			.OrderByDescending(b => b.IsBoss).ThenByDescending(b => b.LayersInside).ThenByDescending(b => b.Ahead).FirstOrDefault();
		if (prey == null) return;
		Facing = DMath.Angle(prey.Pos - Position) + Mathf.Pi / 2f;
		Vector2 from = Muzzle(50f), at = prey.Pos;
		var shaft = new Color(Tiers[1] >= 6 ? "ffd23f" : "e8f4ff");
		battle.Air.Add(0.2f, (c, p) =>
		{
			var tip = from.Lerp(at, Mathf.Min(1f, p * 3f));
			c.DrawLine(from, tip, new Color("2a1204", 1f - p), 9f, true);
			c.DrawLine(from, tip, new Color(shaft, 1f - p), 5f, true);
			c.DrawCircle(tip, 9f * (1f - p), new Color(shaft, 1f - p));
		});
		battle.PopThen(prey, S("spear") * (prey.IsBoss ? 1f + S("bossMul") : 1f), shaft, x =>
		{
			if (Has("spearStun")) x.Freeze(S("spearStun"));
		});
	}

	/// <summary>The rings on their way out.</summary>
	void DrawRipples(CanvasItem c)
	{
		foreach (var r in _ripples)
		{
			if (r.Wait > 0f) continue;
			float a = 1f - Mathf.Pow(Mathf.Clamp(r.Radius / r.Max, 0f, 1f), 3f);
			float thick = r.Push > S("push") ? 2.4f : 1f;
			c.DrawArc(r.At, r.Radius, 0, Mathf.Tau, 64, new Color(0.92f, 0.98f, 1f, 0.85f * a), 5f * thick, true);
			c.DrawArc(r.At, Mathf.Max(1f, r.Radius - 10f * thick), 0, Mathf.Tau, 64, new Color(0.45f, 0.8f, 0.92f, 0.55f * a), 4f * thick, true);
		}
	}

	/// <summary>On water, rings spread from where it stands.</summary>
	void DrawWake()
	{
		if (!Strides || !Wet) return;
		float r = Def.Footprint;
		for (int i = 0; i < 2; i++)
		{
			float p = (_time * 0.55f + i * 0.5f) % 1f;
			DrawArc(_turn.Position, r * (0.9f + 0.8f * p), 0, Mathf.Tau, 40, new Color(1f, 1f, 1f, 0.55f * (1f - p)), 2.5f, true);
		}
	}
}
