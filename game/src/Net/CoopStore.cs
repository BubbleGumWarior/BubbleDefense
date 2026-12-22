using Godot;

namespace BubbleDefense;

/// <summary>
/// What co-op remembers between launches, in user://coop.cfg: who this player is, the match to go back
/// to, and how many pops of it are already in the save (a replayed match must not bank them twice).
/// </summary>
public static class CoopStore
{
	static string Suffix => Net.Arg("--profile") is { } p ? "_" + p : "";
	static string Path => $"user://coop{Suffix}.cfg";
	/// <summary>The host's copy of the match, so it can be resumed if the app is closed.</summary>
	public static string MatchPath => $"user://coop_match{Suffix}.bin";

	static ConfigFile Load()
	{
		var file = new ConfigFile();
		file.Load(Path);
		return file;
	}

	static string Get(string key, string otherwise = "") => Load().GetValue("coop", key, otherwise).AsString();

	static void Set(string key, Variant value)
	{
		var file = Load();
		file.SetValue("coop", key, value);
		file.Save(Path);
	}

	public static string Name
	{
		get => Get("name", Net.Arg("--name") ?? "Player");
		set => Set("name", value.Trim().Length == 0 ? "Player" : value.Trim().Substring(0, System.Math.Min(12, value.Trim().Length)));
	}

	/// <summary>A seat belongs to this, not to an address, which can change when Wi-Fi drops.</summary>
	public static string Token
	{
		get
		{
			var token = Get("token");
			if (token == "") Set("token", token = System.Guid.NewGuid().ToString("N"));
			return token;
		}
	}

	/// <summary>The game joined as a guest and its host's address, or "" when there is none to go back to.</summary>
	public static string Game => Get("game");
	public static string Address => Get("address");

	public static void Remember(string game, string address)
	{
		if (Game == game && Address == address) return;
		if (Game != game) Forget();
		Set("game", game);
		Set("address", address);
	}

	public static bool Hosting
	{
		get => Load().GetValue("coop", "hosting", false).AsBool() && FileAccess.FileExists(MatchPath);
		set => Set("hosting", value);
	}

	/// <summary>The match is over or was left: nothing to rejoin or resume.</summary>
	public static void Forget()
	{
		var file = Load();
		if (file.HasSectionKey("coop", "game")) file.SetValue("coop", "game", "");
		file.SetValue("coop", "address", "");
		file.SetValue("coop", "hosting", false);
		if (file.HasSection("banked")) file.EraseSection("banked");
		file.Save(Path);
		if (FileAccess.FileExists(MatchPath)) DirAccess.RemoveAbsolute(MatchPath);
	}

	public static int Banked(string key) => Load().GetValue("banked", key, 0).AsInt32();

	public static void SetBanked(string key, int pops)
	{
		var file = Load();
		file.SetValue("banked", key, pops);
		file.Save(Path);
	}
}
