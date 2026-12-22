namespace BubbleDefense;

/// <summary>An Assassin Bug's wounds: they stack, and each stack strips layers every second.</summary>
public sealed partial class Bubble
{
	public int Wounds { get; private set; }
	/// <summary>Layers a second each wound strips.</summary>
	float _woundDps, _woundTime;
	/// <summary>Who opened them, for pop credit.</summary>
	public Tower? WoundBy { get; private set; }
	/// <summary>Layers a second all its wounds strip together.</summary>
	public float BleedRate => Wounds * _woundDps;

	/// <summary>Adds wounds, up to <paramref name="max"/>. Any new one keeps them all open.</summary>
	public void Wound(int stacks, int max, float dps, float seconds, Tower by)
	{
		if (Wounds == 0) (_woundDps, _woundTime) = (0f, 0f);
		// A weaker Assassin never takes wounds away from a stronger one.
		Wounds = System.Math.Max(Wounds, System.Math.Min(Wounds + stacks, max));
		if (dps >= _woundDps) WoundBy = by;
		_woundDps = System.Math.Max(_woundDps, dps);
		_woundTime = System.Math.Max(_woundTime, seconds);
	}

	/// <summary>Wounds close once no new one has been made for a while.</summary>
	public void TickWounds(float dt)
	{
		if (Wounds > 0 && (_woundTime -= dt) <= 0f) Wounds = 0;
	}
}
