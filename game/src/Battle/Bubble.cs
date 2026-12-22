using Godot;
using System.Collections.Generic;

namespace BubbleDefense;

/// <summary>New kinds go on the end: the order is part of the lane sharing and the co-op fingerprint.</summary>
public enum BubbleKind { Drifter, Froth, Warden, Gloop, Skimmer, Mender }

/// <summary>
/// A bubble made of up to 400 layers. Bugs have no damage against health, only a number of layers
/// each hit strips. The fill colour and rim say which layer is showing: colours repeat every five
/// layers, and the rim (thin white, dark, silver, gold) says which group of five. Every twenty layers
/// the pattern starts over with one more ring inside the bubble, so the late rounds add new layers
/// instead of making the old ones tougher.
/// Warden is an armoured warrior: a helmeted bubble whose every layer takes several hits to strip.
/// Froth wears three dots and splits into three Drifters. Mirage is a trait, not a kind: it is
/// ghost shaped and stays through every layer, including onto the Drifters a Froth leaves behind.
/// Gloop (a drooping drop) slows the bugs it passes, Skimmer (stretched along the track) hops forward,
/// and Mender (a plus sign) regrows layers on the bubbles around it. What they do is in Battle.Specials.cs.
/// </summary>
public sealed partial class Bubble
{
	/// <summary>Hit radius. The drawn size grows a little with the layer count.</summary>
	public const float Radius = 14f;
	const float HaulLimit = 500f;
	public const int MaxLayers = 400, LayersPerTier = 20, FrothChildren = 3, LayersPerBand = 5;
	const float SolidTime = 2.2f, HazyTime = 1.6f, ChildGap = 20f, SpeedPerLayer = 0.05f, SpeedPerLateLayer = 0.01f, TopSpeed = 3f;
	/// <summary>Placeholder: a Warden's layer takes this many layers' worth of hits to strip, and it marches slower.</summary>
	public const float WardenToughness = 5f, WardenSpeed = 0.8f;

	static readonly Color Ink = new("3a2410");
	static readonly Color[] LayerColors = { new("4fb8f0"), new("62c94a"), new("f5c425"), new("f57a35"), new("9d6be8") };

	public BubbleKind Kind;
	public int Layers = 1;
	public bool Mirage;
	public bool Hazy { get; private set; }
	/// <summary>Set on a boss: its data, the layers it started with and the phase it is in (-1 before the first).</summary>
	public BossDef? Boss;
	public int BossMax, Phase = -1;
	/// <summary>Drawn size of a boss, and the speed and armour its phase gives it.</summary>
	public float BossRadius, PhaseSpeed = 1f, ArmorMul = 1f;
	/// <summary>Seconds until a boss next sends out bubbles or jams bugs.</summary>
	public float SpawnClock, StunClock;
	/// <summary>Walks faster or slower than its layers say: a Rush, or a boss's Mender keeping pace with its Wardens.</summary>
	public float Haste = 1f;
	public bool IsBoss => Boss != null;
	public float Dist;
	/// <summary>The track it is walking, set as it enters the yard. Dist is measured along it.</summary>
	public Lane Lane = null!;
	/// <summary>Higher is nearer its exit, which compares bubbles on lanes of different lengths.</summary>
	public float Ahead => Dist - (Lane?.Length ?? 0f);
	/// <summary>A twin of a bubble that has not walked in yet, for maps that send it down every lane.</summary>
	public Bubble Copy() => (Bubble)MemberwiseClone();
	public Vector2 Pos;
	public bool Dead;
	/// <summary>False at night outside every light: only bugs that see in the dark can aim at it.</summary>
	public bool Lit = true;
	/// <summary>Seconds it still gives off its own light, and so can be seen in the dark.</summary>
	public float GlowTime { get; private set; }
	public float Flash, LastBlade;
	/// <summary>Seconds a Skimmer has walked toward its next hop, or a Mender toward its next mend.</summary>
	public float SpecialClock;
	/// <summary>Seconds a Dissolve foam still stops it being mended, or mending.</summary>
	public float NoRegrowTime;
	/// <summary>The share more it takes for glowing, set each frame while an Atlas Moth with Moon Dust stands.</summary>
	public float GlowMark;
	/// <summary>The layers it had when first hurt, and how many a Mender has given back. 0 is never hurt.</summary>
	int _startLayers, _mended;
	/// <summary>How fast it moved last frame, for leading shots.</summary>
	public float Velocity;
	/// <summary>Distance it can still be hauled backward by wind, pulls and knocks, so nothing is held forever.</summary>
	float _haul = HaulLimit;
	/// <summary>One-time effects it has already had.</summary>
	public bool Glued, Trapped, SentBack, Held, Spread, Dazzled, Cocooned, Bitten;
	public float BurnDps { get; private set; }
	public float BurnSpread { get; private set; }
	public float BurnTime { get; private set; }
	/// <summary>Who lit the burn, for hero pop credit.</summary>
	public Tower? BurnBy { get; private set; }
	/// <summary>The Vex whose poison is in it. Poison never wears off.</summary>
	public Tower? VenomBy;
	public bool Poisoned => VenomBy != null;
	/// <summary>Layers a second the poison strips, at the level its Vex is now.</summary>
	public float VenomRate => (VenomBy as Hero)?.PoisonRate ?? 0f;
	/// <summary>Seconds it is still under a hero's debuff: its pops count for the hero.</summary>
	public float HeroTime;
	/// <summary>A bit for each seat whose hero is behind <see cref="HeroTime"/>.</summary>
	public int HeroMask;
	/// <summary>A hero has debuffed it: what it loses for this long counts as theirs.</summary>
	public void Mark(float time, int seat)
	{
		if (HeroTime <= 0f) HeroMask = 0;
		(HeroTime, HeroMask) = (time, HeroMask | 1 << seat);
	}
	float _freeze, _freezeGuard, _wetTime, _wet, _markTime, _mark, _crackTime, _crackSoak = 1f, _crackBonus, _solidTime;
	/// <summary>Seconds a web still holds it. A held bubble can be bitten, and a held Mirage stays solid.</summary>
	public float WebHeld;
	float _slowMul = 1f, _slowTime, _phase, _age;
	/// <summary>Part of a layer not yet popped (beams and foam strip a fraction each frame).</summary>
	float _chip;

	/// <summary>Every layer still to pop, counting what a Froth holds. A leak costs this many lives.</summary>
	public int LayersInside => Kind == BubbleKind.Froth ? 1 + FrothChildren * (Layers - 1) : Layers;

	/// <summary>Which group of five layers this is, 0 to 3.</summary>
	static int BandOf(int layers) => (Mathf.Clamp(layers, 1, MaxLayers) - 1) / LayersPerBand;
	/// <summary>Place inside the group of five, 0 to 4.</summary>
	static int StepOf(int layers) => (Mathf.Clamp(layers, 1, MaxLayers) - 1) % LayersPerBand;
	/// <summary>Higher levels travel faster, so a bubble slows down as its layers come off.</summary>
	public float SpeedMul => Boss != null ? Boss.Speed * PhaseSpeed
		: Mathf.Min(1f + SpeedPerLayer * (Mathf.Min(Layers, LayersPerTier) - 1) + SpeedPerLateLayer * Mathf.Max(0, Layers - LayersPerTier), TopSpeed) * (Kind == BubbleKind.Warden ? WardenSpeed : 1f) * Haste;
	/// <summary>How many layers' worth of hits one layer soaks up before it comes off.</summary>
	public float Armour => (Kind == BubbleKind.Warden ? WardenToughness : 1f) * ArmorMul;
	/// <summary>A cracked bubble's armour counts for less: see <see cref="Crack"/>.</summary>
	public float Toughness => 1f + (Armour - 1f) * (_crackTime > 0f ? _crackSoak : 1f);
	public bool Armoured => Armour > 1.01f;
	public bool Cracked => _crackTime > 0f;
	/// <summary>Hits of one layer's worth still needed to strip the layer showing.</summary>
	int PlatesLeft => Mathf.Clamp(Mathf.CeilToInt((1f - _chip) * Toughness - 0.001f), 1, (int)Toughness);

	public static Color ColorOf(int layers) => LayerColors[StepOf(layers)];
	/// <summary>Which run of twenty layers this is: each adds a ring inside the bubble.</summary>
	static int TierOf(int layers) => (Mathf.Clamp(layers, 1, MaxLayers) - 1) / LayersPerTier;
	/// <summary>Grows with the layers, but slowly once past the first twenty, so a crowd of high bubbles still fits the track.</summary>
	public static float DrawRadius(int layers)
	{
		int band = BandOf(layers);
		return 11.5f + Mathf.Min(band, 3) * 1.75f + Mathf.Max(0, band - 3) * 0.45f + StepOf(layers) * 0.5f;
	}

	/// <summary>
	/// Strips layers and returns how many came off. A Froth that splits is marked dead and adds its
	/// Drifters to <paramref name="born"/>; what is left of the hit strips each of them too.
	/// A hazy Mirage loses nothing.
	/// </summary>
	public int Pop(float layers, ICollection<Bubble> born, bool throughHaze = false, float soak = 1f)
	{
		if (Dead || (Hazy && !throughHaze) || layers <= 0f) return 0;
		if (_startLayers == 0) _startLayers = Layers;
		// Armour soaks the hit: a Warden needs several layers' worth of damage for each layer.
		// soak 0 ignores armour altogether, 1 takes it in full.
		_chip += layers / (1f + (Toughness - 1f) * soak);
		int popped = 0;
		while (!Dead && _chip >= 0.999f)
		{
			_chip -= 1f;
			Layers--;
			popped++;
			if (Layers <= 0) Dead = true;
			else if (Kind == BubbleKind.Froth) popped += Split(born, throughHaze);
		}
		if (popped > 0) Flash = 1f;
		return popped;
	}

	/// <summary>Returns the layers the rest of the hit stripped from the Drifters.</summary>
	int Split(ICollection<Bubble> born, bool throughHaze)
	{
		Dead = true;
		int popped = 0;
		for (int i = 0; i < FrothChildren; i++)
		{
			// A child keeps every status its Froth had.
			var child = (Bubble)MemberwiseClone();
			child.Kind = BubbleKind.Drifter;
			child.Dead = false;
			child.Dist = Mathf.Max(0f, Dist + (FrothChildren / 2 - i) * ChildGap);
			child.Flash = 1f;
			child._chip = 0f;
			(child._startLayers, child._mended) = (child.Layers, 0);
			child._age = _age + i * 0.4f;
			popped += child.Pop(_chip, born, throughHaze);
			if (!child.Dead) born.Add(child);
		}
		_chip = 0f;
		return popped;
	}

	/// <summary>Seconds it is still stopped, for the dev checks.</summary>
	public float FreezeLeft => Mathf.Max(0f, _freeze);
	/// <summary>Seconds the slow on it has left.</summary>
	public float SlowLeft => Mathf.Max(0f, _slowTime);
	/// <summary>The share of its speed it keeps while slowed, for the dev checks. 1 when it is not slowed.</summary>
	public float SlowFactor => _slowTime > 0f ? _slowMul : 1f;

	public void Slow(float mul, float seconds)
	{
		_slowMul = _slowTime > 0f ? Mathf.Min(_slowMul, mul) : mul;
		_slowTime = Mathf.Max(_slowTime, seconds);
	}

	/// <summary>
	/// Stops it dead for a while. A stun that can be repeated cannot take hold again until the bubble has
	/// had as long to move as it was stopped. <paramref name="once"/> is for effects a bubble only gets one time.
	/// </summary>
	public void Freeze(float seconds, bool once = false)
	{
		if (!once && _freezeGuard > 0f) return;
		// A boss shrugs most of a stun off.
		if (IsBoss) seconds *= 0.25f;
		_freeze = Mathf.Max(_freeze, seconds);
		_freezeGuard = Mathf.Max(_freezeGuard, seconds * 2f);
	}

	/// <summary>Moves it back along the track, never past <paramref name="floor"/>.</summary>
	public void Haul(float distance, float floor = 0f)
	{
		// Wind and knocks barely move a boss.
		if (IsBoss) distance *= 0.25f;
		float step = Mathf.Min(Mathf.Min(distance, _haul), Dist - floor);
		if (step <= 0f) return;
		Dist -= step;
		_haul -= step;
	}

	/// <summary>Wet bubbles lose a share more from every hit.</summary>
	public void Soak(float bonus, float seconds)
	{
		_wet = _wetTime > 0f ? Mathf.Max(_wet, bonus) : bonus;
		_wetTime = Mathf.Max(_wetTime, seconds);
	}

	public void Mark(float bonus, float seconds)
	{
		_mark = _markTime > 0f ? Mathf.Max(_mark, bonus) : bonus;
		_markTime = Mathf.Max(_markTime, seconds);
	}

	/// <summary>Layers a second for a while; <paramref name="spread"/> lets it jump to bubbles that close.</summary>
	public void Burn(float dps, float seconds, float spread, Tower? by)
	{
		if (BurnTime <= 0f) (BurnDps, BurnSpread, BurnBy) = (0f, 0f, null);
		if (dps >= BurnDps) BurnBy = by;
		BurnDps = Mathf.Max(BurnDps, dps);
		BurnSpread = Mathf.Max(BurnSpread, spread);
		BurnTime = Mathf.Max(BurnTime, seconds);
	}

	/// <summary>
	/// Splits the armour: for a while every hit counts <paramref name="soak"/> as much of it (0 is none), and takes
	/// <paramref name="bonus"/> more. A crack only ever gets deeper while it lasts.
	/// </summary>
	public void Crack(float seconds, float soak, float bonus)
	{
		_crackSoak = _crackTime > 0f ? Mathf.Min(_crackSoak, soak) : soak;
		_crackBonus = _crackTime > 0f ? Mathf.Max(_crackBonus, bonus) : bonus;
		_crackTime = Mathf.Max(_crackTime, seconds);
	}

	/// <summary>Holds a Mirage solid for a while, as foam does.</summary>
	public void HoldSolid(float seconds) => _solidTime = Mathf.Max(_solidTime, seconds);

	/// <summary>Holds a webbed bubble a while longer.</summary>
	public void Extend(float seconds)
	{
		if (_freeze > 0f) _freeze += seconds;
		WebHeld += seconds;
	}

	public void Glow(float seconds) => GlowTime = Mathf.Max(GlowTime, seconds);

	/// <summary>A burn that does not spread, left behind by a bog.</summary>
	public void Poison(float dps, float seconds, Tower? by) => Burn(dps, seconds, 0f, by);

	/// <summary>Marks do not add to each other: the strongest one running counts, Moon Dust among them.</summary>
	public float DamageMul => 1f + (_wetTime > 0f ? _wet : 0f) + Mathf.Max(_markTime > 0f ? _mark : 0f, GlowMark) + (_crackTime > 0f ? _crackBonus : 0f);

	/// <summary>
	/// Gives back layers it has lost, never past what it started with. All told it can be given no more than
	/// it started with, so a Mender cannot feed the yard coins for ever. Returns how many came back.
	/// </summary>
	public int Regrow(int layers)
	{
		if (Dead || IsBoss || NoRegrowTime > 0f || _startLayers == 0) return 0;
		int back = Mathf.Min(layers, Mathf.Min(_startLayers - Layers, _startLayers - _mended));
		if (back <= 0) return 0;
		Layers += back;
		_mended += back;
		_chip = 0f;
		return back;
	}

	/// <summary>The layers it can be mended back to.</summary>
	public int StartLayers => _startLayers == 0 ? Layers : _startLayers;

	/// <summary>Speed multiplier from timed slows and freezes. Ticks every timed status down.</summary>
	public float TickStatus(float dt)
	{
		_wetTime -= dt;
		_markTime -= dt;
		_crackTime -= dt;
		_solidTime -= dt;
		WebHeld -= dt;
		_freezeGuard -= dt;
		BurnTime -= dt;
		GlowTime -= dt;
		HeroTime -= dt;
		NoRegrowTime -= dt;
		float mul = 1f;
		if (_slowTime > 0f) { _slowTime -= dt; mul = _slowMul; }
		if (_freeze > 0f) { _freeze -= dt; mul = 0f; }
		return mul;
	}

	/// <summary>Turns the Mirage trait on or off (a boss does it by phase). Off leaves it solid.</summary>
	public void SetMirage(bool on)
	{
		Mirage = on;
		if (on) return;
		Hazy = false;
		_phase = 0f;
	}

	/// <summary>
	/// A boss breaks into <paramref name="n"/> bosses that share what is left. This one is finished
	/// (nothing pays for it); the pieces keep its phase, so they do not start over.
	/// </summary>
	public List<Bubble> SplitInto(int n)
	{
		var pieces = new List<Bubble>();
		int each = Layers / n, extra = Layers - each * n;
		for (int i = 0; i < n; i++)
		{
			var piece = (Bubble)MemberwiseClone();
			piece.Layers = each + (i == 0 ? extra : 0);
			piece.BossRadius = BossRadius * 0.72f;
			piece.Dist = Mathf.Max(0f, Dist + (n / 2 - i) * ChildGap * 2f);
			piece._chip = 0f;
			piece.Flash = 1f;
			pieces.Add(piece);
		}
		Dead = true;
		return pieces;
	}

	/// <summary>Animates the bubble and flips a Mirage between solid and hazy. Foam holds it solid.</summary>
	public void TickPhase(float dt, bool wet)
	{
		_age += dt;
		if (!Mirage) return;
		if (wet || _solidTime > 0f || WebHeld > 0f) { Hazy = false; _phase = 0f; return; }
		_phase += dt;
		if (_phase < (Hazy ? HazyTime : SolidTime)) return;
		_phase = 0f;
		Hazy = !Hazy;
	}

	// ------------------------------------------------------------ drawing

	/// <summary>Kept to a fill, a rim and at most one mark, so a crowded track stays readable.</summary>
	public void Draw(CanvasItem c)
	{
		if (Dead) return;
		float r = DrawRadius(Layers) * (1f + Flash * 0.16f);
		float a = Hazy ? 0.35f : 1f;
		if (IsBoss)
		{
			DrawBoss(c, Hazy ? Pos + new Vector2(Mathf.Sin(_age * 8f) * 2.5f, 0f) : Pos, a);
			return;
		}
		var at = Hazy ? Pos + new Vector2(Mathf.Sin(_age * 8f) * 2.5f, 0f) : Pos;
		int band = BandOf(Layers);
		if (!Lit)
		{
			// In the dark only a faint outline shows: enough to see it coming, not what it is made of.
			var dim = new Color(0.72f, 0.82f, 1f, 0.45f * a);
			if (Shaped(at, r) is not { } outline)
			{
				c.DrawArc(at, r, 0, Mathf.Tau, 24, dim, 2f, true);
				return;
			}
			c.DrawPolyline(outline, dim, 2f, true);
			c.DrawLine(outline[^1], outline[0], dim, 2f, true);
			return;
		}
		var fill = new Color(ColorOf(Layers), a);
		var rim = new Color((band % 4) switch { 1 => new Color("1d2340"), 2 => new Color("d5deea"), 3 => new Color("ffd23f"), _ => Colors.White }, a);

		if (Poisoned) c.DrawCircle(at, r * 1.6f + Mathf.Sin(_age * 7f) * 1.5f, new Color(0.62f, 0.95f, 0.1f, 0.55f * a));
		else if (GlowTime > 0f) c.DrawCircle(at, r * 1.75f + Mathf.Sin(_age * 9f) * 1.5f, new Color(1f, 0.72f, 0.18f, 0.38f * a));

		if (Kind == BubbleKind.Warden)
		{
			DrawWarden(c, at, r * 1.12f, fill, a);
			return;
		}

		if (Shaped(at, r) is { } shape)
		{
			c.DrawColoredPolygon(shape, fill);
			var edge = new Vector2[shape.Length + 1];
			shape.CopyTo(edge, 0);
			edge[^1] = shape[0];
			if (band > 0) c.DrawPolyline(edge, new Color(Ink, a), 5.5f, true);
			c.DrawPolyline(edge, rim, band > 0 ? 3f : 2f, true);
		}
		else
		{
			c.DrawCircle(at, r, fill);
			if (band > 0) c.DrawArc(at, r, 0, Mathf.Tau, 24, new Color(Ink, a), 5.5f, true);
			c.DrawArc(at, r, 0, Mathf.Tau, 24, rim, band > 0 ? 3f : 2f, true);
			// Past layer 20 the colours start over, and a ring inside the bubble counts the runs of twenty.
			// Four rings is as many as can be told apart; past a hundred layers the bubble also gives off a halo.
			int tier = TierOf(Layers), rings = Mathf.Min(tier, 4);
			for (int ring = 1; ring <= rings; ring++)
				c.DrawArc(at, r * (1f - ring * 0.8f / (rings + 1)), 0, Mathf.Tau, 24, new Color(1f, 1f, 1f, 0.8f * a), 1.6f, true);
			if (tier >= 5) c.DrawArc(at, r + 4f, 0, Mathf.Tau, 24, new Color(1f, 0.85f, 0.3f, 0.75f * a), 2.5f, true);
		}

		if (Kind == BubbleKind.Froth) DrawDots(c, at, r, a);
		else c.DrawCircle(at + new Vector2(-r * 0.34f, -r * 0.38f), r * 0.18f, new Color(1, 1, 1, 0.95f * a));
		DrawSpecialMark(c, at, r, a);
		DrawCrack(c, at, r, a);
	}

	/// <summary>A Froth's three dots, one for each Drifter inside.</summary>
	static void DrawDots(CanvasItem c, Vector2 at, float r, float a)
	{
		for (int i = 0; i < FrothChildren; i++)
		{
			var dot = at + Vector2.FromAngle(i * Mathf.Tau / FrothChildren - Mathf.Pi / 2f) * r * 0.4f;
			c.DrawCircle(dot, r * 0.27f, new Color(Ink, a));
			c.DrawCircle(dot, r * 0.19f, new Color(1, 1, 1, a));
		}
	}

	/// <summary>The outline of a bubble that is not round: a Mirage's ghost, a Gloop's drop or a Skimmer's stretch.</summary>
	Vector2[]? Shaped(Vector2 at, float r) => Mirage ? Ghost(at, r) : Kind switch
	{
		BubbleKind.Gloop => Drop(at, r),
		BubbleKind.Skimmer => Stretched(at, r),
		_ => null,
	};

	/// <summary>A Mender's plus. A Mirage Gloop or Skimmer has the ghost's shape, so it wears its kind as a mark.</summary>
	void DrawSpecialMark(CanvasItem c, Vector2 at, float r, float a)
	{
		if (Kind == BubbleKind.Mender) DrawPlus(c, at, r, a);
		else if (Mirage && Kind == BubbleKind.Gloop)
			c.DrawColoredPolygon(Drop(at + new Vector2(0f, r * 0.1f), r * 0.42f), new Color(Ink, a));
		else if (Mirage && Kind == BubbleKind.Skimmer) DrawDashes(c, at, r, a);
	}

	static void DrawPlus(CanvasItem c, Vector2 at, float r, float a)
	{
		var ink = new Color(Ink, a);
		var white = new Color(1, 1, 1, a);
		var across = new Vector2(r * 0.6f, 0f);
		var down = new Vector2(0f, r * 0.6f);
		c.DrawLine(at - across, at + across, ink, r * 0.42f);
		c.DrawLine(at - down, at + down, ink, r * 0.42f);
		c.DrawLine(at - across * 0.88f, at + across * 0.88f, white, r * 0.22f);
		c.DrawLine(at - down * 0.88f, at + down * 0.88f, white, r * 0.22f);
	}

	static void DrawDashes(CanvasItem c, Vector2 at, float r, float a)
	{
		for (int i = -1; i <= 1; i += 2)
			c.DrawLine(at + new Vector2(-r * 0.45f, i * r * 0.22f), at + new Vector2(r * 0.45f, i * r * 0.22f), new Color(Ink, a), 2.5f, true);
	}

	/// <summary>Gloop: a heavy drop, pointed on top and sagging at the bottom.</summary>
	static Vector2[] Drop(Vector2 at, float r)
	{
		const int steps = 18;
		var points = new Vector2[steps + 2];
		points[0] = at + new Vector2(0f, -r * 1.55f);
		for (int i = 0; i <= steps; i++)
		{
			// Round the bottom, from the right shoulder to the left.
			float turn = -0.5f + (Mathf.Pi + 1f) * i / steps;
			points[i + 1] = at + new Vector2(Mathf.Cos(turn) * r * 1.12f, Mathf.Sin(turn) * r * 1.05f + r * 0.14f);
		}
		return points;
	}

	/// <summary>Skimmer: drawn out along the way it is heading.</summary>
	Vector2[] Stretched(Vector2 at, float r)
		=> Stretched(at, Lane == null ? Vector2.Right : (Lane.At(Dist + 8f) - Lane.At(Dist - 8f)).Normalized(), r);

	static Vector2[] Stretched(Vector2 at, Vector2 way, float r)
	{
		const int steps = 20;
		var side = way.Orthogonal();
		var points = new Vector2[steps];
		for (int i = 0; i < steps; i++)
		{
			float turn = Mathf.Tau * i / steps;
			points[i] = at + way * Mathf.Cos(turn) * r * 1.55f + side * Mathf.Sin(turn) * r * 0.74f;
		}
		return points;
	}

	/// <summary>A Weevil's crack: a jagged split across the bubble.</summary>
	void DrawCrack(CanvasItem c, Vector2 at, float r, float a)
	{
		if (_crackTime > 0f) DrawZig(c, at, r, a);
	}

	static void DrawZig(CanvasItem c, Vector2 at, float r, float a)
	{
		var zig = new[] { at + new Vector2(-0.15f, -0.95f) * r, at + new Vector2(0.15f, -0.45f) * r, at + new Vector2(-0.2f, -0.05f) * r, at + new Vector2(0.2f, 0.4f) * r, at + new Vector2(-0.05f, 0.95f) * r };
		c.DrawPolyline(zig, new Color(Ink, 0.9f * a), 3.4f, true);
		c.DrawPolyline(zig, new Color(1f, 1f, 1f, 0.95f * a), 1.5f, true);
	}

	/// <summary>
	/// The Warden: the layer's colour in the belly, a steel helmet with a visor slit and a red plume,
	/// and one rivet for each hit the layer still needs.
	/// </summary>
	void DrawWarden(CanvasItem c, Vector2 at, float r, Color fill, float a)
	{
		var steel = new Color(0.62f, 0.67f, 0.75f, a);
		var steelDark = new Color(0.33f, 0.38f, 0.48f, a);
		var ink = new Color(Ink, a);

		// The body, ringed in steel.
		c.DrawCircle(at, r, fill);
		c.DrawArc(at, r, 0, Mathf.Tau, 24, ink, 5.5f, true);
		c.DrawArc(at, r, 0, Mathf.Tau, 24, steel, 3f, true);

		DrawHelm(c, at, r, a);

		// Rivets on the belly: lit while the layer still holds.
		int total = (int)Toughness, left = PlatesLeft;
		for (int i = 0; i < total; i++)
		{
			var p = at + new Vector2((i - (total - 1) / 2f) * r * 0.34f, r * 0.5f);
			c.DrawCircle(p, r * 0.15f, ink);
			c.DrawCircle(p, r * 0.1f, i < left ? new Color(1f, 0.93f, 0.55f, a) : steelDark);
		}
		DrawCrack(c, at, r, a);
	}

	static void DrawHelm(CanvasItem c, Vector2 at, float r, float a)
	{
		var steel = new Color(0.62f, 0.67f, 0.75f, a);
		var steelDark = new Color(0.33f, 0.38f, 0.48f, a);
		var plume = new Color(0.85f, 0.25f, 0.18f, a);
		var ink = new Color(Ink, a);

		// The helmet: the top of the circle down to the brow.
		const int steps = 12;
		float brow = -r * 0.05f;
		var helm = new Vector2[steps + 1];
		for (int i = 0; i <= steps; i++)
			helm[i] = at + Vector2.FromAngle(Mathf.Pi + Mathf.Pi * i / steps) * r * 1.02f + new Vector2(0f, brow);
		c.DrawColoredPolygon(helm, steel);
		c.DrawPolyline(helm, ink, 3f, true);
		c.DrawLine(helm[0], helm[^1], ink, 3f, true);
		c.DrawLine(at + new Vector2(0f, -r), at + new Vector2(0f, brow), steelDark, 2.5f, true);
		// The plume, over the top of the helmet.
		var crest = new[]
		{
			at + new Vector2(-0.25f, -0.85f) * r, at + new Vector2(-0.1f, -1.6f) * r,
			at + new Vector2(0.6f, -1.35f) * r, at + new Vector2(0.25f, -0.85f) * r,
		};
		c.DrawColoredPolygon(crest, plume);
		c.DrawPolyline(new[] { crest[0], crest[1], crest[2], crest[3] }, ink, 2f, true);

		// The visor: a slit across and a bar down the nose.
		c.DrawRect(new Rect2(at + new Vector2(-0.62f, -0.38f) * r, new Vector2(1.24f, 0.22f) * r), ink);
		c.DrawRect(new Rect2(at + new Vector2(-0.07f, -0.38f) * r, new Vector2(0.14f, 0.5f) * r), ink);
	}

	/// <summary>The Mirage silhouette: a round head over a skirt with three points.</summary>
	static Vector2[] Ghost(Vector2 at, float r)
	{
		const int head = 10, skirt = 12;
		float wide = r * 1.05f, hem = r * 0.8f;
		var points = new Vector2[head + 1 + skirt + 1];
		for (int i = 0; i <= head; i++)
			points[i] = at + Vector2.FromAngle(Mathf.Pi + Mathf.Pi * i / head) * wide + new Vector2(0f, -r * 0.12f);
		for (int i = 0; i <= skirt; i++)
		{
			float t = i / (float)skirt;
			points[head + 1 + i] = at + new Vector2(wide - 2f * wide * t, hem + Mathf.Abs(Mathf.Sin(t * 3f * Mathf.Pi)) * r * 0.55f);
		}
		return points;
	}
}
