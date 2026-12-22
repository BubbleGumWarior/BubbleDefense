using Godot;
using System.Collections.Generic;
using System.Linq;

namespace BubbleDefense;

/// <summary>
/// What the special bubbles do. A Gloop sticks to every bug it passes and slows its attacks until that
/// Gloop is popped or gets away. A Skimmer hops forward along the track now and then. A Mender gives
/// layers back to the bubbles around it. When each joins the waves is in data/waves.json.
/// </summary>
public partial class Battle
{
	/// <summary>How near a bug a Gloop must pass to stick to it, past the bug's own footprint.</summary>
	const float GloopReach = 95f;
	/// <summary>A glooped bug attacks at this share of its speed, however many Gloops are on it.</summary>
	public const float GloopSlow = 0.7f;
	public const float HopEvery = 2.2f, HopLength = 90f;
	const float MendEvery = 1f, MendReach = 75f, MendShare = 0.03f;

	/// <summary>The special kinds already pointed out to the player this run.</summary>
	readonly HashSet<BubbleKind> _met = new();
	/// <summary>The strongest Moon Dust in the yard: what a glowing bubble takes on top.</summary>
	float _moonDust;

	/// <summary>Says what a special bubble does, the first time one walks in.</summary>
	void Introduce(Bubble b)
	{
		string? say = b.Kind switch
		{
			BubbleKind.Gloop => "Gloop! It slows the bugs it passes until you pop it.",
			BubbleKind.Skimmer => "Skimmer! It hops forward along the track.",
			BubbleKind.Mender => "Mender! It regrows the bubbles around it. Pop it first.",
			_ => null,
		};
		if (say == null || !_met.Add(b.Kind)) return;
		Message(say);
		_messageLeft = 4f;
	}

	/// <summary>Sticks passing Gloops to the bugs and slows those they are on. Runs after the buffs, which start fresh each frame.</summary>
	void UpdateGloop()
	{
		var gloops = _bubbles.Where(b => !b.Dead && b.Kind == BubbleKind.Gloop).ToList();
		foreach (var t in _towers)
		{
			// Captain Stag's Thick Shell shrugs it off (Momentum gives that up), Armour Piercer ignores it,
			// and a Cricket has no attack to slow.
			if (t.Def.Id == "stag" && t.Buff("momentum") <= 0f || t.Def.Id is "cricket" or "farmant" || t.Buff("antiGloop") > 0f || Scrubbed(t)) { t.Gloops.Clear(); continue; }
			t.Gloops.RemoveAll(g => g.Dead);
			if (t.Selling) continue;
			foreach (var g in gloops)
				if (g.Pos.DistanceTo(t.Position) <= t.Def.Footprint + GloopReach && !t.Gloops.Contains(g))
				{
					t.Gloops.Add(g);
					Air.Sparkles(t.Position, 5, new Color("8fd24a"));
				}
			if (t.Gloops.Count == 0) continue;
			t.RateBuff *= GloopSlow;
			// A beam has no attacks to slow, so it strips less instead.
			if (t.Def.Id == "firefly") t.DamageBuff *= GloopSlow;
		}
	}

	/// <summary>A green blob on every glooped bug, wobbling.</summary>
	void DrawGlooped(CanvasItem c)
	{
		foreach (var t in _towers)
		{
			if (t.Gloops.Count == 0 || t.Selling) continue;
			float r = t.Def.Footprint * 0.36f, wobble = Mathf.Sin(Time * 5f + t.Id) * 1.5f;
			var at = t.Position + new Vector2(-t.Def.Footprint * 0.55f, t.Def.Footprint * 0.35f);
			c.DrawCircle(at, r + 2.5f, new Color("3a5a10", 0.9f));
			c.DrawCircle(at, r, new Color("8fd24a", 0.92f));
			c.DrawCircle(at + new Vector2(r * 0.9f, r * 0.5f + wobble), r * 0.5f, new Color("8fd24a", 0.92f));
			c.DrawCircle(at + new Vector2(-r * 0.3f, -r * 0.35f), r * 0.25f, new Color(1, 1, 1, 0.7f));
		}
	}

	/// <summary>A Skimmer's hop and a Mender's mend. <paramref name="status"/> is 0 while the bubble is held still.</summary>
	void UpdateSpecial(Bubble b, float dt, float status)
	{
		switch (b.Kind)
		{
			case BubbleKind.Skimmer:
				if (status <= 0f) return;
				// Skimmer Stopper: no hopping inside that Dragonfly's reach, and the run-up starts over.
				if (_towers.Any(t => t.Buff("antiBlink") > 0f && !t.IsGhost && !t.Selling && t.StunLeft <= 0f && t.Position.DistanceTo(b.Pos) <= t.Range))
				{
					b.SpecialClock = 0f;
					return;
				}
				if ((b.SpecialClock += dt) < HopEvery) return;
				b.SpecialClock = 0f;
				var from = b.Pos;
				b.Dist += HopLength;
				b.Pos = b.Lane.At(b.Dist);
				var to = b.Pos;
				Air.Add(0.25f, (c, p) => c.DrawLine(from, to, new Color(0.8f, 0.95f, 1f, 0.8f * (1f - p)), 10f * (1f - p) + 2f, true));
				break;
			case BubbleKind.Mender:
				if ((b.SpecialClock += dt) < MendEvery) return;
				b.SpecialClock = 0f;
				if (b.NoRegrowTime > 0f) return;
				bool mended = false;
				foreach (var o in _bubbles)
				{
					if (o == b || o.Kind == BubbleKind.Mender || o.Pos.DistanceTo(b.Pos) > MendReach) continue;
					if (o.Regrow(1 + Mathf.FloorToInt(o.StartLayers * MendShare)) == 0) continue;
					mended = true;
					Air.Sparkles(o.Pos, 3, new Color("7dff8a"));
				}
				if (mended) Air.Ring(b.Pos, MendReach, new Color(0.49f, 1f, 0.54f, 0.7f), 0.4f, 5f);
				break;
		}
	}
}
