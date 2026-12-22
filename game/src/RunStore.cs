using Godot;
using System.Linq;

namespace BubbleDefense;

/// <summary>What the map screen says about a saved run. Round is the one you come back to.</summary>
public sealed record RunInfo(string Map, ModeDef Mode, int Round, int Lives, HeroDef Hero);

/// <summary>
/// Unfinished solo matches, one per map, in user://run_&lt;map&gt;.cfg (docs/RESUME.md). What goes in a file
/// is in Battle.Resume.cs.
/// </summary>
public static class RunStore
{
	public const int Version = 1;

	/// <summary>The resume check uses its own, so it never touches a player's runs.</summary>
	public static string Prefix = "run_";

	/// <summary>True once an unusable save has been thrown away and the player has not been told.</summary>
	public static bool Dropped;

	static string PathOf(string map) => $"user://{Prefix}{map}{(Net.Arg("--profile") is { } p ? "_" + p : "")}.cfg";

	public static bool Has(string map) => FileAccess.FileExists(PathOf(map));

	/// <summary>The saved run on this map, or null. One that cannot be used any more is deleted.</summary>
	public static ConfigFile? Read(string map)
	{
		if (!Has(map)) return null;
		var file = new ConfigFile();
		if (file.Load(PathOf(map)) == Error.Ok && Usable(file, map)) return file;
		GD.PushWarning($"Dropping the saved run on {map}: it cannot be read.");
		Delete(map);
		Dropped = true;
		return null;
	}

	/// <summary>An update may have removed something the run was using.</summary>
	static bool Usable(ConfigFile file, string map)
	{
		if (file.GetValue("run", "version", 0).AsInt32() != Version || file.GetValue("run", "map", "").AsString() != map) return false;
		if (!FileAccess.FileExists($"res://data/maps/{map}.json")) return false;
		if (GameData.Modes.All(m => m.Id != file.GetValue("run", "mode", "").AsString())) return false;
		if (GameData.Heroes.All(h => h.Id != file.GetValue("hero", "id", "").AsString())) return false;
		if (file.GetValue("run", "lives", 0).AsInt32() <= 0) return false;
		foreach (var entry in file.GetValue("run", "bugs", new Godot.Collections.Array()).AsGodotArray())
		{
			var bug = entry.AsGodotDictionary();
			if (!bug.ContainsKey("type") || !bug.ContainsKey("at")) return false;
			string type = bug["type"].AsString();
			if (type == "hero") continue;
			if (GameData.Towers.FirstOrDefault(t => t.Id == type) is not { } def) return false;
			var tiers = bug.ContainsKey("tiers") ? bug["tiers"].AsInt32Array() : System.Array.Empty<int>();
			if (tiers.Length != def.Paths.Count || tiers.Where((tier, path) => tier < 0 || tier > def.Paths[path].Tiers.Count).Any()) return false;
		}
		return true;
	}

	public static RunInfo? Info(string map)
		=> Read(map) is not { } file ? null : new RunInfo(map,
			GameData.ModeById(file.GetValue("run", "mode").AsString()),
			file.GetValue("run", "wave", 0).AsInt32() + 1,
			file.GetValue("run", "lives").AsInt32(),
			GameData.HeroById(file.GetValue("hero", "id").AsString()));

	/// <summary>Written beside the old file and then moved over it, so a crash part way leaves the old one.</summary>
	public static void Write(string map, ConfigFile file)
	{
		string path = PathOf(map), draft = path + ".tmp";
		var error = file.Save(draft);
		if (error == Error.Ok) error = DirAccess.RenameAbsolute(draft, path);
		if (error != Error.Ok) GD.PushWarning($"Could not save the run: {error}");
	}

	/// <summary>
	/// Records the pops already added to the lifetime and hero totals, without moving the resume point:
	/// a round played again must not count them a second time.
	/// </summary>
	public static void SetBanked(string map, int pops, int heroPops)
	{
		if (Read(map) is not { } file) return;
		file.SetValue("banked", "pops", pops);
		file.SetValue("banked", "hero", heroPops);
		Write(map, file);
	}

	public static void Delete(string map)
	{
		if (Has(map)) DirAccess.RemoveAbsolute(PathOf(map));
	}
}
