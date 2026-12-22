using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

namespace BubbleDefense;

/// <summary>
/// Day and night. It follows rounds: in every ten, the last three are night, from rounds 18 to 20 on.
/// At night a bug can only aim at a bubble that is lit, unless it sees in the dark. Area attacks
/// still hit whatever is caught in them.
/// </summary>
public partial class Battle
{
	const int FirstNight = 18, MaxLights = 64;
	/// <summary>Seconds the sky takes to turn.</summary>
	const float DuskTime = 1.2f;

	/// <summary>Set by the dev benchmarks, which compare bugs without the night getting in the way.</summary>
	bool _alwaysDay;
	/// <summary>0 by day, 1 at night, easing between the two.</summary>
	float _dusk;
	bool _wasNight;
	readonly List<(Vector2 at, float radius)> _lights = new();
	ShaderMaterial _darkness = null!;
	Painter _darkLayer = null!;

	/// <summary>A solar eclipse: ten rounds in a row of night, a shade darker than the ordinary kind.</summary>
	const int EclipseFrom = 91, EclipseTo = 100;

	public static bool IsEclipseRound(int round) => round >= EclipseFrom && round <= EclipseTo;
	public static bool IsNightRound(int round) => IsEclipseRound(round) || (round >= FirstNight && (round % 10 is 8 or 9 or 0));

	bool RoundRunning => _toSpawn > 0 || _bossPending != null || _bubbles.Count > 0 || _born.Count > 0;
	/// <summary>The round the sky belongs to: the one being played, or the next one to send.</summary>
	int SkyRound => RoundRunning ? _wave : Math.Min(_wave + 1, GameData.Economy.Rounds);
	bool Night => !_alwaysDay && !_tutorial && IsNightRound(SkyRound);
	bool Eclipse => !_alwaysDay && !_tutorial && IsEclipseRound(SkyRound);
	/// <summary>0 outside an eclipse, 1 inside, easing between the two.</summary>
	float _deep;
	bool _wasEclipse;

	/// <summary>The bubbles a bug can pick as targets: those in reach that it can see.</summary>
	public IEnumerable<Bubble> Aim(Tower by, Vector2 at, float range, float minRange = 0f, bool hazyToo = false)
		=> InRange(at, range, minRange, hazyToo).Where(b => b.Lit || by.NightSight);

	void UpdateLight()
	{
		_lights.Clear();
		foreach (var t in _towers)
			if (t.LightsUp) _lights.Add((t.Position, t.LightRadius * (t.EclipseProof ? 1f : _lightMul)));
		foreach (var p in _puddles)
			if (p.Kind == PuddleKind.Moon) _lights.Add((p.Pos, p.Radius));
		// First in the list, so the shader's limit on lights never drops it.
		if (_moonLeft > 0f) _lights.Insert(0, (new Vector2(MapData.Width / 2f, MapData.Height / 2f), MapData.Width * 2f));
		// An Atlas Moth works faster in any light but its own.
		foreach (var t in _towers)
			t.InLight = t.Buff("lightRate") > 0f && _lights.Any(l => l.at != t.Position && l.at.DistanceTo(t.Position) <= l.radius);
		bool night = Night;
		foreach (var b in _bubbles)
			b.Lit = !night || b.IsBoss || b.GlowTime > 0f || _lights.Any(l => b.Pos.DistanceTo(l.at) <= l.radius + Bubble.Radius * 0.5f);
	}

	Painter BuildDarkness()
	{
		_darkness = new ShaderMaterial { Shader = GD.Load<Shader>(Quality.Low ? "res://assets/shaders/night_low.gdshader" : "res://assets/shaders/night.gdshader") };
		// Far past the map's edges, so wide screens darken to the border too.
		var all = new Rect2(-800, -600, MapData.Width + 1600, MapData.Height + 1200);
		return _darkLayer = new Painter(c =>
		{
			if (_darkGrid != null) c.DrawMesh(_darkGrid, null);
			else c.DrawRect(all, Colors.White);
		}) { Material = _darkness, Visible = false };
	}

	void UpdateSky(float dt)
	{
		bool night = Night, eclipse = Eclipse;
		if (eclipse && !_wasEclipse)
		{
			Message("A solar eclipse! The sun goes out for ten rounds.");
			_messageLeft = 5f;
		}
		else if (night && !_wasNight)
		{
			Message("Night falls. Most bugs can only aim at lit bubbles.");
			_messageLeft = 4f;
		}
		_wasNight = night;
		_wasEclipse = eclipse;
		_dusk = Mathf.MoveToward(_dusk, night ? 1f : 0f, dt / DuskTime);
		_deep = Mathf.MoveToward(_deep, eclipse ? 1f : 0f, dt / (DuskTime * 2f));
		_towerLayer.Modulate = Colors.White.Lerp(new Color(0.78f, 0.83f, 1f), _dusk).Lerp(new Color(0.6f, 0.66f, 0.92f), _deep);
		_darkLayer.Visible = _dusk > 0f;
		if (!_darkLayer.Visible) return;

		var lights = new Vector3[MaxLights];
		int count = Math.Min(_lights.Count, MaxLights);
		for (int i = 0; i < count; i++) lights[i] = new Vector3(_lights[i].at.X, _lights[i].at.Y, _lights[i].radius);
		_darkness.SetShaderParameter("dark", _dusk);
		_darkness.SetShaderParameter("deep", _deep);
		_darkness.SetShaderParameter("count", count);
		_darkness.SetShaderParameter("lights", lights);
	}

	/// <summary>Which round it is and how far off the night or the dawn is.</summary>
	string SkyText()
	{
		int round = SkyRound, total = GameData.Economy.Rounds;
		string sky;
		if (IsNightRound(round))
		{
			// Counts to the end of the dark. The eclipse runs on from the night before it, so look ahead.
			int end = round;
			while (IsNightRound(end + 1) && end < total) end++;
			int left = end - round + 1;
			string name = IsEclipseRound(round) ? "Eclipse" : "Night";
			sky = left == 1 ? $"{name}, last round" : $"{name}, {left} rounds left";
		}
		else
		{
			int night = round;
			while (!IsNightRound(night) && night <= total) night++;
			int away = night - round;
			string name = IsEclipseRound(night) ? "Eclipse" : "Night";
			sky = night > total ? "Day" : away == 1 ? $"{name} in 1 round" : $"{name} in {away} rounds";
		}
		// A challenge is named from the round before, as the day or night is.
		var challenge = _tutorial ? null : GameData.ChallengeFor(round);
		if (challenge != null) sky += $"  ·  {challenge.Name}";
		return $"Round {round} of {total}  ·  {sky}{LaneText(round)}";
	}
}
