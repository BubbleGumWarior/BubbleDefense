using Godot;
using System.Collections.Generic;

namespace BubbleDefense;

/// <summary>
/// The one hero of a run: a bigger bug that levels up from time and pops, and most of which have an
/// active ability. Numbers are in data/heroes.json. What each hero does is in Hero.Kits.cs.
/// </summary>
public partial class Hero : Tower
{
	/// <summary>Set before the base constructor runs, which already counts the stats once.</summary>
	readonly List<ModDef> _mods = new();

	public Hero(HeroDef def, IEnumerable<ModDef> mods) : base(def)
	{
		_mods.AddRange(mods);
		Recount();
	}

	public HeroDef Info => (HeroDef)Def;
	public int Level { get; private set; } = 1;
	float _xp;
	/// <summary>Layers this hero popped or caused to pop this game. It will unlock mods.</summary>
	public int HeroPops;
	public float CooldownLeft { get; private set; }

	/// <summary>The mod switched on in a slot, or null.</summary>
	public ModDef? ModIn(string slot) => _mods.Find(m => m.Slot == slot);
	public string AbilityName => ModIn("ability")?.Name ?? Info.Ability;
	public float FullCooldown => Info.AbilityCooldown * (1f - S("recharge")) * (1f + S("cooldownX"));
	public bool HasAbility => Info.Ability != "";
	public bool Unlocked => Level >= GameData.HeroRules.AbilityLevel;
	public bool CanCast => HasAbility && Unlocked && CooldownLeft <= 0f && !Flying && _placeT >= 1f;
	/// <summary>Whether the ability is aimed by tapping the garden.</summary>
	public bool NeedsSpot => Info.Id == "monarch" || Info.Id == "luna" && !Has("fullMoon") || Has("honeyPot") || NeedsBug
		|| Info.Id == "silk" && !Has("cocoon") || Has("rockfall");
	/// <summary>Dot's Lucky Charm: lives each leaking bubble costs less.</summary>
	public int Charm => Has("noCharm") ? 0 : N("charm");
	/// <summary>Whether the ability is aimed at one of your bugs first.</summary>
	public bool NeedsBug => Info.Id == "brewster" && !Has("lastOrders");
	/// <summary>What a barman takes at the end of a round: so much for each of his levels.</summary>
	public int Takings => Mathf.RoundToInt(S("tips") * Level * (1f + S("tipsX")));
	/// <summary>A Monarch in the air neither attacks nor buffs.</summary>
	public bool Flying => _flight < 1f;
	public float XpShare => Level >= GameData.HeroRules.MaxLevel ? 1f
		: (_xp - GameData.HeroRules.XpFor(Level)) / (GameData.HeroRules.XpFor(Level + 1) - GameData.HeroRules.XpFor(Level));

	/// <summary>Vex: layers a second one poisoned bubble loses.</summary>
	public float PoisonRate => S("venomRate") * (1f + S("venomX"));

	/// <summary>Radius of the glow or perch that helps other bugs, or 0.</summary>
	public float Aura => Info.Id switch { "luna" => Range, "monarch" => S("perch"), "brewster" => S("beerReach"), _ => S("hive") };
	/// <summary>The circle drawn around it when it is picked: whatever it reaches furthest with.</summary>
	public float Reach => Mathf.Max(Mathf.Max(Range, Aura), S("guard"));

	/// <summary>Returns true when this took the hero up a level.</summary>
	public bool Gain(float xp)
	{
		var rules = GameData.HeroRules;
		if (Level >= rules.MaxLevel) return false;
		_xp += xp;
		int before = Level;
		while (Level < rules.MaxLevel && _xp >= rules.XpFor(Level + 1)) Level++;
		if (Level == before) return false;
		Recount();
		Dress();
		_upT = 1f;
		return true;
	}

	// ------------------------------------------------------------ what a saved run keeps

	public float Xp => _xp;
	public float Landed => _landed;
	/// <summary>Where she will stand: a Monarch in the air has not got there yet.</summary>
	public Vector2 Perch => Flying ? _to : Position;

	/// <summary>Puts a hero back as a saved run left it.</summary>
	public void Restore(int level, float xp, int heroPops, float cooldown, float landed)
	{
		Level = Mathf.Clamp(level, 1, GameData.HeroRules.MaxLevel);
		(_xp, HeroPops, CooldownLeft, _landed) = (xp, heroPops, cooldown, landed);
		Recount();
		Dress();
	}

	/// <summary>Sets the level outright, for dev shots and the sims.</summary>
	public void SetLevel(int level)
	{
		Level = Mathf.Clamp(level, 1, GameData.HeroRules.MaxLevel);
		_xp = GameData.HeroRules.XpFor(Level);
		Recount();
		Dress();
	}

	public void Cool(float dt) => CooldownLeft = Mathf.Max(0f, CooldownLeft - dt);

	protected override void Recount()
	{
		base.Recount();
		foreach (var (key, value) in Info.Growth) _stats[key] = S(key) + value * (Level - 1);
		foreach (var step in Info.Steps)
			if (Level >= step.Level)
				foreach (var (key, value) in step.Mods) _stats[key] = S(key) + value;
		foreach (var mod in _mods)
			foreach (var (key, value) in mod.Stats)
				// Two mods that slow the attack multiply, so together they never stop it.
				_stats[key] = key == "rateX" ? (1f + S(key)) * (1f + value) - 1f : S(key) + value;
	}

	/// <summary>How many of the art's level stages it has on.</summary>
	int _stage;

	/// <summary>Some heroes put more on as they level up.</summary>
	void Dress()
	{
		int stage = GameData.HeroStages(Def.Id, Level);
		if (stage == _stage) return;
		_stage = stage;
		BuildArt();
	}

	protected override BugArt ArtSet => GameData.HeroArt(Def.Id, Level);
	protected override IReadOnlyList<string> ArtOrder => GameData.HeroArtOrder;
	protected override Texture2D LayerTexture(string file) => GD.Load<Texture2D>($"res://assets/heroes/{file}");

	// Moths and butterflies beat their wings slowly, side to side.
	protected override Vector2 Flutter => Def.Id is "luna" or "monarch"
		? new Vector2(0.84f + 0.16f * Mathf.Abs(Mathf.Sin(_time * (Flying ? 14f : 3.5f))), 1f)
		: base.Flutter;
}
