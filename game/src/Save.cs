using Godot;
using System.Collections.Generic;
using System.Linq;

namespace BubbleDefense;

/// <summary>The little that is remembered between launches, in user://save.cfg.</summary>
public static class Save
{
	/// <summary>Changed only by the resume check, so that it leaves the player's save alone.</summary>
	public static string Path = "user://save.cfg";
	/// <summary>Honey is everyone's first hero.</summary>
	public const string FreeHero = "honey";

	static ConfigFile Load()
	{
		var file = new ConfigFile();
		// A missing file is a first launch: every value falls back to its default.
		file.Load(Path);
		return file;
	}

	static void Write(string section, string key, Variant value)
	{
		var file = Load();
		file.SetValue(section, key, value);
		var error = file.Save(Path);
		if (error != Error.Ok) GD.PushWarning($"Could not save: {error}");
	}

	/// <summary>True once the tutorial has been finished or skipped.</summary>
	public static bool TutorialDone
	{
		get => Load().GetValue("player", "tutorial_done", false).AsBool();
		set => Write("player", "tutorial_done", value);
	}

	/// <summary>The mode picked for the last match, offered first next time.</summary>
	public static string Mode
	{
		get => Load().GetValue("player", "mode", GameData.DefaultMode).AsString();
		set => Write("player", "mode", value);
	}

	/// <summary>The map of the last match, played again by "Play again".</summary>
	public static string Map
	{
		get => Load().GetValue("player", "map", "meadow-loop").AsString();
		set => Write("player", "map", value);
	}

	public static HashSet<string> OwnedHeroes
		=> Load().GetValue("heroes", "owned", "").AsString().Split(',', System.StringSplitOptions.RemoveEmptyEntries).Append(FreeHero).ToHashSet();

	public static void Own(IEnumerable<string> ids) => Write("heroes", "owned", string.Join(',', OwnedHeroes.Union(ids)));

	/// <summary>The Bar's Time manipulation pack: pause and 2x speed in matches.</summary>
	public static bool TimePack
	{
		get => Load().GetValue("shop", "time_pack", false).AsBool();
		set => Write("shop", "time_pack", value);
	}

	/// <summary>Settings: fewer effects and a simpler night.</summary>
	public static bool LowGraphics
	{
		get => Load().GetValue("settings", "low_graphics", false).AsBool();
		set => Write("settings", "low_graphics", value);
	}

	/// <summary>Settings: frames a second, 60 or 30.</summary>
	public static int FrameRate
	{
		get => Load().GetValue("settings", "fps", 60).AsInt32() == 30 ? 30 : 60;
		set => Write("settings", "fps", value);
	}

	/// <summary>The hero taken into the next match.</summary>
	public static string EquippedHero
	{
		get
		{
			string id = Load().GetValue("heroes", "equipped", FreeHero).AsString();
			return OwnedHeroes.Contains(id) ? id : FreeHero;
		}
		set => Write("heroes", "equipped", value);
	}

	public static bool ModsUnlocked(string hero) => HeroPops(hero) >= GameData.HeroRules.ModUnlockPops;

	/// <summary>Ids of the mods switched on for this hero. Empty until it has the pops for them.</summary>
	public static string[] EquippedMods(string hero)
		=> ModsUnlocked(hero) ? Load().GetValue("mods", hero, "").AsString().Split(',', System.StringSplitOptions.RemoveEmptyEntries) : System.Array.Empty<string>();

	/// <summary>Switches a mod on or off. Switching one on switches off whatever else held its slot.</summary>
	public static void ToggleMod(HeroDef hero, ModDef mod)
	{
		var on = GameData.ModsFor(hero, EquippedMods(hero.Id));
		bool had = on.RemoveAll(m => m.Id == mod.Id) > 0;
		on.RemoveAll(m => m.Slot == mod.Slot);
		if (!had) on.Add(mod);
		Write("mods", hero.Id, string.Join(',', on.Select(m => m.Id)));
	}

	/// <summary>Dev: `--pops=N` pretends this many lifetime pops, `--unlock=all` opens every bug.</summary>
	static long? DevPops
	{
		get
		{
			var arg = OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--pops="));
			return arg != null && long.TryParse(arg.Substring(7), out var n) ? n : null;
		}
	}

	static bool? _devUnlockAll;
	static bool DevUnlockAll => _devUnlockAll ??= OS.GetCmdlineUserArgs().Contains("--unlock=all");

	/// <summary>Layers popped by every bug in every game. Reaching a bug's threshold opens it for free.</summary>
	public static long TotalPops => DevPops ?? StoredPops;

	static long StoredPops => Load().GetValue("player", "total_pops", 0L).AsInt64();

	public static void AddPops(long pops)
	{
		if (pops > 0) Write("player", "total_pops", StoredPops + pops);
	}

	/// <summary>Whether a bug is open to a player with this many lifetime pops.</summary>
	public static bool Unlocked(TowerDef def, long total) => def.UnlockPops <= 0 || DevUnlockAll || total >= def.UnlockPops;

	/// <summary>Layers a hero has popped or caused to pop, over every game.</summary>
	public static int HeroPops(string id) => Load().GetValue("hero_pops", id, 0).AsInt32();

	public static void AddHeroPops(string id, int pops)
	{
		if (pops > 0) Write("hero_pops", id, HeroPops(id) + pops);
	}
}
