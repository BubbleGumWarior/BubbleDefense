using Godot;
using System;
using System.Collections.Generic;
using System.Text.Json;

namespace BubbleDefense;

public sealed class UpgradeDef
{
	public string Name { get; set; } = "";
	public string Desc { get; set; } = "";
	/// <summary>Coins at Medium, for a tier priced apart from the usual share of the bug's cost. 0 is the usual.</summary>
	public int Price { get; set; }
	/// <summary>Stat changes, added to the tower's base stats. The keys are read in Tower.cs.</summary>
	public Dictionary<string, float> Mods { get; set; } = new();
}

public sealed class PathDef
{
	public string Name { get; set; } = "";
	public List<UpgradeDef> Tiers { get; set; } = new();
}

public class TowerDef
{
	public string Id { get; set; } = "";
	public string Name { get; set; } = "";
	/// <summary>For the guide: what it is for, and how its attack reaches a bubble.</summary>
	public string About { get; set; } = "";
	public string Shot { get; set; } = "";
	public int Cost { get; set; }
	/// <summary>The prices at Medium of tiers 4, 5 and 6, the same for each path unless a tier names its own.</summary>
	public int[] Late { get; set; } = Array.Empty<int>();
	/// <summary>What every hit is multiplied by once any path has reached tier 4, 5 or 6.</summary>
	public float[] LateBoost { get; set; } = Array.Empty<float>();
	public float Footprint { get; set; }
	public float Range { get; set; }
	public float MinRange { get; set; }
	public float Cooldown { get; set; }
	/// <summary>Layers a hit strips. For a beam, layers per second.</summary>
	public float Pops { get; set; }
	/// <summary>Lifetime pops that open this bug for free. 0 is open from the first run.</summary>
	public int UnlockPops { get; set; }
	public Dictionary<string, float> Base { get; set; } = new();
	/// <summary>Whether it can stand on a pond.</summary>
	public bool Swims => Base.ContainsKey("swims");
	public List<PathDef> Paths { get; set; } = new();
}

/// <summary>A change to a hero's stats that arrives at a level.</summary>
public sealed class HeroStep
{
	public int Level { get; set; }
	public Dictionary<string, float> Mods { get; set; } = new();
}

/// <summary>A change to how a hero works, picked before a match. One may be on in each slot.</summary>
public sealed class ModDef
{
	public string Id { get; set; } = "";
	/// <summary>"attack", "ability" or "passive"; Vex has "soften" and "nightVenom" in place of the last two.</summary>
	public string Slot { get; set; } = "";
	public string Name { get; set; } = "";
	public string Text { get; set; } = "";
	public string GiveUp { get; set; } = "";
	/// <summary>1 to 3. Each point raises the deploy cost.</summary>
	public int Weight { get; set; }
	/// <summary>Added to the hero's stats. Some keys are behavior flags, read in Hero.Kits.cs and Battle.Hero.cs.</summary>
	public Dictionary<string, float> Stats { get; set; } = new();

	public string SlotName => Slot switch { "attack" => "Attack", "till" => "Takings", "ability" => "Ability", "passive" => "Passive", "soften" => "Softening Venom", _ => "Night Venom" };
}

/// <summary>A hero: a bug with no upgrade paths that levels up instead.</summary>
public sealed class HeroDef : TowerDef
{
	/// <summary>The kind of bug, such as "Worker Bee".</summary>
	public string Kind { get; set; } = "";
	public string Rarity { get; set; } = "";
	/// <summary>Tile colour on the Heroes screen.</summary>
	public string Color { get; set; } = "";
	/// <summary>Stat changes added for every level above 1.</summary>
	public Dictionary<string, float> Growth { get; set; } = new();
	public List<HeroStep> Steps { get; set; } = new();
	public List<ModDef> Mods { get; set; } = new();
	public string Attack { get; set; } = "";
	/// <summary>The active ability, or "" for a hero with none.</summary>
	public string Ability { get; set; } = "";
	public string AbilityText { get; set; } = "";
	public float AbilityCooldown { get; set; }
	public string Passive { get; set; } = "";
	public string PassiveText { get; set; } = "";
}

public sealed class HeroRules
{
	public int AbilityLevel { get; set; } = 3;
	public int MaxLevel { get; set; } = 20;
	/// <summary>Experience from each second of a round, and from each layer popped by anyone.</summary>
	public float XpPerSecond { get; set; } = 1f;
	public float XpPerPop { get; set; } = 0.1f;
	public float XpStep { get; set; } = 10f;
	/// <summary>Share of the deploy cost added by each point of mod weight.</summary>
	public float ModCost { get; set; } = 0.1f;
	/// <summary>Hero pops that open a hero's mods. 0 opens them all.</summary>
	public int ModUnlockPops { get; set; } = 1000;
	/// <summary>Total experience needed to reach a level.</summary>
	public float XpFor(int level) => XpStep * (level - 1) * (level - 1);
}

public sealed class UpgradeRules
{
	/// <summary>Tiers one tower may own across its three paths.</summary>
	public int Points { get; set; } = 9;
	/// <summary>Tier 6 upgrades allowed per bug type in one run.</summary>
	public int CapstonesPerBug { get; set; } = 1;
	/// <summary>Price of tiers 1 to 3 as a share of the bug's base cost. Later tiers are priced bug by bug.</summary>
	public float[] TierPrices { get; set; } = Array.Empty<float>();
	public float SellBack { get; set; } = 0.7f;
}

/// <summary>From this round on, a popped layer pays this many coins.</summary>
public sealed class PayStep
{
	public int FromRound { get; set; }
	public float CoinsPerLayer { get; set; }
}

/// <summary>Where a run's money comes from, in data/economy.json.</summary>
public sealed class Economy
{
	public int StartCoins { get; set; }
	public int StartLives { get; set; } = 100;
	/// <summary>A flat reward to each player for every round cleared. It helps early and is lost in the noise late.</summary>
	public int RoundCoins { get; set; }
	/// <summary>Rounds in a game. 80 is Medium; choosing a mode is not built yet.</summary>
	public int Rounds { get; set; } = 80;
	/// <summary>In round order.</summary>
	public List<PayStep> Pay { get; set; } = new();

	public float PayAt(int round)
	{
		float pay = Pay[0].CoinsPerLayer;
		foreach (var step in Pay)
			if (round >= step.FromRound) pay = step.CoinsPerLayer;
		return pay;
	}
}

/// <summary>A special bubble that takes every so-manyth place in a round, from a round on.</summary>
public sealed class SpecialDef
{
	/// <summary>"gloop", "skimmer" or "mender".</summary>
	public string Kind { get; set; } = "";
	public int From { get; set; } = 1;
	public int Every { get; set; } = 12;
	/// <summary>Which of each <see cref="Every"/> it takes.</summary>
	public int At { get; set; }
	/// <summary>Times the round's usual layers.</summary>
	public float LayersMul { get; set; } = 1f;
	public BubbleKind BubbleKind => GameData.KindOf(Kind);
}

/// <summary>How the crowd of an ordinary round grows, in data/waves.json.</summary>
public sealed class WaveDef
{
	public int BaseSize { get; set; } = 8;
	public int SizePerRound { get; set; } = 2;
	/// <summary>From this round the crowd grows by <see cref="LateSizePerRound"/> a round more.</summary>
	public int LateFrom { get; set; } = 50;
	public float LateSizePerRound { get; set; }
	public int WardenFrom { get; set; } = 31;
	/// <summary>Every Nth bubble is a Warden, from each round on (the last step that has begun applies).</summary>
	public List<WardenStep> WardenSteps { get; set; } = new();
	public int WardenBaseLayers { get; set; } = 2;
	public int WardenRoundsPerLayer { get; set; } = 8;
	public int WardenMaxLayers { get; set; } = 12;
	public List<SpecialDef> Specials { get; set; } = new();

	/// <summary>The special that takes place <paramref name="i"/> of this round, or null. A Warden's place is never taken.</summary>
	public SpecialDef? SpecialAt(int round, int i) => Specials.Find(s => round >= s.From && s.Every > 0 && i % s.Every == s.At);
	/// <summary>
	/// Layers climb half a layer a round, and from <see cref="LateLayersFrom"/> by <see cref="LateLayersPerRound"/> more:
	/// the late rounds add new layers, past the twenty of the early game.
	/// </summary>
	public float LayersPerRound { get; set; } = 0.5f;
	public int LateLayersFrom { get; set; } = 40;
	public float LateLayersPerRound { get; set; }

	/// <summary>Layers of bubble <paramref name="i"/> in this round (the three in a row differ a little).</summary>
	public int LayersAt(int round, int i) =>
		Mathf.Clamp(1 + Mathf.FloorToInt((round - 1 + i % 3) * LayersPerRound + Math.Max(0, round - LateLayersFrom) * LateLayersPerRound), 1, Bubble.MaxLayers);

	public int SizeOf(int round) =>
		BaseSize + round * SizePerRound + Mathf.RoundToInt(Mathf.Max(0, round - LateFrom) * LateSizePerRound);

	/// <summary>Layers of a Warden in this round.</summary>
	public int WardenLayers(int round) =>
		Mathf.Clamp(WardenBaseLayers + Math.Max(0, round - WardenFrom) / WardenRoundsPerLayer, WardenBaseLayers, WardenMaxLayers);

	/// <summary>Is bubble <paramref name="i"/> of this round a Warden?</summary>
	public bool IsWarden(int round, int i)
	{
		int every = 0;
		foreach (var step in WardenSteps)
			if (round >= step.From) every = step.Every;
		return every > 0 && i % every == Math.Max(0, every - 3);
	}
}

public sealed class WardenStep
{
	public int From { get; set; }
	public int Every { get; set; } = 8;
}

/// <summary>One difficulty mode, in data/modes.json: chosen per run, inside every map.</summary>
public sealed class ModeDef
{
	public string Id { get; set; } = "";
	public string Name { get; set; } = "";
	/// <summary>Applies to bug placement, every upgrade and the hero's deploy cost.</summary>
	public float CostMul { get; set; } = 1f;
	public int Lives { get; set; } = 100;
	public int Coins { get; set; } = 800;
	public int Rounds { get; set; } = 80;
}

/// <summary>Bubbles a boss sends out now and then while a phase lasts.</summary>
public sealed class SpawnDef
{
	/// <summary>A <see cref="BubbleKind"/>, in lower case.</summary>
	public string Kind { get; set; } = "drifter";
	public int Layers { get; set; } = 8;
	public int Count { get; set; } = 1;
	/// <summary>Seconds between batches.</summary>
	public float Every { get; set; } = 5f;
	/// <summary>Walking speed, times what its layers give it.</summary>
	public float Haste { get; set; } = 1f;
	public bool Mirage { get; set; }
	/// <summary>Others sent in the same batch, walking behind these. Its Every is not used.</summary>
	public SpawnDef? With { get; set; }
}

/// <summary>Soaks every bubble near the boss, itself included: wet bubbles take more from every hit.</summary>
public sealed class RainDef
{
	public float Radius { get; set; } = 240f;
	public float Bonus { get; set; } = 0.5f;
}

/// <summary>Jams the nearest bugs for a while, every so often.</summary>
public sealed class StunDef
{
	public float Every { get; set; } = 9f;
	public float Seconds { get; set; } = 3f;
	public int Towers { get; set; } = 3;
}

/// <summary>What a boss does from the moment its layers fall to <see cref="From"/> of the start.</summary>
public sealed class PhaseDef
{
	public float From { get; set; } = 1f;
	public string Say { get; set; } = "";
	/// <summary>Damage to the boss is divided by this.</summary>
	public float Armor { get; set; } = 1f;
	/// <summary>Walking speed, times the boss's own.</summary>
	public float Speed { get; set; } = 1f;
	/// <summary>Phases between solid and hazy like a Mirage: it can only be hit while solid.</summary>
	public bool Hazy { get; set; }
	/// <summary>Share of every bug's light that is left.</summary>
	public float LightMul { get; set; } = 1f;
	/// <summary>On entering the phase, the boss breaks into this many bosses sharing what is left.</summary>
	public int Split { get; set; }
	public SpawnDef? Spawn { get; set; }
	public RainDef? Rain { get; set; }
	public StunDef? Stun { get; set; }
}

/// <summary>A boss round, in data/bosses.json. It always glows, so it can be aimed at in the dark.</summary>
public sealed class BossDef
{
	public string Id { get; set; } = "";
	public string Name { get; set; } = "";
	/// <summary>Which picture to draw: storm, leviathan, umbra or mother.</summary>
	public string Look { get; set; } = "storm";
	/// <summary>"drifter" or "warden" (a Warden's armour comes with it).</summary>
	public string Kind { get; set; } = "drifter";
	/// <summary>The rounds it comes on, in the modes listed (all modes when none are).</summary>
	public List<int> Rounds { get; set; } = new();
	public List<string> Modes { get; set; } = new();
	/// <summary>The finale comes on the last round of every mode.</summary>
	public bool Finale { get; set; }
	public int Layers { get; set; } = 1000;
	/// <summary>Layers by mode id, where they differ from <see cref="Layers"/>.</summary>
	public Dictionary<string, int> ModeLayers { get; set; } = new();
	public float Radius { get; set; } = 40f;
	/// <summary>Walking speed, as a share of an ordinary bubble's.</summary>
	public float Speed { get; set; } = 0.5f;
	/// <summary>Share of the round's usual crowd that walks in before and after it.</summary>
	public float Escort { get; set; } = 0.6f;
	/// <summary>Share of the escort that has come when the boss walks in.</summary>
	public float Arrive { get; set; } = 0.5f;
	public List<PhaseDef> Phases { get; set; } = new();

	public int LayersIn(ModeDef mode) => ModeLayers.TryGetValue(mode.Id, out var l) ? l : Layers;
}

/// <summary>
/// A round that breaks the pattern, in data/challenges.json. It changes how big the crowd is, what it is
/// made of and how fast it walks, and pays a bonus for clearing it.
/// </summary>
public sealed class ChallengeDef
{
	public string Id { get; set; } = "";
	public string Name { get; set; } = "";
	/// <summary>Shown when the round starts.</summary>
	public string Say { get; set; } = "";
	public List<int> Rounds { get; set; } = new();
	/// <summary>"drifter", "froth" or "warden" for a round of one kind; empty keeps the usual mix.</summary>
	public string Kind { get; set; } = "";
	/// <summary>Every bubble is a Mirage.</summary>
	public bool Mirage { get; set; }
	/// <summary>Times the usual crowd.</summary>
	public float Count { get; set; } = 1f;
	/// <summary>Times the usual gap between bubbles.</summary>
	public float Gap { get; set; } = 1f;
	/// <summary>Walking speed, times the usual.</summary>
	public float Haste { get; set; } = 1f;
	/// <summary>Layers added to (or taken from) each bubble.</summary>
	public int Layers { get; set; }
	/// <summary>Coins for clearing it, for each round number: 6 on round 45 is 270.</summary>
	public int Reward { get; set; }
}

/// <summary>The layer files of one bug: draw slot to file, for the base and for each path's tiers 0 to 6.</summary>
public sealed class BugArt
{
	public float[]? WingPivot { get; set; }
	public Dictionary<string, string> Base { get; set; } = new();
	public List<List<Dictionary<string, string>>> Parts { get; set; } = new();
}

public static class GameData
{
	static readonly JsonSerializerOptions Options = new() { PropertyNameCaseInsensitive = true };

	sealed class TowerFile
	{
		public UpgradeRules Rules { get; set; } = new();
		public List<TowerDef> Towers { get; set; } = new();
	}

	sealed class ArtFile
	{
		public List<string> Order { get; set; } = new();
		public Dictionary<string, BugArt> Bugs { get; set; } = new();
	}

	sealed class HeroFile
	{
		public HeroRules Rules { get; set; } = new();
		public List<HeroDef> Heroes { get; set; } = new();
	}

	sealed class HeroArtEntry
	{
		public float[]? WingPivot { get; set; }
		public Dictionary<string, string> Layers { get; set; } = new();
		/// <summary>What the hero puts on over that as it levels up, in level order.</summary>
		public List<HeroStage> Stages { get; set; } = new();
	}

	sealed class HeroStage
	{
		public int Level { get; set; }
		public Dictionary<string, string> Layers { get; set; } = new();
	}

	sealed class HeroArtFile
	{
		public List<string> Order { get; set; } = new();
		public Dictionary<string, HeroArtEntry> Heroes { get; set; } = new();
	}

	static HeroFile? _heroes;
	static HeroArtFile? _heroArt;
	static HeroFile HeroData => _heroes ??= Read<HeroFile>("res://data/heroes.json");
	static HeroArtFile HeroArts => _heroArt ??= Read<HeroArtFile>("res://assets/heroes/manifest.json");

	public static List<HeroDef> Heroes => HeroData.Heroes;
	public static HeroRules HeroRules => HeroData.Rules;
	/// <summary>The hero with this id, or the first one (the free hero) for an unknown id.</summary>
	public static HeroDef HeroById(string id) => Heroes.Find(h => h.Id == id) ?? Heroes[0];
	public static List<string> HeroArtOrder => HeroArts.Order;
	/// <summary>The mods of this hero with these ids, one per slot.</summary>
	public static List<ModDef> ModsFor(HeroDef hero, IEnumerable<string> ids)
	{
		var wanted = new HashSet<string>(ids);
		var picked = new List<ModDef>();
		foreach (var mod in hero.Mods)
			if (wanted.Contains(mod.Id) && !picked.Exists(p => p.Slot == mod.Slot)) picked.Add(mod);
		return picked;
	}
	/// <summary>What it costs to put the hero down with these mods on.</summary>
	public static int HeroCost(HeroDef hero, IEnumerable<ModDef> mods)
	{
		int weight = 0;
		foreach (var mod in mods) weight += mod.Weight;
		return Mathf.RoundToInt(hero.Cost * (1f + HeroRules.ModCost * weight));
	}
	/// <summary>How many level stages of its art a hero has reached.</summary>
	public static int HeroStages(string id, int level) => HeroArts.Heroes[id].Stages.FindAll(s => s.Level <= level).Count;
	/// <summary>A hero's layers at a level. Each stage reached stacks on like a bought tier.</summary>
	public static BugArt HeroArt(string id, int level = 1)
	{
		var art = HeroArts.Heroes[id];
		var reached = new List<List<Dictionary<string, string>>>();
		foreach (var stage in art.Stages)
			if (stage.Level <= level) reached.Add(new() { stage.Layers });
		return new() { WingPivot = art.WingPivot, Base = art.Layers, Parts = reached };
	}
	/// <summary>Rolo's ball of clay, thrown and rolled.</summary>
	public static Texture2D RoloBall => GD.Load<Texture2D>("res://assets/heroes/rolo-ball.svg");
	public static Texture2D HeroIcon(string id) => GD.Load<Texture2D>($"res://assets/heroes/{id}.svg");

	static TowerFile? _towers;
	static ArtFile? _art;
	static Economy? _economy;

	static TowerFile File => _towers ??= Read<TowerFile>("res://data/towers.json");
	static ArtFile Art => _art ??= Read<ArtFile>("res://assets/towers/manifest.json");

	/// <summary>Settable so the dev simulation can try other numbers.</summary>
	public static Economy Economy
	{
		get => _economy ??= Read<Economy>("res://data/economy.json");
		set => _economy = value;
	}

	sealed class ModeFile
	{
		public List<ModeDef> Modes { get; set; } = new();
	}

	sealed class BossFile
	{
		public List<BossDef> Bosses { get; set; } = new();
	}

	static BossFile? _bosses;
	public static List<BossDef> Bosses => (_bosses ??= Read<BossFile>("res://data/bosses.json")).Bosses;

	/// <summary>The boss that comes on this round of the game being played, or null.</summary>
	public static BossDef? BossFor(int round)
	{
		if (round == Economy.Rounds) return Bosses.Find(b => b.Finale);
		return Bosses.Find(b => !b.Finale && b.Rounds.Contains(round) && (b.Modes.Count == 0 || b.Modes.Contains(Mode.Id)));
	}

	sealed class ChallengeFile
	{
		public List<ChallengeDef> Challenges { get; set; } = new();
	}

	static ChallengeFile? _challenges;
	public static List<ChallengeDef> Challenges => (_challenges ??= Read<ChallengeFile>("res://data/challenges.json")).Challenges;

	/// <summary>The challenge round that falls on this round, or null. A boss round is never one.</summary>
	public static ChallengeDef? ChallengeFor(int round) =>
		round >= Economy.Rounds || BossFor(round) != null ? null : Challenges.Find(c => c.Rounds.Contains(round));

	static WaveDef? _waves;
	public static WaveDef Waves => _waves ??= Read<WaveDef>("res://data/waves.json");

	static ModeFile? _modes;
	static ModeDef? _mode;
	public const string DefaultMode = "medium";
	public static List<ModeDef> Modes => (_modes ??= Read<ModeFile>("res://data/modes.json")).Modes;
	public static ModeDef ModeById(string id) => Modes.Find(m => m.Id == id) ?? Modes.Find(m => m.Id == DefaultMode) ?? Modes[0];
	/// <summary>The mode being played. Medium until one is picked.</summary>
	public static ModeDef Mode => _mode ??= ModeById(DefaultMode);

	/// <summary>Makes this the mode being played: its lives, cash and length go into the economy.</summary>
	public static ModeDef SelectMode(string id)
	{
		_mode = ModeById(id);
		Economy.StartCoins = _mode.Coins;
		Economy.StartLives = _mode.Lives;
		Economy.Rounds = _mode.Rounds;
		return _mode;
	}

	/// <summary>A price from the data, with the mode's cost multiplier applied. Never hard-code the multiplier.</summary>
	public static int Priced(int cost) => Mathf.RoundToInt(cost * Mode.CostMul);

	public static List<TowerDef> Towers => File.Towers;
	public static UpgradeRules Rules => File.Rules;
	/// <summary>Draw slots, bottom to top.</summary>
	public static List<string> ArtOrder => Art.Order;
	public static BugArt ArtFor(string bug) => Art.Bugs[bug];
	public static Texture2D Layer(string file) => GD.Load<Texture2D>($"res://assets/towers/layers/{file}");
	/// <summary>The bug with no upgrades, for the shop and popups.</summary>
	public static Texture2D Icon(string bug) => GD.Load<Texture2D>($"res://assets/towers/{bug}.svg");

	/// <summary>The bubble kind a data file names, such as "warden".</summary>
	public static BubbleKind KindOf(string name) => Enum.Parse<BubbleKind>(name, ignoreCase: true);

	public static T Read<T>(string path)
	{
		string text = FileAccess.GetFileAsString(path);
		if (string.IsNullOrEmpty(text)) throw new InvalidOperationException($"Missing data file: {path}");
		return JsonSerializer.Deserialize<T>(text, Options) ?? throw new InvalidOperationException($"Bad data file: {path}");
	}
}
