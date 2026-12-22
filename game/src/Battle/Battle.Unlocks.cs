using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

namespace BubbleDefense;

/// <summary>A Tumblebug's mud ball, rolling up the track against the bubbles.</summary>
public sealed class Roller
{
	public Tower Owner = null!;
	public Vector2 Pos;
	public Lane Lane = null!;
	public float Dist, Left, Total, Travelled, Speed = 180f, Radius = 15f, Pops, Spin, TrailGap;
	public int Pierce, FullPierce, Grown;
	public float Slow, SlowTime, Mark, MarkTime, Shove, Trail, TrailTime, Compost;
	public bool Mound, Avalanche, Split;
	public readonly HashSet<Bubble> Hit = new();
}

/// <summary>A Ladybird's shell: out along a line, on to a few more bubbles, and back.</summary>
public sealed class Boomerang
{
	public Tower Owner = null!;
	public Vector2 Pos, Goal;
	/// <summary>0 flying out, 1 bouncing between bubbles, 2 coming home.</summary>
	public int Phase;
	public float Speed = 560f, Pops, Size, Mark, MarkTime, Spin;
	public int Left, Bounces, MarkSpread;
	public bool SolidMark;
	public Bubble? Chase;
	public readonly HashSet<Bubble> Hit = new();
}

/// <summary>A Garden Spider's web across the track. It holds what walks into it until it is full, then tears.</summary>
public sealed class Web
{
	public Tower Owner = null!;
	public Vector2 Pos;
	public float Half, Hold, Dew, Cocoon, Age, Fade;
	public int Left;
	public bool Torn;
	public readonly HashSet<Bubble> Caught = new();
}

/// <summary>The bugs earned with lifetime pops: what they throw and lay, and how the shop shows them.</summary>
public partial class Battle
{
	readonly List<Roller> _rollers = new();
	readonly List<Boomerang> _booms = new();
	readonly List<Web> _webs = new();

	/// <summary>Layers popped in every game before this one, plus this game's banked so far.</summary>
	long _lifetime;
	int _bankedPops;

	// ------------------------------------------------------------ lifetime pops and the shop

	bool Open(TowerDef def) => Save.Unlocked(def, _lifetime);

	/// <summary>The next bug still to earn, the nearest threshold above the player's count.</summary>
	TowerDef? NextLocked => GameData.Towers.Where(d => !Open(d)).OrderBy(d => d.UnlockPops).FirstOrDefault();

	/// <summary>Open bugs and the next one to earn are on sale; the tutorial shows only the first ten.</summary>
	bool ShopShows(TowerDef def) => def.UnlockPops <= 0 ? !(_tutorial && def.Id is "assassin" or "waterstrider") : !_tutorial && (Open(def) || def == NextLocked);

	static string Short(long n) => n >= 1_000_000 ? $"{n / 1_000_000f:0.#}M" : n >= 1000 ? $"{n / 1000f:0.#}k" : n.ToString();

	/// <summary>Writes this game's pops to the save, and tells the player if a bug just opened.</summary>
	void BankPops()
	{
		// In co-op the team's pops are shared out, and a replayed match must not bank them again.
		int total = _pops / _players;
		string key = $"team{_overruns}";
		if (_net != null) _bankedPops = Math.Max(_bankedPops, CoopStore.Banked(key));
		int more = total - _bankedPops;
		if (_noSave || more <= 0) return;
		_bankedPops = total;
		if (_net != null) CoopStore.SetBanked(key, total);
		long before = _lifetime;
		Save.AddPops(more);
		_lifetime = before + more;
		SaveBanked();
		foreach (var def in GameData.Towers.Where(d => d.UnlockPops > before && d.UnlockPops <= _lifetime))
		{
			Message($"New bug unlocked: {def.Name}! Find it in the shop.");
			_messageLeft = 6f;
		}
		LayoutHud();
	}

	/// <summary>The locked tile shows how far along its threshold the player is, and a dark picture of the bug.</summary>
	void UpdateLockedTile()
	{
		foreach (var (tile, def) in _tiles)
		{
			if (!tile.Visible) continue;
			bool open = Open(def);
			var cost = tile.GetChild<Label>(1);
			cost.Text = open ? CostOf(def).ToString() : $"{Short(_lifetime)}/{Short(def.UnlockPops)}";
			if (!open) cost.AddThemeFontSizeOverride("font_size", 16);
			tile.GetChild<TextureRect>(0).Modulate = open ? Colors.White : new Color(0.12f, 0.09f, 0.06f, 0.85f);
		}
	}

	// ------------------------------------------------------------ per frame

	void UpdateUnlocks(float dt)
	{
		UpdateRollers(dt);
		UpdateBooms(dt);
		UpdateWebs(dt);
		UpdatePits(dt);
		_by = null;
	}

	void ClearUnlocks()
	{
		_rollers.Clear();
		_booms.Clear();
		_webs.Clear();
		_pits.Clear();
	}

	static float BodyRadius(Bubble b) => b.IsBoss ? b.BossRadius : Bubble.DrawRadius(b.Layers);

	// ------------------------------------------------------------ tumblebug

	/// <summary>Bubbles an Avalanche grows from: past this it rolls on at the size it has.</summary>
	const int AvalancheGrowth = 30;

	public void AddRoller(Roller r)
	{
		r.Pos = r.Lane.At(r.Dist);
		r.Total = r.Left;
		r.FullPierce = r.Pierce;
		_rollers.Add(r);
	}

	void UpdateRollers(float dt)
	{
		for (int i = _rollers.Count - 1; i >= 0; i--)
		{
			var r = _rollers[i];
			float step = Mathf.Min(r.Speed * dt, r.Left);
			r.Dist = Mathf.Max(0f, r.Dist - step);
			r.Left -= step;
			r.Travelled += step;
			r.Spin += dt * 5f;
			r.Pos = r.Lane.At(r.Dist);
			_by = r.Owner;

			var struck = _bubbles.Where(b => !b.Dead && Hittable(b) && !r.Hit.Contains(b) && b.Pos.DistanceTo(r.Pos) < r.Radius + BodyRadius(b)).ToList();
			foreach (var b in struck)
			{
				if (r.Pierce <= 0) break;
				r.Hit.Add(b);
				// An Avalanche is not stopped by what it meets: it goes all the way to the start.
				if (!r.Avalanche) r.Pierce--;
				_payBonus = r.Compost;
				PopThen(b, r.Pops, new Color("8a6a48"), o =>
				{
					if (r.Slow > 0f) o.Slow(1f - r.Slow, r.SlowTime);
					if (r.Mark > 0f) o.Mark(r.Mark, r.MarkTime);
					if (r.Shove > 0f) o.Haul(r.Shove);
				});
				_payBonus = 0f;
				if (r.Avalanche && r.Grown < AvalancheGrowth) { r.Grown++; r.Radius *= 1.03f; r.Pops += 0.1f; }
				Air.Sparkles(b.Pos, 2, new Color("b08a58"));
			}

			r.TrailGap += step;
			if (r.Trail > 0f && r.TrailGap >= 36f)
			{
				r.TrailGap = 0f;
				AddPuddle(new Puddle { Pos = r.Pos, Radius = 30f, Left = r.TrailTime, Kind = PuddleKind.Mud, Slow = r.Trail, Owner = r.Owner });
			}

			// Stampede: halfway along the ball breaks into three, or sooner if a thick crowd is about to stop it.
			if (r.Split && (r.Travelled >= r.Total * 0.5f || r.Pierce <= r.FullPierce / 2))
			{
				r.Split = false;
				for (int k = -1; k <= 1; k += 2)
				{
					var piece = new Roller
					{
						Owner = r.Owner, Pos = r.Pos, Lane = r.Lane, Dist = Mathf.Clamp(r.Dist + k * 34f, 0f, r.Lane.Length), Left = r.Left, Total = r.Total, Travelled = r.Travelled,
						Speed = r.Speed, Radius = r.Radius * 0.85f, Pops = r.Pops, Pierce = r.Pierce, Slow = r.Slow, SlowTime = r.SlowTime, Mark = r.Mark, MarkTime = r.MarkTime,
						Shove = r.Shove, Trail = r.Trail, TrailTime = r.TrailTime, Compost = r.Compost, Mound = r.Mound, Avalanche = r.Avalanche,
					};
					piece.Hit.UnionWith(r.Hit);
					_rollers.Add(piece);
				}
				Air.Sparkles(r.Pos, 6, new Color("b08a58"));
			}

			if (r.Left > 0.01f && r.Pierce > 0 && r.Dist > 0f) continue;
			if (r.Mound)
				AddPuddle(new Puddle { Pos = r.Pos, Radius = 90f, Left = 12f, Kind = PuddleKind.Mud, Slow = 0.6f, Dps = 1f, Pierce = 12, Owner = r.Owner });
			Air.Sparkles(r.Pos, 5, new Color("b08a58"));
			_rollers.RemoveAt(i);
		}
	}

	// ------------------------------------------------------------ ladybird

	public void AddBoomerang(Boomerang b) => _booms.Add(b);

	void UpdateBooms(float dt)
	{
		for (int i = _booms.Count - 1; i >= 0; i--)
		{
			var s = _booms[i];
			if (s.Owner.Gone) { _booms.RemoveAt(i); continue; }
			s.Spin += dt * 16f;
			_by = s.Owner;

			if (s.Phase == 1)
			{
				// Bouncing: head for the nearest bubble it has not yet touched, and turn home when there are none.
				if (s.Chase == null || s.Chase.Dead || s.Hit.Contains(s.Chase))
					s.Chase = InRange(s.Pos, 240f).Where(b => !s.Hit.Contains(b)).OrderBy(b => b.Pos.DistanceSquaredTo(s.Pos)).FirstOrDefault();
				if (s.Chase == null) { s.Phase = 2; s.Hit.Clear(); }
				else s.Goal = s.Chase.Pos;
			}
			if (s.Phase == 2) s.Goal = s.Owner.Position;

			var to = s.Goal - s.Pos;
			float dist = to.Length(), step = Mathf.Min(s.Speed * dt, dist);
			var end = dist > 0.001f ? s.Pos + to / dist * step : s.Pos;

			if (s.Left > 0)
			{
				float reach = 11f * (1f + s.Size);
				var struck = _bubbles.Where(b => !b.Dead && Hittable(b) && !s.Hit.Contains(b)
					&& Geometry2D.GetClosestPointToSegment(b.Pos, s.Pos, end).DistanceTo(b.Pos) < BodyRadius(b) + reach)
					.OrderBy(b => b.Pos.DistanceSquaredTo(s.Pos)).ToList();
				foreach (var b in struck)
				{
					if (s.Left <= 0) break;
					s.Left--;
					s.Hit.Add(b);
					PopThen(b, s.Pops, new Color("e8402c"), o => { if (s.Mark > 0f) MarkBubble(s, o); });
					if (s.Phase == 1 && b == s.Chase)
					{
						s.Chase = null;
						if (--s.Bounces <= 0) { s.Phase = 2; s.Hit.Clear(); }
					}
				}
			}
			s.Pos = end;

			bool arrived = dist - step <= 0.5f;
			if (s.Left <= 0 && s.Phase != 2) { s.Phase = 2; s.Hit.Clear(); }
			else if (s.Phase == 0 && arrived) { s.Phase = s.Bounces > 0 ? 1 : 2; if (s.Phase == 2) s.Hit.Clear(); }
			else if (s.Phase == 2 && arrived) _booms.RemoveAt(i);
		}
	}

	void MarkBubble(Boomerang s, Bubble b)
	{
		b.Mark(s.Mark, s.MarkTime);
		if (s.SolidMark) b.HoldSolid(s.MarkTime);
		if (s.MarkSpread <= 0) return;
		foreach (var o in InRange(b.Pos, 90f).Where(o => o != b).OrderBy(o => o.Pos.DistanceSquaredTo(b.Pos)).Take(s.MarkSpread))
		{
			o.Mark(s.Mark, s.MarkTime);
			if (s.SolidMark) o.HoldSolid(s.MarkTime);
		}
	}

	// ------------------------------------------------------------ garden spider

	/// <summary>Spins a web on the track spot in reach nearest the spider, if it has a free one and bubbles are coming.</summary>
	public bool LayWeb(Tower owner)
	{
		if (_webs.Count(w => w.Owner == owner && !w.Torn) >= Mathf.RoundToInt(owner.Buff("webs"))) return false;
		float half = owner.Buff("webWidth") * (1f + owner.Buff("webWide")) / 2f;
		var best = default(Vector2);
		float bestFar = float.MaxValue;
		// Clear of the other webs if there is room. Once the track in reach is full, they overlap,
		// or a spider with more webs than fit would never lay the rest.
		foreach (float room in new[] { 1f, 0.4f })
		{
			foreach (var (lane, d, spot) in TrackHits(owner.Position, owner.Range * 0.92f))
			{
				if (_webs.Any(w => !w.Torn && w.Pos.DistanceTo(spot) < (w.Half + half) * room)) continue;
				// Only where something is still on its way.
				if (!_bubbles.Any(b => !b.Dead && b.Lane == lane && b.Dist < d - 10f)) continue;
				float far = spot.DistanceTo(owner.Position);
				if (far >= bestFar) continue;
				(best, bestFar) = (spot, far);
			}
			if (bestFar < float.MaxValue) break;
		}
		if (bestFar == float.MaxValue) return false;
		_webs.Add(new Web
		{
			Owner = owner, Pos = best, Half = half, Left = Mathf.RoundToInt(owner.Buff("catch")),
			Hold = owner.Buff("hold"), Dew = owner.Buff("dew"), Cocoon = owner.Buff("cocoon"),
		});
		Ground.Ring(best, half * 1.3f, Colors.White, 0.4f, 4f);
		return true;
	}

	void UpdateWebs(float dt)
	{
		for (int i = _webs.Count - 1; i >= 0; i--)
		{
			var w = _webs[i];
			w.Age += dt;
			if (w.Torn)
			{
				if ((w.Fade -= dt) <= 0f) _webs.RemoveAt(i);
				continue;
			}
			if (w.Age > 40f || w.Owner.Gone) { w.Torn = true; w.Fade = 0.4f; continue; }
			foreach (var b in _bubbles)
			{
				if (b.Dead || b.IsBoss || w.Caught.Contains(b) || b.Pos.DistanceTo(w.Pos) > w.Half) continue;
				bool warden = b.Kind == BubbleKind.Warden;
				// A Warden is heavy: it tears three strands and is held for half the time.
				float hold = w.Hold * (warden ? 0.5f : 1f);
				if (w.Cocoon > 0f && !b.Cocooned) { b.Cocooned = true; hold = w.Cocoon * (warden ? 0.5f : 1f); }
				w.Caught.Add(b);
				w.Left -= warden ? 3 : 1;
				b.Freeze(hold, once: true);
				b.WebHeld = hold;
				b.Glow(hold);
				if (w.Dew > 0f) b.Mark(w.Dew, hold + 0.3f);
				Air.Sparkles(b.Pos, 2, Colors.White);
				if (w.Left <= 0) { w.Torn = true; w.Fade = 0.4f; Ground.Ring(w.Pos, w.Half * 1.2f, Colors.White, 0.35f, 3f); break; }
			}
		}
	}

	/// <summary>A bite: held bubbles in reach, the furthest along first, or all of them.</summary>
	public List<Bubble> HeldIn(Vector2 at, float range) => InRange(at, range).Where(b => b.WebHeld > 0f).OrderByDescending(b => b.Ahead).ToList();

	// ------------------------------------------------------------ drawing

	void DrawUnlocks(CanvasItem c)
	{
		var ink = new Color("3a2410");
		foreach (var r in _rollers)
		{
			c.DrawCircle(r.Pos + new Vector2(3f, 5f), r.Radius, new Color(0, 0, 0, 0.25f));
			c.DrawCircle(r.Pos, r.Radius + 2.5f, ink);
			c.DrawCircle(r.Pos, r.Radius, new Color("8a6a48"));
			c.DrawCircle(r.Pos + new Vector2(-r.Radius * 0.25f, -r.Radius * 0.3f), r.Radius * 0.55f, new Color("a8845a"));
			for (int k = 0; k < 3; k++)
			{
				var p = r.Pos + Vector2.FromAngle(r.Spin + k * 2.1f) * r.Radius * 0.55f;
				c.DrawCircle(p, r.Radius * 0.13f, new Color("5a4228"));
			}
			c.DrawCircle(r.Pos + new Vector2(-r.Radius * 0.35f, -r.Radius * 0.4f), r.Radius * 0.14f, new Color(1, 1, 1, 0.55f));
		}
		foreach (var s in _booms)
		{
			float R = 13f * (1f + s.Size);
			c.DrawCircle(s.Pos + new Vector2(3f, 5f), R, new Color(0, 0, 0, 0.22f));
			c.DrawCircle(s.Pos, R + 2.5f, ink);
			c.DrawCircle(s.Pos, R, new Color("e0301e"));
			var axis = Vector2.FromAngle(s.Spin);
			c.DrawLine(s.Pos - axis * R, s.Pos + axis * R, ink, 2.5f, true);
			for (int k = 0; k < 3; k++)
				c.DrawCircle(s.Pos + Vector2.FromAngle(s.Spin + 1.2f + k * 2.1f) * R * 0.5f, R * 0.17f, ink);
			c.DrawCircle(s.Pos + new Vector2(-R * 0.35f, -R * 0.4f), R * 0.16f, new Color(1, 1, 1, 0.6f));
		}
	}

	/// <summary>Webs lie on the ground under the bubbles.</summary>
	void DrawWebs(CanvasItem c)
	{
		foreach (var w in _webs)
		{
			float fade = w.Torn ? Mathf.Clamp(w.Fade / 0.4f, 0f, 1f) : 1f;
			float R = Mathf.Max(w.Half, 34f) * (w.Torn ? 1f + (1f - fade) * 0.3f : 1f);
			var silk = new Color(1f, 1f, 1f, 0.8f * fade);
			for (int k = 0; k < 8; k++)
			{
				var dir = Vector2.FromAngle(k * Mathf.Tau / 8f + 0.2f);
				c.DrawLine(w.Pos, w.Pos + dir * R, silk, 2.2f, true);
			}
			foreach (float ring in new[] { 0.34f, 0.64f, 0.95f })
				c.DrawArc(w.Pos, R * ring, 0, Mathf.Tau, 28, silk, 1.8f, true);
			c.DrawCircle(w.Pos, 3f, silk);
			foreach (float a in new[] { 0.4f, 2.4f, 4.3f })
				c.DrawCircle(w.Pos + Vector2.FromAngle(a) * R * 0.64f, 2.6f, new Color(0.75f, 0.95f, 1f, 0.9f * fade));
		}
	}
}
