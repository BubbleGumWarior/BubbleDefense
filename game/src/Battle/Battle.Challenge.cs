using Godot;
using System;

namespace BubbleDefense;

/// <summary>
/// Challenge rounds: Rush, Fog and the Armour parade (data/challenges.json). They fall on day rounds
/// between the bosses, are named in the sky label the round before, and pay a bonus when cleared.
/// </summary>
public partial class Battle
{
	/// <summary>The challenge being played this round, or null.</summary>
	ChallengeDef? _challenge;
	/// <summary>Dev only: `--challenge=fog` makes the demo's round that challenge.</summary>
	string? _forceChallenge;
	int _challengeLives;

	/// <summary>Sizes the round's crowd for a challenge. Boss rounds are never one.</summary>
	void PrepareChallenge()
	{
		_challenge = null;
		_turns.Clear();
		if (_tutorial || _noBosses || _bossPending != null) return;
		_challenge = _forceChallenge != null ? GameData.Challenges.Find(c => c.Id == _forceChallenge) : GameData.ChallengeFor(_wave);
		if (_challenge == null) return;
		_waveSize = Math.Max(8, Mathf.RoundToInt(_waveSize * _challenge.Count));
		_challengeLives = _lives;
		Message(_challenge.Say);
		_messageLeft = 3.5f;
		GD.Print($"CHALLENGE {_challenge.Name} in round {_wave}: {_waveSize} bubbles");
	}

	/// <summary>Seconds to wait before the next bubble.</summary>
	float SpawnGap() => Mathf.Max(0.3f, 0.75f - _wave * 0.03f) * (_challenge?.Gap ?? 1f);

	/// <summary>The next bubble of the round: the usual mix, reshaped by the challenge if there is one.</summary>
	Bubble NextBubble(int i)
	{
		var b = WaveBubble(_wave, i);
		var c = _challenge;
		if (c == null) return b;
		var kind = c.Kind == "" ? b.Kind : GameData.KindOf(c.Kind);
		int layers = b.Layers;
		if (kind == BubbleKind.Warden && b.Kind != BubbleKind.Warden) layers = WardenLayers(_wave);
		if (kind == BubbleKind.Froth) layers = Math.Max(2, layers);
		layers += c.Layers;
		return new Bubble
		{
			Kind = kind,
			Layers = Mathf.Clamp(layers, kind == BubbleKind.Froth ? 2 : 1, kind == BubbleKind.Warden ? 15 : Bubble.MaxLayers),
			Mirage = kind != BubbleKind.Warden && (c.Mirage || (c.Kind == "" && b.Mirage)),
			Haste = c.Haste,
		};
	}

	/// <summary>Coins for clearing a challenge round. Called once, as the round ends.</summary>
	void PayChallenge()
	{
		var c = _challenge;
		_challenge = null;
		if (c == null || c.Reward <= 0) return;
		GD.Print($"CHALLENGE {c.Name} cleared in round {_wave}, {_challengeLives - _lives} lives lost");
		int coins = c.Reward * _wave;
		Earn(coins);
		Message($"{c.Name} cleared: {Each(coins)}");
	}
}
