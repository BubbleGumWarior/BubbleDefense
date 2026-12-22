using Godot;
using System.Linq;

namespace BubbleDefense;

/// <summary>
/// Keeping a solo match (docs/RESUME.md). The run is written only while nothing is on the track: after
/// shopping, when a round is cleared and as the next one is sent. So there are no bubbles or shots to
/// keep, and leaving or crashing mid-round goes back to the start of that round.
/// </summary>
public partial class Battle
{
	/// <summary>Set by Home: carry on the run saved on the picked map instead of starting a new one.</summary>
	public static bool ResumeRequested;

	string _mapId = "";

	/// <summary>Co-op has its own way back in, and the tutorial and dev runs are not kept.</summary>
	bool Saves => !_noSave && _net == null && !_tutorial;

	/// <param name="sending">A round is about to start, which is worth keeping even with nothing placed.</param>
	void SaveRun(bool sending = false)
	{
		if (!Saves || _won || RoundRunning) return;
		if (!sending && _wave == 0 && _towers.All(t => t.Selling)) { RunStore.Delete(_mapId); return; }

		var file = new ConfigFile();
		void Set(string section, string key, Variant value) => file.SetValue(section, key, value);
		Set("run", "version", RunStore.Version);
		Set("run", "map", _mapId);
		Set("run", "mode", GameData.Mode.Id);
		Set("run", "wave", _wave);
		Set("run", "lives", _lives);
		// Dot's Guardian Ward keeps running down between rounds, so what is left of it is kept too.
		Set("run", "ward", _wardLeft);
		Set("run", "coins", _coins);
		Set("run", "bank", _bank);
		Set("run", "pops", _pops);
		Set("run", "next_id", _nextId);
		// Selling a tier 6 does not give it back, so this cannot be worked out from the bugs.
		foreach (var (bug, used) in _capstones) Set("capstones", bug, used);
		Set("hero", "id", _heroDef.Id);
		Set("hero", "mods", string.Join(',', _heroMods.Select(m => m.Id)));
		var bugs = new Godot.Collections.Array();
		// In the order they stand, which is the order they act in. A bug on its way out has been sold.
		foreach (var t in _towers.Where(t => !t.Selling))
		{
			var bug = new Godot.Collections.Dictionary
			{
				["type"] = t is Hero ? "hero" : t.Def.Id, ["at"] = t is Hero { Flying: true } flier ? flier.Perch : t.Position,
				["id"] = t.Id, ["spent"] = t.Spent, ["popped"] = t.PopCount, ["facing"] = t.Facing, ["aim"] = (int)t.Aiming,
			};
			if (t is Hero hero)
			{
				bug["level"] = hero.Level;
				bug["xp"] = hero.Xp;
				bug["hero_pops"] = hero.HeroPops;
				bug["cooldown"] = hero.CooldownLeft;
				bug["landed"] = hero.Landed;
			}
			else bug["tiers"] = t.Tiers.ToArray();
			if (t.KeptBeer > 0f) (bug["beer"], bug["tip"]) = (t.KeptBeer, t.KeptTip);
			bugs.Add(bug);
		}
		Set("run", "bugs", bugs);
		Set("banked", "pops", _bankedPops);
		Set("banked", "hero", _banked);
		RunStore.Write(_mapId, file);
	}

	/// <summary>Keeps the pop marks in the saved run level with what has gone into the player's totals.</summary>
	void SaveBanked()
	{
		if (Saves) RunStore.SetBanked(_mapId, _bankedPops, _banked);
	}

	/// <summary>Fills an empty yard from a saved run. The mode and the hero are already set from it.</summary>
	void RestoreRun(ConfigFile run)
	{
		int Int(string section, string key) => run.GetValue(section, key, 0).AsInt32();
		_wave = Int("run", "wave");
		_lives = Int("run", "lives");
		_wardLeft = run.GetValue("run", "ward", 0f).AsSingle();
		_coins = Int("run", "coins");
		_bank = run.GetValue("run", "bank", 0f).AsSingle();
		_pops = Int("run", "pops");
		_nextId = Int("run", "next_id");
		_bankedPops = Int("banked", "pops");
		_banked = Int("banked", "hero");
		_capstones.Clear();
		if (run.HasSection("capstones"))
			foreach (var bug in run.GetSectionKeys("capstones")) _capstones[bug] = Int("capstones", bug);

		foreach (var entry in run.GetValue("run", "bugs").AsGodotArray())
		{
			var bug = entry.AsGodotDictionary();
			string type = bug["type"].AsString();
			var tower = Build(type == "hero" ? _heroDef : GameData.Towers.First(t => t.Id == type), Me);
			(tower.Position, tower.Id, tower.Spent, tower.PopCount, tower.Facing, tower.SeatNo)
				= (bug["at"].AsVector2(), bug["id"].AsInt32(), bug["spent"].AsInt32(), bug["popped"].AsInt32(), bug["facing"].AsSingle(), Me.Index);
			if (tower is Hero hero)
			{
				hero.Restore(bug["level"].AsInt32(), bug["xp"].AsSingle(), bug["hero_pops"].AsInt32(), bug["cooldown"].AsSingle(), bug["landed"].AsSingle());
				_hero = hero;
			}
			else
			{
				var tiers = bug["tiers"].AsInt32Array();
				tower.SetTiers(tiers[0], tiers[1], tiers[2]);
				// A run saved before bugs had targeting has no mode in it: it aims at the first.
				if (bug.TryGetValue("aim", out var aim)) tower.Aiming = (TargetMode)aim.AsInt32();
			}
			if (bug.TryGetValue("beer", out var beer)) (tower.KeptBeer, tower.KeptTip, tower.KeptSeat) = (beer.AsSingle(), bug["tip"].AsSingle(), Me.Index);
			_towers.Add(tower);
			_towerLayer.AddChild(tower);
		}
		Message($"Continuing from round {_wave + 1}");
		_messageLeft = 3f;
	}
}
