using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

namespace BubbleDefense;

/// <summary>
/// One placed bug: layered sprites animated in code, its upgrade tiers and the stats they add up to.
/// The attacks are in Tower.Attacks.cs. Art is drawn facing up, so Facing 0 means "up".
/// </summary>
public partial class Tower : Node2D
{
	const float Art = 200f, TextureSize = 240f;

	public TowerDef Def { get; }
	/// <summary>Names it in players' actions, and the seat that placed it.</summary>
	public int Id, SeatNo;
	/// <summary>Tiers bought in each of the three paths.</summary>
	public int[] Tiers { get; } = new int[3];
	public int PointsUsed => Tiers[0] + Tiers[1] + Tiers[2];
	/// <summary>Coins paid for the bug and its upgrades, for selling.</summary>
	public int Spent;
	/// <summary>Layers this one has popped since it was placed, shown on its card.</summary>
	public int PopCount;
	public bool IsGhost;
	public float Facing;
	/// <summary>Set by Crickets every frame.</summary>
	public float RateBuff = 1f, RangeBuff = 1f, ShotSpeedBuff = 1f;
	public int PierceBuff;
	public bool EchoBuff;
	/// <summary>Set every frame by a hero's aura: more layers a hit, hazy Mirages in reach, and the heroes its pops count for.</summary>
	public float DamageBuff = 1f;
	public bool SeesHazy;
	/// <summary>The Gloops stuck on this bug. It is slowed while any of them is still going.</summary>
	public readonly List<Bubble> Gloops = new();
	/// <summary>A bit for each seat whose hero is helping this bug.</summary>
	public int BoostedBy;
	/// <summary>Sold and on its way out.</summary>
	public bool Selling => _sellT >= 0f;
	/// <summary>Seconds of game time before a Bottomless patch of this Snail may send another bubble back.</summary>
	public float SendBackAt;
	public bool Gone { get; private set; }

	protected readonly Node2D _turn = new();
	readonly Node2D _squashNode = new();
	/// <summary>Sprite holders by how they move: wings, arms, shell, glow, body or still.</summary>
	readonly Dictionary<string, List<Node2D>> _moving = new();
	protected readonly Dictionary<string, float> _stats = new();
	protected float _time, _squash, _recoil, _burst, _placeT = 1f, _upT, _sellT = -1f;
	protected float _arms;

	// ------------------------------------------------------------ a barman's beer, set every frame

	/// <summary>More layers on every hit its shots land, and more coins for what they pop.</summary>
	public float Beer, Tip;
	/// <summary>The beer it keeps for good, poured by a level 20 Brewster, and whose seat that was.</summary>
	public float KeptBeer, KeptTip;
	public int KeptSeat;

	/// <summary>0 to 1 while it is hopping to a new spot. Only the picture hops: it already stands there.</summary>
	float _hop = 1f;
	Vector2 _hopFrom;

	public Tower(TowerDef def)
	{
		Def = def;
		AddChild(_turn);
		_turn.AddChild(_squashNode);
		Recount();
		BuildArt();
	}

	float Box => Def.Footprint * 3.3f;
	float K => Box / Art;
	Vector2 Local(float x, float y) => new Vector2(x - 100f, y - 100f) * K;
	/// <summary>Where a point of the drawing is in the yard just now, for things drawn in code on top of it.</summary>
	protected Vector2 OnArt(float x, float y) => Position + _turn.Position + ((Local(x, y) * _squashNode.Scale + _squashNode.Position) * _turn.Scale).Rotated(Facing);
	protected Vector2 Forward => new(DMath.Sin(Facing), -DMath.Cos(Facing));
	protected Vector2 Muzzle(float units) => Position + Forward * units * K;

	// ------------------------------------------------------------ stats and upgrades

	/// <summary>A stat: the bug's base value plus every bought tier's.</summary>
	protected float S(string key) => _stats.GetValueOrDefault(key);
	protected bool Has(string key) => S(key) > 0f;
	protected int N(string key) => Mathf.RoundToInt(S(key));

	/// <summary>A range that covers the yard from anywhere in it.</summary>
	protected const float WholeMap = 3000f;
	public float Range => Has("wholeMap") ? WholeMap : Def.Range * (1f + S("range")) * RangeBuff * (Wet ? 1f + S("waterRange") : 1f);
	protected float Rate => (1f + S("rate")) * (1f + S("rateX")) * RateBuff * (InLight ? 1f + S("lightRate") : 1f) * (Wet ? 1f + S("waterRate") : 1f);
	/// <summary>How much faster than usual it attacks, for the dev checks.</summary>
	public float AttackRate => Rate;
	/// <summary>Set every frame: standing in another bug's light, which an Atlas Moth works faster in.</summary>
	public bool InLight;
	/// <summary>Layers one of this bug's hits strips.</summary>
	protected float Pops => Def.Pops + S("pops");

	/// <summary>Whether it can aim at unlit bubbles.</summary>
	public bool NightSight => Has("nightSight") || Has("light");
	/// <summary>Whether its range is lit at night, for every bug. Not while being placed or sold.</summary>
	public bool LightsUp => (Has("light") || Has("lamp")) && !IsGhost && _sellT < 0f && _placeT >= 1f;
	/// <summary>How far its light reaches: a Lantern Bug's whole range, or a moth's own glow.</summary>
	public float LightRadius => Has("light") ? Range : S("lamp");
	/// <summary>Its light does not shrink in an eclipse or a boss's blackout.</summary>
	public bool EclipseProof => Has("eclipseProof");
	public string NightText => Def.Id == "brewster" ? "Night: he needs no light, as he never aims"
		: Def.Id == "farmant" ? "Night: works just the same in the dark"
		: Def.Id == "antlion" ? "Night: pits catch whatever walks in, lit or not"
		: Has("light") ? "Night: lights its range for every bug"
		: Has("nightSight") ? "Night: sees in the dark"
		: Has("lamp") ? "Night: lights around it, but only aims at lit bubbles" : "Night: can only aim at lit bubbles";

	/// <summary>One of its upgrade stats, for the dev checks.</summary>
	public float Stat(string key) => S(key);

	/// <summary>The most bubbles one shot, blast, pulse, sweep or patch of this bug can hit.</summary>
	public int Pierce => N("pierce") + PierceBuff;

	/// <summary>Whether it hits an area, where an upgrade's pierce is worth spelling out. Bolts say it themselves.</summary>
	public bool HitsAreas => Def.Base.GetValueOrDefault("pierce") > 1f;

	/// <summary>What the card says about how many bubbles this bug reaches, or null for one that hits none.</summary>
	public string? PierceText => Def.Id switch
	{
		"cricket" => null,
		"assassin" => $"Bleeding: {S("bleed"):0.##} a second a wound, up to {N("stacks")} wounds",
		"lanternbug" => $"Pierce: {Pierce}    Each flash hits up to {Pierce} bubbles",
		"firefly" => $"Beams: {N("beams")}" + (Has("burn") ? $"    Burning at once: {N("burns")}" : ""),
		"spittlebug" or "snail" => $"Pierce: {Pierce}    Damages up to {Pierce} bubbles in a patch, slows any number",
		"stinkbug" => $"Pierce: {Pierce}    Each cloud rots up to {Pierce} bubbles at once, and slows any number",
		"whirligig" => $"Pierce: {Pierce}    Each whirlpool pulls and slows any number" + (Has("dps") ? $", and wears down up to {Pierce}" : "") + (Wet ? "    On water" : ""),
		"rhinobeetle" => $"Pierce: {Pierce}    Each slam hits up to {Pierce} bubbles",
		"antlion" => $"Pits: {N("pits")}    Each snaps on up to {Pierce} bubbles and holds them {S("pitHold"):0.#} s",
		"antnest" => $"Ants: {N("ants")}    Each bite strips {Pops:0.#} layers" + (Has("cleave") ? $" on {1 + N("cleave")} bubbles" : "") + $", {N("stamina")} bites a trip",
		"farmant" => $"Pays {N("farm")} coins a round" + (Has("honey") ? $"    Pops by bugs in reach pay {S("honey") * 100f:0.#}% more" : "") + (Has("interest") ? $"    Interest {S("interest") * 100f:0.#}% (up to {N("interestCap")})" : ""),
		"beetle" => $"Pierce: {Pierce}    Each blast hits up to {Pierce} bubbles",
		"weevil" => Jabs > 1 ? $"Each jab hits {Jabs} bubbles" : null,
		"tumblebug" => $"Balls: {N("balls")}    " + (Has("avalanche") ? "Each ball hits every bubble on its way" : $"Each ball hits up to {Pierce} bubbles"),
		"atlasmoth" => Has("jumpRamp") ? "The arc keeps jumping, up to 30 bubbles" : $"Each arc hits up to {N("jumps") + PierceBuff + 1} bubbles",
		"gardenspider" => $"Webs: {N("webs")}    Each catches {N("catch")} bubbles for {S("hold"):0.#} s",
		"ladybird" => $"Shells: {N("shells")}    Each hits up to {Pierce} bubbles a throw",
		"dragonfly" => $"Pierce: {Pierce}    Each pulse hits up to {Pierce} bubbles",
		"waterstrider" => $"Pierce: {Pierce}    Each ripple reaches up to {Pierce} bubbles" + (Has("spear") ? $"    Spear: {N("spear")} layers" : "") + (Wet ? "    On water" : ""),
		"mantis" => $"Pierce: {Pierce}    Each sweep or blade turn hits up to {Pierce} bubbles",
		_ => Pierce > 99 ? "Pierce: all" : $"Pierce: {Pierce}",
	};

	protected virtual void Recount()
	{
		_stats.Clear();
		foreach (var (key, value) in Def.Base) _stats[key] = value;
		for (int p = 0; p < Def.Paths.Count; p++)
			for (int t = 0; t < Tiers[p]; t++)
				foreach (var (key, value) in Def.Paths[p].Tiers[t].Mods)
					_stats[key] = _stats.GetValueOrDefault(key) + value;
	}

	// A hero has no paths at all.
	public UpgradeDef? NextUpgrade(int path) => path < Def.Paths.Count && Tiers[path] < Def.Paths[path].Tiers.Count ? Def.Paths[path].Tiers[Tiers[path]] : null;

	/// <summary>What the next upgrade of this path costs in the mode being played.</summary>
	public int PriceOf(int path) => GameData.Priced(BasePrice(path));

	int BasePrice(int path) => BasePrice(Def, path, Tiers[path]);

	/// <summary>The price at Medium of a path's tier, counting from 0.</summary>
	public static int BasePrice(TowerDef def, int path, int tier)
	{
		if (def.Paths[path].Tiers[tier].Price > 0) return def.Paths[path].Tiers[tier].Price;
		var shares = GameData.Rules.TierPrices;
		return tier < shares.Length ? Mathf.RoundToInt(def.Cost * shares[tier]) : def.Late[tier - shares.Length];
	}

	/// <summary>The hit multiplier of a bug whose highest path is at this tier.</summary>
	public static float BoostAt(TowerDef def, int tier) => tier >= 4 && def.LateBoost.Length >= tier - 3 ? def.LateBoost[tier - 4] : 1f;
	/// <summary>Its high tiers make every hit, burn and patch of it strip more.</summary>
	public float TierBoost => BoostAt(Def, Math.Max(Tiers[0], Math.Max(Tiers[1], Tiers[2])));
	/// <summary>Whether it takes layers off at all, as it is now.</summary>
	public bool CanPop => Pops > 0f || Has("dps") || Has("burn") || Has("acidRain");

	public int SellValue => Mathf.RoundToInt(Spent * GameData.Rules.SellBack);

	/// <summary>Sets tiers without paying, for dev sheets and saved runs.</summary>
	public void SetTiers(int a, int b, int c)
	{
		(Tiers[0], Tiers[1], Tiers[2]) = (a, b, c);
		Recount();
		BuildArt();
	}

	public void Upgrade(int path, Battle battle)
	{
		Tiers[path]++;
		Recount();
		BuildArt();
		_upT = 1f;
		_squash = 1f;
		var color = new Color(path switch { 0 => "ff9a3a", 1 => "7ad8ff", _ => "9be85a" });
		battle.Air.Ring(Position, Def.Footprint * 2.4f, color, 0.5f, 8f);
		battle.Air.Sparkles(Position, 14, color);
	}

	// ------------------------------------------------------------ art

	protected virtual BugArt ArtSet => GameData.ArtFor(Def.Id);
	/// <summary>Draw slots, bottom to top.</summary>
	protected virtual IReadOnlyList<string> ArtOrder => GameData.ArtOrder;
	protected virtual Texture2D LayerTexture(string file) => GameData.Layer(file);
	protected virtual Vector2 Flutter => new(1f, 0.78f + 0.22f * Mathf.Abs(Mathf.Sin(_time * (28f + 12f * _burst))));

	static string MotionOf(string slot) => slot switch
	{
		"wings" or "wingskin" or "backwings" => "wings",
		"arms" => "arms",
		"shell" => "shell",
		"glow" => "glow",
		"water" or "trail" or "legs" => "still",
		_ => "body",
	};

	/// <summary>Stacks the base layers and each path's part for its tier, in the manifest's draw order.</summary>
	protected void BuildArt()
	{
		foreach (var c in _squashNode.GetChildren()) c.Free();
		_moving.Clear();
		var art = ArtSet;
		foreach (var slot in ArtOrder)
		{
			var motion = MotionOf(slot);
			var pivot = motion switch
			{
				"wings" => art.WingPivot is { } w ? Local(w[0], w[1]) : Vector2.Zero,
				"shell" => Local(100, 112),
				"body" => Local(100, 110),
				_ => Vector2.Zero,
			};
			for (int source = -1; source < art.Parts.Count; source++)
			{
				var layers = source < 0 ? art.Base : art.Parts[source][Tiers[source]];
				if (!layers.TryGetValue(slot, out var file)) continue;
				var holder = new Node2D { Position = pivot };
				holder.AddChild(new Sprite2D { Texture = LayerTexture(file), Scale = Vector2.One * (Box / TextureSize), Position = -pivot, TextureFilter = TextureFilterEnum.Linear });
				_squashNode.AddChild(holder);
				if (!_moving.TryGetValue(motion, out var list)) _moving[motion] = list = new();
				list.Add(holder);
			}
		}
		QueueRedraw();
	}

	IEnumerable<Node2D> Moving(string motion) => _moving.TryGetValue(motion, out var list) ? list : Enumerable.Empty<Node2D>();

	public void DropIn() => _placeT = 0f;

	public void Sell() => _sellT = 0f;

	/// <summary>Picked up and put down somewhere else.</summary>
	public void MoveTo(Vector2 spot)
	{
		// The hunter's body is wherever it is; only its perch moves.
		if (!Hunts) (_hopFrom, _hop) = (Position - spot, 0f);
		Position = spot;
	}

	// ------------------------------------------------------------ per frame

	public virtual void Animate(float dt)
	{
		_time += dt;
		_squash *= Mathf.Exp(-dt * 9f);
		_recoil *= Mathf.Exp(-dt * 12f);
		_burst *= Mathf.Exp(-dt * 6f);
		_arms *= Mathf.Exp(-dt * 8f);

		float scale = 1f + 0.02f * Mathf.Sin(_time * 2f);
		if (_placeT < 1f)
		{
			_placeT = Mathf.Min(1f, _placeT + dt / 0.45f);
			float back = 1f + 2.7f * Mathf.Pow(_placeT - 1f, 3f) + 1.7f * Mathf.Pow(_placeT - 1f, 2f);
			scale *= 1f + 0.6f * (1f - back) * (1f - _placeT);
			if (_placeT >= 1f) _battle?.Ground.Dust(Position, Def.Footprint);
		}
		if (_upT > 0f)
		{
			_upT = Mathf.Max(0f, _upT - dt * 2.2f);
			scale *= 1f + 0.22f * Mathf.Sin(_upT * Mathf.Pi);
		}
		if (_sellT >= 0f)
		{
			_sellT += dt / 0.35f;
			scale *= Mathf.Max(0f, 1f - _sellT);
			if (_sellT >= 1f) Gone = true;
		}

		if (_hop < 1f)
		{
			_hop = Mathf.Min(1f, _hop + dt / 0.55f);
			float arc = Mathf.Sin(_hop * Mathf.Pi);
			_turn.Position = _hopFrom * (1f - Mathf.SmoothStep(0f, 1f, _hop)) + new Vector2(0, -70f * arc);
			scale *= 1f + 0.25f * arc;
			if (_hop >= 1f) { _turn.Position = Vector2.Zero; _squash = 1f; _battle?.Ground.Dust(Position, Def.Footprint); }
		}
		else if (Hunts && _left) _turn.Position = _body - Position;
		// On water it drifts about a little where it stands.
		else if (Strides) _turn.Position = Wet ? new Vector2(Mathf.Sin(_time * 0.9f) * 5f, Mathf.Cos(_time * 0.6f) * 3f) : Vector2.Zero;

		_turn.Scale = Vector2.One * scale;
		_turn.Rotation = Facing;
		_squashNode.Position = new Vector2(0, _recoil);
		_squashNode.Scale = new Vector2(1f + 0.12f * _squash, 1f - 0.09f * _squash);

		var flutter = Flutter;
		foreach (var n in Moving("wings")) n.Scale = flutter;
		var shine = new Color(1, 1, 1, Mathf.Clamp((0.55f + 0.35f * Mathf.Sin(_time * 3f)) * (0.7f + _ramp * 0.8f), 0f, 1f));
		foreach (var n in Moving("glow")) n.Modulate = shine;
		foreach (var n in Moving("arms")) n.Position = new Vector2(0, -18f * _arms * K);
		foreach (var n in Moving("shell")) n.Rotation = Mathf.Sin(_time * 1.6f) * 0.03f;
		if (Strides)
		{
			// Its long middle legs row: a hard stroke on each tap, a lazy one in between.
			float stroke = _arms + 0.25f * Mathf.Sin(_time * 3f);
			foreach (var n in Moving("shell")) (n.Rotation, n.Scale) = (0f, new Vector2(1f - 0.12f * stroke, 1f + 0.09f * stroke));
		}
		if (Def.Id == "cricket")
			foreach (var n in Moving("body")) n.Rotation = Mathf.Sin(_time * 24f) * 0.02f * (0.3f + _burst);
		QueueRedraw();
	}

	public override void _Draw()
	{
		if (_sellT >= 0f) return;
		float r = Def.Footprint;
		DrawPerch();
		DrawWake();
		// The shadow goes where the body is.
		DrawSetTransform(_turn.Position + new Vector2(3, r * 0.22f), 0f, new Vector2(1f, 0.85f));
		DrawCircle(Vector2.Zero, r * 1.05f, new Color(0, 0, 0, 0.2f));
		DrawSetTransform(Vector2.Zero);
	}
}
