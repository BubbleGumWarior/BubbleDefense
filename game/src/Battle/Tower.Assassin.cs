using Godot;
using System.Linq;

namespace BubbleDefense;

/// <summary>
/// The Assassin Bug. The tower stays where it was placed (its perch), which is what auras and the shop's
/// spacing go by; its body leaves the perch, hunts the strongest bubble and clings to it, stabbing.
/// </summary>
public partial class Tower
{
	/// <summary>Where the hunter's body is, on the map.</summary>
	Vector2 _body;
	bool _left;
	Bubble? _prey;
	/// <summary>The next stab is the first on this prey.</summary>
	bool _fresh;
	/// <summary>Wounds the last prey had, for Blood Trail.</summary>
	int _trail;

	public bool Hunts => Def.Id == "assassin";
	/// <summary>What it is after, and whether it has reached it.</summary>
	public Bubble? Prey => _prey;
	public bool OnPrey { get; private set; }
	public Vector2 Body => _left ? _body : Position;

	static float Strength(Bubble b) => b.IsBoss ? b.Layers : b.LayersInside;

	void Hunt(float dt, Battle battle)
	{
		if (!_left) (_body, _left) = (Position, true);
		// It keeps hold of a Mirage that turns hazy, and waits for it. One that goes dark is lost.
		if (_prey != null && (!battle.InYard(_prey) || !(_prey.Lit || NightSight))) Lose();

		// Not before a bubble has walked into the garden: it would wait off the edge of the screen.
		var best = battle.Aim(this, Position, WholeMap).Where(Inside)
			.OrderByDescending(b => b.IsBoss).ThenByDescending(Strength).ThenByDescending(b => b.Ahead).FirstOrDefault();
		// It stays on its prey until it is popped, unless a boss or something twice as strong walks in.
		if (best != null && best != _prey && (_prey == null || best.IsBoss && !_prey.IsBoss || Strength(best) >= 2f * Strength(_prey)))
		{
			_prey = best;
			_fresh = true;
		}

		float speed = S("speed") * (1f + S("speedMul"));
		var goal = _prey?.Pos ?? Position;
		float close = _prey == null ? 0f : (_prey.IsBoss ? _prey.BossRadius : Bubble.DrawRadius(_prey.Layers)) + 24f;
		var to = goal - _body;
		float gap = to.Length();
		if (gap > close) _body += to / gap * Mathf.Min(speed * dt, gap - close);
		OnPrey = _prey != null && _body.DistanceTo(_prey.Pos) <= close + 6f;

		if (_prey != null || gap > 4f) Facing = Mathf.LerpAngle(Facing, DMath.Angle(to) + Mathf.Pi / 2f, Mathf.Min(1f, dt * 14f));
		else Facing += DMath.Sin(_time * 0.8f) * dt * 0.25f;
		_turn.Position = _body - Position;

		_cd -= dt * Rate;
		if (_cd > 0f || !OnPrey || !battle.CanHit(_prey!)) { _cd = Mathf.Max(_cd, 0f); return; }
		_cd = Mathf.Max(_cd + Def.Cooldown, 0f);
		Swings++;
		Stab(battle, _prey!);
		if (EchoBuff && ++_attacks % 5 == 0 && _prey is { Dead: false }) Stab(battle, _prey);
	}

	static bool Inside(Bubble b) => b.Pos.X > 40f && b.Pos.X < MapData.Width - 40f && b.Pos.Y > 30f && b.Pos.Y < MapData.Height - 30f;

	void Lose()
	{
		_prey = null;
		OnPrey = false;
	}

	void Stab(Battle battle, Bubble target)
	{
		_arms = 1f; _squash = 0.6f; _recoil = -9f; _burst = 1f;
		int stacks = 1;
		if (_fresh) stacks = Mathf.Max(stacks + N("pounce"), Has("carry") ? _trail : 0);
		_fresh = false;

		var at = target.Pos;
		var turn = Facing;
		var red = new Color("e0242c");
		battle.Air.Add(0.2f, (c, p) =>
		{
			var across = DMath.FromAngle(turn) * (22f + 10f * p);
			var down = across.Orthogonal() * 0.5f;
			c.DrawLine(at - across - down, at + across + down, new Color(1f, 1f, 1f, 1f - p), 7f * (1f - p) + 1f, true);
			c.DrawLine(at - across + down, at + across - down, new Color(red, 1f - p), 5f * (1f - p) + 1f, true);
		});

		float layers = Pops * (target.IsBoss ? 1f + S("bossMul") : 1f);
		float seconds = Has("forever") ? float.PositiveInfinity : S("bleedTime");
		battle.PopThen(target, layers, red, b =>
		{
			b.Wound(stacks, N("stacks"), S("bleed"), seconds, this);
			_trail = b.Wounds;
			if (Has("mark")) b.Mark(S("mark"), 2.5f);
		}, soak: 1f - S("armourPierce"));
		if (Has("execute") && !target.Dead && !target.IsBoss && target.LayersInside <= N("execute")) battle.Destroy(target);
	}

	/// <summary>The leaf it waits on, left behind while it is out hunting.</summary>
	void DrawPerch()
	{
		if (!Hunts || _turn.Position.LengthSquared() < 400f) return;
		float r = Def.Footprint;
		var leaf = new[] { new Vector2(0, -r), new Vector2(r * 0.7f, -r * 0.3f), new Vector2(r * 0.55f, r * 0.5f), new Vector2(0, r), new Vector2(-r * 0.55f, r * 0.5f), new Vector2(-r * 0.7f, -r * 0.3f) };
		DrawColoredPolygon(leaf, new Color("5f9a34"));
		DrawPolyline(leaf.Append(leaf[0]).ToArray(), new Color("2c5214"), 3f, true);
		DrawLine(new Vector2(0, -r * 0.8f), new Vector2(0, r * 1.25f), new Color("2c5214"), 3f, true);
	}
}
