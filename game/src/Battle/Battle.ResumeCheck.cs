using Godot;
using System;
using System.Globalization;
using System.Linq;
using System.Text;

namespace BubbleDefense;

/// <summary>
/// Dev only: `godot --headless --path game res://scenes/Yard.tscn -- --sim=resume` plays through the real
/// actions and checks what a saved run holds at each point. It uses its own files, not the player's.
/// </summary>
public partial class Battle
{
	int _resumeFailed;

	void CheckResume()
	{
		string savePath = Save.Path;
		Save.Path = "user://resumecheck_save.cfg";
		RunStore.Prefix = "resumecheck_";
		try
		{
			foreach (var (hero, mods) in new[] { ("honey", true), ("monarch", false), ("luna", false), ("dot", true) }) CheckRun(hero, mods);
		}
		finally
		{
			_noSave = true;
			RunStore.Delete(_mapId);
			DirAccess.RemoveAbsolute(Save.Path);
			Save.Path = savePath;
			RunStore.Prefix = "run_";
		}
		GD.Print(_resumeFailed == 0 ? "RESUME all checks passed" : $"RESUME {_resumeFailed} checks FAILED");
	}

	void Expect(bool ok, string what)
	{
		if (ok) return;
		_resumeFailed++;
		GD.Print($"RESUME FAILED: {what}");
	}

	int SavedWave => RunStore.Read(_mapId)?.GetValue("run", "wave", -1).AsInt32() ?? -1;
	int SavedBugs => RunStore.Read(_mapId)?.GetValue("run", "bugs").AsGodotArray().Count ?? -1;

	void CheckRun(string heroId, bool mods)
	{
		// An empty yard with this hero, leaving whatever the last check wrote behind.
		_noSave = true;
		Restart();
		_heroDef = GameData.HeroById(heroId);
		_heroMods = mods ? GameData.ModsFor(_heroDef, _heroDef.Mods.Select(m => m.Id)) : new();
		_noSave = false;
		RunStore.Delete(_mapId);
		_coins = 100_000;
		_trackSamples = _map.Lanes.Select(l => Enumerable.Range(0, (int)(l.Length / 30f)).Select(i => l.At(i * 30f)).ToArray()).ToArray();

		Vector2 Spot(TowerDef def) => FindSpot(def, careless: false)!.Value;
		void Put(string id)
		{
			var def = id == "hero" ? _heroDef : GameData.Towers.First(t => t.Id == id);
			var at = Spot(def);
			Do(new Act { T = "place", S = id, X = at.X, Y = at.Y });
		}
		void PlayRound()
		{
			for (float clock = 0f; RoundRunning && clock < 300f; clock += SimStep)
			{
				Time += SimStep;
				Simulate(SimStep);
				SimCast();
			}
		}

		SaveRun();
		Expect(!RunStore.Has(_mapId), $"{heroId}: an untouched yard was saved");
		Put("bee");
		Expect(SavedWave == 0 && SavedBugs == 1, $"{heroId}: placing before round 1 was not saved");
		Put("hero");
		Put("beetle");
		for (int tier = 0; tier < 6; tier++) Do(new Act { T = "upgrade", I = _towers[0].Id, V = 1, X = tier });
		for (int tier = 0; tier < 3; tier++) Do(new Act { T = "upgrade", I = _towers[0].Id, V = 0, X = tier });
		Do(new Act { T = "target", I = _towers[0].Id, V = (int)TargetMode.Strong });
		Expect(_towers[0].Aiming == TargetMode.Strong, $"{heroId}: the target mode did not change");

		SendWave();
		Put("firefly");
		Expect(SavedWave == 0 && SavedBugs == 3, $"{heroId}: the file moved while a round was running");
		PlayRound();
		Expect(!RoundRunning && SavedWave == 1 && SavedBugs == 4, $"{heroId}: a cleared round was not saved (wave {SavedWave}, {SavedBugs} bugs)");

		Put("mosquito");
		Do(new Act { T = "sell", I = _towers[^1].Id });
		Expect(SavedBugs == 4, $"{heroId}: a sold bug is still in the file");
		for (int round = 0; round < 3; round++)
		{
			SendWave();
			PlayRound();
		}
		// Monarch moves between rounds: the file has to hold where she is going, not where she is.
		if (heroId == "monarch" && _hero != null)
		{
			var to = Spot(_heroDef);
			Do(new Act { T = "cast", X = to.X, Y = to.Y });
			Expect(_hero.Flying, "monarch: did not take off");
			for (float clock = 0f; _hero.Flying && clock < 3f; clock += SimStep) Simulate(SimStep);
		}

		// Dot's ward is still running when the round is cleared.
		if (heroId == "dot") _wardLeft = 3.7f;
		SaveRun();
		string before = Fingerprint();
		Reload();
		string after = Fingerprint();
		Expect(before == after, $"{heroId}: the yard came back different\n  saved    {before}\n  restored {after}");

		// Pops made in a round that is left part way, then played again, count once. The hero is left to do
		// the popping alone, so that there are hero pops to count.
		foreach (var id in _towers.Where(t => t is not Hero).Select(t => t.Id).ToList()) Do(new Act { T = "sell", I = id });
		for (float clock = 0f; clock < 1f; clock += SimStep) Simulate(SimStep);
		SendWave();
		long lifetime = Save.TotalPops;
		int heroTotal = Save.HeroPops(heroId);
		// Far enough in that the hero has popped something, and the replay runs just as long.
		int ticks = 0, startPops = _pops, startHeroPops = _hero!.HeroPops;
		for (; RoundRunning && (_pops < startPops + 6 || _hero.HeroPops < startHeroPops + 3); ticks++)
		{
			Time += SimStep;
			Simulate(SimStep);
		}
		BankHeroPops();
		long partLifetime = Save.TotalPops;
		int partHero = Save.HeroPops(heroId);
		Expect(partLifetime > lifetime && partHero > heroTotal, $"{heroId}: the part round popped nothing, so this proves nothing");
		int firstPops = _pops - startPops, firstHeroPops = _hero.HeroPops - startHeroPops;
		Reload();
		Expect(!RoundRunning && _wave == 4, $"{heroId}: leaving mid-round did not go back to its start (wave {_wave})");
		SendWave();
		for (int tick = 0; RoundRunning && tick < ticks; tick++)
		{
			Time += SimStep;
			Simulate(SimStep);
		}
		BankHeroPops();
		// Aim and timers start fresh, so the replay may get further. The totals follow whichever try got furthest.
		long wantLifetime = lifetime + Math.Max(firstPops, _pops - startPops);
		int wantHero = heroTotal + Math.Max(firstHeroPops, _hero!.HeroPops - startHeroPops);
		Expect(Save.TotalPops == wantLifetime && Save.HeroPops(heroId) == wantHero,
			$"{heroId}: replayed pops counted wrongly (total {Save.TotalPops}, expected {wantLifetime}; hero {Save.HeroPops(heroId)}, expected {wantHero})");

		// A file that makes no sense is dropped and the game carries on.
		_noSave = true;
		Restart();
		_noSave = false;
		using (var junk = FileAccess.Open($"user://{RunStore.Prefix}{_mapId}.cfg", FileAccess.ModeFlags.Write)) junk.StoreString("[run]\nversion=99\n");
		RunStore.Dropped = false;
		Expect(RunStore.Read(_mapId) == null && RunStore.Dropped && !RunStore.Has(_mapId), $"{heroId}: a bad file was not dropped");

		// An overrun ends the run, and so does winning.
		Put("bee");
		SendWave();
		_lives = 1;
		_towers.ForEach(t => t.QueueFree());
		_towers.Clear();
		int overruns = _overruns;
		for (float clock = 0f; _overruns == overruns && clock < 300f; clock += SimStep) Simulate(SimStep);
		Expect(_overruns > overruns && !RunStore.Has(_mapId), $"{heroId}: the run survived an overrun");
		Expect(_lost && _endCard != null, $"{heroId}: no defeat screen after an overrun");
		var retry = _endCard?.FindChildren("*", "Button", true, false).Cast<Button>().FirstOrDefault(b => b.Text == "Retry");
		retry?.EmitSignal(BaseButton.SignalName.Pressed);
		Expect(retry != null && !_lost && _endCard == null, $"{heroId}: Retry did not clear the defeat screen");
		_coins = 100_000;
		Put("bee");
		Expect(RunStore.Has(_mapId), $"{heroId}: the run after an overrun was not saved");
		Win();
		Expect(!RunStore.Has(_mapId), $"{heroId}: the run survived a win");
		Expect(_endCard != null && !_lost, $"{heroId}: no victory screen after a win");
		GD.Print($"RESUME {heroId}{(mods ? "+mods" : "")} done");
	}

	/// <summary>What closing the game and picking Continue does, without changing scene.</summary>
	void Reload()
	{
		var run = RunStore.Read(_mapId);
		if (run == null)
		{
			Expect(false, "there was no run to come back to");
			return;
		}
		_noSave = true;
		Restart();
		_noSave = false;
		RestoreRun(run);
	}

	/// <summary>Everything a saved run is meant to bring back, as text.</summary>
	string Fingerprint()
	{
		static string F(float f) => f.ToString("0.###", CultureInfo.InvariantCulture);
		var text = new StringBuilder($"wave {_wave} lives {_lives} coins {_coins} bank {F(_bank)} pops {_pops} id {_nextId} banked {_bankedPops}/{_banked} ward {F(_wardLeft)}");
		foreach (var (bug, used) in _capstones.OrderBy(c => c.Key, StringComparer.Ordinal)) text.Append($" cap {bug}={used}");
		foreach (var t in _towers.Where(t => !t.Selling))
		{
			text.Append($" | {t.Id} {t.Def.Id} ({F(t.Position.X)},{F(t.Position.Y)}) {string.Join('-', t.Tiers)} spent {t.Spent} popped {t.PopCount} aim {t.Aiming} range {F(t.Def.Range > 0f ? t.Range / t.RangeBuff : 0f)}");
			if (t is Hero h) text.Append($" L{h.Level} xp {F(h.Xp)} hero {h.HeroPops} wait {F(h.CooldownLeft)} landed {F(h.Landed)}");
		}
		return text.ToString();
	}
}
