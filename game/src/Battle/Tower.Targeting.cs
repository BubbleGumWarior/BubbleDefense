using Godot;
using System.Collections.Generic;
using System.Linq;

namespace BubbleDefense;

/// <summary>Which bubble a bug goes for. Mender is the Mosquito's, once it has bought Hunter.</summary>
public enum TargetMode { First, Last, Strong, Close, Mender }

/// <summary>Targeting: the card on an aiming bug steps through the modes (docs/TOWERS.md).</summary>
public partial class Tower
{
	public TargetMode Aiming;

	/// <summary>Whether it picks a bubble at all. Zones, pulses, flashes, webs and songs do not.</summary>
	public bool Targets => Def.Id is "bee" or "beetle" or "firefly" or "mosquito" or "mantis" or "weevil" or "tumblebug" or "atlasmoth" or "ladybird" or "antnest";

	public bool Accepts(TargetMode mode) => Targets && mode >= TargetMode.First && mode <= TargetMode.Mender && (mode != TargetMode.Mender || Has("menderMode"));

	/// <summary>The mode after the one it is on.</summary>
	public TargetMode NextAim => Accepts(Aiming + 1) ? Aiming + 1 : TargetMode.First;

	/// <summary>Puts bubbles in the order this bug goes for them. Ties go to the one furthest along.</summary>
	protected List<Bubble> Prefer(IEnumerable<Bubble> reach) => (Aiming switch
	{
		TargetMode.Last => reach.OrderBy(b => b.Ahead),
		TargetMode.Strong => reach.OrderByDescending(b => b.IsBoss ? b.Layers : b.LayersInside).ThenByDescending(b => b.Ahead),
		TargetMode.Close => reach.OrderBy(b => b.Pos.DistanceSquaredTo(Position)).ThenByDescending(b => b.Ahead),
		TargetMode.Mender => reach.OrderByDescending(b => b.Kind == BubbleKind.Mender).ThenByDescending(b => b.Ahead),
		_ => reach.OrderByDescending(b => b.Ahead),
	}).ToList();
}
