using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

namespace BubbleDefense;

/// <summary>
/// Boss rounds. Which boss comes on which round is in data/bosses.json: Storm Cell on 40, Tidal
/// Leviathan on 80 and Umbra on 120 (in the modes that long), and Mother Bubble on the last round
/// of every mode. A boss round is the usual crowd, a little smaller, with the boss walking in
/// part of the way through. A boss is a bubble with a huge number of layers that glows, and its
/// phases change what it does as the layers come off. If it reaches the end of the track the run is over.
/// </summary>
public partial class Battle
{
	/// <summary>The boss that has yet to walk in this round, and how many of the escort are left when it does.</summary>
	BossDef? _bossPending;
	int _bossAtLeft, _waveSize;
	/// <summary>Dev benchmarks compare bugs without bosses.</summary>
	bool _noBosses;
	bool _bossSeen;
	float _bossStart;
	/// <summary>Who got through, for the message after the run starts again.</summary>
	string? _leakedBoss;
	/// <summary>Share of every bug's light left (Umbra's blackout), 1 when no boss is dimming it.</summary>
	float _lightMul = 1f;

	// What the boss bar shows.
	string? _bossName;
	int _bossLayers, _bossMax, _bossPhase, _bossPhases;
	List<float> _bossMarks = new();
	Painter _bossBar = null!;
	float _bossBarW = 700f;
	const float BossBarH = 74f;

	/// <summary>Starts a round: how big the crowd is, and whether a boss comes with it.</summary>
	void PrepareWave()
	{
		_waveSize = WaveSize(_wave);
		_bossPending = _tutorial || _noBosses ? null : GameData.BossFor(_wave);
		if (_bossPending != null)
		{
			_waveSize = Math.Max(8, Mathf.RoundToInt(_waveSize * _bossPending.Escort));
			_bossAtLeft = Mathf.RoundToInt(_waveSize * (1f - _bossPending.Arrive));
			Message($"{_bossPending.Name} is coming!");
			_messageLeft = 3.5f;
		}
		PrepareChallenge();
		_toSpawn = _waveSize;
	}

	void SpawnBoss(BossDef def)
	{
		int layers = def.LayersIn(GameData.Mode);
		var boss = new Bubble
		{
			Kind = def.Kind == "warden" ? BubbleKind.Warden : BubbleKind.Drifter,
			Layers = layers,
			Boss = def,
			BossMax = layers,
			BossRadius = def.Radius,
		};
		Walk(boss, LeadLane);
		_bossSeen = true;
		_bossStart = Time;
		Message($"{def.Name}!");
		_messageLeft = 4f;
		GD.Print($"BOSS {def.Name} spawns in round {_wave} with {layers} layers");
	}

	void UpdateBosses(float dt)
	{
		float light = 1f;
		BossDef? shown = null;
		int layers = 0, max = 0, phase = 0;
		foreach (var b in _bubbles)
		{
			if (!b.IsBoss || b.Dead) continue;
			var def = b.Boss!;
			float frac = b.Layers / (float)b.BossMax;
			while (!b.Dead && b.Phase + 1 < def.Phases.Count && frac <= def.Phases[b.Phase + 1].From + 0.0001f)
				EnterPhase(b, ++b.Phase);
			if (b.Dead || b.Phase < 0) continue;
			var p = def.Phases[b.Phase];
			light = Mathf.Min(light, p.LightMul);
			if (p.Spawn is { } spawn)
			{
				b.SpawnClock -= dt;
				if (b.SpawnClock <= 0f) { b.SpawnClock = spawn.Every; SendEscort(b, spawn); }
			}
			if (p.Rain is { } rain)
				foreach (var other in _bubbles)
					if (!other.Dead && other.Pos.DistanceTo(b.Pos) <= rain.Radius) other.Soak(rain.Bonus, 0.6f);
			if (p.Stun is { } stun)
			{
				b.StunClock -= dt;
				if (b.StunClock <= 0f) { b.StunClock = stun.Every; Slam(b, stun); }
			}
		}
		// The bar adds up every piece of the boss, including pieces born this step.
		foreach (var b in _bubbles.Concat(_born))
		{
			if (!b.IsBoss || b.Dead) continue;
			shown ??= b.Boss;
			layers += b.Layers;
			max = Math.Max(max, b.BossMax);
			phase = Math.Max(phase, b.Phase);
		}
		_lightMul = Mathf.MoveToward(_lightMul, light, dt * 1.5f);
		if (shown == null)
		{
			if (_bossSeen)
			{
				_bossSeen = false;
				Message($"{_bossName ?? "The boss"} is defeated!");
				_messageLeft = 4f;
				GD.Print($"BOSS defeated after {Time - _bossStart:0.0}s");
			}
			_bossName = null;
			return;
		}
		(_bossName, _bossLayers, _bossMax, _bossPhase) = (shown.Name, layers, max, phase);
		_bossPhases = shown.Phases.Count;
		_bossMarks = shown.Phases.Skip(1).Select(p => p.From).ToList();
	}

	void EnterPhase(Bubble boss, int index)
	{
		var p = boss.Boss!.Phases[index];
		GD.Print($"BOSS phase {index + 1} of {boss.Boss.Phases.Count}: {boss.Boss.Name}, {boss.Layers} layers left");
		boss.ArmorMul = p.Armor;
		boss.PhaseSpeed = p.Speed;
		boss.SetMirage(p.Hazy);
		boss.SpawnClock = 1.5f;
		boss.StunClock = 2f;
		if (p.Say != "")
		{
			Message(p.Say);
			_messageLeft = 4f;
		}
		Air.Ring(boss.Pos, boss.BossRadius * 3f, new Color("ffd45e"), 0.7f, 14f);
		if (p.Split > 1)
			foreach (var piece in boss.SplitInto(p.Split)) _born.Add(piece);
	}

	/// <summary>Bubbles walk out just behind the boss.</summary>
	void SendEscort(Bubble boss, SpawnDef spawn)
	{
		int place = 0;
		for (SpawnDef? group = spawn; group != null; group = group.With)
		{
			var kind = GameData.KindOf(group.Kind);
			for (int i = 0; i < group.Count; i++, place++)
			{
				var e = new Bubble { Kind = kind, Layers = group.Layers, Mirage = group.Mirage, Haste = group.Haste, Lane = boss.Lane };
				e.Dist = Mathf.Max(0f, boss.Dist - boss.BossRadius - place * 22f);
				e.Pos = e.Lane.At(e.Dist);
				_born.Add(e);
			}
		}
	}

	/// <summary>A tidal slam: the bugs nearest the boss stop attacking for a while.</summary>
	void Slam(Bubble boss, StunDef stun)
	{
		var hit = _towers.Where(t => t is not Hero && !t.IsGhost && !t.Gone).OrderBy(t => t.Position.DistanceSquaredTo(boss.Pos)).Take(stun.Towers).ToList();
		if (hit.Count == 0) return;
		foreach (var t in hit)
		{
			t.StunLeft = stun.Seconds;
			Air.Ring(t.Position, t.Def.Footprint * 2.4f, new Color("7fd4e8"), 0.6f, 8f);
		}
		Air.Ring(boss.Pos, boss.BossRadius * 3.5f, new Color("7fd4e8"), 0.6f, 16f);
	}

	// ------------------------------------------------------------ the boss bar

	void BuildBossBar()
	{
		_bossBar = new Painter(DrawBossBar) { Visible = false };
		_hud.AddChild(_bossBar);
	}

	void LayoutBossBar()
	{
		float left = 660f;
		float right = Size.X - StripWidth - 30f - (_timePack ? 110f + 16f + 150f : 0f);
		_bossBarW = Mathf.Clamp(right - left, 360f, 720f);
		_bossBar.Position = new Vector2(left, 14f);
	}

	void UpdateBossBar()
	{
		_bossBar.Visible = _bossName != null && !_tutorial;
		if (_bossBar.Visible) _bossBar.QueueRedraw();
	}

	/// <summary>The bar is a panel over the map, so a bug may not be dropped under it.</summary>
	bool BossBarBlocks(Vector2 at, float r)
	{
		if (!_bossBar.Visible) return false;
		var rect = new Rect2(ToMap(_bossBar.Position), new Vector2(_bossBarW, BossBarH) / _world.Scale.X);
		return rect.Grow(r * 0.6f).HasPoint(at);
	}

	void DrawBossBar(CanvasItem c)
	{
		float w = _bossBarW, h = BossBarH;
		c.DrawStyleBox(Box(new Color(0.23f, 0.14f, 0.06f, 0.94f), new Color("e6c277"), 3, 18, 14f), new Rect2(0, 0, w, h));
		c.DrawString(_bold, new Vector2(18, 31), _bossName ?? "", HorizontalAlignment.Left, w - 160, 26, Cream);
		c.DrawString(_bold, new Vector2(0, 31), $"Phase {_bossPhase + 1} of {_bossPhases}", HorizontalAlignment.Right, w - 18, 19, new Color("e6c277"));
		var bar = new Rect2(18, 43, w - 36, 18);
		c.DrawRect(bar, new Color("1c1208"));
		float frac = _bossMax > 0 ? Mathf.Clamp(_bossLayers / (float)_bossMax, 0f, 1f) : 0f;
		c.DrawRect(new Rect2(bar.Position, new Vector2(bar.Size.X * frac, bar.Size.Y)), new Color("ffc83d").Lerp(new Color("e8503a"), 1f - frac));
		foreach (float mark in _bossMarks)
			c.DrawLine(new Vector2(bar.Position.X + bar.Size.X * mark, bar.Position.Y), new Vector2(bar.Position.X + bar.Size.X * mark, bar.End.Y), new Color("fff6d8"), 2f);
		c.DrawRect(bar, new Color("e6c277"), false, 2f);
	}
}
