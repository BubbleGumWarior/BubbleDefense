using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

namespace BubbleDefense;

/// <summary>An Antlion's pit on the track. It snaps shut once on whatever walks in, then sits empty until it has refilled.</summary>
public sealed class Pit
{
	public Tower Owner = null!;
	public Vector2 Pos;
	public float Radius, Reload, ReloadMax, Age, Fade;
	public bool Ready = true, Torn;
}

/// <summary>What the bugs past 1,200,000 pops need from the battle: pits, the farm's pay and a few shared helpers.</summary>
public partial class Battle
{
	readonly List<Pit> _pits = new();

	// ------------------------------------------------------------ antlion

	public int PitsOf(Tower owner) => _pits.Count(p => p.Owner == owner && !p.Torn);

	/// <summary>Digs a pit on the track spot in reach nearest the Antlion, if it has a free one and bubbles are coming.</summary>
	public bool LayPit(Tower owner)
	{
		if (PitsOf(owner) >= Mathf.RoundToInt(owner.Buff("pits"))) return false;
		float radius = owner.Buff("pitSize") * (1f + owner.Buff("pitWide"));
		var best = default(Vector2);
		float bestFar = float.MaxValue;
		// Clear of the other pits if there is room; once the track in reach is full they may crowd a little.
		foreach (float room in new[] { 1.1f, 0.5f })
		{
			foreach (var (lane, d, spot) in TrackHits(owner.Position, owner.Range * 0.92f))
			{
				if (_pits.Any(p => !p.Torn && p.Pos.DistanceTo(spot) < (p.Radius + radius) * room)) continue;
				// Only where something is still on its way.
				if (!_bubbles.Any(b => !b.Dead && b.Lane == lane && b.Dist < d - 10f)) continue;
				float far = spot.DistanceTo(owner.Position);
				if (far >= bestFar) continue;
				(best, bestFar) = (spot, far);
			}
			if (bestFar < float.MaxValue) break;
		}
		if (bestFar == float.MaxValue) return false;
		_pits.Add(new Pit { Owner = owner, Pos = best, Radius = radius });
		Ground.Ring(best, radius * 1.3f, new Color("d8b878"), 0.4f, 5f);
		Ground.Dust(best, radius);
		return true;
	}

	void UpdatePits(float dt)
	{
		for (int i = _pits.Count - 1; i >= 0; i--)
		{
			var p = _pits[i];
			p.Age += dt;
			if (p.Torn)
			{
				if ((p.Fade -= dt) <= 0f) _pits.RemoveAt(i);
				continue;
			}
			if (p.Owner.Gone || p.Owner.Selling) { p.Torn = true; p.Fade = 0.4f; continue; }
			if (!p.Ready)
			{
				if ((p.Reload -= dt * p.Owner.AttackRate) > 0f) continue;
				p.Ready = true;
				Ground.Ring(p.Pos, p.Radius * 1.2f, new Color("d8b878"), 0.3f, 4f);
				continue;
			}
			_by = p.Owner;
			if (!_bubbles.Any(b => !b.Dead && Hittable(b) && b.Pos.DistanceTo(p.Pos) <= p.Radius + 4f)) continue;
			p.Owner.PitSnap(this, p.Pos, p.Radius);
			p.Ready = false;
			p.Reload = p.ReloadMax = Mathf.Max(1.5f, p.Owner.Buff("reload"));
		}
	}

	void DrawPits(CanvasItem c)
	{
		var rim = new Color("5a4020");
		foreach (var p in _pits)
		{
			float fade = p.Torn ? Mathf.Clamp(p.Fade / 0.4f, 0f, 1f) : 1f;
			var ring = MapData.Ring(p.Pos, new Vector2(p.Radius, p.Radius * 0.8f), 28);
			c.DrawColoredPolygon(ring, new Color(p.Ready ? "a8844c" : "cdb078", 0.95f * fade));
			c.DrawPolyline(ring.Append(ring[0]).ToArray(), new Color(rim, fade), 3.5f, true);
			if (p.Ready)
			{
				foreach (float k in new[] { 0.72f, 0.46f, 0.22f })
				{
					var inner = MapData.Ring(p.Pos, new Vector2(p.Radius * k, p.Radius * k * 0.8f), 24);
					c.DrawPolyline(inner.Append(inner[0]).ToArray(), new Color("6a4c26", 0.9f * fade), 2.6f, true);
				}
				c.DrawCircle(p.Pos, p.Radius * 0.13f, new Color("2a1a0a", fade));
			}
			else
			{
				float done = p.ReloadMax > 0f ? 1f - Mathf.Clamp(p.Reload / p.ReloadMax, 0f, 1f) : 1f;
				c.DrawArc(p.Pos, p.Radius * 0.5f, -Mathf.Pi / 2f, -Mathf.Pi / 2f + Mathf.Tau * done, 24, new Color(rim, 0.7f * fade), 4f, true);
				foreach (float a in new[] { 0.5f, 2.6f, 4.4f })
					c.DrawCircle(p.Pos + Vector2.FromAngle(a) * p.Radius * 0.55f, 3f, new Color("e8d09a", fade));
			}
		}
	}

	// ------------------------------------------------------------ ant nest

	/// <summary>A pop an ant makes: it may pay more coins, and a Warden's plates may count for less.</summary>
	public void PopPaying(Bubble b, float layers, Color color, float bonus, float soak)
	{
		_payBonus = bonus;
		Pop(b, layers, color, soak: soak);
		_payBonus = 0f;
	}

	// ------------------------------------------------------------ farming ant

	/// <summary>The Farming Ants pay when a round is cleared: coins for the team, and interest on each player's own savings.</summary>
	void PayFarms()
	{
		var ants = _towers.Where(t => t.Def.Id == "farmant" && !t.IsGhost && !t.Selling).ToList();
		if (ants.Count == 0) return;
		// With several, the strongest counts in full and the others add a quarter.
		int farm = Mathf.RoundToInt(Strongest(ants.Select(a => a.Buff("farm"))));
		if (farm > 0) Earn(farm);
		int mine = farm;
		foreach (var seat in _seats)
		{
			if (seat is not { Left: false }) continue;
			var own = ants.Where(a => a.SeatNo == seat.Index).ToList();
			if (own.Count == 0) continue;
			float rate = own.Max(a => a.Buff("interest"));
			int cap = Mathf.RoundToInt(own.Max(a => a.Buff("interestCap")));
			int gain = Mathf.Min(cap, Mathf.FloorToInt(seat.Coins * rate));
			if (gain <= 0) continue;
			seat.Coins += gain;
			if (seat == Me) mine += gain;
		}
		foreach (var a in ants) Air.Coins(a.Position);
		if (mine > 0) Message($"Farming Ants: {mine} coins");
	}

	/// <summary>Honeydew: bugs near a Farming Ant earn more coins from each pop.</summary>
	void ApplyHoneydew()
	{
		var farmers = _towers.Where(t => t.Def.Id == "farmant" && !t.IsGhost && !t.Selling && t.Buff("honey") > 0f).ToList();
		if (farmers.Count == 0) return;
		foreach (var t in _towers)
			if (t.Def.Id != "farmant") t.Tip += Strongest(farmers.Where(f => t.Position.DistanceTo(f.Position) <= f.Range).Select(f => f.Buff("honey")));
	}

	/// <summary>Whether a Stink Bug with Solvent Fumes has this bug in reach: Gloop does not stick to it.</summary>
	bool Scrubbed(Tower t) => _towers.Any(s => !s.IsGhost && !s.Selling && s.Buff("solvent") > 0f && s.Position.DistanceTo(t.Position) <= s.Range);
}
